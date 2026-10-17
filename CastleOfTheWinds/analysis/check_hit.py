"""Run original RNG and hit test with original arithmetic helpers, no API shims."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8)
 return source[sector<<shift:(sector<<shift)+(size or 65536)]
original=segment(19);rng_original=segment(12);runtime=segment(3);code=bytearray(original);rng=bytearray(rng_original);patches=[]
def redirect(buffer,source_segment,site,target_segment):
 assert buffer[site]==0x9a
 before=bytes(buffer[site:site+5]).hex();struct.pack_into('<H',buffer,site+3,target_segment)
 patches.append(dict(segment=source_segment,offset=site,originalBytes=before,emulatedBytes=bytes(buffer[site:site+5]).hex()))
redirect(rng,12,0x32f,0x6000)
for site in (0x2203,0x220a):redirect(code,19,site,0x6000)
redirect(code,19,0x2235,0x5000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x50000,bytes(rng));cpu.mem_write(0x60000,runtime)
for reg,value in [(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
def word(a,v):cpu.mem_write(a,struct.pack('<H',v&65535))
def state(v):cpu.mem_write(0x34eb2,struct.pack('<I',v))
def readstate():return struct.unpack('<I',cpu.mem_read(0x34eb2,4))[0]
def run(cs,start,end):
 cpu.reg_write(UC_X86_REG_CS,cs);cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000)
 cpu.emu_start(cs*16+start,cs*16+end,count=500)
 assert cpu.reg_read(UC_X86_REG_CS)==cs and cpu.reg_read(UC_X86_REG_IP)==end and cpu.reg_read(UC_X86_REG_SP)==0x7000
 return cpu.reg_read(UC_X86_REG_AX)
random_digest=hashlib.sha256();random_cases=0
for seed in (0,1,65535,65536,0x7fffffff,0x80000000,0xfffffffe,0xffffffff):
 for bound in range(65536):
  state(seed);word(0x48006,bound);value=run(0x5000,0x321,0x351);next_state=readstate()
  assert next_state==(seed*69069+1)&0xffffffff and value==((next_state>>16)*bound)>>16
  random_digest.update(struct.pack('<IH',next_state,value));random_cases+=1
hit_digest=hashlib.sha256();hit_cases=0;rng_calls=0
def hook(cpu,address,size,user):
 global rng_calls
 if address==0x50314:rng_calls+=1
cpu.hook_add(UC_HOOK_CODE,hook,begin=0x50314,end=0x50314)
word(0x48006,0x5000);word(0x48008,0x5100)
for flags in (0,15,16,255):
 for species in (0,1,10,50,32767,-1,-32768):
  for penalty in (-128,0,127):
   for defense in (-32768,0,100,32767):
    for level in (0,1,10,65535):
     for difficulty in (0,1,2,65535):
      for seed in (0,1,65535,65536,0x80000000,0xffffffff):
       cpu.mem_write(0x35002,bytes((flags,)));word(0x100bd,species);cpu.mem_write(0x34d28,bytes((penalty&255,)));word(0x34d0e,defense);word(0x34c60,level);word(0x300a4,difficulty);state(seed);rng_calls=0
       result=run(0x1000,0x21c2,0x2241);assert result in (0,1) and rng_calls==int(flags&240==0)
       hit_digest.update(struct.pack('<BBI',result,rng_calls,readstate()));hit_cases+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),random=dict(cases=random_cases,resultsSha256=random_digest.hexdigest(),order='seed [0,1,65535,65536,2147483647,2147483648,4294967294,4294967295]; bound 0..65535',encoding='next state uint32 LE, value uint16 LE'),hit=dict(cases=hit_cases,resultsSha256=hit_digest.hexdigest(),order='flags [0,15,16,255]; species word [0,1,10,50,32767,-1,-32768]; penalty [-128,0,127]; defense [-32768,0,100,32767]; level [0,1,10,65535]; difficulty [0,1,2,65535]; seed [0,1,65535,65536,2147483648,4294967295]',encoding='hit byte, RNG calls byte, final RNG state uint32 LE'),ranges=[dict(segment=n,start=a,endExclusive=b,sha256=hashlib.sha256(segment(n)[a:b]).hexdigest()) for n,a,b in [(12,0x321,0x351),(19,0x21c2,0x2241),(3,0xb0a,0xb3c),(3,0xbb8,0xc20)]],memoryOnlyRelocations=patches,limitations=['Original RNG, hit and arithmetic helpers execute without substituted results or APIs.','Species-zero CS word 00bd and raw player state supplied; does not establish species assignments or initial seed acquisition.','Only hit choice and RNG state, not damage, resistance, death effects or complete combat; episode one only.'])
(root/'CastleOfTheWinds/evidence/ghidra/hit-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
