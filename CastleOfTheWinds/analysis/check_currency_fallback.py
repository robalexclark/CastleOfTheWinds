"""Execute original credit fallback through allocation, checked bag append or release."""
import contextlib,hashlib,io,json,runpy,struct
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import *
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
cpu.hook_del(hook_handle);native=hook.__globals__;messages=[];currency_refresh=0;freed=[];formatted=[];pending_capacity=0
def fallback_hook(cpu,address,size,user):
 global currency_refresh,pending_capacity
 sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 if address==segments[12]['address']:
  destination,resource=struct.unpack('<HH',cpu.mem_read(args,4))
  if resource in (0x2be,0x2bd,0x343,0x344):pending_capacity=resource
 if address==segments[9]['address']+0xca:
  mode,pointer=struct.unpack('<HH',cpu.mem_read(args,4));assert mode==1 and pending_capacity
  messages.append(pending_capacity);pending_capacity=0;text=bytes(cpu.mem_read(0xd0000+pointer,512)).split(b'\0')[0].decode('latin1');formatted.append(text);ret(4);return
 if address==segments[9]['address']+0x298:
  mode,message=struct.unpack('<HH',cpu.mem_read(args,4));assert mode==1;messages.append(message);ret(4);return
 if address==segments[4]['address']+0x1c96:currency_refresh+=1;ret(0);return
 if address in stubs and stubs[address]==(1,7):
  handle=struct.unpack('<H',cpu.mem_read(args,2))[0];assert handle in native['heap'];freed.append(handle);del native['heap'][handle];cpu.mem_write(0xd0000+handle,b'\0\0');ret(2);return
 hook(cpu,address,size,user)
cpu.hook_add(UC_HOOK_CODE,fallback_hook)
call(12,0x18f6,[0,1500,0]);baseline=bytes(cpu.mem_read(0,0x200000));original_heap=native['heap'].copy();original_next=native['next_handle']
def word(a,v):cpu.mem_write(0xd0000+a,struct.pack('<H',v))
def rw(a):return struct.unpack('<H',cpu.mem_read(0xd0000+a,2))[0]
def dword(a,v):cpu.mem_write(0xd0000+a,struct.pack('<I',v))
def rd(a):return struct.unpack('<I',cpu.mem_read(0xd0000+a,4))[0]
def pointer(h):return native['heap'][h][0]
player=rw(0x4dea);playerptr=pointer(player);bag=rw(playerptr+0x6c);wallet=rw(playerptr+0x71);bagptr=pointer(bag);walletptr=pointer(wallet)
case_specs=[('wallet-full',0,600,0,False,False,False),('both-full',0,600,0,True,False,False),('wallet-missing',0,600,0,False,True,False),('bag-missing',0,600,0,False,False,True),('sale-fallback',-1,12345,0,False,False,False),('sale-mixed',-1,12345,7,False,False,False)]
results=[]
for name,index,amount,headroom,bagfull,walletmissing,bagmissing in case_specs:
 cpu.mem_write(0,baseline);native['heap'].clear();native['heap'].update(original_heap);native['next_handle']=original_next;messages.clear();freed.clear();formatted.clear();pending_capacity=0;currency_refresh=0;native['refresh'].clear()
 dword(walletptr+20,rd(walletptr+12)+headroom)
 if bagfull:dword(bagptr+20,rd(bagptr+12))
 if walletmissing:word(playerptr+0x71,0)
 if bagmissing:word(playerptr+0x6c,0)
 if index==-1:call(12,0x19e0,[amount&65535,amount>>16])
 else:call(12,0x18f6,[index,amount&65535,amount>>16])
 records={str(h):bytes(cpu.mem_read(0xd0000+p,size)).hex() for h,(p,size) in sorted(native['heap'].items()) if h<0x6010 or h>=0x602a}
 digest=hashlib.sha256()
 for h,raw in records.items():
  raw=bytes.fromhex(raw);digest.update(struct.pack('<HH',int(h),len(raw))+raw)
 digest.update(cpu.mem_read(0xd4d18,2)+cpu.mem_read(0xd4c62,4));digest.update(struct.pack('<H',len(messages)))
 for message in messages:digest.update(struct.pack('<H',message))
 results.append(dict(name=name,index=index,amount=amount,walletHeadroom=headroom,bagFull=bagfull,walletMissing=walletmissing,bagMissing=bagmissing,records=records,load=rw(0x4d18),bank=rd(0x4c62),messages=messages.copy(),formattedMessages=formatted.copy(),currencyRefreshes=currency_refresh,statusRefreshes=native['refresh'].copy(),freed=freed.copy(),nextHandle=native['next_handle'],resultsSha256=digest.hexdigest()))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=results,limitations=['Complete original18f6/19e0 orchestration, allocation, quantity builder, admission, append, nested totals, load and free wrappers execute.','Logical successful Win16 allocation/reallocation/free; original message dispatcher (IDs and capacity text recorded) and currency UI refresh replaced by recording sinks. Existing status refresh sink retained.','Initialized opening inventory plus1500starting coins; forced wallet weight limit current+headroom, bagweightlimitcurrent for failure. No heap allocation failure.'])
(root/'CastleOfTheWinds/evidence/ghidra/currency-fallback-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({**result,'cases':[{k:v for k,v in c.items() if k!='records'} for c in results]},indent=2))
