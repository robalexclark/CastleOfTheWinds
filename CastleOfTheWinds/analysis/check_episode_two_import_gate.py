"""Execute Episode II's native save signature and Part One completion gate."""
import hashlib
import json
from pathlib import Path
import struct
from unicorn import Uc, UC_ARCH_X86, UC_MODE_16, UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'castwind/castle2/CASTLE2.EXE'
EXPECTED_SOURCE = 'a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e'
SELECTOR = 0x1098
HEADER_START, HEADER_END = 0x0e0c, 0x0e4d
COMPLETION_START, COMPLETION_END = 0x0e87, 0x0e94
DISPATCH_START, DISPATCH_END = 0x12de, 0x12e7
CACHE_LOOP_EXIT_START, CACHE_LOOP_EXIT_END = 0x1438, 0x143d

source = SOURCE.read_bytes()
source_hash = hashlib.sha256(source).hexdigest()
assert source_hash == EXPECTED_SOURCE, 'Unexpected CASTLE2.EXE revision'
ne = struct.unpack_from('<I', source, 60)[0]
table = ne + struct.unpack_from('<H', source, ne + 34)[0]
alignment = struct.unpack_from('<H', source, ne + 50)[0]
segments = struct.unpack_from('<H', source, ne + 28)[0]
code = None
for index in range(segments):
    sector, length = struct.unpack_from('<HH', source, table + index * 8)
    if sector == 0:
        continue
    start = sector << alignment
    candidate = source[start:start + (length or 0x10000)]
    # Ghidra's selector 1098 is Code20 in this unchanged NE image.
    if index == 19:
        code = candidate
        break
assert code is not None and len(code) > COMPLETION_END


def execute(start, stops, writes):
    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x100000)
    cpu.mem_write(0x10000, code)
    cpu.reg_write(UC_X86_REG_CS, 0x1000)
    cpu.reg_write(UC_X86_REG_SS, 0x3000)
    cpu.reg_write(UC_X86_REG_DS, 0x4000)
    cpu.reg_write(UC_X86_REG_BP, 0x8000)
    cpu.reg_write(UC_X86_REG_SP, 0x7000)
    for offset, raw in writes:
        cpu.mem_write(offset, raw)
    stopped = []

    def stop_at(cpu, address, size, user_data):
        ip = cpu.reg_read(UC_X86_REG_IP)
        if ip in stops:
            stopped.append(ip)
            cpu.emu_stop()

    cpu.hook_add(UC_HOOK_CODE, stop_at)
    cpu.emu_start(0x10000 + start, 0, count=64)
    assert len(stopped) == 1, (hex(start), stopped, hex(cpu.reg_read(UC_X86_REG_IP)))
    return cpu, stopped[0]


def classify(magic, byte2, byte3):
    # BP+0xfd00 is the 128-byte header buffer passed to native 1010:01fa.
    base = 0x30000 + ((0x8000 + 0xfd00) & 0xffff)
    header = struct.pack('<HBB', magic, byte2, byte3) + bytes(124)
    cpu, stopped = execute(HEADER_START, {0x0e4d, 0x1624}, [(base, header)])
    accepted = stopped == 0x0e4d
    imported = struct.unpack('<H', cpu.mem_read(0x30000 + ((0x8000 - 0x1a) & 0xffff), 2))[0] if accepted else None
    return accepted, imported


header_cases = []
for magic in (0x7775, 0x7776, 0x7777, 0x7778):
    for byte2 in (0, 1, 2):
        for byte3 in (0, 1, 2):
            accepted, imported = classify(magic, byte2, byte3)
            expected = magic in (0x7776, 0x7777) and byte2 == 1 and byte3 in (0, 1)
            assert accepted == expected, (hex(magic), byte2, byte3, accepted, expected)
            if accepted:
                assert imported == (1 if magic == 0x7776 else 0), (hex(magic), imported)
            header_cases.append({
                'magic': f'0x{magic:04x}', 'byte2': byte2, 'byte3': byte3,
                'accepted': accepted,
                'partOneImport': None if imported is None else bool(imported),
                'nativeStop': f'0x{(0x0e4d if accepted else 0x1624):04x}',
            })

completion_cases = []
for part_one, part_one_completed in ((False, False), (False, True), (True, False), (True, True)):
    bp = 0x8000
    local_flag = 0x30000 + ((bp - 0x1a) & 0xffff)
    state_flag = 0x40000 + 0x4e20
    cpu, stopped = execute(COMPLETION_START, {0x0e94, 0x0ec8}, [
        (local_flag, struct.pack('<H', int(part_one))),
        (state_flag, bytes([2 if part_one_completed else 0])),
    ])
    accepted = stopped == 0x0ec8
    expected = not part_one or part_one_completed
    assert accepted == expected, (part_one, part_one_completed, accepted, expected)
    completion_cases.append({
        'partOneImport': part_one, 'partOneCompletionBit': part_one_completed,
        'accepted': accepted, 'nativeStop': f'0x{stopped:04x}',
    })

header_bytes = code[HEADER_START:HEADER_END]
completion_bytes = code[COMPLETION_START:COMPLETION_END]
dispatch_bytes = code[DISPATCH_START:DISPATCH_END]
assert dispatch_bytes == bytes.fromhex('837ee6007403e95901')
cache_loop_exit_bytes = code[CACHE_LOOP_EXIT_START:CACHE_LOOP_EXIT_END]
assert cache_loop_exit_bytes == bytes.fromhex('3946f47303')
encoded = bytearray()
for case in header_cases:
    encoded.extend(struct.pack('<HBBBB', int(case['magic'], 16), case['byte2'], case['byte3'],
                               int(case['accepted']), 0xff if case['partOneImport'] is None else int(case['partOneImport'])))
for case in completion_cases:
    encoded.extend(struct.pack('<BBB', int(case['partOneImport']), int(case['partOneCompletionBit']), int(case['accepted'])))

result = {
    'sourceSha256': source_hash,
    'nativeEntry': '1098:0e0c',
    'codeSegment': 20,
    'headerGate': {
        'startOffset': HEADER_START, 'endOffsetExclusive': HEADER_END,
        'sliceSha256': hashlib.sha256(header_bytes).hexdigest(),
        'acceptedMagic': ['0x7776 (Episode I)', '0x7777 (Episode II)'],
        'byte2': 1, 'byte3': [0, 1],
        'partOneDiscriminator': '0x7776 sets the importer-local flag to 1; 0x7777 clears it.',
        'cases': header_cases,
    },
    'partOneCompletionGate': {
        'startOffset': COMPLETION_START, 'endOffsetExclusive': COMPLETION_END,
        'sliceSha256': hashlib.sha256(completion_bytes).hexdigest(),
        'stateByte': 'DS:4e20 bit1 (2)',
        'cases': completion_cases,
    },
    'postHeaderDispatch': {
        'startOffset': DISPATCH_START, 'endOffsetExclusive': DISPATCH_END,
        'instructionBytes': dispatch_bytes.hex(),
        'sliceSha256': hashlib.sha256(dispatch_bytes).hexdigest(),
        'routes': {'partOneFlagZero': '0x12e7 (C2 cache restore, then common list reader at 0x1440)',
                   'partOneFlagNonzero': '0x1440 (common list reader for Episode I Part One import)'},
        'cacheLoopExit': {
            'startOffset': CACHE_LOOP_EXIT_START, 'endOffsetExclusive': CACHE_LOOP_EXIT_END,
            'instructionBytes': cache_loop_exit_bytes.hex(),
            'sliceSha256': hashlib.sha256(cache_loop_exit_bytes).hexdigest(),
            'branchTarget': '0x1440 (common two-list reader)',
        },
        'execution': 'Static dispatch/cache-loop bytes; the 40 Unicorn cases execute the header and completion slices only.',
    },
    'stateBitEvidence': {
        'setAt': 'Episode II TEXTFILEWNDPROC 1070:1e77',
        'condition': 'close text page index 0x1a when DS:4fcf bit0 is clear',
        'setBefore': '1000:1e7a(4), after resource 0x2a1 is passed to 1048:0000',
        'clearedAt': 'Episode II character setup 1008:3200',
        'note': 'Static instruction evidence; the oracle cases execute only the import gate slices.',
    },
    'emulator': 'Unicorn 2.1.4, UC_MODE_16; original instruction slices; no calls in either slice.',
    'cases': len(header_cases) + len(completion_cases),
    'resultsSha256': hashlib.sha256(encoded).hexdigest(),
    'limits': [
        'This executes only the native header discriminator and Part One completion guard in Episode II 1098:0ba6.',
        'Save parsing, imported character conversion, new-world initialization, Windows file dialogs and Episode II gameplay are not covered.',
    ],
}
output = ROOT / 'CastleOfTheWinds/evidence/ghidra/episode-2-import-gate-oracle.json'
output.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result, indent=2))
