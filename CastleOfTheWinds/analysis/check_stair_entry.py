"""Actual1040 stair dispatcher through wrong-terrain, encounter, repeat and connection gates."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_opening_world.py').read_text().split('initial=bytes')[0], 'check_opening_world.py', 'exec'))
route=2;message=0

def stair_hook(cpu,address,size,user):
 global route,message
 if address==segments[9]['address']+0x298:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,message=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));assert mode==0
  route=2;cpu.emu_stop()
 elif address==segments[8]['address']+0x125a:route=1;cpu.emu_stop()
 elif address==segments[10]['address']+0x97a:route=0;cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,stair_hook)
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
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,resultsSha256=h.hexdigest(),routes=counts,limits=['Original1040 actions9/10 execute through terrain/occupancy/repeat gates, stopping before message, encounter or connection lookup body.','Interactive mode0098 is zero. No combat, transition, accompanying entity, scheduler, rendering or episodeII equivalence.'])
(root/'CastleOfTheWinds/evidence/ghidra/stair-entry-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
