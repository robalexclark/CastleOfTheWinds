"""Original17c6 direction ordering with real coordinate and fallback cost helpers."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
vectors=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1));allowed=0;queries=[];chosen=None
def follow_hook(cpu,address,size,user):
 global chosen
 if address in (segments[18]['address']+0x1b1a,segments[18]['address']+0x18fe):
  sp=cpu.reg_read(UC_X86_REG_SP)
  if address==segments[18]['address']+0x1b1a:
   mode,x,y,p=struct.unpack('<4H',cpu.mem_read(0xd0000+sp+4,8));assert mode==2;queries.append((x,y));d=vectors.index((x-20,y-20));ret(8,int(bool(allowed&(1<<d))));return
  x,y,p=struct.unpack('<3H',cpu.mem_read(0xd0000+sp+4,6));chosen=(x,y);ret(6);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=follow_hook
digest=hashlib.sha256();cases=0
for actor in [a['handle'] for a in result['actors'][:3]]:
 pointer,n=native['heap'][actor]
 for heading in range(8):
  for allowed in range(256):
   cpu.mem_write(0xd0000+pointer+21,bytes((heading,20,20)));cpu.mem_write(0xd0000+pointer+14,struct.pack('<I',0x12345678));queries=[];chosen=None
   call(19,0x17c6,[pointer]);raw=record(actor);digest.update(bytes((raw[21],))+raw[14:18]+bytes((len(queries),)))
   for x,y in queries:digest.update(bytes((x,y)))
   digest.update(bytes(chosen or (255,255)));cases+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=cases,resultsSha256=digest.hexdigest(),limits=['Actual17c6,1546/11ae coordinate helpers and1140 fallback costs for three fixed species,8 headings and256 directional admission masks.','Entry predicate logs mode2 and supplies admission; successful18fe commit is intercepted. No full map relocation or rendered movement claim from this slice.'])
(root/'CastleOfTheWinds/evidence/ghidra/direction-following-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
