"""Full original Detect Objects reveal body with animation explicitly disabled and synthetic bounded maps."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
texts=[]
def detect_hook(cpu,address,size,user):
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=detect_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];traces=[];seed=0x12345678
indices=[index for index in range(1,256) if struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0]]
def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
for case in range(64):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 width,height=((0,0),(1,1),(27,28),(48,40),(64,64),(1,64),(64,1),(0,64))[case%8]
 raw=bytearray(12288)
 for cell in range(4096):raw[cell*3:cell*3+3]=bytes((rand(256),rand(256),([0]+indices)[rand(len(indices)+1)]))
 contents=[0]*256
 for index in indices:
  handle=struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0];p,_=native['heap'][handle];contents[index]=0x7777 if ((case>>((index-1)%6))&1) else 0;cpu.mem_write(0xd0000+p+2,struct.pack('<H',contents[index]))
 cpu.mem_write(0xd0ce2,bytes(raw));cpu.mem_write(0xd0480,struct.pack('<HH',height,width));cpu.mem_write(0xd00b6,bytes(2));texts=[]
 random_before=bytes(cpu.mem_read(0xd4eb2,4));clock_before=bytes(cpu.mem_read(0xd3cfa,4));call(22,0xf68,[])
 assert bytes(cpu.mem_read(0xd4eb2,4))==random_before and bytes(cpu.mem_read(0xd3cfa,4))==clock_before
 traces.append(dict(width=width,height=height,before=raw.hex(),after=bytes(cpu.mem_read(0xd0ce2,12288)).hex(),contents=contents,texts=texts))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual10a8:0f68 map loop, real original text, lock/unlock imports; animation option explicitly0.64 synthetic dimensions/flags/terrain/object-presence patterns, including padding and zero dimensions.','Nonzero floor words are synthetic markers checked for presence only; no floor-root ownership or original GDI appearance claim. Original game RNG and clock remain unchanged. Full cast/time/animation validated separately.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/object-detection-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),texts=sorted({text for trace in traces for text in trace['texts']})),indent=2))
