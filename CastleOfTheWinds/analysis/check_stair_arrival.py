"""Original0494 accompanying-actor tail, actual placement/registration, presentation logged."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_stair_companion.py').read_text().split('traces=[]')[0], 'check_stair_companion.py', 'exec'))
draws=[]
def presentation(cpu,address,size,user):
 if address==segments[20]['address']+0x1326:
  sp=cpu.reg_read(UC_X86_REG_SP);draws.append(list(struct.unpack('<3H',cpu.mem_read(0xd0000+sp+4,6))));ret(6)
 if address==segments[10]['address']+0x657:cpu.emu_stop()
cpu.hook_add(UC_HOOK_CODE,presentation)
traces=[]
for test in range(128):
 cpu.mem_write(0xd0000,bytes(65536));heap.clear();next_handle=0x6000;refresh.clear();draws.clear()
 x=1+rand(30);y=1+rand(30);cpu.mem_write(0xd0480,struct.pack('<HH',32,32));cpu.mem_write(0xd4d1c,bytes([y,x]));cpu.mem_write(0xd0ce2+(y*64+x)*3,bytes([18 if test%2 else 19,0,0]))
 raw=bytearray(38);raw[1]=6;raw[6]=1+rand(255);raw[7]=rand(256);raw[11]=rand(256);raw[21]=rand(256);raw[22]=rand(256);raw[23]=rand(256);struct.pack_into('<I',raw,14,rand(65536)*65536+rand(65536));actor=alloc(raw);p,n=heap[actor];cpu.mem_write(0xd0000+p+28,struct.pack('<H',actor))
 if test%3==0:
  obj=bytearray(8);obj[4]=rand(256);obj[5]=rand(256);struct.pack_into('<H',obj,6,rand(65536));objhandle=alloc(obj);cpu.mem_write(0xd4962,struct.pack('<H',objhandle));cpu.mem_write(0xd0ce4+(y*64+x)*3,b'\x01')
 if test%2:cpu.mem_write(0xd4960,struct.pack('<H',alloc(bytes(8))))
 if test%4:
  count=test%4;registry=bytearray(4+count*2);struct.pack_into('<HH',registry,0,count,count)
  for j in range(count):struct.pack_into('<H',registry,4+j*2,alloc(bytes(38)))
  cpu.mem_write(0xd4eba,struct.pack('<H',alloc(registry)))
 before=snapshot();cpu.mem_write(0xde7f6,struct.pack('<HH',x,y))
 for reg,value in [(UC_X86_REG_CS,segments[10]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,0xe000),(UC_X86_REG_BP,0xe800),(UC_X86_REG_SI,actor)]:cpu.reg_write(reg,value)
 cpu.emu_start(segments[10]['address']+0x60b,segments[1]['address']+0xf000,count=100000);assert cpu.reg_read(UC_X86_REG_IP)==0x657 and draws==[[1,x,y]] and refresh==[4]
 traces.append(dict(actor=actor,x=x,y=y,before=before,after=snapshot()))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/stair-arrival-episode-1.json.gz','wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual0494:060b..0657 including18fe ordinary placement, native object allocation/cache and1228 registry creation/growth. Presentation calls logged.','Synthetic32x32 stair destinations, no occupying actor or closed door; successful heap imports. Excludes prior level save/free, rendering and episodeII.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces))))
