"""Original complete procedural constructor with injected seed, geometry and all population."""
from pathlib import Path
import sys
exec(compile(Path(__file__).with_name('check_dungeon_item_population.py').read_text().split('memory=bytes')[0], 'check_dungeon_item_population.py', 'exec'))
prior_hook=dungeon_hook
trap_before=trap_after=trap_return=None
trap_selected=[]
def trap_hook(cpu,address,size,user):
 global trap_before,trap_after,trap_return
 if address==segments[10]['address']+0x1e6d:trap_selected.append(cpu.reg_read(UC_X86_REG_AX))
 if trap_return is not None and address==trap_return:trap_after=snapshot();trap_return=None
 if address==segments[10]['address']+0x1e02:
  trap_before=snapshot();sp=cpu.reg_read(UC_X86_REG_SP);ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4));trap_return=(cs<<4)+ip;return
 if address==segments[10]['address']+0x1dbc:return
 prior_hook(cpu,address,size,user)
store_hook.__globals__['hook']=trap_hook
clock_level20=sys.argv[1:]==['--level20-clock']
if sys.argv[1:] and not clock_level20:raise SystemExit('usage: check_dungeon_constructor.py [--level20-clock]')
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];traces=[]
levels=[20] if clock_level20 else [*range(3,7),*range(10,21)]
for case in range(1 if clock_level20 else 120):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 cpu.mem_write(0xd0ce2,bytes(0x3000));cpu.mem_write(0xd4960,bytes(512));cpu.mem_write(0xd4eba,bytes(2));cpu.mem_write(0xd4c60,struct.pack('<H',case%4));level=levels[case//8];metadata=bytes(cpu.mem_read(0xd3d86+level*36,36));height,width=metadata[10:12];cpu.mem_write(0xd0096,struct.pack('<H',level));cpu.mem_write(0xd0480,struct.pack('<HH',height,width))
 seed=0xee803e6f if clock_level20 else (0xee803e6f if level in (10,11,12,13) and case%8==0 else 0x12345678+(case%8)*1234567)&0xffffffff;calls=[];factory_calls=[];factory_stack=[];factory_serial=0;population_before=None;population_after=None;population_return=None;trap_before=trap_after=trap_return=None;trap_selected=[];constructor_before=snapshot();call(11,0xa3a,[]);constructor_after=snapshot()
 assert calls==[] and trap_before is not None and trap_after is not None and not factory_stack
 before_data=bytes.fromhex(trap_before['data']);after_data=bytes.fromhex(trap_after['data']);changes=sum(before_data[0xce2+i*3]!=after_data[0xce2+i*3] for i in range(height*64))
 traces.append(dict(level=level,seed=seed,before=constructor_before,after=constructor_after,addedTraps=changes,selectedEleven=trap_selected.count(11),fixedRoomFactories=[call for call in factory_calls if call['args'][0]==162] if level==17 else []))
fixture=root/'CastleOfTheWinds/evidence/ghidra/dungeon-level20-clock-constructor-episode-1.json.gz' if clock_level20 else root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz'
coverage='One complete native level20 constructor at the session startup-clock seed 0xee803e6f and difficulty0.' if clock_level20 else 'Levels3/4/5/6 and levels10..20 at difficulties0..3. Levels6/10/13/15/17/20 execute their native fixed rooms; levels11/12/14/16/18/19 use the general path.'
with gzip.open(fixture,'wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Original0a3a geometry and all three population stages execute with an injected clock seed.',coverage,'Successful compact logical heap imports and bounded UI/graphics shims; no rendered-gameplay, clock-conversion or allocation-pressure proof.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),addedTraps=sum(t['addedTraps'] for t in traces))))
