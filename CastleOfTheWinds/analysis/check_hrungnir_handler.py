"""Native1090:07a4 dispatch,1090:0cd6 Hrungnir routing and the forwarded1090:0874 turn; screen calls are logged."""
import contextlib,io,runpy,struct,hashlib,json,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
events=[];texts=[];entered0cd6=[];entered0874=[];entered1e62=[]
def hrun_hook(cpu,address,size,user):
 if address==segments[18]['address']+0xcd6:entered0cd6.append(address)
 if address==segments[18]['address']+0x874:entered0874.append(address)
 if address==segments[18]['address']+0x1e62:entered1e62.append(address)
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 presentation={segments[20]['address']+0x1418:6,segments[20]['address']+0x1326:6,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2}
 if address in presentation:
  sp=cpu.reg_read(UC_X86_REG_SP);n=presentation[address];events.append(dict(address=address,args=bytes(cpu.mem_read(0xd0000+sp+4,n)).hex()));ret(n);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=hrun_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])},nextHandle=native['next_handle'])
code=segments[19]['original'];pointer=struct.unpack_from('<H',code,0xa96+74*2)[0];template=bytes(code[pointer:pointer+34+code[pointer+18]*4])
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
# Hrungnir's0x3b descriptor marks it special, so a visible player at distance2+ can select the unrecovered
#1090:1e62 routine. States retained here keep the player adjacent (distance1) or behind the walled pocket
#(line of sight blocked), and every case asserts the native run never entered1e62.
contexts=[('own',False,False,True),('pocket',False,False,True),('pocket',True,False,True),('pocket',True,True,True),('own',False,False,False),('pocket',True,True,False)]
schedule=[(health,context) for health in ('wounded','full') for context in contexts]
traces=[];problems=[]
for i,(health,context) in enumerate(schedule):
 position,far,asleep,due=context
 actor=actors[i%3]
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 slot,n=native['heap'][actor];base=record(actor)
 raw=bytearray(template);raw[28:30]=base[28:30]
 if position=='own':y,x=base[22],base[23]
 else:
  y,x=walled[2],walled[1]
  for dx in (-1,0,1):
   for dy in (-1,0,1):
    if dx or dy:cpu.mem_write(0xd0000+0xce2+((y+dy)*64+(x+dx))*3,bytes((wall_terrain,0,0)))
 clock=0x40000000+i*0x10000+0x0bb8
 struct.pack_into('<H',raw,2,30 if health=='wounded' else 90);struct.pack_into('<H',raw,4,90)
 raw[10]=14 if asleep else 15;raw[11]=0;raw[22]=y;raw[23]=x;raw[26]=7
 struct.pack_into('<I',raw,14,(clock-100 if due else clock+100)&0xffffffff)
 cpu.mem_write(0xd0000+slot,bytes(raw));native['heap'][actor]=(slot,len(raw))
 px=(x+3 if x+3<64 else x-3) if far else (x+1 if x+1<64 else x-1)
 cpu.mem_write(0xd4d1c,bytes((y,px)));cpu.mem_write(0xd3cfa,struct.pack('<I',clock))
 cpu.mem_write(0xd4cfc,struct.pack('<H',1000))
 cpu.mem_write(0xd4eb2,struct.pack('<I',(0x9e3779b9*(i+1))&0xffffffff))
 cpu.mem_write(0xd4d28,bytes((i%31,)));cpu.mem_write(0xd0098,bytes(2))
 for r in range(11):cpu.mem_write(0xd4918+r*2,struct.pack('<h',(-1,0,1)[i%3]))
 before=snapshot();events=[];texts=[]
 entered0cd6.clear();entered0874.clear();entered1e62.clear()
 call(19,0x7a4,[0,0,0,1,actor]);activity=cpu.reg_read(UC_X86_REG_AX);after=snapshot()
 scenario=dict(position=position,health=health,asleep=asleep,far=far,due=due,playerX=px,clock=clock)
 if not entered0cd6:problems.append(dict(case=i,problem='dispatcher did not enter0cd6',**scenario))
 if not entered0874:problems.append(dict(case=i,problem='0cd6 mode1 did not forward to0874',**scenario))
 if entered1e62:problems.append(dict(case=i,problem='retained state entered the unrecovered1e62 routine',**scenario))
 moved=bytes.fromhex(before['records'][str(actor)])[22:24]!=bytes.fromhex(after['records'][str(actor)])[22:24]
 traces.append(dict(actor=actor,before=before,after=after,activity=activity,events=events,texts=texts,routed=bool(entered0cd6),forwarded=bool(entered0874),special=bool(entered1e62),moved=moved,scenario=scenario))
folder=root/'CastleOfTheWinds/evidence/ghidra'
with gzip.open(folder/'entity-hrungnir-episode-1.json.gz','wt') as output:output.write(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual1090:07a4 dispatch and1090:0cd6 mode1 routing to the unmodified1090:0874 turn on constructed level2; the live record self-handle at28 is retained for the18fe object reference.','Screen/presentation, sound, status and1628 draw predicate are shimmed;1058 text formatting executes and final display strings are logged.','Hrungnir owns the only special descriptor in this set (raw0x3b), so a visible player at distance2+ can select the unrecovered1090:1e62 routine; those states are excluded and every retained case asserts1e62 was not entered.','1090:0cd6 message modes2/3 (the byte0 0x10 unique-entity naming override) are not exercised: the connected caller only uses the turn mode1.','Scenarios keep the player adjacent or behind the walled pocket, varying wounded/full90 health, activation flags and clock due state; routed/forwarded record the native dispatch entry and fallthrough.']),separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(traces),routed=sum(t['routed'] for t in traces),forwarded=sum(t['forwarded'] for t in traces),special=sum(t['special'] for t in traces),moved=sum(t['moved'] for t in traces),withTexts=sum(bool(t['texts']) for t in traces),activity=sum(t['activity']!=0 for t in traces),walledCell=walled,problems=problems),indent=2))
