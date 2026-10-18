"""Native normal-color full-scene paint on complete generated dungeon worlds."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_live_scene_graphics.py').read_text().split('# The actor list')[0], 'check_live_scene_graphics.py', 'exec'))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-population-combined-episode-1.json.gz','rt') as f:worlds=json.load(f)['traces']
profile=bytes(cpu.mem_read(0xd0000,65536));original_scene_hook=scene_hook;width=height=32

def dungeon_scene_hook(cpu,address,size,user):
 if address in paint_api and paint_api[address]=='begin':
  sp=cpu.reg_read(UC_X86_REG_SP);p,seg,hwnd=struct.unpack('<3H',cpu.mem_read(0xd0000+sp+4,6));cpu.mem_write(seg*16+p,struct.pack('<6H',1,0,0,0,width*32,height*32)+bytes(20));ret(6,1);return
 original_scene_hook(cpu,address,size,user)
store_hook.__globals__['hook']=dungeon_scene_hook
traces=[]
for trace in worlds:
 for mode in range(4):
  state=trace['after'];data=bytearray.fromhex(state['data']);cpu.mem_write(0xd0000,bytes(data));native['heap'].clear();native['next_handle']=state['nextHandle']
  for h,raw in state['records'].items():
   handle=int(h);contents=bytes.fromhex(raw);p=struct.unpack_from('<H',data,handle)[0];native['heap'][handle]=(p,len(contents));cpu.mem_write(0xd0000+p,contents)
  height,width=struct.unpack_from('<HH',data,0x480);level=trace['level'];y,x=data[0x3d92+level*36:0x3d94+level*36];cpu.mem_write(0xd4d1c,bytes([y,x]));cpu.mem_write(0xd4eb7,bytes([data[0x4eb7]&127]))
  for offset,n in [(0x3cfe,40),(0x3ce2,2),(0x4c70,74),(0x4130,2)]:cpu.mem_write(0xd0000+offset,profile[offset:offset+n])
  for offset,value in [(0x3d84,0),(0x4be8,0),(0x4dde,width-1),(0x3cf6,height-1),(0x495e,width),(0x4d68,height),(0x4942,0),(0x5b2,0),(0x5b4,0)]:cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
  call(21,0x212a,[])
  for py in range(height):
   for px in range(width):
    offset=0xd0ce3+(py*64+px)*3;flags=cpu.mem_read(offset,1)[0]&253
    if mode==2 and cpu.mem_read(offset-1,1)[0]==34:flags&=239
    explored=mode==0 or (mode==1 and abs(px-x)<=2 and abs(py-y)<=2) or (mode==2 and (px*17+py*31)%7<3);cpu.mem_write(offset,bytes([flags|(2 if explored else 0)]))
  list_handle=struct.unpack('<H',cpu.mem_read(0xd4eba,2))[0];registry=record(list_handle);actors=list(struct.unpack_from('<'+'H'*struct.unpack_from('<H',registry)[0],registry,4))
  before=dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in native['heap']});render_env['dcs']={1:[]};render_env['next_dc']=0x2000;call(21,0x3aa,[0,1])
  traces.append(dict(before=before,operations=normalized(render_env['dcs'][1]),actors={str(h):record(h).hex() for h in actors}))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-scene-graphics-episode-1.json.gz','wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),fogStockObject=0,traces=traces,limits=['Actual03aa normal-color terrain/fog, items and registered-creature redraw on24 complete generated levels3/4/5 with four exploration patterns each.','Full-map zero-scroll client rectangle and abstract GDI/resource imports; player overlay excluded. No actual Windows/browser pixels, dirty rectangles, map/monochrome views or public gameplay.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),draws=sum(len(t['operations']) for t in traces))))
