"""Execute original empty-container item factory through allocation, builder and RNG."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0],'check_opening_world.py','exec'))
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256()
def stop_at_header(cpu,address,size,user):
 if address in (segments[14]["address"]+0x58f,segments[14]["address"]+0xbf2):cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,stop_at_header)
for test in range(8192):
 kind=[15,16][test%2];subtype=(rand()>>16)%({15:6,16:14}[kind]);level=rand()&65535;mode=[0,32,64,1,65][test%5];random=rand()
 if test%8<4:level=[0,1,5,6][test%8]
 heap.clear();next_handle=0x6000;cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 sentinel=segments[1]['address']+0xf000;cpu.mem_write(0xde000,struct.pack('<6H',0xf000,segments[1]['address']>>4,mode,subtype,kind,level))
 for reg,value in [(UC_X86_REG_CS,segments[13]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[13]['address']+0x7c2,sentinel,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==({15:0x58f,16:0xbf2}[kind])
 pointer,n=heap[0x6000];assert 40<=n<=512;hash.update(cpu.mem_read(0xd0000+pointer,n)+cpu.mem_read(0xd4eb2,4))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,resultsSha256=hash.hexdigest(),limits=['Actual07c2 allocation plus0470/0a58 header construction up to the contents branch execute with successful logical heap imports.','Recursive contents and allocation failure remain outside this oracle.'])
(root/'CastleOfTheWinds/evidence/ghidra/container-header-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
