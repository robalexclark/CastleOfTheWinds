"""Execute episode-one movement's door/occupant branch, stopping before encounter or terrain.
Only redraw is shimmed; no encounter resolution or Windows execution is claimed.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2]
source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0]
table=ne+struct.unpack_from('<H',source,ne+34)[0]
shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+8*8)
code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000),(UC_X86_REG_BP,0x8000)]:cpu.reg_write(reg,value)
def word(address,value):cpu.mem_write(address,struct.pack('<H',value))
redraw=[]
def hook(cpu,address,size,user):
 if address==0x101d0:
  redraw.append(tuple(struct.unpack('<HHH',cpu.mem_read(0x40000+cpu.reg_read(UC_X86_REG_SP),6))))
  cpu.reg_write(UC_X86_REG_SP,cpu.reg_read(UC_X86_REG_SP)+6)
  cpu.reg_write(UC_X86_REG_IP,0x1d5)
 elif address in (0x1020a,0x10276,0x103b5):cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,hook)
word(0x47ff4,2);word(0x47ff6,3)
cell=0x30000+0xce2+(3*64+2)*3
word(0x34962,0x6000);word(0x36000,0x7000)
digest=hashlib.sha256();count=0
for terrain in range(256):
 for flags in (0,6,255):
  for repeat in (0,1,65535):
   for occupant in (None,0,1,65535):
    redraw.clear();cpu.mem_write(cell,bytes((terrain,flags,0 if occupant is None else 1)))
    word(0x37000,occupant or 0);word(0x30330,repeat);word(0x47ff2,0)
    cpu.reg_write(UC_X86_REG_SP,0xf000)
    cpu.emu_start(0x1019e,0x10400,count=100)
    end=cpu.reg_read(UC_X86_REG_IP)
    assert end in (0x20a,0x276,0x3b5)
    out=bytes(cpu.mem_read(cell,3));out_repeat=struct.unpack('<H',cpu.mem_read(0x30330,2))[0]
    cost=struct.unpack('<H',cpu.mem_read(0x47ff2,2))[0]
    opened=terrain==16 and repeat==0
    assert out==bytes((17 if opened else terrain,flags,0 if occupant is None else 1))
    assert redraw==([(1,2,3)] if opened else [])
    route=0 if end==0x276 else 1 if end==0x20a else 2
    assert route==(0 if not occupant else 1 if repeat==0 else 2)
    assert cost==(50 if opened else 0)
    assert out_repeat==(0 if route==2 else repeat)
    digest.update(out+struct.pack('<HHBB',out_repeat,cost,len(redraw),route));count+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=9,start=0x19e,endExclusive=0x20a,sliceSha256=hashlib.sha256(code[0x19e:0x20a]).hexdigest(),cases=count,resultsSha256=digest.hexdigest(),order='terrain 0..255, flags [0,6,255], repeat [0,1,65535], occupant [absent, first word 0,1,65535]',encoding='cell 3 bytes, repeat uint16 LE, extra cost uint16 LE, redraw byte, route byte: terrain=0 encounter=1 stopped=2',limitations=['Redraw call at 01d0 is skipped with its six argument bytes removed; arguments verified as (1,x,y).','Stops before terrain predicate or encounter routine; active occupant is defined only by its nonzero first word.','Episode one only; no full movement, time conversion, combat or Windows execution.'])
(root/'CastleOfTheWinds/evidence/ghidra/movement-entry-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
