"""Native Light on the occupied area's actual entry terrain, then original terrain drawing."""
import contextlib,io,runpy,sys,struct
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
def lit_hook(cpu,address,size,user):
 if address in stubs and stubs[address]==(3,69):ret(2,1);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=lit_hook
call(22,0xcaa,[24,38]);raw=bytearray(cpu.mem_read(0xd0000,65536))
# This oracle isolates terrain; actor/floor composition has its own full-scene fixtures.
for index in range(4096):raw[0xce4+index*3]=0
folder=root/'CastleOfTheWinds/evidence/ghidra/lit-fixed-scenes';snapshot=folder/'area2.bin';snapshot.write_bytes(raw)
sys.argv=['check_scene_graphics.py','--second-area-terrain','--snapshot',str(snapshot),'--output',str(folder/'area2.json')]
runpy.run_path(str(Path(__file__).with_name('check_scene_graphics.py')))
