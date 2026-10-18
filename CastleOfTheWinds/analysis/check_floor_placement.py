"""Original04f4 floor selection: random starting tile, cyclic scan, object/player exclusions and failure."""
import contextlib,io,runpy,struct,json,gzip,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
for index in range(1,4):
 handle=0x5f00+index*2;pointer=0x5f20+index*8;native['heap'][handle]=(pointer,8)
 cpu.mem_write(0xd0000+handle,struct.pack('<H',pointer));cpu.mem_write(0xd4960+index*2,struct.pack('<H',handle));cpu.mem_write(0xd0000+pointer,struct.pack('<4H',index&1,index&2,0,0))
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
traces=[]
for case in range(1024):
 width,height=1+rand(64),1+rand(64);raw=bytearray(rand(256) for _ in range(height*192));player=(rand(64),rand(64));mode=case%16;random=rand(1<<32)
 for y in range(height):
  for x in range(width):raw[(y*64+x)*3]=0 if case%16==0 else rand(5);raw[(y*64+x)*3+2]=rand(4)
 cpu.mem_write(0xd0ce2,bytes(raw));cpu.mem_write(0xd0480,struct.pack('<HH',height,width));cpu.mem_write(0xd4d1c,bytes((player[1],player[0])));cpu.mem_write(0xd4eb2,struct.pack('<I',random));cpu.mem_write(0xd5e00,struct.pack('<HH',0x1234,0x5678))
 call(12,0x4f4,[mode,0x5e00,0x5e02]);success=bool(cpu.reg_read(UC_X86_REG_AX));point=struct.unpack('<2H',cpu.mem_read(0xd5e00,4));after=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0];assert bytes(cpu.mem_read(0xd0ce2,len(raw)))==raw
 traces.append(dict(width=width,height=height,map=raw.hex(),player=player,mode=mode,random=random,success=success,point=point,afterRandom=after))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/floor-placement-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual1058:04f4 and RNG with successful object-lock shims.1024 maps1..64, modes0..15, terrain1/2 predicate, actor/contents/player rejection, cyclic scan and no-floor failure; all map bytes unchanged.','Synthetic map/object/player states isolate selection. No generation, population, loader or source allocation failure claim.']),output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),successes=sum(t['success'] for t in traces))))
