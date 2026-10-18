"""Original Light on actual town/farm worlds, followed by original whole fixed-terrain draw traces."""
import contextlib,io,runpy,struct,json,hashlib,sys
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_farm_story.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
def fixed_light_hook(cpu,address,size,user):
 if address in stubs and stubs[address]==(3,69):ret(2,1);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=fixed_light_hook
output=root/'CastleOfTheWinds/evidence/ghidra/lit-fixed-scenes';output.mkdir(exist_ok=True);states=[]
for level,entry,targets in [(1,0,[(10,39),(24,24),(42,31),(0,0)]),(0,2,[(13,17),(7,7),(18,6),(0,0)])]:
 if struct.unpack('<H',cpu.mem_read(0xd0096,2))[0]!=level:
  width,height=(27,28) if level==0 else (48,40)
  for offset,value in ((0x495e,width),(0x4d68,height),(0x3d84,0),(0x4be8,0),(0x4dde,width),(0x3cf6,height)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
  call(11,0x494,[0,entry,level])
 for index,(x,y) in enumerate(targets):
  before=bytes(cpu.mem_read(0xd0000,65536));call(22,0xcaa,[x,y]);raw=bytes(cpu.mem_read(0xd0000,65536));name=f'area{level}-{index}'
  snapshot=output/(name+'.bin');snapshot.write_bytes(raw)
  # Reuse the established isolated native renderer; preserve this world's heap/resources in its input snapshot.
  previous_args=sys.argv;sys.argv=['check_scene_graphics.py','--snapshot',str(snapshot),'--output',str(output/(name+'.json'))]+(['--first-area'] if level==1 else [])
  try:
   with contextlib.redirect_stdout(io.StringIO()):runpy.run_path(str(Path(__file__).with_name('check_scene_graphics.py')))
  finally:sys.argv=previous_args
  states.append(dict(level=level,before=before.hex(),after=raw.hex(),target=[x,y],draws=name+'.json'))
(output/'states.json').write_text(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=states,limits=['Actual0caa on current fixed worlds, then actual08c4 row-major normal-color terrain/icon/building composition; original asset selection/anchors execute.','Zero scroll, no actor/floor overlays, GDI/resources logged; no full03aa dirty/fog processing or actual Windows/browser pixels.']),separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(states)),indent=2))
