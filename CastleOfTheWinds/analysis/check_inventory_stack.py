"""Execute 1068:179a with actual contribution/admission/totals and logical handles."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
original=segment(14);code=bytearray(original);struct.pack_into('<H',code,0x17d1,0x2000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x20000,segment(16))
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
refresh=0;messages=[]
def hook(cpu,address,size,user):
 global refresh,messages
 site=address-0x10000
 if site==0x3f7:
  sp=cpu.reg_read(UC_X86_REG_SP);dest,message=struct.unpack('<HH',cpu.mem_read(0x30000+sp,4));messages.append(message)
  cpu.reg_write(UC_X86_REG_AX,1);cpu.reg_write(UC_X86_REG_SP,sp+4);cpu.reg_write(UC_X86_REG_IP,0x3fc)
 elif site in (0x40e,0x41c):
  sp=cpu.reg_read(UC_X86_REG_SP);cpu.reg_write(UC_X86_REG_SP,sp+(8 if site==0x40e else 4));cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site==0x1821:refresh+=1;cpu.reg_write(UC_X86_REG_IP,0x1825)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256()
for test in range(4096):
 player=rand()%3;silent=rand()%2
 for handle,record in ((0x6000,0x6200),(0x6002,0x6400),(0x6004,0x6600),(0x6006,0x6800)):
  cpu.mem_write(0x30000+handle,struct.pack('<H',record));cpu.mem_write(0x30000+record,bytes(256))
 for i,record in enumerate((0x6200,0x6400)):
  flags=(rand()>>8)&255;a=rand();b=rand();cap=rand();othercap=rand()
  if test%4!=3:cap=othercap=0xffffffff
  cpu.mem_write(0x30000+record+9,struct.pack('<BHIIII',flags,0x6002 if i==0 else 0,a,b,cap,othercap))
 record=bytearray(36);record[0]=rand()%21;record[1]=rand()%5;record[9]=(rand()>>8)&127
 for offset in (12,16,18,28,32):struct.pack_into('<I',record,offset,rand())
 quantity=rand();cpu.mem_write(0x36812,struct.pack('<I',quantity))
 for i in range(5):cpu.mem_write(0x36226+i*5,struct.pack('<H',0x6006))
 cpu.mem_write(0x36600,bytes(record));cpu.mem_write(0x34dea,struct.pack('<H',0x6000+player*2 if player<2 else 0));cpu.mem_write(0x3f806,struct.pack('<HH',0x6000,0x6004));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);refresh=0;messages=[];cpu.mem_write(0x34eb7,bytes((silent*128,)))
 cpu.emu_start(0x117a9,0x11828,count=3000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x1828 and cpu.reg_read(UC_X86_REG_SP)==0xf000 and len(messages)<=1
 hash.update(struct.pack('<H',cpu.reg_read(UC_X86_REG_AX))+cpu.mem_read(0x36812,4)+cpu.mem_read(0x3620c,8)+cpu.mem_read(0x3640c,8)+bytes((refresh,len(messages)))+b''.join(struct.pack('<H',m) for m in messages))
result=dict(cases=4096,sourceSha256=hashlib.sha256(source).hexdigest(),resultsSha256=hash.hexdigest(),codeSha256=hashlib.sha256(original[0x17a9:0x1828]).hexdigest(),encoding='Exact generator; success uint16 LE, destination quantity uint32 LE,two total pairs,unconditional load-request byte,message-count byte,message uint16 IDs',limitations=['1068:179a only, resolved destination quantity records, acyclic two-node chain, incoming flag80 clear. Native contribution/admission/total helpers. UI and final load boundaries shimmed; no source disposal or container-wide 1834 transfer.'])
(root/'CastleOfTheWinds/evidence/ghidra/inventory-stack-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
