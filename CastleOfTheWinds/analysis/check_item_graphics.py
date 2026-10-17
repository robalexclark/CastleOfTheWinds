"""Native0cac icon decisions with actual1956 global item knowledge lookup."""
import contextlib,io,runpy,struct,json,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
def graphics_hook(cpu,address,size,user):
 if address in stubs and stubs[address]==(3,174):
  sp=cpu.reg_read(UC_X86_REG_SP);resource,zero,instance=struct.unpack('<3H',cpu.mem_read(0xd0000+sp+4,6));assert zero==0;ret(6,resource);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=graphics_hook
digest=hashlib.sha256();count=0
call(14,0xcac,[0]);digest.update(struct.pack('<H',cpu.reg_read(UC_X86_REG_AX)));count+=1
for kind in list(range(21))+[255]:
 for subtype in range(48):
  for flags in range(8):
   for known in range(2):
    raw=bytearray(45);raw[0]=kind;raw[1]=subtype;raw[9]=flags;cpu.mem_write(0xd5000,bytes(raw))
    cpu.mem_write(0xd3d6c,bytes(32));cpu.mem_write(0xd4100,bytes(8))
    offset={1:0x3d6c,2:0x3d7c,3:0x4100,4:0x3d81}.get(kind)
    if known and offset is not None:cpu.mem_write(0xd0000+offset+subtype//8,bytes((1<<(subtype%8),)))
    call(14,0xcac,[0x5000]);digest.update(struct.pack('<H',cpu.reg_read(UC_X86_REG_AX)));count+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=count,resultsSha256=digest.hexdigest(),order='null; kind0..20 then255; subtype0..47; flags9=0..7; global knowledge absent/present',limits=['Actual1068:0cac and1956 execute; LOADICON records the requested ID.','Raw subtype coverage includes values outside item factory ranges; table reads remain in the supplied code segment. No assertion that every requested icon exists, item factory accepts these inputs, or GDI pixels match.'])
(root/'CastleOfTheWinds/evidence/ghidra/item-graphics-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
