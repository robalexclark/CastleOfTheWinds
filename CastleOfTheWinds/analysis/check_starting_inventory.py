"""Original empty player-inventory constructor + strength capacity + load arithmetic."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
original=segment(14);code=bytearray(original);struct.pack_into('<H',code,0x1aea,0x2000);effect=bytearray(segment(17));struct.pack_into('<H',effect,0x17cf,0x1000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x20000,bytes(effect))
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
refresh=0
def hook(cpu,address,size,user):
 global refresh
 site=address-0x10000;sp=cpu.reg_read(UC_X86_REG_SP)
 if site==0x1a7e:
  assert bytes(cpu.mem_read(0x30000+sp,4))==struct.pack('<HH',115,0x42)
  cpu.mem_write(0x36000,struct.pack('<H',0x6200));cpu.mem_write(0x36200,bytes(115));cpu.reg_write(UC_X86_REG_AX,0x6000);cpu.reg_write(UC_X86_REG_SP,sp+4);cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site in (0x1a8b,0x1ae2):
  assert bytes(cpu.mem_read(0x30000+sp,2))==struct.pack('<H',0x6000)
  cpu.reg_write(UC_X86_REG_AX,0x6200);cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,site+5)
 elif site==0x1d65:
  assert bytes(cpu.mem_read(0x30000+sp,2))==struct.pack('<H',2);refresh+=1;cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,site+5)
cpu.hook_add(UC_HOOK_CODE,hook)
hash=hashlib.sha256()
for strength in range(101):
 cpu.mem_write(0x34cec,bytes((strength,)));cpu.mem_write(0x34dea,b'\0\0');cpu.mem_write(0x34d18,b'\xef\xbe');cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);refresh=0
 cpu.emu_start(0x11a71,0x11aef,count=2000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x1aef and cpu.reg_read(UC_X86_REG_SP)==0xf000 and cpu.reg_read(UC_X86_REG_AX)==1 and refresh==1
 hash.update(cpu.mem_read(0x36200,115)+cpu.mem_read(0x34d18,2)+bytes((refresh,)))
result=dict(cases=101,sourceSha256=hashlib.sha256(source).hexdigest(),resultsSha256=hash.hexdigest(),slotKindsHex=original[0x56:0x65].hex(),codeSha256=hashlib.sha256(original[0x1a71:0x1aef]).hexdigest(),encoding='strength0..100; raw115-byte inventory,load uint16 LE,refresh count byte',limitations=['Successful zero-initialized allocation and lock/unlock shims; actual strength-capacity and load helpers execute through two memory-only relocations. Status refresh logged. No starting item creation/equipment or heap failure.'])
(root/'CastleOfTheWinds/evidence/ghidra/starting-inventory-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
