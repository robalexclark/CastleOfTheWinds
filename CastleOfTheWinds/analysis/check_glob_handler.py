"""Run native1090:0f48, floor-list absorption and the Glob's effect33 descriptor."""
import contextlib, copy, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({key: value for key, value in env.items() if not key.startswith('__')})

events, texts, forwarded, attacks, paralysis, special = [], [], [], [], [], []

def glob_hook(cpu, address, size, user):
    if address == segments[18]['address'] + 0x874: forwarded.append(address)
    if address == segments[18]['address'] + 0x2044:
        sp = cpu.reg_read(UC_X86_REG_SP)
        _, _, _, descriptor, _ = struct.unpack('<5H', cpu.mem_read(0xd0000 + sp, 10))
        attacks.append(bytes(cpu.mem_read(0xd0000 + descriptor, 4)).hex())
    if address == segments[18]['address'] + 0x224c: paralysis.append(address)
    if address == segments[18]['address'] + 0x1e62: special.append(address)
    if address == segments[9]['address'] + 0xca:
        sp = cpu.reg_read(UC_X86_REG_SP)
        mode, pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
        texts.append(bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0')[0].decode('latin1'))
        ret(4)
        return
    presentation = {segments[20]['address'] + 0x1418: 6, segments[20]['address'] + 0x1326: 6,
                    segments[9]['address'] + 0x57e: 2, segments[0]['address'] + 0x1e2e: 2}
    if address in presentation:
        sp = cpu.reg_read(UC_X86_REG_SP)
        count = presentation[address]
        events.append(dict(address=address, args=bytes(cpu.mem_read(0xd0000 + sp + 4, count)).hex()))
        ret(count)
        return
    if address == segments[11]['address'] + 0x1628:
        ret(8, 0)
        return
    story_hook(cpu, address, size, user)

store_hook.__globals__['hook'] = glob_hook
memory = bytes(cpu.mem_read(0, 0x100000))
initial_heap = copy.deepcopy(native['heap'])
initial_next_handle = native['next_handle']
actor = result['actors'][0]['handle']
code = segments[19]['original']
pointer = struct.unpack_from('<H', code, 0xa96 + 36 * 2)[0]
template = bytes(code[pointer:pointer + 34 + code[pointer + 18] * 4])
assert template[1] == 36 and template[18] == 1 and struct.unpack_from('<H', template, 8)[0] == 1

def word(address):
    return struct.unpack('<H', cpu.mem_read(address, 2))[0]

def draw(state, bound):
    state = (state * 69069 + 1) & 0xffffffff
    return ((state >> 16) * bound) >> 16, state

def seed_for(sequence):
    state = 0x13000000
    while True:
        candidate = state
        for bound, wanted in sequence:
            value, candidate = draw(candidate, bound)
            if value != wanted:
                break
        else:
            return state
        state += 1

objects_with_floor = [index for index in range(1, 256)
                      if word(0xd0000 + 0x4960 + index * 2) != 0
                      and word(0xd0000 + native['heap'][word(0xd0000 + 0x4960 + index * 2)][0] + 2) != 0]
assert objects_with_floor, 'expected an initialized map object with a floor-item list'
object_index = objects_with_floor[0]
object_handle = word(0xd0000 + 0x4960 + object_index * 2)
object_pointer, object_size = native['heap'][object_handle]
floor_list = word(0xd0000 + object_pointer + 2)
position = next((x, y) for y in range(64) for x in range(64)
                if cpu.mem_read(0xd0000 + 0xce4 + (y * 64 + x) * 3, 1)[0] == object_index)
assert position[0] + 2 < 48

def empty_inventory():
    handle = native['next_handle']
    native['next_handle'] += 2
    pointer = 0xa400
    raw = bytearray(45)
    raw[9] = 0x80
    struct.pack_into('<H', raw, 38, 1)
    struct.pack_into('<II', raw, 20, 0xffffffff, 0xffffffff)
    native['heap'][handle] = (pointer, len(raw))
    cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
    cpu.mem_write(0xd0000 + pointer, bytes(raw))
    return handle

schedule = [
    dict(name='acid-direct-absorption', flags=1, due=True, distance=1, wake=None, acid=0, suppressed=0, merge=False),
    dict(name='acid-merged-absorption', flags=1, due=True, distance=1, wake=None, acid=0, suppressed=0, merge=True),
    dict(name='acid-rng-fails', flags=1, due=True, distance=1, wake=None, acid=1, suppressed=0, merge=False),
    dict(name='queue-guard-suppresses-acid', flags=1, due=True, distance=1, wake=None, acid=0, suppressed=1, merge=False),
    dict(name='two-cell-absorption', flags=1, due=True, distance=2, wake=None, acid=None, suppressed=0, merge=False),
    dict(name='not-due-skips-absorption', flags=1, due=False, distance=1, wake=None, acid=None, suppressed=0, merge=False),
    dict(name='asleep-wakes-and-acid', flags=0, due=True, distance=1, wake=1, acid=0, suppressed=0, merge=False),
    dict(name='asleep-stays-inactive', flags=0, due=True, distance=1, wake=0, acid=None, suppressed=0, merge=False),
    dict(name='high-flag-does-not-bypass-wake', flags=0x80, due=True, distance=1, wake=0, acid=None, suppressed=0, merge=False),
    dict(name='bit9-does-not-block-wake', flags=0x200, due=True, distance=1, wake=1, acid=1, suppressed=0, merge=False),
]

def setup(case, clock):
    cpu.mem_write(0, memory)
    native['heap'].clear(); native['heap'].update(copy.deepcopy(initial_heap))
    native['next_handle'] = initial_next_handle
    slot, _ = native['heap'][actor]
    raw = bytearray(template)
    raw[28:30] = record(actor)[28:30]
    x, y = position
    raw[22], raw[23], raw[26] = y, x, 7
    struct.pack_into('<H', raw, 10, case['flags'])
    struct.pack_into('<I', raw, 14, clock - 1 if case['due'] else clock + 1)
    struct.pack_into('<H', raw, 8, empty_inventory() if case['merge'] else 0)
    cpu.mem_write(0xd0000 + slot, bytes(raw))
    native['heap'][actor] = (slot, len(raw))
    px = x + case['distance']
    cpu.mem_write(0xd4d1c, bytes((y, px)))
    cpu.mem_write(0xd4c60, struct.pack('<H', 1000))
    cpu.mem_write(0xd00a4, struct.pack('<H', 1))
    cpu.mem_write(0xd4cfc, struct.pack('<H', 1000))
    cpu.mem_write(0xd4d0e, struct.pack('<H', 0))
    cpu.mem_write(0xd4d28, bytes(0))
    cpu.mem_write(0xd0098, struct.pack('<H', 2))
    cpu.mem_write(0xd4944, struct.pack('<H', case['suppressed']))
    return slot

def snapshot():
    return dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                records={str(handle): record(handle).hex() for handle in sorted(native['heap'])},
                nextHandle=native['next_handle'])

traces = []
for index, case in enumerate(schedule):
    clock = 0x40000000 + index * 0x10000
    slot = setup(case, clock)
    sequences = []
    if not case['flags'] & 1:
        sequences.append((2, case['wake']))
    if case['distance'] == 1 and case['due'] and (case['flags'] & 1 or case['wake']):
        sequences.append((3, case['acid']))
        if case['acid'] == 0 and not case['suppressed']:
            sequences.append((100, 0))
    cpu.mem_write(0xd3cfa, struct.pack('<I', clock))
    seed = seed_for(sequences)
    cpu.mem_write(0xd4eb2, struct.pack('<I', seed))
    before = snapshot()
    events.clear(); texts.clear(); forwarded.clear(); attacks.clear(); paralysis.clear(); special.clear()
    call(19, 0x7a4, [0, 0, 0, 1, actor])
    activity = cpu.reg_read(UC_X86_REG_AX)
    after = snapshot()
    actor_after = bytes.fromhex(after['records'][str(actor)])
    acid = '01420001' in attacks
    if special: raise AssertionError((case, 'unexpected1090:1e62 path'))
    if case['name'] == 'acid-rng-fails' and (acid or not forwarded): raise AssertionError((case, 'RNG(3) nonzero should forward', attacks, forwarded))
    if case['name'] == 'not-due-skips-absorption' and word(0xd0000 + object_pointer + 2) != floor_list:
        raise AssertionError((case, 'not-due Glob absorbed floor contents'))
    if case['name'] in ('acid-direct-absorption', 'acid-merged-absorption', 'asleep-wakes-and-acid') and not acid:
        raise AssertionError((case, 'native acid branch was not entered'))
    if case['name'] == 'queue-guard-suppresses-acid' and acid:
        raise AssertionError((case, 'DS:4944 did not suppress acid'))
    traces.append(dict(actor=actor, before=before, after=after, activity=activity, texts=texts[:],
                       forwarded=bool(forwarded), acid=acid, effect33=acid,
                       attackDescriptors=attacks[:],
                       scenario=dict(case, playerX=position[0] + case['distance'], playerY=position[1], clock=clock),
                       actorStatus=actor_after[26]))

folder = root / 'CastleOfTheWinds/evidence/ghidra'
with gzip.open(folder / 'entity-glob-handler-episode-1.json.gz', 'wt') as output:
    output.write(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(), traces=traces,
                                 limits=['Actual1090:07a4/0f48,1090:2044/224c and1068:0572 execute for native floor-list direct assignment/merge and acid descriptors.',
                                         'Presentation/window calls are shimmed; RNG draws are seeded to exercise the recorded wake, acid and hit branches. The fixture compares the handler return, full data segment and every heap record.',
                                         'The queued 0x39/600 dispatch is checked at its native producer state; world-time dispatch remains covered by the shared scheduler recovery.']),
                        separators=(',', ':')) + '\n')
print(json.dumps(dict(cases=len(traces), acid=sum(row['acid'] for row in traces),
                      forwarded=sum(row['forwarded'] for row in traces), effect33=sum(row['effect33'] for row in traces),
                      queued=sum(struct.unpack_from('<H', bytes.fromhex(row['after']['data']), 0x32c)[0] == 0x39 for row in traces),
                      names=[row['scenario']['name'] for row in traces]), indent=2))
