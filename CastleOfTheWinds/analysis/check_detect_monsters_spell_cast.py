"""Execute complete native spell-index-8 casts, including mana, timed effect and scheduler."""
import contextlib,copy,gzip,hashlib,io,json,runpy,struct
from pathlib import Path

root=Path(__file__).resolve().parents[2]
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_spell_animations.py')))
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
texts=[];prompted=0;proceed=True;reply=6
fallback_animation=animation_hook
def casting_hook(cpu,address,size,user):
 global prompted
 sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 if address==segments[11]['address']+0x1d72:
  assert struct.unpack('<3H',cpu.mem_read(args,6))==(4,0x3f4,0x3f5)
  prompted+=1;ret(8,reply);return
 if address==segments[9]['address']+0xca:
  mode,p=struct.unpack('<2H',cpu.mem_read(args,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 presentation={segments[20]['address']+0x1418:6,segments[9]['address']+0x57e:2,
     segments[0]['address']+0x1e2e:2,segments[0]['address']+0x1e46:0}
 if address in presentation:ret(presentation[address]);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 fallback_animation(cpu,address,size,user)
store_hook.__globals__['hook']=casting_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];traces=[]
for case in range(32):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 texts=[];prompted=0;proceed=case%2==1;reply=6 if proceed else 7
 level=(1,2,15,255)[case//8]
 mana=(0,1,2,32767)[case%4]
 if case%4==3:mana=-1
 seed=(0x12345678+case*0x1020304)&0xffffffff
 cpu.mem_write(0xd063e+8*12,b'\x01');cpu.mem_write(0xd0640+8*12,struct.pack('<h',300))
 cpu.mem_write(0xd4d04,struct.pack('<H',level));cpu.mem_write(0xd4d00,struct.pack('<h',mana))
 cpu.mem_write(0xd4eb6,b'\x01\0');cpu.mem_write(0xd4eb2,struct.pack('<I',seed))
 cpu.mem_write(0xd4ce6,b'\0\0');cpu.mem_write(0xd4e1e,bytes(10));cpu.mem_write(0xd4942,b'\0\0')
 # Existing Detect Monsters time can expire during the spell's 300-unit scheduler precharge.
 if case in (8,9,16,17,24,25,30,31):
  remaining=20 if case<16 else 400
  cpu.mem_write(0xd4942,b'\x01\0');cpu.mem_write(0xd4e1e,struct.pack('<5H',remaining,93,0xffff,0,0))
 actors=[]
 for index in range(1,256):
  obj=struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0]
  actor=struct.unpack_from('<H',record(obj))[0] if obj else 0
  if actor:
   actors.append(actor);p,_=native['heap'][actor];cpu.mem_write(0xd0000+p+10,b'\x0e\0')
 before=dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
 operations=[];clock_reads=0
 animation_state=fallback_animation.__globals__;animation_state.update(start=0,step=100,get_dc=True,region=True,operations=operations,clock_reads=0)
 call(22,0xe4,[8])
 after=dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
 trace=dict(before=before,after=after,proceed=proceed,prompted=prompted,texts=texts,level=level,mana=mana,seed=seed)
 traces.append(trace)
 assert cpu.reg_read(UC_X86_REG_SP)==0xe006
 assert (prompted>0)==(mana<1)
 assert len(texts)<8
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=[
 'Actual10a8:00e4/index8/01e0/1112, original mana RNG, Detect Monsters counter/expiry, 300-unit scheduler and complete native heap. Presentation imports are shimmed; active creature actions are disabled.',
 'Cases vary confirmation, cancellation, overdraw, level-based expiry, current Detect Monsters expiry and its duration boundary. No browser rasterization or full-campaign equivalence is claimed.'])
output=root/'CastleOfTheWinds/evidence/ghidra/detect-monsters-spell-cast-episode-1.json.gz'
with gzip.open(output,'wt') as stream:json.dump(result,stream,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),prompts=sum(t['prompted'] for t in traces),accepted=sum(t['proceed'] or not t['prompted'] for t in traces),texts=sorted({text for trace in traces for text in trace['texts']})),indent=2))
