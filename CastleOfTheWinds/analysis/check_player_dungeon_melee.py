"""Replay player melee against generated species and a native level6 fixed-room actor."""
import copy, gzip, hashlib, json, struct
from pathlib import Path

root = Path(__file__).resolve().parents[2]
setup = Path(__file__).with_name('check_dungeon_item_population.py')
setup_source = setup.read_text().split('memory=bytes(cpu.mem_read(0,0x100000))')[0]
exec(compile(setup_source, str(setup), 'exec'))
source_bytes = (root / 'castwind/castle1/CASTLE1.EXE').read_bytes()
native = hook.__globals__
selection = segments[19]['original']
combat = segments[18]['original']
population_path = root / 'CastleOfTheWinds/evidence/ghidra/dungeon-creature-population-expanded-episode-1.json.gz'
population = json.load(gzip.open(population_path, 'rt'))
if population['sourceSha256'] != hashlib.sha256(source_bytes).hexdigest():
    raise ValueError('Generated-population fixture has a different executable source.')
constructor = json.load(gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz', 'rt'))
if constructor['sourceSha256'] != hashlib.sha256(source_bytes).hexdigest():
    raise ValueError('Dungeon-constructor fixture has a different executable source.')
scheduler = json.load(gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/dungeon-scheduler-spawning-episode-1.json.gz', 'rt'))
if scheduler['sourceSha256'] != hashlib.sha256(source_bytes).hexdigest():
    raise ValueError('Dungeon-scheduler fixture has a different executable source.')

def word(raw, offset):
    return struct.unpack_from('<H', raw, offset)[0]

def put_word(raw, offset, value):
    struct.pack_into('<H', raw, offset, value)

def reachable(depth):
    species = set()
    for tier in set(selection[0x720 + depth * 20:0x720 + (depth + 1) * 20]):
        if tier == 0:
            continue
        table = word(selection, 0x5dc + (tier - 1) * 2)
        for roll in range(100):
            offset = table
            while selection[offset] < roll:
                offset += 2
            species.add(selection[offset + 1])
    return species

reachable_by_depth = {depth: reachable(depth) for depth in (3, 4, 5)}
reachable_species = set().union(*reachable_by_depth.values())
worlds = {depth: [trace['after'] for trace in population['traces'] if trace['level'] == depth] for depth in (3, 4, 5)}

def restore(state):
    cpu.mem_write(0, base_memory)
    native['heap'].clear()
    native['next_handle'] = state['nextHandle']
    cpu.mem_write(0xd0000, bytes.fromhex(state['data']))
    for handle_text, raw_text in state['records'].items():
        handle = int(handle_text); raw = bytes.fromhex(raw_text); pointer = space(len(raw))
        native['heap'][handle] = (pointer, len(raw))
        cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
        cpu.mem_write(0xd0000 + pointer, raw)

def current_snapshot():
    return dict(nextHandle=native['next_handle'], data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                records={str(handle): record(handle).hex() for handle in sorted(native['heap'])})

def creature_slots(state, include_inventory=False, include_floor=False):
    data = bytes.fromhex(state['data'])
    records = {int(handle): bytes.fromhex(raw) for handle, raw in state['records'].items()}
    height, width = struct.unpack_from('<HH', data, 0x480)
    result = []
    for y in range(height):
        for x in range(width):
            index = data[0xce2 + (y * 64 + x) * 3 + 2]
            if index == 0:
                continue
            object_handle = word(data, 0x4960 + index * 2)
            obj = records[object_handle]
            actor = word(obj, 0)
            if actor and (include_inventory or word(records[actor], 8) == 0) and (include_floor or word(obj, 2) == 0):
                result.append((index, object_handle, actor, records[actor]))
    return result

def group_for(species):
    for group in range(16, -1, -1):
        if word(selection, 0x99c + group * 2) <= species:
            return group
    raise AssertionError(('no original species group', species))

def make_native_creature(state, depth, species, slot):
    index, object_handle, actor, placement = slot
    restore(state)
    old_pointer, old_size = native['heap'][actor]
    old_raw = bytearray(cpu.mem_read(0xd0000 + old_pointer, old_size))
    calls.clear(); factory_calls.clear(); factory_stack.clear(); globals()['factory_serial'] = 0
    created = call(20, 0xe20, [species, group_for(species), depth])
    new_handle = cpu.reg_read(UC_X86_REG_AX)
    if created is not None and created != new_handle:
        raise AssertionError(('native create return mismatch', species, created, new_handle))
    if new_handle == 0 or new_handle not in native['heap'] or factory_stack:
        raise AssertionError(('native mode0 creature creation failed', depth, species))
    new_pointer, new_size = native['heap'][new_handle]
    raw = bytearray(cpu.mem_read(0xd0000 + new_pointer, new_size))
    raw[10:12] = old_raw[10:12]
    raw[21:27] = old_raw[21:27]
    put_word(raw, 28, actor)
    if len(raw) > old_size:
        pointer = space(len(raw), actor)
    else:
        pointer = old_pointer
    native['heap'][actor] = (pointer, len(raw))
    cpu.mem_write(0xd0000 + actor, struct.pack('<H', pointer))
    cpu.mem_write(0xd0000 + pointer, bytes(raw))
    native['heap'].pop(new_handle)
    cpu.mem_write(0xd0000 + new_handle, bytes(2))
    return index, object_handle, actor

def random_value(seed, bound):
    state = (seed * 69069 + 1) & 0xffffffff
    return state, ((state >> 16) * bound) >> 16

def signed16(value):
    value &= 0xffff
    return value if value < 0x8000 else value - 0x10000

def signed8(value):
    return value if value < 0x80 else value - 0x100

def hit_threshold(data, species, entity):
    defense = struct.unpack_from('<h', combat, 0xbf + species * 18)[0]
    traits = word(combat, 0xcb + species * 18)
    bonus = sum(data[0x4d72 + row * 6] for row in range(4)
                if data[0x4d26] and word(data, 0x4d70 + row * 6) & traits)
    value = signed16((word(data, 0x4d04) - defense + 9) * 5 - signed8(entity[26]) + bonus +
                     word(data, 0x4d10) + (1 - word(data, 0x4c60)) * word(data, 0xa6))
    return max(1, value)

def choose_seed(data, species, entity, want_hit):
    threshold = hit_threshold(data, species, entity)
    if not want_hit and threshold > 100:
        entity[26] = 127
        threshold = hit_threshold(data, species, entity)
    for seed in range(1, 100000):
        _, value = random_value(seed, 100)
        if (value < threshold) == want_hit:
            return seed
    raise AssertionError(('no hit/miss seed', species, threshold, want_hit))

messages = []
story_pages = []
story_guard_calls = []
def player_hook(cpu, address, size, user):
    if address == segments[18]['address'] + 0xb14:
        story_guard_calls.append(address)
    if address == segments[17]['address'] + 0x1aee:
        sp = cpu.reg_read(UC_X86_REG_SP)
        mode, page, parent = struct.unpack('<3H', cpu.mem_read(0xd0000 + sp + 4, 6))
        if mode != 2 or page not in (7, 10):
            raise AssertionError(('unexpected story page call', mode, page, parent))
        story_pages.append(dict(mode=mode, page=page, parent=parent))
        cpu.mem_write(0xd0000 + 0x4d2e + page, b'\x01')
        ret(6); return
    if address == segments[9]['address'] + 0xca:
        sp = cpu.reg_read(UC_X86_REG_SP)
        mode, pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
        assert mode in (0, 1)
        messages.append(bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0')[0].decode('latin1'))
        ret(4); return
    if address in stubs and stubs[address] == (3, 109):
        ret(14, 0); return
    presentation = {segments[20]['address'] + 0x1326: 6, segments[20]['address'] + 0x1418: 6,
                    segments[9]['address'] + 0x57e: 2,
                    segments[21]['address'] + 0x1e5c: 0, segments[11]['address'] + 0x1628: 8,
                    segments[0]['address'] + 0x1e2e: 2, segments[0]['address'] + 0x1e46: 0}
    if address in presentation:
        ret(presentation[address]); return
    dungeon_hook(cpu, address, size, user)

store_hook.__globals__['hook'] = player_hook
base_memory = bytes(cpu.mem_read(0, 0x100000))
base_heap = copy.deepcopy(native['heap'])
base_next_handle = native['next_handle']
traces = []
for species in sorted(reachable_species):
    depth = min(depth for depth in (3, 4, 5) if species in reachable_by_depth[depth])
    selected = None
    for state in worlds[depth]:
        slots = creature_slots(state)
        if slots:
            selected = (state, slots[0]); break
    if selected is None:
        raise AssertionError(('no clean generated actor slot', depth, species))
    state, slot = selected
    index, object_handle, actor = make_native_creature(state, depth, species, slot)
    base = current_snapshot()
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    pointer, size = native['heap'][actor]
    initial = bytearray(cpu.mem_read(0xd0000 + pointer, size))
    physical_immunity = bool(word(combat, 0xc7 + species * 18) & 0x10)
    for kind in ('miss', 'immune-hit' if physical_immunity else 'kill'):
        restore(base)
        data = bytearray(cpu.mem_read(0xd0000, 65536))
        pointer, size = native['heap'][actor]
        raw = bytearray(cpu.mem_read(0xd0000 + pointer, size))
        if kind == 'miss':
            put_word(raw, 2, 1000); put_word(raw, 4, 1000)
        else:
            put_word(raw, 2, 1)
        if kind == 'kill':
            put_word(data, 0x4d04, 29)
        seed = choose_seed(data, species, raw, kind != 'miss')
        struct.pack_into('<I', data, 0x4eb2, seed)
        cell = index
        height, width = struct.unpack_from('<HH', data, 0x480)
        target_offset = next(0xce2 + (y * 64 + x) * 3 for y in range(height) for x in range(width)
                             if data[0xce2 + (y * 64 + x) * 3 + 2] == cell)
        target_y, target_x = divmod((target_offset - 0xce2) // 3, 64)
        adjacent = None
        graphics = segments[20]['original']
        for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)):
            px, py = target_x + dx, target_y + dy
            if not (0 <= px < width and 0 <= py < height): continue
            offset = 0xce2 + (py * 64 + px) * 3
            if data[offset + 2] == 0 and graphics[0x10e + data[offset] * 4] & 128:
                adjacent = (px, py); break
        if adjacent is None:
            raise AssertionError(('no adjacent generated floor', depth, species))
        data[0x4d1c], data[0x4d1d] = adjacent[1], adjacent[0]
        data[0x4d1e], data[0x4d1f] = adjacent[1], adjacent[0]
        cpu.mem_write(0xd0000, bytes(data)); cpu.mem_write(0xd0000 + pointer, bytes(raw))
        before = current_snapshot(); messages = []
        call(9, 0x125a, [object_handle])
        after = current_snapshot()
        if kind == 'miss' and actor in native['heap'] and word(record(actor), 2) != 1000:
            raise AssertionError(('seeded miss changed creature health', depth, species))
        if kind == 'kill' and actor in native['heap']:
            raise AssertionError(('seeded hit did not kill one-health creature', depth, species))
        if kind == 'immune-hit' and (actor not in native['heap'] or word(record(actor), 2) != 1):
            raise AssertionError(('physical immunity did not preserve creature', depth, species))
        traces.append(dict(level=depth, species=species, objectIndex=index, objectHandle=object_handle,
                           actor=actor, kind=kind, seed=seed, before=before, after=after, texts=messages))

encounter = next(trace for trace in traces if trace['species'] == 0 and trace['kind'] == 'miss')
restore(encounter['before'])
messages = []
call(9, 0, [7])
encounter_trace = dict(level=encounter['level'], species=encounter['species'], objectHandle=encounter['objectHandle'],
                       actor=encounter['actor'], action=7, before=encounter['before'], after=current_snapshot(), texts=messages)

level6 = next(trace['after'] for trace in constructor['traces'] if trace['level'] == 6)
slot = next(slot for slot in creature_slots(level6) if slot[3][1] == 7)
index, object_handle, actor = slot[:3]
restore(level6)
base = current_snapshot()
for kind in ('miss', 'immune-hit' if word(combat, 0xc7 + 7 * 18) & 0x10 else 'kill'):
    restore(base)
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    pointer, size = native['heap'][actor]
    raw = bytearray(cpu.mem_read(0xd0000 + pointer, size))
    if kind == 'miss': put_word(raw, 2, 1000); put_word(raw, 4, 1000)
    else: put_word(raw, 2, 1)
    if kind == 'kill': put_word(data, 0x4d04, 29)
    seed = choose_seed(data, 7, raw, kind != 'miss')
    struct.pack_into('<I', data, 0x4eb2, seed)
    target_offset = next(0xce2 + (y * 64 + x) * 3 for y in range(64) for x in range(64)
                         if data[0xce2 + (y * 64 + x) * 3 + 2] == index)
    target_y, target_x = divmod((target_offset - 0xce2) // 3, 64)
    adjacent = None
    graphics = segments[20]['original']
    for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)):
        px, py = target_x + dx, target_y + dy
        if not (0 <= px < 64 and 0 <= py < 64): continue
        offset = 0xce2 + (py * 64 + px) * 3
        if data[offset + 2] == 0 and graphics[0x10e + data[offset] * 4] & 128:
            adjacent = (px, py); break
    if adjacent is None: raise AssertionError(('no adjacent level6 floor', target_x, target_y))
    data[0x4d1c], data[0x4d1d] = adjacent[1], adjacent[0]
    data[0x4d1e], data[0x4d1f] = adjacent[1], adjacent[0]
    cpu.mem_write(0xd0000, bytes(data)); cpu.mem_write(0xd0000 + pointer, bytes(raw))
    before = current_snapshot(); messages = []
    call(9, 0x125a, [object_handle])
    after = current_snapshot()
    if kind == 'miss' and (actor not in native['heap'] or word(record(actor), 2) != 1000):
        raise AssertionError(('level6 miss changed Goblin health', word(record(actor), 2) if actor in native['heap'] else None))
    if kind == 'kill' and actor in native['heap']: raise AssertionError('level6 hit did not kill one-health Goblin')
    traces.append(dict(level=6, species=7, objectIndex=index, objectHandle=object_handle,
                       actor=actor, kind=kind, source='level6-fixed-room', seed=seed,
                       before=before, after=after, texts=messages))

restore(level6)
data = bytearray(cpu.mem_read(0xd0000, 65536))
pointer, size = native['heap'][actor]
raw = bytearray(cpu.mem_read(0xd0000 + pointer, size))
put_word(raw, 2, 1000); put_word(raw, 4, 1000)
seed = choose_seed(data, 7, raw, False)
struct.pack_into('<I', data, 0x4eb2, seed)
height, width = struct.unpack_from('<HH', data, 0x480)
target_offset = next(0xce2 + (y * 64 + x) * 3 for y in range(height) for x in range(width)
                     if data[0xce2 + (y * 64 + x) * 3 + 2] == index)
target_y, target_x = divmod((target_offset - 0xce2) // 3, 64)
direction = next(((action, dx, dy) for action, (dx, dy) in enumerate(
    ((0, 0), (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1))) if action and
    0 <= target_x - dx < 64 and 0 <= target_y - dy < 64 and
    data[0xce2 + ((target_y - dy) * 64 + target_x - dx) * 3 + 2] == 0 and
    graphics[0x10e + data[0xce2 + ((target_y - dy) * 64 + target_x - dx) * 3] * 4] & 128), None)
if direction is None: raise AssertionError(('no level6 dispatcher approach', target_x, target_y))
action, dx, dy = direction
data[0x4d1c], data[0x4d1d] = target_y - dy, target_x - dx
data[0x4d1e], data[0x4d1f] = target_y - dy, target_x - dx
cpu.mem_write(0xd0000, bytes(data)); cpu.mem_write(0xd0000 + pointer, bytes(raw))
level6_encounter_before = current_snapshot(); messages = []
call(9, 0, [action])
level6_encounter_trace = dict(level=6, species=7, objectHandle=object_handle, actor=actor, action=action,
                              source='level6-fixed-room', before=level6_encounter_before,
                              after=current_snapshot(), texts=messages)
if actor not in native['heap'] or word(record(actor), 2) != 1000:
    raise AssertionError(('level6 dispatcher miss changed Goblin health', word(record(actor), 2) if actor in native['heap'] else None))

level10_state = next(trace['after'] for trace in scheduler['traces']
                     if trace['elapsed'] == 50 and word(bytes.fromhex(trace['after']['data']), 0x96) == 10 and
                     any(slot[3][1] == 42 for slot in creature_slots(trace['after'])))
index, object_handle, actor, _ = next(slot for slot in creature_slots(level10_state) if slot[3][1] == 42)
restore(level10_state)
data = bytearray(cpu.mem_read(0xd0000, 65536))
pointer, size = native['heap'][actor]
raw = bytearray(cpu.mem_read(0xd0000 + pointer, size))
put_word(raw, 2, 1000); put_word(raw, 4, 1000)
seed = choose_seed(data, 42, raw, False)
struct.pack_into('<I', data, 0x4eb2, seed)
target_offset = next(0xce2 + (y * 64 + x) * 3 for y in range(64) for x in range(64)
                     if data[0xce2 + (y * 64 + x) * 3 + 2] == index)
target_y, target_x = divmod((target_offset - 0xce2) // 3, 64)
adjacent = None
for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)):
    px, py = target_x + dx, target_y + dy
    if not (0 <= px < width and 0 <= py < height): continue
    offset = 0xce2 + (py * 64 + px) * 3
    if data[offset + 2] == 0 and graphics[0x10e + data[offset] * 4] & 128:
        adjacent = (px, py); break
if adjacent is None: raise AssertionError(('no adjacent level10 floor', target_x, target_y))
data[0x4d1c], data[0x4d1d] = adjacent[1], adjacent[0]
data[0x4d1e], data[0x4d1f] = adjacent[1], adjacent[0]
cpu.mem_write(0xd0000, bytes(data)); cpu.mem_write(0xd0000 + pointer, bytes(raw))
before = current_snapshot(); messages = []
call(9, 0x125a, [object_handle])
if actor not in native['heap'] or word(record(actor), 2) != 1000:
    raise AssertionError(('level10 native-spawn miss changed creature health', actor))
traces.append(dict(level=10, species=42, objectIndex=index, objectHandle=object_handle, actor=actor,
                   kind='miss', source='level10-scheduler-spawn', seed=seed, before=before,
                   after=current_snapshot(), texts=messages))

for constructor_level, species in ((11, 64), (12, 64), (19, 12)):
    state = next(trace['after'] for trace in constructor['traces'] if trace['level'] == constructor_level and
                 any(slot[3][1] == species for slot in creature_slots(trace['after'], include_inventory=constructor_level == 19)))
    index, object_handle, actor, _ = next(slot for slot in creature_slots(state, include_inventory=constructor_level == 19) if slot[3][1] == species)
    physical_immunity = bool(word(combat, 0xc7 + species * 18) & 0x10)
    for kind in ('miss', 'kill') if constructor_level == 19 else ('miss', 'immune-hit' if physical_immunity else 'kill'):
        restore(state)
        data = bytearray(cpu.mem_read(0xd0000, 65536))
        pointer, size = native['heap'][actor]
        raw = bytearray(cpu.mem_read(0xd0000 + pointer, size))
        if kind == 'miss': put_word(raw, 2, 1000); put_word(raw, 4, 1000)
        else: put_word(raw, 2, 1)
        if kind == 'kill': put_word(data, 0x4d04, 29)
        seed = choose_seed(data, species, raw, kind != 'miss')
        struct.pack_into('<I', data, 0x4eb2, seed)
        target_offset = next(0xce2 + (y * 64 + x) * 3 for y in range(64) for x in range(64)
                             if data[0xce2 + (y * 64 + x) * 3 + 2] == index)
        target_y, target_x = divmod((target_offset - 0xce2) // 3, 64)
        adjacent = None
        for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)):
            px, py = target_x + dx, target_y + dy
            if not (0 <= px < 64 and 0 <= py < 64): continue
            offset = 0xce2 + (py * 64 + px) * 3
            if data[offset + 2] == 0 and graphics[0x10e + data[offset] * 4] & 128:
                adjacent = (px, py); break
        if adjacent is None: raise AssertionError((f'no adjacent level{constructor_level} floor', target_x, target_y))
        data[0x4d1c], data[0x4d1d] = adjacent[1], adjacent[0]
        data[0x4d1e], data[0x4d1f] = adjacent[1], adjacent[0]
        cpu.mem_write(0xd0000, bytes(data)); cpu.mem_write(0xd0000 + pointer, bytes(raw))
        before = current_snapshot(); messages = []
        call(9, 0x125a, [object_handle])
        after = current_snapshot()
        if kind == 'miss' and (actor not in native['heap'] or word(record(actor), 2) != 1000):
            raise AssertionError((f'level{constructor_level} miss changed species{species} health', actor))
        if kind == 'kill' and actor in native['heap']: raise AssertionError(f'level{constructor_level} hit did not kill species{species}')
        if kind == 'immune-hit' and (actor not in native['heap'] or word(record(actor), 2) != 1):
            raise AssertionError(f'level{constructor_level} physical immunity did not preserve species{species}')
        traces.append(dict(level=constructor_level, species=species, objectIndex=index, objectHandle=object_handle, actor=actor,
                           kind=kind, source=f'level{constructor_level}-constructor', seed=seed, before=before,
                           after=after, texts=messages))

level20_state = next(trace['after'] for trace in constructor['traces']
                     if trace['level'] == 20 and trace['seed'] == 0x12345678)
level20_slots = creature_slots(level20_state, include_inventory=True, include_floor=True)
visible_target = next(slot for slot in level20_slots
                      if slot[3][1] == 16 and (slot[3][23], slot[3][22]) == (50, 10))
hidden_target = next(slot for slot in level20_slots
                     if slot[3][1] == 16 and (slot[3][23], slot[3][22]) == (37, 58))
custom_index, custom_object, custom_actor = make_native_creature(level20_state, 20, 36, visible_target)
custom_level20_state = current_snapshot()
custom_target = next(slot for slot in creature_slots(custom_level20_state, include_inventory=True, include_floor=True)
                     if slot[2] == custom_actor)
level20_story_traces = []

def run_level20_story_case(name, state, slot, player, history=False, angry=False, expected_page=False):
    global messages
    restore(state)
    index, object_handle, actor, _ = slot
    species = slot[3][1]
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    pointer, size = native['heap'][actor]
    raw = bytearray(cpu.mem_read(0xd0000 + pointer, size))
    put_word(raw, 2, 1000); put_word(raw, 4, 1000)
    if angry: raw[10] |= 0x80
    if history: data[0x4d35] = 1
    seed = choose_seed(data, species, raw, False)
    struct.pack_into('<I', data, 0x4eb2, seed)
    data[0x4d1c], data[0x4d1d] = player[1], player[0]
    data[0x4d1e], data[0x4d1f] = player[1], player[0]
    cpu.mem_write(0xd0000, bytes(data)); cpu.mem_write(0xd0000 + pointer, bytes(raw))
    story_pages.clear(); story_guard_calls.clear(); messages = []
    before = current_snapshot()
    call(9, 0x125a, [object_handle])
    after = current_snapshot()
    pages = [entry['page'] for entry in story_pages]
    if (len(story_guard_calls), pages) != (0 if angry else 1, [7] if expected_page else []):
        raise AssertionError((name, len(story_guard_calls), pages))
    level20_story_traces.append(dict(name=name, level=20, species=species, objectIndex=index,
                                     objectHandle=object_handle, actor=actor, kind='miss', source='level20-constructor',
                                     seed=seed, before=before, after=after, texts=list(messages), pages=pages,
                                     storyGuardCalls=len(story_guard_calls)))

run_level20_story_case('visible Hrungnir opens page7', level20_state, visible_target, (50, 9), expected_page=True)
run_level20_story_case('previous page7 suppresses repeat', level20_state, visible_target, (50, 9), history=True)
run_level20_story_case('Hrungnir behind terrain blocks', level20_state, hidden_target, (37, 59))
run_level20_story_case('already-angry target skips mode3', level20_state, visible_target, (50, 9), angry=True)
run_level20_story_case('custom Glob mode3 forwards to story page7', custom_level20_state, custom_target, (50, 9), expected_page=True)

boss_target = next(slot for slot in level20_slots if slot[3][1] == 74)
restore(level20_state)
index, object_handle, actor, _ = boss_target
data = bytearray(cpu.mem_read(0xd0000, 65536))
pointer, size = native['heap'][actor]
raw = bytearray(cpu.mem_read(0xd0000 + pointer, size))
put_word(raw, 2, 1)
put_word(data, 0x4d04, 29)
seed = choose_seed(data, 74, raw, True)
struct.pack_into('<I', data, 0x4eb2, seed)
data[0x4d1c], data[0x4d1d] = 9, 50
data[0x4d1e], data[0x4d1f] = 9, 50
cpu.mem_write(0xd0000, bytes(data)); cpu.mem_write(0xd0000 + pointer, bytes(raw))
story_pages.clear(); story_guard_calls.clear(); messages = []
before = current_snapshot()
call(19, 0x7a4, [0, 0, 0, 3, actor])
call(9, 0x125a, [object_handle])
after = current_snapshot()
pages = [entry['page'] for entry in story_pages]
amulet_drops = [handle for handle in native['heap'] if record(handle)[:2] == b'\x05\x0a']
if actor in native['heap'] or pages != [7, 10] or len(amulet_drops) != 1:
    raise AssertionError(('Hrungnir kill did not open pages7/10 and drop the native amulet', actor in native['heap'], pages, amulet_drops))
level20_story_traces.append(dict(name='Hrungnir defeat opens page10 and drops amulet', level=20, species=74,
                                 objectIndex=index, objectHandle=object_handle, actor=actor, kind='kill',
                                 source='level20-constructor', seed=seed, before=before, after=after,
                                 texts=list(messages), pages=pages, pageCalls=story_pages.copy(), preInteraction=3,
                                 droppedAmulet=amulet_drops[0], storyGuardCalls=len(story_guard_calls)))

with gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/player-dungeon-encounter-episode-1.json.gz', 'wt') as output:
    json.dump(dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(), traces=[encounter_trace, level6_encounter_trace],
                   limits=['The level4 case starts from native1098:0e20 generated Thief placement. The level6 case starts from a species7 Goblin already present in the native fixed-room constructor result. Each uses original1040:0000 movement into an adjacent occupied cell, then125a and0bb0 scheduler advancement. PEEKMESSAGE, time/status and drawing boundaries are presentation shims; original player melee, creature turns, RNG, time and ownership execute. Both are controlled misses, so no level-up dialog is entered.']),
              output, separators=(',', ':'))

result = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
              selectionSegmentSha256=hashlib.sha256(selection).hexdigest(),
              reachableSpeciesByDepth={str(depth): sorted(species) for depth, species in reachable_by_depth.items()},
              traces=traces,
              limits=['Original generated level3/4/5 maps and populations supply the geometry, object table and entity registry. Each target record is created by native1098:0e20 with its source species/group/depth, then placed into an existing map slot with that slot’s original coordinates and flags. The additional level6 cases use an actor already present in the native constructor fixture’s fixed room. Native125a, mode3 hostility, damage/immunity, messages, experience and kill cleanup execute. The player is set on an adjacent walkable cell; HP and the attack RNG seed are controlled to capture miss, kill or physical-immunity branches; kill cases set player level29 to avoid the separate level-up dialog path.',
                      'Additional native constructor cases attack species64 on levels11 and12 and species12 on level19. Trap insertion and local-heap growth use the existing bounded population harness. UI, sound and status presentation are shims. Direct125a is compared; session scheduling is covered separately.'])
with gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/player-dungeon-melee-episode-1.json.gz', 'wt') as output:
    json.dump(result, output, separators=(',', ':'))
with gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/player-level20-story-episode-1.json.gz', 'wt') as output:
    json.dump(dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(), traces=level20_story_traces,
                   limits=['Native1040:125a dispatches mode3 through1090:07a4 and0874; its level20 default-handler branch runs1090:0b14 and actual10a0:14ce visibility checks against the constructor-resident Hrungnir.',
                           'Only the1088:1aee story-window boundary is shimmed: capture mode/page/parent, write its page-history byte and return. The native resource window, drawing and message pump are not represented.']),
              output, separators=(',', ':'))
print(json.dumps(dict(species=sorted(reachable_species), cases=len(traces), level6Cases=sum(trace.get('source') == 'level6-fixed-room' for trace in traces),
                      level10Cases=sum(trace.get('source') == 'level10-scheduler-spawn' for trace in traces),
                      kills=sum(trace['kind'] == 'kill' for trace in traces),
                      immune=sum(trace['kind'] == 'immune-hit' for trace in traces),
                      generatedEncounter=encounter_trace['texts'], level6Encounter=level6_encounter_trace['texts']), indent=2))
