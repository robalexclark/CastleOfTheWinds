"""Complete original Detect Objects and Detect Traps casts, prepaid scheduler interruption, overdraw, animation and reveal."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip,sys
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
trap_spell='--traps' in sys.argv
spell_index=9 if trap_spell else 1
trap_tiles=[tile for tile in range(256) if bytes(cpu.mem_read(segments[20]['address']+0x10f+tile*4,1))[0]==11] if trap_spell else []
if trap_spell: assert trap_tiles==[34,61,161]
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
 cpu.mem_write(0xd4d00,struct.pack('<h',mana));cpu.mem_write(0xd4cfc,struct.pack('<HH',1+case%3,40))
 if trap_spell:
  level=(4,20,45,72)[case//18];cpu.mem_write(0xd4d04,struct.pack('<H',level));cpu.mem_write(0xd063e+spell_index*12,bytes((max(1,3-level//4),)))
 else:cpu.mem_write(0xd064a,b'\x01');cpu.mem_write(0xd064c,struct.pack('<h',300))
 cpu.mem_write(0xd4eb6,b'\x01\0');cpu.mem_write(0xd00b6,b'\x01\0');cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+case*1234567)&0xffffffff))
 for offset in (0x504,0x506,0x4154,0x4de0,0x4ce6,0x4e1e):cpu.mem_write(0xd0000+offset,bytes(2))
 # First48 states keep creatures inactive; the final24 exercise real movement/melee after animation.
 actors=[]
 for index in range(1,256):
  obj=struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0]
  actor=struct.unpack_from('<H',record(obj))[0] if obj else 0
  if actor:
   actors.append(actor);p,_=native['heap'][actor];cpu.mem_write(0xd0000+p+10,b'\x0e\0')
 if trap_spell:
  px,py=cpu.mem_read(0xd4d1d,1)[0],cpu.mem_read(0xd4d1c,1)[0]
  width=struct.unpack('<H',cpu.mem_read(0xd0482,2))[0];height=struct.unpack('<H',cpu.mem_read(0xd0480,2))[0];used=set()
  for i,(distance,flags) in enumerate(((1,0x10),(10,0x12),(11,0x50),(20,0x92))):
   candidates=((px+distance,py),(px-distance,py),(px,py+distance),(px,py-distance))
   for x,y in candidates:
    if 0<=x<width and 0<=y<height and (x,y) not in used:
     cell=0xd0ce2+(y*64+x)*3
     object_index=cpu.mem_read(cell+2,1)[0];break
   else:raise AssertionError(f'no native map cell at distance {distance}')
   used.add((x,y));cpu.mem_write(cell,bytes((trap_tiles[(case+i)%len(trap_tiles)],flags,object_index)))
 if case>=48 and not trap_spell:
  actor=actors[(case-48)%3];p,_=native['heap'][actor];raw=record(actor)
  cpu.mem_write(0xd0000+p+10,b'\x0f\0');cpu.mem_write(0xd0000+p+14,bytes(cpu.mem_read(0xd3cfa,4)));cpu.mem_write(0xd4d1c,bytes((raw[22]+1+(case%2),raw[23])))
  cpu.mem_write(0xd4cfc,struct.pack('<HH',1000,1200))
 start=8639950 if case%2 else 0;step=25 if case%3 else 100;get_dc=True;region=True
 texts=[];operations=[];clock_reads=0;prompted=0
 def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
 animation_state=fallback_animation.__globals__;animation_state.update(start=start,step=step,get_dc=get_dc,region=region,operations=operations,clock_reads=0)
 before=snapshot();call(22,0xe4,[spell_index]);clock_reads=animation_state['clock_reads'];traces.append(dict(before=before,after=snapshot(),proceed=proceed,prompted=prompted,start=start,step=step,clockReads=clock_reads,texts=texts,operations=operations))
limits=['Actual10a8:00e4 cast, original mana RNG,1080:070a/118e overdraw, real prepaid stop-on-activity scheduler/calendar,2096 animation and full0f68 reveal. Deterministic animation clock and successful GDI imports.','UI/sound/input presentation shimmed; NPC draw predicate1628 returns0, spawning/active effect queues absent. Synthetic mana/Constitution states;24 casts include an active nearby original creature and real movement/melee. Arc GDI imports logged, clock deterministic; no full browser cast or campaign claim.']
output_name='detect-cast-episode-1.json.gz'
if trap_spell:
 limits=['Actual10a8:00e4/index9/01e0/1036 with original 300-unit cast, mana RNG, 2096 animation, terrain-category lookup, distance gate, far-trap RNG, map flag updates, native message and scheduler. Trap cells use the three category11 terrain IDs from the shipped segment table at 10a0:010f.','The four trap cells are synthetic placements on an otherwise original level2 map; all creatures are disabled. Presentation imports and the animation clock are shimmed; no native rasterization or full-campaign equivalence is claimed.']
 output_name='detect-traps-spell-cast-episode-1.json.gz'
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=limits)
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra'/output_name,'wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),texts=sorted({text for trace in traces for text in trace['texts']}),deaths=sum(bytes.fromhex(trace['after']['data'])[0x4eb6]==4 for trace in traces)),indent=2))
