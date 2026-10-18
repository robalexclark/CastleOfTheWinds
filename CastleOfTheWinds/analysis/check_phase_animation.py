"""Original Phase Door pixel permutation and16 one-centisecond waits, with synthetic source pixels."""
import contextlib,io,runpy,struct,json,gzip,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
fallback=animation_hook;samples=[];writes=[];waits=[]
def phase_hook(cpu,address,size,user):
 sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 if address in stubs and stubs[address]==(2,83):
  y,x,dc=struct.unpack('<3H',cpu.mem_read(args,6));samples.append([x,y,dc]);color=0xffffffff if invalid and (x+y*32)%7==0 else x|(y<<8)|((x^y)<<16)
  cpu.reg_write(UC_X86_REG_DX,color>>16);ret(6,color&65535);return
 if address in stubs and stubs[address]==(2,31):
  low,high,y,x,dc=struct.unpack('<5H',cpu.mem_read(args,10));writes.append([x,y,low|(high<<16),dc]);ret(10,1);return
 if address==segments[21]['address']+0x1cb4:waits.append(struct.unpack('<H',cpu.mem_read(args,2))[0])
 fallback(cpu,address,size,user)
store_hook.__globals__['hook']=phase_hook;traces=[]
for case in range(12):
 cpu.mem_write(0,memory);start=(0,4320000,8639995)[case%3];step=(1,10)[case//3%2];invalid=case>=6;samples=[];writes=[];waits=[]
 animation_state=fallback.__globals__;animation_state.update(start=start,step=step,clock_reads=0)
 x,y=case*17,case*23;before=bytes(cpu.mem_read(0xd4eb2,4));call(22,0x37cc,[y,x,0x1111,0x2222])
 assert bytes(cpu.mem_read(0xd4eb2,4))==before and len(samples)==1024 and waits==[1]*16
 assert len({tuple(sample[:2]) for sample in samples})==1024
 traces.append(dict(x=x,y=y,start=start,step=step,invalid=invalid,samples=samples,writes=writes,waits=waits,clockReads=animation_state['clock_reads']))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/phase-animation-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual37cc/1cb4; logged GETPIXEL/SETPIXEL with deterministic synthetic24-bit source colors and CLR_INVALID skips.12 traces include midnight and real busy-wait arithmetic; unchanged gameplay RNG.','Offscreen terrain/avatar composition3854 and actual Windows/browser rasterization remain outside this pixel-copy oracle.']),output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),samples=sum(len(t['samples']) for t in traces),writes=sum(len(t['writes']) for t in traces),waits=sum(len(t['waits']) for t in traces))))
