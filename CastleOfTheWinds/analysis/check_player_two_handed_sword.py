"""Replay native two-handed weapon displacement and inventory-to-floor transfers."""
import copy, gzip, hashlib, json, struct
from pathlib import Path

root = Path(__file__).resolve().parents[2]
setup = Path(__file__).with_name('check_dungeon_item_population.py')
setup_source = setup.read_text().split('memory=bytes(cpu.mem_read(0,0x100000))')[0]
exec(compile(setup_source, str(setup), 'exec'))
native = hook.__globals__
source_bytes = (root / 'castwind/castle1/CASTLE1.EXE').read_bytes()
melee = json.load(gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/player-dungeon-melee-episode-1.json.gz', 'rt'))
if melee['sourceSha256'] != hashlib.sha256(source_bytes).hexdigest():
    raise ValueError('Generated player-melee fixture has a different executable source.')
base_trace = next(trace for trace in melee['traces'] if trace['species'] == 0 and trace['kind'] == 'miss')
base_state = base_trace['before']
base_memory = bytes(cpu.mem_read(0, 0x100000))
menu_refreshes = 0
window_closes = 0
messages = []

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

def player_hook(cpu, address, size, user):
    global menu_refreshes, window_closes
    if address == segments[9]['address'] + 0xca:
        sp = cpu.reg_read(UC_X86_REG_SP)
        mode, pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
        assert mode in (0, 1)
        messages.append(bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0')[0].decode('latin1'))
        ret(4); return
    if address == segments[5]['address'] + 0x4c4:
        menu_refreshes += 1; ret(2); return
    if address == segments[5]['address'] + 0x9dc:
        window_closes += 1; ret(2); return
    presentation = {segments[20]['address'] + 0x1326: 6, segments[20]['address'] + 0x1418: 6,
                    segments[9]['address'] + 0x57e: 2,
                    segments[21]['address'] + 0x1e5c: 0, segments[11]['address'] + 0x1628: 8,
                    segments[0]['address'] + 0x1e2e: 2, segments[0]['address'] + 0x1e46: 0}
    if address in presentation:
        ret(presentation[address]); return
    dungeon_hook(cpu, address, size, user)

store_hook.__globals__['hook'] = player_hook

def word(raw, offset):
    return struct.unpack_from('<H', raw, offset)[0]

def setup_equipment(with_floor_item):
    restore(base_state)
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    player = word(data, 0x4dea); player_record = record(player)
    weapon = word(player_record, 53); pack = word(player_record, 108)
    offhand = word(record(pack), 43)
    if not weapon or not pack or not offhand:
        raise AssertionError('Native generated-player fixture lacks its starting weapon, pack, or arrow.')
    call(14, 0x6d4, [2, player, weapon]); call(14, 0x66, [weapon])
    call(14, 0x7c2, [0, 17, 6, 0]); sword = cpu.reg_read(UC_X86_REG_AX)
    if not sword or record(sword)[1] != 17:
        raise AssertionError('Native item factory did not create the Two Handed Sword.')
    call(14, 0x162, [1, 2, player, sword])
    if cpu.reg_read(UC_X86_REG_AX) != 1:
        raise AssertionError('Native inventory rejected the Two Handed Sword in slot2.')
    call(14, 0x6d4, [0xffff, pack, offhand])
    call(14, 0x162, [1, 7, player, offhand])
    if cpu.reg_read(UC_X86_REG_AX) != 1:
        raise AssertionError('Native inventory rejected the starting arrow in slot7.')
    coin = 0
    if with_floor_item:
        call(14, 0x7c2, [32, 1, 18, 3]); coin = cpu.reg_read(UC_X86_REG_AX)
        x, y = data[0x4d1d], data[0x4d1c]
        call(9, 0x17f8, [x, y, coin])
    return sword, offhand, coin

def hit_threshold(data, species, entity):
    combat = segments[18]['original']
    defense = struct.unpack_from('<h', combat, 0xbf + species * 18)[0]
    traits = word(combat, 0xcb + species * 18)
    bonus = sum(data[0x4d72 + row * 6] for row in range(4)
                if data[0x4d26] and word(data, 0x4d70 + row * 6) & traits)
    penalty = entity[26] if entity[26] < 128 else entity[26] - 256
    value = ((word(data, 0x4d04) - defense + 9) * 5 - penalty + bonus + word(data, 0x4d10) +
             (1 - word(data, 0x4c60)) * word(data, 0xa6)) & 0xffff
    value = value if value < 0x8000 else value - 0x10000
    return max(1, value)

def choose_seed(data, species, entity, want_hit):
    threshold = hit_threshold(data, species, entity)
    if not want_hit and threshold > 100:
        entity[26] = 127; threshold = hit_threshold(data, species, entity)
    for seed in range(1, 100000):
        state = (seed * 69069 + 1) & 0xffffffff
        value = ((state >> 16) * 100) >> 16
        if (value < threshold) == want_hit:
            return seed
    raise AssertionError(('no player melee seed', species, threshold, want_hit))

traces = []
for name, floor_item, want_hit in (('empty tile and miss', False, False), ('existing pile and hit', True, True)):
    sword, offhand, coin = setup_equipment(floor_item)
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    target_handle = base_trace['objectHandle']
    target = record(target_handle); actor = word(target, 0); actor_pointer, actor_size = native['heap'][actor]
    actor_raw = bytearray(cpu.mem_read(0xd0000 + actor_pointer, actor_size))
    struct.pack_into('<H', actor_raw, 2, 1000); struct.pack_into('<H', actor_raw, 4, 1000)
    if want_hit: actor_raw[26] = 0
    seed = choose_seed(data, 0, actor_raw, want_hit)
    struct.pack_into('<I', data, 0x4eb2, seed)
    cpu.mem_write(0xd0000, bytes(data)); cpu.mem_write(0xd0000 + actor_pointer, bytes(actor_raw))
    before = current_snapshot(); messages = []; menu_refreshes = window_closes = 0
    call(9, 0x125a, [target_handle])
    after = current_snapshot()
    if actor not in native['heap'] or word(record(actor), 2) == 0:
        raise AssertionError(('target died during the controlled nonlethal attack', name))
    if menu_refreshes != 1 or window_closes != 1:
        raise AssertionError(('native two-handed weapon UI call count', name, menu_refreshes, window_closes))
    traces.append(dict(name=name, level=base_trace['level'], species=0, objectHandle=target_handle, actor=actor,
                       kind='hit' if want_hit else 'miss', seed=seed, sword=sword, secondary=offhand,
                       existingFloorItem=coin, before=before, after=after, texts=messages,
                       menuRefreshes=menu_refreshes, windowCloses=window_closes))

drop_traces = []
for name, existing_pile in (('empty tile', False), ('existing floor pile', True)):
    restore(base_state)
    messages = []
    data = bytearray(cpu.mem_read(0xd0000, 65536)); player = word(data, 0x4dea)
    bag = word(record(player), 108); item = word(record(bag), 43)
    x, y = data[0x4d1d], data[0x4d1c]
    coin = 0
    if existing_pile:
        call(14, 0x7c2, [32, 1, 18, 3]); coin = cpu.reg_read(UC_X86_REG_AX)
        if not coin: raise AssertionError('Native coin factory rejected the existing-pile setup.')
        call(9, 0x17f8, [x, y, coin])
    before = current_snapshot(); before['nextHandle'] = native['next_handle']
    cell = 0xce2 + (y * 64 + x) * 3
    index = cpu.mem_read(0xd0000 + cell + 2, 1)[0]
    map_handle = word(cpu.mem_read(0xd0000 + 0x4960 + index * 2, 2), 0) if index else 0
    floor = word(record(map_handle), 2) if map_handle else 0
    if not floor:
        call(6, 0x07d0, [x, y]); floor = cpu.reg_read(UC_X86_REG_AX)
    if not floor: raise AssertionError(('Native floor-list factory failed', name))
    call(14, 0x6d4, [0xffff, bag, item])
    call(14, 0x162, [1, 0xffff, floor, item])
    if cpu.reg_read(UC_X86_REG_AX) != 1:
        raise AssertionError(('Native floor append rejected the selected bag item', name))
    call(12, 0x10b8, [100, 0]); elapsed = cpu.reg_read(UC_X86_REG_AX)
    call(12, 0x0bb0, [0, elapsed])
    after = current_snapshot(); after['nextHandle'] = native['next_handle']
    drop_traces.append(dict(name=name, item=item, source=bag, floor=floor, existingFloorItem=coin,
                            actionUnits=100, elapsed=elapsed, before=before, after=after, texts=messages))

segments_to_hash = [(8, 0x125a, 0x1370), (8, 0x17f8, 0x1867), (5, 0x07d0, 0x0856),
                    (13, 0x0162, 0x0326), (13, 0x06d4, 0x07c1), (13, 0x0066, 0x00a6),
                    (13, 0x00a8, 0x00ef), (11, 0x10b8, 0x10f8), (11, 0x0bb0, 0x0f51)]
ranges = [dict(segment=number + 1, start=start, endExclusive=end,
               sha256=hashlib.sha256(segments[number]['original'][start:end]).hexdigest())
          for number, start, end in segments_to_hash]
fixture = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(), ranges=ranges, traces=traces, itemDrops=drop_traces,
               limits=['Native1040:125a checks the equipped weapon subtype, removes slot7 through1068:06d4, drops through1040:17f8/1028:07d0, then continues the original hit/miss path. The map allocator, empty floor-container factory and unchecked0162 insertion run natively.',
                       'Two-Handed Sword and offhand Arrow are produced or transferred with native07c2/06d4/0162 calls. The second trace starts with a native coin pile on the player cell. Seeded native combat captures one miss and one nonlethal hit.',
                       'The itemDrops traces replay the observed inventory-window transaction core:1028:07d0 gets the player-cell floor list,1068:06d4 removes the bag item, checked1068:0162 appends it, and1058:10b8/0bb0 advance one100-unit action. The Win16 mouse-coordinate/message-pump dispatcher is not called.',
                       'Only menu refresh/window close and existing drawing/sound/status boundaries are presentation shims. Level3 generated Thief only; other player-attack species remain bounded by the current attack gates.'])
with gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/player-two-handed-sword-episode-1.json.gz', 'wt') as output:
    json.dump(fixture, output, separators=(',', ':'))
print(json.dumps(dict(cases=len(traces), names=[trace['name'] for trace in traces],
                      texts=[trace['texts'] for trace in traces], itemDrops=len(drop_traces),
                      dropElapsed=[trace['elapsed'] for trace in drop_traces], rangeCount=len(ranges)), indent=2))
