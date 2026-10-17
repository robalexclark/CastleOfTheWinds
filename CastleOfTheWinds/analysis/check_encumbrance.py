"""Execute inventory load arithmetic with original multiply/divide helpers."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
original=segment(14);code=bytearray(original)
for site in (0x1d4f,0x1d56):
 assert code[site]==0x9a;struct.pack_into('<H',code,site+3,0x2000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x20000,segment(3))
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
refresh=0
def hook(cpu,address,size,user):
 global refresh
 if address==0x11d65:
  sp=cpu.reg_read(UC_X86_REG_SP);assert bytes(cpu.mem_read(0x30000+sp,2))==b'\x02\x00';refresh+=1;cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,0x1d6a)
 if address==0x11d6a:cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256()
for test in range(8192):
 cap=rand() or 1;weight=rand();present=test%7!=0
 if test%8==0:weight=cap//2
 if test%8==1:weight=max(0,cap//2-1)
 if test%8==2:weight=cap
 cpu.mem_write(0x34dea,struct.pack('<H',0x6000 if present else 0));cpu.mem_write(0x36000,struct.pack('<H',0x6100));cpu.mem_write(0x3610c,struct.pack('<I',weight));cpu.mem_write(0x36114,struct.pack('<I',cap));cpu.mem_write(0x34d18,b'\xef\xbe')
 cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);refresh=0
 cpu.emu_start(0x11ce4,0x11d73,count=2000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x1d6a and refresh==int(present)
 hash.update(cpu.mem_read(0x34d18,2)+bytes((refresh,)))
result=dict(cases=8192,resultsSha256=hash.hexdigest(),sourceSha256=hashlib.sha256(source).hexdigest(),ranges=[dict(segment=n,start=a,endExclusive=b,sha256=hashlib.sha256(segment(n)[a:b]).hexdigest()) for n,a,b in [(14,0x1ce4,0x1d73),(3,0xb0a,0xb3c),(3,0xbb8,0xc17)]],encoding='8192 cases; LCG 0x12345678 generates capacity then weight; zero capacity replaced by 1; weight overrides by test mod8: 0 half,1 half-minus-one clamped,2 capacity; inventory absent if test mod7=0; result uint16 LE plus refresh byte',limitations=['Synthetic inventory record; status refresh 2 logged not rendered. Original arithmetic helpers execute through two memory-only far-call segment relocations. Zero capacity is excluded because native division faults. No inventory weight summation is performed by this routine.'])
(root/'CastleOfTheWinds/evidence/ghidra/encumbrance-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
