"""Original Phase Door destination selection: row sampling, occupied rejection and whole-map fallback."""
import contextlib,io,runpy,struct,json,gzip,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
code=bytes(cpu.mem_read(segments[20]['address'],0x2400));walk=next(i for i in range(103) if code[0x10e+i*4]&128);wall=next(i for i in range(103) if not code[0x10e+i*4]&128)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
for index,actor in [(1,1),(2,0)]:
 handle=0x5f00+index*2;pointer=0x5f20+index*8
 cpu.mem_write(0xd4960+index*2,struct.pack('<H',handle));cpu.mem_write(0xd0000+handle,struct.pack('<H',pointer));cpu.mem_write(0xd0000+pointer,struct.pack('<4H',actor,7,0,0))
traces=[]
for case in range(1536):
 width,height=(48,40) if case%4==2 else (3+rand(6),3+rand(6)) if case%4==1 else (16+rand(33),16+rand(25))
 px,py=(0,0) if case%4==2 else (rand(width),rand(height));raw=bytearray(height*192)
 for y in range(height):
  for x in range(width):raw[(y*64+x)*3:(y*64+x)*3+3]=bytes((wall if case%4==2 or rand(4)==0 else walk,0,rand(3)))
 if case%4==2:raw[(20*64+20)*3:(20*64+20)*3+3]=bytes((walk,0,0))
 else:
  x=(px+1)%width;raw[(py*64+x)*3:(py*64+x)*3+3]=bytes((walk,0,0))
 random=rand(1<<32);cpu.mem_write(0xd0ce2,bytes(raw));cpu.mem_write(0xd0480,struct.pack('<HH',height,width));cpu.mem_write(0xd4d1c,bytes((py,px)));cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 call(22,0x122c,[0x5e00,0x5e02,px,py]);point=struct.unpack('<2H',cpu.mem_read(0xd5e00,4));after=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0]
 assert point!=(px,py) and raw[(point[1]*64+point[0])*3]==walk and raw[(point[1]*64+point[0])*3+2]!=1
 traces.append(dict(width=width,height=height,origin=[px,py],map=raw.hex(),random=random,afterRandom=after,point=point))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/phase-destination-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),walk=walk,wall=wall,traces=traces,limits=['Actual122c/0a4a/0724/07e0/1178 and original RNG execute.1536 bounded maps with passable/wall terrain, actor versus floor-content object records, tiny maps forcing nine near samples, and384 empty-neighborhood whole-map fallbacks.','No fully blocked neighborhood with passable but permanently rejected occupants: native rejection can loop forever. No movement/cast/render integration claim.']),output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),fallbacks=384,walk=walk,wall=wall)))
