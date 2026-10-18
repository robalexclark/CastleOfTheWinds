"""Actual1038:0af6 Get command, coin credit, admission, restore order and cleanup."""
import contextlib,io,runpy,struct,json,hashlib,copy,gzip
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})
texts=[]
def pickup_hook(cpu,address,size,user):
 if address==segments[9]['address']+0xca:
  sp=cpu.reg_read(UC_X86_REG_SP);mode,p=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4));texts.append(bytes(cpu.mem_read(0xd0000+p,256)).split(b'\0')[0].decode('latin1'));ret(4);return
 if address==segments[20]['address']+0x1326:ret(6);return
 if address==segments[9]['address']+0x57e:ret(2);return
 story_hook(cpu,address,size,user)
store_hook.__globals__['hook']=pickup_hook
memory=bytes(cpu.mem_read(0,0x100000));heap=copy.deepcopy(native['heap']);next_handle=native['next_handle']
floor_object=next(o['handle'] for o in result['objects'] if o['index']==2);floor=struct.unpack_from('<H',record(floor_object),2)[0]
player=struct.unpack('<H',cpu.mem_read(0xd4dea,2))[0];player_pointer,_=native['heap'][player];bag=struct.unpack_from('<H',record(player),0x6c)[0];wallet=struct.unpack_from('<H',record(player),0x71)[0]
def snapshot():return dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(),records={str(h):record(h).hex() for h in sorted(native['heap'])})
traces=[]
ordinary_kinds=(1,2,3,4,5,12,13,14,17,19,20)
name_counts={1:43,2:39,3:20,4:17,5:11,12:18,13:7,14:10}
fallback_selectors=(0,1,2,3,4,5,7)
def add_named_ordinary_item(case):
 kind=ordinary_kinds[case%len(ordinary_kinds)]; phase=case//len(ordinary_kinds); subtype=phase%name_counts.get(kind,2)
 if kind==2 and phase<2:subtype=1
 call(12,0x1f58,[22,0x42]);handle=cpu.reg_read(UC_X86_REG_AX)
 item=bytearray(22);item[0]=kind;item[1]=subtype;item[9]=(phase&1) if kind in (1,2) else 1;item[10]=0x10
 if kind==12:item[11]=fallback_selectors[(case//len(ordinary_kinds))%len(fallback_selectors)]
 if kind in (3,4):struct.pack_into('<H',item,14,4)
 pointer,_=native['heap'][handle];cpu.mem_write(0xd0000+pointer,bytes(item))
 call(14,0x162,[0,65535,floor,handle]);assert cpu.reg_read(UC_X86_REG_AX)==1,(case,kind,subtype)
for i in range(96):
 cpu.mem_write(0,memory);native['heap'].clear();native['heap'].update(copy.deepcopy(heap));native['next_handle']=next_handle
 cpu.mem_write(0xd4d1c,bytes((19,18)));variant=i%8;quantity=(0,1,17,65535,65536,4294967295)[i//16]
 for d in range((i//8)%3):
  call(12,0x1f58,[22,0x42]);coin=cpu.reg_read(UC_X86_REG_AX);call(15,0x20d8,[quantity&65535,quantity>>16,1+(i+d)%4,coin]);call(14,0x162,[0,65535,floor,coin]);assert cpu.reg_read(UC_X86_REG_AX)==1
 if variant in (1,3):
  p,_=native['heap'][bag];cpu.mem_write(0xd0000+p+20,bytes(4))
 if variant in (2,3):
  p,_=native['heap'][wallet];cpu.mem_write(0xd0000+p+20,bytes(4))
 if variant in (4,6):cpu.mem_write(0xd0000+player_pointer+0x71,bytes(2))
 if variant in (5,6):cpu.mem_write(0xd0000+player_pointer+0x6c,bytes(2))
 if variant==7:
  cpu.mem_write(0xd4d1c,bytes((39,24)))
 if i&8:
  name=b'Ground pile\0';call(12,0x1f58,[len(name),0x42]);handle=cpu.reg_read(UC_X86_REG_AX);p,_=native['heap'][handle];cpu.mem_write(0xd0000+p,name);fp,_=native['heap'][floor];cpu.mem_write(0xd0000+fp+6,struct.pack('<H',handle))
 if i&32:
  for container in (bag,wallet):
   cp,_=native['heap'][container];flags=record(container)[9];cpu.mem_write(0xd0000+cp+9,bytes(((flags&248)|1|(((i//8)%4)*2),)))
 if variant!=7:add_named_ordinary_item(i)
 before=snapshot();texts=[];call(8,0xaf6,[]);traces.append(dict(before=before,after=snapshot(),texts=texts))
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),traces=traces,limits=['Actual1038:0af6, inventory removal/append,179a credit, quantity builder, full original item/container names, warning strings and empty-object/root cleanup.96 native Get commands cover armor/currency cases plus generic and identified potion/scroll records and known-name ordinary records for kinds3-5,12-14,17,19,20; missing/restricted bag/purse, no-pile, named-root and quantity-boundary states.','Successful logical heap/UI imports. Missing slots, modified capacities and the added ordinary records are synthetic memory states; no nested/container pickup, allocation failure, live Windows UI or complete campaign claim. No scheduler is intercepted: Get consumes no original game time.'])
with gzip.open(root/'CastleOfTheWinds/evidence/ghidra/floor-pickup-episode-1.json.gz','wt') as output:json.dump(result,output,separators=(',',':'))
print(json.dumps(dict(cases=len(traces),messages=sorted({text for t in traces for text in t['texts']})),indent=2))
