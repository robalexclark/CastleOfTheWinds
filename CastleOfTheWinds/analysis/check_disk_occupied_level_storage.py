"""Run native disk-cache save/restore on an occupied area with active creature effects."""
import contextlib, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_DX

here = Path(__file__).resolve().parent
with contextlib.redirect_stdout(io.StringIO()):
    disk = runpy.run_path(str(here / 'check_disk_level_storage.py'))
    env = runpy.run_path(str(here / 'check_occupied_level_storage.py'))

disk_globals = disk['disk_hook'].__globals__
for name in ('cpu', 'segments', 'stubs', 'call', 'ret', 'native'):
    disk_globals[name] = env[name]
disk_globals['opening_hook'] = env['store_hook'].__globals__['hook']
disk_globals['code_segment'] = next(s for s in env['segments'] if s['data'][0x2ea:0x2f0] == bytes.fromhex('8cd89045558b'))
disk_globals['file_api'] = disk_globals['code_segment']['address']
disk_globals['disk_payload'] = bytearray(); disk_globals['read_offset'] = 0; disk_globals['file_was_read'] = False
disk_globals['write_calls'] = []; disk_globals['read_calls'] = []; disk_globals['temp_calls'] = []; disk_globals['open_calls'] = []
disk_globals['restoring'] = False; disk_globals['restore_handle'] = 0x6200
disk = disk_globals
env['store_hook'].__globals__['hook'] = disk['disk_hook']

cpu = env['cpu']; native = env['native']; call = env['call']; data_base = 0xd0000
def word(offset): return struct.unpack('<H', cpu.mem_read(data_base + offset, 2))[0]
def record(handle):
    pointer, length = native['heap'][handle]
    return bytes(cpu.mem_read(data_base + pointer, length))
def world_state():
    objects = {}
    for index in range(1, 256):
        handle = word(0x4960 + index * 2)
        if not handle: continue
        raw = record(handle); actor = struct.unpack_from('<H', raw)[0]
        objects[index] = dict(handle=handle, raw=raw, actor=actor, entity=record(actor) if actor else None)
    queue_handle = word(0x4154)
    return dict(map=bytes(cpu.mem_read(data_base + 0xce2, 0x3000)),
                local=bytes(cpu.mem_read(data_base + 0x4de0, 10)), queue=record(queue_handle),
                objects=objects, clock=struct.unpack('<I', cpu.mem_read(data_base + 0x3cfa, 4))[0])

before = world_state()
call(23, 0x24c2, [])
assert cpu.reg_read(UC_X86_REG_AX) == 1
written = bytes(disk['disk_payload'])
assert len(written) == 1384

kept = set()
def keep(handle):
    if handle in kept: return
    kept.add(handle); raw = record(handle)
    if raw[9] & 128:
        for index in range(struct.unpack_from('<H', raw, 36)[0]):
            child = struct.unpack_from('<H', raw, 43 + index * 5)[0]
            if child: keep(child)
keep(word(0x4dea))
for handle in list(native['heap']):
    if handle not in kept: del native['heap'][handle]
for offset, length in ((0xce2, 0x3000), (0x4960, 512), (0x4de0, 10), (0x4154, 2), (0x4eba, 2)):
    cpu.mem_write(data_base + offset, bytes(length))
disk['read_offset'] = 0; disk['restoring'] = True
call(23, 0x2776, [])
loaded_clock = cpu.reg_read(UC_X86_REG_AX) | (cpu.reg_read(UC_X86_REG_DX) << 16)
assert disk['file_was_read'] and disk['read_offset'] == len(written)
assert loaded_clock == before['clock'] and bytes(cpu.mem_read(data_base + 0xce2, 0x3000)) == before['map']
after = world_state()
assert len(after['objects']) == len(before['objects']) == 6
target_index = next(index for index, obj in before['objects'].items() if obj['actor'] == struct.unpack_from('<H', before['queue'], 8)[0])
target_actor = after['objects'][target_index]['actor']
for index, old in before['objects'].items():
    new = after['objects'][index]
    if old['raw'][4:] != new['raw'][4:] or (old['entity'] is None) != (new['entity'] is None):
        raise AssertionError(('object cache changed', index, old['raw'].hex(), new['raw'].hex()))
    if old['entity'] is None: continue
    expected = bytearray(old['entity']); struct.pack_into('<H', expected, 8, struct.unpack_from('<H', new['entity'], 8)[0]); struct.pack_into('<H', expected, 28, new['actor'])
    if expected != new['entity']: raise AssertionError(('creature cache changed', index))
expected_local = bytearray(before['local']); struct.pack_into('<H', expected_local, 4, target_actor)
expected_queue = bytearray(before['queue']); struct.pack_into('<H', expected_queue, 8, target_actor)
if after['local'] != expected_local or after['queue'] != expected_queue:
    raise AssertionError(('effect target remapping differs', after['local'].hex(), after['queue'].hex()))
entity_list = record(word(0x4eba))
assert struct.unpack_from('<H', entity_list)[0] == 4
assert set(struct.unpack_from('<4H', entity_list, 4)) == {obj['actor'] for obj in after['objects'].values() if obj['actor']}

result = dict(sourceSha256=hashlib.sha256((here.parents[1] / 'castwind/castle1/CASTLE1.EXE').read_bytes()).hexdigest(),
              bytes=len(written), writerCallCount=len(disk['write_calls']),
              writerBytes=sum(item[2] for item in disk['write_calls']), readerCallCount=len(disk['read_calls']),
              readerBytesConsumed=disk['read_offset'], tempNameInputs=disk['temp_calls'], openCalls=disk['open_calls'],
              savedClock=before['clock'], loadedClock=loaded_clock, objects=len(after['objects']),
              localBefore=before['local'].hex(), localAfter=after['local'].hex(),
              queueBefore=before['queue'].hex(), queueAfter=after['queue'].hex(), targetIndex=target_index,
              targetActor=target_actor,
              limits=['Original 10b0:24c2 and 10b0:2776 execute around current/queued supported creature effects on an occupied native area2 world.',
                      'Kernel temporary filename/open calls and the 1010 file-stream boundary use deterministic in-memory shims. This covers memory-backed file bytes, not Windows filename generation, filesystem failures, other callbacks or restart persistence.'])
evidence = here.parent / 'evidence/ghidra'
(evidence / 'disk-occupied-level-storage-episode-1.bin').write_bytes(written)
(evidence / 'disk-occupied-level-storage-episode-1.json').write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result, indent=2))
