"""Execute original kind-1/2 item factories through allocation, builder and RNG."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0],'check_opening_world.py','exec'))
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256()
for test in range(8192):
 kind=2;rand();subtype=1 if test%2==0 else 0;level=rand()&65535;mode=[0,32,64,1,65][test%5];random=rand()
 if test%8<4:level=[0,1,5,6][test%8]
 mask=(random ^ ((test*2654435761)&0xffffffff))&0xfffffffe
 for spell in range(32):cpu.mem_write(0xd063e+spell*12,bytes([0xfe if mask&(1<<spell) else 0]))
 heap.clear();next_handle=0x6000;cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 sentinel=segments[1]['address']+0xf000;cpu.mem_write(0xde000,struct.pack('<6H',0xf000,segments[1]['address']>>4,mode,subtype,kind,level))
 for reg,value in [(UC_X86_REG_CS,segments[13]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[13]['address']+0x7c2,sentinel,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==0xf000 and cpu.reg_read(UC_X86_REG_AX)==0x6000
 pointer,n=heap[0x6000];assert n in (22,42,62);hash.update(cpu.mem_read(0xd0000+pointer,n)+cpu.mem_read(0xd4eb2,4))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,resultsSha256=hash.hexdigest(),limits=['Actual07c2 allocation plus131e/193e kind1/2 generation and stored effects/RNG execute with successful logical heap imports.','Spell eligibility thresholds remain original; availability bytes are varied with at least the first spell enabled. Other item families and allocation failure remain outside this oracle.'])
(root/'CastleOfTheWinds/evidence/ghidra/spell-item-availability-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
