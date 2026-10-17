"""Trace native fixed-level connection selection before the level-loader boundary.
No destination level construction or campaign execution is claimed.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
events=segment(18);levels=segment(11);patched=bytearray(events)
assert patched[0x1887:0x188a]==bytes.fromhex('9a7a09');struct.pack_into('<H',patched,0x188a,0x2000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(patched));cpu.mem_write(0x20000,levels)
cpu.mem_write(0x33d86,levels[0x63:0x63+8*36]);cpu.mem_write(0x34962,struct.pack('<H',0x6000));calls=[]
def hook(cpu,address,size,user):
 site=address-0x10000
 if site==0x18bf:
  sp=cpu.reg_read(UC_X86_REG_SP);assert struct.unpack('<H',cpu.mem_read(0x30000+sp,2))[0]==0x6000;cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site==0x18cb:
  sp=cpu.reg_read(UC_X86_REG_SP);args=struct.unpack('<3H',cpu.mem_read(0x30000+sp,6));calls.append(list(args));cpu.reg_write(UC_X86_REG_SP,sp+6);cpu.reg_write(UC_X86_REG_IP,site+5)
cpu.hook_add(UC_HOOK_CODE,hook)
traces=[]
for level,link in [(0,2),(1,0),(1,1),(1,2),(1,3),(2,0),(2,2)]:
 record=levels[0x63+level*36:0x63+(level+1)*36];y,x,target,entry=record[12+link*4:16+link*4]
 cpu.mem_write(0x30096,struct.pack('<H',level));cpu.mem_write(0x34d1c,bytes((y,x)))
 cell=0xce2+(y*64+x)*3;cpu.mem_write(0x30000+cell,bytes((109,7,1)));cpu.mem_write(0x3f7f0,struct.pack('<H',cell))
 for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000)]:cpu.reg_write(reg,value)
 calls.clear();cpu.emu_start(0x1187d,0x118d5,count=500)
 assert cpu.reg_read(UC_X86_REG_IP)==0x18d5 and cpu.reg_read(UC_X86_REG_SP)==0xf000
 assert calls==[[0,entry,target]]
 traces.append(dict(level=level,link=link,x=x,y=y,nativeLoaderArgs=calls[0]))
fixed=[]
for level,seg,offset,count in [(0,25,0xb1,13),(1,27,0xb1,8)]:
 raw=segment(seg)
 for index in range(count):
  r=raw[offset+index*13:offset+(index+1)*13];fixed.append(dict(level=level,index=index+1,x=r[1],y=r[0],terrain=r[2],flags=r[3],objectHex=r[5:].hex(),event=r[10]>>2))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),nativeConnectionTraces=traces,fixedObjects=fixed,limits=['Native connection tail187d..18d5 and actual1050:097a lookup execute.','One memory-only far-call relocation; unlock and destination1050:0494 are logged/skipped.','Fixture cell uses a resolved object index; dispatcher event7 selection and destination construction are outside this oracle.','No combat, story completion, return persistence or original Windows runtime verification.'])
(root/'CastleOfTheWinds/evidence/ghidra/episode-1-opening-transitions/connections.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(traces,indent=2))
