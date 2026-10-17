"""Original room/region reveal, raw map mutation without API shims."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0];sector,size=struct.unpack_from('<HH',source,table+20*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
peak=0
def hook(cpu,address,size,user):
 global peak
 if 0x117c8<=address<0x119de:
  count=struct.unpack('<H',cpu.mem_read(0x47ff2,2))[0];assert count<=20;peak=max(peak,count)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
hash=hashlib.sha256()
for test in range(4096):
 width=8+rand(13);height=8+rand(13);x=1+rand(width-2);y=1+rand(height-2);pattern=rand(4);raw=bytearray(height*64*3)
 for row in range(height):
  for col in range(width):
   tile=rand(105);flags=rand(256)&247;obj=rand(256)
   marked=pattern==0 or (pattern==1 and rand(2)) or (pattern==2 and (col==x or row==y)) or (pattern==3 and col%4!=0 and row%4!=0)
   if 0<col<width-1 and 0<row<height-1 and marked:flags|=8
   offset=(row*64+col)*3;raw[offset:offset+3]=bytes((tile,flags,obj))
 raw[(y*64+x)*3+1]|=8;cpu.mem_write(0x30ce2,bytes(raw));cpu.mem_write(0x48006,struct.pack('<HH',x,y));cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0xf000)
 cpu.emu_start(0x11785,0x119de,count=100000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x19de and cpu.reg_read(UC_X86_REG_SP)==0xf000
 hash.update(cpu.mem_read(0x30ce2,len(raw)))
result=dict(cases=4096,sourceSha256=hashlib.sha256(source).hexdigest(),codeSha256=hashlib.sha256(code[0x1785:0x19de]).hexdigest(),resultsSha256=hash.hexdigest(),peakPendingSpans=peak,encoding='LCG12345678; exact shape/raw map generator in script; all height*64*3 mutated bytes per case',limitations=['No calls or shims. Valid maps8..20 with unmarked outer border and initial tile0..104; marked seed, rectangle/random/cross/grid patterns. Native pending-span stack asserted <=20. No full lighting/line-of-sight or renderer execution.'])
(root/'CastleOfTheWinds/evidence/ghidra/room-reveal-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
