"""Complete native fixed-area loader entry, occupied departures and cache revisits."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
ranges=[(0x96,2),(0x480,4),(0xce2,0x3000),(0x4960,512),(0x4d1c,4),(0x4de0,10),(0x4eb6,2),(0x522,140),(0x4d2e,16),(0x4eba,2),(0x4eb2,4),(0x3cfa,4)]
def capture(level,entry,elapsed):
 digest=hashlib.sha256()
 for offset,n in ranges:digest.update(cpu.mem_read(0xd0000+offset,n))
 for handle,(pointer,n) in sorted(native['heap'].items()):digest.update(struct.pack('<HH',handle,n)+cpu.mem_read(0xd0000+pointer,n))
 return dict(level=level,entry=entry,elapsed=elapsed,sha256=digest.hexdigest(),records={str(h):record(h).hex() for h in sorted(native['heap'])},data=bytes(cpu.mem_read(0xd0000,65536)).hex())
traces=[capture(2,0,0)]
for level,entry,elapsed in [(1,0,0),(2,0,6000),(0,2,0),(1,0,0),(2,0,12000)]:
 injure=level==1 and len(traces)==1
 if injure:
  for actor in result['actors']:
   p,_=native['heap'][actor['handle']];cpu.mem_write(0xd0000+p+2,struct.pack('<H',1))
 clock=struct.unpack('<I',cpu.mem_read(0xd3cfa,4))[0];cpu.mem_write(0xd3cfa,struct.pack('<I',clock+elapsed))
 width,height=(27,28) if level==0 else (48,40)
 for offset,value in ((0x495e,width),(0x4d68,height),(0x3d84,0),(0x4be8,0),(0x4dde,width),(0x3cf6,height)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
 call(11,0x494,[0,entry,level]);trace=capture(level,entry,elapsed);trace['injure']=injure;traces.append(trace)
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),ranges=ranges,traces=traces,limits=['Actual0494 constructor, occupied save/free/restore, recursive ownership, entity registration and0714 resume. All native logical heap records compared.','Host clock is advanced explicitly between transitions; no scheduler actions during those intervals. Presentation/global-memory imports shimmed. No browser, disk save, active effect queue or full campaign claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/occupied-transitions-episode-1.json').write_text(json.dumps(result,separators=(',',':'))+'\n')
print(json.dumps([{k:v for k,v in t.items() if k not in ('records','data')} for t in traces],indent=2))
