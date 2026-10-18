"""Execute original 1dbc RNG/count arithmetic up to its first spawn-loop test."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
def stop(cpu,address,size,user):
 if address==segments[10]['address']+0x1dea:cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,stop)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
h=hashlib.sha256()
for test in range(8192):
 depth=rand()&65535;difficulty=rand()&65535;multiplier=rand()&65535;random=rand()
 if test<4096:
  depth=[0,1,2,8,32768,65535][test%6];difficulty=[0,1,2,3,32768,65535][test%6];multiplier=[0,1,2,32768,65535][test%5]
 for offset,value in [(0x96,3),(0x3d88+3*36,depth),(0x4c60,difficulty),(0xa0,multiplier)]:cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
 cpu.mem_write(0xd4eb2,struct.pack('<I',random));cpu.mem_write(0xde000,struct.pack('<2H',0xf000,segments[1]['address']>>4))
 for reg,value in [(UC_X86_REG_CS,segments[10]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[10]['address']+0x1dbc,segments[1]['address']+0xf000,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==0x1dea
 h.update(struct.pack('<H',cpu.reg_read(UC_X86_REG_SI)));h.update(cpu.mem_read(0xd4eb2,4))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,resultsSha256=h.hexdigest(),limits=['Original RNG and count arithmetic execute up to first loop test.','Spawn callback and loop body excluded; unsigned wrap behavior is preserved, not clamped.'])
(root/'CastleOfTheWinds/evidence/ghidra/dungeon-creature-count-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
