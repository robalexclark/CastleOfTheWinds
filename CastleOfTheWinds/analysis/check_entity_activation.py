"""Native0874 activation/visibility/remembered-position/due gate; stops before actions."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+18*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
def word(address,value):cpu.mem_write(address,struct.pack('<H',value))
due=False;random_calls=0;random_result=0
def hook(cpu,address,size,user):
 global due,random_calls
 offset=address-0x10000
 if offset==0x93d:
  sp=cpu.reg_read(UC_X86_REG_SP);assert struct.unpack('<H',cpu.mem_read(0x40000+sp,2))[0]==2
  cpu.reg_write(UC_X86_REG_AX,random_result);cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,0x942);random_calls+=1
 elif offset==0x953:
  # Capability classification is a separate routine; no action body executes here.
  cpu.reg_write(UC_X86_REG_AX,0);cpu.reg_write(UC_X86_REG_IP,0x958)
 elif offset in (0x986,0xaa3):due=offset==0x986;cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,hook)
cpu.mem_write(0x34d1c,bytes((10,11)));cpu.mem_write(0x33cfa,struct.pack('<I',0x12345678))
wakes=0;rolls=[0,0];digest=hashlib.sha256();ranges={str(s):code[0xbd+s*18+4] for s in (6,7,51)}
for i in range(8192):
 species=(6,7,51)[i%3];flags10=i&255;flags11=(i>>8)&3;distance=(i>>4)%20;visible=(i>>1)&1;player_flags=(i>>2)&4;random_result=(i>>12)&1
 raw=bytearray(38);raw[10:12]=bytes((flags10,flags11));raw[24:26]=bytes((255,170));struct.pack_into('<I',raw,14,0x12345677+i%3);cpu.mem_write(0x35000,bytes(raw))
 cpu.mem_write(0x30ce3+(10*64+11)*3,bytes((player_flags,)));word(0x47ffc,0xbd+species*18)
 cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);cpu.reg_write(UC_X86_REG_SI,0x5000);cpu.reg_write(UC_X86_REG_DI,distance);cpu.reg_write(UC_X86_REG_AX,visible)
 due=False;random_calls=0;cpu.emu_start(0x108e0,0x1ffff,count=150)
 if random_calls:rolls[random_result]+=1
 result=bytes(cpu.mem_read(0x35000,38));seen=struct.unpack('<H',cpu.mem_read(0x47ffa,2))[0]
 if not flags10&1 and result[10]&1:wakes+=1
 digest.update(bytes((result[10],seen,random_calls,result[24],result[25],due))+result[14:18])
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,wakes=wakes,randomResults=rolls,ranges=ranges,resultsSha256=digest.hexdigest(),limits=['Executes08e0 through activation, memory update and clock due gate. Distance and line-of-sight supplied, RNG result supplied after bound2 check.','Capability classification is bypassed separately; no AI action, attack or draw routine executes.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-activation-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
