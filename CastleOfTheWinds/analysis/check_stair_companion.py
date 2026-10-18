"""Original09c4 companion detach/unregister, stopping at loader entry."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
import gzip
old_hook=hook;selected=0

def companion_hook(cpu,address,size,user):
 global selected
 if address==segments[10]['address']+0x494:
  sp=cpu.reg_read(UC_X86_REG_SP);selected,entry,level=struct.unpack('<3H',cpu.mem_read(0xd0000+sp+4,6));assert (entry,level)==(2,3);cpu.emu_stop();return
 if address in stubs and stubs[address]==(1,7):
  sp=cpu.reg_read(UC_X86_REG_SP);h=struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0];del heap[h];ret(2);return
 old_hook(cpu,address,size,user)
cpu.hook_del(hook_handle);cpu.hook_add(UC_HOOK_CODE,companion_hook)
state=0x12345678

def rand(n):
 global state
 state=(1664525*state+1013904223)&0xffffffff;return (state>>8)%n

def alloc(raw):
 global next_handle
 h=next_handle;next_handle+=2;p=0x7000+(h-0x6000)//2*128;assert p+len(raw)<0xdc00
 heap[h]=(p,len(raw));cpu.mem_write(0xd0000+h,struct.pack('<H',p));cpu.mem_write(0xd0000+p,bytes(raw));return h

def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),nextHandle=next_handle,records={str(h):bytes(cpu.mem_read(0xd0000+p,n)).hex() for h,(p,n) in heap.items()})
traces=[]
for test in range(256):
 cpu.mem_write(0xd0000,bytes(65536));heap.clear();next_handle=0x6000;x=1+rand(62);y=1+rand(62);up=rand(2)==0;cpu.mem_write(0xd4d1c,bytes([y,x]));cpu.mem_write(0xd0ce2+(y*64+x)*3,bytes([18 if up else 19,0,0]));actors=[]
 for direction,(dx,dy) in enumerate([(0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1)],1):
  if rand(4)==0:continue
  obj=bytearray(8);actor=0
  if rand(4)!=0:
   raw=bytearray(38);raw[1]=1+rand(76);raw[11]=rand(4);actor=alloc(raw);actors.append(actor);struct.pack_into('<H',obj,0,actor)
  if rand(3)==0:
   contents=bytearray(45);contents[9]=128;struct.pack_into('<HH',contents,36,rand(2),1);struct.pack_into('<H',obj,2,alloc(contents))
  obj[4]=[0,128,1][rand(3)];obj[5]=[0,1,4][rand(3)];struct.pack_into('<H',obj,6,rand(3)==0)
  h=alloc(obj);cpu.mem_write(0xd4960+direction*2,struct.pack('<H',h));cpu.mem_write(0xd0ce4+((y+dy)*64+x+dx)*3,bytes([direction]))
 registry=bytearray(4+len(actors)*2);struct.pack_into('<HH',registry,0,len(actors),len(actors))
 for j,h in enumerate(actors):struct.pack_into('<H',registry,4+j*2,h)
 cpu.mem_write(0xd4eba,struct.pack('<H',alloc(registry)))
 if test%2:cpu.mem_write(0xd4960,struct.pack('<H',alloc(bytes(8))))
 if actors and rand(2):cpu.mem_write(0xd4de0,struct.pack('<3H',1,rand(8),actors[rand(len(actors))]))
 if actors and rand(2):
  pending=bytearray(24);struct.pack_into('<HH',pending,0,2,2)
  for j in range(2):struct.pack_into('<H',pending,8+j*10,actors[rand(len(actors))])
  cpu.mem_write(0xd4154,struct.pack('<H',alloc(pending)))
 before=snapshot();cpu.mem_write(0xde000,struct.pack('<4H',0xf000,segments[1]['address']>>4,2,3))
 for reg,value in [(UC_X86_REG_CS,segments[10]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 selected=0;cpu.emu_start(segments[10]['address']+0x9c4,segments[1]['address']+0xf000,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==0x494
 traces.append(dict(up=up,selected=selected,before=before,after=snapshot()))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/stair-companion-episode-1.json.gz','wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual09c4,1dba,adjacency,effect references,species flags,empty-object freeing/cache and1090:0000 registry removal. Stops at0494 loader entry.','Synthetic interior-neighbor records, successful logical heap imports; no accompanying-actor destination placement, combat, rendering or episodeII equivalence.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),selected=sum(t['selected']!=0 for t in traces))))
