"""Native1090:07a4 dispatch,1090:0d76 Manticore spike prefix and the1090:2044 tailspikes execution; screen calls are logged."""
import contextlib,io,runpy,struct,hashlib,json,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
events=[];texts=[];spiked=[];forwarded=[];special=[]
def manticore_hook(cpu,address,size,user):
 if address==segments[20]['address']+0x1cc2:spiked.append(address)
 if address==segments[18]['address']+0x874:forwarded.append(address)
 if address==segments[18]['address']+0x1e62:special.append(address)
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 presentation={segments[20]['address']+0x1418:6,segments[20]['address']+0x1326:6,segments[20]['address']+0x1cc2:2,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2}
 if address in presentation:
  sp=cpu.reg_read(UC_X86_REG_SP);n=presentation[address];events.append(dict(address=address,args=bytes(cpu.mem_read(0xd0000+sp+4,n)).hex()));ret(n);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=manticore_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])},nextHandle=native['next_handle'])
code=segments[19]['original'];pointer=struct.unpack_from('<H',code,0xa96+55*2)[0];template=bytes(code[pointer:pointer+34+code[pointer+18]*4])
assert template[1]==55 and template[18]==2 and int.from_bytes(template[30:32],'little')==4 and int.from_bytes(template[8:10],'little')==0,template.hex()
assert segments[18]['original'][0xbd+55*18+4]==4
def draw(state,bound):state=(state*69069+1)&0xffffffff;return (state>>16)*bound>>16,state
def seed_for(seq):
 state=0x0f000000
 while True:
  s=state;ok=True
  for bound,value in seq:
   v,s=draw(s,bound)
   if v!=value:ok=False;break
  if ok:return state
  state+=1
definition=[segments[20]['original'][0x10e+i*4] for i in range(256)]
basemap=bytes(cpu.mem_read(0xd0000+0xce2,0x3000))
def passable(x,y):return 0<=x<64 and 0<=y<64 and definition[basemap[(y*64+x)*3]]&128
blocking={};impassable={}
for y in range(64):
 for x in range(64):
  terrain=basemap[(y*64+x)*3]
  if definition[terrain]&128:continue
  impassable[terrain]=impassable.get(terrain,0)+1
  if definition[terrain]&64:blocking[terrain]=blocking.get(terrain,0)+1
wall_terrain=max(blocking if blocking else impassable,key=(blocking if blocking else impassable).get)
walled=(0,24,24)
for y in range(4,60):
 for x in range(4,60):
  if not passable(x,y):continue
  blocked=sum(not passable(x+dx,y+dy) for dx in (-1,0,1) for dy in (-1,0,1) if dx or dy)
  if blocked>walled[0]:walled=(blocked,x,y)
actor=result['actors'][0]['handle']
steps={'near':1,'nearleft':-1,'far3':3,'far3left':-3,'range4':4}
def viewport(covers):
 if covers:
  cpu.mem_write(0xd3d84,struct.pack('<H',0));cpu.mem_write(0xd4dde,struct.pack('<H',63))
  cpu.mem_write(0xd4be8,struct.pack('<H',0));cpu.mem_write(0xd3cf6,struct.pack('<H',63))
 else:
  cpu.mem_write(0xd3d84,struct.pack('<H',0));cpu.mem_write(0xd4dde,struct.pack('<H',0))
  cpu.mem_write(0xd4be8,struct.pack('<H',0));cpu.mem_write(0xd3cf6,struct.pack('<H',0))
def setup(position,offset,flags,clock,counter):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 slot,n=native['heap'][actor];base=record(actor)
 raw=bytearray(template);raw[28:30]=base[28:30]
 if position=='own':y,x=base[22],base[23]
 else:
  y,x=walled[2],walled[1]
  for dx in (-1,0,1):
   for dy in (-1,0,1):
    if dx or dy:cpu.mem_write(0xd0000+0xce2+((y+dy)*64+(x+dx))*3,bytes((wall_terrain,0,0)))
 step=steps[offset];px=x+step if 0<=x+step<64 else x-step
 raw[22]=y;raw[23]=x;struct.pack_into('<H',raw,10,flags);raw[26]=7;struct.pack_into('<I',raw,14,clock);struct.pack_into('<H',raw,30,counter)
 cpu.mem_write(0xd0000+slot,bytes(raw));native['heap'][actor]=(slot,len(raw))
 cpu.mem_write(0xd4d1c,bytes((y,px)));cpu.mem_write(0xd4cfc,struct.pack('<H',1000))
 for r in range(11):cpu.mem_write(0xd4918+r*2,struct.pack('<h',-1))
 return y,x,px
def run(flags,clock,seed,viewport_covers,due):
 viewport(viewport_covers);cpu.mem_write(0xd3cfa,struct.pack('<I',clock+(100 if due else 0)));cpu.mem_write(0xd4eb2,struct.pack('<I',seed))
 cpu.mem_write(0xd4d28,bytes(0));cpu.mem_write(0xd0098,bytes(2))
 before=snapshot();events.clear();texts.clear();spiked.clear();forwarded.clear();special.clear()
 call(19,0x7a4,[0,0,0,1,actor]);activity=cpu.reg_read(UC_X86_REG_AX);after=snapshot()
 return before,after,activity
probes={}
for position in ('own','pocket'):
 for offset in ('near','nearleft','far3','far3left'):
  setup(position,offset,14,1000,4)
  run(14,1000,seed_for([(2,1),(3,1)]),True,True)
  probes[(position,offset)]=bool(spiked)
assert not special
schedule=[
 dict(position='own',offset='near',flags=14,due=True,viewport=True,counter=4,wake=1,spike=1),
 dict(position='own',offset='near',flags=14,due=True,viewport=True,counter=4,wake=1,spike=0),
 dict(position='own',offset='near',flags=14,due=True,viewport=True,counter=4,wake=0,spike=None),
 dict(position='own',offset='near',flags=0x8E,due=True,viewport=False,counter=4,wake=0,spike=None),
 dict(position='own',offset='near',flags=0x20E,due=True,viewport=True,counter=4,wake=None,spike=None),
 dict(position='own',offset='near',flags=15,due=True,viewport=False,counter=4,wake=None,spike=1),
 dict(position='own',offset='near',flags=0x8F,due=True,viewport=False,counter=4,wake=None,spike=1),
 dict(position='own',offset='near',flags=15,due=True,viewport=True,counter=4,wake=None,spike=0),
 dict(position='own',offset='nearleft',flags=15,due=True,viewport=True,counter=2,wake=None,spike=1),
 dict(position='own',offset='nearleft',flags=14,due=True,viewport=True,counter=4,wake=1,spike=1),
 dict(position='own',offset='far3',flags=15,due=True,viewport=True,counter=4,wake=None,spike=1),
 dict(position='own',offset='far3',flags=15,due=True,viewport=True,counter=4,wake=None,spike=0),
 dict(position='own',offset='far3',flags=15,due=True,viewport=True,counter=0,wake=None,spike=None),
 dict(position='own',offset='far3',flags=15,due=True,viewport=True,counter=1,wake=None,spike=1),
 dict(position='own',offset='far3',flags=15,due=False,viewport=True,counter=4,wake=None,spike=None),
 dict(position='own',offset='far3',flags=14,due=False,viewport=True,counter=4,wake=1,spike=1),
 dict(position='own',offset='far3',flags=0x8F,due=True,viewport=False,counter=2,wake=None,spike=1),
 dict(position='own',offset='far3left',flags=15,due=True,viewport=True,counter=4,wake=None,spike=1),
 dict(position='pocket',offset='far3',flags=15,due=True,viewport=True,counter=4,wake=None,spike=1),
 dict(position='pocket',offset='far3',flags=14,due=True,viewport=True,counter=4,wake=1,spike=1),
 dict(position='pocket',offset='far3left',flags=15,due=True,viewport=False,counter=4,wake=None,spike=1),
 dict(position='pocket',offset='near',flags=15,due=True,viewport=True,counter=4,wake=None,spike=1),
 dict(position='pocket',offset='nearleft',flags=14,due=True,viewport=True,counter=4,wake=1,spike=1),
 dict(position='own',offset='range4',flags=15,due=True,viewport=True,counter=4,wake=None,spike=None),
 dict(position='own',offset='range4',flags=14,due=True,viewport=True,counter=4,wake=1,spike=None),
]
def expected(case,problems):
 los=probes.get((case['position'],case['offset']),False)
 in_range=case['offset']!='range4'
 active=bool(case['flags']&1);seq=[]
 if (case['flags']&0x201)==0 and in_range and los:
  if case['wake'] is None:problems.append(dict(case=case,reason='wake target missing'));return dict(spiked=False,forwarded=False,activity0=True,seq=[])
  seq.append((2,case['wake']))
  if case['wake']:active=True
 if not (case['due'] and active):return dict(spiked=False,forwarded=False,activity0=True,seq=seq)
 if in_range and los and (case['viewport'] or (case['flags']&0x80)) and case['counter']!=0:
  if case['spike'] is None:problems.append(dict(case=case,reason='spike target missing'));return dict(spiked=False,forwarded=False,activity0=True,seq=seq)
  seq.append((3,case['spike']))
  if case['spike']:return dict(spiked=True,forwarded=False,activity0=False,seq=seq)
 return dict(spiked=False,forwarded=True,activity0=None,seq=seq)
traces=[];mismatches=[];problems=[]
for i,case in enumerate(schedule):
 exp=expected(case,problems)
 clock=1000+i*37
 setup(case['position'],case['offset'],case['flags'],clock,case['counter'])
 before,after,activity=run(case['flags'],clock,seed_for(exp['seq']),case['viewport'],case['due'])
 if bool(spiked)!=exp['spiked'] or bool(forwarded)!=exp['forwarded']:
  mismatches.append(dict(case=i,**case,spiked=bool(spiked),forwarded=bool(forwarded),expectedSpiked=exp['spiked'],expectedForwarded=exp['forwarded']))
 if exp['spiked'] and activity!=1:mismatches.append(dict(case=i,**case,reason='spike activity',activity=activity))
 if exp['activity0'] and activity!=0:mismatches.append(dict(case=i,**case,reason='clock gate activity',activity=activity))
 if special:mismatches.append(dict(case=i,**case,reason='1e62 entered'))
 record_before=bytes.fromhex(before['records'][str(actor)]);record_after=bytes.fromhex(after['records'][str(actor)])
 counter_ok=int.from_bytes(record_after[30:32],'little')==(case['counter']-1 if exp['spiked'] else case['counter'])
 if not counter_ok:mismatches.append(dict(case=i,**case,reason='word30 counter',after=int.from_bytes(record_after[30:32],'little')))
 traces.append(dict(actor=actor,before=before,after=after,activity=activity,events=events[:],texts=texts[:],spiked=bool(spiked),forwarded=bool(forwarded),
  moved=record_before[22:24]!=record_after[22:24],counterBefore=case['counter'],counterAfter=int.from_bytes(record_after[30:32],'little'),
  scenario=dict(position=case['position'],offset=case['offset'],distance=abs(steps[case['offset']]),flags=case['flags'],due=case['due'],viewport=case['viewport'],counter=case['counter'],wake=case['wake'],spike=case['spike'],playerY=int(before['data'][0x4d1c*2:0x4d1c*2+2],16),playerX=int(before['data'][0x4d1d*2:0x4d1d*2+2],16),los=probes.get((case['position'],case['offset']),False),clock=clock)))
if mismatches or problems:
 raise SystemExit(json.dumps(dict(mismatches=mismatches,problems=problems),indent=2))
folder=root/'CastleOfTheWinds/evidence/ghidra'
with gzip.open(folder/'entity-manticore-episode-1.json.gz','wt') as output:output.write(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual1090:07a4 dispatch,1090:0d76 Manticore prefix and the1090:2044 effect31 tailspikes execution on constructed level2; the live record self-handle at28 is retained for the1090:18fe object reference.','Screen/presentation, sound, status,1058:1628 draw predicate and the1090:1cc2 attack animation are shimmed;1058 text formatting executes and final display strings are logged.','Scenarios vary position coverage, player distance in and at the definition range, activation flags including0x80 and0x200, due time, viewport containment and the word30 counter; the gameplay RNG(2) wake and RNG(3) spike draws are seeded, spiked/forwarded record the native branches taken. The pocket position walls all eight neighbours.']),separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(traces),spiked=sum(t['spiked'] for t in traces),forwarded=sum(t['forwarded'] for t in traces),clockGated=sum(not t['spiked'] and not t['forwarded'] for t in traces),withTexts=sum(bool(t['texts']) for t in traces),activity=sum(t['activity']!=0 for t in traces),moved=sum(t['moved'] for t in traces),counterDecrements=sum(t['counterAfter']==t['counterBefore']-1 for t in traces),los={f'{a}/{b}':v for (a,b),v in probes.items()},walledCell=walled,wallTerrain=wall_terrain,mismatches=mismatches,problems=problems),indent=2))
