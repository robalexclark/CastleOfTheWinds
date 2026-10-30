"""Capture Episode I Cold Ball primary, eight-cell splash and player damage paths."""
import contextlib,copy,gzip,hashlib,io,json,runpy,struct
from pathlib import Path

with contextlib.redirect_stdout(io.StringIO()): env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})

texts=[]
def cold_ball_hook(cpu,address,size,user):
 if address==segments[21]['address']+0x1602:ret(10);return
 if address in stubs:
  module,ordinal=stubs[address]
  if module==3 and ordinal==69:ret(2,1);return
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));assert mode in (0,1)
  texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 if address in (segments[20]['address']+0x1326,segments[20]['address']+0x1418):ret(6);return
 if address==segments[9]['address']+0x298:ret(4);return
 if address==segments[9]['address']+0x57e:ret(2);return
 if address==segments[21]['address']+0x1e5c:ret(0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=cold_ball_hook

memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
center=(19,23); offsets=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
actor_handles=[a['handle'] for a in result['actors']]
objects={struct.unpack_from('<H',bytes.fromhex(o['hex']))[0]:o['index'] for o in result['objects'] if struct.unpack_from('<H',bytes.fromhex(o['hex']))[0]}
actor_object={actor:objects[actor] for actor in actor_handles}
actor_initial={actor:bytes.fromhex(next(a['hex'] for a in result['actors'] if a['handle']==actor)) for actor in actor_handles}

def restore():
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle

def cell(x,y):return 0xce2+(y*64+x)*3

def isolate(actor=None,position=None,health=1000):
 raw=actor_initial[actor] if actor is not None else None
 for handle in actor_handles:
  initial=actor_initial[handle];old_x,old_y=initial[23],initial[22];old=cell(old_x,old_y);index=actor_object[handle]
  if cpu.mem_read(0xd0000+old+2,1)[0]==index:cpu.mem_write(0xd0000+old+2,b'\0')
 if actor is not None:
  pointer,_=native['heap'][actor];x,y=position;raw=bytearray(raw);raw[22]=y;raw[23]=x;struct.pack_into('<HH',raw,2,health,1000);raw[10]=142;raw[26]=0
  cpu.mem_write(0xd0000+pointer,bytes(raw));cpu.mem_write(0xd0000+cell(x,y)+2,bytes((actor_object[actor],)))
 # Tile1 is the observed passable floor; a wall here makes 13fe clip the target before the blast.
 cpu.mem_write(0xd0000+cell(*center),bytes((1,0,cpu.mem_read(0xd0000+cell(*center)+2,1)[0])))
 cpu.mem_write(0xd0000+cell(*center)+2,b'\0')
 for x in range(center[0]-5,center[0]):cpu.mem_write(0xd0000+cell(x,center[1]),bytes((1,0,cpu.mem_read(0xd0000+cell(x,center[1])+2,1)[0])))

def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})

traces=[]
for neighbor,(dx,dy) in enumerate(offsets,1):
 for health in (1000,1):
  restore();actor=actor_handles[(neighbor-1)%len(actor_handles)];pos=(center[0]+dx,center[1]+dy);isolate(actor,pos,health)
  cpu.mem_write(0xd4d1c,bytes((center[1],center[0]-5)));cpu.mem_write(0xd4cfc,struct.pack('<H',100));cpu.mem_write(0xd4d04,struct.pack('<H',29));cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+neighbor*0x10201+health)&0xffffffff))
  before=snapshot();texts=[];call(22,0x808,[center[0],center[1],4]);traces.append(dict(kind='neighbor',neighbor=neighbor,actor=actor,health=health,target=center,before=before,after=snapshot(),texts=texts))

# Exercise each player-adjacent cell at both ordinary and lethal health, with the native resistance table intact.
for neighbor,(dx,dy) in enumerate(offsets,1):
 for health in (100,1):
  restore();isolate();x,y=center[0]+dx,center[1]+dy
  cpu.mem_write(0xd4d1c,bytes((y,x)));cpu.mem_write(0xd4cfc,struct.pack('<H',health));cpu.mem_write(0xd4d04,struct.pack('<H',29));cpu.mem_write(0xd4eb2,struct.pack('<I',(0x87654321+neighbor*0x301)&0xffffffff))
  before=snapshot();texts=[];call(22,0x808,[center[0],center[1],4]);traces.append(dict(kind='player-splash',neighbor=neighbor,health=health,target=center,before=before,after=snapshot(),texts=texts))

# Match the primary target route for all recovered creature templates at nonlethal and one-health states.
template_code=segments[19]['original'];species_ids=[s for s in range(77) if struct.unpack_from('<H',template_code,0xa96+s*2)[0]]
actor=actor_handles[0];actor_index=actor_object[actor];pointer,_=native['heap'][actor];target=(center[0],center[1]);origin=(14,center[1])
species_traces=[]
for species_id in species_ids:
 for health in (1000,1):
  restore();isolate(actor,target,health);cpu.mem_write(0xd0000+cell(*target)+2,bytes((actor_index,)));raw=bytearray(record(actor));raw[1]=species_id;raw[10]=142;raw[11]=2;cpu.mem_write(0xd0000+pointer,bytes(raw))
  # For primary-target cases the player is five tiles away: under six means a guaranteed native hit without splash.
  cpu.mem_write(0xd4d1c,bytes((origin[1],origin[0])));cpu.mem_write(0xd4cfc,struct.pack('<H',100));cpu.mem_write(0xd4d04,struct.pack('<H',29));cpu.mem_write(0xd4eb2,struct.pack('<I',(0x31415926+species_id*0x10201+health)&0xffffffff))
  before=snapshot();texts=[];call(22,0x808,[target[0],target[1],4]);species_traces.append(dict(species=species_id,health=health,actor=actor,target=target,before=before,after=snapshot(),texts=texts))

payload=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,primarySpecies=species_ids,primaryTraces=species_traces,
 limits=['Original 10a8:0808 kind4 executes attack class2/strength16 on the primary tile, then eight ordered neighboring cells at strength8, then 1058:02d2 player proximity/resistance/damage. Direct calls isolate each neighbor and each player-adjacent direction; all-template primary cases reuse native-shaped actors.','Projectile drawing, OS/GDI imports, map/client setup, active-actor presentation, natural spell learning, browser rendering and general campaign interaction are outside these direct-effect traces.'])
path=root/'CastleOfTheWinds/evidence/ghidra/cold-ball-effect-episode-1.json.gz'
with gzip.open(path,'wt') as output:json.dump(payload,output,separators=(',',':'))
print(json.dumps(dict(neighborCases=len(traces)//2,playerSplashCases=sum(t['kind']=='player-splash' for t in traces),primarySpecies=len(species_ids),primaryCases=len(species_traces),texts=sorted({m for t in traces+species_traces for m in t['texts']})),indent=2))
