"""Original default turns with actual pursuit/entry/relocation; rendering alone is logged."""
import contextlib,io,runpy,struct,hashlib,json,copy,argparse
parser=argparse.ArgumentParser();parser.add_argument("--following",action="store_true");parser.add_argument("--doors",action="store_true");options=parser.parse_args();doors=options.doors;following=options.following or doors
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
door_messages=[]
def movement_hook(cpu,address,size,user):
 if address in (segments[20]['address']+0x1418,segments[20]['address']+0x1326):ret(6);return
 if address==segments[9]['address']+0x298:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,message=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));door_messages.append(message);ret(4);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=movement_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
def snapshot():
 return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
traces=[]
for a in result['actors'][:3]:
 for dx,dy,remember,heading in ([(distance,5,False,d) for distance in ((5,6) if doors else (5,)) for d in range(8)] if following else [(2,0,False,255),(0,2,False,255),(-2,0,False,255),(0,-2,False,255),(1,0,True,255),(0,1,True,255)]):
  cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
  actor=a['handle'];pointer,n=native['heap'][actor];raw=bytearray(record(actor));raw[10]=15;raw[11]=0
  if following:raw[21]=heading;raw[24]=255
  if remember:raw[24]=raw[22]+dy;raw[25]=raw[23]+dx
  clock=struct.unpack_from('<I',raw,14)[0];cost=50*raw[7]//raw[6];cpu.mem_write(0xd0000+pointer,bytes(raw));cpu.mem_write(0xd3cfa,struct.pack('<I',clock+cost));cpu.mem_write(0xd4d1c,bytes((raw[22]+(5 if remember else dy),raw[23]+(5 if remember else dx))))
  if doors:
   vectors=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1));vx,vy=vectors[heading];y,x=raw[22],raw[23]
   for sx,sy in vectors:cpu.mem_write(0xd0ce2+((y+sy)*64+x+sx)*3,b'\0\0')
   cpu.mem_write(0xd0ce2+(y*64+x)*3,b'\1\0');cpu.mem_write(0xd0ce2+((y+vy)*64+x+vx)*3,bytes((16,(heading*17+raw[1])&255)))
   distance=2 if dx==5 else 3
   cpu.mem_write(0xd0ce2+((y+vy*2)*64+x+vx*2)*3,b'\1\0' if dx==5 else b'\0\0')
   cpu.mem_write(0xd0ce2+((y+vy*distance)*64+x+vx*distance)*3,b'\1\0');cpu.mem_write(0xd4d1c,bytes((y+vy*distance,x+vx*distance)))
  door_messages=[]
  before=snapshot();call(19,0x874,[0,0,0,1,actor]);activity=cpu.reg_read(UC_X86_REG_AX);after=snapshot()
  traces.append(dict(actor=actor,before=before,after=after,activity=activity,doorMessages=door_messages))
folder=root/'CastleOfTheWinds/evidence/ghidra';(folder/('entity-door-movement-episode-1.json' if doors else 'entity-direction-movement-episode-1.json' if following else 'entity-live-movement-episode-1.json')).write_text(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual0874,17c6 or pursuit,1b1a and18fe run on constructed level2. Rendering and door messages shimmed only.','One movement-cost turn per fixture; no combat, scheduler or Windows rendering claim.']),separators=(',',':'))+'\n')
print(json.dumps([dict(actor=t['actor'],activity=t['activity']) for t in traces],indent=2))
