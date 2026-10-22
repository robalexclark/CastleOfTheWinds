"""Native125a attacks, kills, progression, loot merges and kill-time effect cleanup."""
import contextlib,io,runpy,struct,hashlib,json,copy,gzip,argparse
parser=argparse.ArgumentParser();parser.add_argument("--dispatch",action="store_true");parser.add_argument("--lethal",action="store_true");parser.add_argument("--level-up",action="store_true");parser.add_argument("--floor-loot",action="store_true");parser.add_argument("--floor-full",action="store_true");parser.add_argument("--nested-loot",action="store_true");parser.add_argument("--purse-loot",action="store_true");parser.add_argument("--linked-group",action="store_true");parser.add_argument("--effect-cleanup",action="store_true");options=parser.parse_args();level_up=options.level_up;floor_full=options.floor_full;nested_loot=options.nested_loot;purse_loot=options.purse_loot;effect_cleanup=options.effect_cleanup;floor_loot=options.floor_loot or floor_full or nested_loot or purse_loot;dispatch=options.dispatch;lethal=options.lethal or level_up or floor_loot or dispatch or effect_cleanup;linked_group=options.linked_group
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
player_roots=[handle for handle in native['heap'] if len(record(handle))>=115 and record(handle)[0]==0 and record(handle)[1]==0 and record(handle)[9]&128 and struct.unpack_from('<H',record(handle),36)[0]==15]
assert len(player_roots)==1
native_player_bag=struct.unpack_from('<H',record(player_roots[0]),43+13*5)[0];assert native_player_bag and record(native_player_bag)[9]&128
def snapshot():
 state=dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
 if effect_cleanup or purse_loot:state['nextHandle']=native['next_handle']
 return state
traces=[]
def clone_inventory(handle):
 raw=bytearray(record(handle));call(12,0x1f58,[len(raw),0x42]);cloned=cpu.reg_read(UC_X86_REG_AX);pointer,_=native['heap'][cloned];cpu.mem_write(0xd0000+pointer,bytes(raw))
 if raw[9]&128:
  for slot in range(struct.unpack_from('<H',raw,36)[0]):
   child=struct.unpack_from('<H',raw,43+slot*5)[0]
   if child:
    copy=clone_inventory(child);struct.pack_into('<H',raw,43+slot*5,copy);cpu.mem_write(0xd0000+pointer,bytes(raw))
 return cloned
for i in range(24 if linked_group else 96):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(heap);native['next_handle']=next_handle
 actor=actors[i%3];pointer,n=native['heap'][actor];raw=bytearray(record(actor));struct.pack_into('<HH',raw,2,1+i%3 if lethal else 1000,1000);raw[10]=14 if (i>>2)&1 else 142;raw[11]=2;raw[26]=(i*13)&255
 if linked_group:
  raw[10]=14;raw[27]=2
  for peer in actors:
   if peer==actor:continue
   peer_pointer,_=native['heap'][peer];peer_raw=bytearray(record(peer));peer_raw[27]=2 if peer==actors[(i+1)%3] else 0;cpu.mem_write(0xd0000+peer_pointer,bytes(peer_raw))
 cpu.mem_write(0xd0000+pointer,bytes(raw))
 cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+i*1234567)&0xffffffff));cpu.mem_write(0xd4d1c,bytes((raw[22],raw[23]+1)))
 obj=next(o['handle'] for o in objects if struct.unpack_from('<H',bytes.fromhex(o['hex']))[0]==actor)
 if floor_loot:
  floor_handle=next(o['handle'] for o in objects if o['index']==2);floor_pointer,_=native['heap'][floor_handle];floor=struct.unpack_from('<H',record(floor_handle),2)[0];object_pointer,_=native['heap'][obj]
  cpu.mem_write(0xd0000+floor_pointer+2,bytes(2));cpu.mem_write(0xd0000+object_pointer+2,struct.pack('<H',floor))
  if purse_loot:
   native_wallet=struct.unpack_from('<H',record(player_roots[0]),43+14*5)[0];assert native_wallet and record(native_wallet)[0:2]==b'\x10\x0d'
   floor=clone_inventory(native_wallet);cpu.mem_write(0xd0000+object_pointer+2,struct.pack('<H',floor))
   if i%3==1:
    purse_pointer,_=native['heap'][floor];purse=bytearray(record(floor));struct.pack_into('<II',purse,20,*struct.unpack_from('<II',purse,12));cpu.mem_write(0xd0000+purse_pointer,bytes(purse))
  if floor_full:
   p,old_size=native['heap'][floor];native['heap'][floor]=(p,55);cpu.mem_write(0xd0000+p+old_size,bytes(55-old_size));cpu.mem_write(0xd0000+p+9,b'\xc0');cpu.mem_write(0xd0000+p+38,struct.pack('<H',3))
  loot=struct.unpack_from('<H',record(actor),8)[0]
  if loot:
   name=b'Goblin loot\0';call(12,0x1f58,[len(name),0x42]);name_handle=cpu.reg_read(UC_X86_REG_AX);name_pointer,_=native['heap'][name_handle];cpu.mem_write(0xd0000+name_pointer,name);loot_pointer,_=native['heap'][loot];cpu.mem_write(0xd0000+loot_pointer+6,struct.pack('<H',name_handle))
   coin=struct.unpack_from('<H',record(loot),43)[0];coin_raw=record(coin)
   for extra in range(2):
    call(12,0x1f58,[len(coin_raw),0x42]);child=cpu.reg_read(UC_X86_REG_AX);p,_=native['heap'][child];cpu.mem_write(0xd0000+p,coin_raw);call(14,0x162,[0,65535,loot,child]);assert cpu.reg_read(UC_X86_REG_AX)==1
   if purse_loot and i%3==2:
    purse_child=clone_inventory(native_wallet);call(14,0x162,[0,65535,loot,purse_child]);assert cpu.reg_read(UC_X86_REG_AX)==1
   if nested_loot and raw[1]==6:
    bag=clone_inventory(native_player_bag);call(14,0x162,[0,65535,loot,bag]);assert cpu.reg_read(UC_X86_REG_AX)==1
 if level_up:
  call(12,0x12a4,[]);threshold=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16);cpu.mem_write(0xd4d06,struct.pack('<II',threshold-1,threshold-1))
 if effect_cleanup:
  group=i%7;other=actors[(i+1)%len(actors)]
  rows={1:[(2,0x41,actor,101,201),(3,0x90,other,102,202),(4,0x42,other,103,203)],
        2:[(2,0x43,other,111,211),(3,0x90,other,112,212),(4,0x41,actor,113,213),(5,0x44,other,114,214)],
        3:[(2,0x41,actor,121,221),(3,0x42,actor,122,222)],
        4:[(2,0x90,other,131,231),(3,0x43,other,132,232)],
        5:[(2,0x41,other,141,241),(3,0x42,other,142,242)]}.get(group,[])
  if rows:
   capacity=len(rows)+2;queue=bytearray(4+capacity*10);struct.pack_into('<HH',queue,0,len(rows),capacity)
   for row,values in enumerate(rows):struct.pack_into('<5H',queue,4+row*10,*values)
   call(12,0x1f58,[len(queue),0x42]);queue_handle=cpu.reg_read(UC_X86_REG_AX);queue_pointer,_=native['heap'][queue_handle];cpu.mem_write(0xd0000+queue_pointer,bytes(queue));cpu.mem_write(0xd4154,struct.pack('<H',queue_handle))
  if group in (2,3,4,5,6):cpu.mem_write(0xd4de0,struct.pack('<5H',10,0x45 if group!=5 else 0x41,actor,0x1234,0x5678))
 if dispatch:
  cpu.mem_write(0xd0330,struct.pack('<H',9 if i%16==15 else 0))
  cpu.mem_write(0xd4d14,struct.pack('<3H',3,2,25 if i%2 else 175))
  cpu.mem_write(0xd4cfc,struct.pack('<2H',1 if i%4==0 else 1000,1200));cpu.mem_write(0xd4eb6,b'\1')
  now=struct.unpack('<I',cpu.mem_read(0xd3cfa,4))[0]
  for other in actors:
   p,_=native['heap'][other];cpu.mem_write(0xd0000+p+14,struct.pack('<I',now))
 before=snapshot();texts=[];pauses=[];call(9,0,[7]) if dispatch else call(9,0x125a,[obj]);trace=dict(actor=actor,objectHandle=obj,before=before,after=snapshot(),texts=texts,pauses=pauses)
 if purse_loot:trace['purseMode']=('coin-stack','capacity-refusal','nested-purse')[i%3]
 if effect_cleanup:trace['dead']=actor not in native['heap']
 traces.append(trace)
if effect_cleanup:
 killed_by_group={g:sum(trace['dead'] for index,trace in enumerate(traces) if index%7==g) for g in range(7)}
 assert all(count>0 for count in killed_by_group.values()),killed_by_group
with gzip.open(root/('CastleOfTheWinds/evidence/ghidra/player-effect-cleanup-kill-episode-1.json.gz' if effect_cleanup else 'CastleOfTheWinds/evidence/ghidra/player-linked-group-bump-episode-1.json.gz' if linked_group else 'CastleOfTheWinds/evidence/ghidra/player-encounter-level-up-episode-1.json.gz' if dispatch and level_up else 'CastleOfTheWinds/evidence/ghidra/player-encounter-dispatch-episode-1.json.gz' if dispatch else 'CastleOfTheWinds/evidence/ghidra/player-purse-loot-kill-episode-1.json.gz' if purse_loot else 'CastleOfTheWinds/evidence/ghidra/player-floor-full-kill-episode-1.json.gz' if floor_full else 'CastleOfTheWinds/evidence/ghidra/player-nested-loot-kill-episode-1.json.gz' if nested_loot else 'CastleOfTheWinds/evidence/ghidra/player-floor-loot-kill-episode-1.json.gz' if floor_loot else 'CastleOfTheWinds/evidence/ghidra/player-level-up-kill-episode-1.json.gz' if level_up else 'CastleOfTheWinds/evidence/ghidra/player-kill-episode-1.json.gz' if lethal else 'CastleOfTheWinds/evidence/ghidra/player-bump-episode-1.json.gz'),'wt') as output:output.write(json.dumps(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual125a/149e/15e4 execute1090:2a66 and1080:01a4 across seven effect states: targeted queue removal,0x90 preservation,local-current replacement and list release. Scheduler admission with active effects remains guarded.' if effect_cleanup else 'Actual125a invokes1090:2fbe with linked-group members from different species; only members with byte27 bit1 are alerted, without a visibility filter. Other native attack and presentation paths remain as described.' if linked_group else 'Actual125a/149e/15e4/0572/0162 merge creature loot into a native subtype13 purse cloned from the initialized player wallet; UI, presentation and scheduler boundaries remain shimmed.' if purse_loot else 'Actual0000 encounter dispatch,125a attack/kill,0bb0 scheduler and post-turn empty-object cleanup.' if dispatch else 'Actual125a/149e/15e4 and0572/0162 loot merge, with a real nested bag cloned from the player bag into Goblin loot before the kill.' if nested_loot else 'Actual125a/149e/15e4 and0572/0162 loot merge, with three coin records and a named source; full-floor fixture forces partial admission.' if floor_loot else 'Actual125a kill,1320/1398 level gain,0000 spell learning,3914 costs and resumed15e4 cleanup; scripted eligible dialog choice.' if level_up else 'Actual125a,149e,15e4, creature-list removal, loot transfer and experience award with original Dagger; lethal fixture permits kills.' if lethal else 'Actual125a hit/miss, mode3 hostility, damage application and narrative text/RNG execute with normal starting Dagger. Health1000 prevents kills.','Text strings execute and are logged at display; map/status/menu UI and message-ID presentation shimmed. Dialog is scripted. Purse merging is exercised only with a valid player-wallet-derived subtype13 purse; Windows presentation is shimmed. Scheduler time is included only with --dispatch.']),separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(traces),texts=sorted({text for t in traces for text in t['texts']})),indent=2))
