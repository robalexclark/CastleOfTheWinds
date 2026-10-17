"""Native shop stock orchestration with logged item-builder/inventory/heap boundaries."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
cpu.hook_del(hook_handle);base=bytes(cpu.mem_read(0xd0000,65536));stock=[];events=[];created=inserted=0
shops=(0,1,4,5,6,7)
def event(*values):events.append(tuple(values)+(0,)*(8-len(values)))
def sync_stock():
    cpu.mem_write(0xd7000+36,struct.pack('<H',len(stock)))
    for i,handle in enumerate(stock):cpu.mem_write(0xd7000+43+i*5,struct.pack('<H',handle))
def stock_hook(cpu,address,size,user):
    global created,inserted
    sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
    if address==segments[13]['address']+0xa8:
        value=0 if alloc_fail else 0x6000;event(1,value);ret(0,value);return
    if address==segments[13]['address']+0x7c2:
        mode,subtype,kind,item_level=struct.unpack('<4H',cpu.mem_read(args,8));handle=0 if created==create_fail else 0x6100+created*2
        event(3,mode,subtype,kind,item_level,handle)
        if handle:
            pointer=0x8000+created*32;cpu.mem_write(0xd0000+handle,struct.pack('<H',pointer));cpu.mem_write(0xd0000+pointer,bytes(32));cpu.mem_write(0xd0000+pointer+9,bytes(((handle>>1)&254,)))
        created+=1;ret(8,handle);return
    if address==segments[13]['address']+0x162:
        zero,index,container,item=struct.unpack('<4H',cpu.mem_read(args,8));assert (zero,index,container)==(0,65535,0x6000)
        pointer=struct.unpack('<H',cpu.mem_read(0xd0000+item,2))[0];flags=cpu.mem_read(0xd0000+pointer+9,1)[0];accepted=inserted!=append_fail;inserted+=1
        event(4,container,item,flags,int(accepted))
        if accepted:stock.append(item);sync_stock()
        ret(8,int(accepted));return
    if address==segments[13]['address']+0x6d4:
        index,container,item=struct.unpack('<3H',cpu.mem_read(args,6));assert (index,container)==(65535,0x6000)
        assert item in stock,(test,shop,elapsed,item,stock,events,hex(cpu.reg_read(UC_X86_REG_DS)))
        stock.remove(item);sync_stock();ret(6,1);return
    if address==segments[13]['address']+0x66:
        item=struct.unpack('<H',cpu.mem_read(args,2))[0];event(6,item);ret(2);return
    if address==segments[11]['address']+0x314:
        return # Execute the original RNG; final state and dependent requests are compared.
    if stubs.get(address) in ((1,8),(1,9)):
        handle=struct.unpack('<H',cpu.mem_read(args,2))[0];assert handle==0x6000;ret(2,0x7000 if stubs[address][1]==8 else 0);return
    hook(cpu,address,size,user)
cpu.hook_add(UC_HOOK_CODE,stock_hook)
results={}
for restock in (False,True):
    seed=0x12345678;digest=hashlib.sha256();failures=0;negative=0
    def rand():
        global seed
        seed=(1664525*seed+1013904223)&0xffffffff;return seed
    for test in range(4096):
        shop=shops[rand()%6];level=rand()%26;stamp=rand();random_delta=rand();elapsed=(0,53999,54000,810000,1769472000,0xffffffff,random_delta)[test%7]
        random=rand();count=rand()%40;create_fail=rand()%40;append_fail=rand()%40
        if test%3==0:create_fail=65535
        if test%4==0:append_fail=65535
        if restock and ((elapsed//54000)&0xffff)>=32768:count=max(count,15)
        alloc_fail=test%17==0;events.clear();created=inserted=0;stock[:]=[0x6200+i*2 for i in range(count)] if restock else []
        cpu.mem_write(0xd0000,base);cpu.mem_write(0xd4eb2,struct.pack('<I',random));cpu.mem_write(0xd0096,struct.pack('<H',level));sync_stock()
        if restock:
            cpu.mem_write(0xd3cfa,struct.pack('<I',(stamp+elapsed)&0xffffffff));cpu.mem_write(0xd0000+0x524+shop*14,struct.pack('<I',stamp));cpu.mem_write(0xd0000+0x52e+shop*14,struct.pack('<H',0x6000));call(18,0x90e,[shop]);returned=0
            assert struct.unpack('<I',cpu.mem_read(0xd0000+0x524+shop*14,4))[0]==stamp
            if ((elapsed//54000)&0xffff)>=32768:negative+=1
        else:
            call(18,0x7ee,[shop]);returned=cpu.reg_read(UC_X86_REG_AX)
        final_random=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0]
        digest.update(struct.pack('<IHH',final_random,returned,len(stock)))
        for handle in stock:digest.update(struct.pack('<H',handle))
        digest.update(struct.pack('<H',len(events)))
        for row in events:digest.update(struct.pack('<8H',*row))
        if any(e[0]==3 and e[5]==0 or e[0]==4 and e[4]==0 or e[0]==1 and e[1]==0 for e in events):failures+=1
    results['restock' if restock else 'create']=dict(cases=4096,resultsSha256=digest.hexdigest(),failures=failures,negativeLowWordQuotients=negative)
results['limitations']=['Original shop loops, RNG and division execute. Container allocation, item generation, identification observation at append, inventory append/removal/free and local lock/unlock use bounded logical shims. No actual merchant interface, item-generation internals or purchases are established.','Clock subtraction wraps uint32; unsigned quotient is truncated to signed AX before clamping; native routine does not update visit timestamp.', 'Negative-quotient fixtures use at least 15 starting items to avoid native signed removal-count overflow/out-of-bounds iteration. The managed implementation rejects that unsafe state before mutation; it is not claimed equivalent there.']
out=root/'CastleOfTheWinds/evidence/ghidra/shop-stock-oracle-episode-1.json';out.write_text(json.dumps(results,indent=2)+'\n');print(json.dumps(results,indent=2))
