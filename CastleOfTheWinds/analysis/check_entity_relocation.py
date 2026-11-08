"""Run ordinary entity commit with native discardability, allocation and cost.
Win16 lock/unlock and destruction are logical shims; no original heap execution.
"""
import hashlib,json,struct
from pathlib import Path
from unicorn import Uc,UC_ARCH_X86,UC_MODE_16,UC_HOOK_CODE
from unicorn.x86_const import *
root=Path(__file__).resolve().parents[2];source=(root/'castwind/castle1/CASTLE1.EXE').read_bytes()
assert hashlib.sha256(source).hexdigest()=='e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0'
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
def segment(n):
 sector,size=struct.unpack_from('<HH',source,table+(n-1)*8)
 return source[sector<<shift:(sector<<shift)+(size or 65536)]
original=segment(19);code=bytearray(original);objects=segment(18);cost=segment(12);patches=[]
def redirect(site,seg,offset):
 assert code[site]==0x9a
 before=bytes(code[site:site+5]).hex();struct.pack_into('<HH',code,site+1,offset,seg)
 patches.append(dict(offset=site,originalBytes=before,emulatedBytes=bytes(code[site:site+5]).hex()))
for site in (0x19ee,0x1a1f,0x1aae):redirect(site,0x7000,0)
for site in (0x1a5c,0x1a71,0x1af6):redirect(site,0x7000,0x10)
redirect(0x1a64,0x7000,0x20);redirect(0x1a37,0x5000,0x1a2a);redirect(0x1a9e,0x5000,0);redirect(0x1b00,0x6000,0x1140)
cpu=Uc(UC_ARCH_X86,UC_MODE_16);cpu.mem_map(0,0x100000);cpu.mem_write(0x10000,bytes(code));cpu.mem_write(0x50000,objects);cpu.mem_write(0x60000,cost)
for offset in (0,0x10,0x20):cpu.mem_write(0x70000+offset,b'\xca\x02\x00')
for reg,value in [(UC_X86_REG_CS,0x1000),(UC_X86_REG_DS,0x3000),(UC_X86_REG_SS,0x3000)]:cpu.reg_write(reg,value)
def word(a,v):cpu.mem_write(a,struct.pack('<H',v))
def readword(a):return struct.unpack('<H',cpu.mem_read(a,2))[0]
freed=[]
def shim(cpu,address,size,user):
 stack=0x30000+cpu.reg_read(UC_X86_REG_SP);arg=readword(stack+4)
 if address==0x70000:
  assert arg!=0;cpu.reg_write(UC_X86_REG_AX,readword(0x30000+arg))
 elif address==0x70020:
  assert 1<=arg<=255
  # Logical destructor boundary: the native emptiness test has already succeeded.
  handle=readword(0x34960+arg*2);pointer=readword(0x30000+handle)
  word(0x34960+arg*2,0);cpu.mem_write(0x30000+pointer,bytes(8));freed.append(arg)
cpu.hook_add(UC_HOOK_CODE,shim,begin=0x70000,end=0x70020)
# Raw old records: absent/spawn, empty, ignored flag bits, retained flag4/flag5/word6,
# linked contents with zero/nonzero nested word at offset 0x24.
old_records=[None,bytes(8),struct.pack('<HHBBH',0,0,128,3,0),struct.pack('<HHBBH',0,0,1,0,0),struct.pack('<HHBBH',0,0,0,4,0),struct.pack('<HHBBH',0,0,0,0,1),struct.pack('<HHBBH',0,0x6900,0,0,0),struct.pack('<HHBBH',0,0x6900,0,0,0)]
digest=hashlib.sha256();cases=0;failures=0
for kind,old in enumerate(old_records):
 for destination_kind in (0,1,2,3):
  for full in (0,1):
   for clock in (0,65535,0xffffffff):
    for factor in (0,1,255):
     for divisor in (1,100):
      for x,y in ((0,0),(2,3),(7,7),(1,0),(1,1)):
       same_cell=old is not None and (x,y)==(1,1)
       if same_cell and destination_kind != 0: continue
       handles=[0x6800]+[0x6000+2*i if full or (i==1 and old is not None) or (i==2 and destination_kind) else 0 for i in range(1,256)]
       cpu.mem_write(0x34960,struct.pack('<256H',*handles))
       cpu.mem_write(0x36000,struct.pack('<256H',*[0x7000+8*i for i in range(256)]));cpu.mem_write(0x37000,bytes(2048))
       word(0x36800,0x9000);cpu.mem_write(0x39000,bytes(8));word(0x36900,0xa000);word(0x3a024,int(kind==7))
       memory=bytearray(8*64*3)
       if old is not None:
        state=bytearray(old);struct.pack_into('<H',state,0,0x7777);cpu.mem_write(0x37008,bytes(state));memory[(1*64+1)*3+2]=1
       if destination_kind and not same_cell:
        memory[(y*64+x)*3+2]=2
        if destination_kind==2:cpu.mem_write(0x37010,struct.pack('<HHBBH',0,0,0x80,0x5,123))
        if destination_kind==3:cpu.mem_write(0x37010,struct.pack('<HHBBH',0x8888,0,0,0,0))
       cpu.mem_write(0x30ce2,bytes(memory));entity=bytearray(0x40);entity[6]=divisor;entity[7]=factor;entity[0x15]=12;entity[0x16:0x18]=bytes((255,255)) if old is None else b'\1\1';struct.pack_into('<I',entity,0xe,clock);struct.pack_into('<H',entity,0x1c,0xbeef);cpu.mem_write(0x35000,bytes(entity))
       cpu.mem_write(0x3f806,struct.pack('<HHH',x,y,0x5000));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);freed.clear()
       cpu.emu_start(0x1190d,0x11b0d,count=10000)
       assert cpu.reg_read(UC_X86_REG_IP)==0x1b0d and cpu.reg_read(UC_X86_REG_SP)==0xf000
       current=bytes(cpu.mem_read(0x35016,2));success=current==bytes((y,x));failures+=not success
       direction=cpu.mem_read(0x35015,1)[0];newclock=struct.unpack('<I',cpu.mem_read(0x3500e,4))[0]
       oldindex=cpu.mem_read(0x30ce2+(1*64+1)*3+2,1)[0];destindex=cpu.mem_read(0x30ce2+(y*64+x)*3+2,1)[0]
       assert len(freed)<=1
       digest.update(struct.pack('<BBBBIBBB',int(success),*current,direction,newclock,oldindex,destindex,freed[0] if freed else 0))
       for index in range(1,256):
        handle=readword(0x34960+index*2)
        state=bytes(cpu.mem_read(0x30000+readword(0x30000+handle),8)) if handle else bytes(8)
        digest.update(bytes((int(handle!=0),))+state)
       cases+=1
result=dict(branchIds=['relocation-same-cell-thief-fallback'],sourceSha256=hashlib.sha256(source).hexdigest(),cases=cases,allocationFailures=failures,resultsSha256=digest.hexdigest(),ranges=[dict(segment=n,start=a,endExclusive=b,sha256=hashlib.sha256(segment(n)[a:b]).hexdigest()) for n,a,b in [(19,0x190d,0x1943),(19,0x19c6,0x1b0d),(19,0x2bae,0x2c0c),(18,0,0x5b),(18,0x1a2a,0x1a73),(12,0x1140,0x1177)]],directionTableSha256=hashlib.sha256(original[0x627:0x658]).hexdigest(),directionTable=list(original[0x627:0x658]),memoryOnlyRelocations=patches,order='old kind 0..7 (see script); destination kind [absent,empty,retained,active actor]; full [0,1]; clock [0,65535,4294967295]; factor [0,1,255]; divisor [1,100]; destination [(0,0),(2,3),(7,7),(1,0),(1,1)]; same-cell cases use the original object in place of a separate destination object',encoding='success,current y,x,direction bytes; clock uint32 LE; old cell index,destination index,freed index bytes; slots 1..255: occupied byte plus raw 8-byte record (zero if absent)',limitations=['Original commit, discardability, allocator scan/cache, direction and entity-cost execute; no door branch.','Win16 locks/unlocks logical shims; destructor clears table/record only, not linked-list or Windows heap destruction.','Allocator always has a cached zeroed block; slot exhaustion tested, real heap failure not tested.','Slot/record state, coordinates, direction and clock compared, not native handle values/cache ownership.','The outer Thief mode8 chooser and scheduler are not executed by this relocation-only oracle; use the native Thief-handler fixture for that integration.'])
output=root/'CastleOfTheWinds/evidence/ghidra/entity-relocation-oracle-episode-1.json'; temporary=output.with_suffix('.json.tmp'); temporary.write_text(json.dumps(result,indent=2)+'\n'); temporary.replace(output);print(json.dumps(result,indent=2))
