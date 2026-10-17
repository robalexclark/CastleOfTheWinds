"""Native03aa full normal-color fog paint,0720 batching and1106 creature redraw."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_live_tile_graphics.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
render_env=graphics_hook.__globals__
stock_code=bytes(cpu.mem_read(segments[1]['address']+0x810,5));assert stock_code[0]==0x9a
stock_offset,stock_segment=struct.unpack_from('<HH',stock_code,1);stock_api=stock_segment*16+stock_offset;fog_stock=None
paint_api={api_at(0x426):'begin',api_at(0x6cc):'end',api_at(0x6d8):'get',api_at(0x70f):'release'}
def scene_hook(cpu,address,size,user):
 global fog_stock
 sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
 if address==stock_api:
  fog_stock=struct.unpack('<H',cpu.mem_read(args,2))[0];ret(2,0x8000);return
 if address in paint_api:
  name=paint_api[address]
  if name=='begin':
   p,seg,hwnd=struct.unpack('<3H',cpu.mem_read(args,6));cpu.mem_write(seg*16+p,struct.pack('<6H',1,0,0,0,48*32,40*32)+bytes(20));ret(6,1)
  elif name=='end':ret(6,1)
  elif name=='get':ret(2,1)
  else:ret(4,1)
  return
 if address==segments[20]['address']+0x137e:ret(2);return
 if address==segments[20]['address']+0x1620:ret(4);return
 if address==segments[20]['address']+0x1326:ret(6);return
 graphics_hook(cpu,address,size,user)
store_hook.__globals__['hook']=scene_hook
# Execute original1008:080d..0818: push stock selector, GETSTOCKOBJECT and store fog brush3ce2.
cpu.reg_write(UC_X86_REG_CS,segments[1]['address']>>4);cpu.reg_write(UC_X86_REG_SP,0xe000)
cpu.emu_start(segments[1]['address']+0x80d,segments[1]['address']+0x818,count=100)
assert fog_stock==0 and struct.unpack('<H',cpu.mem_read(0xd3ce2,2))[0]==0x8000
# Normalize native horizontal brush batching into32px cells, retaining order and all duplicate redraws.
def normalized(operations):
 result=[]
 for kind,resource,x,y,w,h,mirror in operations:
  if kind==1:
   assert w%32==0 and h==32 and not mirror
   result.extend([[kind,resource,px,y,32,32,False] for px in range(x,x+w,32)])
  else:result.append([kind,resource,x,y,w,h,mirror])
 return result
# The actor list comes from the saved raw world rather than an object-renderer result.
cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
list_handle=struct.unpack('<H',cpu.mem_read(0xd4eba,2))[0];list_raw=record(list_handle);actors=list(struct.unpack_from('<'+'H'*struct.unpack_from('<H',list_raw)[0],list_raw,4))
traces=[]
for i in range(40):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 selected=actors[i%len(actors)];raw=record(selected);py,px=(39,24) if i%5==0 else (raw[22],min(47,raw[23]+(1 if i%2 else 6)));cpu.mem_write(0xd4d1c,bytes((py,px)))
 for j,actor in enumerate(actors):
  p,_=native['heap'][actor];r=bytearray(record(actor));r[10]=15 if i&1 else 14;r[11]=(r[11]&254)|((i+j)&1);r[21]=255 if i%9==8 else i%9;cpu.mem_write(0xd0000+p,bytes(r))
 for y in range(40):
  for x in range(48):
   offset=0xd0ce3+(y*64+x)*3;flags=cpu.mem_read(offset,1)[0]&253
   explored=i%4==0 or (i%4==1 and abs(px-x)<=2 and abs(py-y)<=2) or (i%4==2 and (x*17+y*31+i)%7<3)
   cpu.mem_write(offset,bytes((flags|(2 if explored else 0),)))
 before=dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
 render_env['dcs']={1:[]};render_env['next_dc']=0x2000;call(21,0x3aa,[0,1])
 assert set(native['heap'])=={int(h) for h in before['records']}
 for h,expected in before['records'].items():
  if int(h) not in actors:assert record(int(h)).hex()==expected
 traces.append(dict(before=before,operations=normalized(render_env['dcs'][1]),actors={str(h):record(h).hex() for h in actors}))
result=dict(fogStockObject=fog_stock,sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual03aa/0720/08c4 fog paint and1106 entity-list redraw, full48x40 zero-scroll normal view;40 player/exploration/heading/seen-state scenarios.','BeginPaint supplies a full client rectangle; GDI/DC/resource calls are abstract shims. Horizontal brush batches are split into cells.137e brush-origin setup and1326 invalidation presentation are skipped; player1620 overlay is excluded. No original Windows/browser pixels, partial dirty rectangles, map/monochrome view or campaign equivalence claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/live-scene-graphics-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),draws=sum(len(t['operations']) for t in traces))))
