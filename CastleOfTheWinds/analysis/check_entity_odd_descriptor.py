"""Actual default AI selects species1's odd-kind descriptor and executes1090:1e62."""
import contextlib,copy,gzip,hashlib,io,json,runpy,struct
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
texts=[];entered=[];events=[]
def special_hook(cpu,address,size,user):
 if address==segments[18]['address']+0x1e62:entered.append(address)
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 presentation={segments[20]['address']+0x1418:6,segments[20]['address']+0x1326:6,segments[9]['address']+0x57e:2,segments[0]['address']+0x1e2e:2}
 if address in presentation:
  sp=cpu.reg_read(UC_X86_REG_SP);n=presentation[address];events.append(dict(address=address,args=bytes(cpu.mem_read(0xd0000+sp+4,n)).hex()));ret(n);return
 if address==segments[11]['address']+0x1628:ret(8,0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=special_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
actor=result['actors'][0]['handle'];pointer,_=heap[actor];base=record(actor);code=segments[19]['original']
template_pointer=struct.unpack_from('<H',code,0xa96+1*2)[0];template=code[template_pointer:template_pointer+34+code[template_pointer+18]*4]
raw=bytearray(template);raw[28:30]=base[28:30]
if not any(raw[35+i*4]&1 for i in range(raw[18])):raise AssertionError('species1 has no odd-kind descriptor')
x,y=base[23],base[22];player_x=x+3 if x+3<64 else x-3
clock=0x40000bb8;seed=next(seed for seed in range(1<<20) if (( (((seed*69069+1)&0xffffffff)>>16)*2)>>16)==1)
raw[10]=15;raw[11]=0;raw[21]=255;raw[22]=y;raw[23]=x;raw[24]=raw[25]=255;struct.pack_into('<H',raw,2,30);struct.pack_into('<H',raw,4,90);struct.pack_into('<I',raw,14,clock-50)
cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
cpu.mem_write(0xd0000+pointer,bytes(raw));native['heap'][actor]=(pointer,len(raw));cpu.mem_write(0xd4d1c,bytes((y,player_x)));cpu.mem_write(0xd3cfa,struct.pack('<I',clock))
for offset,value in zip((0x3d84,0x4dde,0x4be8,0x3cf6),(0,63,0,63)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
for step in range(1,abs(player_x-x)):
 cell=0xd0000+0xce2+((y*64+x+(step if player_x>x else -step))*3);cpu.mem_write(cell,b'\x01')
player_cell=0xd0000+0xce3+(y*64+player_x)*3;cpu.mem_write(player_cell,bytes((cpu.mem_read(player_cell,1)[0]|4,)))
cpu.mem_write(0xd4eb2,struct.pack('<I',seed));cpu.mem_write(0xd4d28,b'\0');cpu.mem_write(0xd0098,b'\x02\0')
before=dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])},nextHandle=native['next_handle'])
texts.clear();events.clear();entered.clear();call(19,0x874,[0,0,0,1,actor]);activity=cpu.reg_read(UC_X86_REG_AX)
after=dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])},nextHandle=native['next_handle'])
if not entered or not activity or not texts:raise AssertionError(dict(entered=len(entered),activity=activity,texts=texts))
folder=root/'CastleOfTheWinds/evidence/ghidra'
trace=dict(actor=actor,before=before,after=after,activity=activity,events=events,texts=texts,special=True,descriptor=bytes(raw[34:42]).hex())
with gzip.open(folder/'entity-odd-descriptor-episode-1.json.gz','wt') as output:
 output.write(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=[trace],limits=['Actual1090:0874 selects species1 template descriptor kind0x45 and calls actual1090:1e62/2044; native message and successful logical heap retained.','Sound, status, viewport drawing and animation calls are shimmed; the fixture covers one due, visible, viewport-contained hit path, not every selection boundary.']),separators=(',',':'))+'\n')
print(json.dumps(dict(cases=1,special=len(entered),activity=activity,texts=texts,descriptor=trace['descriptor'])))
