"""Execute native attack classifier, immunity helper and damage-routing prefix.
No call shims or patches; original resistance mapping is retained.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+18*8);code=source[sector<<shift:(sector<<shift)+size];mapping=struct.unpack_from('<37h',code,0x73)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x4000)]:cpu.reg_write(reg,value)
def run(start,end):
 cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);cpu.emu_start(0x10000+start,0x10000+end,count=200)
 assert cpu.reg_read(UC_X86_REG_IP)==end and cpu.reg_read(UC_X86_REG_SP)==0x7000
 return cpu.reg_read(UC_X86_REG_AX)
ordinary=hashlib.sha256()
for kind in range(65536):
 cpu.mem_write(0x48006,struct.pack('<H',kind));value=run(0x2771,0x27d4);assert value in (0,1);ordinary.update(bytes((value,)))
immunity=hashlib.sha256();immune_cases=0
for kind in range(37):
 cpu.mem_write(0x48006,struct.pack('<H',kind))
 for resistance in range(-32768,32768):
  cpu.mem_write(0x34918,struct.pack('<11h',*([resistance]*11)));value=run(0x271f,0x2758);assert value in (0,1);immunity.update(bytes((value,)));immune_cases+=1
routing=hashlib.sha256();routing_cases=0;exit_at=0;arm_at=0;arm_mode=False
def stop(cpu,address,size,user):
 global exit_at,arm_at
 offset=address-0x10000
 if arm_mode:
  if offset>=0x2394:arm_at=offset;cpu.emu_stop()
 elif offset in (0x2297,0x2338,0x267d):exit_at=offset;cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,stop)
jump_table=[struct.unpack_from('<H',code,0x2356+2*index)[0] for index in range(31)]
assert jump_table[0]==jump_table[1]==jump_table[2]==0x2394
cpu.mem_write(0x48006,struct.pack('<HHH',0x5200,0x5000,0x5100))
for kind in range(37):
 for low_bit in (0,1):
  for flags0 in range(256):
   for resistance in (-32768,-1,0,1,32767):
    cpu.mem_write(0x35000,bytes((flags0,kind*2+low_bit,0,0)));cpu.mem_write(0x34918,struct.pack('<11h',*([resistance]*11)));cpu.mem_write(0x35200,b'\xff\xff')
    cpu.reg_write(UC_X86_REG_BP,0x8000);cpu.reg_write(UC_X86_REG_SP,0x7000);exit_at=0;cpu.emu_start(0x1225b,0x1ffff,count=250)
    assert exit_at in (0x2297,0x2338,0x267d) and cpu.reg_read(UC_X86_REG_SP)==0x7000
    route={0x2297:0,0x2338:1,0x267d:2}[exit_at]
    if route==1:
     arm_mode=True;arm_at=0;cpu.emu_start(0x12338,0x1ffff,count=64);arm_mode=False
     # The shared dispatch indexes CS:2356 with index-5; the slow-list arms of indices5..7 share the body at CS:2394.
     assert arm_at and (arm_at==jump_table[kind-5] if 5<=kind<=35 else arm_at==0x267d)
     route=3 if arm_at==jump_table[0] else 1
    message=struct.unpack('<H',cpu.mem_read(0x35200,2))[0]
    assert message==(0x159 if route==2 else 0)
    routing.update(struct.pack('<BH',route,message));routing_cases+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),mapping=list(mapping),mappingSha256=hashlib.sha256(code[0x73:0xbd]).hexdigest(),ordinary=dict(cases=65536,resultsSha256=ordinary.hexdigest(),order='type 0..65535',encoding='boolean byte'),immunity=dict(cases=immune_cases,resultsSha256=immunity.hexdigest(),order='type 0..36; resistance -32768..32767 applied to all 11 mapped words',encoding='boolean byte'),routing=dict(cases=routing_cases,resultsSha256=routing.hexdigest(),order='type 0..36; kind-byte low bit [0,1]; flags0 0..255; resistance [-32768,-1,0,1,32767]',encoding='route byte ordinary=0 special=1 immune=2 slow-arm=3; message uint16 LE'),ranges=[dict(start=a,endExclusive=b,sha256=hashlib.sha256(code[a:b]).hexdigest()) for a,b in [(0x2771,0x27d4),(0x271f,0x2758),(0x225b,0x2297)]],limitations=['Original prefix/helpers execute with no API shims or memory patches.','Real mapping tested for types 0..36; larger packed types are not assigned inferred mapping entries.','Uniform resistance inputs exercise each mapped slot; source/meaning of resistance values remains outside this test.','Stops at the effect arm entry, before special effects or ordinary dice; no complete combat or episode-two parity.'])
(root/'CastleOfTheWinds/evidence/ghidra/attack-classification-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
