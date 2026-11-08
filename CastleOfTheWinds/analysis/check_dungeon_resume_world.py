"""Full native0714 return to generated levels with replenishment and actor catch-up."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_dungeon_item_population.py').read_text().split('memory=bytes')[0], 'check_dungeon_item_population.py', 'exec'))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-population-combined-episode-1.json.gz','rt') as f:original=json.load(f)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:constructor=json.load(f)
if constructor['sourceSha256']!=hashlib.sha256(source).hexdigest():raise ValueError('Dungeon constructor fixture source differs.')
original['traces'].extend(dict(level=10,after=trace['after']) for trace in constructor['traces'] if trace['level']==10)
original['traces'].extend(dict(level=11,after=trace['after']) for trace in constructor['traces'] if trace['level']==11)
original['traces'].extend(dict(level=12,after=trace['after']) for trace in constructor['traces'] if trace['level']==12)
for level in (13,14,15,16,17,18,19,20):original['traces'].extend(dict(level=level,after=trace['after']) for trace in constructor['traces'] if trace['level']==level)
traces=[]
clock_cases=[(0,100000),(1,360001),(100000,1),(0xffffffff,0xffffffff),(1,0xffffffff)]
for case,(trace,(saved,now)) in enumerate((trace,clocks) for trace in original['traces'] for clocks in clock_cases):
 state=trace['after'];data=bytearray.fromhex(state['data']);cpu.mem_write(0xd0000,bytes(data));native['heap'].clear();native['next_handle']=state['nextHandle']
 for h,raw in state['records'].items():
  handle=int(h);contents=bytes.fromhex(raw);pointer=struct.unpack_from('<H',data,handle)[0];native['heap'][handle]=(pointer,len(contents));cpu.mem_write(0xd0000+pointer,contents)
 cpu.mem_write(0xd3cfa,struct.pack('<I',now));cpu.mem_write(0xd4eb7,bytes([data[0x4eb7]&127]));cpu.mem_write(0xd4de0,bytes(2));cpu.mem_write(0xd0484,bytes(2))
 registry=struct.unpack_from('<H',data,0x4eba)[0];raw=record(registry);count=struct.unpack_from('<H',raw)[0]
 for j in range(count):
  actor=struct.unpack_from('<H',raw,4+j*2)[0];pointer,n=native['heap'][actor];cpu.mem_write(0xd0000+pointer+2,struct.pack('<h',-100+j))
 before=snapshot();call(11,0x714,[saved&65535,saved>>16,trace['level']]);after=snapshot()
 traces.append(dict(level=trace['level'],saved=saved,before=before,after=after))
source_state=next(trace['after'] for trace in original['traces'] if trace['level']==3)
for remaining,effect_type,ticks in ((5,0x8c,10),(20,0x8d,10)):
 data=bytearray.fromhex(source_state['data']);cpu.mem_write(0xd0000,bytes(data));native['heap'].clear();native['next_handle']=source_state['nextHandle']
 for h,raw in source_state['records'].items():
  handle=int(h);contents=bytes.fromhex(raw);pointer=struct.unpack_from('<H',data,handle)[0];native['heap'][handle]=(pointer,len(contents));cpu.mem_write(0xd0000+pointer,contents)
 registry=struct.unpack_from('<H',data,0x4eba)[0];raw=record(registry);actor=struct.unpack_from('<H',raw,4)[0]
 cpu.mem_write(0xd3cfa,struct.pack('<I',1+ticks*600));cpu.mem_write(0xd4eb7,bytes([data[0x4eb7]&127]));cpu.mem_write(0xd0484,bytes(2))
 for j in range(struct.unpack_from('<H',raw)[0]):
  target=struct.unpack_from('<H',raw,4+j*2)[0];pointer,n=native['heap'][target];cpu.mem_write(0xd0000+pointer+2,struct.pack('<h',-100+j))
 cpu.mem_write(0xd4de0,struct.pack('<5H',remaining,effect_type,actor,0xffce if effect_type==0x8d else 0,0))
 before=snapshot();call(11,0x714,[1,0,3]);after=snapshot()
 traces.append(dict(level=3,saved=1,effectCase=effect_type,before=before,after=after))
original_hook=store_hook.__globals__['hook']
def resume_hook(cpu,address,size,user):
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,pointer=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4))
  native_messages.append(bytes(cpu.mem_read(0xd0000+pointer,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 original_hook(cpu,address,size,user)
store_hook.__globals__['hook']=resume_hook
for parameter,branch in ((1,'quadrant'),(0,'whole-map')):
 data=bytearray.fromhex(source_state['data']);cpu.mem_write(0xd0000,bytes(data));native['heap'].clear();native['next_handle']=source_state['nextHandle']
 for h,raw in source_state['records'].items():
  handle=int(h);contents=bytes.fromhex(raw);pointer=struct.unpack_from('<H',data,handle)[0];native['heap'][handle]=(pointer,len(contents));cpu.mem_write(0xd0000+pointer,contents)
 cpu.mem_write(0xd3cfa,struct.pack('<I',6001));cpu.mem_write(0xd4eb7,bytes([data[0x4eb7]&127]));cpu.mem_write(0xd0484,bytes(2))
 cpu.mem_write(0xd4de0,struct.pack('<5H',5,0x3a,parameter,0x1234,0xabcd))
 native_messages=[]
 before=snapshot();call(11,0x714,[1,0,3]);after=snapshot()
 traces.append(dict(level=3,saved=1,effectCase=0x3a,parameter=parameter,branchId='world-resume-map-reveal-'+branch,messages=native_messages,before=before,after=after))
output_path=root/'CastleOfTheWinds/evidence/ghidra/dungeon-resume-world-episode-1.json.gz'
temp_path=output_path.with_name(output_path.name+'.tmp')
with gzip.open(temp_path,'wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Entire0714 type2 with real replenishment, species creation/loot, floor placement/registry and actor healing/clocks. Two level-three traces exercise active type0x8c expiry and type0x8d countdown through native1080:02e4/0332/070a. Two level-three branch-ID traces exercise type0x3a quadrant and whole-map reveal.','Generated levels3/4/5 and type2 levels10–20 at difficulties0..3; callback narration for earlier return traces is not captured. Compact successful heap shims; quests, Windows rendering and public dungeon input remain outside the fixture.']),f,separators=(',',':'))
temp_path.replace(output_path)
print(json.dumps(dict(cases=len(traces))))
