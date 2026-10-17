"""Native removal + item contribution + nested totals; successful logical lock/unlock shims."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
original=segment(14);code=bytearray(original);struct.pack_into('<H',code,0x772,0x2000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x20000,segment(16))
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
refresh=0
def hook(cpu,address,size,user):
 global refresh
 if address in (0x106e9,0x107a6):
  sp=cpu.reg_read(UC_X86_REG_SP);assert bytes(cpu.mem_read(0x30000+sp,2))==b'\x00\x60'
  cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_AX,0x6200);cpu.reg_write(UC_X86_REG_IP,address-0x10000+5)
 elif address==0x107b1:refresh+=1;cpu.reg_write(UC_X86_REG_IP,0x7b5)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256()
for test in range(4096):
 count=1+rand()%8;index=rand()%count;search=rand()%2;player=rand()%3
 for handle,record in ((0x6000,0x6200),(0x6002,0x6400),(0x6004,0x6600)):cpu.mem_write(0x30000+handle,struct.pack('<H',record));cpu.mem_write(0x30000+record,bytes(256))
 for i,record in enumerate((0x6200,0x6400)):
  flags=(rand()>>8)&255;a=rand();b=rand();cpu.mem_write(0x30000+record+9,struct.pack('<BHII',flags,0x6002 if i==0 else 0,a,b))
 cpu.mem_write(0x36224,struct.pack('<H',count))
 for i in range(count):
  kind=rand()%256;reserved=rand()%256;sub=rand()%256
  cpu.mem_write(0x36228+i*5,struct.pack('<BBBH',kind,reserved,sub,0x6004 if i==index else 0x6010+i*2))
 record=bytearray(36);record[0]=rand()%21;record[1]=rand()%16;record[9]=(rand()>>8)&255;struct.pack_into('<H',record,10,0x6000)
 for offset in (12,16,18,28,32):struct.pack_into('<I',record,offset,rand())
 cpu.mem_write(0x36600,bytes(record));cpu.mem_write(0x34dea,struct.pack('<H',0x6000+player*2 if player<2 else 0));cpu.mem_write(0x3f806,struct.pack('<HHH',0xffff if search else index,0x6000,0x6004));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);refresh=0
 cpu.emu_start(0x106e3,0x107b5,count=3000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x7b5 and cpu.reg_read(UC_X86_REG_SP)==0xf000
 hash.update(cpu.mem_read(0x36224,2)+cpu.mem_read(0x36228,count*5)+cpu.mem_read(0x3620c,8)+cpu.mem_read(0x3640c,8)+cpu.mem_read(0x3660a,2)+bytes((refresh,)))
result=dict(cases=4096,sourceSha256=hashlib.sha256(source).hexdigest(),resultsSha256=hash.hexdigest(),ranges=[dict(segment=n,start=a,endExclusive=b,sha256=hashlib.sha256(segment(n)[a:b]).hexdigest()) for n,a,b in [(14,0x6e3,0x7b5),(14,0x44a,0x4d3),(16,0,len(segment(16)))]],encoding='Generator and output byte order in script: count, all original slot storage including stale tail, two container totals, item parent, load-request byte',limitations=['Original removal, contribution and total-propagation logic execute; one in-memory far-call segment relocation. Successful LocalLock/Unlock shims. Load recalculation logged/skipped; arithmetic previously tested independently. Valid two-container chain and existing item only; no missing-item scan or malformed pointers.'])
(root/'CastleOfTheWinds/evidence/ghidra/inventory-removal-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
