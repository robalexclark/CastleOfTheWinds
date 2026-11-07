"""Execute actual level2 loader/constructor, fixed armor, four entity spawns and list registration."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_farm_story.py')), init_globals={'DEVELOPMENT_SETUP': globals().get('DEVELOPMENT_SETUP')})
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
free_buffers.append(0xb0000)
for offset,value in ((0x495e,48),(0x4d68,40),(0x3d84,0),(0x4be8,0),(0x4dde,48),(0x3cf6,40)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
constructor_hash=None;constructor_snapshot=None
def stage_hash():
 digest=hashlib.sha256()
 for offset,n in [(0x96,2),(0x480,4),(0xce2,0x3000),(0x4960,512),(0x4d1c,4),(0x4de0,10),(0x4eb6,2),(0x4eba,2),(0x4eb2,4)]:digest.update(cpu.mem_read(0xd0000+offset,n))
 for handle,(pointer,n) in sorted(native['heap'].items()):digest.update(struct.pack('<HH',handle,n)+cpu.mem_read(0xd0000+pointer,n))
 return digest.hexdigest()
def constructor_hook(cpu,address,size,user):
 global constructor_hash,constructor_snapshot
 if address==segments[10]['address']+0x5f8:
  constructor_hash=stage_hash()
  constructor_snapshot=dict(fields={str(o):bytes(cpu.mem_read(0xd0000+o,n)).hex() for o,n in [(0x96,2),(0x480,4),(0xce2,0x3000),(0x4960,512),(0x4d1c,4),(0x4de0,10),(0x4eb6,2),(0x4eba,2),(0x4eb2,4)]},records={str(h):bytes(cpu.mem_read(0xd0000+p,n)).hex() for h,(p,n) in sorted(native['heap'].items())})
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=constructor_hook
cpu.mem_write(0xd4eb2,struct.pack('<I',0x12345678));call(11,0x494,[0,0,2]);assert constructor_hash
objects=[];actors=[];digest=hashlib.sha256()
for offset,n in [(0x96,2),(0x480,4),(0xce2,0x3000),(0x4960,512),(0x4d1c,4),(0x4de0,10),(0x4eb6,2),(0x4eba,2),(0x4eb2,4)]:digest.update(cpu.mem_read(0xd0000+offset,n))
for index in range(1,256):
 handle=struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0]
 if handle:
  raw=record(handle);objects.append(dict(index=index,handle=handle,hex=raw.hex()));actor=struct.unpack_from('<H',raw)[0]
  if actor:actors.append(dict(handle=actor,hex=record(actor).hex()))
records={}
for handle,(pointer,n) in sorted(native['heap'].items()):
 raw=bytes(cpu.mem_read(0xd0000+pointer,n));records[str(handle)]=raw.hex();digest.update(struct.pack('<HH',handle,n)+raw)
list_handle=struct.unpack('<H',cpu.mem_read(0xd4eba,2))[0]
if __name__ == '__main__':
 (root/'CastleOfTheWinds/evidence/ghidra/second-area-constructor-state.json').write_text(json.dumps(constructor_snapshot,indent=2)+'\n')
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),resultsSha256=digest.hexdigest(),constructorStageSha256=constructor_hash,width=48,height=40,positions=bytes(cpu.mem_read(0xd4d1c,4)).hex(),random=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],objects=objects,actors=actors,entityListHandle=list_handle,entityList=record(list_handle).hex(),records=records,limits=['Actual0494 entry2/type3,10d8 constructor, fixed armor factory/container insertion, four0e20/12a6 spawns,18fe placement, entity-list registration, position/visibility and story execute.','Successful logical local/globalheap and resource/UI shims; initial RNG12345678. Existing town-stock/player records retained from documented setup.','No scheduler AI turns, combat, loot pickup, dynamic rendering, return from an occupied level or Windows execution is claimed.'])
if __name__ == '__main__':
 (root/'CastleOfTheWinds/evidence/ghidra/second-area-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');(root/'CastleOfTheWinds/evidence/ghidra/second-area-map.bin').write_bytes(cpu.mem_read(0xd0ce2,0x3000));print(json.dumps({k:v for k,v in result.items() if k not in ('objects','records')},indent=2))
