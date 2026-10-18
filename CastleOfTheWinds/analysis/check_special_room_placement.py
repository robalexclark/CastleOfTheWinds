"""Original special-room placement captured inside real level3 dungeon generation."""
import contextlib,io,runpy,struct,json,gzip,hashlib,copy
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
seed=0;calls=[];corridors=[];pending=None;return_address=None
def snapshot():
 data=bytes(cpu.mem_read(0xd0000,65536))
 return dict(data=data.hex(),objects={str(index):record(struct.unpack_from('<H',data,0x4960+index*2)[0]).hex() for index in range(1,256) if struct.unpack_from('<H',data,0x4960+index*2)[0]})
def dungeon_hook(cpu,address,size,user):
 global pending,return_address
 if address==return_address and pending is not None:
  pending['after']=snapshot();pending['success']=bool(cpu.reg_read(UC_X86_REG_AX));pending['rectangle']=[struct.unpack('<H',cpu.mem_read(0xd0000+p,2))[0] for p in pending['args'][1:5]];corridors.append(pending);pending=None;return_address=None
 if address==segments[10]['address']+0x1f42:
  assert pending is None
  sp=cpu.reg_read(UC_X86_REG_SP);ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4));return_address=(cs<<4)+ip
  pending=dict(seed=seed,args=list(struct.unpack('<6H',cpu.mem_read(0xd0000+sp+4,12))),before=snapshot())
 if address==segments[2]['address']+0x846:
  sp=cpu.reg_read(UC_X86_REG_SP);p=struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0];cpu.mem_write(0xd0000+p,struct.pack('<I',seed));cpu.reg_write(UC_X86_REG_DX,seed>>16);ret(0,seed&65535);return
 if address in (segments[10]['address']+0x1b90,segments[10]['address']+0x1dbc,segments[10]['address']+0x1e02):calls.append(hex(address-segments[10]['address']));ret(0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=dungeon_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];traces=[]
for case in range(16):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 # Isolated constructor boundary: map/object state empty; unrelated original player records retained but not referenced by geometry.
 cpu.mem_write(0xd0ce2,bytes(0x3000));cpu.mem_write(0xd4960,bytes(512));cpu.mem_write(0xd4eba,bytes(2));cpu.mem_write(0xd0096,struct.pack('<H',3));cpu.mem_write(0xd0480,struct.pack('<HH',48,48))
 seed=(0x12345678+case*1234567)&0xffffffff;calls=[];call(11,0xa3a,[])
 assert calls==['0x1b90','0x1dbc','0x1e02']
 data=bytes(cpu.mem_read(0xd0000,65536));raw=data[0xce2:0x3ce2];assert all(raw[(y*64+x)*3]==0 for y in range(48) for x in (0,47))
 traces.append(dict(seed=seed,map=raw.hex(),metadata=data[0x3d86+3*36:0x3d86+4*36].hex(),savedSeed=data[0x4e48+3*4:0x4e4c+3*4].hex(),random=struct.unpack_from('<I',data,0x4eb2)[0],flags=data[0x4eb7],objects={str(index):record(struct.unpack_from('<H',data,0x4960+index*2)[0]).hex() for index in range(1,256) if struct.unpack_from('<H',data,0x4960+index*2)[0]}))
assert pending is None
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/special-room-placement-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),graphics=bytes(cpu.mem_read(segments[20]['address'],0x2400)).hex(),traces=corridors,limits=['Actual0eb2/16ea room connection selection and1136 corridor carving,1546/1574 geometry, original RNG,2a26 trap selection and1088 object allocation captured inside16 real0a3a level3 generations.','Population stage remains skipped; not a complete dungeon/campaign. Per-corridor map/object records and RNG included; Win16 handles normalized by object index for managed comparison.']),output,separators=(',',':'))
print(json.dumps(dict(cases=len(corridors),traps=sum(len(t['after']['objects'])-len(t['before']['objects']) for t in corridors))))
