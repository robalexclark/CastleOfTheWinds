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
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-resume-world-episode-1.json.gz','wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Entire0714 type2 with real replenishment, species creation/loot, floor placement/registry and all actor healing/clocks.','Generated levels3/4/5 and type2 levels10–20 at difficulties0..3, empty local effect countdown, compact successful heap shims. No active local expiry, quests, Windows rendering or public dungeon input.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces))))
