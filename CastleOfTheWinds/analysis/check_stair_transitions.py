"""Complete native companion transfer, old-world cache/free and destination revisits."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
ranges=[(0x96,2),(0x480,4),(0xce2,0x3000),(0x4960,512),(0x4d1c,4),(0x4de0,10),(0x4eb6,2),(0x522,140),(0x4d2e,16),(0x4eba,2),(0x4eb2,4),(0x3cfa,4)]
selected=0
def companion_hook(cpu,address,size,user):
 global selected
 if address==segments[10]['address']+0x494:
  sp=cpu.reg_read(UC_X86_REG_SP);selected=struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0]
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=companion_hook

def capture(level,entry,elapsed,transfer):
 digest=hashlib.sha256()
 for offset,n in ranges:digest.update(cpu.mem_read(0xd0000+offset,n))
 for h,(p,n) in sorted(native['heap'].items()):digest.update(struct.pack('<HH',h,n)+cpu.mem_read(0xd0000+p,n))
 return dict(level=level,entry=entry,elapsed=elapsed,transfer=transfer,selected=selected,sha256=digest.hexdigest(),records={str(h):record(h).hex() for h in sorted(native['heap'])},data=bytes(cpu.mem_read(0xd0000,65536)).hex())
traces=[capture(2,0,0,False)]
for level,elapsed,transfer in [(1,0,True),(2,6000,False),(1,6000,False),(2,0,True),(1,6000,False)]:
 clock=struct.unpack('<I',cpu.mem_read(0xd3cfa,4))[0];cpu.mem_write(0xd3cfa,struct.pack('<I',clock+elapsed));selected=0
 if transfer:
  data=bytes(cpu.mem_read(0xd0000,65536));matches=[]
  for i in range(1,256):
   obj=struct.unpack_from('<H',data,0x4960+i*2)[0]
   if not obj:continue
   actor=struct.unpack_from('<H',record(obj))[0]
   if actor and record(actor)[1]==7:matches.append(actor)
  assert len(matches)==1;actor=matches[0];entity=record(actor);y,x=entity[22:24];player_y=y+1 if y<39 else y-1
  cpu.mem_write(0xd4d1c,bytes([player_y,x]));cpu.mem_write(0xd0ce2+(player_y*64+x)*3,bytes([18 if level==1 else 19]));call(11,0x9c4,[0,level]);assert selected==actor
 else:call(11,0x494,[0,0,level])
 traces.append(capture(level,0,elapsed,transfer))
(root/'CastleOfTheWinds/evidence/ghidra/stair-transitions-episode-1.json').write_text(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),ranges=ranges,traces=traces,limits=['Complete09c4/0494 native source detachment, registry removal, old-world memory save/free, destination restore/catch-up, placement/registration, subsequent cache revisits.','Real fixed-area2 creatures and fixed-area1 cache; player moved synthetically to a tile adjacent to a Kobold and current tile set to stairs before each wrapper call. No command movement/combat or public stair/UI input claim. Successful heap/UI shims; no disk save or rendering.']),separators=(',',':'))+'\n')
print(json.dumps([{k:v for k,v in t.items() if k not in ('data','records')} for t in traces],indent=2))
