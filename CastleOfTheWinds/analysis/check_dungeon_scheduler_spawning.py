"""Actual0bb0 calendar rollover with real dungeon creature spawning, initially empty registry."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_dungeon_item_population.py').read_text().split('memory=bytes')[0], 'check_dungeon_item_population.py', 'exec'))
def scheduler_hook(cpu,address,size,user):
 presentation={segments[20]['address']+0x1418:6,segments[20]['address']+0x1326:6,segments[9]['address']+0xf08:8,segments[9]['address']+0x1120:4,segments[9]['address']+0x298:4,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2,segments[0]['address']+0x1e46:0}
 if address in presentation:ret(presentation[address]);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 dungeon_hook(cpu,address,size,user)
store_hook.__globals__['hook']=scheduler_hook
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-item-population-episode-1.json.gz','rt') as f:worlds=json.load(f)['traces']
traces=[]
for case,trace in enumerate(worlds):
 for mode in range(4):
  state=trace['after'];data=bytearray.fromhex(state['data']);cpu.mem_write(0xd0000,bytes(data));native['heap'].clear();native['next_handle']=state['nextHandle']
  for h,raw in state['records'].items():
   handle=int(h);contents=bytes.fromhex(raw);p=struct.unpack_from('<H',data,handle)[0];native['heap'][handle]=(p,len(contents));cpu.mem_write(0xd0000+p,contents)
  if mode%2:
   handle=native['next_handle'];native['next_handle']+=2;p=space(6);native['heap'][handle]=(p,6);cpu.mem_write(0xd0000+handle,struct.pack('<H',p));cpu.mem_write(0xd0000+p,struct.pack('<3H',0,1,0));cpu.mem_write(0xd4eba,struct.pack('<H',handle))
  level=trace['level'];y,x=data[0x3d92+level*36:0x3d94+level*36];cpu.mem_write(0xd4d1c,bytes([y,x]));cpu.mem_write(0xd4c60,struct.pack('<H',case%4));cpu.mem_write(0xd4eb6,bytes([1,64 if case%2 else 0]));cpu.mem_write(0xd4cfc,struct.pack('<4H',100,200,3,10));cpu.mem_write(0xd4cf4,bytes(4));cpu.mem_write(0xd4d28,b'\x11')
  calendar=[bytes(7),bytes([7,0,5,9,11,4,9]),bytes([7,23,5,9,11,4,9]),bytes([7,0,0,9,11,4,9])][mode];cpu.mem_write(0xd4c52,calendar)
  for offset in (0x504,0x506,0x4154,0x4de0,0x4ce6,0x4e1e):cpu.mem_write(0xd0000+offset,bytes(2))
  before=snapshot();call(12,0xbb0,[0,50]);success=bool(cpu.reg_read(UC_X86_REG_AX));traces.append(dict(before=before,after=snapshot(),elapsed=50,stop=False,success=success))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-scheduler-spawning-episode-1.json.gz','wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Entire0bb0 with calendar recovery/hour/day rollovers, real133a spawning, creation/loot/placement/registration and original second-spawn RNG.','Generated3/4/5 item-stage worlds, initially absent/empty entity registry, no active effects/debuffs. Existing creature AI is not exercised; UI imports/predicate shimmed. No public dungeon gameplay or rendered pixels.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces))))
