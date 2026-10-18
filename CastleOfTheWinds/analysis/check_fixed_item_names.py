"""Execute original base-name formatting for fixed non-equipment item kinds."""
import contextlib,io,runpy,struct,json,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
names=[]
for kind in (17,19,20):
 for flags in range(8):
  item=bytearray(22);item[0]=kind;item[1]=1;item[9]=flags
  cpu.mem_write(0xd9000,bytes(item));cpu.mem_write(0xd8000,struct.pack('<H',0x9000));cpu.mem_write(0xd9400,bytes(256))
  call(16,0x808,[0,1,0x9400,0x8000]);text=bytes(cpu.mem_read(0xd9400,256)).split(b'\0')[0];assert text
  names.append(dict(kind=kind,subtype=1,flags=flags,text=text.decode('latin1')))
(root/'CastleOfTheWinds/evidence/ghidra/non-equipment-fixed-names-episode-1.json').write_text(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=len(names),names=names,limits=['Actual1078:0808,1060:0000,4d72 and source string helpers execute in base-name mode1.','Only fixed-name kinds17,19 and20 across all quality/known bits; other item kinds and item actions remain separate.']),indent=2)+'\n')
print(json.dumps(dict(cases=len(names),kinds=[17,19,20])))
