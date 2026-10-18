"""Complete native Light effect: ray clipping,3x3 lighting, room fill and player-region reveal."""
import contextlib,io,runpy,struct,json,hashlib,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
seed=0x12345678
peak=0
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
def light_effect_hook(cpu,address,size,user):
 global peak
 ranges=((0x1a0a,0x1c42),(0x1785,0x19d0))
 if any(segments[20]['address']+a<=address<segments[20]['address']+b for a,b in ranges):
  bp=cpu.reg_read(UC_X86_REG_BP);pending=struct.unpack('<H',cpu.mem_read(0xd0000+bp-14,2))[0]
  # Reveal initializes its count after1785; inspect only its loop body.
  if address>=segments[20]['address']+0x17c8:assert pending<=20,(case,hex(address-segments[20]['address']),pending,hex(bp));peak=max(peak,pending)
 if address in stubs and stubs[address]==(3,69):ret(2,1);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=light_effect_hook
traces=[]
for case in range(256):
 width=8+rand(13);height=8+rand(13);room=case%4 in (1,2);x=1+rand(width-2) if room else rand(width);y=1+rand(height-2) if room else rand(height)
 px=0 if case%4==2 else 1+rand(width-2);py=rand(height) if case%4==2 else 1+rand(height-2);raw=bytearray(height*192)
 for row in range(height):
  for col in range(width):
   tile=1 if room else rand(105);flags=32 if room and 0<col<width-1 and 0<row<height-1 else 0 if room else rand(256)&~40
   if room and case&16 and col<width//2 and row<height//2:flags|=4
   raw[(row*64+col)*3:(row*64+col)*3+3]=bytes((tile,flags,rand(256)))
 cpu.mem_write(0xd0ce2,bytes(raw));cpu.mem_write(0xd0480,struct.pack('<HH',height,width));cpu.mem_write(0xd4d1c,bytes((py,px)))
 call(22,0xcaa,[x,y]);traces.append(dict(width=width,height=height,target=[x,y],player=[px,py],before=raw.hex(),after=bytes(cpu.mem_read(0xd0ce2,len(raw))).hex()))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,peakPendingSpans=peak,limits=['Actual0caa,13fe(mode0),2236/2260,19ea and1776 execute; only cursor/invalidation imports shimmed.256 bounded8..20 maps, original tile values0..104, full3x3/room/player-inside/outside and coherent rectangular partially lit states.','Closed room borders and coherent partial-light rectangles keep these whole-effect cases inside the original fixed20-span stacks (asserted); fragmented lighting is covered by the separate room-lighting oracle. No cast entry/target acquisition/scheduler/browser appearance claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/light-effect-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),peakPendingSpans=peak),indent=2))
