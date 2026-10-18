"""Original1050:0494 ordinary higher-level explicit-entry call ordering; memory/storage/story helpers are logged shims."""
import hashlib,json,struct,sys
companion_mode="--companion" in sys.argv
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes();assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0];p,z=struct.unpack_from('<HH',source,table+10*8);code=source[p<<shift:(p<<shift)+z]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
# site:(requestkind,argumentbytes,instructionsize,precedingPUSHCS)
sites={0x4ab:(0,0,3,True),0x4b5:(1,0,5,False),0x4be:(2,0,5,False),0x4c4:(3,0,3,True),0x4c8:(4,0,3,True),0x4cb:(5,0,5,False),0x4d6:(6,0,5,False),0x58a:(7,0,5,False),0x599:(8,0,5,False),0x5ad:(9,2,3,True),0x5f8:(10,4,5,False),0x608:(11,6,3,True),0x652:(12,2,5,False)}
events=[];returns=[];case_index=0
def hook(cpu,address,size,user):
 site=address-0x10000
 if companion_mode and site==0x60b and cpu.reg_read(UC_X86_REG_SI)!=0:
  bp=cpu.reg_read(UC_X86_REG_BP);x,y=struct.unpack('<HH',cpu.mem_read(0x30000+bp-10,4));events.append((13,x,y,cpu.reg_read(UC_X86_REG_SI)));cpu.reg_write(UC_X86_REG_IP,0x64e)
 elif site in (0x507,0x51e):
  sp=cpu.reg_read(UC_X86_REG_SP);cpu.reg_write(UC_X86_REG_SP,sp+10);cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site in sites:
  kind,n,ins,near=sites[site];sp=cpu.reg_read(UC_X86_REG_SP);offset=sp+2 if near else sp
  args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(0x30000+offset,n)) if n else ()
  a=b=value=0
  if kind in (9,12):a=args[0]
  elif kind==10:a,b=args
  elif kind==11:value=args[0]+args[1]*65536;a=args[2]
  events.append((kind,a,b,value))
  if companion_mode and kind==11:
   for i in range(6):cpu.mem_write(0x30000+0x3d86+a*36+12+i*4,bytes([199,198]))
  if kind==9:
   for entry_index in range(6):
    height,width=cpu.mem_read(0x30000+0x3d86+a*36+10,2)
    cpu.mem_write(0x30000+0x3d86+a*36+12+entry_index*4,bytes([(case_index*7+entry_index)%height,(case_index*11+entry_index)%width]))
  result=returns[{1:0,7:1,8:2}[kind]] if kind in (1,7,8) else 0
  cpu.reg_write(UC_X86_REG_AX,result&65535);cpu.reg_write(UC_X86_REG_DX,result>>16)
  if kind==4:
   # Execute actual1af4 instead of skipping its body.
   return
  cpu.reg_write(UC_X86_REG_SP,offset+n);cpu.reg_write(UC_X86_REG_IP,site+ins)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
ranges=[(0x90,8),(0x480,8),(0xce2,0x3000),(0x3d86,0x318),(0x4962,0x1fe),(0x4eb0,8)]
digest=hashlib.sha256()
for test in range(4096):
 data=bytearray([test&255])*65536;data[0x3d86:0x3d86+0x318]=code[0x63:0x63+0x318]
 case_index=test;active=rand(2);disk=rand(2);level=3+rand(19);entry=rand(6);values=[0,1,2,65535,65536,4294967295];returns=[rand(2),values[rand(6)],values[rand(6)]]
 companion=0 if not companion_mode or test%3==0 else 0x6000+rand(4096)*2
 data[0x4eb6]=active;struct.pack_into('<H',data,0x4c6e,disk);struct.pack_into('<H',data,0x486,0 if struct.unpack_from('<H',data,0x3d86+level*36)[0]==2 else test%3)
 cpu.mem_write(0x30000,bytes(data));cpu.mem_write(0x3f806,struct.pack('<3H',companion,entry,level))
 for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000)]:cpu.reg_write(reg,value)
 events.clear();cpu.emu_start(0x104a3,0x10657,count=30000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x657 and cpu.reg_read(UC_X86_REG_SP)==0xf000
 for offset,length in ranges:digest.update(cpu.mem_read(0x30000+offset,length))
 digest.update(bytes((len(events),)))
 for event in events:digest.update(struct.pack('<BHHI',*event))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,resultsSha256=digest.hexdigest(),sourceRangeSha256=hashlib.sha256(code[0x494:0x694]).hexdigest(),limits=['Actual0494 ordinary level3..21 control flow and1af4 clearing execute; explicitentry0..5 and accompanyingentity0; type2 regeneration flag0; other level types retain an ignored regeneration flag.','Native storage/free/constructor/graphics/position/story boundaries are logged/skipped with synthetic returns, including32-bit saved clocks; construction updates generated entry coordinates.','Not a save-format, real map restoration, story processing or end-to-end transition oracle.'])
if companion_mode:result['limits']=['Actual0494 loader ordering including accompanyingactor branch; placement body is logged and skipped, independently covered by stair-arrival fixture.','Story callback changes entry metadata after positioning, verifying the accompanying actor retains the original entry coordinates. Ordinary explicit connections; no regeneration or rendering.']
(root/('CastleOfTheWinds/evidence/ghidra/episode-1-opening-transitions/companion-loader-order.json' if companion_mode else 'CastleOfTheWinds/evidence/ghidra/episode-1-opening-transitions/dungeon-loader-order.json')).write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
