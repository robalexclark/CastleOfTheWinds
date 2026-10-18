"""Full original lasting Intelligence/Constitution effects with real strings and derived mana; UI boundaries logged."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
texts=[];refreshes=[]
def attribute_hook(cpu,address,size,user):
 sp=cpu.reg_read(UC_X86_REG_SP)
 if address==segments[9]['address']+0xca:
  mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 if address==segments[9]['address']+0x57e:
  refreshes.append(struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0]);ret(2);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=attribute_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
traces=[]
for attribute,base,modifiers in ((attribute,base,mods) for attribute in (1,2) for base in (0,1,4,5,9,10,19,20,31,32,63,64,65,99,100,127) for mods in ((0,0,0),(-20,0,0),(127,-5,4),(-128,10,-5))):
 for delta in (-32768,-256,-128,-10,-5,-1,0,1,5,127,256,32767):
  cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
  cpu.mem_write(0xd4ce8+attribute,bytes((base,)));cpu.mem_write(0xd4cf0+attribute,bytes((modifiers[0]&255,)));cpu.mem_write(0xd4cf4+attribute,bytes((modifiers[1]&255,)));cpu.mem_write(0xd4cf8+attribute,bytes((modifiers[2]&255,)));cpu.mem_write(0xd4cec+attribute,bytes((max(0,min(base+sum(modifiers),100)),)))
  cpu.mem_write(0xd4d04,struct.pack('<H',1+len(traces)%9));cpu.mem_write(0xd4eb6,b'\x01\0')
  cpu.mem_write(0xd4cfc,struct.pack('<h',1 if len(traces)%2 else 1000))
  before=bytes(cpu.mem_read(0xd0000,65536)).hex();texts=[];refreshes=[]
  call(17,0x118e,[0,4,delta&65535,attribute+4])
  traces.append(dict(attribute=attribute,delta=delta,before=before,after=bytes(cpu.mem_read(0xd0000,65536)).hex(),texts=texts,refreshes=refreshes))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Full1080:118e Intelligence/Constitution modifier4 and15a0 derived mana/health execute with real1060 formatter/loader and original death/stat/low-attribute text. UI display/status boundaries logged; original phase change executes.','1536 synthetic base/modifier/delta/level states; no full casting, animation, scheduler, strength capacity, live Windows UI or episode-two parity claim.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/lasting-attribute-effects-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),texts=sorted({text for trace in traces for text in trace['texts']}),deaths=sorted({bytes.fromhex(trace['after'])[0x4d8e:0x4dde].split(b'\0')[0].decode('latin1') for trace in traces if bytes.fromhex(trace['after'])[0x4eb6]==4})),indent=2))
