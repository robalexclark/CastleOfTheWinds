"""Execute original weapon item factory through allocation, builder and RNG."""
from pathlib import Path
from collections import Counter
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0],'check_opening_world.py','exec'))
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256();subtypes=Counter();effect_counts=Counter();qualities=Counter()
for test in range(8192):
 subtype=(rand()>>16)%18;level=rand()&65535;mode=rand()&65535;random=rand()
 if test<4096:mode=test%128;level=[0,1,4,7,8,14,15,24,25,32768,65534,65535][test%12]
 heap.clear();next_handle=0x6000;cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 sentinel=segments[1]['address']+0xf000;cpu.mem_write(0xde000,struct.pack('<6H',0xf000,segments[1]['address']>>4,mode,subtype,6,level))
 for reg,value in [(UC_X86_REG_CS,segments[13]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[13]['address']+0x7c2,sentinel,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==0xf000 and cpu.reg_read(UC_X86_REG_AX)==0x6000
 pointer,n=heap[0x6000];assert n in (22,42,62,82);item=bytes(cpu.mem_read(0xd0000+pointer,n));hash.update(item+cpu.mem_read(0xd4eb2,4));subtypes[item[1]]+=1;effect_counts[item[10]&15]+=1;qualities[(item[9]>>1)&3]+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,subtypes=dict(subtypes),effectCounts=dict(effect_counts),qualities=dict(qualities),resultsSha256=hash.hexdigest(),limits=['Actual07c2 allocation plus23ea weapon generation,2686 and stored effects/RNG execute with successful logical heap imports.','Other item families and allocation failure remain outside this oracle.'])
(root/'CastleOfTheWinds/evidence/ghidra/weapon-factory-modes-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
