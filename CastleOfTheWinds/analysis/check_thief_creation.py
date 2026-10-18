"""Execute the native species-0 initializer, including its purse and seeded coins."""
from pathlib import Path
import gzip, hashlib, json, struct

exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0],
             'check_opening_world.py', 'exec'))

memory = bytes(cpu.mem_read(0, 0x100000))
code = segments[19]['original']
pointer = struct.unpack_from('<H', code, 0xa96)[0]
template = code[pointer:pointer + 34 + code[pointer + 18] * 4]
assert template[1] == 0

opening_hook = hook
def thief_hook(cpu, address, size, user):
    if address in stubs and stubs[address] == (1, 7):
        sp = cpu.reg_read(UC_X86_REG_SP)
        handle = struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0]
        assert handle in heap
        del heap[handle]
        ret(2, 0)
        return
    opening_hook(cpu, address, size, user)

cpu.hook_del(hook_handle)
hook_handle = cpu.hook_add(UC_HOOK_CODE, thief_hook)

def create(group, depth):
    sentinel = segments[1]['address'] + 0xf000
    cpu.mem_write(0xde000, struct.pack('<5H', 0xf000, segments[1]['address'] >> 4, 0, group, depth))
    for register, value in ((UC_X86_REG_CS, segments[19]['address'] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_SP, 0xe000), (UC_X86_REG_BP, 0xe800)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[19]['address'] + 0xe20, sentinel, count=1000000)
    assert cpu.reg_read(UC_X86_REG_IP) == 0xf000
    return cpu.reg_read(UC_X86_REG_AX)

scenarios = [dict(group=0, depth=4, worldLevel=6, seed=seed, clock=0x43000000 + index * 0x10000)
             for index, seed in enumerate((1, 2, 3, 0x12345678, 0x87654321, 0x9e3779b9, 0xffffffff, 0x31415926,
                                           0xdeadbeef, 0x10203040, 0x55667788, 0xa5a5a5a5))]
traces = []
for scenario in scenarios:
    cpu.mem_write(0, memory)
    heap.clear(); next_handle = 0x602a
    cpu.mem_write(0xd0096, struct.pack('<H', scenario['worldLevel']))
    cpu.mem_write(0xd3d88 + scenario['worldLevel'] * 36, struct.pack('<H', scenario['depth']))
    cpu.mem_write(0xd4eb2, struct.pack('<I', scenario['seed']))
    cpu.mem_write(0xd3cfa, struct.pack('<I', scenario['clock']))
    actor = create(scenario['group'], scenario['depth'])
    assert actor == 0x602a, (scenario, actor)
    records = {str(handle): bytes(cpu.mem_read(0xd0000 + pointer, size)).hex()
               for handle, (pointer, size) in sorted(heap.items())}
    entity = bytes.fromhex(records[str(actor)])
    inventory = struct.unpack_from('<H', entity, 8)[0]
    inv_record = bytes.fromhex(records[str(inventory)])
    purse = struct.unpack_from('<H', inv_record, 43)[0]
    purse_record = bytes.fromhex(records[str(purse)])
    quantities = []
    for denomination in range(4):
        coin = struct.unpack_from('<H', purse_record, 43 + denomination * 5)[0]
        coin_record = bytes.fromhex(records[str(coin)])
        assert coin_record[0:2] == bytes((18, denomination + 1))
        quantities.append(struct.unpack_from('<I', coin_record, 18)[0])
    assert purse_record[0:2] == bytes((16, 13)) and quantities[0] in range(10, 110) and quantities[1] in range(10, 20)
    assert quantities[2:] == [0, 0]
    traces.append(dict(scenario=scenario, actor=actor, inventory=inventory, purse=purse,
                       quantities=quantities, nextHandle=next_handle,
                       random=struct.unpack('<I', cpu.mem_read(0xd4eb2, 4))[0], records=records))

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), traces=traces,
              limits=['Actual1098:0e20 and1090:1140 mode0 execute for species0; purse factory, four denomination records, two random starting stacks, temporary allocations/frees and final heap/RNG are retained.',
                      'Successful logical heap allocation only. Species0 turn behavior and area6 generation remain separate.'])
path = root / 'CastleOfTheWinds/evidence/ghidra/entity-thief-creation-episode-1.json.gz'
with gzip.open(path, 'wt') as output:
    output.write(json.dumps(result, separators=(',', ':')) + '\n')
print(json.dumps(dict(cases=len(traces), quantities=[trace['quantities'] for trace in traces],
                      nextHandles=[trace['nextHandle'] for trace in traces]), indent=2))
