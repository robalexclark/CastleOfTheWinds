"""Original3914 learned-cost refresh, with menu rebuilding as the only skipped callback."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
def cost_hook(cpu,address,size,user):
 if address==segments[21]['address']+0x1e5c:ret(0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=cost_hook
digest=hashlib.sha256()
for i in range(4096):
 raw=bytearray((i*7+k*13)&255 for k in range(432))
 for j in range(36):raw[j*12+4]=(255,254,1,200)[(i+j)%4]
 cpu.mem_write(0xd063a,bytes(raw));cpu.mem_write(0xd4d04,struct.pack('<H',(i*73)&65535));call(22,0x3914,[]);digest.update(cpu.mem_read(0xd063a,432))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,resultsSha256=digest.hexdigest(),limits=['Actual3914 recomputes all36 learned spell costs with raw signed-byte arithmetic and unknown/disabled sentinels.','1e5c menu rebuilding is skipped. No spell-choice interaction, casting or Windows appearance claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/learned-spell-costs-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
