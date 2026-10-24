"""Capture native 1078:3cda movement admission on the actual C2 level-two heap/map."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-creature-can-enter-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, base = n["cpu"], n["DATA_BASE"]
initial_data, initial_heap = n["level_two_data"], n["level_two_heap"].copy()
allocations = n["level_two_allocations"]
actor_handle = next(a["handle"] for a in allocations if a["length"] >= 24 and bytes.fromhex(a["hex"])[1] == 19)
actor_pointer = initial_heap[actor_handle][0]
initial_actor = bytes.fromhex(next(a["hex"] for a in allocations if a["handle"] == actor_handle))
actor_origin = [initial_actor[23], initial_actor[22]]

def cell(x,y): return 0xcf2 + (y * 64 + x) * 3
cases = [
    dict(name="ordinary-floor", x=20,y=20, tile=1, originTile=1, species=19, mode=0, objectIndex=0, player=[12,24]),
    dict(name="ordinary-wall", x=20,y=20, tile=0, originTile=1, species=19, mode=0, objectIndex=0, player=[12,24]),
    dict(name="closed-door-trait", x=20,y=20, tile=16, originTile=1, species=19, mode=0, objectIndex=0, player=[12,24]),
    dict(name="secret-door-trait", x=20,y=20, tile=25, originTile=1, species=1, mode=0, objectIndex=0, player=[12,24]),
    dict(name="secret-door-without-trait", x=20,y=20, tile=25, originTile=1, species=19, mode=0, objectIndex=0, player=[12,24]),
    dict(name="special-terrain-trait-mode0", x=20,y=20, tile=38, originTile=1, species=74, mode=0, objectIndex=0, player=[12,24]),
    dict(name="special-terrain-trait-mode2", x=20,y=20, tile=38, originTile=1, species=74, mode=2, objectIndex=0, player=[12,24]),
    dict(name="special-terrain-trait-origin-zero", x=20,y=20, tile=38, originTile=0, species=74, mode=2, objectIndex=0, player=[12,24]),
    dict(name="occupied-creature-record", x=20,y=20, tile=1, originTile=1, species=19, mode=0, objectIndex=42, player=[12,24]),
    dict(name="nonblocking-floor-object", x=20,y=20, tile=1, originTile=1, species=19, mode=0, objectIndex=34, player=[12,24]),
    dict(name="player-cell", x=20,y=20, tile=1, originTile=1, species=19, mode=0, objectIndex=0, player=[20,20]),
    dict(name="x-equals-width", x=25,y=20, tile=1, originTile=1, species=19, mode=0, objectIndex=0, player=[12,24]),
    dict(name="y-equals-height", x=20,y=25, tile=1, originTile=1, species=19, mode=0, objectIndex=0, player=[12,24]),
    dict(name="x-ffff", x=65535,y=20, tile=1, originTile=1, species=19, mode=0, objectIndex=0, player=[12,24]),
    dict(name="y-ffff", x=20,y=65535, tile=1, originTile=1, species=19, mode=0, objectIndex=0, player=[12,24]),
]
code_base = n["segments"][15]["address"]
for case in cases:
    cpu.mem_write(base, initial_data)
    heap = n["heap"]; heap.clear(); heap.update(initial_heap)
    for a in allocations:
        pointer, _ = heap[a["handle"]]
        cpu.mem_write(base + pointer, bytes.fromhex(a["hex"]))
    n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    cpu.mem_write(base + actor_pointer + 1, bytes([case["species"]]))
    cpu.mem_write(base + 0x4e23, bytes([case["player"][0]]))
    cpu.mem_write(base + 0x4e22, bytes([case["player"][1]]))
    cpu.mem_write(base + cell(*actor_origin), bytes([case["originTile"]]))
    if case["x"] < 64 and case["y"] < 64:
        cpu.mem_write(base + cell(case["x"],case["y"]), bytes([case["tile"], 0, case["objectIndex"]]))
    if case["objectIndex"]:
        handle = struct.unpack_from("<H", initial_data, 0x4a66 + case["objectIndex"] * 2)[0]
        object_record = next(bytes.fromhex(a["hex"]) for a in allocations if a["handle"] == handle)
        case["objectFirstWord"] = struct.unpack_from("<H", object_record)[0]
    else:
        case["objectFirstWord"] = None
    stack=0xe000
    args=[case["mode"],case["x"],case["y"],actor_pointer]
    cpu.mem_write(base+stack, struct.pack("<HHHHHH",n["WORLD_STOP"],n["world_selector"],*args))
    for reg,value in ((UC_X86_REG_CS,code_base>>4),(UC_X86_REG_DS,0xd000),(UC_X86_REG_SS,0xd000),(UC_X86_REG_BP,0xe800),(UC_X86_REG_SP,stack)):
        cpu.reg_write(reg,value)
    cpu.emu_start(code_base+0x3cda,0,count=1_000_000)
    assert cpu.reg_read(UC_X86_REG_CS)==n["world_selector"] and cpu.reg_read(UC_X86_REG_IP)==n["WORLD_STOP"]
    case["result"] = cpu.reg_read(UC_X86_REG_AX) != 0

raw = n["segments"][15]["original"][0x3cda:0x3e0a]
result=dict(sourceSha256=SOURCE_HASH,cases=cases,
            instructionSlices={"validateMove":dict(segmentIndex=15,offset=0x3cda,length=len(raw),sha256=hashlib.sha256(raw).hexdigest())},
            emulator="Unicorn directly calls original CASTLE2 1078:3cda on a real level-two heap/map, changing only the recorded probe inputs.",
            limitations=["Covers direct admission branches for these cells and actor traits; does not model movement or relocation side effects."])
result["resultSha256"]=hashlib.sha256(json.dumps(result,sort_keys=True,separators=(",",":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result,separators=(",",":")).encode(),mtime=0))
print(json.dumps(dict(cases=len(cases),results=[(c["name"],c["result"]) for c in cases],resultSha256=result["resultSha256"]),indent=2))
