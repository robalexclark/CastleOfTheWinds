"""Native default adjacent turns, actual hit/damage and timing; UI presentation is logged."""
import contextlib,io,runpy,struct,hashlib,json,copy,gzip,argparse
parser=argparse.ArgumentParser();parser.add_argument("--lethal",action="store_true");parser.add_argument("--messages",action="store_true");parser.add_argument("--life-drain",action="store_true");options=parser.parse_args();lethal=options.lethal;life_drain=options.life_drain;messages=options.messages or life_drain
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
events=[];texts=[]
def melee_hook(cpu,address,size,user):
 if messages and address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 presentation={segments[20]['address']+0x1418:6,segments[20]['address']+0x1326:6,segments[9]['address']+0xf08:8,segments[9]['address']+0x1120:4,segments[9]['address']+0x298:4,segments[9]['address']+0x57e:2,segments[21]['address']+0x1e5c:0,segments[0]['address']+0x1e2e:2}
 if messages:
  for entry in (0xf08,0x1120,0x298):presentation.pop(segments[9]['address']+entry,None)
 if address in presentation:
  sp=cpu.reg_read(UC_X86_REG_SP);n=presentation[address];events.append(dict(address=address,args=bytes(cpu.mem_read(0xd0000+sp+4,n)).hex()));ret(n);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=melee_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
def snapshot():
 return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])},**(dict(nextHandle=native['next_handle']) if messages else {}))
traces=[];reproduced=[];actors=[a['handle'] for a in result['actors'][:3]]
# The message pass sweeps every1048:0f08 switch index (descriptor>>1) with1..3 repetitions; --life-drain fixes index8
# and varies native experience/level state, while the other passes stay on template descriptors.
life_cases=[(1,1000,10000,1,0,45,45,1000),(1,1000,10000,1,1,45,45,1000),(1,1000,10000,1,-1,45,45,1000),(3,230,1000,2,0,80,80,1000),(5,1000,100000,1,0,80,80,1000),(6,700,30000,1,0,80,80,1000),(6,700,30000,1,0,80,80,1),(1,25,10000,1,0,45,45,1000),(1,1000,100000,0,0,45,45,1000),(3,210,1000,1,0,20,20,1000),(3,210,1000,1,0,80,80,1000),(2,100,5000,1,0,45,45,1000)]
schedule=[(actors[i%3],8,1) for i in range(len(life_cases))] if life_drain else [(actor,index,repeats) for index in range(0x24) for repeats in (1,2,3) for actor in actors] if messages else [(actors[i%3],None,None) for i in range(192)]
# A trace stays in the recovered fixture only when the runtime reproduces every attack entry of its record: the
# 1048:0f08 dispatch narrates the index (the breath group23..27 builds its text inside1048:1016 and keeps refusing),
# and the actual1090:2710/2764 predicates choose the ordinary/immunity route, case0/1/2 slow-list arm for indices5..7,
# or recovered index8 life drain. The remaining switch arms go to the companion refusal fixture.
def switch_recovered(index):return 5<=index<=8
def runtime_reproduces(raw):
 for i in range(raw[18]):
  kind=raw[35+i*4];index=kind>>1
  if 23<=index<=27:return False
  call(19,0x2710,[index])
  if cpu.reg_read(UC_X86_REG_AX)!=0:continue
  if raw[34+i*4]&1:
   if not switch_recovered(index):return False
   continue
  call(19,0x2764,[index])
  if cpu.reg_read(UC_X86_REG_AX)!=0:continue
  if not switch_recovered(index):return False
 return True
for i,(actor,index,repeats) in enumerate(schedule):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 pointer,n=native['heap'][actor];raw=bytearray(record(actor));raw[10]=15;raw[11]=0 if life_drain else 4 if i%7==0 else 0;raw[21]=255
 if messages:raw[35]=(index<<1)|(raw[35]&1);raw[37]=(raw[37]&240)|repeats
 if life_drain:
  level,current,peak,factor,resistance,constitution,intelligence,health=life_cases[i]
  cpu.mem_write(0xd4d04,struct.pack('<H',level));cpu.mem_write(0xd4d06,struct.pack('<I',current));cpu.mem_write(0xd4d0a,struct.pack('<I',peak))
  cpu.mem_write(0xd4c60,struct.pack('<H',1));cpu.mem_write(0xd00ae,struct.pack('<H',0))
  cpu.mem_write(0xd4cee,bytes((constitution,)));cpu.mem_write(0xd4ced,bytes((intelligence,)))
  cpu.mem_write(0xd4cfc,struct.pack('<H',health));cpu.mem_write(0xd4cfe,struct.pack('<H',max(health,1000)))
  cpu.mem_write(0xd4d00,struct.pack('<H',100));cpu.mem_write(0xd4d02,struct.pack('<H',100))
  cpu.mem_write(0xd4eb6,b'\x01');cpu.mem_write(0xd4eb2,struct.pack('<I',0x12345678+i*1234567))
  for r in range(11):cpu.mem_write(0xd4918+r*2,struct.pack('<h',resistance))
  raw[34:38]=bytes((0,16,0xf0,(factor<<4)|1));cpu.mem_write(0xd0000+pointer,bytes(raw))
 clock=struct.unpack_from('<I',raw,14)[0];cost=50*raw[7]//raw[6];cpu.mem_write(0xd0000+pointer,bytes(raw));cpu.mem_write(0xd3cfa,struct.pack('<I',clock+cost));cpu.mem_write(0xd4d1c,bytes((raw[22],raw[23]+1)))
 if not life_drain:cpu.mem_write(0xd4cfc,struct.pack('<H',1+i%3 if lethal else 1000))
 cpu.mem_write(0xd4eb2,struct.pack('<I',0x12345678+i*1234567));cpu.mem_write(0xd4d28,bytes((i%31,)));cpu.mem_write(0xd0098,bytes(2))
 if not life_drain:
  for r in range(11):cpu.mem_write(0xd4918+r*2,struct.pack('<h',(-1,0,1)[i%3]))
 if messages:reproduced.append(runtime_reproduces(raw))
 before=snapshot();events=[];texts=[];call(19,0x874,[0,0,0,1,actor]);activity=cpu.reg_read(UC_X86_REG_AX);traces.append(dict(actor=actor,before=before,after=snapshot(),activity=activity,events=events,**(dict(texts=texts,descriptorIndex=index,repeats=repeats) if messages else {})))
folder=root/'CastleOfTheWinds/evidence/ghidra'
def write(name,subset,limits):
 with gzip.open(folder/name,'wt') as output:output.write(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=subset,limits=limits),separators=(',',':'))+'\n')
if messages:
 narrative=['Actual0874,1fd8,2044,21b4,224c,268a on constructed creatures; lethal fixture also runs original phase setter and death-reason formatter.' if lethal else 'Actual0874,1fd8,2044,21b4,224c,268a on constructed creatures. Health1000 avoids death.','Actual0f08/1120/0298 and1060 text formatting execute with1..3 repetitions; final display strings are logged. Sound/status/map presentation shimmed;1628 returns0.']
 if life_drain:write('entity-life-drain-melee-episode-1.json.gz',traces,['Actual0874,1fd8,2044,21b4,224c,268a with descriptor index8; player current and peak experience, level, health, mana, learned spell costs, RNG and native messages captured.','Status, sound and screen presentation are shimmed; native level-loss threshold, random stat reductions, phase4 transition and spell-cost update execute.'])
 else:
  write('entity-messages-lethal-melee-episode-1.json.gz' if lethal else 'entity-messages-melee-episode-1.json.gz',[t for t,r in zip(traces,reproduced) if r],narrative)
  if not lethal:write('entity-messages-unimplemented-episode-1.json.gz',[t for t,r in zip(traces,reproduced) if not r],narrative+['Descriptor indices and effect arms the actual1090:2710/2764 routing rejects; the runtime refuses these instead of approximating them.'])
else:write('entity-lethal-melee-episode-1.json.gz' if lethal else 'entity-melee-episode-1.json.gz',traces,['Actual0874,1fd8,2044,21b4,224c,268a on constructed creatures; lethal fixture also runs original phase setter and death-reason formatter.' if lethal else 'Actual0874,1fd8,2044,21b4,224c,268a on constructed creatures. Health1000 avoids death.','Sound/messages/status/map rendering are logged shims;1628 draw predicate returns0. Death from normal phase1 only; no phase2 menu restoration, player attack or Windows rendering claim.'])
print(json.dumps(dict(cases=len(traces),damaging=sum(bytes.fromhex(t['before']['data'])[0x4cfc:0x4cfe]!=bytes.fromhex(t['after']['data'])[0x4cfc:0x4cfe] for t in traces)),indent=2))
