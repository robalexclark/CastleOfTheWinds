"""Original-instruction oracles for input decoding and adjacent coordinates.

No original Windows process runs. Navigation decoding starts after GETKEYSTATE;
its AX result is supplied explicitly. Only call-free blocks execute.
"""
import hashlib
import json
from pathlib import Path
import struct
import sys
from unicorn import Uc, UC_ARCH_X86, UC_MODE_16
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
episode = int(sys.argv[1]) if len(sys.argv) > 1 else 1
assert episode in (1, 2)
source = ROOT / f'castwind/castle{episode}/CASTLE{episode}.EXE'
data = source.read_bytes()
expected = ['e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0',
            'a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e'][episode - 1]
assert hashlib.sha256(data).hexdigest() == expected
ne = struct.unpack_from('<I', data, 60)[0]
table = ne + struct.unpack_from('<H', data, ne + 34)[0]
shift = struct.unpack_from('<H', data, ne + 50)[0]


def segment(number):
    sector, size = struct.unpack_from('<HH', data, table + (number - 1) * 8)
    return data[sector << shift:(sector << shift) + (size or 65536)]


input_segment = 8 if episode == 1 else 5
move_segment = 12 if episode == 1 else 9
move_start, move_end = (0x11bb, 0x125e) if episode == 1 else (0x11b9, 0x125c)
mode_at, repeat_at, first_at, stair_at = (0x32a, 0x330, 0x332, 0x486) if episode == 1 else (0x238, 0x23e, 0x240, 0x38e)
code = segment(input_segment)
cpu = Uc(UC_ARCH_X86, UC_MODE_16)
cpu.mem_map(0, 0x100000)
cpu.mem_write(0x10000, code)
cpu.reg_write(UC_X86_REG_CS, 0x1000)
cpu.reg_write(UC_X86_REG_DS, 0x3000)
cpu.reg_write(UC_X86_REG_SS, 0x4000)
cpu.reg_write(UC_X86_REG_BP, 0x8000)


def word(address, value):
    cpu.mem_write(address, struct.pack('<H', value & 0xffff))


def run(start, end):
    cpu.emu_start(0x10000 + start, 0x10000 + end, count=100)
    assert cpu.reg_read(UC_X86_REG_IP) == end, 'Instruction bound reached before expected exit'


def decode(key, mode, flags, navigation=False, shifted=False):
    for address, value in zip((mode_at, repeat_at, first_at, stair_at), (mode, *flags)):
        word(0x30000 + address, value)
    word(0x40000 + 0x8006, key)
    if navigation:
        cpu.reg_write(UC_X86_REG_AX, 0x8000 if shifted else 0)
        run(0x33f, 0x499)
    else:
        run(0x0d, 0x31d)
    values = [cpu.reg_read(UC_X86_REG_AX)]
    values += [struct.unpack('<H', cpu.mem_read(0x30000 + address, 2))[0]
               for address in (mode_at, repeat_at, first_at, stair_at)]
    assert values[1] == mode, 'Decoder modified pending action'
    return struct.pack('<5H', *values)


modes = list(range(81)) + [0x80, 0xff, 0x100, 0x11a, 0x8000, 0xffff]
keys = list(range(256)) + [0x100, 0x179, 0xff79, 0xffff]
flags_list = [(0, 0, 0), (7, 11, 13)]
results = {}
for navigation in (False, True):
    digest = hashlib.sha256()
    count = 0
    for mode in modes:
        for flags in flags_list:
            for key in keys:
                for shifted in ((False, True) if navigation else (False,)):
                    digest.update(decode(key, mode, flags, navigation, shifted))
                    count += 1
    # All 16-bit character values in normal and both directional families.
    if not navigation:
        for mode in (0, 11, 39):
            for key in range(65536):
                digest.update(decode(key, mode, (7, 11, 13)))
                count += 1
    name = 'navigation' if navigation else 'character'
    results[name] = dict(cases=count, resultsSha256=digest.hexdigest())
    print(name, results[name], flush=True)

input_code_hashes = {
    'character': hashlib.sha256(code[0x0d:0x31d]).hexdigest(),
    'navigation': hashlib.sha256(code[0x33f:0x499]).hexdigest(),
}
move_code = segment(move_segment)
cpu.mem_write(0x10000, move_code)
# Output pointers are near pointers into DS. Invalid actions leave them untouched.
word(0x4800c, 0x8000)
word(0x4800e, 0x8002)


def destination(action, x, y):
    for address, value in ((0x48006, action), (0x48008, x), (0x4800a, y), (0x38000, 0x1357), (0x38002, 0x2468)):
        word(address, value)
    run(move_start, move_end)
    out = bytes(cpu.mem_read(0x38000, 4))
    return bytes([out != struct.pack('<HH', 0x1357, 0x2468)]) + out


digest = hashlib.sha256()
count = 0
for action in range(65536):
    digest.update(destination(action, 10, 20))
    count += 1
coordinates = [-32768, -1, 0, 1, 31, 63, 32767]
for action in keys:
    for x in coordinates:
        for y in coordinates:
            digest.update(destination(action, x, y))
            count += 1
results['destination'] = dict(cases=count, resultsSha256=digest.hexdigest())
print('destination', results['destination'], flush=True)
result = dict(sourceSha256=expected, inputSegment=input_segment, destinationSegment=move_segment,
              characterStart=0x0d, characterEndExclusive=0x31d, navigationStart=0x33f, navigationEndExclusive=0x499,
              destinationStart=move_start, destinationEndExclusive=move_end,
              sliceHashes={**input_code_hashes, 'destination': hashlib.sha256(move_code[move_start:move_end]).hexdigest()},
              resultEncoding={'input': 'action,pendingAction,repeat,firstRepeat,stairModifier as five uint16 LE',
                              'destination': 'one validity byte, then x,y as int16 LE; invalid outputs retain 0x1357,0x2468'},
              casesOrder='See analysis/check_input.py and Recovery/InputSelfTest.cs; independent original-instruction outputs.',
              results=results, emulator='Unicorn 2.1.4 UC_MODE_16',
              limitations=['No original Windows event loop or protected-mode runtime.',
                           'GETKEYSTATE is not executed; only its shift-down sign is supplied.',
                           'Destination helper does not check terrain, entities, boundaries or turn timing.'])
output = ROOT / f'CastleOfTheWinds/evidence/ghidra/input-oracle-episode-{episode}.json'
output.write_text(json.dumps(result, indent=2) + '\n')
print(output, flush=True)
