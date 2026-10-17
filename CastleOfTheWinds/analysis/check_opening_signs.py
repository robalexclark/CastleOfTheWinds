"""Original opening walk with persistent-message tiles enabled; all other events excluded."""
import contextlib, io, runpy, struct, hashlib, json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):
    env=runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key:value for key,value in env.items() if not key.startswith('__')})
# Keep native execution while replacing the initializer's bounded host callback.
cpu.hook_del(hook_handle)
messages=[]
def sign_hook(cpu,address,size,user):
    if address==segments[9]['address']+0xca:
        sp=cpu.reg_read(UC_X86_REG_SP); flags,pointer=struct.unpack('<HH',cpu.mem_read(0xd0000+sp+4,4))
        text=bytes(cpu.mem_read(0xd0000+pointer,256)).split(b'\0')[0];messages.append(text);ret(4);return
    if stubs.get(address)==(3,124):ret(2,1);return
    hook(cpu,address,size,user)
cpu.hook_add(UC_HOOK_CODE,sign_hook)
cpu.mem_write(0xd4eb6,b'\x01');cpu.mem_write(0xd0098,b'\0\0')
seed=0x12345678;digest=hashlib.sha256();steps=filtered=0
while steps<4096:
    seed=(1664525*seed+1013904223)&0xffffffff;action=1+(seed>>8)%8
    y,x=bytes(cpu.mem_read(0xd4d1c,2));dx=1 if action in (2,3,4) else -1 if action in (6,7,8) else 0;dy=-1 if action in (1,2,8) else 1 if action in (4,5,6) else 0
    tx=min(max(x+dx,0),width-1);ty=min(max(y+dy,0),height-1);tile,flags,index=bytes(cpu.mem_read(0xd0ce2+(ty*64+tx)*3,3))
    if index:
        handle=struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0];pointer,size=heap[handle];record=bytes(cpu.mem_read(0xd0000+pointer,size))
        assert struct.unpack_from('<H',record)[0]==0
    if flags&1 and (not index or record[5]>>2!=8 or segments[20]['data'][0x10f+tile*4]==11):filtered+=1;continue
    messages.clear();call(9,0,[action])
    digest.update(cpu.mem_read(0xd4d1c,4)+cpu.mem_read(0xd3cfa,4)+cpu.mem_read(0xd4c52,7)+cpu.mem_read(0xd4cfc,8)+cpu.mem_read(0xd0ce2,height*64*3))
    digest.update(struct.pack('<H',len(messages)))
    for message in messages:digest.update(struct.pack('<H',len(message))+message)
    steps+=1
# Force each actual persistent sign twice, verifying repeated display and unchanged map/object data.
signs=[]
for y in range(height):
 for x in range(width):
    offset=0xd0ce2+(y*64+x)*3;tile,flags,index=bytes(cpu.mem_read(offset,3))
    if not index:continue
    handle=struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0];pointer,size=heap[handle]
    if cpu.mem_read(0xd0000+pointer+5,1)[0]>>2!=8:continue
    cpu.mem_write(0xd4d1c,bytes((y,x)));before=bytes(cpu.mem_read(offset,3))+bytes(cpu.mem_read(0xd0000+pointer,size));messages.clear()
    call(18,0xb70,[]);call(18,0xb70,[])
    assert before==bytes(cpu.mem_read(offset,3))+bytes(cpu.mem_read(0xd0000+pointer,size)) and len(messages)==2 and messages[0]==messages[1]
    signs.append(dict(x=x,y=y,index=index,textHex=messages[0].hex(),text=messages[0].decode('cp1252')))
assert len(signs)==2
result=dict(steps=steps,filteredTileEvents=filtered,resultsSha256=digest.hexdigest(),signs=signs,limitations=['Original string lookup/copy and tile dispatcher execute. Message display and UpdateWindow are host shims. Other event types remain excluded.','Digest adds uint16 message count and uint16 byte length plus original bytes after each existing walk state.'])
out=root/'CastleOfTheWinds/evidence/ghidra/opening-signs-oracle-episode-1.json';out.write_text(json.dumps(result,indent=2)+'\n');print(json.dumps(result,indent=2))
