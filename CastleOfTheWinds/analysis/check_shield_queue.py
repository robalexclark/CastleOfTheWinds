"""Native Shield expiry queue storage, equal-delay ordering, capacity growth and real expiry text/effect."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
texts=[]
def queue_hook(cpu,address,size,user):
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 if address==segments[9]['address']+0x57e:ret(2);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=queue_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])},nextHandle=native['next_handle'])
traces=[]
for case in range(24):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 cpu.mem_write(0xd4ce6,bytes(2));cpu.mem_write(0xd4e1e,bytes(10));operations=[]
 for n in range(1+case%9):
  duration=(11,4,11,20,1,4,11,2,65535)[(n+case)%9];before=snapshot();texts=[]
  call(17,0,[0,0,65530,3,duration,0x4ce6,0x4e1e]);assert cpu.reg_read(UC_X86_REG_AX)==1
  operations.append(dict(kind='insert',elapsed=duration,before=before,after=snapshot(),texts=texts))
 for elapsed in (0,1,3,7,50,65535):
  before=snapshot();texts=[];call(17,0x2e4,[elapsed,0x4ce6,0x4e1e]);operations.append(dict(kind='advance',elapsed=elapsed,before=before,after=snapshot(),texts=texts))
 traces.extend(operations)
cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
cpu.mem_write(0xd4ce6,bytes(2));cpu.mem_write(0xd4e1e,bytes(10));cpu.mem_write(0xd4942,struct.pack('<H',1))
before=snapshot();texts=[];call(17,0,[0,0,65535,93,30,0x4ce6,0x4e1e]);assert cpu.reg_read(UC_X86_REG_AX)==1
traces.append(dict(kind='insertDetectMonsters',elapsed=30,before=before,after=snapshot(),texts=texts))
before=snapshot();texts=[];call(17,0x2e4,[30,0x4ce6,0x4e1e])
traces.append(dict(kind='advance',elapsed=30,before=before,after=snapshot(),texts=texts))
cpu.mem_write(0xd492e,struct.pack('<H',1))
before=snapshot();texts=[];call(17,0,[0,0,65535,62,30,0x4ce6,0x4e1e]);assert cpu.reg_read(UC_X86_REG_AX)==1
traces.append(dict(kind='insertLevitation',elapsed=30,before=before,after=snapshot(),texts=texts))
before=snapshot();texts=[];call(17,0x2e4,[30,0x4ce6,0x4e1e])
traces.append(dict(kind='advanceLevitation',elapsed=30,before=before,after=snapshot(),texts=texts))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual1080:0000 insertion and02e4/0332 expiry execute for the Shield reversal, Detect Monsters type93 counter and Levitation type62 counter; original messages are captured. Successful logical heap imports; display/status boundaries logged.','Synthetic Shield queues with1..9 records, equal/earlier/later durations and zero/partial/full advancement, plus native 30-unit Detect Monsters and Levitation effects and their last-counter expiries. No full scheduler, cast animation, allocation failure, other effect types or Windows drawing claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/shield-queue-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),texts=sorted({text for t in traces for text in t['texts']})),indent=2))
