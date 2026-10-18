"""Actual19ea room-lighting flood fill, bounded dark-room regions and partially lit seeds."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
traces=[];peak=0
def light_hook(cpu,address,size,user):
 global peak
 if segments[20]['address']+0x1a0a<=address<segments[20]['address']+0x1c42:
  bp=cpu.reg_read(UC_X86_REG_BP);pending=struct.unpack('<H',cpu.mem_read(0xd0000+bp-14,2))[0];assert pending<=20;peak=max(peak,pending)
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=light_hook
for case in range(256):
 width=8+rand(13);height=8+rand(13);x=1+rand(width-2);y=1+rand(height-2);pattern=case%4;raw=bytearray(height*192)
 for row in range(height):
  for col in range(width):
   tile=rand(105);flags=rand(256)&~36;index=rand(256)
   marked=pattern==0 or pattern==1 and rand(2) or pattern==2 and (col==x or row==y) or pattern==3 and col%4!=0 and row%4!=0
   if 0<row<height-1 and 0<col<width-1 and marked:flags|=32
   if case&16 and rand(8)==0:flags|=4
   offset=(row*64+col)*3;raw[offset:offset+3]=bytes((tile,flags,index))
 raw[(y*64+x)*3+1]|=32
 if not case&32:raw[(y*64+x)*3+1]&=251
 cpu.mem_write(0xd0ce2,bytes(raw));call(21,0x19ea,[x,y]);traces.append(dict(width=width,height=height,x=x,y=y,before=raw.hex(),after=bytes(cpu.mem_read(0xd0ce2,len(raw))).hex()))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,peakPendingSpans=peak,limits=['Actual19ea, original inline terrain marker table,256 bounded8..20 synthetic room shapes, existing flags/light and lit/dark seeds. Full map/padding bytes compared; no GDI calls or shimmed lighting predicates.','Unmarked outer border; original fixed20-span stack must not overflow. Whole Light ray/3x3/visibility/targeting/time handled separately.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/room-lighting-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces)),indent=2))
