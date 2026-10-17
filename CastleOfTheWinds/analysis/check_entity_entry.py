"""Execute entity-entry predicate and its original trait/terrain helpers.
One far call is relocated in memory; species-zero trait data is a supplied input.
"""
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
original=segment(19);graphics=segment(21);code=bytearray(original)
assert code[0x1bd7]==0x9a;before=bytes(code[0x1bd7:0x1bdc]).hex();struct.pack_into('<H',code,0x1bda,0x5000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x50000,graphics)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
def word(a,v):cpu.mem_write(a,struct.pack('<H',v&65535))
word(0x30480,8);word(0x30482,8);cpu.mem_write(0x34d1c,b'\0\0');cpu.mem_write(0x35016,bytes((1,1)))
word(0x34962,0x6000);word(0x36000,0x7000)
traits=[sum(bit for j,bit in enumerate((2,4,32,64)) if mask&(1<<j)) for mask in range(16)]
digest=hashlib.sha256();count=0
for terrain in range(132):
 for trait in traits:
  for mode in (0,1,2,3):
   for origin in (0,1):
    for occupant in (None,0,65535):
     word(0x100c9,trait);cpu.mem_write(0x30ce2+(3*64+2)*3,bytes((terrain,0,0 if occupant is None else 1)))
     cpu.mem_write(0x30ce2+(1*64+1)*3,bytes((origin,)));word(0x37000,occupant or 0)
     cpu.mem_write(0x48006,struct.pack('<HHHH',mode,2,3,0x5000));cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000)
     cpu.emu_start(0x11b29,0x11c40,count=300);assert cpu.reg_read(UC_X86_REG_IP)==0x1c40 and cpu.reg_read(UC_X86_REG_SP)==0x7000
     result=cpu.reg_read(UC_X86_REG_AX);assert result in (0,1)
     special=terrain in (0,9) or 38<=terrain<=41 or 65<=terrain<=68 or 93<=terrain<=96
     allowed=(terrain==16 and trait&6) or (terrain==25 and trait&64) or (special and trait&32 and (origin==0 or mode in (0,1))) or bool(graphics[0x10e+terrain*4]&128)
     assert result==bool(not occupant and allowed),(terrain,trait,mode,origin,occupant,result)
     digest.update(bytes((result,)));count+=1
# Native predicate rejects adjacent outer bounds and the player's cell before reading terrain.
for x,y in ((-1,3),(8,3),(2,-1),(2,8),(0,0)):
 cpu.mem_write(0x48006,struct.pack('<HHHH',0,x&65535,y&65535,0x5000));cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000)
 cpu.emu_start(0x11b29,0x11c40,count=100);assert cpu.reg_read(UC_X86_REG_IP)==0x1c40 and cpu.reg_read(UC_X86_REG_AX)==0
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=count,resultsSha256=digest.hexdigest(),ranges=[dict(segment=n,start=a,endExclusive=b,sha256=hashlib.sha256(segment(n)[a:b]).hexdigest()) for n,a,b in [(19,0x1b29,0x1c40),(19,0x2c0c,0x2c48),(21,0x228a,0x22b3)]],definitionSha256=hashlib.sha256(bytes(graphics[0x10e+i*4] for i in range(132))).hexdigest(),memoryOnlyRelocation=dict(offset=0x1bd7,originalBytes=before,emulatedBytes=bytes(code[0x1bd7:0x1bdc]).hex()),suppliedData='species-zero CS word 00c9 set to each combination of bits 2,4,32,64; entity type byte zero',order='terrain 0..131; 16 trait combinations (bit order 2,4,32,64); mode [0,1,2,3]; origin terrain [0,1]; occupant [absent,0,65535]',encoding='boolean byte',boundaryCases=5,limitations=['Original predicate and helpers executed; no movement commit, door change or attacks.','Trait data is synthesized, not a claim about actual species assignments.','Valid adjacent bounds and bounded terrain range only; episode one only.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-entry-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
