"""Execute the original drink-from-fountain command on bounded synthetic fountain states."""
import contextlib, copy, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import UC_X86_REG_SP

root = Path(__file__).resolve().parents[2]
setup = Path(__file__).with_name('check_dungeon_item_population.py')
setup_source = setup.read_text().split('memory=bytes(cpu.mem_read(0,0x100000))')[0]
exec(compile(setup_source, str(setup), 'exec'))
source_bytes = (root / 'castwind/castle1/CASTLE1.EXE').read_bytes()
native = hook.__globals__
base_memory = bytes(cpu.mem_read(0, 0x100000))
base_heap = copy.deepcopy(native['heap'])
base_next_handle = native['next_handle']

def pointer_for(size):
    occupied = [(pointer, pointer + length) for pointer, length in native['heap'].values()]
    for pointer in range(0xa000, 0xe000 - size, 16):
        if all(pointer + size <= start or pointer >= end for start, end in occupied):
            return pointer
    raise AssertionError(('no free logical heap pointer', size))

def random_roll(seed, bound):
    seed = (seed * 69069 + 1) & 0xffffffff
    return seed, ((seed >> 16) * bound) >> 16

def find_seed(low):
    for seed in range(1, 1000000):
        state, value = random_roll(seed, 100)
        if (value <= 33) == low:
            return seed, value
    raise AssertionError('no fountain seed')

def find_seed_for(bounds, low):
    for seed in range(1, 1000000):
        state = seed
        for bound in bounds:
            state, value = random_roll(state, bound)
        if (value <= 33) == low:
            return seed, value
    raise AssertionError('no fountain seed for summon RNG order')

def find_trap_seed(remove):
    for seed in range(1, 1000000):
        state, near_far = random_roll(seed, 100)
        state, farther = random_roll(state, 100)
        state, depletion = random_roll(state, 100)
        if near_far > 2 and farther <= 4 and (depletion <= 33) == remove:
            return seed, [near_far, farther, depletion]
    raise AssertionError('no fountain seed for trap RNG order')

def snapshot():
    return dict(nextHandle=native['next_handle'], data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                records={str(handle): bytes(cpu.mem_read(0xd0000 + pointer, size)).hex()
                         for handle, (pointer, size) in sorted(native['heap'].items())})

graphics = segments[20]['original']
terrain_for = {category: next(tile for tile in range(256) if graphics[0x10f + tile * 4] == category)
               for category in (5, 9)}
terrain_for[11] = next(tile for tile in range(256) if graphics[0x10f + tile * 4] == 11)
terrain_for[0] = next(tile for tile in range(256) if graphics[0x10f + tile * 4] not in (5, 9))
seed_high, roll_high = find_seed(False)
seed_low, roll_low = find_seed(True)
height, width = struct.unpack_from('<2H', base_memory, 0xd0480)
blocked_terrain = next(tile for tile in range(256) if not (graphics[0x10e + tile * 4] & 0x80))
open_terrain = next(tile for tile in range(256) if graphics[0x10e + tile * 4] & 0x80)
summon_adjacent_seed, summon_adjacent_roll = find_seed_for([6, 6, 100, 10, 100], False)
summon_fallback_seed, summon_fallback_roll = find_seed_for([height, width, 6, 6, 100, 10, 100], True)
summon_no_safe_seed, summon_no_safe_roll = find_seed_for([height, width, 100], False)
trap_remains_seed, trap_remains_values = find_trap_seed(False)
trap_removed_seed, trap_removed_values = find_trap_seed(True)
cases = [
    dict(name='category5-clairvoyance-target-remains', category=5, object=True, subtype=4, seed=0x12345678, health=50, maximum=100, flags5=0, target=(10, 10)),
    dict(name='category5-clairvoyance-target-removed', category=5, object=True, subtype=4, seed=1, health=50, maximum=100, flags5=0, target=(10, 10)),
    dict(name='category5-clairvoyance-cancel', category=5, object=True, subtype=4, seed=0x12345678, health=50, maximum=100, flags5=0, cancelTarget=True),
    dict(name='ordinary-terrain', category=0, object=False, subtype=0, seed=0x12345678, health=1, maximum=100, flags5=0),
    dict(name='empty-ground-fountain', category=5, object=False, subtype=0, seed=0x12345678, health=1, maximum=100, flags5=0),
    dict(name='empty-water-fountain-object', category=9, object=True, subtype=0, seed=0x12345678, health=1, maximum=100, flags5=0),
    dict(name='category5-type32-damage-remains', category=5, object=True, subtype=3, seed=seed_high, health=50, maximum=100, flags5=0),
    dict(name='category9-type32-damage-resistant-removed', category=9, object=True, subtype=3, seed=seed_low, health=50, maximum=100, flags5=0, resistance8=1),
    dict(name='category9-rune-of-return-remains', category=9, object=True, subtype=4, seed=0x6a09e667, health=50, maximum=100, flags5=0),
    dict(name='category9-clairvoyance-target-remains', category=9, object=True, subtype=5, seed=0x12345678, health=50, maximum=100, flags5=0, target=(10, 10)),
    dict(name='category5-type32-damage-lethal', category=5, object=True, subtype=3, seed=seed_high, health=5, maximum=100, flags5=0),
    dict(name='category5-speed-increase-remains', category=5, object=True, subtype=9, seed=seed_high, health=50, maximum=100, flags5=0),
    dict(name='healing-fountain-remains', category=5, object=True, subtype=1, seed=seed_high, health=1, maximum=100, flags5=0),
    dict(name='healing-fountain-removed', category=5, object=True, subtype=1, seed=seed_low, health=98, maximum=100, flags5=0),
    dict(name='water-healing-fountain-removed', category=9, object=True, subtype=1, seed=seed_low, health=1, maximum=20, flags5=0),
    dict(name='category5-medium-healing-minimum-remains', category=5, object=True, subtype=8, seed=seed_high, health=1, maximum=20, flags5=0),
    dict(name='category9-medium-healing-capped-removed', category=9, object=True, subtype=9, seed=seed_low, health=95, maximum=100, flags5=0),
    dict(name='category5-poison-cure-remains', category=5, object=True, subtype=2, seed=seed_high, health=50, maximum=100, flags5=0,
         slow=[(4, 32, 1, 0, 0), (7, 32, 2, 0, 0)], fast=[(3, 32, 3, 0, 0)]),
    dict(name='category5-poison-cure-removed', category=5, object=True, subtype=2, seed=seed_low, health=50, maximum=100, flags5=0,
         slow=[(4, 32, 1, 0, 0)], fast=[(3, 32, 3, 0, 0)]),
    dict(name='category5-poison-cure-empty-queues', category=5, object=True, subtype=2, seed=seed_high, health=50, maximum=100, flags5=0),
    dict(name='healing-fountain-with-other-state', category=5, object=True, subtype=1, seed=seed_low, health=50, maximum=100, flags5=4),
    dict(name='category9-thief-summon-adjacent-remains', category=9, object=True, subtype=2, seed=summon_adjacent_seed,
         health=50, maximum=100, flags5=0, mapScenario='adjacent'),
    dict(name='category9-thief-summon-closed-door-no-safe-cell', category=9, object=True, subtype=2, seed=summon_no_safe_seed,
         health=50, maximum=100, flags5=0, mapScenario='closed-door-no-safe'),
    dict(name='category9-thief-summon-fallback-removed', category=9, object=True, subtype=2, seed=summon_fallback_seed,
         health=50, maximum=100, flags5=0),
    dict(name='category9-thief-summon-no-safe-cell', category=9, object=True, subtype=2, seed=summon_no_safe_seed,
        health=50, maximum=100, flags5=0, mapScenario='no-safe'),
    dict(name='category5-reveals-objects-remains', category=5, object=True, subtype=6, seed=seed_high,
        health=50, maximum=100, flags5=0, revealObject=True),
    dict(name='category9-reveals-objects-removed', category=9, object=True, subtype=7, seed=seed_low,
        health=50, maximum=100, flags5=0, revealObject=True),
    dict(name='category5-reveals-traps-remains', category=5, object=True, subtype=7, seed=trap_remains_seed,
        health=50, maximum=100, flags5=0, trapReveal=True, trapCells=[[15, 24, 16], [15, 26, 16], [15, 27, 16]]),
    dict(name='category5-reveals-traps-removed', category=5, object=True, subtype=7, seed=trap_removed_seed,
        health=50, maximum=100, flags5=0, trapReveal=True, trapCells=[[15, 24, 16], [15, 26, 16], [15, 27, 16]]),
    dict(name='category9-reveals-traps-remains', category=9, object=True, subtype=8, seed=trap_remains_seed,
        health=50, maximum=100, flags5=0, trapReveal=True, trapCells=[[15, 24, 16], [15, 26, 16], [15, 27, 16]]),
    dict(name='category9-reveals-traps-removed', category=9, object=True, subtype=8, seed=trap_removed_seed,
        health=50, maximum=100, flags5=0, trapReveal=True, trapCells=[[15, 24, 16], [15, 26, 16], [15, 27, 16]]),
    dict(name='category9-detects-monsters-remains', category=9, object=True, subtype=6, seed=seed_high,
        health=50, maximum=100, flags5=0, detectMonsters=True),
    dict(name='category9-detects-monsters-removed', category=9, object=True, subtype=6, seed=seed_low,
        health=50, maximum=100, flags5=0, detectMonsters=True),
    dict(name='category9-detects-monsters-active-count-remains', category=9, object=True, subtype=6, seed=seed_high,
        health=50, maximum=100, flags5=0, detectMonsters=True, detectCounter=1),
    dict(name='category5-detects-monsters-remains', category=5, object=True, subtype=5, seed=seed_high,
        health=50, maximum=100, flags5=0, detectMonsters=True),
]

active_random_bounds = []
active_searches = []
cursor_pos = (0, 0)
def fountain_hook(cpu, address, size, user):
    global cursor_pos
    sp = cpu.reg_read(UC_X86_REG_SP)
    if address == segments[11]['address'] + 0x314:
        sp = cpu.reg_read(UC_X86_REG_SP)
        active_random_bounds.append(struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0])
    if address == segments[11]['address'] + 0x62a:
        active_searches.append('adjacent')
    if address == segments[11]['address'] + 0x724:
        active_searches.append('fallback')
    if address in stubs:
        module, ordinal = stubs[address]
        if module == 3:
            if ordinal == 17:
                pointer, segment = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
                cpu.mem_write((segment << 4) + pointer, struct.pack('<2h', *cursor_pos)); ret(4, 1); return
            if ordinal in (18, 19, 104, 22, 28, 29, 69, 70, 158):
                purge = {18: 2, 19: 0, 104: 2, 22: 2, 28: 6, 29: 6, 69: 2, 70: 0, 158: 4}[ordinal]
                ret(purge, 0 if ordinal == 22 else 1); return
        if module == 2 and ordinal == 54:
            ret(8, 0); return
    if address in stubs and stubs[address] == (3, 1):
        words = struct.unpack('<5H', cpu.mem_read(0xd0000 + sp + 4, 10))
        text_pointer = (words[2] << 4) + words[3]
        text = bytes(cpu.mem_read(text_pointer, 256)).split(b'\0')[0].decode('latin1')
        messages.append(dict(kind='modal', text=text))
        ret(10, 0)
        return
    if address == segments[9]['address'] + 0xca:
        sp = cpu.reg_read(UC_X86_REG_SP); mode, pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
        text = bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0')[0].decode('latin1')
        messages.append(dict(kind='text', mode=mode, text=text)); ret(4); return
    if address == segments[9]['address'] + 0x298:
        sp = cpu.reg_read(UC_X86_REG_SP); mode, text_id = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
        messages.append(dict(kind='id', mode=mode, id=text_id)); ret(4); return
    presentation = {segments[9]['address'] + 0x57e: 2, segments[21]['address'] + 0x2470: 2,
                    segments[0]['address'] + 0x1e2e: 2, segments[21]['address'] + 0x2096: 6}
    if address in presentation:
        ret(presentation[address]); return
    if address in stubs and stubs[address][0] == 1 and stubs[address][1] == 7:
        sp = cpu.reg_read(UC_X86_REG_SP); handle = struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0]
        native['heap'].pop(handle, None); ret(2); return
    dungeon_hook(cpu, address, size, user)

store_hook.__globals__['hook'] = fountain_hook
traces = []
for case in cases:
    cpu.mem_write(0, base_memory)
    native['heap'].clear(); native['heap'].update(copy.deepcopy(base_heap)); native['next_handle'] = base_next_handle
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    x, y = 15, 15
    cell = 0xce2 + (y * 64 + x) * 3
    data[0x4d1c:0x4d1e] = bytes((y, x))
    if case.get('target') or case.get('cancelTarget'):
        struct.pack_into('<H', data, 0x5ae, 0xffff)
    if case.get('mapScenario') in ('no-safe', 'closed-door-no-safe'):
        for map_y in range(height):
            for map_x in range(width): data[0xce2 + (map_y * 64 + map_x) * 3] = blocked_terrain
        if case.get('mapScenario') == 'closed-door-no-safe':
            door_cell = 0xce2 + ((y - 1) * 64 + x) * 3
            data[door_cell] = 16; data[door_cell + 1] = 0; data[door_cell + 2] = 0
    elif case.get('mapScenario') == 'adjacent':
        for dx, dy in ((0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)):
            map_cell = 0xce2 + ((y + dy) * 64 + x + dx) * 3
            data[map_cell] = blocked_terrain
            data[map_cell + 2] = 0
        north_cell = 0xce2 + ((y - 1) * 64 + x) * 3
        data[north_cell] = 16 if case.get('mapScenario') == 'closed-door' else open_terrain
        data[north_cell + 1] = 0
    data[cell] = terrain_for[case['category']]
    data[cell + 1] = 0
    data[cell + 2] = 0
    if case.get('detectCounter') is not None:
        struct.pack_into('<h', data, 0x4942, case['detectCounter'])
    for trap_x, trap_y, trap_flags in case.get('trapCells', []):
        trap_cell = 0xce2 + (trap_y * 64 + trap_x) * 3
        data[trap_cell] = terrain_for[11]
        data[trap_cell + 1] = trap_flags
        data[trap_cell + 2] = 0
    revealed_index = 0; revealed_cell = None
    if case.get('revealObject'):
        target_x, target_y = 1, 1
        target_cell = 0xce2 + (target_y * 64 + target_x) * 3
        assert data[target_cell + 2] == 0 and (target_x, target_y) != (x, y)
        data[target_cell] = open_terrain; data[target_cell + 1] = 0
        revealed_cell = target_y * 64 + target_x
    struct.pack_into('<H', data, 0x4cfc, case['health'])
    struct.pack_into('<H', data, 0x4cfe, case['maximum'])
    if 'resistance8' in case: struct.pack_into('<h', data, 0x4928, case['resistance8'])
    struct.pack_into('<I', data, 0x4eb2, case['seed'])
    object_index = 0; object_pointer = 0; heap_writes = []
    if case['object']:
        object_index = next(index for index in range(1, 256) if struct.unpack_from('<H', data, 0x4960 + index * 2)[0] == 0)
        handle = native['next_handle']; native['next_handle'] += 2
        object_pointer = pointer_for(8); native['heap'][handle] = (object_pointer, 8)
        object_raw = bytes((0, 0, 0, 0, case['subtype'], case['flags5'], 0, 0))
        heap_writes.append((object_pointer, object_raw))
        struct.pack_into('<H', data, handle, object_pointer)
        struct.pack_into('<H', data, 0x4960 + object_index * 2, handle); data[cell + 2] = object_index
    if case.get('revealObject'):
        revealed_index = next(index for index in range(1, 256) if struct.unpack_from('<H', data, 0x4960 + index * 2)[0] == 0)
        handle = native['next_handle']; native['next_handle'] += 2
        object_pointer = pointer_for(8); native['heap'][handle] = (object_pointer, 8)
        object_raw = struct.pack('<HHBBH', 0, struct.unpack_from('<H', data, 0x4dea)[0], 0, 0, 0)
        heap_writes.append((object_pointer, object_raw))
        struct.pack_into('<H', data, handle, object_pointer)
        struct.pack_into('<H', data, 0x4960 + revealed_index * 2, handle)
        data[0xce2 + revealed_cell * 3 + 2] = revealed_index
    for key, offset in (('slow', 0x504), ('fast', 0x506)):
        effects = case.get(key, [])
        if effects:
            capacity = len(effects); raw = bytearray(4 + capacity * 10)
            struct.pack_into('<HH', raw, 0, len(effects), capacity)
            for index, effect in enumerate(effects): struct.pack_into('<5H', raw, 4 + index * 10, *effect)
            handle = native['next_handle']; native['next_handle'] += 2
            pointer = pointer_for(len(raw)); native['heap'][handle] = (pointer, len(raw))
            struct.pack_into('<H', data, handle, pointer); struct.pack_into('<H', data, offset, handle)
            heap_writes.append((pointer, bytes(raw)))
    cpu.mem_write(0xd0000, bytes(data))
    for pointer, raw in heap_writes: cpu.mem_write(0xd0000 + pointer, raw)
    if case.get('target') or case.get('cancelTarget'):
        cpu.mem_write(0xd412c, struct.pack('<2H', 48 * 32, 40 * 32))
    before = snapshot(); messages = []; active_random_bounds = []; active_searches = []
    call(18, 0x2134, [])
    start_messages = messages.copy()
    pending = snapshot() if case.get('target') or case.get('cancelTarget') else None
    if case.get('target'):
        cursor_pos = (case['target'][0] * 32 + 16, case['target'][1] * 32 + 16)
        call(22, 0x332, [])
    elif case.get('cancelTarget'):
        call(8, 0x4a4, [21])
    target_messages = messages[len(start_messages):]
    after = snapshot()
    final_state = struct.unpack_from('<I', bytes.fromhex(after['data']), 0x4eb2)[0]
    state = case['seed']; random_values = []
    for bound in active_random_bounds:
        state, value = random_roll(state, bound); random_values.append(value)
    assert state == final_state, (case['name'], active_random_bounds, hex(state), hex(final_state))
    if case['name'] == 'category5-medium-healing-minimum-remains':
        assert random_values == [roll_high] and random_values[-1] > 33
    if case['name'] == 'category9-medium-healing-capped-removed':
        assert random_values == [roll_low] and random_values[-1] <= 33
    if case.get('subtype') == 2 and case['category'] == 9:
        expected_searches = ['adjacent'] if case.get('mapScenario') == 'adjacent' else ['adjacent', 'fallback']
        assert active_searches == expected_searches, (case['name'], active_searches)
        expected_bounds = ([height, width, 100] if case.get('mapScenario') in ('no-safe', 'closed-door-no-safe') else
                           ([6, 6, 100, 10, 100] if case.get('mapScenario') == 'adjacent' else
                            [height, width, 6, 6, 100, 10, 100]))
        assert active_random_bounds == expected_bounds, (case['name'], active_random_bounds, expected_bounds)
    if case.get('mapScenario') == 'closed-door-no-safe':
        door_cell = 0xce2 + ((y - 1) * 64 + x) * 3
        before_data = bytes.fromhex(before['data']); after_data = bytes.fromhex(after['data'])
        assert before_data[door_cell] == 16 and after_data[door_cell] == 16 and \
            len(before['records']) == len(after['records']) and messages == [{'kind': 'modal', 'text': 'No space'}], (
            case['name'], before_data[door_cell], after_data[door_cell])
    if case.get('trapReveal'):
        assert active_random_bounds == [100, 100, 100], (case['name'], active_random_bounds)
        assert random_values[0] > 2 and random_values[1] <= 4, (case['name'], random_values)
        assert (random_values[-1] <= 33) == case['name'].endswith('removed'), (case['name'], random_values)
    trace = dict(**case, x=x, y=y, terrain=terrain_for[case['category']], objectIndex=object_index,
                       revealedObjectIndex=revealed_index, revealedCell=revealed_cell,
                       roll=random_values[-1] if random_values and active_random_bounds[-1] == 100 else None,
                       randomBounds=active_random_bounds, randomValues=random_values, searches=active_searches,
                       before=before, after=after, messages=messages)
    if pending is not None:
        trace.update(pending=pending, startMessages=start_messages, targetMessages=target_messages)
    traces.append(trace)

result = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
              commandSha256=hashlib.sha256(segments[17]['original'][0x2134:0x2334]).hexdigest(),
              category9HealingEntry=segments[17]['original'][0x2335 + 9:0x2335 + 18].hex(),
              category9MediumHealingEntry=segments[17]['original'][0x2335 + 9 * 9:0x2335 + 10 * 9].hex(),
              category9SummonEntry=segments[17]['original'][0x2335 + 18:0x2335 + 27].hex(),
              category5HealingEntry=segments[17]['original'][0x2428 + 9:0x2428 + 18].hex(),
              category5MediumHealingEntry=segments[17]['original'][0x2428 + 8 * 9:0x2428 + 9 * 9].hex(),
              category5SpeedEntry=segments[17]['original'][0x2428 + 9 * 9:0x2428 + 10 * 9].hex(),
              category5PoisonCureEntry=segments[17]['original'][0x2428 + 18:0x2428 + 27].hex(),
              category9Type32Entry=segments[17]['original'][0x2335 + 27:0x2335 + 36].hex(),
              category9RuneOfReturnEntry=segments[17]['original'][0x2335 + 36:0x2335 + 45].hex(),
              category9ClairvoyanceEntry=segments[17]['original'][0x2335 + 45:0x2335 + 54].hex(),
              category5Type32Entry=segments[17]['original'][0x2428 + 27:0x2428 + 36].hex(),
              category5ObjectRevealEntry=segments[17]['original'][0x2428 + 54:0x2428 + 63].hex(),
              category9ObjectRevealEntry=segments[17]['original'][0x2335 + 63:0x2335 + 72].hex(),
              category5TrapRevealEntry=segments[17]['original'][0x2428 + 63:0x2428 + 72].hex(),
              category5MonsterDetectionEntry=segments[17]['original'][0x2428 + 45:0x2428 + 54].hex(),
              category9MonsterDetectionEntry=segments[17]['original'][0x2335 + 54:0x2335 + 63].hex(),
              traces=traces,
                      limits=['Actual1088:2134,1080:070a,10a8:07b4 and1090:0332/Escape targeting execute; type100 healing, type32 damage, type120 poison cure, type60 timed speed, type127 Rune of Return, category9/subtype2 Thief summoning, type105/parameter1 object reveal, parameter6 Clairvoyance, parameter8 monster detection and parameter9 trap detection use original instructions. Messages and no-safe-place modal are captured; USER cursor/window calls, animation, sound and Windows drawing are shims.',
                      'Synthetic bounded maps exercise all active subtype1..9 rows on terrain categories5/9, Clairvoyance target and Escape, fountain depletion before target input, type32 damage/cleanup, Rune/speed insertion, Thief adjacent/fallback/no-safe searches, object/trap reveal and far-trap RNG, monster detection and no-safe-cell modal. System-menu dispatch and Windows rendering are not claimed.'])
with gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/fountain-drink-episode-1.json.gz', 'wt') as output:
    json.dump(result, output, separators=(',', ':'))
print(json.dumps(dict(cases=len(traces), rolls=[(trace['name'], trace['roll']) for trace in traces],
                      randomBounds=[(trace['name'], trace['randomBounds']) for trace in traces],
                      searches=[(trace['name'], trace['searches']) for trace in traces],
                      messages=[trace['messages'] for trace in traces]), indent=2))
