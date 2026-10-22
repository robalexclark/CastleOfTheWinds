"""Execute original ordinary-tile events8/13/14 through the dispatcher; compare the message-state projection only."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0],'check_opening_world.py','exec'))
cpu.hook_del(hook_handle);messages=[]
def message_hook(cpu,address,size,user):
 if address==segments[9]['address']+0x298:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,identifier=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));assert mode==0;messages.append(identifier);ret(4);return
 if address in stubs and stubs[address]==(3,124):ret(2,1);return
 hook(cpu,address,size,user)
cpu.hook_add(UC_HOOK_CODE,message_hook);heap[0x6000]=(0x7000,8);cpu.mem_write(0xd6000,struct.pack('<H',0x7000));cpu.mem_write(0xd4962,struct.pack('<H',0x6000));cpu.mem_write(0xd4d1c,b'\2\2')
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256();cell=0xce2+(2*64+2)*3
for test in range(4096):
 kind=[8,13,14][test%3];packed=(rand()&1023)|(kind<<10);identifier=rand()&1023
 cpu.mem_write(0xd7000,struct.pack('<4H',0,0,packed,identifier));cpu.mem_write(0xd0000+cell,bytes((3,7,1)))
 for visit in range(2):
  cpu.mem_write(0xd0330,struct.pack('<H',0x1234));messages.clear();sentinel=segments[1]['address']+0xf000
  cpu.mem_write(0xde000,struct.pack('<HH',0xf000,segments[1]['address']>>4))
  for reg,value in [(UC_X86_REG_CS,segments[17]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
  cpu.emu_start(segments[17]['address']+0xb70,sentinel,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==0xf000
  hash.update(cpu.mem_read(0xd7000,8)+cpu.mem_read(0xd0000+cell,3)+cpu.mem_read(0xd0330,2)+bytes((len(messages),)))
  for identifier in messages:hash.update(struct.pack('<H',identifier))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,visits=8192,resultsSha256=hash.hexdigest(),limits=['Full1088:0b70 dispatcher executes ordinary-tile event8,13,14 with actual object locking and repeat visits.','The digest covers message, tile and object effects only; event14 also calls shop4 entry at1088:0618/0704, whose stock, ownership and merchant state are not compared.','Message emission and UpdateWindow are logged UI boundaries; no story windows, item/entity interactions or Windows visual output.'])
(root/'CastleOfTheWinds/evidence/ghidra/map-messages-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
