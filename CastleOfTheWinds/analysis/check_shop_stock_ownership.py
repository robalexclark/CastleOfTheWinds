"""Native town-leave/enter merchant-stock ownership transfer, including zero stock and both town ranges."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes();assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0];p,n=struct.unpack_from('<HH',source,table+17*8);code=source[p<<shift:(p<<shift)+n]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code);seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256()
for test in range(4096):
 data=bytearray(65536);struct.pack_into('<H',data,0x96,0 if test%2==0 else 21)
 for index in range(10):
  x=index*3+1;y=5;offset=0x522+index*14;data[offset:offset+2]=bytes((y,x));stock=rand()&65535 if test%4<2 else 0;struct.pack_into('<H',data,offset+12,stock)
  obj=index+1;handle=0x6000+obj*2;pointer=0x7000+index*8;data[0xce2+(y*64+x)*3+2]=obj;struct.pack_into('<H',data,0x4960+obj*2,handle);struct.pack_into('<H',data,handle,pointer);struct.pack_into('<H',data,pointer+2,rand()&65535)
 cpu.mem_write(0x30000,bytes(data))
 for entry in (0x1910,0x1998):
  cpu.mem_write(0x3f000,struct.pack('<HH',0xf000,0x1000))
  for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000),(UC_X86_REG_SP,0xf000),(UC_X86_REG_BP,0xf800)]:cpu.reg_write(reg,value)
  cpu.emu_start(0x10000+entry,0x1f000,count=10000);assert cpu.reg_read(UC_X86_REG_IP)==0xf000
  hash.update(cpu.mem_read(0x30522,140));hash.update(cpu.mem_read(0x37000,80))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,resultsSha256=hash.hexdigest(),sourceSha256Blocks=hashlib.sha256(code[0x1910:0x1a20]).hexdigest(),limits=['Actual1910 and1998 execute; native static object/handle resolution uses valid synthetic tables.','Complete cache storage, allocation, transition story and rendering remain separate.'])
(root/'CastleOfTheWinds/evidence/ghidra/shop-stock-ownership-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
