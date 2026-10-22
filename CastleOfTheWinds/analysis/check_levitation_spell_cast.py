"""Execute complete native index-11 Levitation casts through timed expiry."""
import contextlib, copy, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

root = Path(__file__).resolve().parents[2]
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({key: value for key, value in env.items() if not key.startswith('__')})
native = hook.__globals__
texts = []; prompted = 0; proceed = True
fallback_animation = animation_hook

def casting_hook(cpu, address, size, user):
    global prompted
    sp = cpu.reg_read(UC_X86_REG_SP); args = 0xd0000 + sp + 4
    if address == segments[11]['address'] + 0x1d72:
        assert struct.unpack('<3H', cpu.mem_read(args, 6)) == (4, 0x3f4, 0x3f5)
        prompted += 1; ret(8, 6 if proceed else 7); return
    if address == segments[9]['address'] + 0xca:
        _, pointer = struct.unpack('<2H', cpu.mem_read(args, 4))
        texts.append(bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0')[0].decode('latin1'))
        ret(4); return
    presentation = {segments[20]['address'] + 0x1418: 6, segments[9]['address'] + 0x57e: 2,
                    segments[0]['address'] + 0x1e2e: 2, segments[0]['address'] + 0x1e46: 0}
    if address in presentation:
        ret(presentation[address]); return
    if address == segments[11]['address'] + 0x1628:
        ret(8, 0); return
    fallback_animation(cpu, address, size, user)

store_hook.__globals__['hook'] = casting_hook
memory = bytes(cpu.mem_read(0, 0x100000)); heap = copy.deepcopy(native['heap']); next_handle = native['next_handle']
actors = []
for index in range(1, 256):
    object_handle = struct.unpack('<H', cpu.mem_read(0xd4960 + index * 2, 2))[0]
    actor = struct.unpack_from('<H', record(object_handle))[0] if object_handle else 0
    if actor:
        actors.append(actor)

traces = []
for case in range(32):
    cpu.mem_write(0, memory); native['heap'].clear(); native['heap'].update(copy.deepcopy(heap)); native['next_handle'] = next_handle
    for actor in actors:
        pointer, _ = native['heap'][actor]
        cpu.mem_write(0xd0000 + pointer + 10, b'\x0e\0')
    level = (1, 4, 15, 255)[case // 8]
    mana = (2, 1, 0, -1, 32767, -32768, 1, 2)[case % 8]
    proceed = case % 8 not in (2, 5, 6)
    status = (-1, 0, 1, 32767, -32768, 0, 2, 0)[case % 8]
    seed = (0x12345678 + case * 0x1020304) & 0xffffffff
    cpu.mem_write(0xd063e + 11 * 12, b'\x02'); cpu.mem_write(0xd0640 + 11 * 12, struct.pack('<h', 50))
    cpu.mem_write(0xd4d04, struct.pack('<H', level)); cpu.mem_write(0xd4d00, struct.pack('<h', mana))
    cpu.mem_write(0xd492e, struct.pack('<h', status)); cpu.mem_write(0xd4eb6, b'\x01\0')
    cpu.mem_write(0xd4eb2, struct.pack('<I', seed))
    for offset in (0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4e1e):
        cpu.mem_write(0xd0000 + offset, bytes(10 if offset == 0x4e1e else 2))
    texts = []; prompted = 0
    before = dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(), nextHandle=native['next_handle'],
                  records={str(handle): record(handle).hex() for handle in sorted(native['heap'])})
    call(22, 0xe4, [11])
    after = dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(), nextHandle=native['next_handle'],
                 records={str(handle): record(handle).hex() for handle in sorted(native['heap'])})
    traces.append(dict(before=before, after=after, level=level, mana=mana, status=status, seed=seed,
                       proceed=proceed, prompted=prompted, texts=texts))
    assert cpu.reg_read(UC_X86_REG_SP) == 0xe006
    assert (prompted > 0) == (mana < 2)

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), traces=traces, limits=[
    'Actual10a8:00e4/index11/01e0/116a, original mana RNG,146c status/message, type62 level+15 expiry and mode0 scheduler. Presentation imports are shims; creatures and unsupported active queues are disabled.',
    'Cases vary mana confirmation/cancellation/overdraw, level, signed Levitation status and RNG seed. No Windows rasterization or full-campaign equivalence is claimed.'
])
output = root / 'CastleOfTheWinds/evidence/ghidra/levitation-spell-cast-episode-1.json.gz'
with gzip.open(output, 'wt') as stream:
    json.dump(result, stream, separators=(',', ':'))
print(json.dumps(dict(cases=len(traces), prompts=sum(trace['prompted'] for trace in traces),
                      accepted=sum(trace['prompted'] == 0 or trace['proceed'] for trace in traces),
                      messages=sorted({message for trace in traces for message in trace['texts']})), indent=2))
