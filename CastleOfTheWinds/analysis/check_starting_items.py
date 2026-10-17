"""Execute deterministic starting bag, weapon and four empty quantity builders."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
original=segment(15);code=bytearray(original);struct.pack_into('<H',code,0x2487,0x2000)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x20000,segment(14))
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
length=0
lock=(0x10a6d,0x10bbc,0x123fc,0x120ed,0x20b8d,0x20bdd)
unlock=(0x10b9a,0x10c6a,0x12466,0x1211a,0x20bb0,0x20c98)
def hook(cpu,address,size,user):
 global length
 sp=cpu.reg_read(UC_X86_REG_SP)
 if address in lock+unlock:
  assert bytes(cpu.mem_read(0x30000+sp,2))==struct.pack('<H',0x6000)
  cpu.reg_write(UC_X86_REG_AX,0x6200);cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,(address&0xffff)+5)
 elif address in (0x10baa,0x20bcd):
  flags,size,handle=struct.unpack('<HHH',cpu.mem_read(0x30000+sp,6));assert flags==0x42 and handle==0x6000 and size>=length
  cpu.mem_write(0x36200+length,bytes(size-length));length=size;cpu.reg_write(UC_X86_REG_AX,handle);cpu.reg_write(UC_X86_REG_SP,sp+6);cpu.reg_write(UC_X86_REG_IP,(address&0xffff)+5)
cpu.hook_add(UC_HOOK_CODE,hook)
hash=hashlib.sha256();templates=[]
for name,start,mode,subtype,container in [('bag',0xa58,1,1,True),('quantity-container',0xa58,2,13,True),('weapon',0x23ea,1,2,False)]+[(f'quantity-{i}',0x20d8,0,i,False) for i in range(1,5)]:
 record=bytearray(45 if container else 22);length=len(record)
 if container:record[9]=128;struct.pack_into('<H',record,38,1);record[20:28]=b'\xff'*8
 else:record[10]=0x10
 cpu.mem_write(0x36200,bytes(256));cpu.mem_write(0x36200,bytes(record));cpu.mem_write(0x36000,struct.pack('<H',0x6200));cpu.mem_write(0x3f000,struct.pack('<6H',0xf000,0x1000,mode,0,subtype,0x6000));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000)
 cpu.emu_start(0x10000+start,0x1f000,count=3000)
 assert cpu.reg_read(UC_X86_REG_IP)==0xf000 and cpu.reg_read(UC_X86_REG_SP)==0xf00c and cpu.reg_read(UC_X86_REG_AX)==0x6000, (name,hex(cpu.reg_read(UC_X86_REG_CS)),hex(cpu.reg_read(UC_X86_REG_IP)),hex(cpu.reg_read(UC_X86_REG_SP)),hex(cpu.reg_read(UC_X86_REG_AX)))
 raw=bytes(cpu.mem_read(0x36200,length));hash.update(struct.pack('<H',length)+raw);templates.append(dict(name=name,hex=raw.hex()))
result=dict(cases=7,sourceSha256=hashlib.sha256(source).hexdigest(),resultsSha256=hash.hexdigest(),segmentSha256=hashlib.sha256(original).hexdigest(),templates=templates,limitations=['Successful zero-initialized item/container allocations and reallocations, logical lock/unlock shims. Original weapon effect-record helper executes through one in-memory far-call relocation.','Only deterministic starting builder arguments; no random item generation, New Game identification/equipment effects, heap failure or pointer binding into parent containers.'])
(root/'CastleOfTheWinds/evidence/ghidra/starting-items-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
