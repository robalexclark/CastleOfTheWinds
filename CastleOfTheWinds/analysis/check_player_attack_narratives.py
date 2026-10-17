"""Original340a/3148 narrative selection and RNG, stopping at source text formatter."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
message=None;formatted=None
def narrative_hook(cpu,address,size,user):
 global message,formatted
 if address==segments[12]['address']+0x4d72:
  sp=cpu.reg_read(UC_X86_REG_SP);args=struct.unpack('<7H',cpu.mem_read(0xd0000+sp+4,14));message=args[5]
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));assert mode==0;formatted=bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0];ret(4);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=narrative_hook
species=[s for s in range(77) if struct.unpack('<H',cpu.mem_read(segments[19]['address']+0xa96+s*2,2))[0]]
actor=result['actors'][0]['handle'];pointer,n=native['heap'][actor];player_pointer,_=native['heap'][player];weapon=struct.unpack_from('<H',record(player),0x35)[0];weapon_pointer,_=native['heap'][weapon]
digest=hashlib.sha256();selected=set()
for i in range(8192):
 cpu.mem_write(0xd0000+pointer+1,bytes((species[i%len(species)],)));kind=i%19
 cpu.mem_write(0xd0000+player_pointer+0x35,struct.pack('<H',0 if kind==18 else weapon))
 if kind!=18:cpu.mem_write(0xd0000+weapon_pointer+1,bytes((kind,)))
 cpu.mem_write(0xd4eb2,struct.pack('<I',(0x12345678+i*1234567)&0xffffffff));message=None;formatted=None
 if i&1:call(19,0x3148,[(i>>1)&1,(i%31)-5 &65535,pointer])
 else:call(19,0x340a,[pointer])
 assert message is not None;selected.add(message);digest.update(struct.pack('<H',message));digest.update(cpu.mem_read(0xd4eb2,4));assert formatted is not None;digest.update(struct.pack("<H",len(formatted))+formatted)
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cases=8192,selectedMessages=len(selected),resultsSha256=digest.hexdigest(),limits=['Actual340a miss and3148 hit/kill selection, actual weapon-class helper and gameplay RNG, all51 valid species,18 weapon subtypes and unarmed.','Original formatter executes; display logs its exact byte string. Verifies text IDs, text and RNG, not screen appearance or full player attacks.'])
(root/'CastleOfTheWinds/evidence/ghidra/player-attack-narratives-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
