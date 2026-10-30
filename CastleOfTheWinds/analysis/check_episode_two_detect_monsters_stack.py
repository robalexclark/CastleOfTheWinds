import contextlib,gzip,hashlib,io,json,runpy,struct
from pathlib import Path
from unicorn.x86_const import UC_X86_REG_AX,UC_X86_REG_CS,UC_X86_REG_DS,UC_X86_REG_IP,UC_X86_REG_SP,UC_X86_REG_SS
root=Path.cwd(); evidence=root/'CastleOfTheWinds/evidence/ghidra'; fixture=evidence/'episode-2-item-use-oracle.json.gz'; original=fixture.read_bytes()
with gzip.open(io.BytesIO(original),'rt',encoding='utf8') as parent_stream: parent_fixture=json.load(parent_stream)
try:
 with contextlib.redirect_stdout(io.StringIO()): ns=runpy.run_path(str(root/'CastleOfTheWinds/analysis/check_episode_two_item_use.py'))
finally:
 fixture.write_bytes(original)
n=ns['n']; cpu,heap,segments=n['cpu'],n['heap'],n['segments']; base=0xD0000
cpu.mem_write(base,bytes(n['level_two_data'])); heap.clear()
for a in n['level_two_allocations']:
 h=a['handle']; p,l=n['level_two_heap'][h]; raw=bytes.fromhex(a['hex']); heap[h]=(p,l); cpu.mem_write(base+p,raw)
allocator=n['hook'].__globals__; allocator['next_handle'],allocator['next_pointer']=n['level_two_next_handle'],n['level_two_next_pointer']
def call(si,off,args):
 sp=0xe000; cpu.mem_write(base+sp,struct.pack('<HH'+'H'*len(args),0xfff0,0xd000,*args))
 for reg,val in ((UC_X86_REG_CS,segments[si]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_SP,sp)): cpu.reg_write(reg,val)
 cpu.emu_start(segments[si]['address']+off,0xdfff0,count=2_000_000)
 assert (cpu.reg_read(UC_X86_REG_CS),cpu.reg_read(UC_X86_REG_IP))==(0xd000,0xfff0)
 return cpu.reg_read(UC_X86_REG_AX)
def allocs():
 return [dict(handle=h,length=l,hex=bytes(cpu.mem_read(base+p,l)).hex()) for h,(p,l) in sorted(heap.items()) if h!=93]
# Two native factory handles; copy the first native potion payload to the second handle for a controlled inventory case.
cpu.mem_write(base+0x4eb2,struct.pack('<I',1)); h1=call(10,0x07c0,[0,0,0,2]); h2=call(10,0x07c0,[0,0,0,2])
assert h1 != h2
raw1=bytes(cpu.mem_read(base+heap[h1][0],heap[h1][1])); p2=allocator['next_pointer']+16; allocator['next_pointer']=p2+((len(raw1)+15)&~15); heap[h2]=(p2,len(raw1)); cpu.mem_write(base+h2,struct.pack('<H',p2)); cpu.mem_write(base+p2,raw1)
player=struct.unpack('<H',cpu.mem_read(base+0x4ef0,2))[0]; pp,pl=heap[player]; pr=bytearray(cpu.mem_read(base+pp,pl)); bag=struct.unpack_from('<H',pr,43+13*5)[0]; bp,bl=heap[bag]; br=bytearray(cpu.mem_read(base+bp,bl)); struct.pack_into('<HH',br,36,1,1); struct.pack_into('<H',br,43,h1); cpu.mem_write(base+bp,bytes(br)); struct.pack_into('<H',pr,0x3f,bag); cpu.mem_write(base+pp,bytes(pr))
n['status_calls'].clear(); assert call(10,0x1538,[15])==1 and n['status_calls']==[[1,'You sense monsters']]
first_data=bytes(cpu.mem_read(base,0x10000))
assert struct.unpack_from('<H',first_data,0x4a48)[0]==1 and struct.unpack_from('<HHH',first_data,0x4f1e)==(30,93,0xffff)
# Place the second factory-backed potion in the vacated single inventory slot.
br=bytearray(cpu.mem_read(base+bp,bl)); struct.pack_into('<HH',br,36,1,1); struct.pack_into('<H',br,43,h2); cpu.mem_write(base+bp,bytes(br))
before_data=bytes(cpu.mem_read(base,0x10000)); before_allocs=allocs(); n['status_calls'].clear(); result=call(10,0x1538,[15]); after_data=bytes(cpu.mem_read(base,0x10000)); after_allocs=allocs()
assert result==1 and n['status_calls']==[]
assert struct.unpack_from('<H',after_data,0x4a48)[0]==2 and struct.unpack_from('<HHH',after_data,0x4f1e)==(29,93,0xffff)
queue=struct.unpack_from('<H',after_data,0x4dec)[0]; ptr=struct.unpack('<H',cpu.mem_read(base+queue,2))[0]; record=bytes(cpu.mem_read(base+ptr,14))
# The emulator's LocalAlloc hook drops the just-freed potion handle; restore its live native queue record from DS's handle pointer.
after_allocs=[a for a in after_allocs if a['handle']!=queue]+[dict(handle=queue,length=14,hex=record.hex())]; after_allocs.sort(key=lambda a:a['handle'])
def sl(si,off,length):
 raw=segments[si]['original'][off:off+length]; return dict(segmentIndex=si,offset=off,length=length,sha256=hashlib.sha256(raw).hexdigest())
parent_hash=hashlib.sha256(original).hexdigest()
trace=dict(name='controlled-detect-monsters-potion-stack',setup=dict(level=2,itemHandle=h2,slot=15,firstPotionHandle=h1,firstUseWasNative=True,secondHandleAllocatedByNativeFactory=True,secondRecordCopiedFromFirstFactoryOutput=True,activeBagSlotArrangedBetweenUses=True,useSlice=sl(10,0x1538,590),factorySlice=sl(10,0x07c0,615)),before=dict(dataSegment=before_data.hex(),allocations=before_allocs),after=dict(dataSegment=after_data.hex(),allocations=after_allocs),nativeReturn=result,statusCalls=n['status_calls'])
trace['resultSha256']=hashlib.sha256(json.dumps(trace,sort_keys=True,separators=(',',':')).encode()).hexdigest()
obj=dict(sourceSha256=hashlib.sha256(n['source']).hexdigest(),parentFixture='episode-2-item-use-oracle.json.gz',parentFixtureSha256=parent_hash,parentResultSha256=parent_fixture['resultSha256'],trace=trace)
obj['resultSha256']=hashlib.sha256(json.dumps(obj,sort_keys=True,separators=(',',':')).encode()).hexdigest()
out=evidence/'episode-2-detect-monsters-stack-oracle.json.gz'
with gzip.open(out,'wt',encoding='utf8') as f: json.dump(obj,f,separators=(',',':'))
print(json.dumps(dict(path=str(out),parent=parent_hash,result=obj['resultSha256'],cases=1,clockBefore=struct.unpack_from('<I',before_data,0x3d0a)[0],clockAfter=struct.unpack_from('<I',after_data,0x3d0a)[0],counter=struct.unpack_from('<H',after_data,0x4a48)[0],timer=after_data[0x4f1e:0x4f28].hex(),queue=record.hex(),allocations=len(after_allocs))))
