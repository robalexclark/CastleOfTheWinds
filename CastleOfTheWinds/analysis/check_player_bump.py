"""Native125a attacks, kills, progression and floor-loot merges on second-area creatures."""
import contextlib,io,runpy,struct,hashlib,json,copy,gzip,argparse
parser=argparse.ArgumentParser();parser.add_argument("--dispatch",action="store_true");parser.add_argument("--lethal",action="store_true");parser.add_argument("--level-up",action="store_true");parser.add_argument("--floor-loot",action="store_true");parser.add_argument("--floor-full",action="store_true");options=parser.parse_args();level_up=options.level_up;floor_full=options.floor_full;floor_loot=options.floor_loot or floor_full;dispatch=options.dispatch;lethal=options.lethal or level_up or floor_loot or dispatch
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
texts=[];pauses=[]
def bump_hook(cpu,address,size,user):
 if dispatch:
  presentation={segments[0]['address']+0x1e2e:2,segments[0]['address']+0x1e46:0}
  if address in presentation:ret(presentation[address]);return
  if address==segments[11]['address']+0x1628:ret(8,0);return
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));assert mode in (0,1);texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 if address in (segments[20]['address']+0x1326,segments[20]['address']+0x1418):ret(6);return
 if address==segments[9]['address']+0x298:ret(4);return
 if address==segments[9]['address']+0x57e:ret(2);return
 if address==segments[21]['address']+0x1e5c:ret(0);return
 if level_up and address==segments[11]['address']+0x14ac:
  level=struct.unpack('<H',cpu.mem_read(0xd4d04,2))[0];table=bytes(cpu.mem_read(0xd063a,432));choices=[]
  for j in range(32):
   if table[j*12+2]>max(1,level//2):break
   if table[j*12+4]==255:choices.append(j)
  assert choices;choice=choices[(i+level)%len(choices)];pauses.append(dict(state=snapshot(),texts=texts.copy(),choice=choice))
  sp=cpu.reg_read(UC_X86_REG_SP)-6;cpu.mem_write(0xd0000+sp,struct.pack('<3H',0x14e9,segments[11]['address']>>4,choice));cpu.reg_write(UC_X86_REG_SP,sp);cpu.reg_write(UC_X86_REG_CS,segments[21]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=bump_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];actors=[a['handle'] for a in result['actors'][:3]];objects=result['objects']
def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
traces=[]
for i in range(96):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 actor=actors[i%3];pointer,n=native['heap'][actor];raw=bytearray(record(actor));struct.pack_into('<HH',raw,2,1+i%3 if lethal else 1000,1000);raw[10]=14 if (i>>2)&1 else 142;raw[11]=2;raw[26]=(i*13)&255;cpu.mem_write(0xd0000+pointer,bytes(raw))
 cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+i*1234567)&0xffffffff));cpu.mem_write(0xd4d1c,bytes((raw[22],raw[23]+1)))
 obj=next(o['handle'] for o in objects if struct.unpack_from('<H',bytes.fromhex(o['hex']))[0]==actor)
 if floor_loot:
  floor_handle=next(o['handle'] for o in objects if o['index']==2);floor_pointer,_=native['heap'][floor_handle];floor=struct.unpack_from('<H',record(floor_handle),2)[0];object_pointer,_=native['heap'][obj]
  cpu.mem_write(0xd0000+floor_pointer+2,bytes(2));cpu.mem_write(0xd0000+object_pointer+2,struct.pack('<H',floor))
  if floor_full:
   p,old_size=native['heap'][floor];native['heap'][floor]=(p,55);cpu.mem_write(0xd0000+p+old_size,bytes(55-old_size));cpu.mem_write(0xd0000+p+9,b'\xc0');cpu.mem_write(0xd0000+p+38,struct.pack('<H',3))
  loot=struct.unpack_from('<H',record(actor),8)[0]
  if loot:
   name=b'Goblin loot\0';call(12,0x1f58,[len(name),0x42]);name_handle=cpu.reg_read(UC_X86_REG_AX);name_pointer,_=native['heap'][name_handle];cpu.mem_write(0xd0000+name_pointer,name);loot_pointer,_=native['heap'][loot];cpu.mem_write(0xd0000+loot_pointer+6,struct.pack('<H',name_handle))
   coin=struct.unpack_from('<H',record(loot),43)[0];coin_raw=record(coin)
   for extra in range(2):
    call(12,0x1f58,[len(coin_raw),0x42]);child=cpu.reg_read(UC_X86_REG_AX);p,_=native['heap'][child];cpu.mem_write(0xd0000+p,coin_raw);call(14,0x162,[0,65535,loot,child]);assert cpu.reg_read(UC_X86_REG_AX)==1
 if level_up:
  call(12,0x12a4,[]);threshold=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16);cpu.mem_write(0xd4d06,struct.pack('<II',threshold-1,threshold-1))
 if dispatch:
  cpu.mem_write(0xd0330,struct.pack('<H',9 if i%16==15 else 0))
  cpu.mem_write(0xd4d14,struct.pack('<3H',3,2,25 if i%2 else 175))
  cpu.mem_write(0xd4cfc,struct.pack('<2H',1 if i%4==0 else 1000,1200));cpu.mem_write(0xd4eb6,b'\1')
  now=struct.unpack('<I',cpu.mem_read(0xd3cfa,4))[0]
  for other in actors:
   p,_=native['heap'][other];cpu.mem_write(0xd0000+p+14,struct.pack('<I',now))
 before=snapshot();texts=[];pauses=[];call(9,0,[7]) if dispatch else call(9,0x125a,[obj]);traces.append(dict(actor=actor,objectHandle=obj,before=before,after=snapshot(),texts=texts,pauses=pauses))
with gzip.open(root/('CastleOfTheWinds/evidence/ghidra/player-encounter-level-up-episode-1.json.gz' if dispatch and level_up else 'CastleOfTheWinds/evidence/ghidra/player-encounter-dispatch-episode-1.json.gz' if dispatch else 'CastleOfTheWinds/evidence/ghidra/player-floor-full-kill-episode-1.json.gz' if floor_full else 'CastleOfTheWinds/evidence/ghidra/player-floor-loot-kill-episode-1.json.gz' if floor_loot else 'CastleOfTheWinds/evidence/ghidra/player-level-up-kill-episode-1.json.gz' if level_up else 'CastleOfTheWinds/evidence/ghidra/player-kill-episode-1.json.gz' if lethal else 'CastleOfTheWinds/evidence/ghidra/player-bump-episode-1.json.gz'),'wt') as output:output.write(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual0000 encounter dispatch,125a attack/kill,0bb0 scheduler and post-turn empty-object cleanup.' if dispatch else 'Actual125a/149e/15e4 and0572/0162 loot merge, with three coin records and a named source; full-floor fixture forces partial admission.' if floor_loot else 'Actual125a kill,1320/1398 level gain,0000 spell learning,3914 costs and resumed15e4 cleanup; scripted eligible dialog choice.' if level_up else 'Actual125a,149e,15e4, creature-list removal, loot transfer and experience award with original Dagger; lethal fixture permits kills.' if lethal else 'Actual125a hit/miss, mode3 hostility, damage application and narrative text/RNG execute with normal starting Dagger. Health1000 prevents kills.','Text strings execute and are logged at display; map/status/menu UI and message-ID presentation shimmed. Dialog is scripted. No interactive UI, active effect cleanup, nested/purse merge or Windows execution claim. Scheduler time is included only with --dispatch.']),separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(traces),texts=sorted({text for t in traces for text in t['texts']})),indent=2))
