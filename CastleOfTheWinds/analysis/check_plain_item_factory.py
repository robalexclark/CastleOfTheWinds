"""Execute actual item factory/builders/effect storage and complete shop-zero stock generation."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
native=hook.__globals__;base=bytes(cpu.mem_read(0xd0000,65536));base_heap=native['heap'].copy();base_next=native['next_handle']
def reset(random):
    cpu.mem_write(0xd0000,base);native['heap']=base_heap.copy();native['next_handle']=base_next;cpu.mem_write(0xd4eb2,struct.pack('<I',random))
def record(handle):
    pointer,size=native['heap'][handle];return bytes(cpu.mem_read(0xd0000+pointer,size))
seed=0x12345678

def rand():
    global seed
    seed=(1664525*seed+1013904223)&0xffffffff;return seed
modes=(1,3,65,67);counts=(18,11,14,9,3,7);digest=hashlib.sha256()
for test in range(4096):
    kind=6+(rand()>>8)%6;mode=modes[(rand()>>8)%4];level=(rand()>>8)%41;subtype=(rand()>>8)%counts[kind-6];random=rand()
    if test%3==0:subtype=0
    reset(random);call(14,0x7c2,[mode,subtype,kind,level]);handle=cpu.reg_read(UC_X86_REG_AX);assert handle!=0
    raw=record(handle);digest.update(cpu.mem_read(0xd4eb2,4)+struct.pack('<H',len(raw))+raw)
items_digest=digest.hexdigest();digest=hashlib.sha256();seed=0x12345678;sample=[]
for test in range(128):
    level=(rand()>>8)%26;random=rand();reset(random);cpu.mem_write(0xd0096,struct.pack('<H',level));call(18,0x7ee,[0]);container=record(cpu.reg_read(UC_X86_REG_AX));count=struct.unpack_from('<H',container,36)[0];assert count==26
    digest.update(cpu.mem_read(0xd4eb2,4)+struct.pack('<H',count))
    for i in range(count):
        handle=struct.unpack_from('<H',container,43+i*5)[0];raw=record(handle);digest.update(struct.pack('<H',len(raw))+raw)
        if test==0:sample.append(dict(kind=raw[0],subtype=raw[1],hex=raw.hex()))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),items=dict(cases=4096,resultsSha256=items_digest),stock=dict(cases=128,itemsPerStock=26,resultsSha256=digest.hexdigest()),sample=sample,limitations=['Original item factory, all six supported plain builders, subtype selection, RNG, effect records and allocation helpers execute. Successful logical Kernel local-heap shims only.','Complete shop-zero stock generation executes actual inventory admission, insertion, quantity/totals and item factories. Comparison records final item bytes and RNG, not container bytes or purchasing behavior.','Only modes1/3/65/67 and kinds6..11; no enchanted-equipment branch or other item categories, allocation failure, original Windows or merchant interface.'])
out=root/'CastleOfTheWinds/evidence/ghidra/plain-item-factory-oracle-episode-1.json';out.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({k:v for k,v in result.items() if k!='sample'},indent=2))
