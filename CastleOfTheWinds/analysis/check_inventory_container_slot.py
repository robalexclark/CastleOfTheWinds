"""Native checked explicit-slot insertion + contributions/totals; successful logical memory shims."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
original=segment(14);code=bytearray(original);struct.pack_into('<H',code,0x1da,0x2000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x20000,segment(16))
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
refresh=0
unlocks=0
messages=[]
def hook(cpu,address,size,user):
 global refresh,unlocks,messages
 site=address-0x10000
 if site==0x3f7:
  sp=cpu.reg_read(UC_X86_REG_SP);dest,message=struct.unpack('<HH',cpu.mem_read(0x30000+sp,4));messages.append(message)
  cpu.reg_write(UC_X86_REG_AX,1);cpu.reg_write(UC_X86_REG_SP,sp+4);cpu.reg_write(UC_X86_REG_IP,0x3fc)
 elif site in (0x2bd,0x66c,0x51a):
  sp=cpu.reg_read(UC_X86_REG_SP);mode,message=struct.unpack('<HH',cpu.mem_read(0x30000+sp,4));assert mode==1;messages.append(message)
  cpu.reg_write(UC_X86_REG_SP,sp+4);cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site in (0x40e,0x41c):
  sp=cpu.reg_read(UC_X86_REG_SP);cpu.reg_write(UC_X86_REG_SP,sp+(8 if site==0x40e else 4));cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site in (0x175,0x266):
  sp=cpu.reg_read(UC_X86_REG_SP);assert bytes(cpu.mem_read(0x30000+sp,2))==b'\x00\x60'
  cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_AX,0x6200);cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site in (0x1f8,0x247,0x312):
  sp=cpu.reg_read(UC_X86_REG_SP);assert bytes(cpu.mem_read(0x30000+sp,2))==b'\x00\x60'
  unlocks+=1;cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site==0x252:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,size,handle=struct.unpack('<HHH',cpu.mem_read(0x30000+sp,6));assert mode==0x42 and handle==0x6000
  cpu.reg_write(UC_X86_REG_SP,sp+6);cpu.reg_write(UC_X86_REG_AX,handle);cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site==0x30d:refresh+=1;cpu.reg_write(UC_X86_REG_IP,0x311)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256()
for test in range(4096):
 index=rand()%15;player=rand()%3;silent=rand()%2
 if test%8==1:index=5;player=0
 if test%8==2:index=2;player=0
 for handle,record in ((0x6000,0x6200),(0x6002,0x6400),(0x6004,0x6600)):cpu.mem_write(0x30000+handle,struct.pack('<H',record));cpu.mem_write(0x30000+record,bytes(256))
 for i,record in enumerate((0x6200,0x6400)):
  flags=(rand()>>8)&255;a=rand();b=rand();cap=rand();othercap=rand()
  if test%4!=3:cap=othercap=0xffffffff
  cpu.mem_write(0x30000+record+9,struct.pack('<BHIIII',flags,0x6002 if i==0 else 0,a,b,cap,othercap))
 cpu.mem_write(0x36224,struct.pack('<HH',15,15))
 record=bytearray(36);record[0]=rand()%21;record[1]=rand()%16;record[9]=((rand()>>8)&255)|128
 for offset in (12,16,18,28,32):struct.pack_into('<I',record,offset,rand())
 if test%8==1:record[0]=8
 if test%8==2:record[0]=6;record[1]=17
 if test%8==3:record[9]|=0x40
 children=[(rand()>>8)&255 for _ in range(2)]
 for child,flag in enumerate(children):
  handle=0x6040+child*2;offset=0x7400+child*0x80
  cpu.mem_write(0x30000+handle,struct.pack('<H',offset));cpu.mem_write(0x30000+offset,bytes(128));cpu.mem_write(0x30000+offset+9,bytes((flag,)))
 for i in range(15):
  kind=rand()%256;reserved=rand()%256;sub=rand()%256;occupied=rand()%2;otherSubtype=rand()%32
  if i==index and test%4!=3:kind=(kind&128)|record[0];sub=record[1];occupied=0
  if test%8==3 and i==index:kind=128|record[0];sub=record[1];occupied=0
  if test%8==1 and i==2:occupied=1;otherSubtype=17
  if test%8==2 and i==5:occupied=1
  cpu.mem_write(0x36228+i*5,struct.pack('<BBBH',kind,reserved,sub,0x6010+i*2 if occupied else 0))
  cpu.mem_write(0x36010+i*2,struct.pack('<H',0x6800+i*0x40));cpu.mem_write(0x36801+i*0x40,bytes((otherSubtype,)))
 cpu.mem_write(0x36600,bytes(128));cpu.mem_write(0x36600,bytes(record));cpu.mem_write(0x36624,struct.pack('<H',2))
 for child in range(2):cpu.mem_write(0x3662b+child*5,struct.pack('<H',0x6040+child*2))
 cpu.mem_write(0x34dea,struct.pack('<H',0x6000+player*2 if player<2 else 0));cpu.mem_write(0x3f806,struct.pack('<HHHH',1,index,0x6000,0x6004));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);refresh=unlocks=0;messages=[];cpu.mem_write(0x34eb7,bytes((silent*128,)))
 cpu.emu_start(0x10171,0x1031a,count=3000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x31a and cpu.reg_read(UC_X86_REG_SP)==0xf000 and len(messages)<=2
 hash.update(struct.pack('<H',cpu.reg_read(UC_X86_REG_AX))+cpu.mem_read(0x36228,75)+cpu.mem_read(0x3620c,8)+cpu.mem_read(0x3640c,8)+bytes((refresh,len(messages)))+b''.join(struct.pack('<H',m) for m in messages)+cpu.mem_read(0x3660a,2))
result=dict(cases=4096,sourceSha256=hashlib.sha256(source).hexdigest(),resultsSha256=hash.hexdigest(),codeSha256=hashlib.sha256(original[0x171:0x31a]).hexdigest(),encoding='Exact generator in script; output success uint16 LE,15 slot records,two total pairs,load-request byte,message-count byte,ordered message uint16 IDs, incoming parent uint16',limitations=['Checked explicit-slot insertion, ordinary destination, incoming flag80 set, two nested raw child records. Actual admission/slot/contribution/total helpers execute. Successful logical lock/unlock shims; one far-call memory relocation. UI boundaries and load recalculation logged/skipped. Actual nesting helper executes; no stacking or equipment-effect execution.'])
(root/'CastleOfTheWinds/evidence/ghidra/inventory-container-slot-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
