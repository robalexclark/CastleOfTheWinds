"""Original dungeon room carving/initial lighting, two-tile clearance and ten-attempt placement."""
import contextlib,io,runpy,struct,json,gzip,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
traces=[]
for case in range(1024):
 width,height=12+rand(53),12+rand(53);rw,rh=1+rand(min(11,width-2)),1+rand(min(11,height-2));left,top=1+rand(width-rw-1),1+rand(height-rh-1)
 raw=bytearray(rand(256) for _ in range(height*192))
 for y in range(height):
  for x in range(width):raw[(y*64+x)*3]=0 if case%4==0 or case%4==1 and rand(64)!=0 else rand(5) if case%4==2 else (1 if x in (0,width-1) or y in (0,height-1) else 0)
 cpu.mem_write(0xd0ce2,bytes(raw));cpu.mem_write(0xd0480,struct.pack('<HH',height,width));random=rand(1<<32);cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 call(11,0xe30,[case,rw,rh,left,top]);carved=bytes(cpu.mem_read(0xd0ce2,len(raw)))
 call(11,0x1a88,[left+rw,top+rh,left,top]);lit=bytes(cpu.mem_read(0xd0ce2,len(raw)))
 testleft,testtop=1+rand(width-rw-1),1+rand(height-rh-1);call(11,0x164e,[rw,rh,testleft,testtop]);can=bool(cpu.reg_read(UC_X86_REG_AX))
 cpu.mem_write(0xd5e00,struct.pack('<HH',0x1234,0x5678));call(11,0x15e8,[rw,rh,0x5e00,0x5e02]);placed=bool(cpu.reg_read(UC_X86_REG_AX));point=struct.unpack('<2H',cpu.mem_read(0xd5e00,4));after=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0]
 assert bytes(cpu.mem_read(0xd0ce2,len(raw)))==lit
 traces.append(dict(width=width,height=height,roomWidth=rw,roomHeight=rh,left=left,top=top,before=raw.hex(),carved=carved.hex(),lit=lit.hex(),test=[testleft,testtop],canPlace=can,random=random,placed=placed,point=point,afterRandom=after))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-rooms-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual0e30 carving,1a88 initial lighting,164e clearance and15e8 placement with real RNG.1024 maps12..64, room dimensions1..11, varied flags/object bytes, padding and sparse/dense/border terrain.','Not complete room/corridor generation, population, loader or playable dungeons. Valid bounded room inputs; native out-of-map memory behavior excluded.']),output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),placements=sum(t['placed'] for t in traces))))
