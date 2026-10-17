"""Execute native entity template allocator/copy for every non-placeholder species."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0],'check_opening_world.py','exec'))
code=segments[19]['original'];digest=hashlib.sha256();species=[]
for identifier in range(77):
 pointer=struct.unpack_from('<H',code,0xa96+identifier*2)[0]
 if not pointer:continue
 n=34+code[pointer+18]*4;assert pointer+n<=len(code) and code[pointer+1]==identifier
 heap.clear();next_handle=0x6000;sentinel=segments[1]['address']+0xf000;cpu.mem_write(0xde000,struct.pack('<3H',0xf000,segments[1]['address']>>4,identifier))
 for reg,value in [(UC_X86_REG_CS,segments[19]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[19]['address'],sentinel,count=10000);assert cpu.reg_read(UC_X86_REG_IP)==0xf000 and cpu.reg_read(UC_X86_REG_AX)==0x6000
 p,size=heap[0x6000];assert size==n;record=bytes(cpu.mem_read(0xd0000+p,size));digest.update(struct.pack('<HH',identifier,size)+record);species.append(identifier)
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),species=species,resultsSha256=digest.hexdigest(),limits=['Actual1098:0000 allocation, size calculation, CS pointer lookup and copy helper execute for all51 non-placeholder templates.','Successful bounded heap only; HP generation, loot, spawn flags, world placement, AI and combat are separate.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-templates-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({k:v for k,v in result.items() if k!='species'},indent=2))
