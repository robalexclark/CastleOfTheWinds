"""Execute native default-handler zero/coin-loot creature creation through HP, loot and default mode0 initialization."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0],'check_opening_world.py','exec'))
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
code=segments[19]['original'];total=struct.unpack_from('<H',code,0x99c+32)[0]+struct.unpack_from('<H',code,0x276+32)[0]
eligible=[]
for species in range(total):
 pointer=struct.unpack_from('<H',code,0xa96+species*2)[0]
 if pointer and species!=0 and struct.unpack_from('<H',code,pointer+8)[0] in (0,6,7,8,9,10):eligible.append(species)
hash=hashlib.sha256();counts=[0,0,0]
for test in range(8192):
 species=eligible[test%len(eligible)];group=rand()%17;level=rand()&65535;price_level=rand()&65535;discount=rand()&65535;clock=rand();random=rand()
 if test%8<4:level=[0,1,5,6][test%8]
 heap.clear();next_handle=0x602a;cpu.mem_write(0xd0096,bytes(2));cpu.mem_write(0xd3d88,struct.pack('<H',level));cpu.mem_write(0xd4eb2,struct.pack('<I',random));cpu.mem_write(0xd4c60,struct.pack('<H',price_level));cpu.mem_write(0xd00a8,struct.pack('<H',discount));cpu.mem_write(0xd3cfa,struct.pack('<I',clock))
 sentinel=segments[1]['address']+0xf000;cpu.mem_write(0xde000,struct.pack('<5H',0xf000,segments[1]['address']>>4,species,group,level))
 for reg,value in [(UC_X86_REG_CS,segments[19]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[19]['address']+0xe20,sentinel,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==0xf000 and cpu.reg_read(UC_X86_REG_AX)==0x602a
 hash.update(struct.pack('<H',len(heap)))
 for handle,(pointer,n) in sorted(heap.items()):hash.update(struct.pack('<HH',handle,n)+cpu.mem_read(0xd0000+pointer,n))
 hash.update(cpu.mem_read(0xd4eb2,4));counts[len(heap)-1]+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,eligibleSpecies=eligible,resultsSha256=hash.hexdigest(),allocationCounts=counts,limits=['Actual0e20 and0000 run for all nonzero-species with no-op mode0 handlers with loot0/6..10, including HP RNG, optional coin container/item, append/totals and actual default mode0 handler.','Successful logical heap only; randomized species selection, species0 initialization and other loot categories, world placement, spawn flags, list insertion, AI and combat remain separate.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-default-creation-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
