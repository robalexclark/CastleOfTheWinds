import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path
root=Path.cwd(); ev=root/'CastleOfTheWinds/evidence/ghidra'
with contextlib.redirect_stdout(io.StringIO()): ep=runpy.run_path(str(root/'CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py'))
source_path=ev/'episode-2-level-fourteen-fifth-moves-oracle.json.gz'
source_bytes=source_path.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != '8cbbfcb866dcd17d70d04ed6b8a53958211e66211167a8a4ca9bbdc42fc0b8bb': raise AssertionError('Recorded level-fourteen movement fixture changed.')
n=ep['native']; f=json.loads(gzip.decompress(source_bytes))
b=next(x for x in f['branches'] if x['action']==5 and any(c[1]=='You feel a tug on your purse' for c in x['statusDelta']))
s=b['source']; d=bytearray.fromhex(s['dataSegment']); struct.pack_into('<I',d,0x4fca,0xc4c4)
cpu,base,g=n['cpu'],n['base'],n['globals_'];cpu.mem_write(base,bytes(d));g['heap'].clear();g['global_blocks'].clear()
for a in s['allocations']:
 h,r=a['handle'],bytes.fromhex(a['hex']);p=struct.unpack_from('<H',d,h)[0];g['heap'][h]=p,len(r);cpu.mem_write(base+p,bytes(r))
for a in s['globalAllocations']:
 block={k:a[k] for k in ('offset','length','segment')};g['global_blocks'][a['handle']]=block;cpu.mem_write(block['segment']*16+block['offset'],bytes.fromhex(a['hex']))
g['next_handle']=s['nextHandle'];g['next_pointer']=s['nextPointer'];g['next_global_handle'][0]=s['nextGlobalHandle'];g['next_global_offset'][0]=s['nextGlobalOffset'];g['next_global_segment'][0]=s['nextGlobalSegment'];ep['reusable_local_blocks'].clear()
for h,o,v in ((0x6008,18,10000),(0x6006,12,10000),(0x6006,16,10000),(0x6852,18,61)):
 p,l=g['heap'][h];r=bytearray(cpu.mem_read(base+p,l));struct.pack_into('<I',r,o,v);cpu.mem_write(base+p,bytes(r))
source=dict(s);source['dataSegment']=bytes(d).hex();source['allocations']=[]
for a in s['allocations']:
 h=a['handle'];p,l=g['heap'][h];source['allocations'].append(dict(handle=h,length=l,hex=bytes(cpu.mem_read(base+p,l)).hex()))
g['status_calls'].clear();g['user_calls'].clear();n['start_transition_trace']();n['invoke_player_action'](5);t=n['stop_transition_trace']();out=n['capture']()
if not any(call[1] == 'You feel a tug on your purse' for call in out['statusCalls']): raise AssertionError('Native did not take the successful currency branch.')
result=dict(nativeSourceSha256=n['native']['SOURCE_HASH'],sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),source=source,action=5,trace=t,state=out,statusDelta=out['statusCalls'],limits=["Controlled purse quantities and seed on recorded fifth-frontier action-5 input.","Nonempty item theft and escape handling remain guarded."])
path=ev/'episode-2-level-fourteen-thief-failed-currency-oracle.json.gz';encoded=gzip.compress(json.dumps(result,separators=(',',':')).encode(),compresslevel=9,mtime=0);path.write_bytes(encoded)
print(json.dumps(dict(output=str(path),compressedSha256=hashlib.sha256(encoded).hexdigest(),sourceDataSha256=hashlib.sha256(bytes(d[:0x6000])).hexdigest(),trace=t,statusDelta=out['statusCalls']),indent=2))
