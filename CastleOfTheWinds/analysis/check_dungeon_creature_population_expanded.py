"""Capture original creature population after real dungeon terrain and item generation."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_dungeon_item_population.py').read_text().split('memory=bytes')[0], 'check_dungeon_item_population.py', 'exec'))
prior_hook=dungeon_hook
creature_before=creature_after=creature_return=None
def creature_hook(cpu,address,size,user):
 global creature_before,creature_after,creature_return
 if creature_return is not None and address==creature_return:creature_after=snapshot();creature_return=None
 if address==segments[10]['address']+0x1dbc:
  creature_before=snapshot();sp=cpu.reg_read(UC_X86_REG_SP);ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4));creature_return=(cs<<4)+ip;return
 prior_hook(cpu,address,size,user)
store_hook.__globals__['hook']=creature_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];traces=[]
for case in range(24):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 cpu.mem_write(0xd0ce2,bytes(0x3000));cpu.mem_write(0xd4960,bytes(512));cpu.mem_write(0xd4eba,bytes(2));level=3+case//8;metadata=bytes(cpu.mem_read(0xd3d86+level*36,36));height,width=metadata[10:12];cpu.mem_write(0xd0096,struct.pack('<H',level));cpu.mem_write(0xd0480,struct.pack('<HH',height,width));cpu.mem_write(0xd4c60,struct.pack('<H',case%4))
 seed=(0x12345678+(case%8)*1234567)&0xffffffff;calls=[];factory_calls=[];factory_stack=[];factory_serial=0;population_before=None;population_after=None;population_return=None;creature_before=creature_after=creature_return=None;call(11,0xa3a,[])
 assert calls==['0x1e02'] and creature_before is not None and creature_after is not None and not factory_stack
 data=bytes.fromhex(creature_after['data']);records={int(h):bytes.fromhex(r) for h,r in creature_after['records'].items()};actors=set()
 for y in range(height):
  for x in range(width):
   index=data[0xce2+(y*64+x)*3+2]
   if not index:continue
   obj=records[struct.unpack_from('<H',data,0x4960+index*2)[0]];actor=struct.unpack_from('<H',obj,0)[0]
   if not actor:continue
   assert actor not in actors and actor in records;actors.add(actor);entity=records[actor]
   assert entity[22:24]==bytes([y,x]) and struct.unpack_from('<H',entity,28)[0]==actor
 registry=records[struct.unpack_from('<H',data,0x4eba)[0]];count,capacity=struct.unpack_from('<2H',registry)
 assert count<=capacity and len(registry)>=4+count*2 and set(struct.unpack_from('<'+'H'*count,registry,4))==actors
 traces.append(dict(level=level,seed=seed,before=creature_before,after=creature_after,spawned=len(actors)))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-creature-population-expanded-episode-1.json.gz','wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Original creature population, species selection, initialization, loot, placement and registry execute after complete terrain/item generation.','Additional traps skipped; successful compact logical heap imports, existing bounded graphics/UI shims. Not a managed-equivalence or rendering claim.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces))))
