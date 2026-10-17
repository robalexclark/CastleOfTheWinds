"""Actual1398 stat/RNG prefix; UI, spell dialog and cost-refresh suffix explicitly skipped."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
eligible=False
def gain_hook(cpu,address,size,user):
 global eligible
 if address==segments[11]['address']+0x1459:cpu.reg_write(UC_X86_REG_IP,0x148c);return
 if address==segments[11]['address']+0x14ac:eligible=True;cpu.reg_write(UC_X86_REG_IP,0x14ee);return
 if address==segments[11]['address']+0x14e9:cpu.reg_write(UC_X86_REG_IP,0x14ee);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=gain_hook
digest=hashlib.sha256();choice_digest=hashlib.sha256();offered=0
for i in range(4096):
 cpu.mem_write(0xd4cee,bytes((i&255,)));cpu.mem_write(0xd4ced,bytes(((i*73)&255,)))
 for offset,value in ((0x4cfc,i*97),(0x4cfe,i*131),(0x4d00,i*19),(0x4d02,i*53),(0x4d04,1+i%29)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value&65535))
 spells=bytearray(432)
 for j in range(36):
  spells[j*12+2]=99 if i%7==0 and j==1 else j//3+1
  spells[j*12+4]=(255 if j>=32 else 1) if i%13==0 else (255 if j==31 else 1) if i%11==0 else (255,254,1,2,3)[(i+j)%5]
 cpu.mem_write(0xd063a,bytes(spells));eligible=False
 cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+i*1234567)&0xffffffff));call(12,0x1398,[]);digest.update(cpu.mem_read(0xd4cfc,10));digest.update(cpu.mem_read(0xd4eb2,4));choice_digest.update(bytes((eligible,)));offered+=eligible
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,offered=offered,spellChoiceSha256=choice_digest.hexdigest(),resultsSha256=digest.hexdigest(),limits=['Actual1398 prefix including real RNG(5),RNG(4), signed constitution/intelligence modifiers, HP/MP/level arithmetic.','UI1459..148c skipped; actual148c spell-choice gate executes on synthetic table records. Stops before dialog or3914 learned-spell cost refresh.'])
(root/'CastleOfTheWinds/evidence/ghidra/level-gain-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
