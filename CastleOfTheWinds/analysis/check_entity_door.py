"""Execute the original door-only commit branch and native trait/cost helpers.
Redraw/messages logged; visibility result supplied. No entity relocation occurs.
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
original=segment(19);code=bytearray(original);cost=segment(12);before=bytes(code[0x197b:0x1980]).hex();assert code[0x197b]==0x9a;struct.pack_into('<H',code,0x197e,0x5000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x50000,cost)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
redraw=0;message=0;visible=0
def hook(cpu,address,size,user):
 global redraw,message
 offset=address-0x10000
 if offset in (0x1971,0x1996,0x19be):
  sp=cpu.reg_read(UC_X86_REG_SP);n={0x1971:6,0x1996:8,0x19be:4}[offset];args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(0x40000+sp,n))
  if offset==0x1971:assert args==(1,2,3);redraw+=1
  elif offset==0x1996:assert args==(0,0,2,3);cpu.reg_write(UC_X86_REG_AX,visible)
  else:assert args[0]==1;message=args[1]
  cpu.reg_write(UC_X86_REG_SP,sp+n);cpu.reg_write(UC_X86_REG_IP,offset+5)
cpu.hook_add(UC_HOOK_CODE,hook)
cpu.mem_write(0x48006,struct.pack('<HHH',2,3,0x5000));cell=0x30ce2+(3*64+2)*3
cpu.mem_write(0x34d1c,b'\0\0');digest=hashlib.sha256();cases=0
for traits in (0,2,4,6):
 for flags in (0,6,255):
  for clock in (0,65535,0xffffffff):
   for factor in (0,1,100,255):
    for divisor in (1,100,255):
     for visible in (0,1):
      cpu.mem_write(0x100c9,struct.pack('<H',traits));cpu.mem_write(cell,bytes((16,flags,7)));cpu.mem_write(0x35006,bytes((divisor,factor)));cpu.mem_write(0x3500e,struct.pack('<I',clock));cpu.mem_write(0x35016,b'\1\1')
      cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);redraw=0;message=0
      cpu.emu_start(0x1190d,0x11b0d,count=500);assert cpu.reg_read(UC_X86_REG_IP)==0x1b0d and cpu.reg_read(UC_X86_REG_SP)==0x7000
      out=bytes(cpu.mem_read(cell,3));newclock=struct.unpack('<I',cpu.mem_read(0x3500e,4))[0]
      assert out==bytes((17 if traits&2 else 42,flags,7)) and cpu.mem_read(0x35016,2)==b'\1\1' and redraw==1
      assert newclock==(clock+max(1,((50*factor)&65535)//divisor))&0xffffffff
      assert message==((0x33e if traits&2 else 0x33f) if visible else 0)
      digest.update(out+struct.pack('<IBH',newclock,redraw,message));cases+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=19,start=0x190d,endExclusive=0x19c6,sliceSha256=hashlib.sha256(original[0x190d:0x19c6]).hexdigest(),cases=cases,resultsSha256=digest.hexdigest(),memoryOnlyRelocation=dict(offset=0x197b,originalBytes=before,emulatedBytes=bytes(code[0x197b:0x1980]).hex()),order='traits [0,2,4,6]; flags [0,6,255]; clock [0,65535,4294967295]; factor [0,1,100,255]; divisor [1,100,255]; visibility [0,1]',encoding='cell terrain,flags,object bytes; clock uint32 LE; redraw byte; message uint16 LE (0=none)',limitations=['Trait/cost helpers execute original instructions; species-zero trait word supplied in CS memory.','Redraw and message calls logged; visibility API/routine result supplied, not verified.','Only closed-door branch, preserving entity position; ordinary object relocation and combat not executed.','Episode one only.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-door-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
