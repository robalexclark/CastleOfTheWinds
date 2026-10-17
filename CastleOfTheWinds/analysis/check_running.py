"""Execute original episode-one running gates and stop-interest helper.
No API shims: two internal far calls are relocated only in emulator memory.
Starts after the terrain predicate has succeeded; stops before position commit.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2]
source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8)
 return source[sector<<shift:(sector<<shift)+(size or 65536)]
original=segment(9);graphics=segment(21);code=bytearray(original);patches=[]
for site in (0x28b,0x3eb):
 assert code[site:site+3]==bytes.fromhex('9a1022')
 before=bytes(code[site:site+5]).hex();struct.pack_into('<H',code,site+3,0x5000)
 patches.append(dict(offset=site,originalBytes=before,emulatedBytes=bytes(code[site:site+5]).hex()))
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x50000,graphics)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
def word(address,value):cpu.mem_write(address,struct.pack('<H',value))
def hook(cpu,address,size,user):
 if address in (0x102e2,0x103b5):cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,hook)
cpu.mem_write(0x34d1c,bytes((3,2)))
origin=0x30000+0xce2+(3*64+2)*3;dest=0x35000
word(0x34962,0x6000);word(0x36000,0x7000)
digest=hashlib.sha256();count=0
for terrain in range(132):
 category=graphics[0x10f+terrain*4]
 for flags in (0,0x10,0x20,0x30,255):
  for origin_flags in (0,0x20):
   for repeat in (0,1,65535):
    for mode in (0,7):
     for option in (0,1):
      for obj in (None,0,1,65535):
       cpu.mem_write(dest,bytes((terrain,flags,0 if obj is None else 1)));cpu.mem_write(origin+1,bytes((origin_flags,)))
       word(0x37002,obj or 0);word(0x30330,repeat);word(0x30332,mode);word(0x300b2,option)
       cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0xf000);cpu.reg_write(UC_X86_REG_SI,0x5000)
       cpu.emu_start(0x1027f,0x1ffff,count=250)
       end=cpu.reg_read(UC_X86_REG_IP);assert end in (0x2e2,0x3b5), (hex(end),hex(cpu.reg_read(UC_X86_REG_CS)),terrain,flags,origin_flags,repeat,mode,option,obj)
       assert cpu.reg_read(UC_X86_REG_SP)==0xf000
       early=repeat!=0 and ((category==11 and not flags&0x10) or (mode==0 and flags&0x20 and not origin_flags&0x20))
       interest=(not(terrain in (34,61) and flags&0x10) and category!=0) or bool(obj) or (not flags&0x20 and bool(origin_flags&0x20))
       out_repeat=struct.unpack('<H',cpu.mem_read(0x30330,2))[0]
       assert (end==0x3b5)==bool(early)
       assert out_repeat==(0 if early or (repeat!=0 and option!=0 and interest) else repeat)
       digest.update(struct.pack('<BH',int(end==0x2e2),out_repeat));count+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),ranges=[dict(segment=n,start=a,endExclusive=b,sha256=hashlib.sha256(segment(n)[a:b]).hexdigest()) for n,a,b in [(9,0x27f,0x2e2),(9,0x3c2,0x444),(21,0x2210,0x2235)]],categorySha256=hashlib.sha256(bytes(graphics[0x10f+i*4] for i in range(132))).hexdigest(),memoryOnlyRelocations=patches,cases=count,resultsSha256=digest.hexdigest(),order='terrain 0..131; flags [0,16,32,48,255]; origin flags [0,32]; repeat [0,1,65535]; raw mode [0,7]; option [0,1]; object second word [absent,0,1,65535]',encoding='commit allowed byte; repeat uint16 LE',limitations=['Terrain predicate already succeeded; no position commit or time processing executed.','Raw mode and option names/meanings remain unresolved; object second word is not assigned a gameplay type.','Episode one only, bounded terrain range; no Windows execution or gameplay-equivalence claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/running-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
