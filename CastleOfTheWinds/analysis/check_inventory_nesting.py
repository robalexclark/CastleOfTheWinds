"""Original recursive container flag safeguard; display logged."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0];sector,size=struct.unpack_from('<HH',source,table+13*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
message=0
def hook(cpu,address,size,user):
 global message
 if address==0x1051a:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,message=struct.unpack('<HH',cpu.mem_read(0x30000+sp,4));assert mode==1
  cpu.reg_write(UC_X86_REG_SP,sp+4);cpu.reg_write(UC_X86_REG_IP,0x51f)
cpu.hook_add(UC_HOOK_CODE,hook)
hash=hashlib.sha256()
for test in range(8192):
 flags=[(rand()>>8)&255 for _ in range(10)]
 for i,flag in enumerate(flags):
  handle=0x6000+i*2;record=0x6200+i*0x80;cpu.mem_write(0x30000+handle,struct.pack('<H',record));cpu.mem_write(0x30000+record,bytes(128));cpu.mem_write(0x30000+record+9,bytes((flag,)))
  if i>=7:cpu.mem_write(0x30000+record+10,struct.pack('<H',handle+2 if i<9 else 0))
  elif i<3:
   cpu.mem_write(0x30000+record+36,struct.pack('<H',2))
   for slot,child in enumerate((i*2+1,i*2+2)):cpu.mem_write(0x30000+record+43+slot*5,struct.pack('<H',0x6000+child*2))
 dest=0 if test%4==0 else 0x600e
 cpu.mem_write(0x3f000,struct.pack('<HHHH',0xf000,0x1000,dest,0x6000));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);message=0
 cpu.emu_start(0x104d4,0x1f000,count=3000)
 assert cpu.reg_read(UC_X86_REG_IP)==0xf000 and cpu.reg_read(UC_X86_REG_SP)==0xf008
 hash.update(struct.pack('<HH',cpu.reg_read(UC_X86_REG_AX),message))
result=dict(cases=8192,sourceSha256=hashlib.sha256(source).hexdigest(),codeSha256=hashlib.sha256(code[0x4d4:0x571]).hexdigest(),resultsSha256=hash.hexdigest(),encoding='LCG seed12345678 multiplier1664525 increment1013904223; ten flags=(next>>8)&255; candidate full binary tree nodes0..6, parent i children2i+1,2i+2 for i<3; destination chain nodes7..9 or null if test%4=0; output blocked,message uint16 LE',limitations=['Valid synthetic acyclic trees/chains. Original recursion and prologues execute. Only message display is skipped/logged. Raw flag semantics not named; no insertion or heap behavior.'])
(root/'CastleOfTheWinds/evidence/ghidra/inventory-nesting-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
