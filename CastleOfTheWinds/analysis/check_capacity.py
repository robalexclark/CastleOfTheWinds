"""Original strength capacity helper; downstream inventory recalculation is logged."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+16*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
calls=0
def hook(cpu,address,size,user):
 global calls
 if address==0x117d1: cpu.emu_stop()
 if address==0x117cc:
  calls+=1;cpu.reg_write(UC_X86_REG_IP,0x17d1)
cpu.hook_add(UC_HOOK_CODE,hook)
hash=hashlib.sha256()
for present in (0,1):
 for strength in range(256):
  cpu.mem_write(0x34cec,bytes((strength,)));cpu.mem_write(0x34dea,struct.pack('<H',0x6000 if present else 0));cpu.mem_write(0x36000,struct.pack('<H',0x6100));cpu.mem_write(0x36114,struct.pack('<I',0xdeadbeef))
  cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);calls=0
  cpu.emu_start(0x1175e,0x117da,count=100)
  assert cpu.reg_read(UC_X86_REG_IP)==0x17d1 and calls==present, (present,strength,hex(cpu.reg_read(UC_X86_REG_IP)),calls)
  hash.update(cpu.mem_read(0x36114,4)+bytes((calls,)))
result=dict(cases=512,resultsSha256=hash.hexdigest(),sourceSha256=hashlib.sha256(source).hexdigest(),codeSha256=hashlib.sha256(code[0x175e:0x17da]).hexdigest(),encoding='presence 0,1 then strength byte 0..255; capacity uint32 LE and downstream-call count byte',limitations=['Inventory handle/pointer are synthetic. Downstream 1068:1ce4 recalculation is logged, not executed. Includes raw strength bytes outside normal 0..100 range.'])
(root/'CastleOfTheWinds/evidence/ghidra/capacity-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
