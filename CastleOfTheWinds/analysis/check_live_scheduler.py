"""Original0bb0 scheduling real default creatures through movement/melee and calendar cadence."""
import contextlib,io,runpy,struct,hashlib,json,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
def scheduler_hook(cpu,address,size,user):
 presentation={segments[20]['address']+0x1418:6,segments[20]['address']+0x1326:6,segments[9]['address']+0xf08:8,segments[9]['address']+0x1120:4,segments[9]['address']+0x298:4,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2,segments[0]['address']+0x1e46:0}
 if address in presentation:ret(presentation[address]);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=scheduler_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];actors=[a['handle'] for a in result['actors']]
def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
traces=[]
for i in range(218):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 base=0xfffffff0 if i>=216 else 0xffffefe0 if i%5==0 else 12345678;selected=actors[i%3]
 for actor in actors:
  pointer,n=native['heap'][actor];raw=bytearray(record(actor));raw[10]=15 if actor==selected else 14;raw[11]=0;struct.pack_into('<I',raw,14,base)
  if actor==selected:struct.pack_into('<HH',raw,2,100,150)
  cpu.mem_write(0xd0000+pointer,bytes(raw))
 raw=record(selected);player=(raw[22]+2,raw[23]) if i%3==0 else (raw[22],raw[23]+2);cpu.mem_write(0xd4d1c,bytes(player))
 variant=(i//18)%4;calendar=bytes((7,23,5,9,11,4,9)) if variant in (1,3) else bytes((0,0,0,0,0,4,9)) if variant==2 else bytes(7)
 cpu.mem_write(0xd4c52,calendar);cpu.mem_write(0xd3cfa,struct.pack('<I',base));cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+i*1234567)&0xffffffff));cpu.mem_write(0xd4cfc,struct.pack('<4H',1 if variant==3 else 1000,1200,3,10));cpu.mem_write(0xd4eb6,bytes((1,64 if i%2 else 0)));cpu.mem_write(0xd4d28,b'\x11');cpu.mem_write(0xd0330,struct.pack('<H',9));cpu.mem_write(0xd4cf4,bytes(4))
 for offset in (0x504,0x506,0x4154,0x4de0,0x4ce6,0x4e1e):cpu.mem_write(0xd0000+offset,bytes(2))
 elapsed=(25,50,100)[(i//3)%3];stop=(i//9)&1
 if i>=216:
  cpu.mem_write(0xd4eba,bytes(2));elapsed=1 if i==216 else 10;stop=1
  for o in result['objects']:
   if struct.unpack_from('<H',bytes.fromhex(o['hex']))[0]:
    p,_=native['heap'][o['handle']];cpu.mem_write(0xd0000+p,bytes(2))
 before=snapshot();call(12,0xbb0,[stop,elapsed]);success=cpu.reg_read(UC_X86_REG_AX);traces.append(dict(before=before,after=snapshot(),elapsed=elapsed,stop=bool(stop),success=bool(success)))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual0bb0,07a4/0874, movement/attacks, nearby detection, calendar recovery and clock normalization. Four constructed creatures, one initially active.','UI/sound/input-queue presentation shimmed; draw predicate1628 returns0. No active queues, attribute debuffs, spawning, player action dispatcher or browser appearance claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/live-scheduler-episode-1.json.gz','wt') as output:output.write(json.dumps(result,separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(traces),deaths=sum(bytes.fromhex(t['after']['data'])[0x4eb6]==4 for t in traces),clockNormalized=sum(struct.unpack_from('<I',bytes.fromhex(t['after']['data']),0x3cfa)[0]<10000 for t in traces)),indent=2))
