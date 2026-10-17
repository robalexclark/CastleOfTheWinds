"""Execute original fixed-denomination random coin factory through allocation, builder and RNG."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0],'check_opening_world.py','exec'))
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256()
for test in range(4096):
 denomination=1+rand()%4;level=rand()&65535;price_level=rand()&65535;coefficient=rand()&65535;random=rand()
 if test%8<4:level=[0,1,5,6][test%8]
 heap.clear();next_handle=0x6000;cpu.mem_write(0xd4eb2,struct.pack('<I',random));cpu.mem_write(0xd4c60,struct.pack('<H',price_level));cpu.mem_write(0xd00a8,struct.pack('<H',coefficient))
 sentinel=segments[1]['address']+0xf000;cpu.mem_write(0xde000,struct.pack('<6H',0xf000,segments[1]['address']>>4,0,denomination,18,level))
 for reg,value in [(UC_X86_REG_CS,segments[13]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[13]['address']+0x7c2,sentinel,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==0xf000 and cpu.reg_read(UC_X86_REG_AX)==0x6000
 pointer,n=heap[0x6000];assert n==22;hash.update(cpu.mem_read(0xd0000+pointer,n)+cpu.mem_read(0xd4eb2,4))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,resultsSha256=hash.hexdigest(),limits=['Actual07c2 allocation plus1fda fixed denomination1..4 generation,20d8 and RNG execute with successful logical heap imports.','Random subtype selection, other quantity kinds and allocation failure remain outside this oracle.'])
(root/'CastleOfTheWinds/evidence/ghidra/currency-factory-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
