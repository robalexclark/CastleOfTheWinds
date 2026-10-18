"""Original 23 random/fixed room definitions and all14 shape header/grid copies."""
import contextlib,io,runpy,struct,json,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
random=bytes(cpu.mem_read(0xd4eb2,4));definitions=[];shapes=[];fixed_room_tables={}
for index in range(23):
 call(24,0,[index]);handle=cpu.reg_read(UC_X86_REG_AX);raw=record(handle);assert len(raw)==25;definitions.append(raw.hex());call(12,0x1fac,[handle])
for index in range(14):
 call(24,0x71a,[index]);handle=cpu.reg_read(UC_X86_REG_AX);raw=record(handle);assert len(raw)==12+raw[0]*raw[1];shapes.append(raw.hex());call(12,0x1fac,[handle])
code=segments[10]['address']
for level in range(3,21):
 pointer=struct.unpack('<H',cpu.mem_read(code+0x67+level*36,2))[0]
 if pointer:
  count=struct.unpack('<H',cpu.mem_read(code+pointer,2))[0];raw=bytes(cpu.mem_read(code+pointer,2+count*27));assert count>0;fixed_room_tables[str(level)]=raw.hex()
assert sorted(map(int,fixed_room_tables))==[6,10,13,15,17,20]
assert bytes(cpu.mem_read(0xd4eb2,4))==random
(root/'CastleOfTheWinds/evidence/ghidra/special-room-definitions-episode-1.json').write_text(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),definitions=definitions,shapes=shapes,fixedRoomTables=fixed_room_tables,limits=['Actual10b8:0000/071a definition and shape copies, plus the original1050 per-level 27-byte fixed-room descriptor tables; original RNG unchanged.','Tables are retained as opaque bytes; 1050:224c placement, item/creature creation and application are not established.']),separators=(',',':'))+'\n')
print(json.dumps(dict(definitions=len(definitions),shapes=len(shapes),shapeBytes=sum(len(bytes.fromhex(raw)) for raw in shapes),fixedRoomTables=len(fixed_room_tables))))
