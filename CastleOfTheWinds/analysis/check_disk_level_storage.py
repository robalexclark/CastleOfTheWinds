"""Execute native disk-cache writer/reader around the verified town storage fixture."""
import contextlib, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import *

here=Path(__file__).resolve().parent
repo=here.parent
workspace=repo.parent
with contextlib.redirect_stdout(io.StringIO()):
    env=runpy.run_path(str(here/'check_item_store.py'))
cpu=env['cpu']; segments=env['segments']; stubs=env['stubs']; call=env['call']; ret=env['ret']
native=env['native']; data_base=0xd0000
opening_hook=env['store_hook'].__globals__['hook']
disk_payload=bytearray(); read_offset=0; file_was_read=False
write_calls=[]; read_calls=[]; temp_calls=[]; open_calls=[]
virtual_path='COW0001.TMP'; file_handle=3; restoring=False; restore_handle=0x6100

code_segment=next(s for s in segments if s['data'][0x2ea:0x2f0]==bytes.fromhex('8cd89045558b'))
file_api=code_segment['address']
assert code_segment['data'][0x42e:0x434]==bytes.fromhex('45558bec1e83')

def cstring(segment, offset):
    address=(segment<<4)+offset; raw=bytearray()
    while len(raw)<260:
        value=cpu.mem_read(address+len(raw),1)[0]
        if value==0: return raw.decode('ascii')
        raw.append(value)
    raise AssertionError('unterminated Win16 path')

def record(handle):
    pointer,length=native['heap'][handle]
    return bytes(cpu.mem_read(data_base+pointer,length))

def word(address):
    return struct.unpack('<H',cpu.mem_read(data_base+address,2))[0]

def disk_hook(cpu,address,size,user):
    global read_offset, file_was_read, restore_handle
    if address==file_api+0x042e:
        ret(0,0x0600); return
    if address==file_api+0x02ea:
        sp=cpu.reg_read(UC_X86_REG_SP); pointer,unit,count,stream=struct.unpack('<4H',cpu.mem_read(data_base+sp+4,8))
        length=unit*count; disk_payload.extend(cpu.mem_read(data_base+pointer,length))
        write_calls.append((unit,count,length)); ret(0,count); return
    if address==file_api+0x01fa:
        sp=cpu.reg_read(UC_X86_REG_SP); pointer,unit,count,stream=struct.unpack('<4H',cpu.mem_read(data_base+sp+4,8))
        length=unit*count; chunk=bytes(disk_payload[read_offset:read_offset+length])
        assert len(chunk)==length, ('short virtual-file read',read_offset,length,len(disk_payload))
        cpu.mem_write(data_base+pointer,chunk); read_offset+=length; file_was_read=True
        read_calls.append((unit,count,length)); ret(0,count); return
    if address in (file_api+0x00bc,file_api+0x09dc):
        ret(0); return
    if address in stubs and stubs[address]==(1,97):
        sp=cpu.reg_read(UC_X86_REG_SP); args=struct.unpack('<6H',cpu.mem_read(data_base+sp+4,12))
        out_offset,out_segment,unique,prefix_offset,prefix_segment,instance=args
        token=unique or 0x1234
        cpu.mem_write((out_segment<<4)+out_offset,virtual_path.encode('ascii')+b'\0')
        temp_calls.append((unique,token,cstring(prefix_segment,prefix_offset)))
        ret(12,token); return
    if address in stubs and stubs[address]==(1,74):
        sp=cpu.reg_read(UC_X86_REG_SP); style,buffer_offset,buffer_segment,path_offset,path_segment=struct.unpack('<5H',cpu.mem_read(data_base+sp+4,10))
        open_calls.append((style,cstring(path_segment,path_offset)))
        if style & 0x1000: disk_payload.clear(); read_offset=0
        ret(10,file_handle); return
    if restoring and address in stubs and stubs[address]==(1,5):
        sp=cpu.reg_read(UC_X86_REG_SP); length,flags=struct.unpack('<2H',cpu.mem_read(data_base+sp+4,4))
        assert flags==0x42 and length<=512
        used={pointer for pointer,_ in native['heap'].values()}
        pointer=next((candidate for candidate in range(0x7000,0xdc00,512) if candidate not in used),None)
        assert pointer is not None
        handle=restore_handle; restore_handle+=2; native['heap'][handle]=(pointer,length)
        cpu.mem_write(data_base+handle,struct.pack('<H',pointer)); cpu.mem_write(data_base+pointer,bytes(length)); ret(4,handle); return
    if address in stubs and stubs[address] not in ((1,5),(1,6),(1,8),(1,9)):
        sp=cpu.reg_read(UC_X86_REG_SP); ss=cpu.reg_read(UC_X86_REG_SS); return_ip,return_cs=struct.unpack('<2H',cpu.mem_read((ss<<4)+sp,4))
        raise AssertionError(('unhandled imported call',stubs[address],hex(return_cs),hex(return_ip),'at',hex(cpu.reg_read(UC_X86_REG_CS)),hex(cpu.reg_read(UC_X86_REG_IP)),'SS:SP',hex(ss),hex(sp)))
    opening_hook(cpu,address,size,user)

env['store_hook'].__globals__['hook']=disk_hook
stock_handle=env['stock_handle']; cpu.mem_write(data_base+0x052e,struct.pack('<H',stock_handle))
call(18,0x1910,[])
cpu.mem_write(data_base+0x3cfa,struct.pack('<I',12345678))
saved_map=bytes(cpu.mem_read(data_base+0xce2,0x3000))
saved_local=bytes(cpu.mem_read(data_base+0x4de0,10))
saved_objects={index:record(word(0x4960+index*2)) for index in range(1,256) if word(0x4960+index*2)}
assert all(len(raw)==8 and word(0x4960+index*2)!=0 for index,raw in saved_objects.items())
call(23,0x24c2,[])
assert cpu.reg_read(UC_X86_REG_AX)==1
written=bytes(disk_payload)
memory_payload=(workspace/'CastleOfTheWinds/evidence/ghidra/level-storage-oracle-episode-1.bin').read_bytes()
assert written==memory_payload, ('disk/memory payload differs',len(written),len(memory_payload),[(i,memory_payload[i],written[i]) for i in range(min(len(written),len(memory_payload))) if written[i]!=memory_payload[i]][:20])

# Release the map-owned records as the loader does, retaining only player inventory.
kept=set()
def keep(handle):
    if handle in kept: return
    kept.add(handle); raw=record(handle)
    if raw[9]&128:
        count=struct.unpack_from('<H',raw,36)[0]
        for index in range(count):
            child=struct.unpack_from('<H',raw,43+index*5)[0]
            if child: keep(child)
player=struct.unpack('<H',cpu.mem_read(data_base+0x4dea,2))[0]
keep(player)
for handle in list(native['heap']):
    if handle not in kept: del native['heap'][handle]
cpu.mem_write(data_base+0xce2,bytes(0x3000)); cpu.mem_write(data_base+0x4960,bytes(512)); cpu.mem_write(data_base+0x4de0,bytes(10))
read_offset=0; restoring=True
call(23,0x2776,[])
loaded_clock=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16)
assert file_was_read and read_offset==len(written), ('reader did not consume file',read_offset,len(written))
assert loaded_clock==12345678, hex(loaded_clock)
assert bytes(cpu.mem_read(data_base+0xce2,0x3000))==saved_map
assert bytes(cpu.mem_read(data_base+0x4de0,10))==saved_local
assert struct.unpack('<H',cpu.mem_read(data_base+0x4960,2))[0]==0
loaded_objects={index:record(word(0x4960+index*2)) for index in range(1,256) if word(0x4960+index*2)}
assert loaded_objects.keys()==saved_objects.keys()
for index,raw in saved_objects.items():
    restored=loaded_objects[index]
    assert restored[:2]==raw[:2] and restored[4:]==raw[4:]
    contents=struct.unpack_from('<H',restored,2)[0]
    assert word(0x4960+index*2) in native['heap']
    assert bool(contents)==bool(struct.unpack_from('<H',raw,2)[0])
    if contents: assert contents in native['heap']
restored_records=sorted(handle for handle in native['heap'] if handle>=0x6100)
assert len(restored_records)==37, len(restored_records)
restored_hash=hashlib.sha256()
for handle in restored_records:
    pointer,length=native['heap'][handle]
    restored_hash.update(struct.pack('<HH',handle,length)); restored_hash.update(cpu.mem_read(data_base+pointer,length))
restored_hash.update(cpu.mem_read(data_base+0xce2,0x3000)+cpu.mem_read(data_base+0x4960,512)+cpu.mem_read(data_base+0x4de0,10))
restored_hash.update(struct.pack('<I',loaded_clock))
restored_sha256=restored_hash.hexdigest()
memory_result=json.loads((workspace/'CastleOfTheWinds/evidence/ghidra/level-storage-oracle-episode-1.json').read_text())
assert restored_sha256==memory_result['restoredSha256'], (restored_sha256,memory_result['restoredSha256'])

result={
    'sourceSha256':hashlib.sha256((workspace/'castwind/castle1/CASTLE1.EXE').read_bytes()).hexdigest(),
    'bytes':len(written),'sha256':hashlib.sha256(written).hexdigest(),
    'samePayloadAsMemoryCache':written==memory_payload,
    'writerCallCount':len(write_calls),'writerBytes':sum(call[2] for call in write_calls),
    'readerCallCount':len(read_calls),'readerBytesConsumed':read_offset,
    'tempNameInputs':temp_calls,'openCalls':open_calls,'loadedClock':loaded_clock,
    'loadedMapSha256':hashlib.sha256(cpu.mem_read(data_base+0xce2,0x3000)).hexdigest(),
    'savedObjects':len(saved_objects),'restoredObjects':len(loaded_objects),'restoredRecords':len(restored_records),
    'restoredStateSha256':restored_sha256,
    'limitations':['Original 10b0:24c2 writer and 10b0:2776 reader execute; Kernel GetTempFileName/OpenFile and 1010 file-stream read/write/close use deterministic in-memory shims.',
                   'The fixture is the existing town state with an empty level-effect queue. It does not claim Windows filename generation, filesystem failure behavior, active effect queue storage, or host restart persistence.']
}
evidence=workspace/'CastleOfTheWinds/evidence/ghidra'
(evidence/'disk-level-storage-oracle-episode-1.bin').write_bytes(written)
(evidence/'disk-level-storage-oracle-episode-1.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
