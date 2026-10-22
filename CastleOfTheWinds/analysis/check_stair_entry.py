"""Actual1040 stair dispatcher through wrong-terrain, encounter, repeat and connection gates."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
route=2;message=0
body_mode=False;body_calls=[]

def stair_hook(cpu,address,size,user):
 global route,message,body_mode
 if body_mode and address==segments[8]['address']+0x125a:
  sp=cpu.reg_read(UC_X86_REG_SP);body_calls.append(dict(call='1040:125a',args=list(struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2)))));ret(2);return
 if body_mode and address==segments[11]['address']+0x10b8:
  sp=cpu.reg_read(UC_X86_REG_SP);args=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));body_calls.append(dict(call='1058:10b8',args=list(args),result=50));ret(4,50);return
 if body_mode and address==segments[11]['address']+0xbb0:
  sp=cpu.reg_read(UC_X86_REG_SP);args=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));body_calls.append(dict(call='1058:0bb0',args=list(args)));ret(4);return
 if address==segments[9]['address']+0x298:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,message=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));assert mode==0
  route=2;cpu.emu_stop()
 elif address==segments[8]['address']+0x125a:route=1;cpu.emu_stop()
 elif address==segments[10]['address']+0x97a:route=0;cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,stair_hook)

def call(number,entry,args):
 sentinel=segments[1]['address']+0xf000
 cpu.mem_write(0xde000,struct.pack('<HH',0xf000,segments[1]['address']>>4)+struct.pack('<'+'H'*len(args),*args))
 cpu.reg_write(UC_X86_REG_SP,0xe000);cpu.reg_write(UC_X86_REG_BP,0xe800);cpu.reg_write(UC_X86_REG_CS,segments[number-1]['address']>>4)
 cpu.emu_start(segments[number-1]['address']+entry,sentinel,count=1000000)
 assert cpu.reg_read(UC_X86_REG_CS)==segments[1]['address']>>4 and cpu.reg_read(UC_X86_REG_IP)==0xf000

state=0x12345678

def rand(n):
 global state
 state=(1664525*state+1013904223)&0xffffffff;return (state>>8)%n
h=hashlib.sha256();counts=[0,0,0]
for test in range(8192):
 action=9+rand(2);terrain=[18,19,rand(256)][rand(3)];repeat=[0,1,65535][rand(3)];occupant=[None,0,1,65535][rand(4)];x=rand(64);y=rand(64)
 cpu.mem_write(0xd4d1c,bytes([y,x]));cpu.mem_write(0xd0ce2+(y*64+x)*3,bytes([terrain,0,0 if occupant is None else 1]))
 for offset,value in [(0x330,repeat),(0x98,0),(0x4962,0x6000),(0x6000,0x7000),(0x7000,occupant or 0)]:cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
 cpu.mem_write(0xde000,struct.pack('<3H',0xf000,segments[1]['address']>>4,action))
 for reg,value in [(UC_X86_REG_CS,segments[8]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800)]:cpu.reg_write(reg,value)
 route=2;message=0;cpu.emu_start(segments[8]['address'],segments[1]['address']+0xf000,count=10000)
 assert route!=2 or message!=0 or cpu.reg_read(UC_X86_REG_IP)==0xf000
 h.update(struct.pack('<HHB',message,struct.unpack('<H',cpu.mem_read(0xd0330,2))[0],route));counts[route]+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,resultsSha256=h.hexdigest(),routes=counts,limits=['Original1040 actions9/10 execute across8192 gate cases; separate occupied cases below continue through the shared encounter body boundaries.','Interactive mode0098 is zero. No combat, transition, accompanying entity, scheduler body, rendering or episodeII equivalence.'])
body_mode=True;encounter_bodies=[];base_data=bytes(cpu.mem_read(0xd0000,65536));index=10
for action,terrain in ((9,18),(10,19)):
 cpu.mem_write(0xd0000,base_data);body_calls.clear();x=y=10;cell=0xce2+(y*64+x)*3
 cpu.mem_write(0xd0000+cell,bytes((terrain,0,index)));cpu.mem_write(0xd4d1c,bytes((y,x)));cpu.mem_write(0xd0330,bytes(2));cpu.mem_write(0xd0098,bytes(2))
 cpu.mem_write(0xd4960+index*2,struct.pack('<H',0x6000));cpu.mem_write(0xd6000,struct.pack('<H',0x7000));cpu.mem_write(0xd7000,struct.pack('<4H',0x8000,0,0,0))
 call(9,0,[action]);assert [item['call'] for item in body_calls]==['1040:125a','1058:10b8','1058:0bb0'],(action,body_calls)
 assert body_calls==[dict(call='1040:125a',args=[0x6000]),dict(call='1058:10b8',args=[50,0],result=50),dict(call='1058:0bb0',args=[0,50])],(action,body_calls)
 encounter_bodies.append(dict(action=action,terrain=terrain,index=index,calls=list(body_calls)))
result['encounterBodies']=encounter_bodies
result['limits'].append('Actions9/10 with an occupied matching stair execute the original dispatcher through the native125a attack, scaled50-unit time boundary and0bb0 scheduler boundary; those three callees return controlled successful results. Combat/scheduler bodies, map transition and cleanup after a kill are not included here.')
(root/'CastleOfTheWinds/evidence/ghidra/stair-entry-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
