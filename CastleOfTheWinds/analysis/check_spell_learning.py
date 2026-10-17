"""Actual066c choice population and0000 learning across levels, states and shortcut capacity."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
menus=0;message=0;name=0;choices=[]
def learning_hook(cpu,address,size,user):
 global menus,message,name,choices
 if address==segments[21]['address']+0x1e5c:menus+=1;ret(0);return
 if address==segments[12]['address']+0x4d72:
  sp=cpu.reg_read(UC_X86_REG_SP);args=struct.unpack('<7H',cpu.mem_read(0xd0000+sp+4,14));name=args[4];message=args[5];ret(14,args[6]);return
 if address==segments[9]['address']+0xca:ret(4);return
 if address==segments[9]['address']+0x298:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,message=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));assert mode==1;ret(4);return
 if address in (segments[21]['address']+0x6bf,segments[21]['address']+0x6dd):
  sp=cpu.reg_read(UC_X86_REG_SP);args=struct.unpack('<6H',cpu.mem_read(0xd0000+sp,12));assert args[3] in (0x401,0x407)
  if args[3]==0x401:choices.append(cpu.reg_read(UC_X86_REG_DI))
  cpu.reg_write(UC_X86_REG_SP,sp+12);cpu.reg_write(UC_X86_REG_IP,(address-segments[21]['address'])+5);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=learning_hook
original=bytes(cpu.mem_read(0xd063a,432));digest=hashlib.sha256();choice_digest=hashlib.sha256();full_learns=0
for i in range(4096):
 raw=bytearray(original)
 for j in range(36):
  raw[j*12+2]=j//3+1;raw[j*12+3]=(i*7+j*13)&255;raw[j*12+4]=(255 if j>=32 else 1) if i%17==0 else (255,254,1)[(i+j)%3]
 slots=[j if j<i%11 else -1 for j in range(10)];cpu.mem_write(0xd063a,bytes(raw));cpu.mem_write(0xd081c,struct.pack('<10h',*slots));cpu.mem_write(0xd4d04,struct.pack('<H',(i*73)&65535))
 choices=[];call(22,0x66c,[0x1234]);choice_digest.update(struct.pack('<H',len(choices))+bytes(choices))
 menus=message=name=0;choice=-1 if i%7==0 else i%36;call(22,0,[choice&65535]);digest.update(cpu.mem_read(0xd063a,432));digest.update(cpu.mem_read(0xd081c,20));digest.update(struct.pack('<BHH',menus,message,name));full_learns+=i%11==10 and message==0x2a
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,fullShortcutListLearning=full_learns,choicesSha256=choice_digest.hexdigest(),resultsSha256=digest.hexdigest(),limits=['Actual066c filtering and0000 learning, including automatic first32 search, repeated/disabled entries and full shortcut lists.','Choice listbox calls log indices; menu rebuilding and learning text presentation are shimmed. No interactive dialog or resumed level-up/kill claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/spell-learning-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
