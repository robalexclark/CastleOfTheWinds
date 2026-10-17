"""Native default adjacent turns, actual hit/damage and timing; UI presentation is logged."""
import contextlib,io,runpy,struct,hashlib,json,copy,gzip,argparse
parser=argparse.ArgumentParser();parser.add_argument("--lethal",action="store_true");parser.add_argument("--messages",action="store_true");options=parser.parse_args();lethal=options.lethal;messages=options.messages
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
events=[];texts=[]
def melee_hook(cpu,address,size,user):
 if messages and address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 presentation={segments[20]['address']+0x1418:6,segments[20]['address']+0x1326:6,segments[9]['address']+0xf08:8,segments[9]['address']+0x1120:4,segments[9]['address']+0x298:4,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2}
 if messages:
  for entry in (0xf08,0x1120,0x298):presentation.pop(segments[9]['address']+entry,None)
 if address in presentation:
  sp=cpu.reg_read(UC_X86_REG_SP);n=presentation[address];events.append(dict(address=address,args=bytes(cpu.mem_read(0xd0000+sp+4,n)).hex()));ret(n);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=melee_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
def snapshot():
 return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
traces=[];actors=[a['handle'] for a in result['actors'][:3]]
for i in range(192):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 actor=actors[i%3];pointer,n=native['heap'][actor];raw=bytearray(record(actor));raw[10]=15;raw[11]=4 if i%7==0 else 0;raw[21]=255
 if messages:raw[37]=(raw[37]&240)|(1+(i//3)%3)
 clock=struct.unpack_from('<I',raw,14)[0];cost=50*raw[7]//raw[6];cpu.mem_write(0xd0000+pointer,bytes(raw));cpu.mem_write(0xd3cfa,struct.pack('<I',clock+cost));cpu.mem_write(0xd4d1c,bytes((raw[22],raw[23]+1)))
 cpu.mem_write(0xd4cfc,struct.pack('<H',1+i%3 if lethal else 1000));cpu.mem_write(0xd4eb2,struct.pack('<I',0x12345678+i*1234567));cpu.mem_write(0xd4d28,bytes((i%31,)));cpu.mem_write(0xd0098,bytes(2))
 for r in range(11):cpu.mem_write(0xd4918+r*2,struct.pack('<h',(-1,0,1)[(i//3)%3]))
 before=snapshot();events=[];texts=[];call(19,0x874,[0,0,0,1,actor]);activity=cpu.reg_read(UC_X86_REG_AX);traces.append(dict(actor=actor,before=before,after=snapshot(),activity=activity,events=events,**(dict(texts=texts) if messages else {})))
folder=root/'CastleOfTheWinds/evidence/ghidra'
with gzip.open(folder/('entity-messages-lethal-melee-episode-1.json.gz' if messages and lethal else 'entity-messages-melee-episode-1.json.gz' if messages else 'entity-lethal-melee-episode-1.json.gz' if lethal else 'entity-melee-episode-1.json.gz'),'wt') as output:output.write(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual0874,1fd8,2044,21b4,224c,268a on constructed creatures; lethal fixture also runs original phase setter and death-reason formatter.' if lethal else 'Actual0874,1fd8,2044,21b4,224c,268a on constructed creatures. Health1000 avoids death.','Actual0f08/1120/0298 and1060 text formatting execute with1..3 repetitions; final display strings are logged. Sound/status/map presentation shimmed;1628 returns0.' if messages else 'Sound/messages/status/map rendering are logged shims;1628 draw predicate returns0. Death from normal phase1 only; no phase2 menu restoration, player attack or Windows rendering claim.']),separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(traces),damaging=sum(bytes.fromhex(t['before']['data'])[0x4cfc:0x4cfe]!=bytes.fromhex(t['after']['data'])[0x4cfc:0x4cfe] for t in traces)),indent=2))
