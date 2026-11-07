"""Native1090:0cd6 modes2/3: unique pages, history flags and visible-entity alerting."""
import contextlib,io,runpy,struct,hashlib,json,gzip,copy
from pathlib import Path

with contextlib.redirect_stdout(io.StringIO()):
 base=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in base.items() if not k.startswith('__')})

memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
code=segments[19]['original'];pointer=struct.unpack_from('<H',code,0xa96+74*2)[0]
template=bytes(code[pointer:pointer+34+code[pointer+18]*4]);actors=[a['handle'] for a in result['actors'][:3]]
page_address=segments[17]['address']+0x1aee;page_calls=[];alert_calls=[];entered0cd6=[];text_calls=[]
def interaction_hook(cpu,address,size,user):
 if address==segments[18]['address']+0xcd6:entered0cd6.append(address)
 if address==segments[18]['address']+0x2fbe:alert_calls.append(address)
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,pointer=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4))
  text_calls.append(dict(mode=mode,text=bytes(cpu.mem_read(0xd0000+pointer,256)).split(b'\0')[0].decode('latin1')))
  ret(4);return
 if address==page_address:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,page,parent=struct.unpack('<3H',cpu.mem_read(0xd0000+sp+4,6))
  page_calls.append(dict(mode=mode,page=page,parent=parent))
  cpu.mem_write(0xd0000+0x4d2e+page,b'\x01')
  ret(6);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=interaction_hook

def reset(actor):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 slot,_=native['heap'][actor];base=record(actor);raw=bytearray(template)
 raw[28:30]=base[28:30];raw[22:24]=bytes((23,35));raw[10]=15;raw[26]=0
 assert raw[0]==0x10 and raw[1]==74 and (raw[10]&0x80)==0
 cpu.mem_write(0xd0000+slot,bytes(raw));native['heap'][actor]=(slot,len(raw))

def snapshot():
 return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),
             records={str(h):record(h).hex() for h in sorted(native['heap'])},
             nextHandle=native['next_handle'])

actor=actors[0];traces=[]
for mode,name in ((2,'unique death page'),(3,'first visible interaction')):
 reset(actor);page_calls.clear();alert_calls.clear();entered0cd6.clear()
 if mode==3 and cpu.mem_read(0xd4d35,1)!=b'\0':raise AssertionError('baseline page7 history is already set')
 before=snapshot();call(19,0x7a4,[0,0,0,mode,actor]);after=snapshot()
 if not entered0cd6:raise AssertionError(f'mode{mode} missed dispatcher 1090:0cd6')
 if mode==3 and len(alert_calls)!=1:raise AssertionError('mode3 missed native 1090:2fbe alert')
 if mode==2 and page_calls!=[dict(mode=2,page=10,parent=struct.unpack('<H',cpu.mem_read(0xd4eae,2))[0])]:
  raise AssertionError(('mode2 page call differs',page_calls))
 if mode==3 and page_calls!=[dict(mode=2,page=7,parent=struct.unpack('<H',cpu.mem_read(0xd4eae,2))[0])]:
  raise AssertionError(('mode3 page call differs',page_calls))
 traces.append(dict(name=name,actor=actor,mode=mode,dispatchEntered=len(entered0cd6),before=before,after=after,
                    pages=[x['page'] for x in page_calls],pageCalls=[dict(x) for x in page_calls],alertCalls=len(alert_calls)))

# Repeat mode3 from the actual first-call state: alert still runs; page7 is one-shot.
page_calls.clear();alert_calls.clear();entered0cd6.clear();before=snapshot();call(19,0x7a4,[0,0,0,3,actor]);after=snapshot()
if not entered0cd6 or len(alert_calls)!=1 or page_calls:raise AssertionError(('repeat mode3 differs',page_calls,alert_calls))
traces.append(dict(name='repeat visible interaction',actor=actor,mode=3,dispatchEntered=len(entered0cd6),before=before,after=after,
                    pages=[],pageCalls=[],alertCalls=len(alert_calls)))

# Mode2 on an ordinary (non-unique) species produces the native formatted interaction text.
reset(actor);slot,_=native['heap'][actor];raw=bytearray(record(actor));raw[0]=0
cpu.mem_write(0xd0000+slot,bytes(raw));native['heap'][actor]=(slot,len(raw))
page_calls.clear();alert_calls.clear();entered0cd6.clear();text_calls.clear();before=snapshot()
call(19,0x7a4,[0,0,0,2,actor]);after=snapshot()
if not entered0cd6 or page_calls or len(text_calls)!=1:raise AssertionError(('non-unique mode2 dispatch differs',page_calls,text_calls))
traces.append(dict(name='ordinary species mode2 formatted message',actor=actor,mode=2,dispatchEntered=len(entered0cd6),before=before,after=after,
                   pages=[],pageCalls=[],alertCalls=len(alert_calls),texts=[x['text'] for x in text_calls]))

# Mode3 on an ordinary species forwards to 0874 mode3: alert linked/visible actors and test for a visible Hrungnir page.
reset(actor);slot,_=native['heap'][actor];raw=bytearray(record(actor));raw[0]=0
cpu.mem_write(0xd0000+slot,bytes(raw));native['heap'][actor]=(slot,len(raw))
page_calls.clear();alert_calls.clear();entered0cd6.clear();text_calls.clear();before=snapshot()
call(19,0x7a4,[0,0,0,3,actor]);after=snapshot()
if not entered0cd6 or len(alert_calls)!=1:raise AssertionError(('non-unique mode3 forwarding differs',page_calls,alert_calls))
traces.append(dict(name='ordinary species mode3 default forwarding',actor=actor,mode=3,dispatchEntered=len(entered0cd6),before=before,after=after,
                   pages=[x['page'] for x in page_calls],pageCalls=[dict(x) for x in page_calls],alertCalls=len(alert_calls),texts=[]))

visible_changes=[h for h in traces[1]['after']['records'] if traces[1]['after']['records'][h]!=traces[1]['before']['records'][h]]
if not any(h!=str(actor) for h in visible_changes):raise AssertionError('mode3 did not alert a visible entity other than Hrungnir')
target=root/'CastleOfTheWinds/evidence/ghidra/entity-hrungnir-interactions-episode-1.json.gz'
with gzip.open(target,'wt') as output:
 output.write(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,
  limits=['Actual1090:07a4 dispatcher,1090:0cd6 interaction branches,1090:2fbe alert and10a0:14ce visibility execute against the constructed level2 entity list.',
          'The ordinary-species mode2 branch changes only the message stream; 1048:00ca is shimmed after its text pointer and mode are recorded.',
          'Only the1088:1aee window boundary is shimmed: capture its original mode/page/parent arguments and apply its first original instruction, writing DS:4d2e+page=1. Resource drawing, window creation and the Windows message loop are not represented.']),separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(traces),pages=[trace['pages'] for trace in traces],alerts=[trace['alertCalls'] for trace in traces],texts=[trace.get('texts',[]) for trace in traces],visibleRecordChanges=visible_changes),indent=2))
