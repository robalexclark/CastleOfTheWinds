"""Execute the five native resistance spell casts through their expiry and scheduler paths."""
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
for spell_index in range(18, 23):
    for variant, mana in enumerate((4, 3, 2, 2, 0, 0, -5, 32767)):
        cpu.mem_write(0, memory); native['heap'].clear(); native['heap'].update(copy.deepcopy(heap)); native['next_handle'] = next_handle
        for actor in actors:
            pointer, _ = native['heap'][actor]
            cpu.mem_write(0xd0000 + pointer + 10, b'\x0e\0')
        level = (1, 10, 45, 99, 0, 20, 255, 5)[variant]
        resistance = (-2, -1, 0, 1, 32767, -32768, 5, 0)[variant]
        proceed = variant not in (2, 4)
        enabled = variant != 6
        start = 8639950 if variant == 7 else 0; step = 100
        cpu.mem_write(0xd063e + spell_index * 12, b'\x03')
        assert struct.unpack('<H', cpu.mem_read(0xd0640 + spell_index * 12, 2))[0] == 50
        cpu.mem_write(0xd4d00, struct.pack('<h', mana)); cpu.mem_write(0xd4d04, struct.pack('<H', level))
        cpu.mem_write(0xd4cea, bytes((45,))); cpu.mem_write(0xd4cee, bytes((45,)))
        for offset in (0x4cf2, 0x4cf6, 0x4cfa):
            cpu.mem_write(0xd0000 + offset, b'\0')
        cpu.mem_write(0xd4918, bytes(10)); cpu.mem_write(0xd4918 + (spell_index - 18) * 2, struct.pack('<h', resistance))
        cpu.mem_write(0xd4eb6, b'\x01\0'); cpu.mem_write(0xd00b6, struct.pack('<H', int(enabled)))
        cpu.mem_write(0xd4eb2, struct.pack('<I', (0x12345678 + spell_index * 0x1020304 + variant * 0x10001) & 0xffffffff))
        for offset in (0x504, 0x506, 0x4154, 0x4de0, 0x4ce6, 0x4e1e, 0x32e):
            cpu.mem_write(0xd0000 + offset, bytes(2))
        texts = []; operations = []; clock_reads = 0; prompted = 0
        animation_state = fallback_animation.__globals__
        animation_state.update(start=start, step=step, get_dc=True, region=True, operations=operations, clock_reads=0)

        def snapshot():
            return dict(data=bytes(cpu.mem_read(0xd0000, 65536)).hex(),
                        records={str(handle): record(handle).hex() for handle in sorted(native['heap'])},
                        nextHandle=native['next_handle'])

        before = snapshot(); call(22, 0xe4, [spell_index]); clock_reads = animation_state['clock_reads']
        traces.append(dict(spellIndex=spell_index, before=before, after=snapshot(), level=level, resistance=resistance,
                           mana=mana, proceed=proceed, prompted=prompted, enabled=enabled, start=start, step=step,
                           clockReads=clock_reads, texts=texts, operations=operations))

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), traces=traces, limits=[
    'Actual10a8:00e4/01e0 dispatcher calls for indices18–22, with the shipped50-unit action time, 2470 palette animation, 146c resistance update, level+10 expiry callback and mode0 scheduler charge. Indices21/22 have native dispatcher cases but are disabled (0xfe) in the shipped learning table; the fixture overrides the learned-cost byte only to exercise those direct dispatcher arms.',
    'The DOS clock and GDI/import boundaries are deterministic shims; creatures are inactive, resistance/mana/level bytes are controlled, and Windows rasterization/browser appearance are not established.'
])
output = root / 'CastleOfTheWinds/evidence/ghidra/resistance-spell-cast-episode-1.json.gz'
with gzip.open(output, 'wt') as stream:
    json.dump(result, stream, separators=(',', ':'))
print(json.dumps(dict(cases=len(traces), prompts=sum(trace['prompted'] for trace in traces),
                      animations=sum(bool(trace['operations']) for trace in traces),
                      messages=sorted({message for trace in traces for message in trace['texts']})), indent=2))
