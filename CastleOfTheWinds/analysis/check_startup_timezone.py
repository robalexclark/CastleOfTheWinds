"""Execute the native startup TZ parser and seed conversion with controlled environment/date inputs."""
import hashlib, json, struct
from pathlib import Path

root = Path(__file__).resolve().parents[2]
setup = Path(__file__).with_name('check_opening_world.py')
namespace = {'__file__': str(setup)}
source_text = setup.read_text().split('initial=bytes', 1)[0]
exec(compile(source_text, str(setup), 'exec'), namespace)
cpu, segments = namespace['cpu'], namespace['segments']
initial = bytes(segments[31]['data'])
code_base = segments[2]['address']
source = (root / 'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest() == 'e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'

dates = [
    (2026, 1, 15, 12, 34, 56),
    (2026, 4, 5, 1, 59, 59), (2026, 4, 5, 2, 0, 0),
    (2026, 7, 15, 12, 34, 56),
    (2026, 10, 25, 0, 59, 59), (2026, 10, 25, 1, 0, 0),
]
zones = [None, '', 'PST8PDT', 'UTC0', 'CET-1CEST', 'LHS-10:30:45LDT',
         'ZON+5:30:15DST', 'ABC0', 'ABC5', 'ABC8PDT', 'ABC+0:0:0X',
         'ABC+5:30', 'ABC5:30:15', 'ABC 5:30']

def native(tz, date):
    cpu.mem_write(0xd0000, initial)
    cpu.mem_write(0xd08d8, b'\0\0')
    if tz is not None:
        value = ('TZ=' + tz).encode('ascii') + b'\0'
        cpu.mem_write(0xd08d8, struct.pack('<H', 0xe100))
        cpu.mem_write(0xde100, struct.pack('<HH', 0xe200, 0))
        cpu.mem_write(0xde200, value)
    year, month, day, hour, minute, second = date
    cpu.mem_write(0xdf806, struct.pack('<6H', year - 1980, month, day, hour, minute, second))
    for register, value in ((namespace['UC_X86_REG_CS'], code_base >> 4),
                            (namespace['UC_X86_REG_DS'], 0xd000),
                            (namespace['UC_X86_REG_SS'], 0xd000),
                            (namespace['UC_X86_REG_BP'], 0xf800),
                            (namespace['UC_X86_REG_SP'], 0xf000)):
        cpu.reg_write(register, value)
    cpu.emu_start(code_base + 0x2026, code_base + 0x210e, count=10000)
    assert cpu.reg_read(namespace['UC_X86_REG_IP']) == 0x210e
    seed = cpu.reg_read(namespace['UC_X86_REG_AX']) | cpu.reg_read(namespace['UC_X86_REG_DX']) << 16
    offset, daylight = struct.unpack('<iH', cpu.mem_read(0xd09cc, 6))
    return dict(tz=tz, date=list(date), offsetSeconds=offset, hasDaylight=daylight != 0, seed=seed)

cases = [native(tz, date) for tz in zones for date in dates]
result = dict(sourceSha256=hashlib.sha256(source).hexdigest(),
              codeSegmentSha256=hashlib.sha256(segments[2]['original']).hexdigest(),
              cases=cases,
              limitations=['Executes original 1010:201c, 279a, 27b6 and 28ba instructions with relocated NE calls and controlled TZ/date data.',
                           'Native parsing retains only the numeric offset and whether a suffix exists; DST transitions use the original US calendar, not TZ suffix rules.',
                           'Nonempty TZ strings shorter than three characters are outside the native parser safe domain.'])
out = root / 'CastleOfTheWinds/evidence/ghidra/startup-timezone-oracle-episode-1.json'
out.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(dict(cases=len(cases), output=str(out), example=cases[:6]), indent=2))
