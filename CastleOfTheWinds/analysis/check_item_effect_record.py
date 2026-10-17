"""Original item-effect record append, successful logical lock/reallocation shims."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0];sector,size=struct.unpack_from('<HH',source,table+13*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
length=0;growth=0
def hook(cpu,address,size,user):
 global length,growth
 site=address-0x10000;sp=cpu.reg_read(UC_X86_REG_SP)
 if site in (0xb8d,0xbdd,0xbb0,0xc98):
  assert bytes(cpu.mem_read(0x30000+sp,2))==struct.pack('<H',0x6000)
  cpu.reg_write(UC_X86_REG_AX,0x6200);cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site==0xbcd:
  flags,size,handle=struct.unpack('<HHH',cpu.mem_read(0x30000+sp,6));assert flags==0x42 and handle==0x6000 and size>length
  cpu.mem_write(0x36200+length,bytes(size-length));length=size;growth+=1;cpu.reg_write(UC_X86_REG_AX,handle);cpu.reg_write(UC_X86_REG_SP,sp+6);cpu.reg_write(UC_X86_REG_IP,site+5)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
hash=hashlib.sha256()
for test in range(4096):
 count=rand(14);capacity=count+rand(2);length=12+capacity*10;record=bytearray(rand(256) for _ in range(length));record[10]=(capacity<<4)|count
 duration=rand(65536);arg0=rand(65536);arg1=rand(65536);parameter=rand(65536);kind=rand(65536);flags=rand(256)
 cpu.mem_write(0x36200,bytes(record));cpu.mem_write(0x36000,struct.pack('<H',0x6200));cpu.mem_write(0x3f806,struct.pack('<7H',duration,arg0,arg1,parameter,kind,flags,0x6000));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);growth=0
 cpu.emu_start(0x10b8a,0x10ca0,count=500)
 assert cpu.reg_read(UC_X86_REG_IP)==0xca0 and cpu.reg_read(UC_X86_REG_SP)==0xf000 and cpu.reg_read(UC_X86_REG_AX)==1
 hash.update(struct.pack('<HB',length,growth)+cpu.mem_read(0x36200,length))
result=dict(cases=4096,sourceSha256=hashlib.sha256(source).hexdigest(),codeSha256=hashlib.sha256(code[0xb8a:0xca0]).hexdigest(),resultsSha256=hash.hexdigest(),encoding='LCG12345678; count Rand14,capacity=count+Rand2; random record bytes; duration,arg0,arg1,parameter,kind Rand65536,flags Rand256; output length uint16,growth byte,record bytes',limitations=['Successful logical zero-extending realloc and lock/unlock shims. Count<=13 to avoid native capacity-nibble overflow. Raw existing bytes preserved, no effect execution/equipment binding.'])
(root/'CastleOfTheWinds/evidence/ghidra/item-effect-record-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
