"""Reusable Episode I NE/Unicorn machine setup. No game execution or evidence writes."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
if hashlib.sha256(source).hexdigest()!='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0':
 raise ValueError('Native Episode I source identity changed')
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
stubs={0xf0000+offset:key for key,offset in imports.items()};heap={};next_handle=0x6000;refresh=[];user_exports=None
def ret(n,ax=0):
 sp=cpu.reg_read(UC_X86_REG_SP);ip,cs=struct.unpack('<HH',cpu.mem_read(0xd0000+sp,4));cpu.reg_write(UC_X86_REG_AX,ax);cpu.reg_write(UC_X86_REG_SP,sp+4+n);cpu.reg_write(UC_X86_REG_CS,cs);cpu.reg_write(UC_X86_REG_IP,ip)
def hook(cpu,address,size,user):
 global next_handle,user_exports
 if address in (segments[2]['address']+0x0cc6,segments[2]['address']+0x0cd1):
  raise NotImplementedError('Native1010:0c82 segment-boundary copy requires Win16 __AHINCR and selector ownership; the import stub is not the constant')
 if address==segments[9]['address']+0x57e:
  sp=cpu.reg_read(UC_X86_REG_SP);refresh.append(struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0]);ret(2);return
 if address==segments[11]['address']+0x252:
  ret(2);return  # Cursor recentering only; target input and gameplay state are compared separately.
 if address not in stubs:return
 module,ordinal=stubs[address];sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 if module==3:
  if user_exports is None:
   import xml.etree.ElementTree as ET
   exports=ET.parse('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16/user.exports').getroot()
   user_exports={int(e.attrib['ORDINAL']):e.attrib['NAME'] for e in exports}
  # HWND-only BRINGWINDOWTOTOP/DRAWMENUBAR purge2; SETWINDOWTEXT adds a far string (6).
  # Original1000:1e96/1020:1b86 callers rely on these exact Win16 stack boundaries.
  name=user_exports[ordinal];purge={'LOADBITMAP':6,'LOADICON':6,'DRAWICON':8,'SETSCROLLRANGE':10,'SETSCROLLPOS':8,'INVALIDATERECT':8,'SETRECT':12,'GETMENU':2,'GETSUBMENU':4,'CREATEMENU':0,'UPDATEWINDOW':2,'RELEASECAPTURE':0,'SETCURSOR':2,'SETCAPTURE':2,'MESSAGEBOX':12,'ENABLEMENUITEM':6,'REMOVEMENU':6,'SHOWWINDOW':4,'BRINGWINDOWTOTOP':2,'SETMENU':4,'SETFOCUS':2,'INSERTMENU':12,'CHECKMENUITEM':6,'ENABLEWINDOW':4,'DRAWMENUBAR':2,'SETWINDOWTEXT':6}[name]
  assert name in ('LOADBITMAP','LOADICON','DRAWICON','SETSCROLLRANGE','SETSCROLLPOS','INVALIDATERECT','SETRECT','GETMENU','GETSUBMENU','CREATEMENU','UPDATEWINDOW','RELEASECAPTURE','SETCURSOR','SETCAPTURE','MESSAGEBOX','ENABLEMENUITEM','REMOVEMENU','SHOWWINDOW','BRINGWINDOWTOTOP','SETMENU','SETFOCUS','INSERTMENU','CHECKMENUITEM','ENABLEWINDOW','DRAWMENUBAR','SETWINDOWTEXT'), ('unexpected user call',name)
  # Inventory menu APIs only refresh presentation; the turn driver compares gameplay state separately.
  if name=='SETRECT':
   bottom,right,top,left,offset,selector=struct.unpack('<6H',cpu.mem_read(args,12));cpu.mem_write((selector<<4)+offset,struct.pack('<4H',left,top,right,bottom))
  ret(purge,0x2cf0 if name=='GETMENU' else 0 if name in ('GETSUBMENU','CREATEMENU') else 0x1234 if name=='LOADBITMAP' else 0x4000+struct.unpack('<H',cpu.mem_read(args,2))[0] if name=='LOADICON' else 1);return
 if module==2 and ordinal==34:ret(20,1);return  # GDI BITBLT: presentation only.
 if module==2 and ordinal==45:ret(4,1);return  # GDI SELECTOBJECT: offscreen Phase Door animation.
 if module==2 and ordinal==51:ret(6,0x7778);return  # GDI CREATECOMPATIBLEBITMAP: offscreen Phase Door animation.
 if module==2 and ordinal==52:ret(2,0x7777);return  # GDI CREATECOMPATIBLEDC: offscreen Phase Door animation.
 if module==2 and ordinal==68:ret(2,1);return  # GDI DELETEDC: offscreen Phase Door animation.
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
  handle=struct.unpack('<H',cpu.mem_read(args,2))[0]
  # Win16 LocalLock/LocalUnlock of a freed or invalid handle returns NULL;
  # original cleanup can free a record and then re-lock the stale handle.
  if handle not in heap:ret(2,0);return
  pointer,size=heap[handle];ret(2,pointer if ordinal==8 else 0)
 else:raise AssertionError(('unexpected kernel ordinal',ordinal))
hook_handle=cpu.hook_add(UC_HOOK_CODE,hook)
def call(number,entry,args,instruction_budget=1_000_000,stack_top=0xe000):
 if stack_top not in (0xe000,0xf800):raise ValueError('Unsupported native stack placement')
 sentinel=segments[1]['address']+0xf000;cpu.mem_write(0xd0000+stack_top,struct.pack('<HH',0xf000,segments[1]['address']>>4)+struct.pack('<'+'H'*len(args),*args));cpu.reg_write(UC_X86_REG_SP,stack_top);cpu.reg_write(UC_X86_REG_BP,0xfc00 if stack_top==0xf800 else 0xe800);cpu.reg_write(UC_X86_REG_CS,segments[number-1]['address']>>4)
 try:cpu.emu_start(segments[number-1]['address']+entry,sentinel,count=instruction_budget)
 except Exception as error:raise RuntimeError(f"Native call {number}:{entry:04x} faulted at {cpu.reg_read(UC_X86_REG_CS):04x}:{cpu.reg_read(UC_X86_REG_IP):04x}, SP={cpu.reg_read(UC_X86_REG_SP):04x}: {error}") from error
 if cpu.reg_read(UC_X86_REG_CS)!=segments[1]['address']>>4 or cpu.reg_read(UC_X86_REG_IP)!=0xf000:
  raise RuntimeError(f"Native call did not return within its instruction budget at {cpu.reg_read(UC_X86_REG_CS):04x}:{cpu.reg_read(UC_X86_REG_IP):04x}")

for reg,value in [(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000)]:cpu.reg_write(reg,value)
