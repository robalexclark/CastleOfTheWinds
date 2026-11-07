"""Native first-merchant movement, credit, entry, three purchases, close and queued return."""
import contextlib,io,runpy,struct,hashlib,json,sys
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
cpu.hook_del(hook_handle);posts=[];blocked='--blocked' in sys.argv;shop4='--shop4' in sys.argv;sale='--sell' in sys.argv or shop4;equipment='--equip' in sys.argv;amulet='--amulet' in sys.argv;assert sum((blocked,equipment,amulet))<=1 and not(blocked and sale)
def session_hook(cpu,address,size,user):
    if address==segments[4]['address']+0x1c96:ret(0);return
    if address==segments[9]['address']+0xca:ret(4);return
    if stubs.get(address)==(3,124):ret(2,1);return
    if stubs.get(address)==(3,110):
        sp=cpu.reg_read(UC_X86_REG_SP);posts.append(struct.unpack('<5H',cpu.mem_read(0xd0000+sp+4,10)));ret(10,1);return
    hook(cpu,address,size,user)
cpu.hook_add(UC_HOOK_CODE,session_hook);call(12,0x18f6,[0,1500,0]);cpu.mem_write(0xd4eb6,b'\x01');cpu.mem_write(0xd0098,b'\0\0')
for step,action in enumerate((6,7,7)):
    if shop4 and step==2:
        index=cpu.mem_read(0xd0ce2+(18*64+10)*3+2,1)[0];handle=struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0];pointer,_=hook.__globals__['heap'][handle]
        old=cpu.mem_read(0xd0000+pointer+5,1)[0];assert old>>2==3
        cpu.mem_write(0xd0000+pointer+5,bytes((old&3|60,)))
    call(9,0,[action])
assert bytes(cpu.mem_read(0xd4d1c,2))==bytes((18,10)) and posts
# Handle the posted inventory request after the movement/scheduler returns.
cpu.mem_write(0xd4eb6,b'\x02');native=hook.__globals__
def record(handle):
    pointer,size=native['heap'][handle];return bytes(cpu.mem_read(0xd0000+pointer,size))
def slot(handle,index):return struct.unpack_from('<H',record(handle),43+index*5)[0]
shop=4 if shop4 else 0;descriptor=0x522+shop*14
if shop4:call(12,0x18f6,[0,1500,0])
player=struct.unpack('<H',cpu.mem_read(0xd4dea,2))[0];bag=slot(player,13);stock=struct.unpack('<H',cpu.mem_read(0xd0000+descriptor+12,2))[0];trades=[]
if blocked:
    pointer,_=native['heap'][bag];cpu.mem_write(0xd0000+pointer+20,bytes(4))
for _ in range(1 if blocked or shop4 else 3):
    item=slot(stock,0);value=struct.unpack_from('<I',record(item),2)[0];call(18,0x1a74,[value&65535,value>>16]);price=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16)
    call(14,0x6d4,[65535,stock,item]);call(14,0x162,[1,65535,bag,item]);accepted=cpu.reg_read(UC_X86_REG_AX)!=0
    assert accepted!=blocked
    if not accepted:call(14,0x162,[0,65535,stock,item]);assert cpu.reg_read(UC_X86_REG_AX)!=0
    elif price:call(12,0x176a,[price&65535,price>>16])
    # Knowledge mode2 has no effect for these equipment kinds; execute it anyway.
    pointer,_=native['heap'][item]
    if accepted:call(14,0x1956,[2,pointer])
    call(12,0x10b8,[100,0]);elapsed=cpu.reg_read(UC_X86_REG_AX);call(12,0xbb0,[0,elapsed]);trades.append(dict(handle=item,price=price))
sales=[]
if sale:
    item=slot(bag,0);pointer,_=native['heap'][item];item_record=record(item);call(18,0xb2e,[item_record[1],item_record[0]]);acceptance=cpu.reg_read(UC_X86_REG_AX)&255;assert acceptance!=0
    call(15,0x2a9c,[pointer]);price=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16)
    call(14,0x6d4,[65535,bag,item]);call(14,0x162,[1,65535,stock,item]);assert cpu.reg_read(UC_X86_REG_AX)!=0
    if price:call(12,0x19e0,[price&65535,price>>16])
    call(12,0x10b8,[100,0]);elapsed=cpu.reg_read(UC_X86_REG_AX);call(12,0xbb0,[0,elapsed]);sales.append(dict(handle=item,price=price,acceptanceWeight=acceptance))
gear_states=[]
if equipment:
    armor=slot(bag,0)
    for active,which,item in ((True,0,armor),(False,2,slot(player,2)),(True,2,slot(player,2)),(False,0,armor)):
        if active:
            call(14,0x6d4,[65535,bag,item]);call(14,0x162,[1,which,player,item]);assert cpu.reg_read(UC_X86_REG_AX)!=0;call(14,0x134c,[which,item])
        else:
            call(14,0x6d4,[which,player,item]);call(14,0x162,[1,65535,bag,item]);assert cpu.reg_read(UC_X86_REG_AX)!=0;call(14,0x1422,[which,item])
        call(12,0x10b8,[100,0]);elapsed=cpu.reg_read(UC_X86_REG_AX);call(12,0xbb0,[0,elapsed])
        gear_states.append(dict(attack=list(struct.unpack('<3H',cpu.mem_read(0xd0090,6))),defense=struct.unpack('<H',cpu.mem_read(0xd4d0e,2))[0],clock=struct.unpack('<I',cpu.mem_read(0xd3cfa,4))[0]))
amulet_states=[]
if amulet:
    # Exercise the original explicit kind5/subtype1 factory, then normal item-store transfer and effect dispatch.
    call(14,0x07c2,[64,1,5,3]);item=cpu.reg_read(UC_X86_REG_AX);pointer,size=native['heap'][item];assert size==22
    factory_record=record(item);assert factory_record[0:2]==bytes((5,1)) and struct.unpack_from('<H',factory_record,12)[0]&0x3ff==57
    call(14,0x162,[1,65535,bag,item]);assert cpu.reg_read(UC_X86_REG_AX)!=0
    assert slot(player,10)==0
    call(14,0x6d4,[65535,bag,item]);call(14,0x162,[1,10,player,item]);assert cpu.reg_read(UC_X86_REG_AX)!=0
    call(14,0x134c,[10,item]);amulet_states.append(dict(stage='equipped',item=factory_record.hex(),weight=struct.unpack('<I',cpu.mem_read(0xd0000+native['heap'][player][0]+12,4))[0]))
    call(14,0x6d4,[10,player,item]);call(14,0x162,[1,65535,bag,item]);assert cpu.reg_read(UC_X86_REG_AX)!=0
    call(14,0x1422,[10,item]);bag_slots=(len(record(bag))-43)//5;amulet_states.append(dict(stage='unequipped',weight=struct.unpack('<I',cpu.mem_read(0xd0000+native['heap'][player][0]+12,4))[0],bagContains=any(slot(bag,index)==item for index in range(bag_slots))))
    assert amulet_states[0]['weight']-amulet_states[1]['weight']==20000 and amulet_states[1]['bagContains']
call(18,0xab6,[]);cpu.mem_write(0xd4eb6,b'\x01');action=struct.unpack('<H',cpu.mem_read(0xd032c,2))[0];cpu.mem_write(0xd032c,b'\0\0');call(9,0,[action])
digest=hashlib.sha256()
for handle in sorted(native['heap']):
    if handle<0x6010 or handle>=0x602a:
        raw=record(handle);digest.update(struct.pack('<HH',handle,len(raw))+raw)
for offset,size in ((0x4d1c,4),(0x3cfa,4),(0x4c52,7),(0x4d18,2),(0x4c62,4),(0x4eb2,4),(0x522,112),(0x5ae,4),(0x32c,2)):
    digest.update(cpu.mem_read(0xd0000+offset,size))
map_index=cpu.mem_read(0xd0ce4+(18*64+10)*3,1)[0];map_handle=struct.unpack('<H',cpu.mem_read(0xd4960+map_index*2,2))[0];digest.update(record(map_handle))
if equipment:digest.update(cpu.mem_read(0xd0090,6)+cpu.mem_read(0xd4d0e,2))
if amulet:digest.update(record(item)+record(player)+record(bag))
result=dict(shop=shop,memoryOnlyEventPatch='shop-zero map object type3 to native event15 before its third movement dispatch' if shop4 else None,gearStates=gear_states,sales=sales,blockedInsertion=blocked,sourceSha256=hashlib.sha256(source).hexdigest(),resultsSha256=digest.hexdigest(),trades=trades,posts=posts,returnAction=action,positions=list(cpu.mem_read(0xd4d1c,4)),clock=struct.unpack('<I',cpu.mem_read(0xd3cfa,4))[0],limitations=[('Actual initialization/credit, movement, native event15 dispatch through1088:0618/0704, shop4 title/stock, one purchase/payment/time update, close and queued return execute.' if shop4 else 'Actual initialization/credit, three movement dispatches, merchant tile event and entry/title/stock factories, one rejected bag insertion plus stock restoration and elapsed time, close and queued return execute. Bag weight capacity is set to zero before the attempt; wallet and bank are preserved.' if blocked else 'Actual initialization/credit, three movement dispatches, merchant tile event and entry/title/stock factories, three purchase boundary sequences/currency/knowledge/time scheduler calls, original close and queued return dispatch execute.') + ' Successful logical heap and bounded UI/status/post/message shims.','Purchase driver bypasses drag/drop coordinate selection and confirmation, using observed transaction call order. Startup RNG remains shipped initial zero. Comparison covers complete heap item/title/container bytes plus position, clocks, load, bank, RNG, descriptors, saved link/queued action and restored merchant object.'])
if sale:result['limitations'].append('Additionally executes an actual known-equipment sale boundary sequence, native credit decomposition/admission/totals and sale scheduling before close.')
if equipment:result['limitations'].append('Additionally executes four actual bag/player equipment transfers, original immediate activation/deactivation, transaction time and final attack/defense fields.')
if amulet:
    result['limitations'].append('Additionally runs the original kind5/subtype1 factory in the live Episode I session heap, inserts its record into the player bag, transfers to slot10, executes native 1068:134c/1422 effect dispatch and transfers it back.')
    result['amuletStates']=amulet_states
out=root/('CastleOfTheWinds/evidence/ghidra/shop4-session-sale-oracle-episode-1.json' if shop4 and sale else 'CastleOfTheWinds/evidence/ghidra/shop4-session-oracle-episode-1.json' if shop4 else 'CastleOfTheWinds/evidence/ghidra/merchant-session-amulet-oracle-episode-1.json' if amulet else 'CastleOfTheWinds/evidence/ghidra/merchant-session-equipment-oracle-episode-1.json' if equipment else 'CastleOfTheWinds/evidence/ghidra/merchant-session-sale-oracle-episode-1.json' if sale else 'CastleOfTheWinds/evidence/ghidra/merchant-session-failed-oracle-episode-1.json' if blocked else 'CastleOfTheWinds/evidence/ghidra/merchant-session-oracle-episode-1.json');out.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
