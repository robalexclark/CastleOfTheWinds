"""Actual kill-award,32-bit next-level threshold and experience addition without level-up."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
from unicorn.x86_const import *
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_creature_damage_modifiers.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
cpu.mem_write(0x50000,segment(12))
def invoke(cs,entry,args):
 for reg,value in ((UC_X86_REG_CS,cs),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000),(UC_X86_REG_SP,0x8000),(UC_X86_REG_BP,0)):cpu.reg_write(reg,value)
 cpu.mem_write(0x48000,struct.pack('<'+'H'*(2+len(args)),0,0x6000,*args));cpu.emu_start(cs*16+entry,0x60000,count=5000);assert cpu.reg_read(UC_X86_REG_CS)==0x6000
 return cpu.reg_read(UC_X86_REG_AX)
def word(o,v):cpu.mem_write(0x30000+o,struct.pack('<H',v&65535))
digest=hashlib.sha256()
for i in range(4096):
 s=species[i%len(species)];cpu.mem_write(0x35001,bytes((s,)));word(0x4c60,i%257);word(0xac,i%37)
 award=invoke(0x1000,0x2d0a,[0x5000]);digest.update(struct.pack('<H',award))
 word(0x4d04,i%40);word(0xae,i%29);low=invoke(0x5000,0x12a4,[]);threshold=low|cpu.reg_read(UC_X86_REG_DX)<<16;digest.update(struct.pack('<I',threshold))
 capped=i%2==1;word(0x4d04,29 if capped else 1);word(0x4c60,1);word(0xae,0)
 current=((0xffffff00+i*1000 if i%4==1 else 0xffff0000+i*10)&0xffffffff) if capped else i%8;addition=i%500 if capped else i%8;best=i*12345
 cpu.mem_write(0x34d06,struct.pack('<II',current,best));invoke(0x5000,0x1320,[addition,0]);digest.update(cpu.mem_read(0x34d06,8))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,resultsSha256=digest.hexdigest(),limits=['Actual2d0a kill awards,12a4 thresholds and1320 experience/current-best addition. No shims.','Additions stay below level1 threshold or use level29 cap; actual level-up1398 and spell-selection dialog do not execute.'])
(root/'CastleOfTheWinds/evidence/ghidra/experience-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
