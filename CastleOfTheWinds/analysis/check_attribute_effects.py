"""Execute attribute component updates and native derived-stat helpers.
UI calls use empty-string/logging shims; inventory handle is absent.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+16*8);code=source[sector<<shift:(sector<<shift)+size]
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,code)
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
formats=(0x12d2,0x1369,0x1399,0x16d6);loads=(0x12e2,0x16e6);phases=(0x1312,0x1716);displays=(0x1375,0x13a5);refreshes=(0x164f,0x16ac)
death=0;refresh=[]
def hook(cpu,address,size,user):
 global death
 site=address-0x10000
 if site in formats+loads+phases+displays+refreshes:
  sp=cpu.reg_read(UC_X86_REG_SP);n=14 if site in formats else 4 if site in loads+displays else 2;args=struct.unpack('<'+'H'*(n//2),cpu.mem_read(0x30000+sp,n))
  if site in formats:cpu.mem_write(0x30000+args[-1],b'\0')
  elif site in loads:cpu.mem_write(0x30000+args[0],b'\0')
  elif site in phases:assert args==(4,);death+=1
  elif site in refreshes:assert args[0] in (0,1);refresh.append(args[0])
  cpu.reg_write(UC_X86_REG_SP,sp+n);cpu.reg_write(UC_X86_REG_IP,site+5)
cpu.hook_add(UC_HOOK_CODE,hook)
seed=0x12345678
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff
 return (seed>>8)%n
component_offsets=(0x4ce8,0x4cf0,0x4cf4,0x4cf8,0x4cec)
word_offsets=(0x4cfc,0x4cfe,0x4d00,0x4d02,0x4d04,0x4d0e,0x4d10,0x4d12)
digest=hashlib.sha256();cases=0
cpu.mem_write(0x34dea,b'\0\0')
for attribute in range(4):
 for flags in range(16):
  for delta in (-32768,-256,-128,-1,0,1,127,256,32767):
   for sample in range(16):
    components=[rand(256) for _ in range(4)]+[rand(101)]
    for offset,value in zip(component_offsets,components):cpu.mem_write(0x30000+offset+attribute,bytes((value,)))
    for offset in word_offsets:cpu.mem_write(0x30000+offset,struct.pack('<H',rand(65536)))
    cpu.mem_write(0x3f806,struct.pack('<HHhH',1,flags,delta,attribute+4));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);death=0;refresh.clear()
    cpu.emu_start(0x1119d,0x1144f,count=2000)
    assert cpu.reg_read(UC_X86_REG_IP)==0x144f and cpu.reg_read(UC_X86_REG_SP)==0xf000
    out=bytes(cpu.mem_read(0x30000+offset+attribute,1)[0] for offset in component_offsets)
    words=b''.join(bytes(cpu.mem_read(0x30000+offset,2)) for offset in word_offsets)
    assert death<=2 and len(refresh)<=2
    digest.update(out+words+bytes((death,len(refresh),*refresh)));cases+=1
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=cases,resultsSha256=digest.hexdigest(),ranges=[dict(start=a,endExclusive=b,sha256=hashlib.sha256(code[a:b]).hexdigest()) for a,b in [(0x119d,0x144f),(0x15a0,0x175e),(0x175e,0x17da)]],order='attribute 0..3; flags 0..15; delta [-32768,-256,-128,-1,0,1,127,256,32767]; 16 samples from LCG 0x12345678; each sample four bytes, old effective 0..100, eight full-word derived values',encoding='base,modifier4,modifier2,modifier8,effective bytes; health,maxHealth,mana,maxMana,word4d04,word4d0e,word4d10,word4d12 signed words LE; death count byte, refresh count byte, ordered refresh bytes',limitations=['Original component handler, old/new derived-stat helpers and strength helper execute.','Inventory handle DS:4dea is zero; strength capacity/item-recalculation path is not tested.','Formatter/text-loader shims supply empty strings for native concatenation; display/phase/refresh calls logged, not rendered or executed.','Raw synthetic component/derived states include unreachable values; no full player initialization, effect scheduler or episode-two equivalence.'])
(root/'CastleOfTheWinds/evidence/ghidra/attribute-effects-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
