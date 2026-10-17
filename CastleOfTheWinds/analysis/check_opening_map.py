"""Execute episode one's original base-map copy loop and retain its output hash.

The object allocator and object overlay loop are not executed.
"""
import hashlib
import json
from pathlib import Path
import struct
from unicorn import Uc, UC_ARCH_X86, UC_MODE_16
from unicorn.x86_const import UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

root = Path(__file__).resolve().parents[2]
data = (root / 'castwind/castle1/CASTLE1.EXE').read_bytes()
expected = 'e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
assert hashlib.sha256(data).hexdigest() == expected
ne = struct.unpack_from('<I', data, 60)[0]
table = ne + struct.unpack_from('<H', data, ne + 34)[0]
shift = struct.unpack_from('<H', data, ne + 50)[0]


def segment(number):
    sector, size, flags, allocation = struct.unpack_from('<HHHH', data, table + (number - 1) * 8)
    code = data[sector << shift:(sector << shift) + (size or 65536)]
    return code.ljust(max(len(code), allocation or 65536), b'\0')


code = segment(25)
metadata = segment(11)[0x63:0x63 + 36]
height, width, start_y, start_x = metadata[10:14]
assert (height, width, start_y, start_x) == (28, 27, 17, 13)
cpu = Uc(UC_ARCH_X86, UC_MODE_16)
cpu.mem_map(0, 0x100000)
cpu.mem_write(0x10000, code)
for register, value in [(UC_X86_REG_CS, 0x1000), (UC_X86_REG_DS, 0x3000), (UC_X86_REG_SS, 0x4000), (UC_X86_REG_SP, 0x7000)]:
    cpu.reg_write(register, value)
cpu.emu_start(0x10017, 0x10035, count=20000)
assert cpu.reg_read(UC_X86_REG_IP) == 0x35
cells = bytes(cpu.mem_read(0x30000 + 0xce2, 0x700 * 3))
assert cells[0::3] == code[0x15a:0x15a + 0x700]
assert cells[1::3] == bytes([6]) * 0x700
assert cells[2::3] == bytes(0x700)
visible = bytes(cells[(y * 64 + x) * 3] for y in range(height) for x in range(width))
objects = code[0xb1:0x15a]
assert len(objects) == 13 * 13
for i in range(13):
    y, x = objects[i * 13:i * 13 + 2]
    assert 0 <= x < width and 0 <= y < height
result = dict(sourceSha256=expected, sourceSegment=25, instructionStart=0x17, instructionEndExclusive=0x35,
              instructionSha256=hashlib.sha256(code[0x17:0x35]).hexdigest(),
              height=height, width=width, start=dict(x=start_x, y=start_y), stride=64,
              expandedCellsSha256=hashlib.sha256(cells).hexdigest(), visibleTerrainSha256=hashlib.sha256(visible).hexdigest(),
              fixedObjectRecordsSha256=hashlib.sha256(objects).hexdigest(), levelMetadataSha256=hashlib.sha256(metadata).hexdigest(),
              initializedCells=0x700, fixedObjectRecords=13, emulator='Unicorn 2.1.4 UC_MODE_16',
              limitations=['Only the original base-map loop executes. Object records and level metadata are recovered statically.',
                           'No original object allocation, object overlays, visibility or story logic is executed.'])
output = root / 'CastleOfTheWinds/evidence/ghidra/opening-map-oracle.json'
output.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result, indent=2))
