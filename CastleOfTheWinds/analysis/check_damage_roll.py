"""Execute ordinary damage dice/shift branch and native RNG, stopping before health application."""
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
original=segment(19);rng_original=segment(12);runtime=segment(3);code=bytearray(original);rng=bytearray(rng_original);patches=[]
for buffer,n,site,target in ((code,19,0x22c6,0x5000),(rng,12,0x32f,0x6000)):
 assert buffer[site]==0x9a
 before=bytes(buffer[site:site+5]).hex();struct.pack_into('<H',buffer,site+3,target);patches.append(dict(segment=n,offset=site,originalBytes=before,emulatedBytes=bytes(buffer[site:site+5]).hex()))
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x50000,bytes(rng));cpu.mem_write(0x60000,runtime)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
cpu.mem_write(0x48006,struct.pack('<HH',0x5200,0x5000));digest=hashlib.sha256();cases=0
for count in (0,1,2,8,127):
 for sides in range(16):
  for resistance in (-32768,-33,-32,-31,-16,-1,0,1,15,16,31,32,32767):
   for mapped in (0,1):
    for seed in (0,65535,0xffffffff):
     cpu.mem_write(0x35000,bytes((count*2,0,0,sides*16)));cpu.mem_write(0x10073,struct.pack('<H',0 if mapped else 65535));cpu.mem_write(0x34918,struct.pack('<h',resistance));cpu.mem_write(0x35200,b'\0\0');cpu.mem_write(0x34eb2,struct.pack('<I',seed))
     cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);cpu.reg_write(UC_X86_REG_SI,0x5000)
     cpu.emu_start(0x12297,0x1231d,count=15000)
     assert cpu.reg_read(UC_X86_REG_IP)==0x231d and cpu.reg_read(UC_X86_REG_SP)==0x7000
     amount=cpu.reg_read(UC_X86_REG_SI);message=struct.unpack('<H',cpu.mem_read(0x35200,2))[0];state=struct.unpack('<I',cpu.mem_read(0x34eb2,4))[0]
     digest.update(struct.pack('<HHI',amount,message,state));cases+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=cases,resultsSha256=digest.hexdigest(),ranges=[dict(segment=n,start=a,endExclusive=b,sha256=hashlib.sha256(segment(n)[a:b]).hexdigest()) for n,a,b in [(19,0x2297,0x231d),(12,0x314,0x35b),(3,0xb0a,0xb3c)]],memoryOnlyRelocations=patches,order='dice count [0,1,2,8,127]; sides 0..15; resistance [-32768,-33,-32,-31,-16,-1,0,1,15,16,31,32,32767]; mapped [0,1]; seed [0,65535,4294967295]',encoding='amount uint16 LE, message uint16 LE (0=none), final random state uint32 LE',limitations=['Starts after attack classification/immunity checks, which are not tested here.','Attack mapping CS:0073 supplied as absent or index zero; does not establish real attack/resistance assignments.','Original RNG and multiplication execute without substituted rolls or API calls.','Stops before health application; no special attack effects or complete combat; episode one only.'])
(root/'CastleOfTheWinds/evidence/ghidra/damage-roll-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
