"""Original14ce line traversal plus actual15e6/2260 terrain opacity; logs queried cells."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0];sector,size=struct.unpack_from('<HH',source,table+20*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
clear=next(i for i in range(256) if not code[0x10e+i*4]&64);opaque=next(i for i in range(256) if code[0x10e+i*4]&64)
queries=[]
def hook(cpu,address,size,user):
 if address==0x115e6:
  sp=cpu.reg_read(UC_X86_REG_SP);queries.append(struct.unpack('<HH',cpu.mem_read(0x40000+sp+4,4)))
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(seed*1664525+1013904223)&0xffffffff;return (seed>>8)%n
traces=[];digest=hashlib.sha256();visible=0;total_queries=0
for i in range(4096):
 a=(rand(64),rand(64));b=(rand(64),rand(64));raw=bytearray(64*64*3)
 for y in range(64):
  for x in range(64):
   tile=clear if i%4==0 else opaque if i%4==1 else (x*17+y*31+i)%256 if i%4==2 else opaque if (x*17+y*31+i)%29==0 else clear
   raw[(y*64+x)*3]=tile
 cpu.mem_write(0x30ce2,bytes(raw));cpu.mem_write(0x48006,struct.pack('<4H',*a,*b));cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0xf000)
 queries=[];cpu.emu_start(0x114dd,0x115d9,count=10000);assert cpu.reg_read(UC_X86_REG_IP)==0x15d9
 result=cpu.reg_read(UC_X86_REG_AX);visible+=result;total_queries+=len(queries);digest.update(struct.pack('<BH',result,len(queries)))
 traces.append(dict(a=a,b=b,visible=result,queries=queries))
 for x,y in queries:digest.update(bytes((x,y)))
(root/'CastleOfTheWinds/evidence/ghidra/line-of-sight-traces-episode-1.json').write_text(json.dumps(traces,separators=(',',':'))+'\n')
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,clear=clear,opaque=opaque,visible=visible,queriedCells=total_queries,resultsSha256=digest.hexdigest(),limits=['Original14ce traversal and15e6/2260 opacity helpers, all256 original terrain definitions. No shims or predicate substitutions.','Valid coordinates0..63; endpoint cells excluded exactly as native. No scene rendering or whole AI turn claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/line-of-sight-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
