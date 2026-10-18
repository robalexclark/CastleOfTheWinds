"""Native1090:07a4 dispatch and1090:0b9a Giant Bat wrapper; screen calls are logged."""
import contextlib,io,runpy,struct,hashlib,json,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
events=[];texts=[];wrapped=[]
def bat_hook(cpu,address,size,user):
 if address==segments[18]['address']+0xc12:wrapped.append(address)
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 presentation={segments[20]['address']+0x1418:6,segments[20]['address']+0x1326:6,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2}
 if address in presentation:
  sp=cpu.reg_read(UC_X86_REG_SP);n=presentation[address];events.append(dict(address=address,args=bytes(cpu.mem_read(0xd0000+sp+4,n)).hex()));ret(n);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=bat_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])},nextHandle=native['next_handle'])
code=segments[19]['original'];pointer=struct.unpack_from('<H',code,0xa96+54*2)[0];template=bytes(code[pointer:pointer+34+code[pointer+18]*4])
# The wrapper's gameplay draw is1058:0314(2); seed the state so the first value is0 or1 deterministically.
def draw(state):state=(state*69069+1)&0xffffffff;return (state>>16)*2>>16,state
def seed_for(value,skip=0):
 state=0x0f000000
 while True:
  if draw(state)[0]==value:
   if skip==0:return state
   skip-=1
  state+=1
seeds={1:seed_for(1),0:seed_for(0)}
definition=[segments[20]['original'][0x10e+i*4] for i in range(256)]
basemap=bytes(cpu.mem_read(0xd0000+0xce2,0x3000))
def passable(x,y):return 0<=x<64 and 0<=y<64 and definition[basemap[(y*64+x)*3]]&128
impassable={}
for y in range(64):
 for x in range(64):
  terrain=basemap[(y*64+x)*3]
  if not definition[terrain]&128:impassable[terrain]=impassable.get(terrain,0)+1
wall_terrain=max(impassable,key=impassable.get)
walled=(0,24,24)
for y in range(4,60):
 for x in range(4,60):
  if not passable(x,y):continue
  blocked=sum(not passable(x+dx,y+dy) for dx in (-1,0,1) for dy in (-1,0,1) if dx or dy)
  if blocked>walled[0]:walled=(blocked,x,y)
actors=[a['handle'] for a in result['actors'][:3]]
schedule=[(position,far,asleep,due,flit,scale) for position in ('own','wall','pocket') for far in (False,True) for asleep in (False,True) for due in (True,False) for flit in (True,False) for scale in (0,4)]
traces=[];mismatches=[]
for i,(position,far,asleep,due,flit,scale) in enumerate(schedule):
 actor=actors[i%3]
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 slot,n=native['heap'][actor];base=record(actor)
 raw=bytearray(template);raw[28:30]=base[28:30]
 if position=='own':y,x=base[22],base[23]
 else:
  y,x=walled[2],walled[1]
  if position=='pocket':
   for dx in (-1,0,1):
    for dy in (-1,0,1):
     if dx or dy:cpu.mem_write(0xd0000+0xce2+((y+dy)*64+(x+dx))*3,bytes((wall_terrain,0,0)))
 raw[22]=y;raw[23]=x;raw[10]=14 if asleep else 15;raw[11]=scale;raw[26]=7;roll=1000+i*37;struct.pack_into('<I',raw,14,roll)
 cpu.mem_write(0xd0000+slot,bytes(raw))
 px=(x+3 if x+3<64 else x-3) if far else (x+1 if x+1<64 else x-1)
 cpu.mem_write(0xd4d1c,bytes((y,px)));cpu.mem_write(0xd3cfa,struct.pack('<I',roll+(100 if due else 0)))
 cpu.mem_write(0xd4cfc,struct.pack('<H',1000));cpu.mem_write(0xd4eb2,struct.pack('<I',seed_for(1 if flit else 0,i)));cpu.mem_write(0xd4d28,bytes((i%31,)));cpu.mem_write(0xd0098,bytes(2))
 for r in range(11):cpu.mem_write(0xd4918+r*2,struct.pack('<h',(-1,0,1)[i%3]))
 before=snapshot();events=[];texts=[];wrapped.clear();call(19,0x7a4,[0,0,0,1,actor]);activity=cpu.reg_read(UC_X86_REG_AX);after=snapshot()
 expected=(not asleep) and due and (not far) and flit
 if bool(wrapped)!=expected:mismatches.append(dict(case=i,position=position,far=far,asleep=asleep,due=due,flit=flit,scale=scale,wrapped=bool(wrapped),expected=expected))
 moved=bytes.fromhex(before['records'][str(actor)])[22:24]!=bytes.fromhex(after['records'][str(actor)])[22:24]
 traces.append(dict(actor=actor,before=before,after=after,activity=activity,events=events,texts=texts,wrapped=bool(wrapped),moved=moved,scenario=dict(position=position,far=far,asleep=asleep,due=due,flit=flit,scale=scale,playerX=px,clock=roll)))
folder=root/'CastleOfTheWinds/evidence/ghidra'
with gzip.open(folder/'entity-giant-bat-episode-1.json.gz','wt') as output:output.write(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual1090:07a4 dispatch,1090:0b9a Giant Bat wrapper and the1090:0874/14b2/1b1a/18fe fallbacks on constructed level2; the live record self-handle at28 is retained for the18fe object reference.','Screen/presentation, sound, status and1628 draw predicate are shimmed;1058 text formatting executes and final display strings are logged.','Scenarios vary position coverage, adjacency, activation flags, due time and the gameplay RNG(2); wrapped/moved record the native branch and relocation taken. The pocket position walls all eight neighbours so the random step fails.']),separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(traces),wrapped=sum(t['wrapped'] for t in traces),wrappedMoved=sum(t['wrapped'] and t['moved'] for t in traces),wrappedHeld=sum(t['wrapped'] and not t['moved'] for t in traces),heldPositions=sorted({t['scenario']['position'] for t in traces if t['wrapped'] and not t['moved']}),fallback=sum(not t['wrapped'] for t in traces),withTexts=sum(bool(t['texts']) for t in traces),activity=sum(t['activity']!=0 for t in traces),walledCell=walled,wallTerrain=wall_terrain,mismatches=mismatches),indent=2))
