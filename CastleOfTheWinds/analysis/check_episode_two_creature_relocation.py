"""Capture native C2 1078:3abe actor-only moves onto empty cells."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT=Path(__file__).resolve().parents[2]
EVIDENCE=ROOT/"CastleOfTheWinds/evidence/ghidra"
OUTPUT=EVIDENCE/"episode-2-creature-relocation-oracle.json.gz"
SOURCE_HASH="a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
with contextlib.redirect_stdout(io.StringIO()): n=runpy.run_path(str(ROOT/"CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
assert hashlib.sha256(n["source"]).hexdigest()==SOURCE_HASH
cpu,base=n["cpu"],n["DATA_BASE"]
initial_data=n["level_two_data"]
initial_heap=n["level_two_heap"].copy()
allocations=n["level_two_allocations"]
actor_alloc=next(a for a in allocations if a["length"]>=24 and bytes.fromhex(a["hex"])[1]==19)
actor_handle=actor_alloc["handle"]
actor_pointer=initial_heap[actor_handle][0]
actor_before=bytes.fromhex(actor_alloc["hex"])
origin=[actor_before[23],actor_before[22]]
object_index=initial_data[0xcf2+(origin[1]*64+origin[0])*3+2]
object_handle=struct.unpack_from("<H",initial_data,0x4a66+object_index*2)[0]
object_before=bytes.fromhex(next(a["hex"] for a in allocations if a["handle"]==object_handle))

cases=[]
for name,(x,y) in (("diagonal-pursuit",(2,14)),("vertical-fallback",(1,14)),("horizontal-fallback",(2,13))):
    cpu.mem_write(base,initial_data); heap=n["heap"]; heap.clear();heap.update(initial_heap)
    for a in allocations:
        ptr,_=heap[a["handle"]];cpu.mem_write(base+ptr,bytes.fromhex(a["hex"]))
    n["next_handle"],n["next_pointer"]=n["level_two_next_handle"],n["level_two_next_pointer"]
    d=0xcf2+(y*64+x)*3
    cpu.mem_write(base+d,bytes([1,2,0]))
    stack=0xe000; code=n["segments"][15]["address"]
    cpu.mem_write(base+stack,struct.pack("<HHHHH",n["WORLD_STOP"],n["world_selector"],x,y,actor_pointer))
    for reg,val in ((UC_X86_REG_CS,code>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_BP,0xe800),(UC_X86_REG_SP,stack)):
        cpu.reg_write(reg,val)
    cpu.emu_start(code+0x3abe,0,count=2_000_000)
    assert cpu.reg_read(UC_X86_REG_CS)==n["world_selector"] and cpu.reg_read(UC_X86_REG_IP)==n["WORLD_STOP"]
    after=bytes(cpu.mem_read(base,0x10000))
    actor_after=bytes(cpu.mem_read(base+actor_pointer,len(actor_before)))
    obj_after=bytes(cpu.mem_read(base+initial_heap[object_handle][0],len(object_before)))
    origin_cell=0xcf2+(origin[1]*64+origin[0])*3
    cases.append(dict(name=name,origin=origin,destination=[x,y],objectIndex=object_index,
        actorHandle=actor_handle,objectHandle=object_handle,actorBefore=actor_before.hex(),actorAfter=actor_after.hex(),
        objectBefore=object_before.hex(),objectAfter=obj_after.hex(),originBefore=initial_data[origin_cell:origin_cell+3].hex(),
        originAfter=after[origin_cell:origin_cell+3].hex(),destinationBefore=bytes([1,2,0]).hex(),
        destinationAfter=after[d:d+3].hex(),objectHandleTable=after[0x4a66+object_index*2:0x4a68+object_index*2].hex(),
        heapCount=len(heap),nativeReturn=cpu.reg_read(UC_X86_REG_AX)))

code=n["segments"][15]["original"]
raw=code[0x3abe:0x3cda]
result=dict(sourceSha256=SOURCE_HASH,cases=cases,
    instructionSlices={"relocateCreature":dict(segmentIndex=15,offset=0x3abe,length=len(raw),sha256=hashlib.sha256(raw).hexdigest())},
    emulator="Unicorn directly executes original CASTLE2 1078:3abe on a real level-two actor/map-object record. Cases use empty destinations and no presentation hooks are interpreted as gameplay state.",
    limitations=["Covers the actor-only source-map-object path to empty non-door cells. Floor-list preservation, object-index allocation and closed-door behavior remain outside this fixture."])
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":")).encode(),mtime=0))
print(json.dumps(dict(cases=len(cases),destinations=[c["destination"] for c in cases],resultSha256=result["resultSha256"]),indent=2))
