"""Native creature display visibility, mirroring and icon resource selection."""
import contextlib,io,runpy,struct,json,hashlib
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
def graphics_hook(cpu,address,size,user):
 if address in stubs and stubs[address]==(3,174):
  sp=cpu.reg_read(UC_X86_REG_SP);resource,zero,instance=struct.unpack('<3H',cpu.mem_read(0xd0000+sp+4,6));assert zero==0;ret(6,resource);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=graphics_hook
species=[r['species'] for r in json.loads((root/'CastleOfTheWinds/evidence/ghidra/death-text-oracle-episode-1.json').read_text())['rows']]
rows=[];seed=0x12345678
for i in range(8192):
 def rand(n):
  global seed
  seed=(seed*1664525+1013904223)&0xffffffff;return (seed>>8)%n
 kind=species[i%len(species)];x,y=rand(48),rand(40);px,py=max(0,min(47,x+rand(13)-6)),max(0,min(39,y+rand(13)-6));left,top=rand(20),rand(20);right,bottom=left+rand(45),top+rand(45)
 mode=(i>>1)&1;reveal=(i>>2)&1;flags=4 if i&8 else 0;heading=255 if i%9==8 else i%9;active=i&255
 entity=bytearray(38);entity[1]=kind;entity[10]=active;entity[21]=heading;entity[22]=y;entity[23]=x;cpu.mem_write(0xd5000,bytes(entity))
 cpu.mem_write(0xd4d1c,bytes((py,px)));cpu.mem_write(0xd4942,struct.pack('<H',reveal))
 for offset,value in ((0x3d84,left),(0x4be8,top),(0x4dde,right),(0x3cf6,bottom)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
 cpu.mem_write(0xd0ce3+(y*64+x)*3,bytes((flags,)))
 call(12,0x1628,[mode,x,y,0x5000]);visible=bool(cpu.reg_read(UC_X86_REG_AX));call(19,0x2d46,[0x5000]);mirror=bool(cpu.reg_read(UC_X86_REG_AX));call(19,0x1c4c,[kind]);icon=cpu.reg_read(UC_X86_REG_AX)
 rows.append(dict(species=kind,x=x,y=y,playerX=px,playerY=py,left=left,top=top,right=right,bottom=bottom,mode=mode,reveal=bool(reveal),flags=flags,heading=heading,active=active,visible=visible,mirror=mirror,icon=icon))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),map=bytes(cpu.mem_read(0xd0ce2,0x3000)).hex(),rows=rows,limits=['Actual1058:1628,1268,1178,1090:2c98,2d46,2c0c,1c4c and actual14ce line of sight on the second-area terrain. All51 creature species.','LOADICON returns the requested resource ID; no GDI pixels, renderer mutation or UI/animation claim. Target lighting flags vary; map terrain remains unchanged.'])
(root/'CastleOfTheWinds/evidence/ghidra/entity-graphics-episode-1.json').write_text(json.dumps(result,separators=(',',':'))+'\n')
print(json.dumps(dict(cases=len(rows),visible=sum(r['visible'] for r in rows),mirrored=sum(r['mirror'] for r in rows),icons=len({r['icon'] for r in rows}))))
