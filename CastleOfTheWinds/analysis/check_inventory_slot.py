"""Original slot compatibility checks; display logged."""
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
 if address==0x1066c:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,message=struct.unpack('<HH',cpu.mem_read(0x30000+sp,4));assert mode==1
  cpu.reg_write(UC_X86_REG_SP,sp+4);cpu.reg_write(UC_X86_REG_IP,0x671)
cpu.hook_add(UC_HOOK_CODE,hook)
hash=hashlib.sha256()
for test in range(8192):
 player=rand()%2;index=rand()%15;kind=rand()%256;subtype=rand()%256;slotkind=rand()%256;slotsub=rand()%256;occupied=rand()%2;other=rand()%3;silent=rand()%3
 if test%4==0:index=5;kind=8;slotkind=0;slotsub=0
 if test%4==1:index=2;kind=6;subtype=17;slotkind=0;slotsub=0
 if test%4==2:slotkind=kind;slotsub=subtype;occupied=0
 cpu.mem_write(0x36200,bytes(128));cpu.mem_write(0x36228+index*5,struct.pack('<BBBH',slotkind,0,slotsub,0x7777 if occupied else 0));cpu.mem_write(0x36235,struct.pack('<H',0x6002 if other else 0));cpu.mem_write(0x36244,struct.pack('<H',1 if other else 0));cpu.mem_write(0x36002,struct.pack('<H',0x6400));cpu.mem_write(0x36401,bytes((17 if other==1 else 3,)));cpu.mem_write(0x36500,bytes((kind,subtype)));cpu.mem_write(0x36000,struct.pack('<H',0x6200 if player else 0x6300));cpu.mem_write(0x34dea,struct.pack('<H',0x6000));cpu.mem_write(0x3f806,struct.pack('<HHHH',silent,index,0x6500,0x6200))
 cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);message=0
 cpu.emu_start(0x10622,0x106c8,count=200)
 assert cpu.reg_read(UC_X86_REG_IP)==0x6c8 and cpu.reg_read(UC_X86_REG_SP)==0xf000
 hash.update(struct.pack('<HH',cpu.reg_read(UC_X86_REG_AX),message))
result=dict(cases=8192,sourceSha256=hashlib.sha256(source).hexdigest(),codeSha256=hashlib.sha256(code[0x622:0x6c8]).hexdigest(),resultsSha256=hash.hexdigest(),encoding='LCG seed12345678 multiplier1664525 increment1013904223; per-case player%2,index%15,kind%256,subtype%256,slotkind%256,slotsub%256,occupied%2,other%3,silent%3; overrides and aliasing are specified in script; outputs allowed/message uint16 LE',limitations=['Synthetic valid slot record and handles. Message display logged, not executed. Slot-2 occupancy aliases offset35 and slot-5 occupancy aliases offset44; original memory layout is preserved. No insertion, allocation or equipment effects.'])
(root/'CastleOfTheWinds/evidence/ghidra/inventory-slot-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
