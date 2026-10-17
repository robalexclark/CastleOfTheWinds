"""Original1c7a/1d44 immunity/resistance for every valid species and attack type."""
import struct,hashlib,json
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(number):
 sector,size=struct.unpack_from('<HH',source,table+(number-1)*8);return source[sector<<shift:(sector<<shift)+(size or 65536)]
code=segment(19);templates=segment(20);species=[s for s in range(77) if struct.unpack_from('<H',templates,0xa96+s*2)[0]]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
def call(entry,args):
 for reg,value in ((UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000),(UC_X86_REG_SP,0x8000),(UC_X86_REG_BP,0)):cpu.reg_write(reg,value)
 cpu.mem_write(0x48000,struct.pack('<'+'H'*(2+len(args)),0,0x6000,*args));cpu.emu_start(0x10000+entry,0x60000,count=2000)
 assert cpu.reg_read(UC_X86_REG_CS)==0x6000;return cpu.reg_read(UC_X86_REG_AX)
digest=hashlib.sha256();count=0;immune_count=0;reduced=0
for s in species:
 cpu.mem_write(0x35001,bytes((s,)))
 for attack in range(37):
  immune=call(0x1c7a,[attack,0x5000]);assert immune in (0,1)
  for damage in (0,1,3,100,32768,65535):
   cpu.mem_write(0x35100,struct.pack('<H',damage));resisted=call(0x1d44,[0x5100,attack,0x5000]);assert resisted in (0,1)
   result=struct.unpack('<H',cpu.mem_read(0x35100,2))[0];digest.update(struct.pack('<BHB',immune,result,resisted));count+=1;immune_count+=immune;reduced+=resisted
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=count,immuneCases=immune_count,halvedCases=reduced,resultsSha256=digest.hexdigest(),limits=['Actual1c7a/1d44 and trait helpers, all51 valid species,37 source attack types and six raw16-bit damage values. No callbacks or shims.','No health application, message formatting, kills, experience or full bump-attack execution.'])
(root/'CastleOfTheWinds/evidence/ghidra/creature-damage-modifiers-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
