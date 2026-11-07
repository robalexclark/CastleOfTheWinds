"""Execute actual fixed level0/1 loader transitions, memory cache, ownership, free, constructors, position and story."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
from unicorn.x86_const import *
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_item_store.py')), init_globals={'DEVELOPMENT_SETUP': globals().get('DEVELOPMENT_SETUP')})
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
globals_heap={};free_buffers=[0x90000,0xa0000];global_next=0x4000
# The existing native loader uses logical successful local heap imports; reuse free pointer slots while handles advance.
def transition_hook(cpu,address,size,user):
 global global_next
 if address in stubs:
  module,ordinal=stubs[address];sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
  if module==1:
   if ordinal==5:
    n,flags=struct.unpack('<2H',cpu.mem_read(args,4));assert n<=512 and flags==0x42
    handle=native['next_handle'];native['next_handle']+=2;used={p for p,_ in native['heap'].values()};pointer=next(p for p in range(0x7000,0xdc00,512) if p not in used)
    native['heap'][handle]=(pointer,n);cpu.mem_write(0xd0000+handle,struct.pack('<H',pointer));cpu.mem_write(0xd0000+pointer,bytes(n));ret(4,handle);return
   if ordinal==7:
    handle=struct.unpack('<H',cpu.mem_read(args,2))[0];assert handle in native['heap'];del native['heap'][handle];cpu.mem_write(0xd0000+handle,bytes(2));ret(2,0);return
   if ordinal==15:
    n,high,flags=struct.unpack('<3H',cpu.mem_read(args,6));assert not high and flags==0x42 and free_buffers
    handle=global_next;global_next+=2;pointer=free_buffers.pop(0);globals_heap[handle]=(pointer,n);cpu.mem_write(pointer,bytes(n));ret(6,handle);return
   if ordinal==16:
    flags,n,high,handle=struct.unpack('<4H',cpu.mem_read(args,8));assert not high and flags==0x42;pointer,old=globals_heap[handle];globals_heap[handle]=(pointer,n);ret(8,handle);return
   if ordinal in (17,18,19,20):
    handle=struct.unpack('<H',cpu.mem_read(args,2))[0];pointer,n=globals_heap[handle]
    if ordinal==17:free_buffers.append(pointer);del globals_heap[handle];ret(2,0)
    elif ordinal==18:ret(2,0);cpu.reg_write(UC_X86_REG_DX,pointer>>4)
    elif ordinal==19:ret(2,1)
    else:ret(2,n);cpu.reg_write(UC_X86_REG_DX,0)
    return
  if module==2 and ordinal==69:ret(2,1);return
 hook(cpu,address,size,user)
store_hook.__globals__['hook']=transition_hook
cpu.mem_write(0xd052e,struct.pack('<H',stock_handle));cpu.mem_write(0xd4eb6,b'\1');cpu.mem_write(0xd3cfa,struct.pack('<I',12345678))
traces=[]
for level,entry,width,height in [(1,0,48,40),(0,2,27,28),(1,0,48,40)]:
 for offset,value in ((0x495e,width),(0x4d68,height),(0x3d84,0),(0x4be8,0),(0x4dde,width),(0x3cf6,height)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
 call(11,0x494,[0,entry,level])
 digest=hashlib.sha256()
 for offset,n in [(0x96,2),(0x480,4),(0xce2,0x3000),(0x4960,512),(0x4d1c,4),(0x4de0,10),(0x4eb6,2),(0x522,140)]:digest.update(cpu.mem_read(0xd0000+offset,n))
 records={}
 for handle,(pointer,n) in sorted(native['heap'].items()):
  b=bytes(cpu.mem_read(0xd0000+pointer,n));records[str(handle)]=b.hex();digest.update(struct.pack('<HH',handle,n)+b)
 traces.append(dict(level=level,entry=entry,sha256=digest.hexdigest(),positions=bytes(cpu.mem_read(0xd4d1c,4)).hex(),records=records))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual0494 loader, native memory save/restore, ownership transfer, world/container release, both fixed constructors, position/visibility and0714 story execute.','Successful logical local/globalheap and resource/UI imports. Calls are loader-boundary transitions, not walking event/dispatcher or Windows rendering. Initial stock fixture has three bag purchases and no entity/effect queue.'])
if __name__ == '__main__':
 (root/'CastleOfTheWinds/evidence/ghidra/fixed-area-transition-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({**result,'traces':[{k:v for k,v in t.items() if k!='records'} for t in traces]},indent=2))
