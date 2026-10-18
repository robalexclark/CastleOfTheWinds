"""Original Magic Arrow1602/1e02 icon path, alternating background saves/restores and10cs waits."""
import contextlib,io,runpy,struct,json,gzip,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
fallback=animation_hook;operations=[];buffers=0
def projectile_hook(cpu,address,size,user):
 global buffers
 sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 if address==segments[11]['address']+0x1e92:
  buffers+=1;ret(2,0x6000+buffers);return
 if address==segments[11]['address']+0x1f08:operations.append(['free',*struct.unpack('<H',cpu.mem_read(args,2))]);ret(2);return
 if address==segments[21]['address']+0x1cb4:operations.append(['wait',*struct.unpack('<H',cpu.mem_read(args,2))])
 if address in stubs:
  module,ordinal=stubs[address]
  if (module,ordinal)==(3,66):operations.append(['getDC']);ret(2,0x7777 if get_dc else 0);return
  if (module,ordinal)==(3,174):
   name,seg,instance=struct.unpack('<3H',cpu.mem_read(args,6));operations.append(['loadIcon',name]);ret(6,0x1000+name if icon_ok else 0);return
  if (module,ordinal)==(3,84):
   icon,y,x,dc=struct.unpack('<4H',cpu.mem_read(args,8));operations.append(['icon',x,y,icon,dc]);ret(8,1);return
  if (module,ordinal)==(2,34):operations.append(['blit',*struct.unpack('<10H',cpu.mem_read(args,20))]);ret(20,1);return
 fallback(cpu,address,size,user)
store_hook.__globals__['hook']=projectile_hook;traces=[];seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
for case in range(256):
 cpu.mem_write(0,memory);origin=(rand(48),rand(40));target=origin if case%16==0 else (rand(48),rand(40));scroll=(rand(10),rand(10));enabled=case%32!=29;get_dc=case%32!=30;icon_ok=case%32!=31;phase=4 if case%8==0 else 1
 start=(0,4320000,8639995)[case%3];step=(1,10,25)[case//3%3];operations=[];buffers=0
 cpu.mem_write(0xd00b6,struct.pack('<H',enabled));cpu.mem_write(0xd4eb6,struct.pack('<H',phase));cpu.mem_write(0xd3d84,struct.pack('<H',scroll[0]));cpu.mem_write(0xd4be8,struct.pack('<H',scroll[1]));random=bytes(cpu.mem_read(0xd4eb2,4))
 animation_state=fallback.__globals__;animation_state.update(start=start,step=step,clock_reads=0)
 call(22,0x1602,[0,target[0],target[1],origin[0],origin[1]])
 assert bytes(cpu.mem_read(0xd4eb2,4))==random
 traces.append(dict(origin=origin,target=target,scroll=scroll,enabled=enabled,getDC=get_dc,iconOK=icon_ok,phase=phase,start=start,step=step,buffers=buffers,clockReads=animation_state['clock_reads'],operations=operations))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/projectile-animation-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual1602(kind0),1e02,1cb4, multiply/divide and clock arithmetic.256 valid48x40 origins/targets, all octants, equal endpoints, scroll0..9, option/GetDC/icon failure and phase4. GDI/DC creation and pixel blits logged, no gameplay RNG changes.','Synthetic GDI handles and deterministic clock. Original Windows/browser pixels and actual-device timing remain unverified. Other projectile kinds/explosion effects not covered.']),output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),icons=sum(sum(op[0]=='icon' for op in t['operations']) for t in traces),waits=sum(sum(op[0]=='wait' for op in t['operations']) for t in traces))))
