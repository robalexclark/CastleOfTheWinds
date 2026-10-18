"""Original item population counts and factory category selection, before allocation/builders."""
import contextlib,io,runpy,struct,json,gzip,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
from unicorn.x86_const import UC_X86_REG_SI
stopped=False

def selection_hook(cpu,address,size,user):
 global stopped
 if address==segments[13]['address']+0x82f:stopped=True;cpu.emu_stop();return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=selection_hook;seed=0x12345678

def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
selections=[];counts=[]
for case in range(8192):
 level=case%16 if case<512 else rand(65536);kind=0 if case<4096 else 1+rand(20);subtype=rand(65536);random=rand(1<<32)
 cpu.mem_write(0xde000,struct.pack('<6H',0,0,0,subtype,kind,level));cpu.mem_write(0xd4eb2,struct.pack('<I',random))
 for reg,value in [(UC_X86_REG_CS,segments[13]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_BP,0xe800),(UC_X86_REG_SP,0xe000)]:cpu.reg_write(reg,value)
 stopped=False;cpu.emu_start(segments[13]['address']+0x7c2,0xfffff,count=1000);assert stopped;bp=cpu.reg_read(UC_X86_REG_BP)
 selections.append([level,kind,subtype,random,cpu.reg_read(UC_X86_REG_SI),struct.unpack('<H',cpu.mem_read(0xd0000+bp+8,2))[0],struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0]])
 depth=case%32 if case<1024 else rand(65536);difficulty=case//32 if case<1024 else rand(65536);map_level=case%22
 cpu.mem_write(0xd4c60,struct.pack('<H',difficulty));cpu.mem_write(0xde7f8,struct.pack('<H',depth))
 for reg,value in [(UC_X86_REG_CS,segments[10]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_BP,0xe800),(UC_X86_REG_SP,0xe700),(UC_X86_REG_AX,depth)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[10]['address']+0x1baf,segments[10]['address']+0x1bdd,count=100);items=struct.unpack('<h',cpu.mem_read(0xde7fa,2))[0]
 cpu.emu_start(segments[10]['address']+0x1cbd,segments[10]['address']+0x1ce0,count=100);coins=struct.unpack('<h',cpu.mem_read(0xde7fa,2))[0]
 counts.append([map_level,depth,difficulty,max(0,items),max(0,coins) if 3<=map_level<=6 else 0])
thresholds=list(struct.unpack('<17H',cpu.mem_read(segments[13]['address']+0xa5b,34)))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/item-population-rules-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),thresholds=thresholds,selections=selections,counts=counts,limits=['8192 actual07c2 category/subtype/RNG selection branches and8192 actual1b90 count arithmetic slices. Original850-way cumulative category table and low-level substitutions included.','Synthetic full16-bit depth/difficulty values include unreachable states. Count level gate normalized to source3..6. Builders, inventory transfer, allocation and complete population not compared here.']),output,separators=(',',':'))
print(json.dumps(dict(selections=len(selections),countCases=len(counts),thresholds=thresholds)))
