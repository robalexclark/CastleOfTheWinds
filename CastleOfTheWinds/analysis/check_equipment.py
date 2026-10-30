"""Native equipment applicability, identification and ordered effect dispatch.
Mode zero logs/skips effect calls; mode one executes actual immediate13/56 effects.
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
original=segment(14);helper=segment(17);copy_helper=bytearray(helper);memory_move=segment(3);struct.pack_into('<H',copy_helper,0x113e,0x4000);code=bytearray(original)
for site in (0x13ff,0x14bb):
 assert code[site:site+3]==bytes.fromhex('9a0a07');struct.pack_into('<H',code,site+3,0x2000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x20000,helper);cpu.mem_write(0x20000,bytes(copy_helper));cpu.mem_write(0x40000,memory_move)
events=[];mode=0;test=0

def hook(cpu,address,size,user):
 site=address-0x10000
 if site in (0x135f,0x1435,0x1410,0x14cc):
  sp=cpu.reg_read(UC_X86_REG_SP);assert bytes(cpu.mem_read(0x30000+sp,2))==b'\x00\x60'
  cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_AX,0x6200);cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site in (0x13ff,0x14bb,0x13de,0x1492):
  sp=cpu.reg_read(UC_X86_REG_SP);scheduled=site in (0x13de,0x1492);n=14 if scheduled else 12
  args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(0x30000+sp,n))
  if scheduled:
   a,b,p,k,d,current,pending=args;assert (current,pending)==(0x4ce6,0x4e1e);m=r=0
  else:m,r,a,b,p,k=args;d=0
  # Immediate dispatch does not receive duration; retain zero, rather than the unused record duration.
  events.append((k,p,a,b,d,m,r,int(scheduled)))
  if scheduled or mode==0:
   cpu.reg_write(UC_X86_REG_SP,sp+n);cpu.reg_write(UC_X86_REG_AX,int(test%3!=0));cpu.reg_write(UC_X86_REG_IP,site+5)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
hashes=[]
for mode in range(2):
 digest=hashlib.sha256()
 for test in range(4096):
  slot=rand(17);activate=rand(2);item=bytearray(rand(256) for _ in range(52));item[0]=6+rand(6);item[10]=rand(5)
  for index in range(4):
   flags=struct.unpack_from('<H',item,12+index*10)[0]
   if mode:flags=(flags&0x7c00)|(13 if rand(2)==0 else 56);struct.pack_into('<H',item,12+index*10,flags)
  player=bytes(rand(256) for _ in range(8))
  cpu.mem_write(0x36000,struct.pack('<H',0x6200));cpu.mem_write(0x36200,bytes(item));cpu.mem_write(0x30090,player[:6]);cpu.mem_write(0x34d0e,player[6:])
  cpu.mem_write(0x3f806,struct.pack('<HH',slot,0x6000))
  for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000)]:cpu.reg_write(reg,value)
  events.clear();start,end=(0x135b,0x1415) if activate else (0x1431,0x14d1)
  cpu.emu_start(0x10000+start,0x10000+end,count=2500)
  assert cpu.reg_read(UC_X86_REG_CS)==0x1000 and cpu.reg_read(UC_X86_REG_IP)==end and cpu.reg_read(UC_X86_REG_SP)==0xf000
  digest.update(cpu.mem_read(0x36200,52));digest.update(cpu.mem_read(0x30090,6));digest.update(cpu.mem_read(0x34d0e,2));digest.update(bytes((len(events),)))
  for event in events:digest.update(struct.pack('<8H',*event))
 hashes.append(digest.hexdigest())
# Execute the native kind-14 append helper directly: (arg0,arg1,mask) becomes one six-byte DS row.
cpu.mem_write(0x34d26,b'\0\0'+bytes(24));sp=0xf000
cpu.mem_write(0x3f000,struct.pack('<HHHHH',0x9000,0x2000,0x1234,0xabcd,0x0048))
for reg,value in [(UC_X86_REG_CS,0x2000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000),(UC_X86_REG_SP,sp)]:cpu.reg_write(reg,value)
cpu.emu_start(0x21152,0x29000,count=100)
assert cpu.reg_read(UC_X86_REG_IP)==0x9000 and cpu.reg_read(UC_X86_REG_SP)==sp+10
conditional_bonus=dict(count=struct.unpack('<H',cpu.mem_read(0x34d26,2))[0],row=cpu.mem_read(0x34d70,6).hex())
assert conditional_bonus==dict(count=1,row='48003412cdab')
cpu.mem_write(0x34d26,struct.pack('<H',3));rows=bytes.fromhex('080001000b00480002001600800003002100a00004002c00');cpu.mem_write(0x34d70,rows)
cpu.mem_write(0x3f000,struct.pack('<HHH',0x9000,0x2000,0x0048))
for reg,value in [(UC_X86_REG_CS,0x2000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000),(UC_X86_REG_SP,sp)]:cpu.reg_write(reg,value)
cpu.emu_start(0x21100,0x29000,count=1000)
assert cpu.reg_read(UC_X86_REG_IP)==0x9000 and cpu.reg_read(UC_X86_REG_SP)==sp+6
conditional_removal=dict(count=struct.unpack('<H',cpu.mem_read(0x34d26,2))[0],table=cpu.mem_read(0x34d70,24).hex())
assert conditional_removal==dict(count=2,table='080001000b00800003002100a00004002c00a00004002c00')
item=bytearray(52);item[0]=6;item[8]=0x83;item[10]=1;struct.pack_into('<HHHHH',item,12,0xc0e,0,0x48,0x1234,0xabcd)
cpu.mem_write(0x34d26,b'\0\0');cpu.mem_write(0x34d70,bytes(24));cpu.mem_write(0x36000,struct.pack('<H',0x6200));cpu.mem_write(0x36200,bytes(item));cpu.mem_write(0x3f806,struct.pack('<HH',2,0x6000))
cpu.mem_write(0x30090,bytes.fromhex('020001000000'))
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000)]:cpu.reg_write(reg,value)
mode=1;test=1;events.clear();cpu.emu_start(0x1135b,0x11415,count=2500)
assert cpu.reg_read(UC_X86_REG_IP)==0x1415 and cpu.reg_read(UC_X86_REG_SP)==0xf000
dispatcher_append=dict(count=struct.unpack('<H',cpu.mem_read(0x34d26,2))[0],row=cpu.mem_read(0x34d70,6).hex(),events=events.copy())
assert dispatcher_append['count']==1 and dispatcher_append['row']=='48003412cdab'
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000)]:cpu.reg_write(reg,value)
events.clear();cpu.emu_start(0x11431,0x114d1,count=2500)
assert cpu.reg_read(UC_X86_REG_IP)==0x14d1 and cpu.reg_read(UC_X86_REG_SP)==0xf000
dispatcher_removal=dict(count=struct.unpack('<H',cpu.mem_read(0x34d26,2))[0],table=cpu.mem_read(0x34d70,24).hex(),events=events.copy())
assert dispatcher_removal['count']==0
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),casesPerMode=4096,dispatchSha256=hashes[0],plainEffectsSha256=hashes[1],conditionalWeaponBonus=conditional_bonus,conditionalWeaponRemoval=conditional_removal,conditionalWeaponDispatcher=dict(append=dispatcher_append,removal=dispatcher_removal),ranges=[dict(segment=14,start=0x134c,endExclusive=0x1522,sha256=hashlib.sha256(original[0x134c:0x1522]).hexdigest()),dict(segment=14,start=0x1956,endExclusive=0x19b8,sha256=hashlib.sha256(original[0x1956:0x19b8]).hexdigest()),dict(segment=17,start=0x070a,endExclusive=0x147a,sha256=hashlib.sha256(helper[0x070a:0x147a]).hexdigest()),dict(segment=17,start=0x1152,endExclusive=0x118d,sha256=hashlib.sha256(helper[0x1152:0x118d]).hexdigest()),dict(segment=17,start=0x1100,endExclusive=0x1152,sha256=hashlib.sha256(helper[0x1100:0x1152]).hexdigest()),dict(segment=3,start=0x0932,endExclusive=0x0980,sha256=hashlib.sha256(memory_move[0x932:0x980]).hexdigest())],encoding='52 item bytes, player0090..0095 and4d0e..4d0f, eventcountbyte, each event8ushortLE(kind,parameter,arg0,arg1,duration,mode,reverse,scheduled); conditionalWeaponBonus row is6 bytes mask, Arg0, Arg1 LE; conditionalWeaponRemoval table is four6-byte rows after removal',limitations=['Successful logical lock/unlock shims. Actual slot applicability and identification execute for ordinary kinds6..11.','Mode0 skips all effect bodies and supplies scheduled success test%3!=0; mode1 executes native immediate13/56 bodies including defense helper.','Conditional bonus fixture executes native 1080:1152 and 1080:1100 plus native 1010:0932 memory move; the relocation target is loaded at its C1 segment selector.','No inventory transfer, curse dispatcher, UI, scheduler, effect-list mutation or episode2 equivalence.'])
(root/'CastleOfTheWinds/evidence/ghidra/episode-1-equipment/oracle.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
