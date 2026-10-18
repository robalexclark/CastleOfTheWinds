"""Execute real empty-container builders and 0162 nested-container appends, retaining all records."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
original_hook=hook
messages=[]
def nested_hook(cpu,address,size,user):
 if address==segments[9]['address']+0x298:
  sp=cpu.reg_read(UC_X86_REG_SP);messages.append(struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4)));ret(4);return
 original_hook(cpu,address,size,user)
cpu.hook_del(hook_handle);hook_handle=cpu.hook_add(UC_HOOK_CODE,nested_hook)
def call(number,entry,args):
 cpu.mem_write(0xde000,struct.pack('<2H',0xf000,segments[1]['address']>>4)+struct.pack('<'+'H'*len(args),*args))
 for reg,value in [(UC_X86_REG_CS,segments[number-1]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[number-1]['address']+entry,segments[1]['address']+0xf000,count=100000)
 assert cpu.reg_read(UC_X86_REG_IP)==0xf000
 return cpu.reg_read(UC_X86_REG_AX)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
h=hashlib.sha256();results={};initial=bytes(segments[31]['data'])
for test in range(4096):
 destination_subtype=1+(rand()>>16)%5;kind=[1,2,16][test%3];subtype=(rand()>>16)%({1:43,2:39,16:14}[kind]);level=rand()&65535;random=rand();check=test&1;slot=(test>>1)%2
 heap.clear();next_handle=0x6000;messages=[];cpu.mem_write(0xd0000,initial);cpu.mem_write(0xd4eb7,b'\x80');cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 assert call(14,0x7c2,[64,destination_subtype,15,level])==0x6000
 assert call(14,0x7c2,[64,subtype,kind,level])==0x6002
 if test&4:
  pointer,n=heap[0x6000];cpu.mem_write(0xd0000+pointer+20,bytes(8))
 inserted=call(14,0x162,[check,slot,0x6000,0x6002]);results[inserted]=results.get(inserted,0)+1
 for handle,(pointer,n) in sorted(heap.items()):h.update(struct.pack('<2H',handle,n));h.update(cpu.mem_read(0xd0000+pointer,n))
 h.update(struct.pack('<H',inserted));h.update(cpu.mem_read(0xd4eb2,4))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,outcomes=results,resultsSha256=h.hexdigest(),limits=['Original kind15 destination and kind1/2/16 incoming builders, followed by actual 0162 checked/unchecked fixed-slot insertion execute.','Capacity bounds are set to zero in half the cases; message rendering is suppressed and not compared.','Successful logical heap imports; full records, parent links, totals, return values and RNG are compared. Currency-purse destinations are excluded.'])
(root/'CastleOfTheWinds/evidence/ghidra/item-store-fixed-insert-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
