"""Execute original New Game and opening world; imports use the reusable native machine."""
from pathlib import Path
exec(compile(Path(__file__).with_name('native_episode_one.py').read_text(), 'native_episode_one.py', 'exec'))
initial=bytes(segments[31]['data']);cpu.mem_write(0xd0000+0x4cec,bytes((globals().get('DEVELOPMENT_SETUP') or {}).get('attributes',(45,45,45,45))));cpu.mem_write(0xd0000+0x4dea,b'\0\0')
for reg,value in [(UC_X86_REG_CS,segments[1]['address']>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000)]:cpu.reg_write(reg,value)
cpu.emu_start(segments[1]['address']+0x3194,segments[1]['address']+0x32f7,count=100000)
assert cpu.reg_read(UC_X86_REG_IP)==0x32f7
call(11,0,[])
for offset,value in ((0x495e,27),(0x4d68,28),(0x3d84,0),(0x4be8,0),(0x4dde,27),(0x3cf6,28),(0x336,0),(0x334,0),(0x33a,0),(0x338,0),(0x4eae,0x1234)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
call(11,0x494,[0,0,0])
height,width=struct.unpack('<HH',cpu.mem_read(0xd0480,4));raw=bytes(cpu.mem_read(0xd0ce2,height*64*3))
objects=[]
for i in range(1,256):
 handle=struct.unpack('<H',cpu.mem_read(0xd4960+i*2,2))[0]
 if handle:
  pointer,size=heap[handle];objects.append(dict(index=i,handle=handle,hex=bytes(cpu.mem_read(0xd0000+pointer,size)).hex()))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),width=width,height=height,positionsHex=bytes(cpu.mem_read(0xd4d1c,4)).hex(),mapSha256=hashlib.sha256(raw).hexdigest(),objects=objects,statusRefreshes=refresh,flagsHex=bytes(cpu.mem_read(0xd4eb6,2)).hex(),limitations=['Original New Game inventory, level-table init and complete opening-level loader execute. Successful logical heap and bounded UI/bitmap-handle shims; no GDI rendering or actual Windows windows.','Full-map view27x28 supplied as host viewport configuration. Starts before world creation but after skipped startup/dialogs; no original story dialog or ongoing entity turns.'])
if __name__ == '__main__':
 out=root/'CastleOfTheWinds/evidence/ghidra/opening-world-oracle-episode-1.json';out.write_text(json.dumps(result,indent=2)+'\n');(out.parent/'opening-world-map.bin').write_bytes(raw);print(json.dumps(result,indent=2))
