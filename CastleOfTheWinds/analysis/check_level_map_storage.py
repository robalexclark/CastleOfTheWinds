"""Execute native level-cache map encoder/decoder blocks; no heap/storage APIs are shimmed inside these blocks."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
p,n=struct.unpack_from('<HH',source,table+22*8);code=source[p<<shift:(p<<shift)+n]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256();sizes=[]
for test in range(128):
 cells=bytearray(0x3000)
 for plane in range(3):
  value=0
  for i in range(4096):
   draw=rand()
   if i==0 or draw%[1,2,8,256][test%4]==0:value=(draw>>16)&255
   cells[i*3+plane]=value
 cpu.mem_write(0x30ce2,bytes(cells));cpu.mem_write(0x30cc6,bytes(2));cpu.mem_write(0x3f7ee,struct.pack('<H',0x4000))
 for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000),(UC_X86_REG_SI,0)]:cpu.reg_write(reg,value)
 cpu.emu_start(0x11d8c,0x11e16,count=1000000);assert cpu.reg_read(UC_X86_REG_IP)==0x1e16
 count=cpu.reg_read(UC_X86_REG_SI);encoded=bytes(cpu.mem_read(0x40000,count));assert struct.unpack('<H',cpu.mem_read(0x30cc6,2))[0]==count
 cpu.mem_write(0x30ce2,bytes(0x3000));cpu.mem_write(0x3f7e8,struct.pack('<HH',0,0x4000))
 cpu.emu_start(0x11fc0,0x12009,count=1000000);assert cpu.reg_read(UC_X86_REG_IP)==0x2009
 consumed=struct.unpack('<H',cpu.mem_read(0x3f7e8,2))[0];decoded=bytes(cpu.mem_read(0x30ce2,0x3000));assert decoded==cells and consumed==count
 hash.update(struct.pack('<H',count));hash.update(encoded);hash.update(decoded);sizes.append(count)
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=128,resultsSha256=hash.hexdigest(),encoderSha256=hashlib.sha256(code[0x1d8c:0x1e16]).hexdigest(),decoderSha256=hashlib.sha256(code[0x1fc0:0x2009]).hexdigest(),minimumBytes=min(sizes),maximumBytes=max(sizes),limits=['Actual map-plane RLE instructions only; timestamp, queues, object ownership, recursive item serialization and file/heap allocation remain separate.','Valid native encoder output is decoded; malformed-input handling is not an original-runtime equivalence claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/level-map-storage-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
