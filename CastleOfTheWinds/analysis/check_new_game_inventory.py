"""Execute original New Game through starting inventory/equipment, before world/window creation.
All NE selector chains are relocated in emulator memory. Imports are bounded logical heap/status shims.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
segments=[];base=0x10000
for i in range(32):
 sector,size,flags,minimum=struct.unpack_from('<4H',source,table+i*8);data=source[sector<<shift:(sector<<shift)+size];address=0xd0000 if i==31 else base
 segments.append(dict(address=address,original=data,data=bytearray(data),flags=flags,reloc=(sector<<shift)+size))
 if i!=31:base=(base+max(size,minimum)+15)&~15
assert base<0xd0000
imports={};stub=0
for segment in segments:
 if not segment['flags']&0x100:continue
 r=segment['reloc'];count=struct.unpack_from('<H',source,r)[0]
 for i in range(count):
  kind,flags,offset,target,value=struct.unpack_from('<BBHHH',source,r+2+i*8)
  assert (kind,flags) in ((2,0),(3,1),(5,1))
  if flags==0:replacement=segments[target-1]['address']>>4
  else:
   key=(target,value)
   if key not in imports:imports[key]=stub*8;stub+=1
   replacement=imports[key]
  while offset!=0xffff:
   following=struct.unpack_from('<H',segment['original'],offset)[0]
   if kind==2:struct.pack_into('<H',segment['data'],offset,replacement)
   elif kind==3:struct.pack_into('<HH',segment['data'],offset,replacement,0xf000)
   else:struct.pack_into('<H',segment['data'],offset,replacement)
   offset=following
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x200000)
for segment in segments:cpu.mem_write(segment['address'],bytes(segment['data']))
stubs={0xf0000+offset:key for key,offset in imports.items()};heap={};next_handle=0x6000;refresh=[]
def ret(n,ax=0):
 sp=cpu.reg_read(UC_X86_REG_SP);ip,cs=struct.unpack('<HH',cpu.mem_read(0xd0000+sp,4));cpu.reg_write(UC_X86_REG_AX,ax);cpu.reg_write(UC_X86_REG_SP,sp+4+n);cpu.reg_write(UC_X86_REG_CS,cs);cpu.reg_write(UC_X86_REG_IP,ip)
def hook(cpu,address,size,user):
 global next_handle
 if address==segments[9]['address']+0x57e:
  sp=cpu.reg_read(UC_X86_REG_SP);refresh.append(struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0]);ret(2);return
 if address not in stubs:return
 module,ordinal=stubs[address];sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 assert module==1, ('unexpected import',module,ordinal,hex(cpu.reg_read(UC_X86_REG_CS)),hex(cpu.reg_read(UC_X86_REG_IP)))
 if ordinal==5:
  size,flags=struct.unpack('<HH',cpu.mem_read(args,4));assert flags==0x42 and size<=512
  handle=next_handle;next_handle+=2;pointer=0x7000+(handle-0x6000)//2*512;heap[handle]=(pointer,size)
  cpu.mem_write(0xd0000+handle,struct.pack('<H',pointer));cpu.mem_write(0xd0000+pointer,bytes(size));ret(4,handle)
 elif ordinal==6:
  flags,size,handle=struct.unpack('<HHH',cpu.mem_read(args,6));assert flags==0x42 and size<=512;pointer,old=heap[handle]
  if size>old:cpu.mem_write(0xd0000+pointer+old,bytes(size-old))
  heap[handle]=(pointer,size);ret(6,handle)
 elif ordinal in (8,9):
  handle=struct.unpack('<H',cpu.mem_read(args,2))[0];pointer,size=heap[handle];ret(2,pointer if ordinal==8 else 0)
 else:raise AssertionError(('unexpected kernel ordinal',ordinal))
cpu.hook_add(UC_HOOK_CODE,hook)
initial=bytes(segments[31]['data']);seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
fixtures=[[45]*4]
for i in range(4):
 for value in (20,72):
  attributes=[45]*4;attributes[i]=value;fixtures.append(attributes)
while len(fixtures)<73:
 attributes=[20+rand(53) for _ in range(4)]
 if 130<=sum(attributes)<=230:fixtures.append(attributes)
digest=hashlib.sha256();first=None
for attributes in fixtures:
 heap.clear();next_handle=0x6000;refresh.clear();cpu.mem_write(0xd0000,initial);cpu.mem_write(0xd0000+0x4cec,bytes(attributes));cpu.mem_write(0xd0000+0x4dea,b'\0\0')
 for reg,value in [(UC_X86_REG_CS,segments[1]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[1]['address']+0x3194,segments[1]['address']+0x32f7,count=100000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x32f7 and cpu.reg_read(UC_X86_REG_SP)==0xf000
 records=[dict(handle=h,length=size,hex=bytes(cpu.mem_read(0xd0000+pointer,size)).hex()) for h,(pointer,size) in heap.items()]
 inventory=struct.unpack('<H',cpu.mem_read(0xd4dea,2))[0];player=bytes(cpu.mem_read(0xd4ce8,0x56));attack=bytes(cpu.mem_read(0xd0090,6))
 digest.update(struct.pack('<H',len(records)))
 for record in records:digest.update(struct.pack('<HH',record['handle'],record['length'])+bytes.fromhex(record['hex']))
 digest.update(struct.pack('<H',inventory)+player+attack+struct.pack('<H',len(refresh))+bytes(refresh))
 if first is None:first=dict(attributes=attributes,allocations=records,refresh=refresh.copy(),playerInventory=inventory,playerStateHex=player.hex(),attackWordsHex=attack.hex())
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=len(fixtures),resultsSha256=digest.hexdigest(),firstFixture=first,generator='Default45x4; each attribute20/72 with others45; then64 LCG12345678 candidates20+Rand53 accepted if sum130..230; Rand=(seed>>8)%n after1664525*seed+1013904223 mod32',encoding='record count uint16; each handle,length uint16 + raw record; inventory handle uint16; player4ce8+56hex bytes; attack0090+6 bytes; refresh count uint16 + ordered refresh bytes',limitations=['All original constructors, insertion, contribution, capacity, nesting, effect-record and starting weapon activation logic execute.','Successful logical LocalAlloc/ReAlloc/Lock/Unlock only; status routine logged/skipped. Memory-only NE relocations, original executable unchanged.','Starts after prior-game disposal and ends before world/window/story initialization. No imported APIs or host files invoked by the emulated target.'])
out=root/'CastleOfTheWinds/evidence/ghidra/new-game-inventory-oracle-episode-1.json';out.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
