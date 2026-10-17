"""Execute health subtraction and death-request branching, logging external effects."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+18*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000),(UC_X86_REG_BP,0x8000)]:cpu.reg_write(reg,value)
phase=0;refresh=0;formatted=0
def hook(cpu,address,size,user):
 global phase,refresh,formatted
 offset=address-0x10000
 if offset in (0x26ab,0x26c1,0x26cc):
  sp=cpu.reg_read(UC_X86_REG_SP);n={0x26ab:2,0x26c1:14,0x26cc:2}[offset];args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(0x40000+sp,n))
  if offset==0x26ab:assert args==(4,);phase+=1
  elif offset==0x26cc:assert args==(0,);refresh+=1
  else:assert args==(0,0,0,0,0x4567,0x3a,0x4d8e);formatted+=1
  cpu.reg_write(UC_X86_REG_SP,sp+n);cpu.reg_write(UC_X86_REG_IP,offset+5)
cpu.hook_add(UC_HOOK_CODE,hook)
cpu.mem_write(0x48006,struct.pack('<H',0x4567));digest=hashlib.sha256();cases=0
for health in range(-32768,32768):
 for damage in (0,1,50,32767,-1,-32768):
  cpu.mem_write(0x34cfc,struct.pack('<h',health));cpu.mem_write(0x48008,struct.pack('<h',damage));cpu.reg_write(UC_X86_REG_SP,0x7000);phase=0;refresh=0;formatted=0
  cpu.emu_start(0x12698,0x126d3,count=100)
  assert cpu.reg_read(UC_X86_REG_IP)==0x26d3 and cpu.reg_read(UC_X86_REG_SP)==0x7000
  remaining=struct.unpack('<h',cpu.mem_read(0x34cfc,2))[0];death=cpu.reg_read(UC_X86_REG_AX)
  assert death==phase==formatted==int(remaining<=0) and refresh==1
  digest.update(struct.pack('<hBBB',remaining,death,phase,refresh));cases+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=19,start=0x2698,endExclusive=0x26d3,sliceSha256=hashlib.sha256(code[0x2698:0x26d3]).hexdigest(),cases=cases,resultsSha256=digest.hexdigest(),order='signed health -32768..32767; signed damage [0,1,50,32767,-1,-32768]',encoding='remaining health int16 LE; death result, phase request count, refresh count bytes',limitations=['Calls 26ab/26c1/26cc logged and skipped with arguments checked; game-over transition, text formatting and display not executed.','Tests wrapped arithmetic, including states outside normal gameplay; not evidence those states are reachable.','Only damage application, not damage calculation, resistances or complete death handling; episode one only.'])
(root/'CastleOfTheWinds/evidence/ghidra/health-damage-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
