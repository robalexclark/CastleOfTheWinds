"""Execute original known-equipment naming, original string lookup and original formatter."""
import contextlib,io,runpy,struct,hashlib,json,sys
unidentified="--unidentified" in sys.argv
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
digest=hashlib.sha256();names=[]
for kind,count in ((6,18),(7,11),(8,14),(9,9),(10,3),(11,7)):
 for subtype in range(count):
  for flags in ((0,2,4,6) if unidentified else (1,3,5,7)):
    item=bytearray(22);item[0]=kind;item[1]=subtype;item[9]=flags;cpu.mem_write(0xd9000,bytes(item));cpu.mem_write(0xd8000,struct.pack('<H',0x9000));cpu.mem_write(0xd9400,bytes(256))
    call(16,0x808,[0,1,0x9400,0x8000]);text=bytes(cpu.mem_read(0xd9400,256)).split(b'\0')[0]
    assert text and len(text)<255;digest.update(struct.pack('<H',len(text))+text);names.append(dict(kind=kind,subtype=subtype,flags=flags,text=text.decode('latin1')))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=len(names),resultsSha256=digest.hexdigest(),names=names,limitations=['Actual original naming, text pointer lookup, formatter and string helpers execute. No naming/formatting stubs. Initial world setup retains bounded heap/UI imports as in the opening-world oracle.','Unidentified ordinary equipment kinds6..11 in base-name mode1; no custom-name handle resolution, other item categories or full detail screens.' if unidentified else 'Only known ordinary equipment kinds6..11 in base-name mode1, no custom-name handle resolution, other item categories, unidentified descriptions or full detail screens.'])
out=root/('CastleOfTheWinds/evidence/ghidra/equipment-unidentified-names-episode-1.json' if unidentified else 'CastleOfTheWinds/evidence/ghidra/equipment-names-oracle-episode-1.json');out.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({k:v for k,v in result.items() if k!='names'},indent=2))
