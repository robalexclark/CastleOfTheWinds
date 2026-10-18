"""Execute original container orchestration with controlled recursive create/insert/free outcomes."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
seed=0x12345678
active=False;events=bytearray();ordinal=0;test=0
original_hook=hook
def content_hook(cpu,address,size,user):
 global active,ordinal
 if address in (segments[14]['address']+0x58f,segments[14]['address']+0xbf2):active=True
 if active and address==segments[13]['address']+0x7c2:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,subtype,kind,level=struct.unpack('<4H',cpu.mem_read(0xd0000+sp+4,8))
  before=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0];after=before
  for _ in range(1+ordinal%3):after=(after*69069+1)&0xffffffff
  cpu.mem_write(0xd4eb2,struct.pack('<I',after))
  handle=0 if (test>>(ordinal%8))&1 else 0x6100+ordinal*2
  events.extend(struct.pack('<6H2I',1,mode,subtype,kind,level,handle,before,after));ordinal+=1;ret(8,handle);return
 if active and address==segments[13]['address']+0x162:
  sp=cpu.reg_read(UC_X86_REG_SP);check,slot,parent,item=struct.unpack('<4H',cpu.mem_read(0xd0000+sp+4,8));assert parent==0x6000
  success=0 if (test>>(8+(ordinal-1)%4))&1 else 1
  events.extend(struct.pack('<5H',2,item,slot,check,success));ret(8,success);return
 if active and address==segments[13]['address']+0x66:
  sp=cpu.reg_read(UC_X86_REG_SP);item=struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0]
  events.extend(struct.pack('<2H',3,item));ret(2);return
 original_hook(cpu,address,size,user)
cpu.hook_del(hook_handle)
hook_handle=cpu.hook_add(UC_HOOK_CODE,content_hook)
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
h=hashlib.sha256();creates=0
for test in range(8192):
 kind=[15,16][test%2];subtype=(rand()>>16)%({15:6,16:14}[kind]);level=rand()&65535;mode=[0,32,160,96,64,1,65][test%7];random=rand()
 if test%8<4:level=[0,1,5,6][test%8]
 heap.clear();next_handle=0x6000;active=False;ordinal=0;events=bytearray();cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 cpu.mem_write(0xde000,struct.pack('<6H',0xf000,segments[1]['address']>>4,mode,subtype,kind,level))
 for reg,value in [(UC_X86_REG_CS,segments[13]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[13]['address']+0x7c2,segments[1]['address']+0xf000,count=100000)
 assert cpu.reg_read(UC_X86_REG_IP)==0xf000 and cpu.reg_read(UC_X86_REG_AX)==0x6000
 h.update(events);h.update(cpu.mem_read(0xd4eb2,4));creates+=ordinal
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,createCalls=creates,resultsSha256=h.hexdigest(),limits=['Original root dispatcher, container header and orchestration/chance RNG execute.','Nested factory calls use controlled RNG-consuming success/failure callbacks; insertion/free callbacks record requests and controlled failures.','Whole nested factory, inventory mutation and ownership equivalence require separate integration comparisons.'])
(root/'CastleOfTheWinds/evidence/ghidra/container-contents-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
