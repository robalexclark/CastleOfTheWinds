"""Native starter mana-debit/overdraw slice and Heal Minor Wounds arithmetic; effects/UI logged."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
original=segment(22);code=bytearray(original);rng=bytearray(segment(12));struct.pack_into('<H',code,0x13b,0x2000);struct.pack_into('<H',code,0x152,0x2000);struct.pack_into('<H',rng,0x332,0x3000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x20000,bytes(rng));cpu.mem_write(0x30000,segment(3))
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x4000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
reply=7;drain=refresh=prompt=0;accepted=True;mode='mana'
def hook(cpu,address,size,user):
 global drain,refresh,prompt,accepted
 site=address-0x10000
 if mode=='mana':
  if site==0x121:
   sp=cpu.reg_read(UC_X86_REG_SP);flags,title,text,window=struct.unpack('<4H',cpu.mem_read(0x40000+sp,8));assert (flags,title,text)==(4,0x3f4,0x3f5);prompt+=1
   cpu.reg_write(UC_X86_REG_AX,reply);cpu.reg_write(UC_X86_REG_SP,sp+8);cpu.reg_write(UC_X86_REG_IP,0x126)
  elif site==0x165:
   sp=cpu.reg_read(UC_X86_REG_SP);a=struct.unpack('<6H',cpu.mem_read(0x40000+sp,12));assert a[:4]==(0,1,4,0) and a[5]==6;drain=a[4];cpu.reg_write(UC_X86_REG_SP,sp+12);cpu.reg_write(UC_X86_REG_IP,0x16a)
  elif site==0x16e:
   sp=cpu.reg_read(UC_X86_REG_SP);assert struct.unpack('<H',cpu.mem_read(0x40000+sp,2))[0]==1;refresh+=1;cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,0x173)
  elif site==0x1d4:accepted=False;cpu.emu_stop()
 else:
  if site in (0xad7,0xb11,0xb1f,0xb27):
   sp=cpu.reg_read(UC_X86_REG_SP);count={0xad7:4,0xb11:14,0xb1f:4,0xb27:2}[site]
   if site==0xb27:assert struct.unpack('<H',cpu.mem_read(0x40000+sp,2))[0]==0;refresh+=1
   cpu.reg_write(UC_X86_REG_SP,sp+count);cpu.reg_write(UC_X86_REG_IP,site+5)
cpu.hook_add(UC_HOOK_CODE,hook);seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
manaHash=hashlib.sha256()
for i in range(8192):
 mana=rand()&65535;reply=7 if rand()%2 else 6;state=rand();choice=i%6
 if i%8<4:mana=(0,1,65535,65534)[i%8]
 cpu.mem_write(0x4063e+choice*12,b'\x01');cpu.mem_write(0x44d00,struct.pack('<H',mana));cpu.mem_write(0x44eb2,struct.pack('<I',state));cpu.mem_write(0x4f806,struct.pack('<H',choice));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);drain=refresh=prompt=0;accepted=True
 cpu.emu_start(0x100f3,0x10173,count=1000)
 assert cpu.reg_read(UC_X86_REG_IP) in (0x173,0x1d4) and cpu.reg_read(UC_X86_REG_SP)==0xf000
 manaHash.update(bytes((accepted,prompt,refresh,drain))+cpu.mem_read(0x44d00,2)+cpu.mem_read(0x44eb2,4))
savedSeed=seed;seed=0x6a09e667;variableCostHash=hashlib.sha256()
for i in range(8192):
 mana=rand()&65535;reply=7 if rand()%2 else 6;state=rand();cost=i&255;choice=i%6
 if i%8<4:mana=(0,1,32768,65535)[i%8]
 cpu.mem_write(0x4063e+choice*12,bytes((cost,)));cpu.mem_write(0x44d00,struct.pack('<H',mana));cpu.mem_write(0x44eb2,struct.pack('<I',state));cpu.mem_write(0x4f806,struct.pack('<H',choice));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);drain=refresh=prompt=0;accepted=True
 cpu.emu_start(0x100f3,0x10173,count=1000)
 assert cpu.reg_read(UC_X86_REG_IP) in (0x173,0x1d4) and cpu.reg_read(UC_X86_REG_SP)==0xf000
 variableCostHash.update(bytes((accepted,prompt,refresh,drain))+cpu.mem_read(0x44d00,2)+cpu.mem_read(0x44eb2,4))
seed=savedSeed
mode='heal';effect=segment(17);cpu.mem_write(0x10000,effect);healHash=hashlib.sha256()
for i in range(8192):
 current=rand()&65535;maximum=rand()&65535
 if i%8<4:current=(0,1,32767,65535)[i%8]
 cpu.mem_write(0x44cfc,struct.pack('<HH',current,maximum));cpu.mem_write(0x4f80a,struct.pack('<H',8));cpu.mem_write(0x4f80e,struct.pack('<H',20));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);refresh=0
 cpu.emu_start(0x10abe,0x10b2c,count=500)
 assert cpu.reg_read(UC_X86_REG_IP)==0xb2c and cpu.reg_read(UC_X86_REG_SP)==0xf000 and refresh==1
 healHash.update(cpu.mem_read(0x44cfc,2)+bytes((refresh,)))
result=dict(cases=8192,manaResultsSha256=manaHash.hexdigest(),healResultsSha256=healHash.hexdigest(),variableCostCases=8192,variableCostResultsSha256=variableCostHash.hexdigest(),sourceSha256=hashlib.sha256(source).hexdigest(),manaCodeSha256=hashlib.sha256(original[0xf3:0x173]).hexdigest(),healCodeSha256=hashlib.sha256(effect[0xabe:0xb2c]).hexdigest(),limits=['Starter cost-one and all signed-byte costs tested; learned-spell eligibility is outside this slice. NativeRNG/multiply execute; confirmationresponse supplied, drain request logged rather thanapplied. Actualunsignedhealing arithmetic executes; animation,text,status boundaries shimmed. Time,dispatch,targets,effectexpiry outsideoracles.'])
(root/'CastleOfTheWinds/evidence/ghidra/starter-spell-casting-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
