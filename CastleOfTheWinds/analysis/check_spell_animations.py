"""Native healing/shield animation RNG and drawing with deterministic clock and successful GDI imports."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
operations=[];clock_reads=0
start=0;step=100;get_dc=True;region=True
def animation_hook(cpu,address,size,user):
 global clock_reads
 sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 if address==segments[2]['address']+0xa38:
  p=struct.unpack('<H',cpu.mem_read(args,2))[0];t=(start+clock_reads*step)%8640000;clock_reads+=1
  hour,t=divmod(t,360000);minute,t=divmod(t,6000);second,hundredth=divmod(t,100)
  cpu.mem_write(0xd0000+p,bytes((hour,minute,second,hundredth)));ret(0);return
 if address==segments[20]['address']+0x1326:
  operations.append(['redraw',*struct.unpack('<3h',cpu.mem_read(args,6))]);ret(6);return
 if address in stubs:
  module,ordinal=stubs[address]
  if module==3 and ordinal==66:
   ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4));caller=(cs<<4)+ip
   if segments[21]['address']+0x2096<=caller<segments[21]['address']+0x2636:ret(2,0x7777 if get_dc else 0);return
  if module==3 and ordinal==68:ret(4,1);return
  if module==2 and ordinal in (4,19,20,23,31,44,54,69):
   n={4:4,19:6,20:6,23:18,31:10,44:4,54:8,69:2}[ordinal]
   values=list(struct.unpack('<'+'H'*(n//2),cpu.mem_read(args,n)))
   operations.append([ordinal,*values]);ret(n,0x6666 if ordinal==54 and region else 1 if ordinal!=54 else 0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=animation_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];traces=[]
for kind,entry in [('heal',0x2470),('shield',0x228a)]:
 for case in range(24):
  cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
  start=(0,4320000,8639950)[case%3];step=(25,100,250)[case//3%3];get_dc=case!=18;region=case!=19
  enabled=case!=20;phase=4 if case==21 else 1;state=(0x12345678+case)&0xffffffff
  cpu.mem_write(0xd00b6,struct.pack('<H',enabled));cpu.mem_write(0xd4eb6,struct.pack('<H',phase));cpu.mem_write(0xd4eb2,struct.pack('<I',state))
  operations=[];clock_reads=0;call(22,entry,[5,7])
  draws=[op for op in operations if op[0]==(31 if kind=='heal' else 20)]
  batches=(100+step-1)//step if enabled and phase==1 and get_dc else 0
  assert len(draws)==batches*100 and clock_reads==(batches+1 if enabled and phase==1 else 0)
  if not batches:assert struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0]==state
  assert all(160<=op[4 if kind=='heal' else 2]<192 and 224<=op[3 if kind=='heal' else 1]<256 for op in draws)
  traces.append(dict(kind=kind,start=start,step=step,getDC=get_dc,region=region,enabled=enabled,phase=phase,state=state,clockReads=clock_reads,random=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],operations=operations))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual healing2470/shield228a, original RNG and time arithmetic; successful GDI calls logged, deterministic DOS clock injected at1010:0a38. Disabled/phase/GetDC/region gates and midnight rollover included.','No native rasterization, real hardware timing, browser presentation or full cast/effect/scheduler integration claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/spell-animations-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),drawCounts=[len(t['operations']) for t in traces],clockReads=[t['clockReads'] for t in traces]),indent=2))
