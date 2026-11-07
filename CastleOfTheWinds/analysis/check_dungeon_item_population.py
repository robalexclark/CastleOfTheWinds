"""Original dungeon item population with complete factories and inventory/container placement."""
import contextlib,io,runpy,struct,json,gzip,hashlib,copy
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')), init_globals={'DEVELOPMENT_SETUP': globals().get('DEVELOPMENT_SETUP')})
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
seed=0;calls=[];population_before=None;population_after=None;population_return=None;factory_calls=[];factory_stack=[];factory_serial=0
def space(n,exclude=None):
 spans=sorted((p,p+size) for h,(p,size) in native['heap'].items() if h!=exclude);candidate=0x7000
 for start,end in spans:
  candidate=(candidate+15)&~15
  if candidate+n<=start:return candidate
  if candidate<end:candidate=end
 candidate=(candidate+15)&~15;assert candidate+n<=0xdc00,('local heap full',n,len(spans));return candidate
def snapshot():return dict(nextHandle=native['next_handle'],nextGlobalHandle=transition_hook.__globals__['global_next'],data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in native['heap']},globalRecords={str(h):bytes(cpu.mem_read(pointer,size)).hex() for h,(pointer,size) in globals_heap.items()})
def dungeon_hook(cpu,address,size,user):
 global population_before,population_after,population_return,factory_serial
 if address in stubs and stubs[address] in ((1,5),(1,6)):
  sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
  if stubs[address]==(1,5):
   n,flags=struct.unpack('<2H',cpu.mem_read(args,4));assert flags==0x42 and n>0
   handle=native['next_handle'];native['next_handle']+=2;assert handle<0x7000;pointer=space(n);native['heap'][handle]=(pointer,n);cpu.mem_write(0xd0000+handle,struct.pack('<H',pointer));cpu.mem_write(0xd0000+pointer,bytes(n));ret(4,handle);return
  flags,n,handle=struct.unpack('<3H',cpu.mem_read(args,6));assert flags==0x42 and n>0
  pointer,old=native['heap'][handle];contents=bytes(cpu.mem_read(0xd0000+pointer,min(old,n)))
  if pointer+n>0xdc00 or any(h!=handle and p<pointer+n and pointer<p+size for h,(p,size) in native['heap'].items()):pointer=space(n,handle)
  native['heap'][handle]=(pointer,n);cpu.mem_write(0xd0000+handle,struct.pack('<H',pointer));cpu.mem_write(0xd0000+pointer,contents+bytes(n-len(contents)));ret(6,handle);return
 if population_return is not None and address==population_return:
  population_after=snapshot();population_return=None
 if factory_stack and address==factory_stack[-1]['returnAddress']:
  pending=factory_stack.pop();handle=cpu.reg_read(UC_X86_REG_AX);pending['handle']=handle;pending['record']=record(handle).hex() if handle else None;pending['afterRandom']=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0];old=pending.pop('_beforeHandles');pending['createdRecords']={str(h):record(h).hex() for h in native['heap'] if h not in old};factory_calls.append(pending)
 if address==segments[13]['address']+0x7c2:
  sp=cpu.reg_read(UC_X86_REG_SP);ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4));factory_serial+=1
  factory_stack.append(dict(id=factory_serial,parent=factory_stack[-1]['id'] if factory_stack else None,returnAddress=(cs<<4)+ip,beforeRandom=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],_beforeHandles=set(native['heap']),args=list(struct.unpack('<4H',cpu.mem_read(0xd0000+sp+4,8)))))
 if address==segments[10]['address']+0x1b90:
  population_before=snapshot();sp=cpu.reg_read(UC_X86_REG_SP);ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4));population_return=(cs<<4)+ip
 if address==segments[2]['address']+0x846:
  sp=cpu.reg_read(UC_X86_REG_SP);p=struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0];cpu.mem_write(0xd0000+p,struct.pack('<I',seed));cpu.reg_write(UC_X86_REG_DX,seed>>16);ret(0,seed&65535);return
 if address in (segments[10]['address']+0x1dbc,segments[10]['address']+0x1e02):calls.append(hex(address-segments[10]['address']));ret(0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=dungeon_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];traces=[]
for case in range(24):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 # Isolated constructor boundary: map/object state empty; unrelated original player records retained but not referenced by geometry.
 cpu.mem_write(0xd0ce2,bytes(0x3000));cpu.mem_write(0xd4960,bytes(512));cpu.mem_write(0xd4eba,bytes(2));level=3+case//8;metadata=bytes(cpu.mem_read(0xd3d86+level*36,36));height,width=metadata[10:12];cpu.mem_write(0xd0096,struct.pack('<H',level));cpu.mem_write(0xd0480,struct.pack('<HH',height,width))
 seed=(0x12345678+(case%8)*1234567)&0xffffffff;calls=[];factory_calls=[];factory_stack=[];factory_serial=0;population_before=None;population_after=None;population_return=None;before=bytes(cpu.mem_read(0xd0000,65536));call(11,0xa3a,[])
 assert calls==['0x1dbc','0x1e02'] and population_before is not None and population_after is not None and not factory_stack
 data=bytes(cpu.mem_read(0xd0000,65536));raw=data[0xce2:0x3ce2];assert all(raw[(y*64+x)*3]==0 for y in range(height) for x in (0,width-1))
 owned=set();piles=0
 def validate_inventory(handle,path):
  assert handle not in path;raw=record(handle);count=struct.unpack_from('<H',raw,36)[0];capacity=struct.unpack_from('<H',raw,38)[0];assert count<=capacity and len(raw)>=40+capacity*5
  for index in range(count):
   child=struct.unpack_from('<H',raw,43+index*5)[0];assert child in native['heap'] and child not in owned;owned.add(child);item=record(child);assert 1<=item[0]<=20
   if item[9]&128:validate_inventory(child,path|{handle})
 for index in range(1,256):
  handle=struct.unpack_from('<H',data,0x4960+index*2)[0]
  if handle:
   floor=struct.unpack_from('<H',record(handle),2)[0]
   if floor:piles+=1;validate_inventory(floor,set())
 assert piles==sum(call['parent'] is None for call in factory_calls)
 spans=sorted((p,p+n) for p,n in native['heap'].values());assert all(left[1]<=right[0] for left,right in zip(spans,spans[1:]))
 traces.append(dict(level=level,seed=seed,before=population_before,after=population_after,factories=factory_calls,piles=piles,ownedItems=len(owned)))

with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-item-population-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual1b90,04f4 floor selection,1088 object allocation,00a8 containers,07c2 complete item factories and0162 append execute after real area3/4/5 terrain generation.','Creatures/additional traps skipped. Compact bounded successful local heap imports replace the earlier54-slot shim. Unrelated earlier-world heap allocations held; before/after source records retained, not a complete loader/gameplay claim.']),output,separators=(',',':'))
from collections import Counter
print(json.dumps(dict(cases=len(traces),kinds=Counter(bytes.fromhex(call['record'])[0] for t in traces for call in t['factories'] if call['record']))))
