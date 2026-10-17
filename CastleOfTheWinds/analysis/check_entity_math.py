"""Execute native distance and entity-cost arithmetic without external calls."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+11*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000),(UC_X86_REG_BP,0x8000),(UC_X86_REG_SP,0x7000),(UC_X86_REG_SI,0x5000)]:cpu.reg_write(reg,value)
def run(start,end):
 cpu.emu_start(0x10000+start,0x10000+end,count=100)
 assert cpu.reg_read(UC_X86_REG_IP)==end and cpu.reg_read(UC_X86_REG_SP)==0x7000
 return cpu.reg_read(UC_X86_REG_AX)
def signed(value):return ((value+32768)&65535)-32768
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
distance=hashlib.sha256();edges=[-32768,-32767,-1,0,1,63,32766,32767];count=0
for test in range(8192):
 if test<4096:coords=[edges[(test>>shift)&7] for shift in (0,3,6,9)]
 else:coords=[signed(rand(65536)) for _ in range(4)]
 cpu.mem_write(0x48006,struct.pack('<hhhh',*coords));result=run(0x1185,0x11a3)
 dy=signed(coords[1]-coords[3]);dx=signed(coords[0]-coords[2]);expected=max(signed(abs(dy)),signed(abs(dx)))&65535
 assert result==expected;distance.update(struct.pack('<H',result));count+=1
cost=hashlib.sha256();cost_count=0
for raw in list(range(256))+[32767,65535]:
 for factor in (0,1,50,100,255):
  for divisor in (1,50,255):
   cpu.mem_write(0x35006,bytes((divisor,factor)));cpu.mem_write(0x48008,struct.pack('<H',raw));result=run(0x1151,0x116c)
   assert result==max(1,((raw*factor)&65535)//divisor)
   cost.update(struct.pack('<H',result));cost_count+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=12,distance=dict(start=0x1185,endExclusive=0x11a3,sliceSha256=hashlib.sha256(code[0x1185:0x11a3]).hexdigest(),cases=count,resultsSha256=distance.hexdigest(),order='4096 cartesian combinations of edge [-32768,-32767,-1,0,1,63,32766,32767]; then 4096 full-word LCG cases seed 0x12345678'),entityCost=dict(start=0x1151,endExclusive=0x116c,sliceSha256=hashlib.sha256(code[0x1151:0x116c]).hexdigest(),cases=cost_count,resultsSha256=cost.hexdigest(),order='raw [0..255,32767,65535], factor [0,1,50,100,255], divisor [1,50,255]'),encoding='each result uint16 LE',limitations=['No calls or patches; arithmetic bodies only.','Distance preserves 16-bit overflow, including signed absolute -32768.','Entity-cost discards multiply high word before division; zero divisor excluded.','No movement, combat, AI or scheduler effects executed; episode one only.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-math-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
