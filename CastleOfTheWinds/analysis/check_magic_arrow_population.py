"""Execute native Magic Arrow against actors from each generated level 3-5 population species."""
import contextlib
import copy
import gzip
import hashlib
import io
import json
import struct
from pathlib import Path

root = Path(__file__).resolve().parents[2]
setup = Path(__file__).with_name('check_dungeon_item_population.py')
setup_source = setup.read_text().split('memory=bytes(cpu.mem_read(0,0x100000))')[0]
with contextlib.redirect_stdout(io.StringIO()):
    exec(compile(setup_source, str(setup), 'exec'), globals())

source = (root / 'castwind/castle1/CASTLE1.EXE').read_bytes()
source_hash = hashlib.sha256(source).hexdigest()
native = hook.__globals__
population_path = root / 'CastleOfTheWinds/evidence/ghidra/player-dungeon-melee-episode-1.json.gz'
linked_path = root / 'CastleOfTheWinds/evidence/ghidra/player-linked-group-bump-episode-1.json.gz'
population = json.load(gzip.open(population_path, 'rt'))
linked = json.load(gzip.open(linked_path, 'rt'))
if population['sourceSha256'] != source_hash or linked['sourceSha256'] != source_hash:
    raise ValueError('Player attack input fixture belongs to a different executable.')

base_memory = bytes(cpu.mem_read(0, 0x100000))
texts = []

def word(raw, offset):
    return struct.unpack_from('<H', raw, offset)[0]

def snapshot():
    return dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                records={str(handle): record(handle).hex() for handle in sorted(native['heap'])})

def restore(state):
    cpu.mem_write(0, base_memory)
    native['heap'].clear()
    native['next_handle'] = state.get('nextHandle', population['traces'][0]['before']['nextHandle'])
    cpu.mem_write(0xd0000, bytes.fromhex(state['data']))
    for handle_text, raw_text in state['records'].items():
        handle = int(handle_text)
        raw = bytes.fromhex(raw_text)
        pointer = space(len(raw))
        native['heap'][handle] = (pointer, len(raw))
        cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
        cpu.mem_write(0xd0000 + pointer, raw)

def arrow_hook(cpu, address, size, user):
    if address == segments[21]['address'] + 0x1602:
        ret(10); return
    if address in stubs and stubs[address] == (3, 69):
        ret(2, 1); return
    if address == segments[9]['address'] + 0xca:
        sp = cpu.reg_read(UC_X86_REG_SP)
        mode, pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
        assert mode in (0, 1)
        texts.append(bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0')[0].decode('latin1'))
        ret(4); return
    if address in (segments[20]['address'] + 0x1326, segments[20]['address'] + 0x1418):
        ret(6); return
    if address == segments[9]['address'] + 0x298:
        ret(4); return
    if address == segments[9]['address'] + 0x57e:
        ret(2); return
    if address == segments[21]['address'] + 0x1e5c:
        ret(0); return
    story_hook(cpu, address, size, user)

store_hook.__globals__['hook'] = arrow_hook

native_cases = {}
for trace in population['traces']:
    if trace['level'] in (3, 4, 5) and trace['kind'] in ('kill', 'immune-hit'):
        native_cases.setdefault(trace['species'], trace)
if len(native_cases) != 26:
    raise ValueError(f'Expected all26 level3-5 generated species, found {len(native_cases)}.')

inputs = [(f'generated species{species} level{trace["level"]}', trace['before'], trace['actor'], trace['objectHandle'])
          for species, trace in sorted(native_cases.items())]
linked_trace = next((trace for trace in linked['traces']
                     if bytes.fromhex(trace['before']['records'][str(trace['actor'])])[27] & 2 and
                     not bytes.fromhex(trace['before']['records'][str(trace['actor'])])[10] & 0x80), None)
if linked_trace is None:
    raise ValueError('Linked-group fixture has no awake linked target.')
inputs.append(('awake linked group', linked_trace['before'], linked_trace['actor'], linked_trace['objectHandle']))

traces = []
for name, before, actor, object_handle in inputs:
    restore(before)
    data = bytearray(cpu.mem_read(0xd0000, 65536))
    pointer, size = native['heap'][actor]
    raw = bytearray(cpu.mem_read(0xd0000 + pointer, size))
    if raw[2] != 1:
        struct.pack_into('<H', raw, 2, 1)
        cpu.mem_write(0xd0000 + pointer, bytes(raw))
    struct.pack_into('<H', data, 0x4d04, 29)
    x, y = raw[23], raw[22]
    player = (data[0x4d1d], data[0x4d1c])
    if max(abs(player[0] - x), abs(player[1] - y)) != 1:
        raise ValueError(f'{name} player is not adjacent to the target.')
    cpu.mem_write(0xd0000, bytes(data))
    state_before = snapshot()
    texts = []
    call(22, 0x808, [x, y, 0])
    traces.append(dict(name=name, level=word(data, 0x96), species=raw[1], actor=actor,
                       objectHandle=object_handle, target=[x, y], before=state_before,
                       after=snapshot(), texts=texts))

path = root / 'CastleOfTheWinds/evidence/ghidra/magic-arrow-population-episode-1.json.gz'
with gzip.open(path, 'wt') as output:
    json.dump(dict(sourceSha256=source_hash, traces=traces,
                   limits=['Actual 10a8:0808 and its original clipping, hit reaction, type19 damage, death/loot/experience and text paths execute against native-created actors from all26 generated level3-5 species. Each target is adjacent; the one-health input is taken from the corresponding native player-melee fixture, and player level29 isolates the separate level-up dialog.',
                                  'The final trace uses an actual linked-group hostility input and executes the shared mode3 alert through the Magic Arrow caller. Projectile1602, graphics/status calls and message display are shims; this fixture does not claim Windows rendering or areas outside the covered generated populations.']),
              output, separators=(',', ':'))
print(json.dumps(dict(cases=len(traces), species=sorted(native_cases), linkedGroup=traces[-1]['species']), indent=2))
