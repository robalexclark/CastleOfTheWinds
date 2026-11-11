"""Complete original healing spell casts, animation, overdraw and real scheduler."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip,sys
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
medium_spell='--medium' in sys.argv
healing_spell='--healing' in sys.argv
major_spell='--major' in sys.argv
if sum((medium_spell, healing_spell, major_spell))>1:raise SystemExit('Choose one healing spell variant.')
spell_index=30 if healing_spell else 27 if major_spell else 14 if medium_spell else 0
output_name={0:'healing-cast-episode-1.json.gz',14:'heal-medium-cast-episode-1.json.gz',27:'heal-major-cast-episode-1.json.gz',30:'healing-spell-cast-episode-1.json.gz'}[spell_index]
spell_cost={0:1,14:3,27:7,30:7}[spell_index]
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
for case in range(72):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 mana=(1,0,-1,-5,32767,-32768)[case%6] if case<48 else 1;proceed=(case//6)%2==0 if case<48 else True;base=(4,20,45,72)[case//12] if case<48 else 45
 cpu.mem_write(0xd4cea,bytes((base,)));cpu.mem_write(0xd4cee,bytes((base,)))
 for offset in (0x4cf2,0x4cf6,0x4cfa):cpu.mem_write(0xd0000+offset,b'\0')
 cpu.mem_write(0xd4d00,struct.pack('<h',mana));cpu.mem_write(0xd063e+spell_index*12,bytes((spell_cost,)));cpu.mem_write(0xd0640+spell_index*12,struct.pack('<h',50))
 if spell_index in (14,30):
  health=(0,1,15,16,39,40,41,100,32767,65535)[case%10];maximum=(0,1,39,40,41,99,100,32767,65535)[(case//5)%9]
 else:health,maximum=1+case%3,40
 cpu.mem_write(0xd4cfc,struct.pack('<HH',health,maximum))
 cpu.mem_write(0xd4eb6,b'\x01\0');cpu.mem_write(0xd00b6,b'\x01\0');cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+case*1234567)&0xffffffff))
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
 start=8639950 if case%2 else 0;step=25 if case%3 else 100;get_dc=True;region=True
 texts=[];operations=[];clock_reads=0;prompted=0
 def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
 animation_state=fallback_animation.__globals__;animation_state.update(start=start,step=step,get_dc=get_dc,region=region,operations=operations,clock_reads=0)
 before=snapshot();call(22,0xe4,[spell_index]);clock_reads=animation_state['clock_reads'];traces.append(dict(before=before,after=snapshot(),proceed=proceed,prompted=prompted,start=start,step=step,clockReads=clock_reads,texts=texts,operations=operations))
limits=['Actual10a8:00e4 cast, original mana RNG,1080:070a/118e healing effect, real animation/RNG and scheduler/calendar. Deterministic animation clock and successful GDI imports.','UI/sound/input presentation shimmed; NPC draw predicate1628 returns0, spawning/active effect queues absent. Synthetic mana/Constitution states;24 casts include an active nearby original creature and real movement/melee. No full browser cast or campaign claim.']
if spell_index==14:limits.append('Spell index14 executes the shipped Heal Medium Wounds parameters (minimum16,40 percent); synthetic health/maximum-health states include unsigned and wrap boundaries.')
if spell_index==27:limits.append('Spell index27 executes the shipped Heal Major Wounds parameters (minimum24,60 percent); synthetic health/maximum-health states include unsigned and wrap boundaries.')
if spell_index==30:limits.append('Spell index30 executes the shipped Healing parameters (minimum32,100 percent); synthetic health/maximum-health states include unsigned and wrap boundaries.')
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=limits)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra'/output_name,'wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(spellIndex=spell_index,cases=len(traces),texts=sorted({text for trace in traces for text in trace['texts']}),deaths=sum(bytes.fromhex(trace['after']['data'])[0x4eb6]==4 for trace in traces)),indent=2))
