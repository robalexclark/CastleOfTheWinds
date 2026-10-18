"""Full native scheduling for default-handler templates with integrated ordinary attacks."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_live_scheduler.py').read_text().split('traces=[]')[0], 'check_live_scheduler.py', 'exec'))
code=segments[19]['original'];templates={}
for species in range(77):
 p=struct.unpack_from('<H',code,0xa96+species*2)[0]
 if not p or species in (0,17,36,54,55,74):continue
 raw=code[p:p+34+code[p+18]*4];attacks=[(raw[34+j*4],raw[35+j*4]) for j in range(raw[18])]
 if attacks and all(k>>1 in (0,21) and not (f&1 or k&1) for f,k in attacks):templates[species]=raw
assert len(templates)==20
base_snapshot=snapshot
def snapshot():
 result=base_snapshot();result["nextHandle"]=native["next_handle"];return result
traces=[]
for species,template in templates.items():
 for scenario in range(12):
  cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle;selected=actors[0];base=12345678
  for actor in actors:
   p,n=native['heap'][actor];raw=bytearray(template if actor==selected else record(actor));raw[10]=47 if scenario%4==3 and actor==selected else 15 if actor==selected else 14;raw[11]=0;struct.pack_into('<I',raw,14,base)
   if actor==selected:
    raw[22:24]=bytes([19,19]);struct.pack_into('<H',raw,28,actor);struct.pack_into('<HH',raw,2,100,150);native['heap'][actor]=(p,len(raw))
   cpu.mem_write(0xd0000+p,bytes(raw))
  distance=[1,2,6][scenario%3];cpu.mem_write(0xd4d1c,bytes([19,19+distance]));cpu.mem_write(0xd4c52,bytes(7));cpu.mem_write(0xd3cfa,struct.pack('<I',base));cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+scenario*1234567+species*654321)&0xffffffff));cpu.mem_write(0xd4cfc,struct.pack('<4H',1000,1200,3,10));cpu.mem_write(0xd4eb6,b'\x01\0');cpu.mem_write(0xd4d28,b'\x11');cpu.mem_write(0xd4cf4,bytes(4))
  for offset in (0x504,0x506,0x4154,0x4de0,0x4ce6,0x4e1e):cpu.mem_write(0xd0000+offset,bytes(2))
  elapsed=[25,50,100][scenario//4];before=snapshot();call(12,0xbb0,[0,elapsed]);traces.append(dict(species=species,before=before,after=snapshot(),elapsed=elapsed,stop=False,success=bool(cpu.reg_read(UC_X86_REG_AX))))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/default-creature-scheduler-episode-1.json.gz','wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual0bb0/07a4 default dispatch/0874 AI and ordinary0/21 melee on20 real source templates,240 distance/activation/random-step/time scenarios.','Templates placed synthetically in fixed area2 with high HP; no special species handlers, attack types, active effects, dungeon spawning or rendered/UI text proof. Presentation calls shimmed.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),species=len(templates))))
