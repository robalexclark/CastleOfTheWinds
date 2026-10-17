"""Original inventory admission checks; UI calls logged/skipped."""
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
 if address==0x103f7:
  sp=cpu.reg_read(UC_X86_REG_SP);dest,message=struct.unpack('<HH',cpu.mem_read(0x30000+sp,4));cpu.reg_write(UC_X86_REG_AX,1);cpu.reg_write(UC_X86_REG_SP,sp+4);cpu.reg_write(UC_X86_REG_IP,0x3fc)
 elif address in (0x1040e,0x1041c):
  sp=cpu.reg_read(UC_X86_REG_SP);cpu.reg_write(UC_X86_REG_SP,sp+(8 if address==0x1040e else 4));cpu.reg_write(UC_X86_REG_IP,address-0x10000+5)
cpu.hook_add(UC_HOOK_CODE,hook)
hash=hashlib.sha256()
for test in range(8192):
 count=1+rand()%6;first=rand();second=rand();player=rand()%(count+1);silent=rand()%2
 for i in range(count):
  flags=(rand()>>8)&255;a=rand();b=rand();cap=rand();othercap=rand();record=0x6200+i*0x40
  if test%4==0:cap=(a+second)&0xffffffff;othercap=(b+first)&0xffffffff
  if test%4==1:cap=othercap=0xffffffff
  cpu.mem_write(0x36000+i*2,struct.pack('<H',record));cpu.mem_write(0x30000+record+9,struct.pack('<BHIIII',flags,0x6000+(i+1)*2 if i+1<count else 0,a,b,cap,othercap))
 cpu.mem_write(0x34dea,struct.pack('<H',0x6000+player*2 if player<count else 0));cpu.mem_write(0x34eb7,bytes((silent*128,)));cpu.mem_write(0x3f806,struct.pack('<IIH',first,second,0x6000))
 cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);message=0
 cpu.emu_start(0x10336,0x1043d,count=1000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x43d and cpu.reg_read(UC_X86_REG_SP)==0xf000
 hash.update(struct.pack('<HH',cpu.reg_read(UC_X86_REG_AX),message))
result=dict(cases=8192,sourceSha256=hashlib.sha256(source).hexdigest(),codeSha256=hashlib.sha256(code[0x336:0x43d]).hexdigest(),resultsSha256=hash.hexdigest(),encoding='LCG seed12345678 multiplier1664525 increment1013904223; count=1+next%6,first=next,second=next,player=next%(count+1),silent=next%2; node flags=(next>>8)&255,weight=next,word10=next,capacity=next,otherCapacity=next; test mod4=0 capacities equal wrapped total+contribution,mod4=1 capacities max; output allowed uint16 and message ID uint16 LE',limitations=['Valid synthetic acyclic handle chains. Original decision body executes; text formatting/item-name/display boundaries are skipped. No transfer, allocation or total mutation occurs.'])
(root/'CastleOfTheWinds/evidence/ghidra/inventory-entry-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
