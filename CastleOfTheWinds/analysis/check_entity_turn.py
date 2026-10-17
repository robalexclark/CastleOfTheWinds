"""Full native default mode1 handler with real perception/RNG/cost and explicit action-body shims."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
bases=[dict(handle=a['handle'],hex=record(a['handle']).hex()) for a in result['actors'][:3]]
routines=(0x14b2,0x153c,0x1564,0x1590,0x17c6,0x1e62,0x1fd8)
trace=[];draw=[]
def turn_hook(cpu,address,size,user):
 offset=address-segments[18]['address']
 if offset in routines:
  sp=cpu.reg_read(UC_X86_REG_SP);pointer=struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0]
  raw=bytearray(cpu.mem_read(0xd0000+pointer,38));assert raw[26]==0
  trace.append(offset);struct.pack_into('<I',raw,14,(struct.unpack_from('<I',raw,14)[0]+25)&0xffffffff);raw[23]^=1;raw[26]=7
  cpu.mem_write(0xd0000+pointer,bytes(raw));ret(2);return
 if address==segments[20]['address']+0x1418:
  sp=cpu.reg_read(UC_X86_REG_SP);x,y,pointer=struct.unpack('<3H',cpu.mem_read(0xd0000+sp+4,6));draw.extend((x,y));ret(6);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=turn_hook
for o,v in ((0x3d84,0),(0x4be8,0),(0x4dde,63),(0x3cf6,63)):cpu.mem_write(0xd0000+o,struct.pack('<H',v))
digest=hashlib.sha256();actions=0
for i in range(2048):
 base=bases[i%3];handle=base['handle'];raw=bytearray.fromhex(base['hex']);raw[10]=i&255;raw[11]=(i>>8)&7;raw[21]=255 if i%2==0 else 0;raw[22]=20;raw[23]=18+i%5;raw[24]=255 if i%2==0 else 20;raw[25]=20;raw[26]=99;struct.pack_into('<I',raw,14,1000-(i%4)*30)
 pointer,n=native['heap'][handle];cpu.mem_write(0xd0000+pointer,bytes(raw));cpu.mem_write(0xd3cfa,struct.pack('<I',1000));cpu.mem_write(0xd4eb2,struct.pack('<I',0x12345678+i));cpu.mem_write(0xd4d1c,bytes((20,20+i%3)))
 map=bytearray(b'\1\0\0'*4096);map[(20*64+20+i%3)*3+1]=4 if (i>>4)&1 else 0;cpu.mem_write(0xd0ce2,bytes(map))
 trace=[];draw=[];call(19,0x874,[0,0,0,1,handle]);activity=cpu.reg_read(UC_X86_REG_AX);assert len(draw)==2
 out=record(handle);digest.update(out);digest.update(cpu.mem_read(0xd4eb2,4));digest.update(struct.pack('<BH',activity,len(trace)))
 for routine in trace:digest.update(struct.pack('<H',routine))
 digest.update(bytes(draw));actions+=len(trace)
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=2048,bases=bases,actionCalls=actions,resultsSha256=digest.hexdigest(),limits=['Actual0874 mode1 with real distance, visibility, capability, RNG and scaled delay.','Action bodies are logged shims: advance entity clock25, XOR entity X with1, set byte26=7. Rendering logs original coordinates. No movement/attack-body or full gameplay parity claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-turn-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
