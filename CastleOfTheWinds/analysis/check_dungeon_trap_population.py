"""Original additional-trap population after real terrain/items; creatures skipped."""
from pathlib import Path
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
 prior_hook(cpu,address,size,user)
store_hook.__globals__['hook']=trap_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];traces=[]
for case in range(24):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 cpu.mem_write(0xd0ce2,bytes(0x3000));cpu.mem_write(0xd4960,bytes(512));cpu.mem_write(0xd4eba,bytes(2));level=3+case//8;metadata=bytes(cpu.mem_read(0xd3d86+level*36,36));height,width=metadata[10:12];cpu.mem_write(0xd0096,struct.pack('<H',level));cpu.mem_write(0xd0480,struct.pack('<HH',height,width));cpu.mem_write(0xd4c60,struct.pack('<H',case%4))
 seed=(0x12345678+(case%8)*1234567)&0xffffffff;calls=[];factory_calls=[];factory_stack=[];factory_serial=0;population_before=None;population_after=None;population_return=None;trap_before=trap_after=trap_return=None;trap_selected=[];call(11,0xa3a,[])
 assert calls==['0x1dbc'] and trap_before is not None and trap_after is not None and not factory_stack
 before_data=bytes.fromhex(trap_before['data']);after_data=bytes.fromhex(trap_after['data']);changes=sum(before_data[0xce2+i*3]!=after_data[0xce2+i*3] for i in range(height*64))
 traces.append(dict(level=level,seed=seed,before=trap_before,after=trap_after,addedTraps=changes,selectedEleven=trap_selected.count(11)))
# Isolated stage fixtures use a real captured map; they do not claim quest-room generation.
base=traces[-1]['before'];base_data=bytes.fromhex(base['data'])
for case in range(16):
 cpu.mem_write(0xd0000,base_data);native['heap'].clear()
 for h,raw in base['records'].items():native['heap'][int(h)]=(struct.unpack_from('<H',base_data,int(h))[0],len(bytes.fromhex(raw)))
 native['next_handle']=base['nextHandle'];level=6 if case<8 else 20
 cpu.mem_write(0xd0096,struct.pack('<H',level));cpu.mem_write(0xd3d88+level*36,struct.pack('<H',4 if level==6 else 8));cpu.mem_write(0xd4c60,struct.pack('<H',1+case%3));cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+case*1234567)&0xffffffff))
 trap_before=trap_after=trap_return=None;trap_selected=[];call(11,0x1e02,[]);trap_after=snapshot();trap_return=None
 before_data=bytes.fromhex(trap_before['data']);after_data=bytes.fromhex(trap_after['data']);height=struct.unpack_from('<H',before_data,0x480)[0]
 changes=sum(before_data[0xce2+i*3]!=after_data[0xce2+i*3] for i in range(height*64))
 traces.append(dict(level=level,isolatedStage=True,syntheticDepth=level==6,before=trap_before,after=trap_after,addedTraps=changes,selectedEleven=trap_selected.count(11)))
assert sum(t['selectedEleven'] for t in traces)>0
generated=traces[:24];depths={}
for trace in generated:
 level=trace['level'];data=bytes.fromhex(trace['before']['data']);depth=struct.unpack_from('<H',data,0x3d88+level*36)[0]
 assert data[0x50a+11]==4 and depth<4 and trace['selectedEleven']==0,(level,depth,data[0x50a+11],trace['selectedEleven'])
 depths[str(level)]=depth
assert depths=={'3':1,'4':2,'5':2}
selection=dict(kind=11,threshold=4,generatedDepths=depths,generatedCases=len(generated),generatedSelections=0,
    isolatedLevel6Cases=sum(t['level']==6 for t in traces[24:]),isolatedLevel6Selections=sum(t['selectedEleven'] for t in traces[24:] if t['level']==6),
    isolatedLevel20Selections=sum(t['selectedEleven'] for t in traces[24:] if t['level']==20))
assert selection['isolatedLevel6Cases']==8 and selection['isolatedLevel6Selections']==5 and selection['isolatedLevel20Selections']==3
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-trap-population-episode-1.json.gz','wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,trapdoorSelection=selection,limits=['Actual additional-trap1e02 executes after complete original terrain and item population at levels3/4/5 and difficulties0..3; original threshold11 is4 and those depths1/2/2 cannot select it.','Sixteen isolated stage fixtures exercise levels6/20 substitution on a captured map; level6 depth is synthetically4. Original1050:1e02 rewrites selected kind11 to3 at levels6 and20. Quest-room construction is not claimed.','Creature population skipped. Successful compact logical heap imports; rendering and allocation failures outside fixture.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),addedTraps=sum(t['addedTraps'] for t in traces),selectedEleven=sum(t['selectedEleven'] for t in traces),trapdoorSelection=selection)))
