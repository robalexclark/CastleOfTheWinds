"""Execute queue ticks through actual type-32 handler, immunity and health subtraction.
Only heap/memmove and phase/text/display boundaries are shimmed.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8)
 return source[sector<<shift:(sector<<shift)+(size or 65536)]
original=segment(17);combat=segment(19);code=bytearray(original);patches=[]
for site in (0x954,0x967):
 assert code[site]==0x9a
 before=bytes(code[site:site+5]).hex();struct.pack_into('<H',code,site+3,0x5000);patches.append(dict(offset=site,originalBytes=before,emulatedBytes=bytes(code[site:site+5]).hex()))
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x50000,combat)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
freed=False;phase=0;refresh=0;formatted=0;calls=0
def word(a,v):cpu.mem_write(a,struct.pack('<H',v&65535))
def readword(a):return struct.unpack('<H',cpu.mem_read(a,2))[0]
def hook(cpu,address,size,user):
 global freed,phase,refresh,formatted,calls
 sp=cpu.reg_read(UC_X86_REG_SP);stack=0x40000+sp
 if address in (0x10634,0x106e1,0x106e8,0x106f9):
  assert readword(stack)==0x6800
  if address==0x10634:cpu.reg_write(UC_X86_REG_AX,0x8000)
  if address==0x106e8:freed=True
  cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,address-0x10000+5)
 elif address==0x106ba:
  dest,src,length=struct.unpack('<3H',cpu.mem_read(stack,6));assert length<=80
  cpu.mem_write(0x30000+dest,bytes(cpu.mem_read(0x30000+src,length)));cpu.reg_write(UC_X86_REG_IP,0x6bf)
 elif address==0x1070a:
  a,b,arg0,arg1,param,kind=struct.unpack('<6H',cpu.mem_read(stack+4,12));assert a==b==0 and kind==32;calls+=1
 elif address in (0x526ab,0x526c1,0x526cc):
  n={0x526ab:2,0x526c1:14,0x526cc:2}[address];args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(stack,n))
  if address==0x526ab:assert args==(4,);phase+=1
  elif address==0x526cc:assert args==(0,);refresh+=1
  else:assert args==(0,0,0,0,0x27d,0x3a,0x4d8e);formatted+=1
  cpu.reg_write(UC_X86_REG_SP,sp+n);cpu.reg_write(UC_X86_REG_IP,address-0x50000+5)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
digest=hashlib.sha256()
for test in range(4096):
 count=rand(9);records=sorted([(rand(4),32,(0,1,50,32767,32768,65535)[rand(6)],rand(65536),rand(65536)) for _ in range(count)],key=lambda r:r[0]);present=bool(count) or bool(rand(2))
 steps=(-1,0,1,2,3,8)[rand(6)];health=rand(65536);resistance=(-32768,-1,0,1,32767)[rand(5)]
 word(0x35500,0x6800 if present else 0);word(0x36800,0x8000);cpu.mem_write(0x38000,struct.pack('<HH',count,count)+b''.join(struct.pack('<5H',*r) for r in records)+bytes(128));word(0x34cfc,health);word(0x34928,resistance)
 cpu.mem_write(0x48006,struct.pack('<hH',steps,0x5500));cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000)
 freed=False;phase=refresh=formatted=calls=0;cpu.emu_start(0x10627,0x106fe,count=30000)
 assert cpu.reg_read(UC_X86_REG_CS)==0x1000 and cpu.reg_read(UC_X86_REG_IP)==0x6fe and cpu.reg_read(UC_X86_REG_SP)==0x7000 and phase==formatted
 remains=readword(0x35500)!=0;remaining=readword(0x38000) if remains else 0
 digest.update(struct.pack('<BBHHHHH',int(freed),int(remains),readword(0x34cfc),phase,refresh,calls,remaining)+bytes(cpu.mem_read(0x38004,remaining*10)))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,resultsSha256=digest.hexdigest(),ranges=[dict(segment=n,start=a,endExclusive=b,sha256=hashlib.sha256(segment(n)[a:b]).hexdigest()) for n,a,b in [(17,0x627,0x70a),(17,0x71a,0x972),(19,0x2710,0x2764),(19,0x268a,0x26de)]],memoryOnlyRelocations=patches,generator='LCG 0x12345678; exact inputs in script; type32 records with durations 0..3, wrapped magnitudes and health, resistance boundaries, steps -1/0/1/2/3/8',encoding='released,present bytes; health,phase calls,refresh calls,effect calls,remaining count uint16 LE; remaining five-word records',limitations=['Actual queue, effect dispatcher, type32 handler, immunity and health arithmetic execute together.','Memmove/lock/unlock/free logical shims; death transition/text/status calls logged, not executed.','Only type32 with actual resistance map entry 5 -> word8; other effect types and callbacks mutating queue not covered.','No full scheduler, original Windows behavior or episode-two equivalence.'])
(root/'CastleOfTheWinds/evidence/ghidra/timed-damage-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
