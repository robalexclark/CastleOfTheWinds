"""Run native proximity and periodic entity-word updates without API shims.
Raw words retain their offsets; no health/statistic meaning is assumed.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+11*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
def word(address,value):cpu.mem_write(address,struct.pack('<H',value&65535))
def run(start,end,count):
 cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000)
 cpu.emu_start(0x10000+start,0x10000+end,count=count)
 assert cpu.reg_read(UC_X86_REG_IP)==end and cpu.reg_read(UC_X86_REG_SP)==0x7000
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
for i in range(1,256):
 word(0x34960+2*i,0x6000+2*i);word(0x36000+2*i,0x7000+8*i)
near=hashlib.sha256()
for test in range(8192):
 width=1+rand(64);height=1+rand(64);x=rand(width);y=rand(height);radius=rand(65);pattern=rand(4)
 objects=bytearray(height*64)
 for row in range(height):
  for col in range(width):
   objects[row*64+col]=rand(9) if pattern==1 or (pattern==2 and row==y) or (pattern==3 and col==x) else 0
 states=[0]+[rand(3)*32767 for _ in range(8)]
 memory=bytearray(height*64*3);memory[2::3]=objects;cpu.mem_write(0x30ce2,bytes(memory))
 for i in range(1,9):word(0x37000+8*i,states[i])
 word(0x30480,height);word(0x30482,width);word(0x34d20,radius);cpu.mem_write(0x34d1c,bytes((y,x)))
 run(0x1005,0x10ae,60000)
 actual=cpu.reg_read(UC_X86_REG_AX)
 expected=any(objects[row*64+col] and states[objects[row*64+col]] for row in range(max(0,y-radius),min(height,y+radius+1)) for col in range(max(0,x-radius),min(width,x+radius+1)))
 assert actual==expected;near.update(bytes((actual,)))
# Reset the generator so each fixture is independent.
seed=0x12345678
updates=hashlib.sha256();values=[-32768,-32767,-1,0,1,32766,32767]
for test in range(4096):
 entities=[(values[rand(len(values))],values[rand(len(values))]) for _ in range(8)]
 order=[rand(8) for _ in range(rand(17))];present=rand(2)
 word(0x34eba,0x5800 if present else 0);word(0x35800,0x5900);word(0x35900,len(order));word(0x35902,0)
 for i,(current,limit) in enumerate(entities):
  word(0x36000+2*i,0x7000+8*i);word(0x37002+8*i,current);word(0x37004+8*i,limit)
 for i,index in enumerate(order):word(0x35904+2*i,0x6000+2*index)
 run(0xfaf,0xfeb,1000)
 expected=[list(e) for e in entities]
 if present:
  for index in order:
   if expected[index][0]<expected[index][1]:expected[index][0]+=1
 for index in range(8):
  actual=bytes(cpu.mem_read(0x37002+8*index,4));assert actual==struct.pack('<hh',*expected[index]);updates.update(actual)
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),segment=12,proximity=dict(start=0x1005,endExclusive=0x10ae,sliceSha256=hashlib.sha256(code[0x1005:0x10ae]).hexdigest(),cases=8192,resultsSha256=near.hexdigest(),encoding='boolean byte',order='LCG seed 0x12345678; see script input generation; valid maps 1..64, radius 0..64, object ids 0..8, first words 0/32767/65534'),periodic=dict(start=0xfaf,endExclusive=0xfeb,sliceSha256=hashlib.sha256(code[0xfaf:0xfeb]).hexdigest(),cases=4096,resultsSha256=updates.hexdigest(),encoding='each of 8 entities: signed words at offsets 2,4, little endian',order='LCG reset 0x12345678; boundary signed word values, duplicate and empty list entries, absent list'),limitations=['No external calls or memory patches; original routine bodies executed before epilogues.','Only proximity and periodic word increment, not entity AI or full scheduler.','Word semantics, scheduler cadence, larger radii and episode two remain unverified.'])
(root/'CastleOfTheWinds/evidence/ghidra/periodic-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
