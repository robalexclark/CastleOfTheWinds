"""Execute complete original quantity builder and known quantity naming/formatter."""
import contextlib,hashlib,io,json,runpy,struct
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
handle=0x6008;pointer=heap[handle][0];digest=hashlib.sha256();cases=[]
quantities=(0,1,2,9,10,1000,65535,65536,2147483647,2147483648,4294967295)
for denomination in range(1,5):
 for quantity in quantities:
  cpu.mem_write(0xd0000+pointer,bytes(22));call(15,0x20d8,[quantity&65535,quantity>>16,denomination,handle]);raw=bytes(cpu.mem_read(0xd0000+pointer,22));assert cpu.reg_read(UC_X86_REG_AX)==handle
  cpu.mem_write(0xd9400,bytes(256));call(16,0x808,[0,1,0x9400,handle]);text=bytes(cpu.mem_read(0xd9400,256)).split(b'\0')[0];assert text and len(text)<255
  digest.update(raw+struct.pack('<H',len(text))+text);cases.append(dict(denomination=denomination,quantity=quantity,rawHex=raw.hex(),name=text.decode('latin1')))
code=segments[14]['original'];definitions=segments[15]['original']
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),builderCodeSha256=hashlib.sha256(code[0x20d8:0x212d]).hexdigest(),definitionsSha256=hashlib.sha256(definitions[0x79a:0x7aa]).hexdigest(),cases=len(cases),resultsSha256=digest.hexdigest(),items=cases,limitations=['Complete1070:20d8 builder and1078:0808 known naming with original text lookup/formatter execute. Existing successful LocalLock/Unlock shims only.','Builder starts from zeroed22byte newly allocated logical record. No custom name handle or unidentified naming.','Only denominations1..4 used for currency fallback; other quantity subtypes not recovered.'])
(root/'CastleOfTheWinds/evidence/ghidra/quantity-items-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
