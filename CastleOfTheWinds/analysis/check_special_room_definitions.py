"""Original random special-room definitions and all14 shape header/grid copy routines."""
import contextlib,io,runpy,struct,json,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
random=bytes(cpu.mem_read(0xd4eb2,4));definitions=[];shapes=[]
for index in range(18):
 call(24,0,[index]);handle=cpu.reg_read(UC_X86_REG_AX);raw=record(handle);assert len(raw)==25;definitions.append(raw.hex());call(12,0x1fac,[handle])
for index in range(14):
 call(24,0x71a,[index]);handle=cpu.reg_read(UC_X86_REG_AX);raw=record(handle);assert len(raw)==12+raw[0]*raw[1];shapes.append(raw.hex());call(12,0x1fac,[handle])
assert bytes(cpu.mem_read(0xd4eb2,4))==random
(root/'CastleOfTheWinds/evidence/ghidra/special-room-definitions-episode-1.json').write_text(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),definitions=definitions,shapes=shapes,limits=['Actual10b8:0000 and071a allocation/copy with original1010:0c82.18 random special-room25-byte definitions and all14 shape headers/grids; original RNG unchanged.','No special-room selection, placement, tile interpretation, items/creatures, fixed quest definitions beyond random0..17, or full dungeon integration claim.']),separators=(',',':'))+'\n')
print(json.dumps(dict(definitions=len(definitions),shapes=len(shapes),shapeBytes=sum(len(bytes.fromhex(raw)) for raw in shapes))))
