"""Execute original item contribution helper, including CS-relative table loads."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0];sector,size=struct.unpack_from('<HH',source,table+15*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256()
for group in range(2):
 for kind in range(256):
  for subtype in range(16):
   flags=0 if group==0 else kind
   cpu.mem_write(0x36000,struct.pack('<H',0x6200));record=bytearray(36);record[0]=kind;record[1]=subtype;record[9]=flags
   for offset in (12,16,18,28,32):struct.pack_into('<I',record,offset,rand())
   cpu.mem_write(0x36200,bytes(record));cpu.mem_write(0x3f806,struct.pack('<HHH',0x6100,0x6104,0x6000));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000)
   cpu.emu_start(0x1000f,0x10210,count=200)
   assert cpu.reg_read(UC_X86_REG_IP)==0x210 and cpu.reg_read(UC_X86_REG_SP)==0xf000
   hash.update(cpu.mem_read(0x36104,4)+cpu.mem_read(0x36100,4))
result=dict(cases=8192,resultsSha256=hash.hexdigest(),sourceSha256=hashlib.sha256(source).hexdigest(),codeSha256=hashlib.sha256(code).hexdigest(),encoding='group 0..1, kind 0..255, subtype 0..15; flags=0 for group0 else kind; LCG seed12345678 multiplier1664525 increment1013904223 writes uint32 at record offsets12,16,18,28,32 in order (overlap intentional); output weight then word10 uint32 LE',limitations=['Original body executes without shims. Raw types/subtypes and flags include unreachable states; table validity counts are not inferred. No physical units or item names assigned.'])
(root/'CastleOfTheWinds/evidence/ghidra/item-contributions-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
