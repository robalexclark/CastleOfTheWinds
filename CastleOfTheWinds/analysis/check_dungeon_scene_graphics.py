"""Native normal-color full-scene paint on complete generated dungeon worlds."""
from pathlib import Path
exec(compile(Path(__file__).with_name('check_live_scene_graphics.py').read_text().split('# The actor list')[0], 'check_live_scene_graphics.py', 'exec'))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-population-combined-episode-1.json.gz','rt') as f:population=json.load(f)
if population['sourceSha256']!=hashlib.sha256(source).hexdigest():raise ValueError('Generated population fixture source differs.')
worlds=population['traces']
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-constructor-episode-1.json.gz','rt') as f:constructor=json.load(f)
if constructor['sourceSha256']!=hashlib.sha256(source).hexdigest():raise ValueError('Dungeon constructor fixture source differs.')
constructors=constructor['traces']
level6={};level10={};level11={};level12={};level13={};level14={};level15={};level16={};level17={};level18={};level19={};level20={}
for trace in constructors:
 if trace['level'] not in (6,10,11,12,13,14,15,16,17,18,19,20):continue
 data=bytes.fromhex(trace['after']['data']);difficulty=struct.unpack_from('<H',data,0x4c60)[0]
 (level6 if trace['level']==6 else level10 if trace['level']==10 else level11 if trace['level']==11 else level12 if trace['level']==12 else level13 if trace['level']==13 else level14 if trace['level']==14 else level15 if trace['level']==15 else level16 if trace['level']==16 else level17 if trace['level']==17 else level18 if trace['level']==18 else level19 if trace['level']==19 else level20).setdefault(difficulty,dict(level=trace['level'],after=trace['after']))
if sorted(level6)!=[0,1,2,3]:raise ValueError('Expected a native level6 constructor world for each difficulty.')
if sorted(level10)!=[0,1,2,3]:raise ValueError('Expected a native level10 constructor world for each difficulty.')
if sorted(level11)!=[0,1,2,3]:raise ValueError('Expected a native level11 constructor world for each difficulty.')
if sorted(level12)!=[0,1,2,3]:raise ValueError('Expected a native level12 constructor world for each difficulty.')
if sorted(level13)!=[0,1,2,3]:raise ValueError('Expected a native level13 constructor world for each difficulty.')
if sorted(level14)!=[0,1,2,3]:raise ValueError('Expected a native level14 constructor world for each difficulty.')
if sorted(level15)!=[0,1,2,3]:raise ValueError('Expected a native level15 constructor world for each difficulty.')
if sorted(level16)!=[0,1,2,3]:raise ValueError('Expected a native level16 constructor world for each difficulty.')
if sorted(level17)!=[0,1,2,3]:raise ValueError('Expected a native level17 constructor world for each difficulty.')
if sorted(level18)!=[0,1,2,3]:raise ValueError('Expected a native level18 constructor world for each difficulty.')
if sorted(level19)!=[0,1,2,3]:raise ValueError('Expected a native level19 constructor world for each difficulty.')
if sorted(level20)!=[0,1,2,3]:raise ValueError('Expected a native level20 constructor world for each difficulty.')
worlds.extend(level6[difficulty] for difficulty in range(4));worlds.extend(level10[difficulty] for difficulty in range(4));worlds.extend(level11[difficulty] for difficulty in range(4));worlds.extend(level12[difficulty] for difficulty in range(4));worlds.extend(level13[difficulty] for difficulty in range(4));worlds.extend(level14[difficulty] for difficulty in range(4));worlds.extend(level15[difficulty] for difficulty in range(4));worlds.extend(level16[difficulty] for difficulty in range(4));worlds.extend(level17[difficulty] for difficulty in range(4));worlds.extend(level18[difficulty] for difficulty in range(4));worlds.extend(level19[difficulty] for difficulty in range(4));worlds.extend(level20[difficulty] for difficulty in range(4))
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
  traces.append(dict(level=level,mode=mode,before=before,operations=normalized(render_env['dcs'][1]),actors={str(h):record(h).hex() for h in actors}))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/dungeon-scene-graphics-episode-1.json.gz','wt') as f:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),fogStockObject=0,traces=traces,limits=['Actual03aa normal-color terrain/fog, items and registered-creature redraw on24 complete generated level3/4/5 worlds and four complete native level6 and level10–20 constructor worlds, each with four exploration patterns.','Full-map zero-scroll client rectangle and abstract GDI/resource imports; player overlay excluded. No actual Windows/browser pixels, dirty rectangles, map/monochrome views or gameplay. Stair transitions are checked separately by the Release session test.']),f,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),draws=sum(len(t['operations']) for t in traces))))
