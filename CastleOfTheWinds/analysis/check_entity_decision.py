"""Execute native per-action routing, stopping before action bodies.
Only the RNG result at 09ef is supplied; its argument and use are recorded.
"""
import hashlib,json,struct
from collections import Counter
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
route=None;random_calls=0;random_result=0
routines=(0x14b2,0x153c,0x1564,0x1590,0x17c6,0x1e62,0x1fd8)
def hook(cpu,address,size,user):
 global route,random_calls
 offset=address-0x10000
 if offset==0x9ef:
  sp=cpu.reg_read(UC_X86_REG_SP);assert struct.unpack('<H',cpu.mem_read(0x40000+sp,2))[0]==2
  cpu.reg_write(UC_X86_REG_AX,random_result);cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,0x9f4);random_calls+=1
 elif offset in routines or offset in (0xa52,0xa7b):
  route=0x1140 if offset==0xa52 else 0 if offset==0xa7b else offset;cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,hook)
word(0x47ff4,3);word(0x47ff6,2)
digest=hashlib.sha256();count=0;counts=Counter()
for flags10 in range(256):
 for flags11 in (0,4):
  for distance in (0,1,2):
   for visible in (0,1):
    for capable in (0,1):
     for remembered in (0,255):
      for marker in (0,255):
       for cell_flag in (0,32):
        for random_result in (0,1):
         cpu.mem_write(0x3500a,bytes((flags10,flags11)));cpu.mem_write(0x35018,bytes((remembered,)));cpu.mem_write(0x35015,bytes((marker,)))
         cpu.mem_write(0x30ce3+(3*64+2)*3,bytes((cell_flag,)));word(0x47ffa,visible);word(0x47ffc,capable)
         cpu.mem_write(0x3500e,struct.pack('<I',65535));cpu.mem_write(0x33cfa,struct.pack('<I',0x12345678))
         cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);cpu.reg_write(UC_X86_REG_SI,0x5000);cpu.reg_write(UC_X86_REG_DI,distance)
         route=None;random_calls=0;cpu.emu_start(0x109ab,0x1ffff,count=150)
         assert route is not None and random_calls<=1
         out_flags=cpu.mem_read(0x3500b,1)[0];clock=struct.unpack('<I',cpu.mem_read(0x3500e,4))[0]
         assert out_flags==(flags11&~4 if route==0x1140 else flags11)
         assert clock==(0x12345678 if route==0 else 65535)
         digest.update(struct.pack('<HBBI',route,out_flags,random_calls,clock));counts[f'{route:04x}']+=1;count+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=19,start=0x9ab,endExclusive=0xa7b,sliceSha256=hashlib.sha256(code[0x9ab:0xa7b]).hexdigest(),cases=count,resultsSha256=digest.hexdigest(),routes=counts,encoding='chosen routine offset uint16 LE (0=inline wait), flags11 byte, RNG calls byte, entity clock uint32 LE',order='flags10 0..255; flags11 [0,4]; distance [0,1,2]; visible [0,1]; capable [0,1]; remembered byte [0,255]; marker byte [0,255]; cell flag [0,32]; RNG result [0,1]',limitations=['Starts after activation, visibility, distance and scheduling checks; inputs supplied directly.','RNG call 09ef supplied with result 0/1 after verifying argument 2; RNG algorithm not executed.','Stops at chosen action body or scaler call; movement, attacks and clock increments in those routines not executed.','Only inline wait clock synchronization and delay flag clearing execute here; episode one only.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-decision-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
