"""Execute original recursive inventory cache writer for initialized player, bag, purse and merchant stock."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
from unicorn.x86_const import *
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_item_store.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
cases=[]
for name,handle in [('player',player),('bag',bag),('purse',handle_at(player,14)),('stock',stock_handle),('named-bag',bag)]:
 if name=='named-bag':
  cpu.mem_write(0xd5ff0,struct.pack('<H',0xbf00));cpu.mem_write(0xdbf00,b'Family heirloom\0')
  for target in (bag,handle_at(bag,0)):
   pointer,_=native['heap'][target];cpu.mem_write(0xd0000+pointer+6,struct.pack('<H',0x5ff0))
 cpu.mem_write(0xd0cc6,bytes(2));cpu.mem_write(0xd0cc8,struct.pack('<H',65535))
 call(23,0x2190,[0,0xe000,handle]);size=struct.unpack('<H',cpu.mem_read(0xd0cc6,2))[0]
 assert cpu.reg_read(UC_X86_REG_AX)==size and cpu.reg_read(UC_X86_REG_DX)==0xe000
 raw=bytes(cpu.mem_read(0xe0000,size))
 baseline=bytes(cpu.mem_read(0,0x200000));saved_heap=native['heap'].copy();saved_next=native['next_handle']
 native['heap'].clear();native['next_handle']=0x6000;cpu.mem_write(0xdbf00,struct.pack('<HH',0,0xe000))
 call(23,0x22e6,[0,0xbf00]);decoded_root=cpu.reg_read(UC_X86_REG_AX);consumed=struct.unpack('<H',cpu.mem_read(0xdbf00,2))[0];assert decoded_root==0x6000 and consumed==size
 decoded={str(h):bytes(cpu.mem_read(0xd0000+p,n)).hex() for h,(p,n) in sorted(native['heap'].items())};digest=hashlib.sha256()
 for h,hexraw in decoded.items():
  b=bytes.fromhex(hexraw);digest.update(struct.pack('<HH',int(h),len(b))+b)
 digest.update(struct.pack('<H',consumed))
 cases.append(dict(name=name,handle=handle,length=size,sha256=hashlib.sha256(raw).hexdigest(),hex=raw.hex(),decodedRoot=decoded_root,decodedSha256=digest.hexdigest(),decoded=decoded))
 cpu.mem_write(0,baseline);native['heap'].clear();native['heap'].update(saved_heap);native['next_handle']=saved_next
native['heap'].clear();native['next_handle']=0x6000;cpu.mem_write(0xd4eb2,struct.pack('<I',0x12345678))
call(14,0x7c2,[64,0,15,3]);zero_slot_handle=cpu.reg_read(UC_X86_REG_AX);zero_slot_record=record(zero_slot_handle)
assert len(zero_slot_record)==40 and struct.unpack_from('<HH',zero_slot_record,36)==(0,0)
cpu.mem_write(0xd0cc6,bytes(2));cpu.mem_write(0xd0cc8,struct.pack('<H',65535));call(23,0x2190,[0,0xe000,zero_slot_handle])
zero_slot_size=struct.unpack('<H',cpu.mem_read(0xd0cc6,2))[0];zero_slot_raw=bytes(cpu.mem_read(0xe0000,zero_slot_size))
assert zero_slot_size==45 and zero_slot_raw[40:]==bytes(5)
baseline=bytes(cpu.mem_read(0,0x200000));saved_heap=native['heap'].copy();saved_next=native['next_handle']
native['heap'].clear();native['next_handle']=0x6000;cpu.mem_write(0xdbf00,struct.pack('<HH',0,0xe000));call(23,0x22e6,[0,0xbf00])
zero_slot_root=cpu.reg_read(UC_X86_REG_AX);zero_slot_consumed=struct.unpack('<H',cpu.mem_read(0xdbf00,2))[0]
zero_slot_decoded={str(h):bytes(cpu.mem_read(0xd0000+p,n)).hex() for h,(p,n) in sorted(native['heap'].items())}
assert zero_slot_root==0x6000 and zero_slot_consumed==45 and len(bytes.fromhex(zero_slot_decoded['24576']))==45
zero_slot_digest=hashlib.sha256()
for h,hexraw in zero_slot_decoded.items():
 b=bytes.fromhex(hexraw);zero_slot_digest.update(struct.pack('<HH',int(h),len(b))+b)
zero_slot_digest.update(struct.pack('<H',zero_slot_consumed))
cases.append(dict(name='zero-slot-kind-15',handle=zero_slot_handle,sourceLength=len(zero_slot_record),sourceHex=zero_slot_record.hex(),length=zero_slot_size,sha256=hashlib.sha256(zero_slot_raw).hexdigest(),hex=zero_slot_raw.hex(),decodedRoot=zero_slot_root,decodedSha256=zero_slot_digest.hexdigest(),decoded=zero_slot_decoded))
cpu.mem_write(0,baseline);native['heap'].clear();native['heap'].update(saved_heap);native['next_handle']=saved_next
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=cases,limits=['Actual2190 recursive writer and2d60 copy execute against native initialized/traded records with sufficient preallocated output.','Custom-name fixture covers both container and ordinary item names. Actual22e6 recursive restoration, name allocation, parent/handle replacement and stream consumption also execute.','The type-15 subtype-0 factory allocates a40-byte record;2190 writes45 bytes and the controlled zero-initialized heap supplies five zero tail bytes. This does not claim arbitrary freed-heap bytes on Windows. No allocation-failure or complete level-save equivalence is claimed.'])
(root/'CastleOfTheWinds/evidence/ghidra/inventory-storage-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({**result,'cases':[{k:v for k,v in c.items() if k not in ('hex','decoded')} for c in cases]},indent=2))
