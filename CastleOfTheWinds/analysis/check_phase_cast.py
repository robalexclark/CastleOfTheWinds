"""Native Phase Door entry, original destination/relocation, visibility and scheduler."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
phases=[];texts=[];prompted=0;proceed=True
fallback_animation=animation_hook
def casting_hook(cpu,address,size,user):
 global prompted
 sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 if address==segments[21]['address']+0x3854:
  if struct.unpack('<H',cpu.mem_read(0xd00b6,2))[0] and cpu.mem_read(0xd4eb6,1)[0]==1:
   phases.append(dict(appear=struct.unpack('<H',cpu.mem_read(args,2))[0],data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])}))
  ret(2);return
 if address==segments[0]['address']+0x1b7c:ret(2,1);return
 if address in stubs:
  module,ordinal=stubs[address]
  if module==3:
   if ordinal==124:ret(2,1);return
   if ordinal==62:ret(8,0);return
   if ordinal==158:ret(4,1);return
   if ordinal==22:ret(2,0);return
 if address==segments[11]['address']+0x1d72:
  assert struct.unpack('<3H',cpu.mem_read(args,6))==(4,0x3f4,0x3f5);prompted+=1;ret(8,6 if proceed else 7);return
 if address==segments[9]['address']+0xca:
  mode,p=struct.unpack('<2H',cpu.mem_read(args,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 presentation={segments[20]['address']+0x1418:6,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2,segments[0]['address']+0x1e46:0}
 if address in presentation:ret(presentation[address]);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 fallback_animation(cpu,address,size,user)
store_hook.__globals__['hook']=casting_hook
# Reuse the original pre-animation level2 memory, with no instruction emulation state retained from the animation fixtures.
traces=[]
for case in range(72):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 mana=(1,0,-1,-5,32767,-32768)[case%6] if case<48 else 1;proceed=(case//6)%2==0 if case<48 else True;base=(4,20,45,72)[case//12] if case<48 else 45
 cpu.mem_write(0xd4cea,bytes((base,)));cpu.mem_write(0xd4cee,bytes((base,)))
 for offset in (0x4cf2,0x4cf6,0x4cfa):cpu.mem_write(0xd0000+offset,b'\0')
 cpu.mem_write(0xd4d00,struct.pack('<h',mana));cpu.mem_write(0xd4cfc,struct.pack('<HH',1+case%3,40));cpu.mem_write(0xd066e,b'\x01');cpu.mem_write(0xd0670,struct.pack('<h',50))
 cpu.mem_write(0xd4eb6,struct.pack('<H',1|(0x4000 if case&1 else 0)));cpu.mem_write(0xd00b6,b'\x01\0');cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+case*1234567)&0xffffffff))
 for offset in (0x504,0x506,0x4154,0x4de0,0x4ce6,0x4e1e):cpu.mem_write(0xd0000+offset,bytes(2))
 # First48 states keep creatures inactive; the final24 exercise real movement/melee after relocation.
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
 start=8639950 if case%2 else 0;step=25 if case%3 else 100;get_dc=True;region=True
 phases=[];texts=[];operations=[];clock_reads=0;prompted=0
 def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
 animation_state=fallback_animation.__globals__;animation_state.update(start=start,step=step,get_dc=get_dc,region=region,operations=operations,clock_reads=0)
 # Full-map zero-scroll client, as used by the public fixed-area interface.
 for offset,value in ((0x495e,48),(0x4d68,40),(0x3d84,0),(0x4be8,0),(0x4dde,48),(0x3cf6,40)):
  cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
 before=snapshot();call(22,0xe4,[4])
 traces.append(dict(before=before,after=snapshot(),proceed=proceed,prompted=prompted,texts=texts,phases=phases))

result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual00e4/01e0/11bc/122c/0780 Phase Door cast, real mana/Constitution, destination RNG, position/nearby/room reveal and scheduler.72 casts include24 active nearby creature states.','3854 pixel-copy presentation is a logging boundary;37cc has no RNG calls. Zero-scroll full-map view. No pixel/timing/browser/full campaign claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/phase-cast-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),deaths=sum(bytes.fromhex(trace['after']['data'])[0x4eb6]==4 for trace in traces)),indent=2))
