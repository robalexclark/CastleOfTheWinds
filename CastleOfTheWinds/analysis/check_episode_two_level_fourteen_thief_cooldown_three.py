"""Capture a native Thief cooldown decrement from three to two."""
import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path
root=Path(__file__).resolve().parents[2]; evidence=root/'CastleOfTheWinds/evidence/ghidra'
source_path=evidence/'episode-2-level-fourteen-thief-item-oracle.json.gz'; source_bytes=source_path.read_bytes()
if hashlib.sha256(source_bytes).hexdigest()!='f44ee1ef93701b51b8086b14c166bf33c41cc2306a841ca024fa43fe03a02686': raise AssertionError('Item-theft fixture changed.')
with contextlib.redirect_stdout(io.StringIO()): harness=runpy.run_path(str(root/'CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py'))
native=harness['native']; saved=json.loads(gzip.decompress(source_bytes))['state']; data=bytearray.fromhex(saved['dataSegment']);cpu,base,g=native['cpu'],native['base'],native['globals_'];menu=g['segments'][26];cpu.mem_write(menu['address']+0x049e,b'\xcb');cpu.mem_write(base,bytes(data));g['heap'].clear();g['global_blocks'].clear()
for a in saved['allocations']:
 h,r=a['handle'],bytes.fromhex(a['hex']);p=struct.unpack_from('<H',data,h)[0];g['heap'][h]=p,len(r);cpu.mem_write(base+p,r)
for a in saved['globalAllocations']:
 block={k:a[k] for k in ('offset','length','segment')};g['global_blocks'][a['handle']]=block;cpu.mem_write(block['segment']*16+block['offset'],bytes.fromhex(a['hex']))
g['next_handle'],g['next_pointer']=saved['nextHandle'],saved['nextPointer'];g['next_global_handle'][0]=saved['nextGlobalHandle'];g['next_global_offset'][0]=saved['nextGlobalOffset'];g['next_global_segment'][0]=saved['nextGlobalSegment'];harness['reusable_local_blocks'].clear()
actor_handle=0x684c;p,length=g['heap'][actor_handle];actor=bytearray(cpu.mem_read(base+p,length));inventory=struct.unpack_from('<H',actor,8)[0];invp,invlen=g['heap'][inventory];inv=bytes(cpu.mem_read(base+invp,invlen));count=struct.unpack_from('<H',inv,36)[0];children=[struct.unpack_from('<H',inv,43+i*5)[0] for i in range(count)]
if children[:2]!=[0x6850,0x6004]: raise AssertionError(f'Captured purse/Amulet contents changed: {children}')
struct.pack_into('<H',actor,30,3);struct.pack_into('<H',actor,32,3);cpu.mem_write(base+p,bytes(actor))
source=dict(saved);source['dataSegment']=bytes(data).hex();source['allocations']=[dict(handle=h,length=n,hex=bytes(cpu.mem_read(base+p,n)).hex()) for h,(p,n) in sorted(g['heap'].items())]
g['status_calls'].clear();g['user_calls'].clear();native['start_transition_trace']();native['invoke_player_action'](1);trace=native['stop_transition_trace']();state=native['capture']()
actor=next(bytes.fromhex(a['hex']) for a in state['allocations'] if a['handle']==actor_handle);inv=next(bytes.fromhex(a['hex']) for a in state['allocations'] if a['handle']==inventory);count=struct.unpack_from('<H',inv,36)[0];remaining=[struct.unpack_from('<H',inv,43+i*5)[0] for i in range(count)]
if struct.unpack_from('<H',actor,30)[0]&3 != 3 or struct.unpack_from('<H',actor,32)[0]!=2 or remaining!=[0x6850,0x6004] or 0x6004 not in {a['handle'] for a in state['allocations']}: raise AssertionError(f'Native cooldown decrement changed: actor={actor.hex()}, inventory={inv.hex()}, allocations contain amulet={0x6004 in {a["handle"] for a in state["allocations"]}}')
result=dict(nativeSourceSha256=native['native']['SOURCE_HASH'],sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),source=source,action=1,trace=trace,state=state,statusDelta=state['statusCalls'],presentationShims=[dict(segment='10d0',offset='049e',operation='RETF',reason='inventory menu refresh from preceding captured Amulet theft')],limits=['Exact recorded item-theft result with state3 and cooldown3 substituted before the next native action.','Other cooldown values and post-expiry Thief behavior remain separate cases.'])
out=evidence/'episode-2-level-fourteen-thief-cooldown-three-oracle.json.gz';encoded=gzip.compress(json.dumps(result,separators=(',',':')).encode(),compresslevel=9,mtime=0);out.write_bytes(encoded)
print(json.dumps(dict(output=str(out),compressedSha256=hashlib.sha256(encoded).hexdigest(),actor=actor.hex(),remainingChildren=list(map(hex,remaining)),randomCalls=trace['randomCalls'],statusDelta=state['statusCalls']),indent=2))
