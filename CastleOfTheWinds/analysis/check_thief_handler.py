"""Run native1090:1140 Thief turns, theft, escape and cooldown cleanup."""
import contextlib, copy, gzip, hashlib, io, json, os, runpy, struct
from pathlib import Path
from unicorn.x86_const import UC_X86_REG_SP

with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({key: value for key, value in env.items() if not key.startswith('__')})

native = hook.__globals__
previous_hook = store_hook.__globals__['hook']

def pointer_for(size, excluded=0):
    occupied = [(pointer, pointer + length) for handle, (pointer, length) in native['heap'].items() if handle != excluded]
    for pointer in range(0xa000, 0xe000 - size, 16):
        if all(pointer + size <= start or pointer >= end for start, end in occupied):
            return pointer
    raise AssertionError(('no free logical heap pointer', size))

def thief_hook(cpu, address, size, user):
    if address in stubs and stubs[address][0] == 1:
        ordinal = stubs[address][1]
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = 0xd0000 + sp + 4
        if ordinal == 5:
            length, flags = struct.unpack('<HH', cpu.mem_read(args, 4))
            assert flags == 0x42 and 0 < length <= 512
            handle = native['next_handle']; native['next_handle'] += 2
            pointer = pointer_for(length)
            native['heap'][handle] = (pointer, length)
            cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
            cpu.mem_write(0xd0000 + pointer, bytes(length))
            ret(4, handle)
            return
        if ordinal == 6:
            flags, length, handle = struct.unpack('<HHH', cpu.mem_read(args, 6))
            assert flags == 0x42 and 0 < length <= 512 and handle in native['heap']
            old_pointer, old_length = native['heap'][handle]
            pointer = pointer_for(length, handle)
            old = bytes(cpu.mem_read(0xd0000 + old_pointer, min(old_length, length)))
            cpu.mem_write(0xd0000 + pointer, old + bytes(length - len(old)))
            native['heap'][handle] = (pointer, length)
            cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
            ret(6, handle)
            return
        if ordinal == 7:
            handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
            if handle in native['heap']:
                del native['heap'][handle]
                ret(2)
                return
    previous_hook(cpu, address, size, user)

store_hook.__globals__['hook'] = thief_hook

events, texts, theft_calls, escapes, forwards = [], [], [], [], []
def capture_hook(cpu, address, size, user):
    if address == segments[18]['address'] + 0x2d98: theft_calls.append(address)
    if address == segments[18]['address'] + 0x27de: escapes.append(address)
    if address == segments[18]['address'] + 0x874: forwards.append(address)
    if address == segments[9]['address'] + 0xca:
        sp = cpu.reg_read(UC_X86_REG_SP)
        _, pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
        texts.append(bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0')[0].decode('latin1'))
        ret(4)
        return
    if address == segments[7]['address'] + 0x4c4:
        events.append(dict(kind='item-menu'))
        ret(0)
        return
    if address == segments[7]['address'] + 0x9dc:
        sp = cpu.reg_read(UC_X86_REG_SP)
        events.append(dict(kind='container-menu-close', handle=struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0]))
        ret(2)
        return
    if address in stubs and stubs[address] == (3, 157):  # GETMENU: presentation-only item menu
        ret(2, 0x2cf0)
        return
    if address in stubs and stubs[address] == (3, 159):  # GETSUBMENU
        ret(4, 0)
        return
    if address in stubs and stubs[address] == (3, 151):  # CREATEMENU: suppress the transient item menu
        ret(0, 0)
        return
    presentation = {segments[20]['address'] + 0x1418: 6, segments[20]['address'] + 0x1326: 6,
                    segments[9]['address'] + 0x57e: 2, segments[0]['address'] + 0x1e2e: 2}
    if address in presentation:
        sp = cpu.reg_read(UC_X86_REG_SP); count = presentation[address]
        events.append(dict(kind='presentation', address=address,
                           args=bytes(cpu.mem_read(0xd0000 + sp + 4, count)).hex()))
        ret(count)
        return
    thief_hook(cpu, address, size, user)

store_hook.__globals__['hook'] = capture_hook
memory = bytes(cpu.mem_read(0, 0x100000))
initial_heap = copy.deepcopy(native['heap'])
initial_next_handle = native['next_handle']
actor = result['actors'][0]['handle']
template_data = segments[19]['original']
template_pointer = struct.unpack_from('<H', template_data, 0xa96)[0]
template = bytes(template_data[template_pointer:template_pointer + 34 + template_data[template_pointer + 18] * 4])
assert template[1] == 0 and template[18] == 1

def word(offset):
    return struct.unpack('<H', cpu.mem_read(0xd0000 + offset, 2))[0]

def put_word(offset, value):
    cpu.mem_write(0xd0000 + offset, struct.pack('<H', value))

def raw_record(handle):
    pointer, length = native['heap'][handle]
    return bytes(cpu.mem_read(0xd0000 + pointer, length))

def write_record(handle, raw):
    pointer, length = native['heap'][handle]
    assert len(raw) == length
    cpu.mem_write(0xd0000 + pointer, bytes(raw))

def snapshot():
    return dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                records={str(handle): raw_record(handle).hex() for handle in sorted(native['heap'])},
                nextHandle=native['next_handle'])

def player_slot(index):
    player = word(0x4dea)
    pointer, _ = native['heap'][player]
    return struct.unpack('<H', cpu.mem_read(0xd0000 + pointer + 43 + index * 5, 2))[0]

def set_player_slot(index, handle):
    player = word(0x4dea)
    pointer, _ = native['heap'][player]
    cpu.mem_write(0xd0000 + pointer + 43 + index * 5, struct.pack('<H', handle))

def add_player_coins(values):
    wallet = player_slot(14)
    for denomination, quantity in enumerate(values, 1):
        if not quantity: continue
        call(14, 0, [1]); temporary = cpu.reg_read(UC_X86_REG_AX)
        call(15, 0x20d8, [quantity & 0xffff, quantity >> 16, denomination, temporary])
        call(14, 0x179a, [wallet, temporary])
        assert cpu.reg_read(UC_X86_REG_AX) == 1
        call(14, 0x66, [temporary])

def fresh_thief():
    cpu.mem_write(0, memory)
    native['heap'].clear(); native['heap'].update(copy.deepcopy(initial_heap))
    native['next_handle'] = initial_next_handle
    slot, length = native['heap'][actor]
    original = bytes(cpu.mem_read(0xd0000 + slot, length))
    raw = bytearray(template)
    raw[22:24] = original[22:24]
    raw[28:30] = original[28:30]
    native['heap'][actor] = (slot, len(raw))
    cpu.mem_write(0xd0000 + slot, bytes(raw))
    cpu.mem_write(0xd4eb2, struct.pack('<I', 0x12345678))
    call(19, 0x7a4, [0, 0, 0, 0, actor])
    assert raw_record(actor)[1] == 0 and word(0x4eba) != 0
    return bytes(cpu.mem_read(0, 0x100000)), copy.deepcopy(native['heap']), native['next_handle']

base_memory, base_heap, base_next = fresh_thief()
origin_raw = raw_record(actor)
origin = (origin_raw[23], origin_raw[22])
assert 0 <= origin[0] < 48 and 0 <= origin[1] < 40
wallet = player_slot(14)

schedule = [
    dict(name='asleep-stays-inactive', flags=0, state=0, due=True, distance=1, wake=0, branch='wake'),
    dict(name='wake-and-steal-item', flags=0, state=0, due=True, distance=1, wake=1, branch='item'),
    dict(name='steal-nested-item', flags=1, state=0, due=True, distance=1, branch='nested'),
    dict(name='steal-coins', flags=1, state=0, due=True, distance=1, branch='coins', coins=[1000, 50, 1, 0]),
    dict(name='steal-small-coin-balances', flags=1, state=0, due=True, distance=1, branch='coins', coins=[1, 9, 10, 199], charisma=0),
    dict(name='steal-capped-coin-balances', flags=1, state=0, due=True, distance=1, branch='coins', coins=[1999, 2000, 2001, 2010], charisma=100),
    dict(name='failed-item-theft', flags=1, state=0, due=True, distance=1, branch='empty'),
    dict(name='escape-and-arm-cooldown', flags=1, state=1, due=True, distance=1, branch='escape'),
    dict(name='escape-fallback-to-origin', flags=1, state=1, due=True, distance=1, branch='escape-origin'),
    dict(name='escape-fallback-to-player', flags=1, state=1, due=True, distance=1, branch='escape-player'),
    dict(name='escape-fallback-to-active-entity', flags=1, state=1, due=True, distance=1, branch='escape-actor'),
    dict(name='cooldown-tick', flags=1, state=3, timer=2, due=True, distance=3, branch='tick'),
    dict(name='cooldown-expiry-frees-loot', flags=1, state=3, timer=1, due=True, distance=3, branch='expire'),
    dict(name='cooldown-expiry-preserves-nonpurse-first-slot', flags=1, state=3, timer=1, due=True, distance=3, branch='expire-no-purse'),
    dict(name='not-due-catches-up', flags=1, state=0, due=False, distance=3, branch='clock'),
    dict(name='ordinary-ai-forward', flags=1, state=1, due=True, distance=3, branch='forward'),
]

def draw(state, bound):
    state = (state * 69069 + 1) & 0xffffffff
    return ((state >> 16) * bound) >> 16, state

def seed_for(sequence):
    state = 0x13000000
    while True:
        candidate = state
        for bound, expected in sequence:
            value, candidate = draw(candidate, bound)
            if value != expected: break
        else: return state
        state += 1

traces = []
for index, case in enumerate(schedule):
    cpu.mem_write(0, base_memory)
    native['heap'].clear(); native['heap'].update(copy.deepcopy(base_heap)); native['next_handle'] = base_next
    slot, length = native['heap'][actor]
    raw = bytearray(raw_record(actor))
    clock = 0x40000000 + index * 0x10000
    raw[10:12] = struct.pack('<H', case['flags'])
    raw[22:24] = bytes((origin[1], origin[0]))
    raw[26] = 7; raw[30] = case['state']; raw[31] = 0
    raw[32:34] = struct.pack('<H', case.get('timer', 0))
    raw[14:18] = struct.pack('<I', clock - 1 if case['due'] else clock + 1)
    write_record(actor, raw)

    player_x, player_y = origin[0] + case['distance'], origin[1] + case['distance']
    if case['distance'] == 1: player_x = origin[0] + 1; player_y = origin[1] + 1
    cpu.mem_write(0xd4d1c, bytes((player_y, player_x)))
    cpu.mem_write(0xd3cfa, struct.pack('<I', clock))
    cpu.mem_write(0xd4cfc, struct.pack('<H', 1000))
    cpu.mem_write(0xd0098, struct.pack('<H', 2))

    sequence = []
    if not (case['flags'] & 0x201) and case['distance'] < 4:
        if case.get('wake') is not None: sequence.append((2, case['wake']))
    if case['distance'] == 1 and case['due'] and ((case['flags'] & 1) or case.get('wake') == 1) and not (case['state'] & 1):
        if case['branch'] in ('item', 'nested', 'coins', 'empty'):
            sequence.append((2, 1))
            sequence.append((2, 0 if case['branch'] in ('item', 'nested', 'empty') else 1))
            if case['branch'] == 'nested': sequence.append((3, 1))
            if case['branch'] == 'coins': sequence.append((100, 99))
    if case['branch'].startswith('escape'): sequence.append((3, 0))

    if case['branch'] == 'item':
        assert player_slot(4) == 0
        weapon = player_slot(2)
        assert weapon != 0
        set_player_slot(2, 0); set_player_slot(4, weapon)
    elif case['branch'] == 'nested':
        assert player_slot(4) == 0
        bag = player_slot(13)
        bag_pointer, bag_length = native['heap'][bag]
        bag_raw = bytearray(cpu.mem_read(0xd0000 + bag_pointer, bag_length)); bag_raw[0] = 15
        cpu.mem_write(0xd0000 + bag_pointer, bytes(bag_raw))
        set_player_slot(13, 0); set_player_slot(4, bag)
    elif case['branch'] == 'coins':
        add_player_coins(case['coins'])
        cpu.mem_write(0xd4cef, bytes((case.get('charisma', 0),)))
        put_word(0x4d04, 20)
    elif case['branch'] == 'empty':
        assert player_slot(4) == 0
    if case['branch'] in ('expire', 'expire-no-purse'):
        inventory = struct.unpack_from('<H', raw_record(actor), 8)[0]
        loot = player_slot(2)
        assert inventory != 0 and loot != 0
        call(14, 0x6d4, [2, word(0x4dea), loot])
        call(14, 0x162, [0, 0xffff, inventory, loot])
        if case['branch'] == 'expire-no-purse':
            purse = struct.unpack_from('<H', raw_record(inventory), 43)[0]
            assert purse != 0 and raw_record(purse)[0:2] == bytes((16, 13))
            call(14, 0x6d4, [0xffff, inventory, purse])
            call(14, 0x66, [purse])

    if case['branch'].startswith('escape-'):
        target = (origin[0], origin[1]) if case['branch'] == 'escape-origin' else (player_x, player_y)
        if case['branch'] == 'escape-actor':
            target = None
            for candidate in result['actors']:
                other = candidate['handle']
                if other == actor: continue
                other_raw = raw_record(other)
                point = (other_raw[23], other_raw[22])
                if point != origin and point != (player_x, player_y):
                    target = point
                    break
            assert target is not None, 'no distinct native actor cell for fallback fixture'
        assert 0 <= target[0] < 48 and 0 <= target[1] < 40
        map_bytes = bytearray(cpu.mem_read(0xd0ce2, 0x3000))
        for y in range(40):
            for x in range(48): map_bytes[(y * 64 + x) * 3] = 2
        map_bytes[(target[1] * 64 + target[0]) * 3] = 1
        cpu.mem_write(0xd0ce2, bytes(map_bytes))

    seed = seed_for(sequence)
    cpu.mem_write(0xd4eb2, struct.pack('<I', seed))
    before = snapshot()
    events.clear(); texts.clear(); theft_calls.clear(); escapes.clear(); forwards.clear()
    call(19, 0x7a4, [0, 0, 0, 1, actor])
    activity = cpu.reg_read(UC_X86_REG_AX)
    after = snapshot()
    expected_theft = case['branch'] in ('item', 'nested', 'coins', 'empty')
    expected_escape = case['branch'].startswith('escape')
    expected_forward = case['branch'] in ('tick', 'expire', 'expire-no-purse', 'forward')
    assert bool(theft_calls) == expected_theft, case
    assert bool(escapes) == expected_escape, case
    assert bool(forwards) == expected_forward, case
    if case['branch'] == 'expire': assert loot not in native['heap']
    if case['branch'] == 'expire-no-purse': assert loot in native['heap']
    traces.append(dict(actor=actor, before=before, after=after, activity=activity, texts=texts[:], events=events[:],
                       theft=bool(theft_calls), escaped=bool(escapes), forwarded=bool(forwards),
                       scenario=dict(case, playerX=player_x, playerY=player_y, clock=clock, seed=seed,
                                     randomDraws=sequence, originX=origin[0], originY=origin[1])))

assert len(traces) == 16
path = root / 'CastleOfTheWinds/evidence/ghidra/entity-thief-handler-episode-1.json.gz'
temporary = path.with_name(path.name + '.tmp')
with gzip.open(temporary, 'wt') as output:
    json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(), traces=traces,
                   limits=['Actual1090:07a4/1140,1090:2d98 and1090:27de,1068:06d4/18c4/179a/0162/0066,1058:0724/1178,1090:18fe and original RNG execute on the constructed level2 state.',
                           'Three additional fallback traces leave exactly one traversable tile after the nine mode13 searches, then exercise native mode0 relocation onto the origin, player and another active actor cell.',
                           'The species0 template replaces an existing actor, then its original mode0 handler creates the purse. Currency is credited through original item helpers; the existing weapon/backpack is moved to player slot4 for item-selection fixtures.',
                           'Presentation/menu, sound and successful local-heap allocation boundaries are shimmed. Area6 generation remains outside the fixture and remains guarded.']),
              output, separators=(',', ':'))
os.replace(temporary, path)
print(json.dumps(dict(cases=len(traces), theft=sum(trace['theft'] for trace in traces), escapes=sum(trace['escaped'] for trace in traces),
                      forwarded=sum(trace['forwarded'] for trace in traces), activity=sum(trace['activity'] != 0 for trace in traces),
                      labels=[trace['scenario']['name'] for trace in traces]), indent=2))
