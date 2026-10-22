"""Actual0bb0 calendar rollover and creature spawning in generated and fixed level6/9/10–19 dungeon worlds."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_dungeon_item_population.py').read_text().split('memory=bytes')[0], 'check_dungeon_item_population.py', 'exec'))
messages=[]
def scheduler_hook(cpu,address,size,user):
 presentation={segments[20]['address']+0x1418:6,segments[20]['address']+0x1326:6,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2,segments[0]['address']+0x1e46:0}
 if address in presentation:ret(presentation[address]);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));raw=bytes(cpu.mem_read(0xd0000+p,1024));end=raw.find(b'\0')
  if end<0:raise ValueError('Native scheduler message exceeds its capture buffer.')
  messages.append(raw[:end].decode('latin-1'));ret(4);return
 dungeon_hook(cpu,address,size,user)
store_hook.__globals__['hook']=scheduler_hook
def scheduler_call(elapsed):
 # The level10 ten-hour cases exceed the generic one-million-instruction call budget.
 sentinel=segments[1]['address']+0xf000
 cpu.mem_write(0xde000,struct.pack('<HH',0xf000,segments[1]['address']>>4)+struct.pack('<2H',0,elapsed));cpu.reg_write(UC_X86_REG_SP,0xe000);cpu.reg_write(UC_X86_REG_BP,0xe800);cpu.reg_write(UC_X86_REG_CS,segments[11]['address']>>4)
 cpu.emu_start(segments[11]['address']+0xbb0,sentinel,count=20000000)
 assert cpu.reg_read(UC_X86_REG_CS)==segments[1]['address']>>4 and cpu.reg_read(UC_X86_REG_IP)==0xf000
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-item-population-episode-1.json.gz','rt') as f:worlds=json.load(f)['traces']
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==6)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/fixed-campaign-dungeons-episode-1.json.gz','rt') as f:
 for trace in json.load(f)['cases']:
  if trace['level']==9:worlds.append(dict(level=9,after=dict(data=trace['afterFull'],records=trace['records'],nextHandle=trace['nextHandle'])))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==10)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==11)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==12)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==13)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==14)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==15)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==16)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==17)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==18)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==19)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:worlds.extend(trace for trace in json.load(f)['traces'] if trace['level']==20)
traces=[]
for case,trace in enumerate(worlds):
 for mode in range(5 if trace['level'] in (9,10,11,12,13,14,15,16,17,18,19,20) else 4):
  state=trace['after'];data=bytearray.fromhex(state['data']);cpu.mem_write(0xd0000,bytes(data));native['heap'].clear();native['next_handle']=state['nextHandle']
  for h,raw in state['records'].items():
   handle=int(h);contents=bytes.fromhex(raw);p=struct.unpack_from('<H',data,handle)[0];native['heap'][handle]=(p,len(contents));cpu.mem_write(0xd0000+p,contents)
  if mode%2:
   handle=native['next_handle'];native['next_handle']+=2;p=space(6);native['heap'][handle]=(p,6);cpu.mem_write(0xd0000+handle,struct.pack('<H',p));cpu.mem_write(0xd0000+p,struct.pack('<3H',0,1,0));cpu.mem_write(0xd4eba,struct.pack('<H',handle))
  level=trace['level'];y,x=data[0x3d92+level*36:0x3d94+level*36];cpu.mem_write(0xd4d1c,bytes([y,x]));cpu.mem_write(0xd4c60,struct.pack('<H',case%4));cpu.mem_write(0xd4eb6,bytes([1,64 if case%2 else 0]));cpu.mem_write(0xd4cfc,struct.pack('<4H',100,200,3,10));cpu.mem_write(0xd4cf4,bytes(4));cpu.mem_write(0xd4d28,b'\x11')
  calendar=[bytes(7),bytes([7,0,5,9,11,4,9]),bytes([7,23,5,9,11,4,9]),bytes([7,0,0,9,11,4,9]),bytes(7)][mode];cpu.mem_write(0xd4c52,calendar)
  for offset in (0x504,0x506,0x4154,0x4de0,0x4ce6,0x4e1e):cpu.mem_write(0xd0000+offset,bytes(2))
  elapsed=36000 if mode==4 else 50
  messages.clear();before=snapshot();scheduler_call(elapsed);success=bool(cpu.reg_read(UC_X86_REG_AX));traces.append(dict(before=before,after=snapshot(),elapsed=elapsed,stop=False,success=success,messages=messages.copy()))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-scheduler-spawning-episode-1.json.gz','wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Entire0bb0 with calendar recovery/hour/day rollovers, real133a spawning, creation/loot/placement/registration and original second-spawn RNG. Message text is captured at1048:00ca; the Win16 message window and GDI/DC drawing are presentation shims.','96 levels3/4/5 item-stage cases use empty registries. Thirty-two level6 cases start from eight complete native constructor worlds; forty level9 cases start from eight complete fixed-campaign constructor worlds; forty cases each for levels10–20 start from eight complete native constructor worlds. Level10 has its definition9 room, level15 its definition22 room, levels17 and20 their fixed rooms, and levels11–14/16/18/19 follow the general path. Levels9–20 each include eight spawn-due cases at the native ten-minute-to-hour carry. Cases include scheduled actor turns, population, loot, placement and registration. Active effects/debuffs are absent. Stair transitions are checked separately by the Release session test; this fixture does not cover player interactions or rendered pixels.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces))))
