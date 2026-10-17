"""Actual1372 hit and140c weapon damage roll; stops at149e application boundary."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
rolled=None
def roll_hook(cpu,address,size,user):
 global rolled
 if address==segments[8]['address']+0x149e:
  sp=cpu.reg_read(UC_X86_REG_SP);args=struct.unpack('<5H',cpu.mem_read(0xd0000+sp+4,10));assert args[:3]==(1,1,0);rolled=args[3];ret(10);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=roll_hook
actors=[a['handle'] for a in result['actors'][:3]];digest=hashlib.sha256()
for i in range(4096):
 actor=actors[i%3];pointer,n=native['heap'][actor];cpu.mem_write(0xd0000+pointer+26,bytes(((i*13)&255,)))
 for o,v in ((0x4d04,i%20),(0x4c60,i%30),(0xa6,i%5),(0x4d10,(i*17)%301-150),(0x4d12,i%31-15),(0x92,i%5),(0x90,i%12),(0x94,i%7)):
  cpu.mem_write(0xd0000+o,struct.pack('<H',v&65535))
 cpu.mem_write(0xd4d26,bytes(((i>>3)&1,)))
 for j in range(4):cpu.mem_write(0xd4d70+j*6,struct.pack('<HBBH',1<<j*3,(i+j*7)%256,(i+j*11)%256,0))
 cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+i*1234567)&0xffffffff));call(9,0x1372,[pointer]);hit=cpu.reg_read(UC_X86_REG_AX);digest.update(bytes((hit,)));digest.update(cpu.mem_read(0xd4eb2,4))
 object_handle=next(int(o['handle']) for o in result['objects'] if struct.unpack_from('<H',bytes.fromhex(o['hex']))[0]==actor)
 rolled=None;call(9,0x140c,[object_handle]);assert rolled is not None;digest.update(struct.pack('<H',rolled));digest.update(cpu.mem_read(0xd4eb2,4))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=4096,actors=[dict(species=record(h)[1],defense=struct.unpack('<h',cpu.mem_read(segments[18]['address']+0xbf+record(h)[1]*18,2))[0],traits=struct.unpack('<H',cpu.mem_read(segments[18]['address']+0xcb+record(h)[1]*18,2))[0]) for h in actors],resultsSha256=digest.hexdigest(),limits=['Actual1372 and140c plus trait/defense helpers and gameplay RNG. Weapon-stat, difficulty, penalty and four bonus rows varied.','149e damage application is intercepted after checking arguments. No bump flags, miss/hit narrative RNG, wounds, kills, experience or scheduling claim.'])
(root/'CastleOfTheWinds/evidence/ghidra/player-combat-rolls-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
