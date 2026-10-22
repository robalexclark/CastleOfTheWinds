"""Execute complete native Neutralize Poison spell casts, animation, queue removal and scheduler."""
import contextlib, copy, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

root = Path(__file__).resolve().parents[2]
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({key: value for key, value in env.items() if not key.startswith('__')})
native = hook.__globals__
texts = []; prompted = 0; proceed = True
fallback_animation = animation_hook

def timed_record(effects):
    return struct.pack('<HH', len(effects), max(1, len(effects))) + b''.join(struct.pack('<5H', *effect) for effect in effects)

def install_timed_list(offset, handle, effects):
    if not effects:
        return
    raw = timed_record(effects)
    assert handle not in native['heap']
    occupied = [(pointer, pointer + size) for pointer, size in native['heap'].values()]
    pointer = next((candidate for candidate in range(0x8000, 0x10000 - len(raw), 0x100)
                    if all(candidate + len(raw) <= start or end <= candidate for start, end in occupied)), None)
    assert pointer is not None, 'no non-overlapping data-segment heap space for synthetic timed list'
    native['heap'][handle] = (pointer, len(raw))
    cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))
    cpu.mem_write(0xd0000 + pointer, raw)
    cpu.mem_write(0xd0000 + offset, struct.pack('<H', handle))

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

queue_states = [
    ([], []),
    ([(1, 32, 6, 7, 8)], []),
    ([], [(2, 32, 9, 10, 11)]),
    ([(1, 32, 12, 13, 14), (2, 32, 15, 16, 17)], [(3, 32, 18, 19, 20)]),
    ([(1, 32, 21, 22, 23), (2, 32, 24, 25, 26), (3, 32, 27, 28, 29)],
     [(1, 32, 30, 31, 32), (2, 32, 33, 34, 35)]),
]
traces = []
for case in range(40):
    cpu.mem_write(0, memory); native['heap'].clear(); native['heap'].update(copy.deepcopy(heap)); native['next_handle'] = next_handle
    for actor in actors:
        pointer, _ = native['heap'][actor]
        cpu.mem_write(0xd0000 + pointer + 10, b'\x0e\0')
    mana = (2, 1, 0, -1, -5, 32767, -32768, 4)[case % 8]
    proceed = (case // 8) % 2 == 0
    cpu.mem_write(0xd063e + 12 * 12, b'\x03'); cpu.mem_write(0xd0640 + 12 * 12, struct.pack('<h', 50))
    cpu.mem_write(0xd4d00, struct.pack('<h', mana)); cpu.mem_write(0xd4d04, struct.pack('<H', 45))
    cpu.mem_write(0xd4eb6, b'\x01\0'); cpu.mem_write(0xd4eb2, struct.pack('<I', (0x12345678 + case * 0x1020304) & 0xffffffff))
    for offset in (0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4e1e, 0x032e):
        cpu.mem_write(0xd0000 + offset, bytes(2))
    slow, fast = queue_states[case % len(queue_states)]
    install_timed_list(0x504, 0xb000, slow)
    install_timed_list(0x506, 0xb002, fast)
    enabled = case % 7 != 0; phase = 1
    get_dc = case % 13 != 0; region = case % 17 != 0
    start = 8639950 if case % 2 else 0; step = 25 if case % 3 else 100
    cpu.mem_write(0xd00b6, struct.pack('<H', int(enabled))); cpu.mem_write(0xd4eb6, struct.pack('<H', phase))
    texts = []; operations = []; clock_reads = 0; prompted = 0
    animation_state = fallback_animation.__globals__
    animation_state.update(start=start, step=step, get_dc=get_dc, region=region, operations=operations, clock_reads=0)
    def snapshot():
        return dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                    records={str(handle): record(handle).hex() for handle in sorted(native['heap'])})
    before = snapshot(); call(22, 0xe4, [12]); clock_reads = animation_state['clock_reads']; after = snapshot()
    traces.append(dict(before=before, after=after, proceed=proceed, prompted=prompted, mana=mana,
                       queueCase=case % len(queue_states), enabled=enabled, phase=phase, getDC=get_dc,
                       region=region, start=start, step=step, clockReads=clock_reads,
                       texts=texts, operations=operations))

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), traces=traces, limits=[
    'Actual10a8:00e4/index12/01e0 and1080:070a case0x78, with type32 removal from both timed lists, original mana RNG, 2470 animation RNG and the50-unit scheduler.',
    'Deterministic clock, successful/logged GDI boundaries, UI/sound/input shims and inactive creatures. Timed lists contain synthetic type32 records; no Windows rasterization or full-campaign equivalence is claimed.'
])
output = root / 'CastleOfTheWinds/evidence/ghidra/neutralize-poison-cast-episode-1.json.gz'
with gzip.open(output, 'wt') as stream:
    json.dump(result, stream, separators=(',', ':'))
print(json.dumps(dict(cases=len(traces), prompts=sum(trace['prompted'] for trace in traces),
                      accepted=sum(trace['prompted'] == 0 or trace['proceed'] for trace in traces),
                      messages=sorted({message for trace in traces for message in trace['texts']}),
                      animationCalls=sum(bool(trace['operations']) for trace in traces)), indent=2))
