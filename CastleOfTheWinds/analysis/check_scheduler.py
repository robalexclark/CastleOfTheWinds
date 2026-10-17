"""Run original 1058 calendar cadence; host shims log effect, UI, spawn calls."""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+11*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
def word(a,v):cpu.mem_write(a,struct.pack('<H',v&65535))
def rw(a):return struct.unpack('<H',cpu.mem_read(a,2))[0]
events=[];random_result=0;revision_change=0;spawn_growth=0
# event kinds: fast=0, player expiry=1, world expiry=2, slow=3,
# health refresh=4, stamina recovery=5, attribute recovery=6, mana refresh=7, spawn=8, random=9.
def hook(cpu,address,size,user):
 offset=address-0x10000;sp=cpu.reg_read(UC_X86_REG_SP);stack=0x40000+sp
 if offset not in (0xdbf,0xdf4,0xe02,0xe17,0xe3c,0xe65,0xe8c,0xeb1,0xef3,0xefd,0xf0e):return
 n={0xdbf:4,0xdf4:6,0xe02:6,0xe17:4,0xe3c:2,0xe65:2,0xe8c:2,0xeb1:2,0xef3:0,0xefd:4,0xf0e:0}[offset]
 args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(stack,n))
 if offset in (0xdbf,0xe17):
  assert args[1]==(0x506 if offset==0xdbf else 0x504);events.append((0 if offset==0xdbf else 3,args[0]))
 elif offset in (0xdf4,0xe02):
  assert args[1:]==((0x4ce6,0x4e1e) if offset==0xdf4 else (0x4154,0x4de0));events.append((1 if offset==0xdf4 else 2,args[0]));word(0x30508,rw(0x30508)+revision_change)
 elif offset in (0xe3c,0xeb1):assert args==(0 if offset==0xe3c else 1,);events.append((4 if offset==0xe3c else 7,0))
 elif offset in (0xe65,0xe8c):assert args==(0x1000,);events.append((5 if offset==0xe65 else 6,0))
 elif offset in (0xef3,0xf0e):
  assert cpu.mem_read(0x34eb7,1)[0]&128;events.append((8,0));word(0x38000,rw(0x38000)+spawn_growth)
 elif offset==0xefd:assert args==(0x1000,2);events.append((9,2));cpu.reg_write(UC_X86_REG_AX,random_result)
 cpu.reg_write(UC_X86_REG_SP,sp+n);cpu.reg_write(UC_X86_REG_IP,offset+(3 if offset in (0xe65,0xe8c,0xefd) else 5))
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
digest=hashlib.sha256();count=8192
for test in range(count):
 calendar=bytes(rand(n) for n in (256,24,6,10,12,5,10));elapsed=rand(65536);health=rand(65536);maxhealth=rand(65536);mana=rand(65536);maxmana=rand(65536);flags=rand(256);spawnbase=rand(65536);spawnlevel=rand(65536);entities=rand(65536);random_result=rand(2);revision_change=rand(2);spawn_growth=rand(256)
 cpu.mem_write(0x34c52,calendar);word(0x34cfc,health);word(0x34cfe,maxhealth);word(0x34d00,mana);word(0x34d02,maxmana);cpu.mem_write(0x34eb7,bytes([flags]));word(0x30096,0);word(0x33d88,spawnbase);word(0x34c60,spawnlevel);word(0x34eba,0x6800);word(0x36800,0x8000);word(0x38000,entities);word(0x30508,0);word(0x48008,elapsed);word(0x47ff2,0)
 events.clear();cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);cpu.emu_start(0x10d73,0x10f36,count=2000)
 assert cpu.reg_read(UC_X86_REG_IP)==0xf36 and cpu.reg_read(UC_X86_REG_SP)==0x7000
 digest.update(bytes(cpu.mem_read(0x34c52,7))+bytes(cpu.mem_read(0x34cfc,8))+bytes(cpu.mem_read(0x34eb7,1))+struct.pack('<HHHH',rw(0x38000),rw(0x30508),rw(0x47ff2),len(events)))
 for event in events:digest.update(struct.pack('<BH',*event))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=12,start=0xd73,endExclusive=0xf36,codeSha256=hashlib.sha256(code[0xd73:0xf36]).hexdigest(),cases=count,resultsSha256=digest.hexdigest(),generator='LCG 0x12345678, exact order in script; normalized calendar, arbitrary raw signed health/mana and unsigned spawn words',limitations=['Native calendar cadence instructions only; earlier entity iteration, clock renormalization and phase/death checks not executed.','Effect/UI/recovery/spawn handlers logged with deterministic revision and count changes; no body execution. Entity list present throughout.','Callback state changes restricted to queue revision and spawn count in oracle; original RNG itself already separately verified.'])
(root/'CastleOfTheWinds/evidence/ghidra/scheduler-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
