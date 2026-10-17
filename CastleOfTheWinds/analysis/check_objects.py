"""Execute opening-scene constructor and original slot allocator under Unicorn.

Original files stay unchanged. Two tiny host shims provide memcpy and successful
8-byte movable-local allocations; Windows heap behavior is not emulated.
"""
import hashlib
import json
from pathlib import Path
import struct
from unicorn import Uc, UC_ARCH_X86, UC_MODE_16, UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

root = Path(__file__).resolve().parents[2]
data = (root / 'castwind/castle1/CASTLE1.EXE').read_bytes()
source_hash = hashlib.sha256(data).hexdigest()
assert source_hash == 'e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne = struct.unpack_from('<I', data, 60)[0]
table = ne + struct.unpack_from('<H', data, ne + 34)[0]
shift = struct.unpack_from('<H', data, ne + 50)[0]


def segment(number):
    sector, length, flags, allocation = struct.unpack_from('<HHHH', data, table + (number - 1) * 8)
    raw = data[sector << shift:(sector << shift) + (length or 65536)]
    return raw.ljust(max(len(raw), allocation or 65536), b'\0')


constructor_original = segment(25)
allocator_original = segment(18)
constructor = bytearray(constructor_original)
allocator = bytearray(allocator_original)
relocations = []


def redirect(code, offset, segment_number, target):
    assert code[offset] == 0x9a
    before = bytes(code[offset:offset + 5]).hex()
    struct.pack_into('<HH', code, offset + 1, target, segment_number)
    relocations.append(dict(offset=offset, originalBytes=before, emulatedBytes=bytes(code[offset:offset + 5]).hex()))


redirect(constructor, 0x66, 0x6000, 0)
redirect(constructor, 0x72, 0x5000, 0)
redirect(constructor, 0x92, 0x6000, 0)
redirect(allocator, 0x36, 0x6000, 0x10)
cpu = Uc(UC_ARCH_X86, UC_MODE_16)
cpu.mem_map(0, 0x100000)
cpu.mem_write(0x10000, bytes(constructor))
cpu.mem_write(0x30000, segment(32))
cpu.mem_write(0x50000, bytes(allocator))
cpu.mem_write(0x60000, b'\xcb')  # memcpy: far cdecl; caller removes its ten argument bytes.
cpu.mem_write(0x60010, b'\xca\x04\x00')  # allocation wrapper: far callee removes four bytes.
for register, value in [(UC_X86_REG_CS, 0x1000), (UC_X86_REG_DS, 0x3000), (UC_X86_REG_SS, 0x3000), (UC_X86_REG_BP, 0xf800), (UC_X86_REG_SP, 0xf000)]:
    cpu.reg_write(register, value)
allocated = []


def read_word(address):
    return struct.unpack('<H', cpu.mem_read(address, 2))[0]


def shim(cpu, address, size, unused):
    sp = cpu.reg_read(UC_X86_REG_SP)
    stack = 0x30000 + sp
    if address == 0x60000:
        dest, dest_seg, src, src_seg, length = struct.unpack('<5H', cpu.mem_read(stack + 4, 10))
        assert length in (3, 8)
        cpu.mem_write(dest_seg * 16 + dest, bytes(cpu.mem_read(src_seg * 16 + src, length)))
    elif address == 0x60010:
        length, flags = struct.unpack('<HH', cpu.mem_read(stack + 4, 4))
        assert (length, flags) == (8, 0x42)
        handle = 0x6000 + len(allocated) * 2
        pointer = 0x7000 + len(allocated) * 8
        cpu.mem_write(0x30000 + handle, struct.pack('<H', pointer))
        cpu.mem_write(0x30000 + pointer, bytes(8))
        allocated.append((handle, pointer))
        cpu.reg_write(UC_X86_REG_AX, handle)


cpu.hook_add(UC_HOOK_CODE, shim, begin=0x60000, end=0x60010)
cpu.emu_start(0x1000f, 0x100a7, count=50000)
assert cpu.reg_read(UC_X86_REG_IP) == 0xa7
assert len(allocated) == 13 and cpu.reg_read(UC_X86_REG_SP) == 0xf000
cells = bytes(cpu.mem_read(0x30000 + 0xce2, 0x700 * 3))
objects = []
for index, (handle, pointer) in enumerate(allocated, 1):
    assert read_word(0x30000 + 0x4960 + index * 2) == handle
    record = constructor_original[0xb1 + (index - 1) * 13:0xb1 + index * 13]
    y, x = record[:2]
    cell = cells[(y * 64 + x) * 3:(y * 64 + x) * 3 + 3]
    state = bytes(cpu.mem_read(0x30000 + pointer, 8))
    assert cell == record[2:4] + bytes([index]) and state == record[5:13], (index, cell.hex(), record.hex(), state.hex(), handle, pointer)
    objects.append(state)
visible = bytes(cells[(y * 64 + x) * 3 + field] for y in range(28) for x in range(27) for field in range(3))

scene_memory = bytes(cpu.mem_read(0x30000, 65536))
(root / 'CastleOfTheWinds/evidence/ghidra/opening-scene-memory.bin').write_bytes(scene_memory)

# Exercise the original allocator scan with a cached block, so no heap shim is needed.
cpu = Uc(UC_ARCH_X86, UC_MODE_16)
cpu.mem_map(0, 0x100000)
cpu.mem_write(0x10000, allocator_original)
for register, value in [(UC_X86_REG_CS, 0x1000), (UC_X86_REG_DS, 0x3000), (UC_X86_REG_SS, 0x3000), (UC_X86_REG_BP, 0xf800)]:
    cpu.reg_write(register, value)
cpu.mem_write(0x3f806, struct.pack('<H', 0x5500))
choices = hashlib.sha256()
case_count = 0
patterns = []
for first_free in range(1, 257):
    patterns.append([i < first_free for i in range(256)])
seed = 0x12345678
for case in range(1024):
    pattern = [False] * 256
    for slot in range(1, 256):
        seed = (1664525 * seed + 1013904223) & 0xffffffff
        pattern[slot] = (seed >> 24) < (case % 256)
    patterns.append(pattern)
for occupied in patterns:
    words = [0xbeef] + [0x1000 + i if occupied[i] else 0 for i in range(1, 256)]
    cpu.mem_write(0x30000 + 0x4960, struct.pack('<256H', *words))
    cpu.reg_write(UC_X86_REG_SP, 0xf000)
    cpu.reg_write(UC_X86_REG_AX, 0x1234)
    cpu.emu_start(0x1000f, 0x10058, count=3000)
    assert cpu.reg_read(UC_X86_REG_IP) == 0x58, (case_count, hex(cpu.reg_read(UC_X86_REG_IP)), hex(cpu.reg_read(UC_X86_REG_CS)), hex(cpu.reg_read(UC_X86_REG_AX)), hex(cpu.reg_read(UC_X86_REG_BP)))
    actual = cpu.reg_read(UC_X86_REG_AX) & 0xff
    expected = next((i for i in range(1, 256) if not occupied[i]), 0)
    assert actual == expected
    if actual:
        assert read_word(0x30000 + 0x4960) == 0
        assert read_word(0x30000 + 0x4960 + actual * 2) == 0xbeef
        assert read_word(0x30000 + 0x5500) == 0xbeef
    choices.update(bytes([actual]))
    case_count += 1
result = dict(sourceSha256=source_hash, sceneMemorySha256=hashlib.sha256(scene_memory).hexdigest(), constructorSegment=25, constructorStart=0x0f, constructorEndExclusive=0xa7,
              constructorSourceSha256=hashlib.sha256(constructor_original[0x0f:0xa7]).hexdigest(),
              allocatorSegment=18, allocatorStart=0x0f, allocatorEndExclusive=0x58,
              allocatorSourceSha256=hashlib.sha256(allocator_original[0x0f:0x58]).hexdigest(),
              memoryOnlyRelocations=relocations, objectCount=13,
              visibleCellsSha256=hashlib.sha256(visible).hexdigest(), objectStateSha256=hashlib.sha256(b''.join(objects)).hexdigest(),
              allocationCases=case_count, allocationChoicesSha256=choices.hexdigest(),
              allocationOrder='first-free prefixes 1..256, then 1024 LCG patterns; see check_objects.py',
              encoding='cells: row-major terrain,flags,objectIndex bytes; objects: eight state bytes each in slot order; choices: one slot byte',
              emulator='Unicorn 2.1.4 UC_MODE_16',
              limitations=['Successful allocation and memcpy host shims replace CRT/Win16 heap behavior.',
                           'Allocator scan/cache is original code, not a Windows heap test.',
                           'No story processing, visibility or rendering is executed.'])
output = root / 'CastleOfTheWinds/evidence/ghidra/objects-oracle-episode-1.json'
output.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result, indent=2))
