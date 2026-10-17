"""Original DOS calendar-to-RNG seed conversion with shipped timezone and native DST rules."""
import calendar,hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8);return source[sector<<shift:(sector<<shift)+size]
code=segment(3);data=segment(32);cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code);cpu.mem_write(0x30000,data)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
# Skip only already-completed one-time TZ environment setup; retain shipped offset28800/DST1.
cpu.mem_write(0x30cd4,b'\x01\x00');assert struct.unpack_from('<iH',data,0x9cc)==(28800,1)
cases=[]
for year in range(1980,2100):
 for month in (4,10):
  for day in range(1,calendar.monthrange(year,month)[1]+1):
   for hour,minute,second in ((0,59,59),(1,0,0),(1,59,59),(2,0,0),(23,59,59)):cases.append((year,month,day,hour,minute,second))
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
for i in range(4096):
 year=1980+rand()%120;month=1+rand()%12;day=1+rand()%calendar.monthrange(year,month)[1];cases.append((year,month,day,rand()%24,rand()%60,rand()%60))
digest=hashlib.sha256()
for year,month,day,hour,minute,second in cases:
 cpu.mem_write(0x3f806,struct.pack('<6H',year-1980,month,day,hour,minute,second));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000)
 cpu.emu_start(0x12026,0x1210e,count=3000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x210e and cpu.reg_read(UC_X86_REG_SP)==0xf000
 value=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16);digest.update(struct.pack('<I',value))
result=dict(cases=len(cases),sourceSha256=hashlib.sha256(source).hexdigest(),codeSegmentSha256=hashlib.sha256(code).hexdigest(),clockTableSha256=hashlib.sha256(data[0x9ac:0x9d2]).hexdigest(),resultsSha256=digest.hexdigest(),encoding='For each1980..2099 year,April/October all dates,times00:59:59,01:00:00,01:59:59,02:00:00,23:59:59; then4096LCGdates; uint32 seedLE',limitations=['Native1010:201c conversion,279a initialized guard,28ba DST and multiply/division helpers execute without hooks/relocations. TZ environment initialization is already completed; shipped timezone28800 andDST1 retained. DOS date/time sampling and midnight reread behavior outside this bounded conversion.'])
(root/'CastleOfTheWinds/evidence/ghidra/startup-clock-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
