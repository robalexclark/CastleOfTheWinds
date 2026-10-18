"""Execute original 1070:258e strength/price/flag adjustment on valid item storage."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return seed
h=hashlib.sha256()
for test in range(8192):
 mode=rand()&65535;threshold=rand()&65535;level=rand()&65535;random=rand()
 if test<4096:
  mode=test%16;threshold=[0,1,2,8,16,65535][test%6];level=[0,1,3,7,8,16,32768,65535][test%8]
 item=bytearray(rand()&255 for _ in range(22))
 if test%8<4:struct.pack_into('<I',item,2,[0,4999,5000,0xffffffff][test%8])
 heap.clear();heap[0x6000]=(0x7000,22);cpu.mem_write(0xd6000,struct.pack('<H',0x7000));cpu.mem_write(0xd7000,bytes(item));cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 cpu.mem_write(0xde000,struct.pack('<6H',0xf000,segments[1]['address']>>4,mode,threshold,level,0x6000))
 for reg,value in [(UC_X86_REG_CS,segments[14]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[14]['address']+0x258e,segments[1]['address']+0xf000,count=100000)
 assert cpu.reg_read(UC_X86_REG_IP)==0xf000
 h.update(cpu.mem_read(0xd7000,22));h.update(struct.pack('<H',cpu.reg_read(UC_X86_REG_AX)));h.update(cpu.mem_read(0xd4eb2,4))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,resultsSha256=h.hexdigest(),limits=['Original 258e and arithmetic/RNG helpers execute; successful logical lock/unlock imports only.','Independent strength/price/flag helper; complete family builders and allocation failure are separate.'])
(root/'CastleOfTheWinds/evidence/ghidra/item-enchantment-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
