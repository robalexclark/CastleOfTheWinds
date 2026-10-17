"""Execute native timed-list insertion and expiry; log effect callbacks.
Heap/lock/memmove are host shims, not Windows memory-management emulation.
"""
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
invocations=[];freed=False;allocations=0;growths=0
def word(a,v):cpu.mem_write(a,struct.pack('<H',v&65535))
def readword(a):return struct.unpack('<H',cpu.mem_read(a,2))[0]
def hook(cpu,address,size,user):
 global freed,allocations,growths
 offset=address-0x10000;sp=cpu.reg_read(UC_X86_REG_SP);stack=0x40000+sp
 if offset in (0x3ff,0x44d,0x634,0x6e1,0x6e8,0x6f9):
  n={0x3ff:4,0x44d:6,0x634:2,0x6e1:2,0x6e8:2,0x6f9:2}[offset];args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(stack,n))
  if offset==0x3ff:
   assert args==(14,0x42);word(0x36800,0x8000);cpu.mem_write(0x38000,bytes(256));cpu.reg_write(UC_X86_REG_AX,0x6800);allocations+=1
  elif offset==0x44d:
   assert args==(0x42,(readword(0x38002)+4)*10+4,0x6800);cpu.reg_write(UC_X86_REG_AX,0x6800);growths+=1
  elif offset==0x634:
   assert args==(0x6800,);cpu.reg_write(UC_X86_REG_AX,0x8000)
  else:
   assert args==(0x6800,)
   if offset==0x6e8:freed=True
  cpu.reg_write(UC_X86_REG_SP,sp+n);cpu.reg_write(UC_X86_REG_IP,offset+5)
 elif offset in (0x4b3,0x6ba):
  dest,src,length=struct.unpack('<HHH',cpu.mem_read(stack,6));assert length<=90
  cpu.mem_write(0x30000+dest,bytes(cpu.mem_read(0x30000+src,length)));cpu.reg_write(UC_X86_REG_IP,offset+5)
 elif offset==0x687:
  cs,a,b,arg0,arg1,param,kind=struct.unpack('<7H',cpu.mem_read(stack,14));assert (cs,a,b)==(0x1000,0,0)
  remaining=readword(0x30000+cpu.reg_read(UC_X86_REG_SI));invocations.append((remaining,kind,param,arg0,arg1))
  cpu.reg_write(UC_X86_REG_SP,sp+14);cpu.reg_write(UC_X86_REG_IP,0x68a)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
def record(durations):return (durations[rand(len(durations))],rand(65536),rand(65536),rand(65536),rand(65536))
def initialize(records,present,capacity):
 word(0x35500,0x6800 if present else 0);word(0x36800,0x8000)
 cpu.mem_write(0x38000,struct.pack('<HH',len(records),capacity)+b''.join(struct.pack('<5H',*r) for r in records)+bytes(128))
def run(start,end):
 cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);cpu.emu_start(0x10000+start,0x10000+end,count=10000)
 assert cpu.reg_read(UC_X86_REG_IP)==end and cpu.reg_read(UC_X86_REG_SP)==0x7000
insert=hashlib.sha256();tick=hashlib.sha256();durations=(0,1,2,3,255,32768,65535)
for test in range(4096):
 records=sorted([record(durations) for _ in range(rand(9))],key=lambda r:r[0]);present=bool(records) or bool(rand(2));capacity=len(records)+rand(2)*3
 initialize(records,present,capacity);new=record(durations)
 # native signature arg0,arg1,param,type,duration,handle-pointer
 cpu.mem_write(0x48006,struct.pack('<6H',new[3],new[4],new[2],new[1],new[0],0x5500));run(0x3ef,0x4e0)
 assert cpu.reg_read(UC_X86_REG_AX)==1 and readword(0x35500)==0x6800
 count=readword(0x38000);assert count==len(records)+1
 insert.update(struct.pack('<H',count)+bytes(cpu.mem_read(0x38004,count*10)))
seed=0x12345678
for test in range(4096):
 records=sorted([record(durations) for _ in range(rand(9))],key=lambda r:r[0]);present=bool(records) or bool(rand(2));steps=(-32768,-1,0,1,2,4,8)[rand(7)]
 initialize(records,present,len(records));cpu.mem_write(0x48006,struct.pack('<hH',steps,0x5500));invocations.clear();freed=False;run(0x627,0x6fe)
 remains=readword(0x35500)!=0;count=readword(0x38000) if remains else 0
 tick.update(struct.pack('<BBH',int(freed),int(remains),count)+bytes(cpu.mem_read(0x38004,count*10)))
 tick.update(struct.pack('<H',len(invocations)))
 for invocation in invocations:tick.update(struct.pack('<5H',*invocation))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=17,insert=dict(cases=4096,resultsSha256=insert.hexdigest(),allocations=allocations,growths=growths,encoding='record count uint16 LE; each record five uint16 LE words'),tick=dict(cases=4096,resultsSha256=tick.hexdigest(),encoding='released,present bytes; record count uint16 LE; records; invocation count uint16 LE; invoked records with pre-decrement duration'),ranges=[dict(start=a,endExclusive=b,sha256=hashlib.sha256(code[a:b]).hexdigest()) for a,b in [(0x3ef,0x4e0),(0x627,0x6fe)]],generator='LCG reset to 0x12345678 separately for insertion/ticks; see script for exact order, duplicate/zero/high durations and negative/zero/positive steps',limitations=['Allocation/reallocation always succeed; host shims provide logical handles and overlap-safe memmove.','Effect call 0687 logs six arguments and skips body; callbacks do not modify queue.','Release/lock/unlock logged or shimmed, no Win16 heap or effect/stat changes executed.','Tests logical ordering, decrement, compaction and release only, not complete timed-effect or scheduler equivalence; episode one only.'])
(root/'CastleOfTheWinds/evidence/ghidra/timed-effects-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
