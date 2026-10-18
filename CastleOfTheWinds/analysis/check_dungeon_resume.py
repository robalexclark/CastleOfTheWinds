"""Original0714 dungeon replenishment arithmetic and empty effect-queue catch-up."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
observed=[0,0]
def boundary(cpu,address,size,user):
 if address==segments[10]['address']+0x8ae:
  observed[0]=cpu.reg_read(UC_X86_REG_SI);cpu.reg_write(UC_X86_REG_SI,0)
 if address==segments[10]['address']+0x8d8:observed[1]=cpu.reg_read(UC_X86_REG_SI)
 if address in (segments[10]['address']+0x8ea,segments[10]['address']+0x962):cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,boundary)
state=0x12345678
def rand():
 global state
 state=(state*1664525+1013904223)&0xffffffff;return state
h=hashlib.sha256()
for test in range(8192):
 saved=rand();now=rand();depth=rand()&65535;difficulty=rand()&65535;count=rand()&65535;present=rand()>>31
 if test<4096:
  saved=[0,1,600,18000,0xffffffff][test%5];now=[0,599,600,17999,18000,0xffffffff][test%6]
  depth=[0,1,20,32768,65535][test%5];difficulty=[0,1,3,32768,65535][test%5];count=test%40;present=(test//3)%2
 for offset,value in [(0x3d86+3*36,2),(0x3d88+3*36,depth),(0x4c60,difficulty),(0x4eba,0x6000 if present else 0),(0x6000,0x7000),(0x7000,count),(0x4de0,0)]:cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
 cpu.mem_write(0xd3cfa,struct.pack('<I',now));cpu.mem_write(0xde000,struct.pack('<5H',0xf000,segments[1]['address']>>4,saved&65535,saved>>16,3))
 for reg,value in [(UC_X86_REG_CS,segments[10]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 observed[:]=[0,0];cpu.emu_start(segments[10]['address']+0x714,segments[1]['address']+0xf000,count=100000)
 assert cpu.reg_read(UC_X86_REG_IP) in (0x8ea,0x962)
 h.update(struct.pack('<2H',*observed))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,resultsSha256=h.hexdigest(),limits=['Actual0714 type2 arithmetic; first spawn-loop test captures attempts and skips its body.','Empty effect countdown executes original02e4. Stops before actor catch-up, independently covered by level-resume oracle. No active effect queues or Windows execution.'])
(root/'CastleOfTheWinds/evidence/ghidra/dungeon-resume-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
