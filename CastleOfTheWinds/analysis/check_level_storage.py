"""Complete native town memory-cache writer with actual merchant ownership transfer and recursive stock."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import *
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_item_store.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
cpu.mem_write(0xd052e,struct.pack('<H',stock_handle));call(18,0x1910,[]);cpu.mem_write(0xd3cfa,struct.pack('<I',12345678))
# Extend the existing inventory hook with successful global-memory imports.
allocated_size=0;restoring=False;restore_next=0x6100
def cache_hook(cpu,address,size,user):
 global allocated_size,restore_next
 if address in stubs and stubs[address][0]==1:
  ordinal=stubs[address][1];sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
  if restoring and ordinal==5:
   n,flags=struct.unpack('<2H',cpu.mem_read(args,4));assert flags==0x42 and n<=512
   used={p for p,_ in native['heap'].values()};pointer=next(p for p in range(0x7000,0xdc00,512) if p not in used)
   handle=restore_next;restore_next+=2;native['heap'][handle]=(pointer,n);cpu.mem_write(0xd0000+handle,struct.pack('<H',pointer));cpu.mem_write(0xd0000+pointer,bytes(n));ret(4,handle);return
  if ordinal==17:ret(2,0);return
  if ordinal==15:
   n,high,flags=struct.unpack('<3H',cpu.mem_read(args,6));assert high==0 and flags==0x42;allocated_size=n;cpu.mem_write(0xe0000,bytes(n));ret(6,0x1234);return
  if ordinal==20:ret(2,allocated_size);cpu.reg_write(UC_X86_REG_DX,0);return
  if ordinal==18:ret(2,0);cpu.reg_write(UC_X86_REG_DX,0xe000);return
  if ordinal==19:ret(2,1);return
  if ordinal==16:
   flags,n,high,handle=struct.unpack('<4H',cpu.mem_read(args,8));assert high==0 and flags==0x42 and handle==0x1234;allocated_size=n;ret(8,handle);return
 if address==segments[4]['address']+0x1c96:ret(0);return
 hook(cpu,address,size,user)
store_hook.__globals__['hook']=cache_hook
call(23,0x1c8e,[]);assert cpu.reg_read(UC_X86_REG_AX)==1
raw=bytes(cpu.mem_read(0xe0000,allocated_size))
kept=set()
def keep(handle):
 if handle in kept:return
 kept.add(handle);b=record(handle)
 if b[9]&128:
  count=struct.unpack_from('<H',b,36)[0]
  for index in range(count):
   child=struct.unpack_from('<H',b,43+index*5)[0]
   if child:keep(child)
keep(player)
for handle in list(native['heap']):
 if handle not in kept:del native['heap'][handle]
cpu.mem_write(0xd0ce2,bytes(0x3000));cpu.mem_write(0xd4960,bytes(512));cpu.mem_write(0xd4de0,bytes(10));restoring=True
call(23,0x1efc,[]);stamp=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16);assert stamp==12345678
restored_hash=hashlib.sha256();restored_records={}
for handle,(pointer,n) in sorted(native['heap'].items()):
 if handle>=0x6100:
  b=bytes(cpu.mem_read(0xd0000+pointer,n));restored_hash.update(struct.pack('<HH',handle,n)+b);restored_records[str(handle)]=b.hex()
restored_hash.update(cpu.mem_read(0xd0ce2,0x3000)+cpu.mem_read(0xd4960,512)+cpu.mem_read(0xd4de0,10)+struct.pack('<I',stamp))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),bytes=allocated_size,sha256=hashlib.sha256(raw).hexdigest(),restoredSha256=restored_hash.hexdigest(),restoredRecords=len(restored_records),localState=bytes(cpu.mem_read(0xd4de0,10)).hex(),limits=['Complete native1c8e writer and actual1910 ownership transfer execute on the initialized opening town after stock creation and three purchases.','Successful fixed global-memory block shims; actual1efc reader restores all objects, stock and item handles with native parent updates. No entity records, level-effect queue, heap failure, disk or fulltransition claim.'])
folder=root/'CastleOfTheWinds/evidence/ghidra';(folder/'level-storage-oracle-episode-1.bin').write_bytes(raw);(folder/'level-storage-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
