"""Native four-stack transfer 1068:1834; preserves partial completion and current-item rollback."""
exec((__import__('pathlib').Path(__file__).with_name('check_inventory_stack.py')).read_text().split('seed=0x12345678')[0])
seed=0x12345678
def rand():
 global seed
 seed=(1664525*seed+1013904223)&0xffffffff;return seed
hash=hashlib.sha256();failures=partial=0
for test in range(4096):
 player=rand()%3;silent=rand()%2
 for handle,record in ((0x6000,0x6200),(0x6002,0x6400)):
  cpu.mem_write(0x30000+handle,struct.pack('<H',record));cpu.mem_write(0x30000+record,bytes(256))
  flags=(rand()>>8)&255;a=rand();b=rand();cap=rand();othercap=rand()
  if test%4!=3:cap=othercap=0xffffffff
  cpu.mem_write(0x30000+record+9,struct.pack('<BHIIII',flags,0,a,b,cap,othercap))
 quantities=[]
 for i in range(4):
  sourceHandle=0x6010+i*2;destHandle=0x6020+i*2;sourceRecord=0x6800+i*0x40;destRecord=0x6a00+i*0x40
  cpu.mem_write(0x30000+sourceHandle,struct.pack('<H',sourceRecord));cpu.mem_write(0x30000+destHandle,struct.pack('<H',destRecord))
  cpu.mem_write(0x30000+sourceRecord,bytes(64));cpu.mem_write(0x30000+destRecord,bytes(64))
  q=rand();dq=rand();quantities.append(q)
  if test%8==0:q=0;quantities[-1]=0
  cpu.mem_write(0x30000+sourceRecord,bytes((18,i+1)));cpu.mem_write(0x30000+sourceRecord+18,struct.pack('<I',q));cpu.mem_write(0x30000+destRecord+18,struct.pack('<I',dq))
  cpu.mem_write(0x3622b+i*5,struct.pack('<H',destHandle));cpu.mem_write(0x3642b+i*5,struct.pack('<H',sourceHandle))
 cpu.mem_write(0x34dea,struct.pack('<H',0x6000+player*2 if player<2 else 0));cpu.mem_write(0x3f806,struct.pack('<HH',0x6000,0x6002));cpu.reg_write(UC_X86_REG_BP,0xf800);cpu.reg_write(UC_X86_REG_SP,0xf000);refresh=0;messages=[];cpu.mem_write(0x34eb7,bytes((silent*128,)))
 cpu.emu_start(0x11843,0x118b7,count=10000)
 assert cpu.reg_read(UC_X86_REG_IP)==0x18b7 and cpu.reg_read(UC_X86_REG_SP)==0xf000 and len(messages)<=1
 success=cpu.reg_read(UC_X86_REG_AX);failures+=success==0;partial+=success==0 and refresh>0
 hash.update(struct.pack('<H',success))
 for i in range(4):hash.update(cpu.mem_read(0x36812+i*0x40,4)+cpu.mem_read(0x36a12+i*0x40,4))
 hash.update(cpu.mem_read(0x3620c,8)+cpu.mem_read(0x3640c,8)+bytes((refresh,len(messages)))+b''.join(struct.pack('<H',m) for m in messages))
result=dict(cases=4096,failures=failures,partialFailures=partial,sourceSha256=hashlib.sha256(source).hexdigest(),resultsSha256=hash.hexdigest(),codeSha256=hashlib.sha256(original[0x1843:0x18b7]).hexdigest(),helpers={'1068:179a':hashlib.sha256(original[0x179a:0x1834]).hexdigest(),'1068:0326':hashlib.sha256(original[0x326:0x44a]).hexdigest(),'1068:044a':hashlib.sha256(original[0x44a:0x4e6]).hexdigest(),'1078 segment':hashlib.sha256(segment(16)).hexdigest()},encoding='Exact script generator; success uint16,interleaved source/destination quantity uint32 for four slots,destination totals pair,source totals pair,load-request count,message-count,message ID',limitations=['Four distinct kind18 records with subtypes1..4, disjoint one-node source/destination chains; original1834/179a/admission/contribution/totals execute. UI and final load-call boundaries shimmed. Earlier successful stack moves remain committed on later failure.'])
(root/'CastleOfTheWinds/evidence/ghidra/inventory-stack-transfer-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
