"""Full native scheduler with live Shield expiry queues and original effect messages."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_shield_queue.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
texts=[]
def shield_scheduler_hook(cpu,address,size,user):
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 presentation={segments[20]['address']+0x1418:6,segments[20]['address']+0x1326:6,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2,segments[0]['address']+0x1e46:0}
 if address in presentation:ret(presentation[address]);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 queue_hook(cpu,address,size,user)
store_hook.__globals__['hook']=shield_scheduler_hook
traces=[]
for case in range(72):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 cpu.mem_write(0xd4ce6,bytes(2));cpu.mem_write(0xd4e1e,bytes(10))
 for n in range(1+case%6):
  duration=(1,2,1,11,3,2)[(case+n)%6];call(17,0,[0,0,65530,3,duration,0x4ce6,0x4e1e])
  defense=struct.unpack('<H',cpu.mem_read(0xd4d0e,2))[0];cpu.mem_write(0xd4d0e,struct.pack('<H',(defense+6)&65535))
 for offset in (0x504,0x506,0x4154,0x4de0):cpu.mem_write(0xd0000+offset,bytes(2))
 cpu.mem_write(0xd4cf4,bytes(4));cpu.mem_write(0xd4c52,bytes((7,23,5,9,11 if case&1 else 0,4,9)))
 elapsed=(1,25,50,100,600,6600)[case//6%6];stop=(case//36)%2
 before=snapshot();texts=[];call(12,0xbb0,[stop,elapsed]);success=cpu.reg_read(UC_X86_REG_AX)
 traces.append(dict(before=before,after=snapshot(),elapsed=elapsed,stop=bool(stop),success=bool(success),texts=texts))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual1058:0bb0 scheduler/calendar,1080 player expiry storage/real Shield callback and original strings; original inactive creatures/list retained. Successful logical heap and UI/sound/input presentation shims.','72 boundary/calendar/elapsed/stop states,1..6 Shield expiries; no cast animation, active world/periodic effects, spawning, attribute debuff recovery or Windows drawing claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/shield-scheduler-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),expiryMessages=sum(len(t['texts']) for t in traces)),indent=2))
