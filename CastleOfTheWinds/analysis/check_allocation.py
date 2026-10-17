"""Compare recovered allocation arithmetic with original x86 instructions.

Runs only CREATECHARDLGPROC's clipping block, not Windows or the full game.
Requires unicorn==2.1.4 in analysis/venv. Original files are read-only.
"""
import hashlib
import json
from pathlib import Path
import struct
import sys
from unicorn import Uc, UC_ARCH_X86, UC_MODE_16
from unicorn.x86_const import UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_SS, UC_X86_REG_DI, UC_X86_REG_SI, UC_X86_REG_BP, UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EPISODE = int(sys.argv[1]) if len(sys.argv) > 1 else 1
assert EPISODE in (1, 2)
SOURCE = ROOT / f'castwind/castle{EPISODE}/CASTLE{EPISODE}.EXE'
EXPECTED = ('e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0' if EPISODE == 1 else 'a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e')
SEGMENT_INDEX = 7 if EPISODE == 1 else 4
ATTRIBUTE_ADDRESS = 0x4cec if EPISODE == 1 else 0x4df2
POINTS_ADDRESS = 0x3d66 if EPISODE == 1 else 0x3d76
data = SOURCE.read_bytes()
assert hashlib.sha256(data).hexdigest() == EXPECTED, 'Unexpected executable revision'
ne = struct.unpack_from('<I', data, 60)[0]
table = ne + struct.unpack_from('<H', data, ne + 34)[0]
alignment = struct.unpack_from('<H', data, ne + 50)[0]
sector, size = struct.unpack_from('<HH', data, table + (SEGMENT_INDEX - 1) * 8)
segment = data[sector << alignment:(sector << alignment) + size]
# Only register arithmetic and DS-relative reads; this slice has no relocation operands.
start, end = (0x1ac6, 0x1b15) if EPISODE == 1 else (0x1af0, 0x1b3f)
slice_bytes = segment[start:end]
assert len(slice_bytes) == 79
cpu = Uc(UC_ARCH_X86, UC_MODE_16)
cpu.mem_map(0, 0x100000)
cpu.mem_write(0x10000, segment)
cpu.reg_write(UC_X86_REG_CS, 0x1000)
cpu.reg_write(UC_X86_REG_DS, 0x3000)
cpu.reg_write(UC_X86_REG_SS, 0x4000)
cpu.reg_write(UC_X86_REG_BP, 0x8000)
cpu.reg_write(UC_X86_REG_SP, 0x7000)
init_start, init_end = (0x1505, 0x1519) if EPISODE == 1 else (0x151b, 0x152f)
cpu.emu_start(0x10000 + init_start, 0x10000 + init_end, count=100)
initial_attributes = list(cpu.mem_read(0x30000 + ATTRIBUTE_ADDRESS, 4))
initial_points = struct.unpack('<H', cpu.mem_read(0x40000 + 0x8000 - 6, 2))[0]
assert initial_attributes == [45, 45, 45, 45] and initial_points == 50
cpu.reg_write(UC_X86_REG_DI, 0)


def original_delta(value, points, requested):
    cpu.mem_write(0x30000 + ATTRIBUTE_ADDRESS, bytes([value]))
    cpu.mem_write(0x30000 + POINTS_ADDRESS, struct.pack('<H', points))
    cpu.reg_write(UC_X86_REG_SI, requested & 0xffff)
    cpu.emu_start(0x10000 + start, 0x10000 + end, count=100)
    result = cpu.reg_read(UC_X86_REG_SI)
    return result if result < 0x8000 else result - 0x10000


def translated_delta(value, points, requested):
    return max(max(20 - value, points - 100), min(requested, min(72 - value, points)))


digest = hashlib.sha256()
count = 0
samples = []
for value in range(20, 73):
    for points in range(101):
        for requested in range(-100, 101):
            actual = original_delta(value, points, requested)
            expected = translated_delta(value, points, requested)
            assert actual == expected, (value, points, requested, actual, expected)
            digest.update(struct.pack('<hhh', value + actual, points - actual, actual))
            count += 1
    if value % 10 == 0:
        print(f'Checked through attribute {value}: {count} cases', flush=True)
for value, points, requested in [(45, 50, 1), (45, 50, 100), (45, 0, 5), (20, 50, -5), (72, 50, 5), (45, 100, -1), (45, 99, -5), (21, 50, -5)]:
    applied = original_delta(value, points, requested)
    samples.append(dict(value=value, availablePoints=points, requestedDelta=requested,
                        resultValue=value + applied, resultAvailablePoints=points - applied, appliedDelta=applied))
result = dict(initialAttributes=initial_attributes, initialAvailablePoints=initial_points,
              initializationStartOffset=init_start, initializationEndOffsetExclusive=init_end,
              sourceSha256=EXPECTED, sourceSegment=SEGMENT_INDEX, startOffset=start, endOffsetExclusive=end,
              sliceSha256=hashlib.sha256(slice_bytes).hexdigest(), emulator='Unicorn 2.1.4, UC_MODE_16',
              cases=count, order='value 20..72, availablePoints 0..100, requestedDelta -100..100',
              encoding='each result: value, availablePoints, appliedDelta as three signed little-endian int16',
              resultsSha256=digest.hexdigest(), samples=samples,
              limitations=['Isolated instruction slice, not original Windows runtime behavior.',
                           'Tests clipping arithmetic only; UI event decoding, redraws, and persistence are outside this oracle.'])
output = ROOT / f'CastleOfTheWinds/evidence/ghidra/allocation-oracle{"" if EPISODE == 1 else "-episode-2"}.json'
output.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result, indent=2), flush=True)
