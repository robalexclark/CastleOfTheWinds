"""Execute original0846 date/time/date wrapper and201c conversion with controlled DOS responses."""
from pathlib import Path
from datetime import datetime,timedelta
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
code_base=segments[2]['address'];offset,selector=struct.unpack('<2H',cpu.mem_read(code_base+0x85d,4));dos_address=(selector<<4)+offset;assert stubs[dos_address][0]==1
original_hook=hook;samples=[];read_index=0
cpu.mem_write(code_base+0x10,struct.pack('<H',1));cpu.mem_write(0xd0cd4,struct.pack('<H',1))
def sampling_hook(cpu,address,size,user):
 global read_index
 if address==dos_address:
  sample=samples[read_index];operation=(cpu.reg_read(UC_X86_REG_AX)>>8)&255
  assert operation==([0x2a,0x2c,0x2a][read_index]);read_index+=1
  if operation==0x2a:cpu.reg_write(UC_X86_REG_CX,sample.year);cpu.reg_write(UC_X86_REG_DX,(sample.month<<8)|sample.day)
  else:cpu.reg_write(UC_X86_REG_CX,(sample.hour<<8)|sample.minute);cpu.reg_write(UC_X86_REG_DX,(sample.second<<8)|(sample.microsecond//10000))
  ret(0);return
 original_hook(cpu,address,size,user)
cpu.hook_del(hook_handle);hook_handle=cpu.hook_add(UC_HOOK_CODE,sampling_hook)
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
h=hashlib.sha256()
import calendar
for test in range(8192):
 year=1981+rand()%118;month=1+rand()%12;day=1+rand()%calendar.monthrange(year,month)[1];hour=rand()%24;minute=rand()%60;second=rand()%60
 first=datetime(year,month,day);time=first.replace(hour=hour,minute=minute,second=second);last=first
 if test%8==1:time=time.replace(hour=23,minute=59,second=59);last=first+timedelta(days=1)
 if test%8==2:time=time.replace(hour=0,minute=0,second=0);last=first+timedelta(days=1)
 if test%8==3:time=time.replace(hour=23);last=first.replace(year=year+1,day=min(day,calendar.monthrange(year+1,month)[1]))
 if test%8==4:time=time.replace(hour=22);last=first+timedelta(days=1)
 if test%8==5:time=time.replace(hour=23);last=first-timedelta(days=1)
 if test%8==6:time=time.replace(hour=0);last=first-timedelta(days=1)
 samples=[first,time,last];read_index=0;pointer=0xe100 if test%2==0 else 0;cpu.mem_write(0xde100,bytes.fromhex('01020304'));cpu.mem_write(0xde000,struct.pack('<3H',0xf000,segments[1]['address']>>4,pointer))
 for reg,value in [(UC_X86_REG_CS,code_base>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 cpu.emu_start(code_base+0x846,segments[1]['address']+0xf000,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==0xf000 and read_index==3
 value=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16);h.update(struct.pack('<I',value));stored=bytes(cpu.mem_read(0xde100,4));assert stored==(struct.pack('<I',value) if pointer else bytes.fromhex('01020304'));h.update(stored)
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,resultsSha256=h.hexdigest(),limits=['Actual0846 sampling wrapper,201c calendar conversion and native DST execute. DOS date/time responses are controlled; shipped initialized TZ defaults retained.','Regular reads, midnight/date reversal and synthetic year-only changes exercise month/day-only comparison. Host OS timezone-environment setup and other dates outside the established conversion domain remain separate.'])
(root/'CastleOfTheWinds/evidence/ghidra/clock-sampling-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
