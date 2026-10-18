"""Original special-room shape lighting and all four event overrides, actual206c and object allocation."""
import contextlib,io,runpy,struct,json,gzip,hashlib,copy
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
source_defs=json.loads((root/'CastleOfTheWinds/evidence/ghidra/special-room-definitions-episode-1.json').read_text());definitions=[bytes.fromhex(raw) for raw in source_defs['definitions']];shapes=[bytes.fromhex(raw) for raw in source_defs['shapes']]
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle'];traces=[];seed=0x12345678

def rand(n):
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return (seed>>8)%n
for case in range(344):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 definition=bytearray(definitions[case%18] if case<216 else definitions[0])
 if case>=216:
  kind=(case-216)%128;value=(0,255,0x1234,0xffff)[(case-216)//8%4]
  for slot,(tile,event,amount) in enumerate([(34,kind,value),(31,8,0x1234),(29,0,255),(32,0,255)]):
   definition[1+slot*6:7+slot*6]=struct.pack('<4BH',slot+1,slot+1,tile,event,amount)
 shape=shapes[definition[0]];height,width=shape[:2];x,y=1+rand(47-width),1+rand(47-height);depth=(1,2,4,8,24,32)[case//36%6];lit=bool(case//18%2)
 raw=bytearray(rand(256) for _ in range(48*192));cpu.mem_write(0xd0ce2,bytes(raw));cpu.mem_write(0xd4960,bytes(512));cpu.mem_write(0xd0480,struct.pack('<HH',48,48));cpu.mem_write(0xd0096,struct.pack('<H',3));cpu.mem_write(0xd3d88+3*36,struct.pack('<H',depth))
 cpu.mem_write(0xd5d00,bytes(definition));cpu.mem_write(0xd5d40,shape);random=rand(1<<32);cpu.mem_write(0xd4eb2,struct.pack('<I',random));before=bytes(cpu.mem_read(0xd0000,65536))
 call(11,0x206c,[lit,x,y,0x5d40,0x5d00]);data=bytes(cpu.mem_read(0xd0000,65536));objects={str(i):record(struct.unpack_from('<H',data,0x4960+i*2)[0]).hex() for i in range(1,256) if struct.unpack_from('<H',data,0x4960+i*2)[0]}
 traces.append(dict(definition=case%18 if case<216 else 0,definitionData=bytes(definition).hex(),shape=definition[0],x=x,y=y,lit=lit,before=before.hex(),afterMap=data[0xce2:0xce2+48*192].hex(),random=struct.unpack_from('<I',data,0x4eb2)[0],objects=objects))
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/special-room-application-episode-1.json.gz','wt') as output:json.dump(dict(sourceSha256=hashlib.sha256(source).hexdigest(),graphics=bytes(cpu.mem_read(segments[20]['address'],0x2400)).hex(),traces=traces,limits=['Actual206c, original terrain classification, RNG and1088 map-object allocation;344 complete applications:216 shipped-definition cases plus128 synthetic event-kind/word/packing/trap cases, lit/dark and six depth boundary values. All map flags/object bytes/padding and event records retained.','Synthetic initial map bytes/depths isolate semantics; not a claim all inputs are reachable. Room placement, complete generator, fixed quest definitions, runtime event dispatch and browser rendering remain separate.']),output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),objects=sum(len(t['objects']) for t in traces))))
