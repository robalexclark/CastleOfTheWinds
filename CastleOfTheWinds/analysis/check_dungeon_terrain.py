"""Original level3/4/5 dungeon terrain/connection stages, before item, creature and trap population."""
import contextlib,io,runpy,struct,json,gzip,hashlib,copy
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
seed=0;calls=[]
def dungeon_hook(cpu,address,size,user):
 if address==segments[2]['address']+0x846:
  sp=cpu.reg_read(UC_X86_REG_SP);p=struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0];cpu.mem_write(0xd0000+p,struct.pack('<I',seed));cpu.reg_write(UC_X86_REG_DX,seed>>16);ret(0,seed&65535);return
 if address in (segments[10]['address']+0x1b90,segments[10]['address']+0x1dbc,segments[10]['address']+0x1e02):calls.append(hex(address-segments[10]['address']));ret(0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=dungeon_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];traces=[]
for case in range(48):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 # Isolated constructor boundary: map/object state empty; unrelated original player records retained but not referenced by geometry.
 cpu.mem_write(0xd0ce2,bytes(0x3000));cpu.mem_write(0xd4960,bytes(512));cpu.mem_write(0xd4eba,bytes(2));level=3+case//16;metadata=bytes(cpu.mem_read(0xd3d86+level*36,36));height,width=metadata[10:12];cpu.mem_write(0xd0096,struct.pack('<H',level));cpu.mem_write(0xd0480,struct.pack('<HH',height,width))
 seed=(0x12345678+(case%16)*1234567)&0xffffffff;calls=[];before=bytes(cpu.mem_read(0xd0000,65536));call(11,0xa3a,[])
 assert calls==['0x1b90','0x1dbc','0x1e02']
 data=bytes(cpu.mem_read(0xd0000,65536));raw=data[0xce2:0x3ce2];assert all(raw[(y*64+x)*3]==0 for y in range(height) for x in (0,width-1))
 traces.append(dict(level=level,seed=seed,before=before.hex(),map=raw.hex(),metadata=data[0x3d86+level*36:0x3d86+(level+1)*36].hex(),savedSeed=data[0x4e48+level*4:0x4e4c+level*4].hex(),random=struct.unpack_from('<I',data,0x4eb2)[0],flags=data[0x4eb7],objects={str(index):record(struct.unpack_from('<H',data,0x4960+index*2)[0]).hex() for index in range(1,256) if struct.unpack_from('<H',data,0x4960+index*2)[0]}))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-terrain-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual0a3a geometry/corridors/rooms/stairs and original RNG with injected1010:0846 seed.48 isolated level3/4/5 constructor states across48x48/56x56/64x64.','Population1b90(items),1dbc(creatures),1e02(traps) are skipped and logged. Not complete generated levels, loader transitions, rendering or gameplay. Unrelated source heap records remain allocated outside geometry references.']),output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),seeds=[t['seed'] for t in traces],objectCounts=[len(t['objects']) for t in traces])))
