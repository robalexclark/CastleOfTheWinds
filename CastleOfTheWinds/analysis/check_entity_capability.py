"""Native1452 classification after the separately supplied positional query1268."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import *
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_entity_activation.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
def capability_hook(cpu,address,size,user):
 if address==0x114a6:cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,capability_hook)
digest=hashlib.sha256()
for i in range(8192):
 raw=bytearray(66);raw[10]=i&255;raw[18]=(i>>8)%9;mask=(i*73>>4)&255
 for j in range(8):raw[35+j*4]=(mask>>j)&1
 cpu.mem_write(0x35000,bytes(raw));cpu.reg_write(UC_X86_REG_DI,0x5000);cpu.reg_write(UC_X86_REG_SI,0x5022);cpu.reg_write(UC_X86_REG_AX,(i>>3)&1)
 cpu.emu_start(0x11476,0x1ffff,count=150);digest.update(bytes((cpu.reg_read(UC_X86_REG_AX),)))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,resultsSha256=digest.hexdigest(),limits=['Native1452 descriptor scan;1268 positional predicate supplied. No attack execution or position-query parity claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-capability-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
