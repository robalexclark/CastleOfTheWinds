"""Execute original tile-entry predicate and its original helper routines.

Only two internal far-call segment relocations are applied in emulator memory.
Neither executable is modified, and no Windows APIs are called.
"""
import hashlib
import json
from pathlib import Path
import struct
import sys
from unicorn import Uc, UC_ARCH_X86, UC_MODE_16
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

root = Path(__file__).resolve().parents[2]
episode = int(sys.argv[1]) if len(sys.argv) > 1 else 1
assert episode in (1, 2)
data = (root / f'castwind/castle{episode}/CASTLE{episode}.EXE').read_bytes()
expected = ['e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0', 'a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e'][episode - 1]
assert hashlib.sha256(data).hexdigest() == expected
ne = struct.unpack_from('<I', data, 60)[0]
table = ne + struct.unpack_from('<H', data, ne + 34)[0]
alignment = struct.unpack_from('<H', data, ne + 50)[0]


def segment(number):
    sector, size = struct.unpack_from('<HH', data, table + (number - 1) * 8)
    return data[sector << alignment:(sector << alignment) + (size or 65536)]


predicate_segment, helper_segment = (9, 21) if episode == 1 else (6, 18)
start, end = (0x7ef, 0x820) if episode == 1 else (0x813, 0x844)
call_sites = (0x7f9, 0x81b) if episode == 1 else (0x81d, 0x83f)
helper_targets = (0x21ce, 0x228a) if episode == 1 else (0x224e, 0x230a)
helper_ranges = ((0x21ce, 0x220f), (0x228a, 0x22b3)) if episode == 1 else ((0x224e, 0x228f), (0x230a, 0x2333))
definition_table = 0x10e if episode == 1 else 0xf6
dynamic_table = 0x4037 if episode == 1 else 0x411f
maximum_type = 118 if episode == 1 else 128
original = segment(predicate_segment)
helpers = segment(helper_segment)
code = bytearray(original)
relocations = []
for site, target in zip(call_sites, helper_targets):
    assert code[site] == 0x9a and struct.unpack_from('<H', code, site + 1)[0] == target
    before = bytes(code[site:site + 5]).hex()
    struct.pack_into('<H', code, site + 3, 0x5000)
    relocations.append(dict(offset=site, originalBytes=before, emulatedBytes=bytes(code[site:site + 5]).hex()))

cpu = Uc(UC_ARCH_X86, UC_MODE_16)
cpu.mem_map(0, 0x100000)
cpu.mem_write(0x10000, bytes(code))
cpu.mem_write(0x50000, helpers)
cpu.reg_write(UC_X86_REG_CS, 0x1000)
cpu.reg_write(UC_X86_REG_DS, 0x3000)
cpu.reg_write(UC_X86_REG_SS, 0x4000)


def original_can_enter(tile, dynamic, obj):
    cpu.reg_write(UC_X86_REG_BP, 0x8000)
    cpu.reg_write(UC_X86_REG_SP, 0x7000)
    cpu.mem_write(0x48006, struct.pack('<H', 0x5000))
    cpu.mem_write(0x35000, bytes([tile, 0, obj]))
    cpu.mem_write(0x30000 + dynamic_table + tile, bytes([dynamic]))
    cpu.emu_start(0x10000 + start, 0x10000 + end, count=200)
    assert cpu.reg_read(UC_X86_REG_IP) == end, 'Did not reach predicate exit'
    assert cpu.reg_read(UC_X86_REG_SP) == 0x7000, 'Callee stack cleanup mismatch'
    result = cpu.reg_read(UC_X86_REG_AX)
    assert result in (0, 1)
    return result


digest = hashlib.sha256()
count = 0
for tile in range(maximum_type + 1):
    flags = helpers[definition_table + tile * 4]
    for dynamic in range(256):
        for obj in (0, 1, 255):
            actual = original_can_enter(tile, dynamic, obj)
            appearance = dynamic if flags & 0x3f == 0x30 else flags & 0x3f
            proposed = bool(flags & 0x80) or (appearance != 0 and 103 <= tile <= maximum_type and obj != 0)
            assert actual == proposed, (tile, flags, dynamic, obj, actual, proposed)
            digest.update(bytes([actual]))
            count += 1
    if tile % 20 == 0:
        print(f'Checked through tile {tile}: {count} cases', flush=True)
result = dict(sourceSha256=expected, predicateSegment=predicate_segment, predicateStart=start, predicateEndExclusive=end,
              helperSegment=helper_segment, helperRanges=helper_ranges, definitionTableOffset=definition_table,
              dynamicTableOffset=dynamic_table, maximumTestedTileType=maximum_type,
              predicateSourceSha256=hashlib.sha256(original[start:end]).hexdigest(),
              helperSourceHashes=[hashlib.sha256(helpers[a:b]).hexdigest() for a, b in helper_ranges],
              definitionFlagsSha256=hashlib.sha256(bytes(helpers[definition_table + i * 4] for i in range(maximum_type + 1))).hexdigest(),
              memoryOnlyRelocations=relocations, cases=count, resultsSha256=digest.hexdigest(),
              order=f'tileType 0..{maximum_type}, dynamicAppearance 0..255, objectIndex [0,1,255]',
              encoding='one byte per boolean result', emulator='Unicorn 2.1.4 UC_MODE_16',
              limitations=['Original tile predicate and helper calls, not full movement or Windows execution.',
                           'Tile-type range is bounded to the observed special-range upper bound, not a complete validity claim.',
                           'Active monsters, door opening, map transitions and turn timing are outside this predicate.'])
output = root / f'CastleOfTheWinds/evidence/ghidra/terrain-oracle-episode-{episode}.json'
output.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result, indent=2), flush=True)
