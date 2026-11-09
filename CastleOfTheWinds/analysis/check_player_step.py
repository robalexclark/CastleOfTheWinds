"""Original movement dispatcher through entry/running decision, before commit or combat."""
import hashlib,json,struct,sys
wide='--wide' in sys.argv
tile_count=256 if wide else 132
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
original=segment(9);code=bytearray(original)
for site,target in ((0x121,0x2000),(0x7f9,0x5000),(0x81b,0x5000),(0x28b,0x5000),(0x3eb,0x5000)):struct.pack_into('<H',code,site+3,target)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x20000,segment(12));cpu.mem_write(0x50000,segment(21))
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
redraw=0
def hook(cpu,address,size,user):
 global redraw
 if address in (0x1020a,0x102e2,0x103b5):cpu.emu_stop()
 elif address==0x101d0:
  sp=cpu.reg_read(UC_X86_REG_SP);assert struct.unpack('<HHH',cpu.mem_read(0x30000+sp,6))[0]==1;redraw+=1;cpu.reg_write(UC_X86_REG_SP,sp+6);cpu.reg_write(UC_X86_REG_IP,0x1d5)
cpu.hook_add(UC_HOOK_CODE,hook)
def word(a,v):cpu.mem_write(a,struct.pack('<H',v))
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
hash=hashlib.sha256()
for test in range(8192):
 width=1+rand(64);height=1+rand(64);x=rand(width);y=rand(height);action=(lambda r: r+1 if r<8 else r+35)(rand(16));direction=action-42 if action>=43 else action;terrain=rand(tile_count);flags=rand(256);originFlags=rand(256);repeat=(0,1,65535)[rand(3)];mode=rand(2);option=rand(2);occupant=(None,0,1,65535)[rand(4)];second=rand(65536);dynamic=rand(256)
 dx=1 if direction in (2,3,4) else -1 if direction in (6,7,8) else 0;dy=-1 if direction in (1,2,8) else 1 if direction in (4,5,6) else 0;tx=min(max(x+dx,0),width-1);ty=min(max(y+dy,0),height-1)
 origin=0x30000+0xce2+(y*64+x)*3;dest=0x30000+0xce2+(ty*64+tx)*3
 cpu.mem_write(origin,bytes((0,originFlags,0)));cpu.mem_write(dest,bytes((terrain,flags,0 if occupant is None else 1)));cpu.mem_write(0x34d1c,bytes((y,x)));word(0x30480,height);word(0x30482,width);word(0x30330,repeat);word(0x30332,mode);word(0x300b2,option);word(0x30098,0);word(0x34962,0x6000);word(0x36000,0x7000);word(0x37000,occupant or 0);word(0x37002,second);cpu.mem_write(0x34037+terrain,bytes((dynamic,)));word(0x3f806,action)
 cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);redraw=0
 cpu.emu_start(0x1000f,0x1ffff,count=1000)
 ip=cpu.reg_read(UC_X86_REG_IP);assert ip in (0x20a,0x2e2,0x3b5) and cpu.reg_read(UC_X86_REG_SP)==0xf000
 route=1 if ip==0x20a else 0 if ip==0x2e2 else 2
 out=cpu.mem_read(0x3f7f4,4)+cpu.mem_read(dest,3)+cpu.mem_read(0x30330,2)+cpu.mem_read(0x3f7f2,2)+bytes((redraw,route));hash.update(out)
result=dict(cases=8192,resultsSha256=hash.hexdigest(),sourceSha256=hashlib.sha256(source).hexdigest(),codeSha256=hashlib.sha256(original[:0x3bf]).hexdigest(),encoding='Exact LCG generator in script; destination x,y signed16 LE,cell3bytes,repeat uint16,door cost uint16,redraw byte,route0=commit1=encounter2=stop',limitations=['Original adjacency, dispatcher bounds, door/occupant, terrain and running helpers execute through five in-memory far-call segment relocations.','Only redraw is shimmed; input UI mode0098 zero. Stops before position commit or encounter; no scheduler/world observation/UI execution.',f'Raw tiles0..{tile_count-1}, normalized positions/dimensions; no stairs actions or episode-two equivalence.', 'Added alias inputs43..50 from native1058:11ae direction decoding.'])
(root/'CastleOfTheWinds/evidence/ghidra/player-step-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
