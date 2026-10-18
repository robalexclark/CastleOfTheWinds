"""Original13fe(mode1) projectile clipping with actual actor/floor object records."""
import contextlib,io,runpy,struct,json,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
code=bytes(cpu.mem_read(segments[20]['address'],0x2400));clear=next(i for i in range(256) if not code[0x10e+i*4]&64);opaque=next(i for i in range(256) if code[0x10e+i*4]&64)
queries=[];actor_queries=[]
def clip_hook(cpu,address,size,user):
 if address in (segments[21]['address']+0x14e9,segments[21]['address']+0x1570):
  cell=cpu.reg_read(UC_X86_REG_BX)//3;queries.append([cell%64,cell//64])
 if address==segments[21]['address']+0x15ba:
  sp=cpu.reg_read(UC_X86_REG_SP);actor_queries.append(list(struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4))))
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=clip_hook
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
for index,actor in [(1,1),(2,0)]:
 handle=0x5f00+index*2;pointer=0x5f20+index*8
 cpu.mem_write(0xd4960+index*2,struct.pack('<H',handle));cpu.mem_write(0xd0000+handle,struct.pack('<H',pointer));cpu.mem_write(0xd0000+pointer,struct.pack('<4H',actor,7,0,0))
traces=[]
for case in range(2048):
 origin=(rand(64),rand(64));target=(rand(64),rand(64));raw=bytearray(12288)
 for y in range(64):
  for x in range(64):raw[(y*64+x)*3]=clear if case%4==0 else opaque if case%4==1 else (x*17+y*31+case)%256 if case%4==2 else opaque if (x*17+y*31+case)%29==0 else clear
 for y in range(64):
  for x in range(64):raw[(y*64+x)*3+2]=1 if (x*13+y*37+case)%11==0 else 2 if (x*13+y*37+case)%7==0 else 0
 cpu.mem_write(0xd0ce2,bytes(raw));cpu.mem_write(0xd4d1c,bytes((origin[1],origin[0])));cpu.mem_write(0xd5e00,struct.pack('<2H',*target));queries=[];actor_queries=[]
 call(22,0x13fe,[1,0x5e00,0x5e02]);result=struct.unpack('<2H',cpu.mem_read(0xd5e00,4));assert bytes(cpu.mem_read(0xd0ce2,12288))==raw
 traces.append(dict(origin=origin,target=target,result=result,queries=queries,actorQueries=actor_queries))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),clear=clear,opaque=opaque,definitions=[code[0x10e+i*4] for i in range(256)],traces=traces,limits=['Actual13fe(mode1),2260 and15ba;2048 all-octant rays with occupied actor records, floor-only records, opacity-first short circuit and endpoint exclusions. Loaded predicate bytes retained for synthetic high terrain.','No projectile animation, target damage, cast or scheduler integration claim.'])
with __import__('gzip').open(root/'CastleOfTheWinds/evidence/ghidra/projectile-clipping-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),terrainQueries=sum(len(t['queries']) for t in traces),actorQueries=sum(len(t['actorQueries']) for t in traces)),indent=2))
