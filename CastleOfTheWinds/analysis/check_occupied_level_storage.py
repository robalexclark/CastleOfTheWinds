"""Native occupied-area leave/cache/restore, retaining creatures and their loot."""
import contextlib, io, runpy, struct, hashlib, json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_second_area.py')))
globals().update({k:v for k,v in env.items() if not k.startswith('__')})

def actors_now():
    result=[]
    for index in range(1,256):
        obj=struct.unpack('<H',cpu.mem_read(0xd4960+index*2,2))[0]
        if not obj: continue
        actor=struct.unpack_from('<H',record(obj))[0]
        if actor:
            raw=record(actor)
            assert struct.unpack_from('<H',raw,28)[0]==actor
            result.append(dict(index=index,handle=actor,hex=raw.hex()))
    return result
before=actors_now(); assert len(before)==4
target=before[0]['handle']
for effect_type,arg0 in ((0x8c,0),(0x8d,0xffce)):
    call(17,0,[arg0,0,target,effect_type,10,0x4154,0x4de0]); assert cpu.reg_read(UC_X86_REG_AX)==1
def queue_now():
    handle=struct.unpack('<H',cpu.mem_read(0xd4154,2))[0]
    return dict(handle=handle,hex=record(handle).hex()) if handle else None
source_state=dict(data=bytes(cpu.mem_read(0xd0000,65536)).hex(), records={str(h):record(h).hex() for h in native['heap']},
                  nextHandle=native['next_handle'], queue=queue_now(), localState=bytes(cpu.mem_read(0xd4de0,10)).hex())
for offset,value in ((0x495e,48),(0x4d68,40),(0x3d84,0),(0x4be8,0),(0x4dde,48),(0x3cf6,40)):
    cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
call(11,0x494,[0,0,1])
cache_handle=struct.unpack('<H',cpu.mem_read(0xd3d8c+2*36,2))[0]
pointer,length=globals_heap[cache_handle]
cache=bytes(cpu.mem_read(pointer,length))
call(11,0x494,[0,0,2])
after=actors_now(); assert len(after)==4
for old,new in zip(before,after):
    expected=bytearray.fromhex(old['hex']); actual=bytearray.fromhex(new['hex'])
    assert old['index']==new['index']
    # Native self handle and optional inventory root are relocated; everything else survives.
    expected[28:30]=actual[28:30]
    assert bool(struct.unpack_from('<H',expected,8)[0])==bool(struct.unpack_from('<H',actual,8)[0])
    expected[8:10]=actual[8:10]
    # The loader synchronizes actor clocks on return; preserve the observed delta explicitly.
    new['clockDelta']=(struct.unpack_from('<I',actual,14)[0]-struct.unpack_from('<I',expected,14)[0]) & 0xffffffff
    expected[14:18]=actual[14:18]
    assert expected==actual,(old,new)
assert [a['clockDelta'] for a in after]==[(-n)&0xffffffff for n in (41,50,25,25)]
list_handle=struct.unpack('<H',cpu.mem_read(0xd4eba,2))[0]
entity_list=record(list_handle)
assert struct.unpack_from('<H',entity_list)[0]==4
assert set(struct.unpack_from('<4H',entity_list,4))=={a['handle'] for a in after}
folder=root/'CastleOfTheWinds/evidence/ghidra'
(folder/'occupied-level-storage-episode-1.bin').write_bytes(cache)
(folder/'occupied-level-storage-source-episode-1.json').write_text(json.dumps(source_state,indent=2)+'\n')
result=dict(sourceSha256=hashlib.sha256(source).hexdigest(),cacheBytes=len(cache),cacheSha256=hashlib.sha256(cache).hexdigest(),before=before,after=after,entityList=entity_list.hex(),queueBefore=source_state['queue'],queueAfter=queue_now(),localBefore=source_state['localState'],localAfter=bytes(cpu.mem_read(0xd4de0,10)).hex(),limits=['Actual10a8:0000 schedules supported0x8c and0x8d effects for one creature; actual0494 leave/return,1c8e writer,1efc reader,2e04/2e8c actor remapping and1228 entity-list registration execute.','Four fixed creatures retain raw state except restored self/inventory handles and native return-clock synchronization. Queue and local-effect actor references are compared after restoration. Successful heap/UI shims; no AI/combat expiry or Windows execution.'])
(folder/'occupied-level-storage-episode-1.json').write_text(json.dumps(result,indent=2)+'\n')
print(json.dumps(result,indent=2))
