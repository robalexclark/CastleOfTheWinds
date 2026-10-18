"""Execute native1098:0e20 species36 creation with random-item loot through the real1068:07c2 factory."""
from pathlib import Path
import gzip
import struct

exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0],
             'check_opening_world.py', 'exec'))

memory = bytes(cpu.mem_read(0, 0x100000))
data = bytes(cpu.mem_read(0xd0000, 65536))
code = segments[19]['original']
item_code = segments[13]['original']
thresholds = struct.unpack_from('<17H', item_code, 0xa5b)
pointer = struct.unpack_from('<H', code, 0xa96 + 36 * 2)[0]
template = code[pointer:pointer + 34 + code[pointer + 18] * 4]
assert template[1] == 36 and struct.unpack_from('<H', template, 8)[0] == 1

def draw(state, bound):
    state = (state * 69069 + 1) & 0xffffffff
    return ((state >> 16) * bound) >> 16, state

def group_of(species):
    for group in range(16, -1, -1):
        if struct.unpack_from('<H', code, 0x99c + group * 2)[0] <= species:
            return group
    raise AssertionError(('no group for species', species))

def category(state, level):
    value, state = draw(state, 6)
    value, state = draw(state, 6)
    chance, state = draw(state, 4)
    if chance == 0:
        return None
    value, state = draw(state, 850)
    kind = 1
    while thresholds[kind] <= value:
        kind += 1
    if kind == 5 and level < 4:
        kind = 2
    if kind == 4 and level < 8:
        kind = 1
    return kind

depths = {3: 1, 4: 2, 5: 2}
reachable = {}
for level, depth in depths.items():
    for seed in range(1, 100000):
        if category(seed, depth) is not None:
            kind = category(seed, depth)
            reachable.setdefault(kind, (level, depth))

def seed_for(target, level, guaranteed=False):
    for seed in range(1, 1000000):
        state = seed
        _, state = draw(state, 6)
        _, state = draw(state, 6)
        chance, state = draw(state, 4)
        if (chance == 0) != guaranteed:
            continue
        value, state = draw(state, 850)
        kind = 1
        while thresholds[kind] <= value:
            kind += 1
        if kind == 5 and level < 4:
            kind = 2
        if kind == 4 and level < 8:
            kind = 1
        if kind == target:
            return seed
    raise AssertionError(('no seed for random loot kind', target, level, guaranteed))

def create(species, group, depth):
    sentinel = segments[1]['address'] + 0xf000
    cpu.mem_write(0xde000, struct.pack('<5H', 0xf000, segments[1]['address'] >> 4, species, group, depth))
    for register, value in ((UC_X86_REG_CS, segments[19]['address'] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_SP, 0xe000), (UC_X86_REG_BP, 0xe800)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[19]['address'] + 0xe20, sentinel, count=1000000)
    assert cpu.reg_read(UC_X86_REG_IP) == 0xf000
    return cpu.reg_read(UC_X86_REG_AX)

species_group = group_of(36)
scenarios = []
for kind, (world_level, depth) in sorted(reachable.items()):
    scenarios.append(dict(worldLevel=world_level, depth=depth, group=species_group, kind=kind,
                          seed=seed_for(kind, depth), playerLevel=world_level + 2, discount=kind % 7,
                          clock=0x41000000 + kind * 0x10000))
level, depth = depths[3], depths[3]
scenarios.append(dict(worldLevel=3, depth=depth, group=16, kind=1,
                      seed=seed_for(1, depth, True), playerLevel=5, discount=0, clock=0x42000000))

traces = []
for scenario in scenarios:
    cpu.mem_write(0, memory)
    heap.clear(); next_handle = 0x602a
    world_level = scenario['worldLevel']; depth = scenario['depth']
    cpu.mem_write(0xd0096, struct.pack('<H', world_level))
    cpu.mem_write(0xd3d88 + world_level * 36, struct.pack('<H', depth))
    cpu.mem_write(0xd4eb2, struct.pack('<I', scenario['seed']))
    cpu.mem_write(0xd4c60, struct.pack('<H', scenario['playerLevel']))
    cpu.mem_write(0xd00a8, struct.pack('<H', scenario['discount']))
    cpu.mem_write(0xd3cfa, struct.pack('<I', scenario['clock']))
    actor = create(36, scenario['group'], depth)
    assert actor == 0x602a, (scenario, actor)
    records = {str(handle): bytes(cpu.mem_read(0xd0000 + pointer, size)).hex()
               for handle, (pointer, size) in sorted(heap.items())}
    entity = bytes.fromhex(records[str(actor)])
    container_handle = struct.unpack_from('<H', entity, 8)[0]
    assert container_handle != 0, scenario
    container = bytes.fromhex(records[str(container_handle)])
    item_handle = struct.unpack_from('<H', container, 43)[0]
    assert item_handle != 0 and item_handle in heap, scenario
    item_kind = cpu.mem_read(0xd0000 + heap[item_handle][0], 1)[0]
    assert item_kind == scenario['kind'], (scenario, item_kind)
    traces.append(dict(scenario=scenario, itemKind=item_kind,
                       actor=actor, records=records, nextHandle=next_handle,
                       random=struct.unpack('<I', cpu.mem_read(0xd4eb2, 4))[0]))

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), depths=depths, eligibleKinds=sorted(reachable),
              traces=traces, limits=['Actual1098:0e20,1090:07a4 mode0,1068:07c2 random category selection and the selected native item factory execute for species36 loot variant1 on levels3/4/5.',
                                    'Random-item categories1..16 are exercised only where the native level substitutions admit them. Successful logical heap allocation is used; item naming, actions and unselected categories are outside this fixture.'])
path = root / 'CastleOfTheWinds/evidence/ghidra/entity-glob-creation-episode-1.json.gz'
with gzip.open(path, 'wt') as output:
    output.write(json.dumps(result, separators=(',', ':')) + '\n')
print(json.dumps({key: value for key, value in result.items() if key != 'traces'} |
                 {'cases': len(traces), 'selectedKinds': [trace['itemKind'] for trace in traces]}, indent=2))
