"""Execute full main scheduler with entity/effect/UI bodies represented by logged callbacks."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+11*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
def word(a,v):cpu.mem_write(a,struct.pack('<H',v&65535))
def rw(a):return struct.unpack('<H',cpu.mem_read(a,2))[0]
def dword(a,v):cpu.mem_write(a,struct.pack('<I',v&0xffffffff))
def rd(a):return struct.unpack('<I',cpu.mem_read(a,4))[0]
events=[];calls=0;nearby=0;acted=0;death=0;mutation=0
# events 0 dispatch(id,clock), 1 nearby(0,clock), 2 clock refresh(3,clock).
def hook(cpu,address,size,user):
 global calls
 offset=address-0x10000;sp=cpu.reg_read(UC_X86_REG_SP);stack=0x40000+sp
 if offset==0xf49:cpu.emu_stop();return
 if offset==0xf3c:
  events.append((3,0,rd(0x33cfa)));cpu.reg_write(UC_X86_REG_IP,offset+5);return
 if offset in (0xdbf,0xdf4,0xe02,0xe17,0xe3c,0xe65,0xe8c,0xeb1):
  n={0xdbf:4,0xdf4:6,0xe02:6,0xe17:4,0xe3c:2,0xe65:2,0xe8c:2,0xeb1:2}[offset]
  args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(stack,n));kind={0xdbf:4,0xdf4:5,0xe02:6,0xe17:7,0xe3c:8,0xe65:9,0xe8c:10,0xeb1:11}[offset]
  argument=args[0] if offset in (0xdbf,0xdf4,0xe02,0xe17) else 0
  events.append((kind,argument,rd(0x33cfa)));cpu.reg_write(UC_X86_REG_SP,sp+n);cpu.reg_write(UC_X86_REG_IP,offset+(3 if offset in (0xe65,0xe8c) else 5));return
 if offset in (0xc07,0xcc0,0xcb7,0xd15,0xd6e):
  assert rw(stack)==0x6800
  if offset in (0xc07,0xcc0):cpu.reg_write(UC_X86_REG_AX,0x8000)
  cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,offset+5)
 elif offset==0xc60:
  args=struct.unpack('<5H',cpu.mem_read(stack,10));assert args[:4]==(0,0,0,1)
  entity=(args[4]-0x6900)//2+1;assert 1<=entity<=8
  events.append((0,entity,rd(0x33cfa)));result=int(entity==acted)
  if entity==death:cpu.mem_write(0x34eb6,b'\x04')
  if calls==0 and mutation:
   if mutation==1:word(0x38000,0)
   elif mutation==2:word(0x34eba,0)
   elif mutation==3:word(0x38000,rw(0x38000)-1)
   result|=2
  calls+=1;cpu.reg_write(UC_X86_REG_AX,result);cpu.reg_write(UC_X86_REG_SP,sp+10);cpu.reg_write(UC_X86_REG_IP,offset+5)
 elif offset==0xc84:
  assert rw(stack)==0x1000;events.append((1,0,rd(0x33cfa)));cpu.reg_write(UC_X86_REG_AX,nearby);cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,offset+3)
 elif offset==0xcfe:
  assert rw(stack)==3;events.append((2,3,rd(0x33cfa)));cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,offset+5)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
clocks=(0,65530,0xffffefff,0xfffff000,0xfffff001,0xfffffff0,0x12345678);durations=(0,1,49,50,51,100,501)
digest=hashlib.sha256();count=4096
for test in range(count):
 clock=clocks[rand(len(clocks))];elapsed=durations[rand(len(durations))];stop=rand(2);n=rand(9);present=bool(n) or bool(rand(2));nearby=rand(2);acted=rand(10);death=rand(10);mutation=rand(4);times=[rand(65536)|(rand(65536)<<16) for _ in range(n)]
 calendar=bytes(rand(n) for n in (256,24,6,10,12,5,10))
 if stop and elapsed and clock+elapsed<=0xffffffff and clock+50>0xffffffff:clock=0xfffff000
 cpu.mem_write(0x34c52,calendar);cpu.mem_write(0x34cfc,struct.pack('<hhhh',9,10,4,5));cpu.mem_write(0x34eb7,b'\x40');word(0x33d88,0);word(0x30508,0)
 dword(0x33cfa,clock);cpu.mem_write(0x34eb6,b'\x00');cpu.mem_write(0x34d28,b'\xff');word(0x34eba,0x6800 if present else 0);word(0x36800,0x8000);word(0x38000,n)
 for i,t in enumerate(times):word(0x38004+i*2,0x6900+i*2);word(0x36900+i*2,0x9000+i*32);dword(0x3900e+i*32,t)
 cpu.mem_write(0x48006,struct.pack('<HH',stop,elapsed));word(0x47ff2,0)
 events.clear();calls=0;cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);cpu.emu_start(0x10bbf,0x10f49,count=100000)
 ip=cpu.reg_read(UC_X86_REG_IP);assert ip==0xf49 and cpu.reg_read(UC_X86_REG_SP)==0x7000, (test,hex(ip),hex(cpu.reg_read(UC_X86_REG_SP)),events[-5:],clock,elapsed,stop,n,mutation)
 digest.update(struct.pack('<IBBHHBBH',rd(0x33cfa),cpu.mem_read(0x34eb6,1)[0],cpu.mem_read(0x34d28,1)[0],rw(0x48008),rw(0x47ff2),int(rw(0x34eba)!=0),cpu.reg_read(UC_X86_REG_AX),len(events)))
 digest.update(cpu.mem_read(0x34c52,7)+cpu.mem_read(0x34cfc,8)+cpu.mem_read(0x34eb7,1))
 digest.update(struct.pack('<H',rw(0x38000)))
 for i in range(n):digest.update(struct.pack('<I',rd(0x3900e+i*32)))
 for event in events:digest.update(struct.pack('<BHI',*event))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=12,start=0xbbf,endExclusive=0xf49,codeSha256=hashlib.sha256(code[0xbbf:0xf49]).hexdigest(),cases=count,resultsSha256=digest.hexdigest(),limitations=['Native near-wrap nonterminating stepping cases are replaced by clock fffff000 in the generator; C# rejects those states before mutation.','Native clock/entity-loop executed; successful local lock/unlock shims. Entity action and nearby tests deterministic callbacks.','Callbacks cover result bit 1, phase 4, bit-2 restart, list cleared, list removed and last element removed. No native entity action bodies.','Complete dispatcher through calendar cadence and return; effect/recovery/status/notification bodies logged. SpawnBase zero excludes spawn branch (independently tested cadence oracle). Entities do not alter clock directly. Normalized random calendar, health9/10, mana4/5, flag40, queue revision0.'])
(root/'CastleOfTheWinds/evidence/ghidra/scheduler-complete-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
