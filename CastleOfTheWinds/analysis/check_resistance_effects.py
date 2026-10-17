"""Execute resistance updates and selected effect-dispatch branches.
Only formatter/display/invalidation calls are logged and skipped.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+16*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
notice=[0,0,0,0,0,0];buffer=0;invalidated=0
def hook(cpu,address,size,user):
 global notice,buffer,invalidated
 offset=address-0x10000
 if offset in (0x150a,0x1516,0x1565,0x10ef):
  sp=cpu.reg_read(UC_X86_REG_SP);n={0x150a:14,0x1516:4,0x1565:4,0x10ef:8}[offset];args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(0x40000+sp,n))
  if offset==0x150a:
   assert args[:2]==(0,0) and args[5]==0x6a;notice=[1,args[2],args[3],args[4],0,0];buffer=args[6]
  elif offset==0x1516:
   assert notice[0]==1 and args[1]==buffer;notice[5]=args[0]
  elif offset==0x1565:notice=[2,0,0,0,args[1],args[0]]
  else:assert args==(0,0,0,0x1234);invalidated+=1
  cpu.reg_write(UC_X86_REG_SP,sp+n);cpu.reg_write(UC_X86_REG_IP,offset+5)
cpu.hook_add(UC_HOOK_CODE,hook)
def run(start,end):
 global notice,invalidated
 notice=[0]*6;invalidated=0;cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000)
 cpu.emu_start(0x10000+start,0x10000+end,count=500)
 assert cpu.reg_read(UC_X86_REG_IP)==end and cpu.reg_read(UC_X86_REG_SP)==0x7000
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
edges=(-32768,-32767,-1,0,1,2,32766,32767);direct=hashlib.sha256();direct_cases=0
for index in range(22):
 for current in edges:
  for delta in edges:
   for mode in (0,1):
    cpu.mem_write(0x34918,struct.pack('<22h',*([current]*22)));cpu.mem_write(0x48006,struct.pack('<HhH',mode,delta,index));run(0x147a,0x1576)
    value=struct.unpack('<h',cpu.mem_read(0x34918+index*2,2))[0]
    direct.update(struct.pack('<hB5H',value,*notice));direct_cases+=1
# Selected dispatcher types: mapped resistance indices plus a forced clear of index 14.
types=list(range(35,46))+[61,62,63,70,71,72,73,101];dispatch=hashlib.sha256();dispatch_cases=0
cpu.mem_write(0x34eae,struct.pack('<H',0x1234))
for kind in types:
 for current in edges:
  for parameter in (0,1,32767,32768,65535):
   for reverse in (0,1,65535):
    for mode in (0,1):
     cpu.mem_write(0x34918,struct.pack('<22h',*([current]*22)));cpu.mem_write(0x48006,struct.pack('<6H',mode,reverse,0x1357,0x2468,parameter,kind));run(0x71a,0x10f4)
     assert invalidated==int(kind==73)
     dispatch.update(bytes(cpu.mem_read(0x34918,44))+struct.pack('<B5HB',*notice,invalidated));dispatch_cases+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=17,messageTable=list(struct.unpack_from('<15H',code,0x1581)),messageTableSha256=hashlib.sha256(code[0x1581:0x159f]).hexdigest(),direct=dict(cases=direct_cases,resultsSha256=direct.hexdigest(),order='index 0..21; current/delta [-32768,-32767,-1,0,1,2,32766,32767]; message mode [0,1]',encoding='new value int16 LE; notice kind byte 0=none 1=formatted 2=simple; subject,state,change,simple ID,mode uint16 LE'),dispatch=dict(cases=dispatch_cases,resultsSha256=dispatch.hexdigest(),order='types 35..45,61,62,63,70,71,72,73,101; current edges as direct; parameter [0,1,32767,32768,65535]; reverse [0,1,65535]; message mode [0,1]',encoding='22 resulting signed words LE; notice as direct; invalidation byte'),ranges=[dict(start=a,endExclusive=b,sha256=hashlib.sha256(code[a:b]).hexdigest()) for a,b in [(0x147a,0x1576),(0x71a,0x10f4)]],limitations=['Original helper and selected dispatcher branches execute without game-logic substitutions or patches.','Formatter, display and invalidation arguments logged; actual strings/Windows UI not rendered.','Effect indices retain raw names; no timed-expiry queue or full scheduler execution here.','Unsupported effect types, queue mutation and episode two remain unverified.'])
(root/'CastleOfTheWinds/evidence/ghidra/resistance-effects-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
