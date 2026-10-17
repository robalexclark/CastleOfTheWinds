"""Execute original in-place story text formatter for all15 shipped pages and both sexes."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0],'check_opening_world.py','exec'))
cpu.hook_del(hook_handle)
def text_hook(cpu,address,size,user):
 if address in stubs and stubs[address]==(1,88):
  sp=cpu.reg_read(UC_X86_REG_SP);so,ss,do,ds=struct.unpack('<4H',cpu.mem_read(0xd0000+sp+4,8));raw=bytes(cpu.mem_read((ss<<4)+so,512)).split(b'\0')[0]+b'\0';cpu.mem_write((ds<<4)+do,raw);ret(8,do);cpu.reg_write(UC_X86_REG_DX,ds);return
 hook(cpu,address,size,user)
cpu.hook_add(UC_HOOK_CODE,text_hook);manifest=json.loads((root/'CastleOfTheWinds/recovered/episode-1/manifest.json').read_text());pages=[];digest=hashlib.sha256()
for resource in manifest['Resources']:
 if resource['Type']!='custom-260':continue
 raw=source[resource['Offset']:resource['Offset']+resource['Length']]
 for female in (False,True):
  cpu.mem_write(0xe0000,raw+b'\0');cpu.mem_write(0xd4d22,bytes((int(female),)));sentinel=segments[1]['address']+0xf000
  cpu.mem_write(0xde000,struct.pack('<4H',0xf000,segments[1]['address']>>4,0,0xe000))
  for reg,value in [(UC_X86_REG_CS,segments[17]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
  cpu.emu_start(segments[17]['address']+0x203c,sentinel,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==0xf000
  text=bytes(cpu.mem_read(0xe0000,len(raw)+1)).split(b'\0')[0];digest.update(struct.pack('<H',len(text))+text);pages.append(dict(id=int(resource['Name']),female=female,length=len(text),sha256=hashlib.sha256(text).hexdigest()))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=len(pages),resultsSha256=digest.hexdigest(),pages=pages,limits=['Actual203c in-place formatter executes, including1060 string lookup and logged successfulLSTRCPY boundary.','No history window creation, pagination, rendering, storyline or event removal claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/story-text-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({k:v for k,v in result.items() if k!='pages'},indent=2))
