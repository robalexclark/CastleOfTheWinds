"""Trace original opening-scene drawing decisions without a Windows GUI.

GDI/resource APIs are logging shims; bitmap blit wrapper is a logging boundary.
The original tile/icon selection, dynamic-asset loading and anchor search run.
This validates draw decisions, not original GDI pixel output.
"""
import hashlib
import json
from pathlib import Path
import re
import struct
import sys
first_area='--first-area' in sys.argv
second_area='--second-area-terrain' in sys.argv
from unicorn import Uc, UC_ARCH_X86, UC_MODE_16, UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

root = Path(__file__).resolve().parents[2]
evidence = root / 'CastleOfTheWinds/evidence/ghidra'
data = (root / 'castwind/castle1/CASTLE1.EXE').read_bytes()
expected = 'e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
assert hashlib.sha256(data).hexdigest() == expected
ne = struct.unpack_from('<I', data, 60)[0]
table = ne + struct.unpack_from('<H', data, ne + 34)[0]
shift = struct.unpack_from('<H', data, ne + 50)[0]
sector, length = struct.unpack_from('<HH', data, table + 20 * 8)
original = data[sector << shift:(sector << shift) + length]
code = bytearray(original)
custom_snapshot=Path(sys.argv[sys.argv.index('--snapshot')+1]) if '--snapshot' in sys.argv else None
if custom_snapshot:
    snapshot=custom_snapshot.read_bytes();object_evidence=dict(sceneMemorySha256=hashlib.sha256(snapshot).hexdigest())
elif second_area:
    observed=json.loads((evidence/'occupied-level-storage-source-episode-1.json').read_text())
    snapshot=bytearray.fromhex(observed['data'])
    for i in range(4096):snapshot[0xce4+i*3]=0
    snapshot=bytes(snapshot);object_evidence=dict(sceneMemorySha256=hashlib.sha256(snapshot).hexdigest())
else:
    snapshot = (evidence / ('first-area-memory.bin' if first_area else 'opening-scene-memory.bin')).read_bytes()
    object_evidence = json.loads((evidence / ('first-area-oracle-episode-1.json' if first_area else 'objects-oracle-episode-1.json')).read_text())
    assert hashlib.sha256(snapshot).hexdigest() == object_evidence['sceneMemorySha256']
manifest = json.loads((root / 'CastleOfTheWinds/recovered/episode-1/manifest.json').read_text())
bitmap_sizes = {}
for resource in manifest['Resources']:
    if resource['Type'] == 'bitmap':
        bitmap_sizes[int(resource['Name'])] = struct.unpack_from('<ii', data, resource['Offset'] + 4)

# Pascal Win16 API argument bytes popped by each successful logging stub.
stubs = {'LOCALLOCK': (2, 0x14), 'LOCALUNLOCK': (2, 0x18), 'SETRECT': (12, 0x1e4),
         'FILLRECT': (8, 0x1f4), 'DRAWICON': (8, 0x1f8), 'LOADICON': (6, 0x294), 'LOADBITMAP': (6, 0x298)}
api_offsets = {target: name for name, (_, target) in stubs.items()}
stub_addresses = {name: i * 16 for i, name in enumerate(stubs)}
relocations = []
for folder, stem in [('episode-1-drawing', '10a0_08c4-FUN_10a0_08c4'), ('episode-1-assets', '10a0_12ea-FUN_10a0_12ea'), ('episode-1-assets', '10a0_212a-FUN_10a0_212a')]:
    for line in (evidence / folder / (stem + '.asm')).read_text().splitlines():
        match = re.search(r'^10a0:([0-9a-f]+)\t[0-9a-f]+\tCALLF 0x2cf0:([0-9a-f]+)$', line)
        if not match: continue
        site, target = (int(x, 16) for x in match.groups())
        if target not in api_offsets: continue  # Non-opening-scene paths must remain unreachable.
        name = api_offsets[target]
        before = bytes(code[site:site + 5]).hex()
        assert code[site] == 0x9a
        struct.pack_into('<HH', code, site + 1, stub_addresses[name], 0x6000)
        relocations.append(dict(site=site, api=name, originalBytes=before, emulatedBytes=bytes(code[site:site + 5]).hex()))

# The original wrapper is already established to BITBLT the whole bitmap at (x,y).
# Record that boundary instead of emulating GDI compatible DC/selection behavior.
code[0xe3e:0xe41] = b'\xca\x08\x00'
cpu = Uc(UC_ARCH_X86, UC_MODE_16)
cpu.mem_map(0, 0x100000)
cpu.mem_write(0x10000, bytes(code))
cpu.mem_write(0x30000, snapshot)
for name, (pop, _) in stubs.items():
    cpu.mem_write(0x60000 + stub_addresses[name], b'\xca' + struct.pack('<H', pop))
for register, value in [(UC_X86_REG_CS, 0x1000), (UC_X86_REG_DS, 0x3000), (UC_X86_REG_SS, 0x3000)]:
    cpu.reg_write(register, value)


def word(address, value):
    cpu.mem_write(address, struct.pack('<H', value & 0xffff))


def read_word(address):
    return struct.unpack('<H', cpu.mem_read(address, 2))[0]


for index in range(20): word(0x30000 + 0x3cfe + index * 2, 0x8000 + index if index else 0)
for appearance in range(1, 37): word(0x30000 + 0x4c70 + appearance * 2, 0x1000 + 18 + appearance)
for offset in (0x96, 0x3d84, 0x4be8, 0x5b4): word(0x30000 + offset, 0)
word(0x30000 + 0x4130, 16)
word(0x30096,2 if second_area else 1 if first_area else 0)
operations = []


def log(cpu, address, size, unused):
    stack = 0x30000 + cpu.reg_read(UC_X86_REG_SP)
    if address == 0x10e3e:
        bitmap, y, x, hdc = struct.unpack('<4H', cpu.mem_read(stack + 4, 8))
        resource = bitmap - 0x1000
        width, height = bitmap_sizes[resource]
        operations.append([3, resource, x, y, width, height])
        return
    if not 0x60000 <= address < 0x60100: return
    name = next((name for name, offset in stub_addresses.items() if address == 0x60000 + offset), None)
    assert name is not None
    args = struct.unpack('<' + 'H' * (stubs[name][0] // 2), cpu.mem_read(stack + 4, stubs[name][0]))
    if name == 'LOCALLOCK': cpu.reg_write(UC_X86_REG_AX, read_word(0x30000 + args[0]))
    elif name == 'LOCALUNLOCK': cpu.reg_write(UC_X86_REG_AX, 1)
    elif name == 'LOADBITMAP': cpu.reg_write(UC_X86_REG_AX, 0x1000 + args[0] if args[0] else 0)
    elif name == 'LOADICON': cpu.reg_write(UC_X86_REG_AX, 0x4000 + args[0] if args[0] else 0)
    elif name == 'SETRECT':
        bottom, right, top, left, offset, seg = args
        cpu.mem_write(seg * 16 + offset, struct.pack('<4H', left, top, right, bottom))
        cpu.reg_write(UC_X86_REG_AX, 1)
    elif name == 'FILLRECT':
        brush, offset, seg, hdc = args
        left, top, right, bottom = struct.unpack('<4H', cpu.mem_read(seg * 16 + offset, 8))
        operations.append([1, brush - 0x8000, left, top, right - left, bottom - top])
        cpu.reg_write(UC_X86_REG_AX, 1)
    elif name == 'DRAWICON':
        icon, y, x, hdc = args
        operations.append([2, icon - 0x4000, x, y, 32, 32])
        cpu.reg_write(UC_X86_REG_AX, 1)


cpu.hook_add(UC_HOOK_CODE, log, begin=0x60000, end=0x60100)
cpu.hook_add(UC_HOOK_CODE, log, begin=0x10e3e, end=0x10e3e)


def call(entry, args):
    cpu.reg_write(UC_X86_REG_CS, 0x1000)
    cpu.reg_write(UC_X86_REG_BP, 0xf800)
    cpu.reg_write(UC_X86_REG_SP, 0xf000)
    cpu.mem_write(0x3f000, struct.pack('<HH', 0xff00, 0x1000) + struct.pack('<' + 'H' * len(args), *args))
    cpu.emu_start(0x10000 + entry, 0x1ff00, count=20000)
    assert cpu.reg_read(UC_X86_REG_CS) == 0x1000 and cpu.reg_read(UC_X86_REG_IP) == 0xff00, (entry, hex(cpu.reg_read(UC_X86_REG_CS)), hex(cpu.reg_read(UC_X86_REG_IP)))
    assert cpu.reg_read(UC_X86_REG_SP) == 0xf004 + len(args) * 2


if custom_snapshot:
    # Replace prior successful resource/cache handles with this renderer's symbolic import namespace.
    descriptor=struct.unpack_from('<H',original,0xb1+(1 if first_area else 2 if second_area else 0)*2)[0]
    for index in range(16):
        variant=struct.unpack_from('<H',original,descriptor+index*3)[0]
        if variant:word(0x30000+0x4dee+(variant-48)*2,0)
        word(0x30000+0x4104+index*2,0)

call(0x212a, [])
for y in range(40 if first_area or second_area else 28):
    for x in range(48 if first_area or second_area else 27): call(0x8c4, [y * 32, x * 32, 0, 1, 0xce2 + (y * 64 + x) * 3])
encoded = b''.join(struct.pack('<BHhhhh', *operation) for operation in operations)
result = dict(sourceSha256=expected, sceneMemorySha256=object_evidence['sceneMemorySha256'],
              rendererSegment=21, rendererRange=[0x8c4, 0xe3e], rendererSourceSha256=hashlib.sha256(original[0x8c4:0xe3e]).hexdigest(),
              memoryOnlyRelocations=relocations, bitmapBlitShimEntry=0xe3e,
              operationCount=len(operations), operationsSha256=hashlib.sha256(encoded).hexdigest(),
              encoding='kind uint8 (1 brush fill,2 icon group,3 bitmap), resource uint16 LE,x/y/width/height int16 LE',
              operations=operations, emulator='Unicorn 2.1.4 UC_MODE_16',
              assumptions=['Normal color rendering at 16 colors; zero scroll offset; all opening cells rendered row-major.',
                           'Brush handles are symbolic IDs matching the original initialized brush table.',
                           'Windows resources/heap and GDI primitives are host shims; original tile/resource selection and anchor logic execute.'],
              limitations=['Draw-decision equivalence only; not a Windows GDI pixel comparison.',
                           'Player, animated entities, live visibility and procedural wall graphics outside this scene are not covered.'])
if second_area:
    result['limitations'].append('Second-area terrain layer only: map object indices are cleared, excluding floor items and actors; visibility/fog clipping is not executed.')
output = evidence / ('second-area-terrain-graphics-episode-1.json' if second_area else 'first-area-graphics-oracle-episode-1.json' if first_area else 'scene-graphics-oracle-episode-1.json')
if '--output' in sys.argv:output=Path(sys.argv[sys.argv.index('--output')+1])
output.write_text(json.dumps(result, indent=2) + '\n')
print('Original render trace:', len(operations), 'operations, SHA256', result['operationsSha256'])
