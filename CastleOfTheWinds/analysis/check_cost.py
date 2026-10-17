"""Run original raw-cost scalers and unsigned multiply/divide helpers, no API shims."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8)
 return source[sector<<shift:(sector<<shift)+(size or 65536)]
original=segment(12);runtime=segment(3);code=bytearray(original);patches=[]
for site in (0x10d7,0x10de,0x111c,0x1123):
 assert code[site]==0x9a
 before=bytes(code[site:site+5]).hex();struct.pack_into('<H',code,site+3,0x5000)
 patches.append(dict(offset=site,originalBytes=before,emulatedBytes=bytes(code[site:site+5]).hex()))
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x50000,runtime)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
digest=hashlib.sha256();count=0
costs=list(range(256))+[32767,65535,65536,0xffffffff]
for kind in (0,1):
 for cost in costs:
  for factor in (0,1,50,100,101,32767,65535):
   for divisor in ((1,50,100,65535) if kind==0 else (100,)):
    cpu.mem_write(0x34d14,struct.pack('<HHH',divisor,factor,factor));cpu.mem_write(0x48006,struct.pack('<I',cost))
    cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000)
    start,end=(0x10c5,0x10f1) if kind==0 else (0x1109,0x1136)
    cpu.emu_start(0x10000+start,0x10000+end,count=250)
    assert cpu.reg_read(UC_X86_REG_IP)==end and cpu.reg_read(UC_X86_REG_SP)==0x7000
    quotient=((cost*factor)&0xffffffff)//divisor
    result=cpu.reg_read(UC_X86_REG_AX)
    assert result==(1 if quotient==0 else quotient&0xffff),(kind,cost,factor,divisor,result,quotient)
    digest.update(struct.pack('<H',result));count+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=count,resultsSha256=digest.hexdigest(),ranges=[dict(segment=n,start=a,endExclusive=b,sha256=hashlib.sha256(segment(n)[a:b]).hexdigest()) for n,a,b in [(12,0x10c5,0x10f1),(12,0x1109,0x1136),(3,0xb0a,0xb3c),(3,0xbb8,0xc20)]],memoryOnlyRelocations=patches,order='kind [ratio,percent]; cost [0..255,32767,65535,65536,4294967295]; factor [0,1,50,100,101,32767,65535]; divisor [1,50,100,65535] for ratio, [100] for percent',encoding='result uint16 LE',limitations=['Episode-one raw arithmetic only; source state fields have not been assigned gameplay meanings.','Zero divisor excluded because original divides by zero; C# rejects it.','No time scheduler or entity effects executed.'])
(root/'CastleOfTheWinds/evidence/ghidra/cost-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
