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
 subtypes=[(rand()>>16)%13,(rand()>>16)%13,(rand()>>16)%14];level=rand()&65535
 heap.clear();next_handle=0x6000;messages=[];cpu.mem_write(0xd0000,initial);cpu.mem_write(0xd4eb7,b'\x80')
 for subtype in subtypes:assert call(14,0x7c2,[64,subtype,16,level])==0x6000+(len(heap)-1)*2
 first=call(14,0x162,[1,65535,0x6002,0x6004]);second=call(14,0x162,[1,65535,0x6000,0x6002]);results[(first,second)]=results.get((first,second),0)+1
 for handle,(pointer,n) in sorted(heap.items()):h.update(struct.pack('<2H',handle,n));h.update(cpu.mem_read(0xd0000+pointer,n))
 h.update(struct.pack('<2H',first,second))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,outcomes={str(k):v for k,v in results.items()},resultsSha256=h.hexdigest(),limits=['Original container builders, contribution/capacity/nesting, append, resize, totals and parent writes execute with successful logical heap imports.','Original message rendering is suppressed; messages are not compared. Destinations exclude subtype13 currency stacking.','Fresh acyclic candidate trees only; malformed ownership is a managed validation boundary.'])
(root/'CastleOfTheWinds/evidence/ghidra/item-store-nested-append-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
