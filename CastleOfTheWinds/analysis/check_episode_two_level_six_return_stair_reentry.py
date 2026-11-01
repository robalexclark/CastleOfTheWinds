"""Capture action10 from the exact returned level-six state with native level seven cached."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
root=Path.cwd(); ev=root/'CastleOfTheWinds/evidence/ghidra'
pbytes=(ev/'episode-2-level-seven-southwest-return-third-movement-oracle.json.gz').read_bytes()
p=json.loads(gzip.decompress(pbytes))
f=next(f for f in p['frontiers'] if f['firstAction']==1 and f['secondAction']==3)
s=next(c['state'] for c in f['cases'] if c['action']==6)
assert s['sha256']=='f4b152b614f6f4de9e904fe7938a3b31684f946981ef8ff448747b02098ffc4f'
with contextlib.redirect_stdout(io.StringIO()): h=runpy.run_path(str(root/'CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py'))
n,cpu=h['native'],h['native']['cpu']; g=n['globals_']; base=n['base']; data=bytes.fromhex(s['dataSegment']); cpu.mem_write(base,data); g['heap'].clear();g['global_blocks'].clear()
for it in s['allocations']:
 handle,rec=it['handle'],bytes.fromhex(it['hex']); ptr=struct.unpack_from('<H',data,handle)[0];g['heap'][handle]=(ptr,len(rec));cpu.mem_write(base+ptr,rec)
for it in s.get('globalAllocations',[]):
 b={k:it[k] for k in ('offset','length','segment')};g['global_blocks'][it['handle']]=b;cpu.mem_write(b['segment']*16+b['offset'],bytes.fromhex(it['hex']))
g['next_handle'],g['next_pointer']=s['nextHandle'],s['nextPointer']
for name,key in [('next_global_handle','nextGlobalHandle'),('next_global_offset','nextGlobalOffset'),('next_global_segment','nextGlobalSegment')]:
 if key in s:g[name][0]=s[key]
h['reusable_local_blocks'].clear()
# Earlier returns filled the harness's E000 and F000 synthetic selectors; C000 is unused and collision-checked by the allocator shim.
g['next_global_segment'][0]=0xC000; g['next_global_offset'][0]=0x1000
assert n['capture']()['sha256']==s['sha256']
g['status_calls'].clear();g['user_calls'].clear();n['start_transition_trace']()
try:n['invoke_player_action'](10)
finally:trace=n['stop_transition_trace']()
out=dict(sourceFixtureSha256=hashlib.sha256(pbytes).hexdigest(),sourceResultSha256=p['resultSha256'],sourceStateSha256=s['sha256'],prefix=[1,3,6],action=10,trace=trace,statusCalls=g['status_calls'].copy(),state=n['capture']())
out['resultSha256']=hashlib.sha256(json.dumps(out,sort_keys=True,separators=(',',':')).encode()).hexdigest()
blob=gzip.compress(json.dumps(out,separators=(',',':')).encode(),compresslevel=9,mtime=0)
(ev/'episode-2-level-six-return-stair-reentry-oracle.json.gz').write_bytes(blob)
print(json.dumps(dict(output='episode-2-level-six-return-stair-reentry-oracle.json.gz',resultSha256=out['resultSha256'],compressedSha256=hashlib.sha256(blob).hexdigest(),calls=len(trace['handlerCalls']),rng=len(trace['randomCalls']),messages=g['status_calls']),indent=2))
