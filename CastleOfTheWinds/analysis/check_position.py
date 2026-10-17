"""Execute full episode-one position/view update, including native flag-region scan.
Only SETSCROLLPOS is logged and skipped; no game logic calls are replaced.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+8*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
def word(address,value):cpu.mem_write(address,struct.pack('<H',value))
scroll=[]
def hook(cpu,address,size,user):
 if address in (0x10505,0x1055a):
  args=struct.unpack('<HHHH',cpu.mem_read(0x40000+cpu.reg_read(UC_X86_REG_SP),8));assert args[0]==1 and args[3]==0x1234
  scroll.append((args[2],args[1]));cpu.reg_write(UC_X86_REG_SP,cpu.reg_read(UC_X86_REG_SP)+8);cpu.reg_write(UC_X86_REG_IP,(address-0x10000)+5)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
cases=12000;digest=hashlib.sha256();calls=0
for test in range(cases):
 width=1+rand(64);height=1+rand(64);ox=rand(width);oy=rand(height);x=rand(width);y=rand(height)
 sx=1+rand(width);sy=1+rand(height);left=rand(width-sx+1);top=rand(height-sy+1)
 mx=rand(sx//2+1);my=rand(sy//2+1);cx=rand(sx+1);cy=rand(sy+1)
 option=rand(2);force=rand(2);pattern=rand(4)
 flags=bytearray(height*64)
 for row in range(height):
  for col in range(width):
   flags[row*64+col]=32 if (pattern==1 or (pattern==2 and col%5!=0 and row%5!=0) or (pattern==3 and rand(2))) else 0
 memory=bytearray(height*64*3)
 memory[1::3]=flags
 cpu.mem_write(0x30ce2,bytes(memory));cpu.mem_write(0x34d1c,bytes((oy,ox,255,255)))
 for offset,value in [(0x480,height),(0x482,width),(0x495e,sx),(0x4d68,sy),(0x3d84,left),(0x4be8,top),(0x4dde,left+sx),(0x3cf6,top+sy),(0x336,mx),(0x334,my),(0x33a,cx),(0x338,cy),(0xb4,option),(0x4eae,0x1234)]:word(0x30000+offset,value)
 word(0x48006,force);word(0x48008,x);word(0x4800a,y)
 cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);scroll.clear()
 cpu.emu_start(0x10453,0x1055f,count=4000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x55f and cpu.reg_read(UC_X86_REG_SP)==0x7000
 positions=bytes(cpu.mem_read(0x34d1c,4));assert positions==bytes((y,x,oy,ox))
 view=[struct.unpack('<H',cpu.mem_read(0x30000+a,2))[0] for a in (0x3d84,0x4be8,0x4dde,0x3cf6)]
 digest.update(positions+struct.pack('<HHHHB',*view,len(scroll)))
 for bar,pos in scroll:digest.update(struct.pack('<HH',bar,pos))
 calls+=len(scroll)
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=9,start=0x453,endExclusive=0x55f,sliceSha256=hashlib.sha256(code[0x453:0x55f]).hexdigest(),regionStart=0x56c,regionEndExclusive=0x77f,regionSha256=hashlib.sha256(code[0x56c:0x77f]).hexdigest(),cases=cases,scrollCalls=calls,resultsSha256=digest.hexdigest(),generator='LCG seed 0x12345678, seed=1664525*seed+1013904223 modulo 2^32; rand(n)=(seed>>8)%n; see script for exact input order',encoding='current y,x, previous y,x bytes; left,top,right,bottom uint16 LE; scroll count byte; each scroll bar,position uint16 LE',limitations=['Only SETSCROLLPOS calls at 0505/055a skipped with 8 argument bytes removed; arguments logged.','Tests valid maps 1..64 and bounded view spans; preserves original region-scan and view arithmetic, not invalid-state behavior.','No visibility redraw, encounters, scheduler, Windows execution or episode-two equivalence.'])
(root/'CastleOfTheWinds/evidence/ghidra/position-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
