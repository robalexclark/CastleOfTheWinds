"""Original13fe(mode0) spell ray clipping and exact terrain-query order, all octants."""
import contextlib,io,runpy,struct,json,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
code=bytes(cpu.mem_read(segments[20]['address'],0x2400));clear=next(i for i in range(256) if not code[0x10e+i*4]&64);opaque=next(i for i in range(256) if code[0x10e+i*4]&64)
queries=[]
def clip_hook(cpu,address,size,user):
 if address in (segments[21]['address']+0x14e9,segments[21]['address']+0x1570):
  cell=cpu.reg_read(UC_X86_REG_BX)//3;queries.append([cell%64,cell//64])
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=clip_hook
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
traces=[]
for case in range(4096):
 origin=(rand(64),rand(64));target=(rand(64),rand(64));raw=bytearray(12288)
 for y in range(64):
  for x in range(64):raw[(y*64+x)*3]=clear if case%4==0 else opaque if case%4==1 else (x*17+y*31+case)%256 if case%4==2 else opaque if (x*17+y*31+case)%29==0 else clear
 cpu.mem_write(0xd0ce2,bytes(raw));cpu.mem_write(0xd4d1c,bytes((origin[1],origin[0])));cpu.mem_write(0xd5e00,struct.pack('<2H',*target));queries=[]
 call(22,0x13fe,[0,0x5e00,0x5e02]);result=struct.unpack('<2H',cpu.mem_read(0xd5e00,4));assert bytes(cpu.mem_read(0xd0ce2,12288))==raw
 traces.append(dict(origin=origin,target=target,result=result,queries=queries))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),clear=clear,opaque=opaque,definitions=[code[0x10e+i*4] for i in range(256)],traces=traces,limits=['Actual13fe(mode0) and2260 original opacity predicate; native queried-cell order logged before real predicate calls.4096 valid0..63 rays, all octants, equal endpoints and four terrain patterns across all256 loaded predicate bytes (synthetic high tile values can index relocated code beyond terrain data).','No endpoint opacity check, no occupant stop in mode0; no map mutation. Other modes/target UI/Light effect separate.'])
(root/'CastleOfTheWinds/evidence/ghidra/spell-clipping-episode-1.json').write_text(json.dumps(result,separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(traces),queries=sum(len(t['queries']) for t in traces),clipped=sum(t['result']!=t['target'] for t in traces)),indent=2))
