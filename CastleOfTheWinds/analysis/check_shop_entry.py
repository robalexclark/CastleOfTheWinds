"""Original merchant entry/close with bounded stock/title/message/post host boundaries."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
cpu.hook_del(hook_handle);base=bytes(cpu.mem_read(0xd0000,65536));events=[]
def event(*values):events.append(tuple(values)+(0,)*(8-len(values)))
def entry_hook(cpu,address,size,user):
    sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
    if address==segments[17]['address']+0x7ee:
        shop_arg=struct.unpack('<H',cpu.mem_read(args,2))[0];event(1,shop_arg,stock_result);ret(2,stock_result);return
    if address==segments[17]['address']+0x90e:
        shop_arg=struct.unpack('<H',cpu.mem_read(args,2))[0];event(2,shop_arg);ret(2);return
    if address==segments[12]['address']+0x5344:
        title_id=struct.unpack('<H',cpu.mem_read(args,2))[0];event(3,title_id,title_result);ret(2,title_result);return
    if address==segments[9]['address']+0x298:
        flags,text_id=struct.unpack('<HH',cpu.mem_read(args,4));assert flags==0;event(4,text_id);ret(4);return
    if stubs.get(address)==(3,110):
        low,high,command,message,window=struct.unpack('<5H',cpu.mem_read(args,10));event(5,window,message,command,low,high);ret(10,1);return
    if stubs.get(address) in ((1,8),(1,9)):
        handle=struct.unpack('<H',cpu.mem_read(args,2))[0];assert handle==0x6000;ret(2,0x7000 if stubs[address][1]==8 else 0);return
    hook(cpu,address,size,user)
cpu.hook_add(UC_HOOK_CODE,entry_hook)
seed=0x12345678;digest=hashlib.sha256();opened=blocked=0;title_ids=struct.unpack('<8H',segments[17]['data'][0x64:0x74])
def rand():
    global seed
    seed=(1664525*seed+1013904223)&0xffffffff;return seed
slices=((0x522,112),(0x5ae,4),(0x32c,2))
def capture():
    for offset,size in slices:digest.update(cpu.mem_read(0xd0000+offset,size))
    digest.update(cpu.mem_read(0xd7000,8));digest.update(struct.pack('<H',len(events)))
    for row in events:digest.update(struct.pack('<8H',*row))
for test in range(4096):
    shop=(rand()>>8)%8;blocking=(rand()>>8)%3==0;cached_stock=(rand()>>8)%2!=0;cached_title=(rand()>>8)%2!=0;original_link=rand()&65535
    stock_result=0 if test%11==0 else 0x6300;title_result=0 if test%13==0 else 0x6500;clock=rand();positions=bytes((rand()>>8)%64 for _ in range(4));window=rand()&65535
    cpu.mem_write(0xd0000,base);cpu.mem_write(0xd0000+0x508,struct.pack('<H',int(blocking)));cpu.mem_write(0xd0000+0x5ae,b'\xff\xff');cpu.mem_write(0xd0000+0x5b0,b'\x98\x76');cpu.mem_write(0xd0000+0x32c,b'\x34\x12')
    cpu.mem_write(0xd4d1c,positions);cpu.mem_write(0xd4cc0,struct.pack('<H',window));cpu.mem_write(0xd7000,struct.pack('<4H',0,original_link,0,0));cpu.mem_write(0xd6000,struct.pack('<H',0x7000))
    y,x=positions[:2];cpu.mem_write(0xd0ce4+(y*64+x)*3,b'\x01');cpu.mem_write(0xd4962,struct.pack('<H',0x6000))
    cpu.mem_write(0xd0000+0x522+shop*14+10,struct.pack('<HH',0x6400 if cached_title else 0,0x6200 if cached_stock else 0))
    events.clear();call(18,0x704,[shop,0x522+shop*14]);capture()
    if not blocking:
        opened+=1;events.clear();cpu.mem_write(0xd3cfa,struct.pack('<I',clock));call(18,0xab6,[]);capture()
        assert bytes(cpu.mem_read(0xd7002,2))==struct.pack('<H',original_link)
    else:blocked+=1
result=dict(cases=4096,opened=opened,blocked=blocked,titleIds=title_ids,resultsSha256=digest.hexdigest(),limitations=['Original entry/close and return-direction helper execute. Stock construction/restock, title allocation and message/post/lock boundaries are logged stubs; stock internals have their separate oracle.','Hash covers all eight descriptors, active/saved-link fields, queued action, object bytes and ordered call requests after entry and successful close. No inventory UI or purchases execute.'])
out=root/'CastleOfTheWinds/evidence/ghidra/shop-entry-oracle-episode-1.json';out.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
