"""Execute farm story dispatch/window setup, object cleanup and level-cache return/revisit."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_fixed_area_transition.py')), init_globals={'DEVELOPMENT_SETUP': globals().get('DEVELOPMENT_SETUP')})
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
resource=next(r for r in json.loads((root/'CastleOfTheWinds/recovered/episode-1/manifest.json').read_text())['Resources'] if r['Type']=='custom-260' and r['Name']=='1');storyraw=source[resource['Offset']:resource['Offset']+resource['Length']];cpu.mem_write(0xe0000,storyraw+b'\0');enabled=[]
def story_hook(cpu,address,size,user):
 if address in stubs:
  module,ordinal=stubs[address];sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
  if module==1:
   if ordinal==60:
    t,ts,i,ins,m=struct.unpack('<5H',cpu.mem_read(args,10));assert (t,ts,i,ins)==(260,0,1,0);ret(10,0x7777);return
   if ordinal==61:ret(4,0x7778);return
   if ordinal==62:ret(2,0);cpu.reg_write(UC_X86_REG_DX,0xe000);return
   if ordinal==19 and struct.unpack('<H',cpu.mem_read(args,2))[0]==0x7778:ret(2,1);return
  if module==3:
   if ordinal==66:ret(2,0);return
   if ordinal==41:ret(30,0x7779);return
   if ordinal==34:enabled.append(struct.unpack('<2H',cpu.mem_read(args,4))[0]);ret(4,1);return
   if ordinal==124:ret(2,1);return
 transition_hook(cpu,address,size,user)
store_hook.__globals__['hook']=story_hook;cpu.mem_write(0xd4d1c,bytes((31,42)));call(18,0xb70,[]);assert enabled==[0]
traces=[]
def capture(name):
 digest=hashlib.sha256()
 for offset,n in [(0x96,2),(0x480,4),(0xce2,0x3000),(0x4960,512),(0x4d1c,4),(0x4de0,10),(0x4eb6,2),(0x522,140),(0x4d2e,16)]:digest.update(cpu.mem_read(0xd0000+offset,n))
 for handle,(pointer,n) in sorted(native['heap'].items()):
  b=bytes(cpu.mem_read(0xd0000+pointer,n));digest.update(struct.pack('<HH',handle,n)+b)
 traces.append(dict(name=name,sha256=digest.hexdigest(),freeObjectHandle=struct.unpack('<H',cpu.mem_read(0xd4960,2))[0],history=bytes(cpu.mem_read(0xd4d2e,16)).hex()))
capture('story')
for level,entry,width,height in [(0,2,27,28),(1,0,48,40)]:
 for offset,value in ((0x495e,width),(0x4d68,height),(0x3d84,0),(0x4be8,0),(0x4dde,width),(0x3cf6,height)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
 call(11,0x494,[0,entry,level]);capture('return' if level==0 else 'revisit')
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual dispatcher story9,1aee history/resource/text setup, one-shot event clearing/empty-object removal and subsequent0494 cache return/revisit execute.','Successful resource/CreateWindow/EnableWindow boundaries (actualCreateWindow30-byte purge from callsite, overriding erroneous34-byte XML) with GetDC0 fallback. No native child-window message pump, story close procedure, original drawing or browser UI equivalence is claimed.'])
if __name__ == '__main__':
 (root/'CastleOfTheWinds/evidence/ghidra/farm-story-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
