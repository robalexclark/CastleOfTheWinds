"""Execute original fixed dungeon and burned-town constructors through1050:0694."""
import copy, gzip, hashlib, json, struct
from pathlib import Path

root = Path(__file__).resolve().parents[2]
setup_path = Path(__file__).with_name('check_opening_world.py')
environment = {'__file__': str(setup_path.resolve())}
exec(compile(setup_path.read_text().split('initial=bytes')[0], str(setup_path), 'exec'), environment)
cpu, segments, heap, stubs = (environment[name] for name in ('cpu', 'segments', 'heap', 'stubs'))
source = environment['source']
pack, unpack = struct.pack, struct.unpack
reg = lambda name: environment[name]

cpu.mem_write(0xd0000 + 0x4cec, bytes((45, 45, 45, 45)))
cpu.mem_write(0xd0000 + 0x4dea, b'\0\0')
for name, value in [('UC_X86_REG_CS', segments[1]['address'] >> 4), ('UC_X86_REG_DS', 0xd000),
                    ('UC_X86_REG_SS', 0xd000), ('UC_X86_REG_BP', 0xf800), ('UC_X86_REG_SP', 0xf000)]:
    cpu.reg_write(reg(name), value)
cpu.emu_start(segments[1]['address'] + 0x3194, segments[1]['address'] + 0x32f7, count=100000)

def call(number, entry, args):
    sentinel = segments[1]['address'] + 0xf000
    cpu.mem_write(0xde000, pack('<HH', 0xf000, segments[1]['address'] >> 4) + pack('<' + 'H' * len(args), *args))
    cpu.reg_write(reg('UC_X86_REG_SP'), 0xe000)
    cpu.reg_write(reg('UC_X86_REG_BP'), 0xe800)
    cpu.reg_write(reg('UC_X86_REG_CS'), segments[number - 1]['address'] >> 4)
    cpu.emu_start(segments[number - 1]['address'] + entry, sentinel, count=1_000_000)
    assert cpu.reg_read(reg('UC_X86_REG_CS')) == segments[1]['address'] >> 4
    assert cpu.reg_read(reg('UC_X86_REG_IP')) == 0xf000

call(11, 0, [])
base_memory = bytes(cpu.mem_read(0, 0x100000))
base_heap = copy.deepcopy(heap)
base_handle = environment['next_handle']
initial_records = {str(handle): bytes(cpu.mem_read(0xd0000 + pointer, size)).hex()
                   for handle, (pointer, size) in sorted(base_heap.items())}
traces = []
for level in (7, 8, 9, 21):
    for case in range(8):
        cpu.mem_write(0, base_memory)
        heap.clear(); heap.update(copy.deepcopy(base_heap)); environment['next_handle'] = base_handle
        cpu.mem_write(0xd0ce2, bytes(0x3000)); cpu.mem_write(0xd4960, bytes(512)); cpu.mem_write(0xd4eba, bytes(2))
        metadata = 0xd3d86 + level * 36
        height, width = cpu.mem_read(metadata + 10, 2)
        seed = (0x12345678 + case * 0x10201) & 0xffffffff
        cpu.mem_write(0xd0096, pack('<H', level)); cpu.mem_write(0xd0480, pack('<HH', height, width))
        cpu.mem_write(0xd4eb2, pack('<I', seed))
        before = bytes(cpu.mem_read(0xd0000, 0x6000))
        call(11, 0x694, [level])
        objects = []
        for index in range(1, 256):
            handle = unpack('<H', cpu.mem_read(0xd4960 + index * 2, 2))[0]
            if handle:
                pointer, size = heap[handle]
                objects.append({'index': index, 'record': bytes(cpu.mem_read(0xd0000 + pointer, size)).hex()})
        records = {str(handle): bytes(cpu.mem_read(0xd0000 + pointer, size)).hex()
                   for handle, (pointer, size) in sorted(heap.items())}
        traces.append({'level': level, 'seed': seed, 'before': before.hex(),
                       'after': bytes(cpu.mem_read(0xd0000, 0x6000)).hex(),
                       'afterFull': bytes(cpu.mem_read(0xd0000, 0x10000)).hex(),
                       'map': bytes(cpu.mem_read(0xd0ce2, 0x3000)).hex(), 'objects': objects,
                       'registry': unpack('<H', cpu.mem_read(0xd4eba, 2))[0], 'nextHandle': environment['next_handle'],
                       'random': unpack('<I', cpu.mem_read(0xd4eb2, 4))[0], 'records': records})

result = {'sourceSha256': hashlib.sha256(source).hexdigest(), 'initialNextHandle': base_handle,
          'initialRecords': initial_records, 'cases': traces,
          'limits': ['Original1050:0694 dispatch and10e0/10e8/10f0/10c8 constructors execute with native heap hooks.',
                     'The constructor cases start from an initialized new-character data segment with an empty map/object table.',
                     'The loader, random-entry selection, scheduler, interaction events and rendered Windows scene are not exercised.']}
output = root / 'CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeons-episode-1.json.gz'
with gzip.open(output, 'wt') as stream: json.dump(result, stream, separators=(',', ':'))
print(json.dumps({'cases': len(traces), 'levels': [7, 8, 9, 21], 'sourceSha256': result['sourceSha256']}))
