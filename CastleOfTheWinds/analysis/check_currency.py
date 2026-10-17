"""Run original wallet total, debit/change and admitted credit with logical total/UI sinks."""
import contextlib,hashlib,io,json,runpy,struct
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import *
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
cpu=env['cpu'];segments=env['segments'];cpu.hook_del(env['hook_handle']);call=env['call'];root=env['root'];source=env['source']
ds=0xd0000;updates=[];refresh=0;credit_plan=[];plan_mode=False
wallet=0x6006;handles=[0x6008+i*2 for i in range(4)];pointer=struct.unpack('<H',cpu.mem_read(ds+wallet,2))[0]
assert [struct.unpack('<H',cpu.mem_read(ds+pointer+0x2b+i*5,2))[0] for i in range(4)]==handles
pointers=[struct.unpack('<H',cpu.mem_read(ds+h,2))[0] for h in handles]
def word(a,v):cpu.mem_write(a,struct.pack('<H',v&65535))
def rw(a):return struct.unpack('<H',cpu.mem_read(a,2))[0]
def dword(a,v):cpu.mem_write(a,struct.pack('<I',v&0xffffffff))
def rd(a):return struct.unpack('<I',cpu.mem_read(a,4))[0]
def hook(cpu,address,size,user):
 global refresh
 sp=cpu.reg_read(UC_X86_REG_SP);stack=ds+sp+4
 if plan_mode and address==segments[11]['address']+0x18f6:
  index,lo,hi=struct.unpack('<3H',cpu.mem_read(stack,6));assert index in (0,1,2);credit_plan.append((index,lo|(hi<<16)));env['ret'](6)
 elif address==segments[13]['address']+0x44a:
  scratch,add,weightlo,weighthi,countlo,counthi,container=struct.unpack('<7H',cpu.mem_read(stack,14));assert add in (0,1) and container==wallet
  weight=weightlo|(weighthi<<16);count=countlo|(counthi<<16);assert weight==count
  updates.append((add,weight));env['ret'](14)
 elif address==segments[4]['address']+0x1c96:refresh+=1;env['ret'](0)
 elif address==segments[13]['address']+0x326:
  a,b,c,d,container=struct.unpack('<5H',cpu.mem_read(stack,10));assert (a,b)==(c,d) and container==wallet;env['ret'](10,1)
 elif address in env['stubs']:raise AssertionError(('unexpected import',env['stubs'][address]))
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
def initialize(coins,bank):
 global refresh
 for p,q in zip(pointers,coins):dword(ds+p+0x12,q)
 dword(ds+0x4c62,bank);updates.clear();refresh=0
def append_result(digest):
 digest.update(b''.join(struct.pack('<I',rd(ds+p+0x12)) for p in pointers)+struct.pack('<IBH',rd(ds+0x4c62),refresh,len(updates)))
 for update in updates:digest.update(struct.pack('<BI',*update))
total=hashlib.sha256();debit=hashlib.sha256();credit=hashlib.sha256()
for test in range(8192):
 coins=[rand(65536)|(rand(65536)<<16) for _ in range(4)];initialize(coins,0);call(12,0x1700,[wallet]);total.update(struct.pack('<I',cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16)))
seed=0x12345678
for test in range(8192):
 coins=[rand(10000) for _ in range(4)];bank=rand(1000000);amount=rand(sum(q*w for q,w in zip(coins,(1,10,100,1000)))+bank+1)
 initialize(coins,bank);call(12,0x176a,[amount&65535,amount>>16]);append_result(debit)
# Force bank-only and zero-price branches, maximum safe wallet and deep borrowing.
for coins,bank,amount in [([0,0,0,0],500,100),([0,0,0,0],0,0),([0,0,0,1],0,1),([0,0,0,1],0,1000),([0,0,0,0],100,100),([4294967286,0,0,0],0,4294967286)]:
 initialize(coins,bank);call(12,0x176a,[amount&65535,amount>>16]);append_result(debit)
seed=0x12345678
for test in range(4096):
 coins=[rand(65536)|(rand(65536)<<16) for _ in range(4)];bank=rand(65536)|(rand(65536)<<16);index=rand(4);quantity=rand(65536)|(rand(65536)<<16)
 initialize(coins,bank);call(12,0x18f6,[index,quantity&65535,quantity>>16]);append_result(credit)
plan=hashlib.sha256();plan_mode=True;seed=0x12345678
plan_amounts=[rand(65536)|(rand(65536)<<16) for _ in range(8192)]+[0,1,9,10,99,100,999,1000,65535,65536,2147483648,4294967295]
for amount in plan_amounts:
 credit_plan.clear();call(12,0x19e0,[amount&65535,amount>>16]);plan.update(struct.pack('<B',len(credit_plan)))
 for item in credit_plan:plan.update(struct.pack('<BI',*item))
code=segments[11]['original'];ranges=[(0x16b6,0x176a),(0x176a,0x1822),(0x1822,0x18f6),(0x18f6,0x19e0),(0x19e0,0x1a66)]
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=12,ranges=[dict(start=a,endExclusive=b,sha256=hashlib.sha256(code[a:b]).hexdigest()) for a,b in ranges],total=dict(cases=8192,resultsSha256=total.hexdigest()),debit=dict(cases=8198,resultsSha256=debit.hexdigest()),credit=dict(cases=4096,resultsSha256=credit.hexdigest()),salePlan=dict(cases=len(plan_amounts),resultsSha256=plan.hexdigest()),limitations=['Native total/debit/recursive denomination change/admitted credit and math helpers executed in relocated NE.','Container totals updates and wallet UI refresh logged only. Credit admission returns success; fallback coin item creation not covered.','Debit fixtures have sufficient funds and wallet value <= uint.MaxValue-9, avoiding invalid recursive higher denomination access and ceil overflow.','Total and credit fixtures deliberately include uint wrapping.','Sale-credit plan executes original unsigned division/remainder helpers; individual18f6 credit calls are logged/skipped, leaving admission to callers.'])
(root/'CastleOfTheWinds/evidence/ghidra/currency-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
