"""Native Episode I Sleep Monster entry, target/cancel and complete effect/scheduler."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
pauses=[];texts=[];prompted=0;proceed=True;cursor=(0,0);beeps=0;captures=[]
fallback_animation=animation_hook
def casting_hook(cpu,address,size,user):
 global prompted,beeps
 sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 if address==segments[0]['address']+0x1b7c:ret(2,1);return
 if address in stubs:
  module,ordinal=stubs[address]
  if module==3:
   if ordinal==17:
    p,seg=struct.unpack('<2H',cpu.mem_read(args,4));cpu.mem_write((seg<<4)+p,struct.pack('<2h',*cursor));ret(4,1);return
   if ordinal in (28,29):ret(6,1);return
   if ordinal==18:captures.append('set');ret(2,0);return
   if ordinal==19:captures.append('release');ret(0,1);return
   if ordinal==69:ret(2,1);return
   if ordinal==158:ret(4,1);return
   if ordinal==22:ret(2,0);return
   if ordinal==104:beeps+=1;ret(2,1);return
 if address==segments[11]['address']+0x1d72:
  assert struct.unpack('<3H',cpu.mem_read(args,6))==(4,0x3f4,0x3f5);prompted+=1;ret(8,6 if proceed else 7);return
 if address==segments[9]['address']+0xca:
  mode,p=struct.unpack('<2H',cpu.mem_read(args,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 presentation={segments[21]['address']+0x1602:10,segments[20]['address']+0x1418:6,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2,segments[0]['address']+0x1e46:0}
 if address in presentation:ret(presentation[address]);return
 if address==segments[21]['address']+0x1e5c:ret(0);return
 if address==segments[11]['address']+0x14ac:
  level=struct.unpack('<H',cpu.mem_read(0xd4d04,2))[0];table=bytes(cpu.mem_read(0xd063a,432));choices=[]
  for j in range(32):
   if table[j*12+2]>max(1,level//2):break
   if table[j*12+4]==255:choices.append(j)
  assert choices;choice=choices[(case+level)%len(choices)];pauses.append(dict(state=snapshot(),texts=texts.copy(),choice=choice))
  sp=cpu.reg_read(UC_X86_REG_SP)-6;cpu.mem_write(0xd0000+sp,struct.pack('<3H',0x14e9,segments[11]['address']>>4,choice));cpu.reg_write(UC_X86_REG_SP,sp);cpu.reg_write(UC_X86_REG_CS,segments[21]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 fallback_animation(cpu,address,size,user)
store_hook.__globals__['hook']=casting_hook
# Reuse the original pre-animation level2 memory, with no instruction emulation state retained from the animation fixtures.
traces=[]
for case in range(96):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 mana=(1,0,-1,-5,32767,-32768)[case%6] if case<48 else 1;proceed=(case//6)%2==0 if case<48 else True;base=(4,20,45,72)[case//12] if case<48 else 45
 cpu.mem_write(0xd4cea,bytes((base,)));cpu.mem_write(0xd4cee,bytes((base,)));cpu.mem_write(0xd063a+23*12+4,b'\x06')
 for offset in (0x4cf2,0x4cf6,0x4cfa):cpu.mem_write(0xd0000+offset,b'\0')
 cpu.mem_write(0xd4d00,struct.pack('<h',mana));cpu.mem_write(0xd4cfc,struct.pack('<HH',1+case%3,40));cpu.mem_write(0xd06da,b'\x03');cpu.mem_write(0xd06dc,struct.pack('<h',50))
 cpu.mem_write(0xd4eb6,struct.pack('<H',1|(0x4000 if case&1 else 0)));cpu.mem_write(0xd00b6,b'\x01\0');cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+case*1234567)&0xffffffff))
 for offset in (0x504,0x506,0x4154,0x4de0,0x4ce6,0x4e1e):cpu.mem_write(0xd0000+offset,bytes(2))
 # First48 states keep creatures inactive; the final24 exercise real movement/melee after animation.
 actors=[]
 for index in range(1,256):
  obj=struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0]
  actor=struct.unpack_from('<H',record(obj))[0] if obj else 0
  if actor:
   actors.append(actor);p,_=native['heap'][actor];cpu.mem_write(0xd0000+p+10,b'\x0e\0')
 if case>=48:
  actor=actors[(case-48)%3];p,_=native['heap'][actor];raw=record(actor)
  cpu.mem_write(0xd0000+p+10,b'\x0f\0');cpu.mem_write(0xd0000+p+14,bytes(cpu.mem_read(0xd3cfa,4)));cpu.mem_write(0xd4d1c,bytes((raw[22]+1+(case%2),raw[23])))
  cpu.mem_write(0xd4cfc,struct.pack('<HH',1000,1200))
 if case>=72:
  actor=actors[(case-48)%3];p,_=native['heap'][actor];raw=record(actor);cpu.mem_write(0xd0000+p+2,b'\x01\0');cpu.mem_write(0xd4d1c,bytes((raw[22]+1,raw[23])))
  call(12,0x12a4,[]);threshold=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16);cpu.mem_write(0xd4d06,struct.pack('<II',threshold-1,threshold-1))
 start=8639950 if case%2 else 0;step=25 if case%3 else 100;get_dc=True;region=True
 texts=[];operations=[];clock_reads=0;prompted=0;beeps=0;captures=[]
 cpu.mem_write(0xd3d72,struct.pack('<HH',0x1111,0x2222))
 cpu.mem_write(0xd412c,struct.pack('<HH',48*32,40*32));cursor=(cpu.mem_read(0xd4d1d,1)[0]*32+16,cpu.mem_read(0xd4d1c,1)[0]*32+16)
 def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
 animation_state=fallback_animation.__globals__;animation_state.update(start=start,step=step,get_dc=get_dc,region=region,operations=operations,clock_reads=0)
 cpu.mem_write(0xd05ae,b'\xff\xff');pauses=[];before=snapshot();call(22,0xe4,[23]);pending=snapshot();entry_texts=texts.copy();attempts=[]
 if struct.unpack('<H',cpu.mem_read(0xd0830,2))[0]==23:
  for point in ((-1,0),(1536,10),(0,-1),(10,1280)):
   cursor=point;texts=[];beeps=0;captures=[];call(22,0x332,[]);attempts.append(dict(cursor=cursor,after=snapshot(),beeps=beeps,captures=captures,texts=texts))
  raw_actor=record(actors[(case-48)%3] if case>=72 else actors[case%len(actors)]);target=(raw_actor[23],raw_actor[22]) if case>=72 or case%3 else (case%48,(case*7)%40);cursor=(target[0]*32+case%32,target[1]*32+case%32);texts=[];beeps=0;captures=[]
  if case<72 and case%4==0:call(8,0x4a4,[21]);target=None
  else:call(22,0x332,[])
 else:target=None;texts=[];beeps=0;captures=[]
 traces.append(dict(before=before,pending=pending,entryTexts=entry_texts,after=snapshot(),proceed=proceed,prompted=prompted,target=target,canceled=bool(attempts) and case<72 and case%4==0,pauses=pauses,invalid=attempts,texts=texts,beeps=beeps,captures=captures))

result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual00e4/01e0 Sleep Monster entry, mana/overdraw,07b4/0252 targeting state,0066 validation and0332/0808 completion followed by real scheduler. Cursor position/coordinate imports are deterministic and capture/cursor/beep/status boundaries logged.','Projectile1602 and UI/sound/input presentation shimmed; NPC draw predicate1628 returns0, spawning/active effect queues absent. Synthetic mana/Constitution states;24 extra forced lethal casts start just below the experience threshold and script the native eligible spell dialog.24 ordinary casts include an active nearby original creature and real movement/melee. Fullmap48x40 virtual client and viewport0; no full browser cast or campaign claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/sleep-monster-cast-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),texts=sorted({text for trace in traces for text in trace['texts']}),deaths=sum(bytes.fromhex(trace['after']['data'])[0x4eb6]==4 for trace in traces)),indent=2))
