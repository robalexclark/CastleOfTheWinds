"""Full1320/1398/3914 flow with a scripted dialog choice invoking actual0000 learning."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
events=[];case=0;levels=0;selections=0;pause_digest=hashlib.sha256()
def flow_hook(cpu,address,size,user):
 global levels,selections
 if address==segments[9]['address']+0x57e:
  sp=cpu.reg_read(UC_X86_REG_SP);events.append((1,struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0]));ret(2);return
 if address==segments[12]['address']+0x4d72:
  sp=cpu.reg_read(UC_X86_REG_SP);args=struct.unpack('<7H',cpu.mem_read(0xd0000+sp+4,14));assert args[5] in (0x19,0x2a);events.extend(((2,args[5]),(6,args[4])));levels+=args[5]==0x19;ret(14,args[6]);return
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);events.append((3,struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0]));ret(4);return
 if address==segments[21]['address']+0x1e5c:events.append((5,0));ret(0);return
 if address==segments[11]['address']+0x14ac:
  pause_digest.update(struct.pack('<H',case)+cpu.mem_read(0xd4cfc,18)+cpu.mem_read(0xd063a,432)+cpu.mem_read(0xd081c,20)+cpu.mem_read(0xd4eb2,4))
  level=struct.unpack('<H',cpu.mem_read(0xd4d04,2))[0];table=bytes(cpu.mem_read(0xd063a,432));tier=max(1,(level>>1)&255);choices=[]
  for j in range(32):
   if table[j*12+2]>tier:break
   if table[j*12+4]==255:choices.append(j)
  assert choices;choice=choices[(case+level)%len(choices)];events.append((4,choice));selections+=1
  sp=cpu.reg_read(UC_X86_REG_SP)-6;cpu.mem_write(0xd0000+sp,struct.pack('<3H',0x14e9,segments[11]['address']>>4,choice));cpu.reg_write(UC_X86_REG_SP,sp);cpu.reg_write(UC_X86_REG_CS,segments[21]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=flow_hook
original=bytes(cpu.mem_read(0xd063a,432));digest=hashlib.sha256()
for case in range(1024):
 spells=bytearray(original)
 for j in range(32):
  if case%7==0:spells[j*12+4]=1
 spells[4]=1
 cpu.mem_write(0xd063a,bytes(spells));cpu.mem_write(0xd081c,struct.pack('<10h',*[j if j<case%11 else -1 for j in range(10)]))
 for offset,value in ((0x4cfc,12),(0x4cfe,30),(0x4d00,3),(0x4d02,8),(0x4d04,29 if case%17==0 else 1+case%5),(0x4c60,1+case%3),(0xae,case%5)):
  cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
 cpu.mem_write(0xd4ced,bytes((20+(case*7)%53,20+case%53)));cpu.mem_write(0xd4d06,struct.pack('<II',0,100));cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+case*1234567)&0xffffffff));events=[]
 call(12,0x1320,[30+case%2000,0]);digest.update(cpu.mem_read(0xd4cfc,18)+cpu.mem_read(0xd063a,432)+cpu.mem_read(0xd081c,20)+cpu.mem_read(0xd4eb2,4));digest.update(struct.pack('<H',len(events)))
 for kind,value in events:digest.update(struct.pack('<BH',kind,value))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=1024,pauseSha256=pause_digest.hexdigest(),levelGains=levels,spellSelections=selections,resultsSha256=digest.hexdigest(),limits=['Actual1320/1398, source RNG/stat growth,0000 learning and3914 cost refresh. Multiple level gains and full shortcut lists included.','Dialog creation is replaced by scripted eligible choice, jumping into actual learner with a native return frame. Status/menu/text calls logged; no interactive dialog or Windows appearance claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/experience-flow-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
