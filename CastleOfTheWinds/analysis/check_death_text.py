"""Actual source creature-name selection and original death formatter for all valid templates."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
rows=[]
for species in range(77):
 pointer=struct.unpack('<H',cpu.mem_read(segments[19]['address']+0xa96+species*2,2))[0]
 if not pointer:continue
 call(19,0x30a4,[1,species]);name=cpu.reg_read(UC_X86_REG_AX)
 call(13,0x4d72,[0,0,0,0,name,0x3a,0x5800]);raw=bytes(cpu.mem_read(0xd5800,80));text=raw.split(b'\0')[0].decode('latin1');assert b'\0' in raw
 rows.append(dict(species=species,nameId=name,reason=text))
# Timed-effect handlers pass their own subject texts to the same formatter: the type32 handler at1080:070a
# always formats subject27d, the source word for "poison".
subjects=[]
for subject in (0x27d,):
 call(13,0x4d72,[0,0,0,0,subject,0x3a,0x5800]);raw=bytes(cpu.mem_read(0xd5800,80));text=raw.split(b'\0')[0].decode('latin1');assert b'\0' in raw
 subjects.append(dict(subject=subject,reason=text))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=len(rows),rows=rows,subjects=subjects,limits=['Actual30a4 mode1 and4d72/4db6 formatter, including original article predicates, for all51 valid species.','Effect reasons cover the subject texts the recovered handlers pass; the type32 handler passes27d.',"No death window, menu restoration, game over controls or Windows rendering execution."])
(root/'CastleOfTheWinds/evidence/ghidra/death-text-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
