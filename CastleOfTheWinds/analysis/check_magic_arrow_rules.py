"""Original Magic Arrow hit branch and creature reaction; no projectile UI or damage application claim."""
import contextlib,io,runpy,struct,json,gzip,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
fallback=story_hook;stopped=None
def arrow_hook(cpu,address,size,user):
 global stopped
 if address in (segments[21]['address']+0x96e,segments[21]['address']+0x9d4):stopped=address;cpu.emu_stop();return
 fallback(cpu,address,size,user)
store_hook.__globals__['hook']=arrow_hook
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
hits=[];reactions=[]
for case in range(8192):
 distance=case if case<256 else rand(65536);random=rand(1<<32);cpu.mem_write(0xd4eb2,struct.pack('<I',random));cpu.mem_write(0xde7fa,struct.pack('<H',distance))
 cpu.reg_write(UC_X86_REG_CS,segments[21]['address']>>4);cpu.reg_write(UC_X86_REG_DS,0xd000);cpu.reg_write(UC_X86_REG_SS,0xd000);cpu.reg_write(UC_X86_REG_BP,0xe800);cpu.reg_write(UC_X86_REG_SP,0xe700)
 stopped=None;cpu.emu_start(segments[21]['address']+0x94a,0xfffff,count=500)
 assert stopped is not None
 hits.append([distance,random,stopped==segments[21]['address']+0x9d4,struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0]])
for case in range(4096):
 before=bytes(rand(256) for _ in range(28));player=(rand(64),rand(64));cpu.mem_write(0xd5e00,before);cpu.mem_write(0xd4d1c,bytes((player[1],player[0])));call(19,0x3108,[0x5e00]);after=bytes(cpu.mem_read(0xd5e00,28));reactions.append(dict(before=before.hex(),after=after.hex(),player=player))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/magic-arrow-rules-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),hits=hits,reactions=reactions,limits=['Actual0808:094a..096c branch with real1058:0314 RNG;8192 distance/mana-independent RNG states, including synthetic wrapped signed16-bit distances.4096 actual1090:3108 whole creature-record mutations.','No projectile graphics, clipping, immunity/damage, group hostility dispatch, experience/kill, casting or elapsed-time integration claim.']),output,separators=(',',':'))
print(json.dumps(dict(hitCases=len(hits),reactionCases=len(reactions))))
