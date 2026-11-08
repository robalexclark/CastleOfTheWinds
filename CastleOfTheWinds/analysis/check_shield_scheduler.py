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
 traces.append(dict(before=before,after=snapshot(),elapsed=elapsed,stop=bool(stop),success=bool(success),texts=texts[:]))
cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
cpu.mem_write(0xd4ce6,bytes(2));cpu.mem_write(0xd4e1e,struct.pack('<5H',1,62,0xffff,0,0));cpu.mem_write(0xd492e,struct.pack('<H',1))
for offset in (0x504,0x506,0x4154,0x4de0):cpu.mem_write(0xd0000+offset,bytes(2))
cpu.mem_write(0xd4cf4,bytes(4));cpu.mem_write(0xd4c52,bytes(7))
level=struct.unpack('<H',cpu.mem_read(0xd0000+0x96,2))[0];cpu.mem_write(0xd0000+0x3d88+level*36,bytes(2))
cpu.mem_write(0xd4eba,bytes(2))
before=snapshot();texts=[];call(12,0xbb0,[0,600]);success=cpu.reg_read(UC_X86_REG_AX)
traces.append(dict(before=before,after=snapshot(),elapsed=600,stop=False,success=bool(success),texts=texts[:],effect='levitation'))
for effect_type in range(35, 40):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 cpu.mem_write(0xd4ce6,bytes(2));cpu.mem_write(0xd4e1e,struct.pack('<5H',1,effect_type,0xffff,0,0))
 cpu.mem_write(0xd4918+(effect_type-35)*2,struct.pack('<H',1))
 for offset in (0x504,0x506,0x4154,0x4de0):cpu.mem_write(0xd0000+offset,bytes(2))
 cpu.mem_write(0xd4cf4,bytes(4));cpu.mem_write(0xd4c52,bytes(7))
 level=struct.unpack('<H',cpu.mem_read(0xd0000+0x96,2))[0];cpu.mem_write(0xd0000+0x3d88+level*36,bytes(2))
 cpu.mem_write(0xd4eba,bytes(2))
 before=snapshot();texts=[];call(12,0xbb0,[0,600]);success=cpu.reg_read(UC_X86_REG_AX)
 traces.append(dict(before=before,after=snapshot(),elapsed=600,stop=False,success=bool(success),texts=texts[:],effect='resistance',resistanceType=effect_type))
attribute_cases=[]
def recover_case(name,changes,elapsed,calendar=(0,0,0,0,0,0,0)):
 global texts
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 for offset in (0x504,0x506,0x4154,0x4de0,0x4ce6,0x4eba):cpu.mem_write(0xd0000+offset,bytes(2))
 cpu.mem_write(0xd4e1e,bytes(10));cpu.mem_write(0xd4c52,bytes(calendar));cpu.mem_write(0xd4d28,bytes(0))
 level=struct.unpack('<H',cpu.mem_read(0xd0000+0x96,2))[0];cpu.mem_write(0xd0000+0x3d88+level*36,bytes(2))
 for attribute,modifier2,modifier4,modifier8 in changes:
  for flags,delta in ((2,modifier2),(4,modifier4),(8,modifier8)):
   if delta:call(17,0x118e,[0,flags,delta&0xffff,attribute+4])
 texts=[];before=snapshot();call(12,0xbb0,[0,elapsed]);success=cpu.reg_read(UC_X86_REG_AX)
 row=dict(effect='attributeRecovery',scenario=name,attributeDeltas=[list(change) for change in changes],elapsed=elapsed,stop=False,
          before=before,after=snapshot(),success=bool(success),texts=texts[:])
 attribute_cases.append(row);traces.append(row)

for attribute in range(4):
 for amount in (1,5,6,10):recover_case(f'attribute{attribute}-modifier2-minus{amount}',[(attribute,-amount,0,0)],36000)
recover_case('all-four-attributes',[(0,-1,0,0),(1,-5,0,0),(2,-6,0,0),(3,-10,0,0)],36000)
recover_case('before-hour-boundary',[(2,-6,0,0)],35999)
recover_case('single-unit-hour-rollover',[(2,-6,0,0)],1,(0,23,5,9,11,4,9))
recover_case('other-modifier-components-stay',[(0,-6,-3,-2)],36000)
recover_case('positive-modifier-stays',[(1,2,0,0)],36000)
recover_case('one-callback-for-long-advance',[(3,-10,0,0)],60000)
with contextlib.redirect_stdout(io.StringIO()):world=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
wc,wn,wa,wl=world['cpu'],world['native'],world['actors'],world['list_handle'];wcall,wrecord,wret=world['call'],world['record'],world['ret'];wsegments,wstore=world['segments'],world['store_hook'];wbase=wstore.__globals__['hook']
wmemory=bytes(wc.mem_read(0,0x100000));wheap=copy.deepcopy(wn['heap']);wnext=wn['next_handle'];wactor=wa[0]['handle'];wother=wa[1]['handle'];wtexts=[];wtraces=[]
def wput(handle,raw):
 pointer,size=wn['heap'][handle];assert len(raw)==size;wc.mem_write(0xd0000+pointer,bytes(raw))
def wsnapshot():return dict(data=bytes(wc.mem_read(0xd0000,65536)).hex(),records={str(h):wrecord(h).hex() for h in sorted(wn['heap'])},nextHandle=wn['next_handle'])
def world_effect_hook(cpu,address,size,user):
 if address==wsegments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));wtexts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));wret(4);return
 if address==wsegments[21]['address']+0x2096:wret(0);return
 presentation={wsegments[20]['address']+0x1418:6,wsegments[20]['address']+0x1326:6,wsegments[9]['address']+0x57e:2,wsegments[0]['address']+0x1e2e:2,wsegments[0]['address']+0x1e46:0}
 if address in presentation:wret(presentation[address]);return
 if address==wsegments[11]['address']+0x1628:wret(8,0);return
 wbase(cpu,address,size,user)
wstore.__globals__['hook']=world_effect_hook
def world_effect_case(name,effects,elapsed=6000,visible=True,active=True):
 wc.mem_write(0,wmemory);wn['heap'].clear();wn['heap'].update(copy.deepcopy(wheap));wn['next_handle']=wnext
 for offset,length in ((0x4154,2),(0x4de0,10),(0x4ce6,2),(0x4e1e,10),(0x504,2),(0x506,2)):wc.mem_write(0xd0000+offset,bytes(length))
 wc.mem_write(0xd4c52,bytes(7));wc.mem_write(0xd4d28,bytes(1))
 if 0x78 in effects:
  wc.mem_write(0xd00b6,bytes(2))
  for pointer in (0x504,0x506):
   wcall(17,0x3e0,[0,0,0,32,5000,pointer]);wcall(17,0x3e0,[0,0,1,0x90,3000,pointer])
 target=wactor;registered=target if active else wother
 entity=bytearray(wrecord(target));now=struct.unpack('<I',wc.mem_read(0xd3cfa,4))[0];struct.pack_into('<I',entity,14,now+0x10000)
 if not visible:
  player_x=wc.mem_read(0xd4d1d,1)[0];player_y=wc.mem_read(0xd4d1c,1)[0];entity[22]=player_y;entity[23]=player_x+2
  opaque=next(t for t in range(256) if wsegments[20]['original'][0x10e+t*4]&64)
  wc.mem_write(0xd0000+0xce2+(player_y*64+player_x+1)*3,bytes((opaque,0,0)))
 else:entity[22]=wc.mem_read(0xd4d1c,1)[0];entity[23]=wc.mem_read(0xd4d1d,1)[0]
 entity[6]=110 if 0x8e in effects else entity[6];entity[7]=100 if 0x8d in effects else entity[7]
 if 0x8c in effects:entity[11]|=2
 wput(target,entity)
 active_entity=bytearray(wrecord(registered));struct.pack_into('<I',active_entity,14,now+0x10000);wput(registered,active_entity)
 listing=bytearray(wrecord(wl));struct.pack_into('<H',listing,0,1);struct.pack_into('<H',listing,4,registered);wput(wl,listing)
 for effect_type in effects:wcall(17,0,[0xffce if effect_type in (0x8d,0x8e) else 0,0,target,effect_type,10,0x4154,0x4de0])
 wtexts.clear();before=wsnapshot();wcall(12,0xbb0,[0,elapsed]);after=wsnapshot()
 wtraces.append(dict(effect='worldEffect',scenario=name,elapsed=elapsed,stop=False,before=before,after=after,success=bool(wc.reg_read(UC_X86_REG_AX)),texts=wtexts[:]))
world_effect_case('world-effect-before-expiry',[0x8c],5999)
world_effect_case('world-effect-wake-visible',[0x8c])
world_effect_case('world-effect-strength-visible',[0x8d])
world_effect_case('world-effect-agility-visible',[0x8e])
world_effect_case('world-effect-strength-hidden',[0x8d],visible=False)
world_effect_case('world-effect-inactive-target',[0x8c],active=False)
world_effect_case('world-effect-equal-time-order',[0x8c,0x8d,0x8e])
world_effect_case('world-effect-object-reveal',[0x5c])
world_effect_case('world-effect-clear-timed-poison',[0x78])
traces.extend(wtraces)
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual1058:0bb0 scheduler/calendar,1058:0f56 hourly negative-Modifier2 recovery,1080:118e stat updates, and the real Shield, Detect Monsters, Levitation, type35-39 resistance and creature-targeted0x8c..0x8e callbacks execute with original strings. The72 Shield traces retain their native scheduler actors; the28 isolated player expiry/recovery cases clear the registry. Nine second-area traces cover the exact expiry boundary, visible/hidden narration, stale target, equal-time callback order, object reveal and timed-poison clearing. Presentation/input shims and successful logical heap imports remain.','No cast animation, native targeted-item selection, dungeon spawning or Windows drawing claim.'])
output_path=root/'CastleOfTheWinds/evidence/ghidra/shield-scheduler-episode-1.json.gz'; temp_path=output_path.with_name(output_path.name+'.tmp')
with gzip.open(temp_path,'wt') as output:json.dump(result,output,separators=(',',':'))
temp_path.replace(output_path)
print(json.dumps(dict(cases=len(traces),attributeRecoveryCases=len(attribute_cases),expiryMessages=sum(len(t['texts']) for t in traces),
                      attributeRecovery=[dict(scenario=t['scenario'],messages=t['texts'],attributes=bytes.fromhex(t['after']['data'])[0x4cf4:0x4cf8].hex()) for t in attribute_cases]),indent=2))
