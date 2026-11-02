"""Capture one native due turn after the recorded level-fourteen Thief escape."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
root=Path(__file__).resolve().parents[2]; evidence=root/'CastleOfTheWinds/evidence/ghidra'
source_path=evidence/'episode-2-level-fourteen-thief-escape-oracle.json.gz'; source_bytes=source_path.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != 'db6dd273757421d90c2e2db746369a2923e5ad2daafbf247d2c04c6dbc39fdcf': raise AssertionError('Escape fixture changed.')
with contextlib.redirect_stdout(io.StringIO()): harness=runpy.run_path(str(root/'CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py'))
native=harness['native']; saved=json.loads(gzip.decompress(source_bytes))['state']; data=bytearray.fromhex(saved['dataSegment']); cpu,base,g=native['cpu'],native['base'],native['globals_'];cpu.mem_write(base,bytes(data));g['heap'].clear();g['global_blocks'].clear()
for a in saved['allocations']:
 h,r=a['handle'],bytes.fromhex(a['hex']);p=struct.unpack_from('<H',data,h)[0];g['heap'][h]=p,len(r);cpu.mem_write(base+p,r)
for a in saved['globalAllocations']:
 block={k:a[k] for k in ('offset','length','segment')};g['global_blocks'][a['handle']]=block;cpu.mem_write(block['segment']*16+block['offset'],bytes.fromhex(a['hex']))
g['next_handle'],g['next_pointer']=saved['nextHandle'],saved['nextPointer'];g['next_global_handle'][0]=saved['nextGlobalHandle'];g['next_global_offset'][0]=saved['nextGlobalOffset'];g['next_global_segment'][0]=saved['nextGlobalSegment'];harness['reusable_local_blocks'].clear()
source=dict(saved);source['allocations']=[dict(handle=a['handle'],length=a['length'],hex=a['hex']) for a in saved['allocations']]
g['status_calls'].clear();g['user_calls'].clear();native['start_transition_trace']();native['invoke_player_action'](5);trace=native['stop_transition_trace']();state=native['capture']()
actor=next(bytes.fromhex(a['hex']) for a in state['allocations'] if a['handle']==0x684c)
if (actor[23],actor[22],struct.unpack_from('<H',actor,30)[0],struct.unpack_from('<H',actor,32)[0]) != (11,24,3,719): raise AssertionError(f'Native cooldown continuation changed: {actor.hex()}')
result=dict(nativeSourceSha256=native['native']['SOURCE_HASH'],sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),source=source,action=5,trace=trace,state=state,statusDelta=state['statusCalls'],limits=['Exact state immediately after the captured level-fourteen escape, followed by action5.','Other cooldown ticks and expiry remain separate cases.'])
out=evidence/'episode-2-level-fourteen-thief-cooldown-oracle.json.gz';encoded=gzip.compress(json.dumps(result,separators=(',',':')).encode(),compresslevel=9,mtime=0);out.write_bytes(encoded)
print(json.dumps(dict(output=str(out),compressedSha256=hashlib.sha256(encoded).hexdigest(),actor=actor.hex(),randomCalls=trace['randomCalls'],statusDelta=state['statusCalls']),indent=2))
