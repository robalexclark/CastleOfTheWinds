"""Execute relative-delay insertion/expiry; log handler calls without applying effects."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+16*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
invocations=[];freed=False
def word(a,v):cpu.mem_write(a,struct.pack('<H',v&65535))
def readword(a):return struct.unpack('<H',cpu.mem_read(a,2))[0]
def hook(cpu,address,size,user):
 global freed
 offset=address-0x10000;sp=cpu.reg_read(UC_X86_REG_SP);stack=0x40000+sp
 if offset in (0x95,0xe6,0x3c2):
  n={0x95:4,0xe6:6,0x3c2:2}[offset];args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(stack,n))
  if offset==0x95:
   assert args==(14,0x42);word(0x36800,0x8000);cpu.mem_write(0x38000,bytes(256));cpu.reg_write(UC_X86_REG_AX,0x6800)
  elif offset==0xe6:
   assert args==(0x42,(readword(0x38002)+4)*10+4,0x6800);cpu.reg_write(UC_X86_REG_AX,0x6800)
  else:assert args==(0x6800,);freed=True
  cpu.reg_write(UC_X86_REG_SP,sp+n);cpu.reg_write(UC_X86_REG_IP,offset+5)
 elif offset in (0x16d,0x3b5):
  dest,src,length=struct.unpack('<3H',cpu.mem_read(stack,6));assert length<=90
  cpu.mem_write(0x30000+dest,bytes(cpu.mem_read(0x30000+src,length)));cpu.reg_write(UC_X86_REG_IP,offset+5)
 elif offset==0x363:
  cs,a,b,arg0,arg1,param,kind=struct.unpack('<7H',cpu.mem_read(stack,14));assert (cs,a,b)==(0x1000,1,0)
  invocations.append((0,kind,param,arg0,arg1));cpu.reg_write(UC_X86_REG_SP,sp+14);cpu.reg_write(UC_X86_REG_IP,0x366)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
durations=(0,1,2,255,32768,65535)
def record():return (durations[rand(6)],rand(65536),rand(65536),rand(65536),rand(65536))
def initialize(current,pending,present,capacity):
 word(0x35500,0x6800 if present else 0);word(0x36800,0x8000);cpu.mem_write(0x35600,struct.pack('<5H',*current));cpu.mem_write(0x38000,struct.pack('<HH',len(pending),capacity)+b''.join(struct.pack('<5H',*r) for r in pending)+bytes(128))
def run(start,end):
 global freed
 freed=False;invocations.clear();cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);cpu.emu_start(0x10000+start,0x10000+end,count=10000)
 assert cpu.reg_read(UC_X86_REG_IP)==end and cpu.reg_read(UC_X86_REG_SP)==0x7000
def encoded_state():
 present=readword(0x35500)!=0;count=readword(0x38000) if present else 0
 return bytes(cpu.mem_read(0x35600,10))+struct.pack('<BH',int(present),count)+bytes(cpu.mem_read(0x38004,count*10))
insert=hashlib.sha256();expiry=hashlib.sha256()
for test in range(4096):
 current=record();pending=[record() for _ in range(rand(9))];present=bool(pending) or bool(rand(2));capacity=len(pending)+rand(2)*3;new=record();initialize(current,pending,present,capacity)
 cpu.mem_write(0x48006,struct.pack('<7H',new[3],new[4],new[2],new[1],new[0],0x5500,0x5600));run(0xf,0x197)
 assert cpu.reg_read(UC_X86_REG_AX)==1;insert.update(encoded_state())
seed=0x12345678
for test in range(4096):
 current=record();pending=[record() for _ in range(rand(9))];elapsed=durations[rand(6)];initialize(current,pending,bool(pending),len(pending))
 cpu.mem_write(0x48006,struct.pack('<3H',elapsed,0x5500,0x5600));run(0x2f3,0x326)
 expiry.update(encoded_state()+struct.pack('<BH',int(freed),len(invocations)))
 for invocation in invocations:expiry.update(struct.pack('<5H',*invocation))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=17,insert=dict(cases=4096,resultsSha256=insert.hexdigest()),expiry=dict(cases=4096,resultsSha256=expiry.hexdigest()),ranges=[dict(start=a,endExclusive=b,sha256=hashlib.sha256(code[a:b]).hexdigest()) for a,b in [(0xf,0x197),(0x2f3,0x326),(0x332,0x3df)]],generator='LCG reset 0x12345678; current/pending records use duration [0,1,2,255,32768,65535]; exact input order in script',encoding='state: current five-word record, pending-present byte, pending count uint16 LE, pending records; expiry adds released byte, invocation count uint16 LE and invoked records with zero remaining',limitations=['Native relative-delay insertion/expiry helper execute; heap/reallocation/free and memmove use successful logical shims.','Expiry handler calls 070a(1,0,...) are logged/skipped; no effect-body updates or queue-changing callbacks.','No main scheduler, real heap failure, Windows behavior or episode-two equivalence.'])
(root/'CastleOfTheWinds/evidence/ghidra/delta-effects-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
