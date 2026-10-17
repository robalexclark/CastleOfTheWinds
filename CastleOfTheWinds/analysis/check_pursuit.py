"""Run native pursuit candidate ordering with supplied entry decisions.
Stops before commit or failure cost scaling; does not mock successful movement.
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
trace=[];chosen=None;finished=False;mask=0
def signed(v):return ((v+32768)&65535)-32768
def hook(cpu,address,size,user):
 global chosen,finished
 offset=address-0x10000
 if offset==0x1b1a:
  sp=cpu.reg_read(UC_X86_REG_SP);ret,cs,mode,x,y,entity=struct.unpack('<HHHHHH',cpu.mem_read(0x40000+sp,12));assert mode==3 and entity==0x5000
  result=(mask>>len(trace))&1;trace.append((signed(x),signed(y)))
  cpu.reg_write(UC_X86_REG_SP,sp+12);cpu.reg_write(UC_X86_REG_IP,ret);cpu.reg_write(UC_X86_REG_CS,cs);cpu.reg_write(UC_X86_REG_AX,result)
 elif offset==0x18fe:
  sp=cpu.reg_read(UC_X86_REG_SP);_,_,x,y,entity=struct.unpack('<HHHHH',cpu.mem_read(0x40000+sp,10));assert entity==0x5000
  chosen=(signed(x),signed(y));finished=True;cpu.emu_stop()
 elif offset==0x17ad:finished=True;cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,hook)
digest=hashlib.sha256();count=0
for ox in (0,7,63):
 for oy in (0,7,63):
  for dx in (-2,0,2):
   for dy in (-2,0,2):
    for mask in range(128):
     cpu.mem_write(0x35016,bytes((oy,ox,12)));cpu.mem_write(0x48006,struct.pack('<HHHH',3,(ox+dx)&65535,(oy+dy)&65535,0x5000))
     cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000)
     trace.clear();chosen=None;finished=False;cpu.emu_start(0x115e3,0x1ffff,count=500);assert finished and len(trace)<=7
     remembered=cpu.mem_read(0x35018,1)[0];assert remembered==(255 if chosen is None else 12)
     digest.update(struct.pack('<BhhBB',int(chosen is not None),*(chosen or (0,0)),remembered,len(trace)))
     for x,y in trace:digest.update(struct.pack('<hh',x,y))
     count+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=19,start=0x15e3,endExclusive=0x17ad,sliceSha256=hashlib.sha256(code[0x15e3:0x17ad]).hexdigest(),cases=count,resultsSha256=digest.hexdigest(),order='origin x,y [0,7,63]; target delta x,y [-2,0,2]; response mask 0..127, bit n supplies nth entry check',encoding='commit byte, selected x,y int16 LE (zero if failed), remembered byte, candidate count byte; each candidate x,y int16 LE',limitations=['Entry predicate replies supplied; actual predicate independently checked in entity-entry oracle.','Stops before movement commit or failure cost scaler; only remembered-position reset executes on failure.','Episode one only; candidate ordering and fallback selection, not pathfinding or full AI.'])
(root/'CastleOfTheWinds/evidence/ghidra/pursuit-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
