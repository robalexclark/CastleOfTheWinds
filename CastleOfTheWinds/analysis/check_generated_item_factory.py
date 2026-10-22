"""Execute complete native recursive dungeon item creation and explicit coin population requests."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
original_hook=hook
messages=[]
def nested_hook(cpu,address,size,user):
 if address==segments[9]['address']+0x298:
  sp=cpu.reg_read(UC_X86_REG_SP);messages.append(struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4)));ret(4);return
 if address in stubs and stubs[address]==(1,7):
  sp=cpu.reg_read(UC_X86_REG_SP);handle=struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0];del heap[handle];ret(2);return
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
import gzip
traces=[];initial=bytes(segments[31]['data'])
for test in range(4096):
 kind=[0,15,16,18][test%4];subtype=(rand()>>16)%({0:1,15:6,16:14,18:5}[kind]);level=[1,3,6,10,15,20][(test//4)%6];mode=0 if kind==18 else 32;random=rand()
 heap.clear();next_handle=0x6000;messages=[];cpu.mem_write(0xd0000,initial);cpu.mem_write(0xd4eb7,b'\x80');cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 returned=call(14,0x7c2,[mode,subtype,kind,level])
 traces.append(dict(mode=mode,kind=kind,subtype=subtype,level=level,beforeRandom=random,afterRandom=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],returned=returned,records={str(handle):bytes(cpu.mem_read(0xd0000+pointer,n)).hex() for handle,(pointer,n) in sorted(heap.items())}))
for mode,subtype in [(32,0),(32,1),(0,2),(32,255)]:
 random=rand();heap.clear();next_handle=0x6000;messages=[];cpu.mem_write(0xd0000,initial);cpu.mem_write(0xd4eb7,b'\x80');cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 returned=call(14,0x7c2,[mode,subtype,20,6])
 traces.append(dict(mode=mode,kind=20,subtype=subtype,level=6,beforeRandom=random,afterRandom=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],returned=returned,records={str(handle):bytes(cpu.mem_read(0xd0000+pointer,n)).hex() for handle,(pointer,n) in sorted(heap.items())}))
for subtype,random in [(9,93498743),(8,4098921106)]:
 heap.clear();next_handle=0x6000;messages=[];cpu.mem_write(0xd0000,initial);cpu.mem_write(0xd4eb7,b'\x80');cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 returned=call(14,0x7c2,[162,subtype,16,7])
 traces.append(dict(mode=162,kind=16,subtype=subtype,level=7,beforeRandom=random,afterRandom=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],returned=returned,records={str(handle):bytes(cpu.mem_read(0xd0000+pointer,n)).hex() for handle,(pointer,n) in sorted(heap.items())}))
for kind,subtype,random in [(3,7,0x12345678),(4,3,0x9e3779b9)]:
 heap.clear();next_handle=0x6000;messages=[];cpu.mem_write(0xd0000,initial);cpu.mem_write(0xd4eb7,b'\x80');cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 returned=call(14,0x7c2,[162,subtype,kind,7])
 traces.append(dict(mode=162,kind=kind,subtype=subtype,level=7,beforeRandom=random,afterRandom=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],returned=returned,records={str(handle):bytes(cpu.mem_read(0xd0000+pointer,n)).hex() for handle,(pointer,n) in sorted(heap.items())}))
mode,subtype,kind,level,random=6,10,5,8,rand()
heap.clear();next_handle=0x6000;messages=[];cpu.mem_write(0xd0000,initial);cpu.mem_write(0xd4eb7,b'\x80');cpu.mem_write(0xd4eb2,struct.pack('<I',random))
returned=call(14,0x7c2,[mode,subtype,kind,level])
traces.append(dict(mode=mode,kind=kind,subtype=subtype,level=level,beforeRandom=random,afterRandom=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],returned=returned,records={str(handle):bytes(cpu.mem_read(0xd0000+pointer,n)).hex() for handle,(pointer,n) in sorted(heap.items())}))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=traces,limits=['Complete original dispatcher and recursive builders, contents, insertion, totals, ownership and disposal execute with successful logical heap imports.','Four additional explicit kind20 factory calls cover subtype1 and neighboring byte subtypes at level6; two mode162 charged-item calls exercise kind3 and kind4 subtype retries; one exact mode6/subtype10/kind5/level8 call covers the level20 Hrungnir item. Message rendering and effect145 use behavior are outside this fixture.','Dungeon mode32 plus coin mode0; root random categories, both explicit container families and currency denominations, levels1/3/6/10/15/20, initial original data/spell tables.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/generated-item-factory-episode-1.json.gz','wt') as f:json.dump(result,f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),records=sum(len(t['records']) for t in traces),maximumRecords=max(len(t['records']) for t in traces)),indent=2))
