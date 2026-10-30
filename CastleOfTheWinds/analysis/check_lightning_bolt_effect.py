"""Original Lightning Bolt effect (projectile kind3): clipping, accuracy, fire damage/death and empty-tile narratives."""
import contextlib,io,runpy,struct,hashlib,json,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
texts=[]
def bump_hook(cpu,address,size,user):
 if address==segments[21]['address']+0x1602:ret(10);return
 if address in stubs and stubs[address]==(3,69):ret(2,1);return
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));assert mode in (0,1);texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 if address in (segments[20]['address']+0x1326,segments[20]['address']+0x1418):ret(6);return
 if address==segments[9]['address']+0x298:ret(4);return
 if address==segments[9]['address']+0x57e:ret(2);return
 if address==segments[21]['address']+0x1e5c:ret(0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=bump_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];actors=[a['handle'] for a in result['actors'][:3]];objects=result['objects']
def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
traces=[]
for i in range(192):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 actor=actors[i%3];pointer,n=native['heap'][actor];raw=bytearray(record(actor));struct.pack_into('<HH',raw,2,1+i%6 if i%2 else 1000,1000);raw[10]=14 if (i>>2)&1 else 142;raw[11]=2;raw[26]=(i*13)&255;cpu.mem_write(0xd0000+pointer,bytes(raw))
 cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+i*1234567)&0xffffffff));cpu.mem_write(0xd4d1c,bytes((raw[22],raw[23]+1)))
 obj=next(o['handle'] for o in objects if struct.unpack_from('<H',bytes.fromhex(o['hex']))[0]==actor)
 # A bounded horizontal corridor isolates actual long-range accuracy and intermediate blockers.
 target=(raw[23],raw[22]);distance=1+i%24;origin=(max(0,target[0]-distance),target[1])
 graphics=bytes(cpu.mem_read(segments[20]['address'],0x2400));clear=next(tile for tile in range(103) if not graphics[0x10e+tile*4]&64);opaque=next(tile for tile in range(103) if graphics[0x10e+tile*4]&64)
 for x in range(origin[0],target[0]):cpu.mem_write(0xd0ce2+(target[1]*64+x)*3,bytes((clear,6)))
 cpu.mem_write(0xd4d1c,bytes((origin[1],origin[0])))
 if i%8==3 and target[0]-origin[0]>1:cpu.mem_write(0xd0ce2+(target[1]*64+origin[0]+1)*3,bytes((opaque,)))
 if i%8 in (4,5,6):
  target=(origin[0],max(0,origin[1]-1));cpu.mem_write(0xd0ce2+(target[1]*64+target[0])*3,bytes(((0,16,clear)[i%8-4],(6 if i%16==5 else 2),0)))
 before=snapshot();texts=[];call(22,0x808,[target[0],target[1],2]);traces.append(dict(actor=actor,objectHandle=obj,target=target,before=before,after=snapshot(),texts=texts))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/lightning-bolt-effect-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual0808/13fe(mode1)/3108/mode3 hostility/149e damage/15e4 kills and experience, original text formatting and all heap records.192 bounded second-area-derived horizontal corridors, opacity and empty tile0/16/ordinary targets; three original creature species, lethal/nonlethal health and varied hostility.','Projectile1602 presentation is a boundary; no spell entry, mana, target selection, scheduler, level-up dialog, nested loot/effect cleanup or browser claim.']),output,separators=(',',':'))

species_traces=[]
lethal_species_traces=[]
actor=actors[0]; actor_pointer,_=heap[actor]
target=(19,19); origin=(18,19)
template_code=segments[19]['original']
species_ids=[species_id for species_id in range(77) if struct.unpack_from('<H',template_code,0xa96+species_id*2)[0]]
for species_id in species_ids:
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 record_bytes=bytearray(record(actor)); record_bytes[1]=species_id; struct.pack_into('<HH',record_bytes,2,1000,1000); record_bytes[10]=142; record_bytes[11]=2
 cpu.mem_write(0xd0000+actor_pointer,bytes(record_bytes));cpu.mem_write(0xd4d1c,bytes((origin[1],origin[0])))
 cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+species_id*0x10201)&0xffffffff))
 before=snapshot();texts=[];call(22,0x808,[target[0],target[1],2]);species_traces.append(dict(scenario='nonlethal',species=species_id,actor=actor,target=target,before=before,after=snapshot(),texts=texts))
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 record_bytes=bytearray(record(actor)); record_bytes[1]=species_id; struct.pack_into('<HH',record_bytes,2,1,1000); record_bytes[10]=142; record_bytes[11]=2
 cpu.mem_write(0xd0000+actor_pointer,bytes(record_bytes));cpu.mem_write(0xd4d1c,bytes((origin[1],origin[0])))
 cpu.mem_write(0xd4d04,struct.pack('<H',29));cpu.mem_write(0xd4eb2,struct.pack('<I',(0x87654321+species_id*0x10201)&0xffffffff))
 before=snapshot();texts=[];call(22,0x808,[target[0],target[1],2]);lethal_species_traces.append(dict(scenario='one-health',species=species_id,actor=actor,target=target,before=before,after=snapshot(),texts=texts))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/lightning-bolt-species-episode-1.json.gz','wt') as output:
 json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),speciesCount=len(species_ids),species=species_ids,traces=species_traces+lethal_species_traces,limits=['Actual original0808 executes adjacent Lightning Bolt against a native-shaped record for each non-placeholder Episode I template, at1000 HP and at1 HP with player level29. The existing effect fixture covers clipping, hit/miss, loot and hostility branches. This validates species-table arithmetic, text and non-leveling lethal cleanup; level-up, carried loot/effects, other placements, scheduler and spell-presentation states remain outside this fixture.']),output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),speciesCases=len(species_traces),speciesLethalCases=len(lethal_species_traces),texts=sorted({text for t in traces for text in t['texts']})),indent=2))
