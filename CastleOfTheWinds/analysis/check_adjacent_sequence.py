"""Trace adjacent-action entry selection with action effects skipped.
Mouse capture is disabled; original byte cycling and repeat clearing execute.
"""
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
trace=[]
def hook(cpu,address,size,user):
 if address==0x1202e:
  sp=cpu.reg_read(UC_X86_REG_SP);cs,last,entry,entity=struct.unpack('<HHHH',cpu.mem_read(0x40000+sp,8));assert cs==0x1000 and entity==0x5000
  index=cpu.mem_read(0x35013,1)[0];assert entry==0x5022+index*4 and last in (0,1)
  trace.append((index,last));cpu.reg_write(UC_X86_REG_SP,sp+8);cpu.reg_write(UC_X86_REG_IP,0x2031)
cpu.hook_add(UC_HOOK_CODE,hook)
cpu.mem_write(0x48006,struct.pack('<H',0x5000));cpu.mem_write(0x30098,b'\0\0')
digest=hashlib.sha256();cases=0;actions=0
for entries in (0,1,2,3,255):
 for start in (0,1,254,255):
  for count in range(256):
   cpu.mem_write(0x35012,bytes((entries,start,count)));cpu.mem_write(0x30330,b'\xff\xff');cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000)
   trace.clear();cpu.emu_start(0x11fe7,0x12038,count=10000)
   assert cpu.reg_read(UC_X86_REG_IP)==0x2038 and cpu.reg_read(UC_X86_REG_SP)==0x7000
   index=cpu.mem_read(0x35013,1)[0];repeat=struct.unpack('<H',cpu.mem_read(0x30330,2))[0]
   assert len(trace)==count and repeat==0 and all(last==int(i==count-1) for i,(_,last) in enumerate(trace))
   digest.update(struct.pack('<BHH',index,repeat,len(trace)))
   for action in trace:digest.update(bytes(action))
   cases+=1;actions+=len(trace)
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=19,start=0x1fe7,endExclusive=0x2038,sliceSha256=hashlib.sha256(code[0x1fe7:0x2038]).hexdigest(),cases=cases,actions=actions,resultsSha256=digest.hexdigest(),order='entry count [0,1,2,3,255]; initial index [0,1,254,255]; action count 0..255',encoding='final index byte, repeat uint16 LE, action count uint16 LE; each action index,last bytes',limitations=['Action call at 202e skipped after checking CS, entity pointer and computed entry address.','Action side effects may change state in a full game; this fixture uses no-op action effects.','Mouse capture disabled; cleanup not tested.','Only sequence, repeat clearing and last-action marker; no hit/damage or scheduler equivalence.'])
(root/'CastleOfTheWinds/evidence/ghidra/adjacent-sequence-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
