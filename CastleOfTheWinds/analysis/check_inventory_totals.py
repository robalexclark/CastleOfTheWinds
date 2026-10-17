"""Original nested-container total propagation; no game calls are shimmed."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0];sector,size=struct.unpack_from('<HH',source,table+13*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256()
for test in range(4096):
 count=1+rand()%6;add=rand()%3;first=rand();second=rand();player=rand()%(count+1)
 for i in range(count):
  flags=(rand()>>8)&255;a=rand();b=rand();record=0x6200+i*0x40
  cpu.mem_write(0x36000+i*2,struct.pack('<H',record));cpu.mem_write(0x30000+record+9,struct.pack('<BHII',flags,0x6000+(i+1)*2 if i+1<count else 0,a,b))
 cpu.mem_write(0x34dea,struct.pack('<H',0x6000+player*2 if player<count else 0));cpu.mem_write(0x3f806,struct.pack('<HHIIH',0x6100,add,first,second,0x6000));cpu.mem_write(0x36100,b'\xef\xbe')
 cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000)
 cpu.emu_start(0x10459,0x104c7,count=1000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x4c7 and cpu.reg_read(UC_X86_REG_SP)==0xf000
 for i in range(count):hash.update(cpu.mem_read(0x3620c+i*0x40,8))
 hash.update(cpu.mem_read(0x36100,2))
result=dict(cases=4096,sourceSha256=hashlib.sha256(source).hexdigest(),codeSha256=hashlib.sha256(code[0x459:0x4c7]).hexdigest(),resultsSha256=hash.hexdigest(),encoding='LCG seed 0x12345678, next=1664525*state+1013904223 mod32; count=1+next%6,add=next%3,first=next,second=next,player=next%(count+1); each node flags=(next>>8)&255,total0c=next,total10=next; output node totals0c/10 uint32 LE then final flag uint16',limitations=['Synthetic valid acyclic handle chain; handler body executes without shims. Flag is overwritten per node, so only final node identity survives. Does not compute per-item contributions or exercise item transfer/heap behavior.'])
(root/'CastleOfTheWinds/evidence/ghidra/inventory-totals-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
