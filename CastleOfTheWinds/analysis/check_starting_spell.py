"""Initial level-one learning via original 10a8:0000 body. UI boundaries only shimmed."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
code=segment(22);data=segment(32);cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
menus=messages=0
names=[]
def hook(cpu,address,size,user):
 global menus,messages,names
 site=address-0x10000
 if site==0xaf:menus+=1;cpu.reg_write(UC_X86_REG_IP,0xb3)
 elif site==0xc6:
  sp=cpu.reg_read(UC_X86_REG_SP);args=struct.unpack('<7H',cpu.mem_read(0x30000+sp,14));assert args[:4]==(0,0,0,0) and args[5]==0x2a
  names.append(args[4]);cpu.mem_write(0x30000+args[6],b'\x00');cpu.reg_write(UC_X86_REG_SP,sp+14);cpu.reg_write(UC_X86_REG_IP,0xcb)
 elif site==0xd3:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,text=struct.unpack('<HH',cpu.mem_read(0x30000+sp,4));assert mode==1;messages+=1
  cpu.reg_write(UC_X86_REG_SP,sp+4);cpu.reg_write(UC_X86_REG_IP,0xd8)
cpu.hook_add(UC_HOOK_CODE,hook);digest=hashlib.sha256();cases=[]
for choice in range(6):
 cpu.mem_write(0x30000,data);cpu.mem_write(0x34d04,struct.pack('<H',1));cpu.mem_write(0x3f806,struct.pack('<H',choice));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);menus=messages=0;names=[]
 cpu.emu_start(0x1000f,0x100d8,count=500)
 assert cpu.reg_read(UC_X86_REG_IP)==0xd8 and cpu.reg_read(UC_X86_REG_SP)==0xf000 and menus==messages==1 and len(names)==1
 spell=bytes(cpu.mem_read(0x3063a,432));learned=bytes(cpu.mem_read(0x3081c,20));digest.update(spell+learned+struct.pack('<HHH',menus,messages,names[0]));cases.append(dict(choice=choice,nameId=names[0],learnedCost=spell[choice*12+4]))
result=dict(cases=cases,sourceSha256=hashlib.sha256(source).hexdigest(),codeSha256=hashlib.sha256(code[0xf:0xd8]).hexdigest(),initialTableSha256=hashlib.sha256(data[0x63a:0x7ea]).hexdigest(),resultsSha256=digest.hexdigest(),encoding='For choice0..5: entire36*12 spelltable,10 learnedslot int16 LE,menu-count uint16,message-count uint16,nameID uint16',limitations=['Initial level1, unknown shipped spell records and empty learned slots only. Actual learning arithmetic/list mutation executes. Menu rebuilding 1e5c and text formatting/display shimmed; no casting or learning at later levels.'])
(root/'CastleOfTheWinds/evidence/ghidra/starting-spell-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
