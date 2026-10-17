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
 if module==3:
  import xml.etree.ElementTree as ET
  exports=ET.parse('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16/user.exports').getroot()
  entry=next(e for e in exports if int(e.attrib['ORDINAL'])==ordinal);name=entry.attrib['NAME'];purge={'LOADBITMAP':6,'SETSCROLLRANGE':10,'SETSCROLLPOS':8,'INVALIDATERECT':8,'SETRECT':12}[name]
  assert name in ('LOADBITMAP','SETSCROLLRANGE','SETSCROLLPOS','INVALIDATERECT','SETRECT'), ('unexpected user call',name)
  if name=='SETRECT':
   bottom,right,top,left,offset,selector=struct.unpack('<6H',cpu.mem_read(args,12));cpu.mem_write((selector<<4)+offset,struct.pack('<4H',left,top,right,bottom))
  ret(purge,0x1234 if name=='LOADBITMAP' else 1);return
 assert module==1, ('unexpected import',module,ordinal)
 if ordinal==5:
  size,flags=struct.unpack('<HH',cpu.mem_read(args,4));assert flags==0x42 and size<=512
  handle=next_handle;next_handle+=2;pointer=0x7000+(handle-0x6000)//2*512;heap[handle]=(pointer,size)
  cpu.mem_write(0xd0000+handle,struct.pack('<H',pointer));cpu.mem_write(0xd0000+pointer,bytes(size));ret(4,handle)
 elif ordinal==6:
  flags,size,handle=struct.unpack('<HHH',cpu.mem_read(args,6));assert flags==0x42 and size<=512;pointer,old=heap[handle]
  if size>old:cpu.mem_write(0xd0000+pointer+old,bytes(size-old))
  heap[handle]=(pointer,size);ret(6,handle)
 elif ordinal in (8,9):
  handle=struct.unpack('<H',cpu.mem_read(args,2))[0];assert handle in heap, ('unknown handle',hex(handle),tuple(hex(v) for v in struct.unpack('<HH',cpu.mem_read(0xd0000+sp,4))),[(i+1,hex(s['address']>>4)) for i,s in enumerate(segments)])
  pointer,size=heap[handle];ret(2,pointer if ordinal==8 else 0)
 else:raise AssertionError(('unexpected kernel ordinal',ordinal))
hook_handle=cpu.hook_add(UC_HOOK_CODE,hook)
initial=bytes(segments[31]['data']);cpu.mem_write(0xd0000+0x4cec,bytes((45,45,45,45)));cpu.mem_write(0xd0000+0x4dea,b'\0\0')
for reg,value in [(UC_X86_REG_CS,segments[1]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000)]:cpu.reg_write(reg,value)
cpu.emu_start(segments[1]['address']+0x3194,segments[1]['address']+0x32f7,count=100000)
assert cpu.reg_read(UC_X86_REG_IP)==0x32f7
def call(number,entry,args):
 sentinel=segments[1]['address']+0xf000;cpu.mem_write(0xde000,struct.pack('<HH',0xf000,segments[1]['address']>>4)+struct.pack('<'+'H'*len(args),*args));cpu.reg_write(UC_X86_REG_SP,0xe000);cpu.reg_write(UC_X86_REG_BP,0xe800);cpu.reg_write(UC_X86_REG_CS,segments[number-1]['address']>>4)
 cpu.emu_start(segments[number-1]['address']+entry,sentinel,count=1000000)
 assert cpu.reg_read(UC_X86_REG_CS)==segments[1]['address']>>4 and cpu.reg_read(UC_X86_REG_IP)==0xf000
call(11,0,[])
for offset,value in ((0x495e,27),(0x4d68,28),(0x3d84,0),(0x4be8,0),(0x4dde,27),(0x3cf6,28),(0x336,0),(0x334,0),(0x33a,0),(0x338,0),(0x4eae,0x1234)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
call(11,0x494,[0,0,0])
height,width=struct.unpack('<HH',cpu.mem_read(0xd0480,4));raw=bytes(cpu.mem_read(0xd0ce2,height*64*3))
objects=[]
for i in range(1,256):
 handle=struct.unpack('<H',cpu.mem_read(0xd4960+i*2,2))[0]
 if handle:
  pointer,size=heap[handle];objects.append(dict(index=i,handle=handle,hex=bytes(cpu.mem_read(0xd0000+pointer,size)).hex()))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),width=width,height=height,positionsHex=bytes(cpu.mem_read(0xd4d1c,4)).hex(),mapSha256=hashlib.sha256(raw).hexdigest(),objects=objects,statusRefreshes=refresh,flagsHex=bytes(cpu.mem_read(0xd4eb6,2)).hex(),limitations=['Original New Game inventory, level-table init and complete opening-level loader execute. Successful logical heap and bounded UI/bitmap-handle shims; no GDI rendering or actual Windows windows.','Full-map view27x28 supplied as host viewport configuration. Starts before world creation but after skipped startup/dialogs; no original story dialog or ongoing entity turns.'])
out=root/'CastleOfTheWinds/evidence/ghidra/opening-world-oracle-episode-1.json';out.write_text(json.dumps(result,indent=2)+'\n');(out.parent/'opening-world-map.bin').write_bytes(raw);print(json.dumps(result,indent=2))
