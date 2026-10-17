"""Execute original fixed level1 constructor, copy helper and object allocator with logical heap shims."""
from pathlib import Path
setup=(Path(__file__).with_name('check_opening_world.py')).read_text().split('initial=bytes')[0]
exec(compile(setup,'check_opening_world.py','exec'))
cpu.mem_write(0xd0ce2,bytes(0x3000));cpu.mem_write(0xd4962,bytes(0x200));cpu.mem_write(0xd4eb0,bytes(2))
sentinel=segments[1]['address']+0xf000
cpu.mem_write(0xde000,struct.pack('<HH',0xf000,segments[1]['address']>>4))
for reg,value in [(UC_X86_REG_CS,segments[26]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_BP,0xe800),(UC_X86_REG_SP,0xe000)]:cpu.reg_write(reg,value)
cpu.emu_start(segments[26]['address'],sentinel,count=100000)
assert cpu.reg_read(UC_X86_REG_CS)==segments[1]['address']>>4 and cpu.reg_read(UC_X86_REG_IP)==0xf000
cells=bytes(cpu.mem_read(0xd0ce2,0x3000));objects=[]
for index in range(1,256):
 handle=struct.unpack('<H',cpu.mem_read(0xd4962+(index-1)*2,2))[0]
 if handle:
  pointer,size=heap[handle];objects.append(dict(index=index,raw=bytes(cpu.mem_read(0xd0000+pointer,size)).hex()))
assert len(objects)==8
metadata=bytes(segments[10]['original'][0x63+36:0x63+72])
digest=hashlib.sha256(cells)
for obj in objects:digest.update(bytes((obj['index'],))+bytes.fromhex(obj['raw']))
digest.update(metadata)
memory=bytes(cpu.mem_read(0xd0000,65536));(root/'CastleOfTheWinds/evidence/ghidra/first-area-memory.bin').write_bytes(memory)
result=dict(sceneMemorySha256=hashlib.sha256(memory).hexdigest(),sourceSha256=hashlib.sha256(source).hexdigest(),resultsSha256=digest.hexdigest(),width=metadata[11],height=metadata[10],start={'x':metadata[13],'y':metadata[12]},objects=objects,limits=['Actual10d0:0000 constructor, copy helper and object allocator execute with successful bounded logicalheap imports.','No level-loader, cache persistence, story, visibility, graphics or originalWindows execution is claimed.'])
out=root/'CastleOfTheWinds/evidence/ghidra/first-area-oracle-episode-1.json';out.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
