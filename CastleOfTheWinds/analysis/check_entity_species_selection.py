"""Execute the native random-species path up to allocation, and the group lookup helper."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
def stop(cpu,address,size,user):
 if address==segments[19]['address']+0xeba:cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,stop)
def invoke(entry,args):
 cpu.mem_write(0xde000,struct.pack('<2H',0xf000,segments[1]['address']>>4)+struct.pack('<'+'H'*len(args),*args))
 for reg,value in [(UC_X86_REG_CS,segments[19]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[19]['address']+entry,segments[1]['address']+0xf000,count=100000)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
h=hashlib.sha256()
for test in range(8192):
 depth=(rand()>>16)%21;random=rand();cpu.mem_write(0xd4eb2,struct.pack('<I',random));invoke(0xe20,[65535,65535,depth]);assert cpu.reg_read(UC_X86_REG_IP)==0xeba
 bp=cpu.reg_read(UC_X86_REG_BP);group=struct.unpack('<H',cpu.mem_read(0xd0000+bp+8,2))[0]
 h.update(struct.pack('<2H',cpu.reg_read(UC_X86_REG_DI),group));h.update(cpu.mem_read(0xd4eb2,4))
for test in range(8192):
 species=rand()&65535
 if test<128:species=test
 if test==128:species=65535
 invoke(0x1390,[species]);assert cpu.reg_read(UC_X86_REG_IP)==0xf000;h.update(struct.pack('<H',cpu.reg_read(UC_X86_REG_AX)))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),selectionCases=8192,groupCases=8192,resultsSha256=h.hexdigest(),limits=['Actual 0e20 random branch,0dee,RNG and1390 execute before allocation.','Depths0..20, including zero normalization; allocation, explicit-group random subtype and creature initialization remain separate.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-species-selection-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
