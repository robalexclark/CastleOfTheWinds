"""Original initialized opening + starting money + stock creation and bounded bag purchases."""
import contextlib,io,runpy,struct,hashlib,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')), init_globals={'DEVELOPMENT_SETUP': globals().get('DEVELOPMENT_SETUP')})
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
# Currency refresh is a UI boundary; item admission, quantity, totals and load bodies execute.
cpu.hook_del(hook_handle)
def store_hook(cpu,address,size,user):
    if address==segments[4]['address']+0x1c96:ret(0);return
    hook(cpu,address,size,user)
cpu.hook_add(UC_HOOK_CODE,store_hook)
call(12,0x18f6,[0,1500,0])
# Seed is explicit replay input; startup clock seeding is outside this oracle.
cpu.mem_write(0xd4eb2,struct.pack('<I',0x12345678));call(18,0x7ee,[0]);stock_handle=cpu.reg_read(UC_X86_REG_AX)
native=hook.__globals__
def record(handle):
    pointer,size=native['heap'][handle];return bytes(cpu.mem_read(0xd0000+pointer,size))
def handle_at(container,index):return struct.unpack_from('<H',record(container),43+index*5)[0]
player=struct.unpack('<H',cpu.mem_read(0xd4dea,2))[0];bag=handle_at(player,13)
trades=[]
for _ in range((globals().get('DEVELOPMENT_SETUP') or {}).get('purchases',4)):
    item=handle_at(stock_handle,0);raw=record(item);value=struct.unpack_from('<I',raw,2)[0]
    cpu.mem_write(0xd05ae,struct.pack('<H',0));call(18,0x1a74,[value&65535,value>>16]);price=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16)
    call(12,0x16b6,[]);wallet=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16)
    if wallet<price:break
    call(14,0x6d4,[65535,stock_handle,item]);call(14,0x162,[1,65535,bag,item]);assert cpu.reg_read(UC_X86_REG_AX)!=0
    call(12,0x176a,[price&65535,price>>16]);trades.append(dict(handle=item,price=price))
records={str(handle):record(handle).hex() for handle in sorted(native['heap']) if handle<0x6010 or handle>=0x602a}
digest=hashlib.sha256()
for handle,raw in records.items():
    raw=bytes.fromhex(raw);digest.update(struct.pack('<HH',int(handle),len(raw))+raw)
digest.update(cpu.mem_read(0xd4d18,2)+cpu.mem_read(0xd4c62,4)+cpu.mem_read(0xd4eb2,4))
result=dict(resultsSha256=digest.hexdigest(),sourceSha256=hashlib.sha256(source).hexdigest(),stockHandle=stock_handle,trades=trades,load=struct.unpack('<H',cpu.mem_read(0xd4d18,2))[0],random=struct.unpack('<I',cpu.mem_read(0xd4eb2,4))[0],records=records,limitations=['Actual initial coin credit, shop-zero stock/item factory, source removal, checked bag append, currency debit, nested totals and load bodies execute. Logical successful heap and bounded UI/status shims.','This driver calls the verified transaction boundaries in observed order, bypassing drag/drop coordinates, confirmation dialogs and final scheduling. It does not establish full UI dispatcher equivalence. Explicit replay seed12345678.'])
if __name__ == '__main__':
 out=root/'CastleOfTheWinds/evidence/ghidra/item-store-oracle-episode-1.json';out.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps({k:v for k,v in result.items() if k!='records'},indent=2))
