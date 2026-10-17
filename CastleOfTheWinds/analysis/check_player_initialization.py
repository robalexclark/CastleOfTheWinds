"""Native new-player field initialization before starting inventory creation.
Actual 1080:15a0 runs via one memory-only far-call relocation; status display is logged.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(index):
 sector,size=struct.unpack_from('<HH',source,table+index*8);return source[sector<<shift:(sector<<shift)+size]
code=segment(1);helper=segment(16)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code);cpu.mem_write(0x20000,helper)
assert code[0x3218:0x321d]==bytes.fromhex('9aa015ffff');cpu.mem_write(0x1321b,struct.pack('<H',0x2000))
refresh=[]
def hook(cpu,address,size,user):
 if address in (0x2164f,0x216ac):
  sp=cpu.reg_read(UC_X86_REG_SP);value=struct.unpack('<H',cpu.mem_read(0x30000+sp,2))[0];assert value in (0,1);refresh.append(value)
  cpu.reg_write(UC_X86_REG_SP,sp+2);cpu.reg_write(UC_X86_REG_IP,address-0x20000+5)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
# Include preserved bytes around every write; stack below f000 is outside the compared region.
ranges=[(0x3cf8,8),(0x4916,68),(0x4c50,24),(0x4ce6,90)]
digest=hashlib.sha256();cases=4096
for case in range(cases):
 data=bytearray([case&255])*65536
 for offset,length in ranges:
  data[offset:offset+length]=bytes(rand(256) for _ in range(length))
 # Select creation-valid values independently; total point-spend legality is enforced by the creation caller.
 data[0x4cec:0x4cf0]=bytes(20+rand(53) for _ in range(4));data[0x4dea:0x4dec]=b'\0\0'
 cpu.mem_write(0x30000,bytes(data))
 for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000)]:cpu.reg_write(reg,value)
 refresh.clear();cpu.emu_start(0x13194,0x1324a,count=2000)
 assert cpu.reg_read(UC_X86_REG_CS)==0x1000 and cpu.reg_read(UC_X86_REG_IP)==0x324a and cpu.reg_read(UC_X86_REG_SP)==0xf000
 assert refresh==[1,0]
 for offset,length in ranges:digest.update(cpu.mem_read(0x30000+offset,length))
 digest.update(bytes(refresh))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=cases,resultsSha256=digest.hexdigest(),ranges=[dict(segment=2,start=0x3194,endExclusive=0x324a,sha256=hashlib.sha256(code[0x3194:0x324a]).hexdigest()),dict(segment=17,start=0x15a0,endExclusive=0x17da,sha256=hashlib.sha256(helper[0x15a0:0x17da]).hexdigest())],encoding='for each case DS windows 3cf8+8,4916+68,4c50+24,4ce6+90 then refresh bytes 1,0',generator='LCG12345678; each window random bytes, then four attributes20+Rand53; inventory handle zero; each byte Rand256=(seed>>8)%256 after seed=1664525*seed+1013904223 modulo32',limitations=['Initializer slice3194..324a, actual derived15a0 and strength175e execute.','Player inventory absent, as before original starting-inventory creation. Status refresh calls are logged/skipped.','Prior resource disposal, item creation/equipment, world initialization, random seeding and dialogs are not executed.','Selected attribute components20..72 can include allocations not admitted by total point budget; no episode-two parity.'])
(root/'CastleOfTheWinds/evidence/ghidra/episode-1-player-initialization/oracle.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
