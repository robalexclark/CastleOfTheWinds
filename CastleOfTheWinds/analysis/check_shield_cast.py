"""Complete original Shield casting, stack limit, overdraw, animation, expiry and scheduler."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
texts=[];prompted=0;proceed=True
fallback_animation=animation_hook
def casting_hook(cpu,address,size,user):
 global prompted
 sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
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
for case in range(96):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 mana=(1,0,-5,32767)[case//8%4];proceed=(case//32)%2==0;base=4 if case<64 else 45;layers=case%8
 cpu.mem_write(0xd4cea,bytes((base,)));cpu.mem_write(0xd4cee,bytes((base,)))
 for offset in (0x4cf2,0x4cf6,0x4cfa):cpu.mem_write(0xd0000+offset,b'\0')
 cpu.mem_write(0xd4d00,struct.pack('<h',mana));cpu.mem_write(0xd4cfc,struct.pack('<HH',1+case%3,40));cpu.mem_write(0xd067a,b'\x01');cpu.mem_write(0xd067c,struct.pack('<h',50))
 cpu.mem_write(0xd4eb6,b'\x01\0');cpu.mem_write(0xd00b6,b'\x01\0');cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+case*1234567)&0xffffffff))
 for offset in (0x504,0x506,0x4154,0x4de0,0x4ce6,0x4e1e):cpu.mem_write(0xd0000+offset,bytes(2))
 # First64 states keep creatures inactive; the final32 exercise real movement/melee after animation.
 actors=[]
 for index in range(1,256):
  obj=struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0]
  actor=struct.unpack_from('<H',record(obj))[0] if obj else 0
  if actor:
   actors.append(actor);p,_=native['heap'][actor];cpu.mem_write(0xd0000+p+10,b'\x0e\0')
 if case>=64:
  actor=actors[(case-48)%3];p,_=native['heap'][actor];raw=record(actor)
  cpu.mem_write(0xd0000+p+10,b'\x0f\0');cpu.mem_write(0xd0000+p+14,bytes(cpu.mem_read(0xd3cfa,4)));cpu.mem_write(0xd4d1c,bytes((raw[22]+1+(case%2),raw[23])))
  cpu.mem_write(0xd4cfc,struct.pack('<HH',1000,1200))
 for layer in range(layers):
  call(17,0,[0,0,65530,3,(1,11,3,11,7,1,20)[layer],0x4ce6,0x4e1e])
 defense=struct.unpack('<H',cpu.mem_read(0xd4d0e,2))[0];cpu.mem_write(0xd4d0e,struct.pack('<H',(defense+layers*6)&65535))
 cpu.mem_write(0xd4c52,bytes((0,0,0,0,11 if case&1 else 0,4,9)))
 start=8639950 if case%2 else 0;step=25 if case%3 else 100;get_dc=True;region=True
 texts=[];operations=[];clock_reads=0;prompted=0
 def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])},nextHandle=native['next_handle'])
 animation_state=fallback_animation.__globals__;animation_state.update(start=start,step=step,get_dc=get_dc,region=region,operations=operations,clock_reads=0)
 before=snapshot();call(22,0xe4,[5]);clock_reads=animation_state['clock_reads'];traces.append(dict(layers=layers,before=before,after=snapshot(),proceed=proceed,prompted=prompted,start=start,step=step,clockReads=clock_reads,texts=texts,operations=operations))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual10a8:00e4 Shield cast,0e90 limit/bonus, original mana RNG/Constitution overdraw,228a animation and original expiry queue/scheduler/calendar. Deterministic animation clock and successful GDI imports.','UI/sound/input presentation shimmed; NPC draw predicate1628 returns0, spawning/non-Shield effect queues absent.0..7 existing Shield layers, synthetic mana/Constitution/calendar states;32 casts include an active nearby original creature and real movement/melee. No full browser cast or campaign claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/shield-cast-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),texts=sorted({text for trace in traces for text in trace['texts']}),deaths=sum(bytes.fromhex(trace['after']['data'])[0x4eb6]==4 for trace in traces)),indent=2))
