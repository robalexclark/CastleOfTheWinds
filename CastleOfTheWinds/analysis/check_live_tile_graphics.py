"""Actual08c4 terrain/item/creature composition, with abstract compatible-DC blits."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
manifest=json.loads((root/'CastleOfTheWinds/recovered/episode-1/manifest.json').read_text());sizes={int(r['Name']):struct.unpack_from('<ii',source,r['Offset']+4) for r in manifest['Resources'] if r['Type']=='bitmap'}
def api_at(offset):
 raw=bytes(cpu.mem_read(segments[20]['address']+offset,5));assert raw[0]==0x9a;off,seg=struct.unpack_from('<HH',raw,1);return seg*16+off
api={api_at(0x9b2):'rect',api_at(0x9c1):'fill',api_at(0xa24):'icon',api_at(0x9f6):'stretch'}
dcs={};next_dc=0x2000

def graphics_hook(cpu,address,size,user):
 global next_dc
 sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 if address==segments[11]['address']+0x1e92:
  dc=next_dc;next_dc+=1;dcs[dc]=[];ret(2,dc);return
 if address==segments[11]['address']+0x1f08:ret(2);return
 if address==segments[20]['address']+0xe3e:
  bitmap,y,x,dc=struct.unpack('<4H',cpu.mem_read(args,8));resource=bitmap-0x1000;w,h=sizes[resource];dcs[dc].append([3,resource,x,y,w,h,False]);ret(8);return
 if address in stubs:
  if stubs[address]==(3,174):
   resource,zero,instance=struct.unpack('<3H',cpu.mem_read(args,6));assert zero==0;ret(6,resource+0x4000 if resource else 0);return
  if stubs[address]==(3,175):
   resource,zero,instance=struct.unpack('<3H',cpu.mem_read(args,6));assert zero==0;ret(6,resource+0x1000 if resource else 0);return
 if address in api:
  name=api[address]
  if name=='rect':
   bottom,right,top,left,p,seg=struct.unpack('<6H',cpu.mem_read(args,12));cpu.mem_write(seg*16+p,struct.pack('<4H',left,top,right,bottom));ret(12,1)
  elif name=='fill':
   brush,p,seg,dc=struct.unpack('<4H',cpu.mem_read(args,8));left,top,right,bottom=struct.unpack('<4h',cpu.mem_read(seg*16+p,8));dcs[dc].append([1,brush-0x8000,left,top,right-left,bottom-top,False]);ret(8,1)
  elif name=='icon':
   icon,y,x,dc=struct.unpack('<4H',cpu.mem_read(args,8));dcs[dc].append([2,icon-0x4000,x,y,32,32,False]);ret(8,1)
  else:
   rop,high,sh,sw,sy,sx,src,dh,dw,dy,dx,dst=struct.unpack('<12H',cpu.mem_read(args,24));assert (rop,high,sh,sw,sy,sx,dh,dw)==(0x20,0xcc,32,65504,0,31,32,32)
   for kind,resource,x,y,w,h,mirror in dcs[src]:dcs[dst].append([kind,resource,dx+32-x-w,dy+y,w,h,not mirror])
   ret(24,1)
  return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=graphics_hook
# Symbolic graphics handles preserve the real initialized brush/bitmap table selection.
for i in range(20):cpu.mem_write(0xd3cfe+i*2,struct.pack('<H',0x8000+i if i else 0))
cpu.mem_write(0xd3ce2,struct.pack('<H',0x8000));cpu.mem_write(0xd05b2,bytes(4));cpu.mem_write(0xd4130,struct.pack('<H',16))
for i in range(1,37):cpu.mem_write(0xd4c70+i*2,struct.pack('<H',0x1000+18+i))
for offset,value in ((0x3d84,0),(0x4be8,0),(0x4dde,47),(0x3cf6,39),(0x4942,0)):cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
# Load original fixed-area appearance resources; no map/object selection is replaced.
call(21,0x212a,[])
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
floor_object=next(o['handle'] for o in result['objects'] if o['index']==2);floor=struct.unpack_from('<H',record(floor_object),2)[0]
traces=[]
for a in result['actors'][:3]:
 for floor_mode in range(4):
  for heading in list(range(8))+[255]:
   for flags in (0,1,2,4):
    for far in (False,True):
     cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
     actor=a['handle'];p,n=native['heap'][actor];raw=bytearray(record(actor));raw[10]=15;raw[11]&=254;raw[21]=heading;cpu.mem_write(0xd0000+p,bytes(raw));x,y=raw[23],raw[22]
     cpu.mem_write(0xd4d1c,bytes((y,min(47,x+(6 if far else 1)))))
     obj=next(o['handle'] for o in result['objects'] if struct.unpack_from('<H',bytes.fromhex(o['hex']))[0]==actor);op,_=native['heap'][obj]
     cpu.mem_write(0xd0000+op+2,struct.pack('<H',floor if floor_mode else 0))
     if floor_mode in (2,3):
      fp,_=native['heap'][floor];cpu.mem_write(0xd0000+fp+36,struct.pack('<H',2 if floor_mode==2 else 0))
     if heading==3:cpu.mem_write(0xd0ce2+(y*64+x)*3,b'\x13')
     before=dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
     dcs={1:[]};next_dc=0x2000;call(21,0x8c4,[y*32,x*32,flags,1,0xce2+(y*64+x)*3])
     assert set(native['heap'])=={int(h) for h in before['records']}
     for h,expected in before['records'].items():
      if int(h)!=actor:assert record(int(h)).hex()==expected
     traces.append(dict(actor=actor,x=x,y=y,flags=flags,before=before,operations=dcs[1],entity=record(actor).hex()))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual08c4,1628,2d46,1c4c,0cac/1956 and compatible-DC composition decisions. Each case draws one constructed creature cell with absent/empty/single/pile floor inventory, normal/map/unknown/hidden-actor flags, headings and near/far player.','GDI/resources/compatible-DC success are abstract shims. Stretch operations preserve operation order/rectangles/mirror parity; no raster pixel or original Windows/browser claim. Empty/pile fixtures change only container count, testing icon selection without inventory traversal.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/live-tile-graphics-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),mirrored=sum(any(op[6] for op in t['operations']) for t in traces))))
