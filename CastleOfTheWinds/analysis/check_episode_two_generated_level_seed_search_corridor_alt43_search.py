"""Capture native Search from the alt43 level-five route frontier."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level-seed-search-corridor-alt43-frontier-20261029-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-search-corridor-alt43-search-20261029-oracle.json.gz"
PARENT_HASH = "ee273d77872ad2f55582b6a43abd6ddf74ffd5ba013867b04630dfdd321bee57"
protected = [EVIDENCE / name for name in (
    "episode-2-generated-level-transition-oracle.json.gz",
    "episode-2-generated-teleport-scroll-oracle.json.gz")]
saved = {path: path.read_bytes() for path in protected if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for path, raw in saved.items(): path.write_bytes(raw)
assert hashlib.sha256(PARENT.read_bytes()).hexdigest() == PARENT_HASH
parent = json.loads(gzip.decompress(PARENT.read_bytes()))
assert parent["resultSha256"] == "61b946efd1a5d450c3abdb2eb8291399c85fb567e0ae3d02851c384a126ec6c0"
source = next(branch for branch in parent["branches"] if branch["action"] == 5)
native = harness["native"]
cpu, base, runtime = native["cpu"], native["DATA_BASE"], native["hook"].__globals__
data = bytes.fromhex(source["dataSegment"])
cpu.mem_write(base, bytes(0x10000)); cpu.mem_write(base, data)
heap = runtime["heap"]; heap.clear()
for item in source["allocations"]:
    handle, raw = item["handle"], bytes.fromhex(item["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    assert pointer and len(raw) == item["length"]
    heap[handle] = pointer, len(raw)
    cpu.mem_write(base + pointer, raw)
runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
runtime["user_calls"].clear(); runtime["status_calls"].clear()
segments = runtime["segments"]
dispatcher = next(segment for segment in segments
    if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
assert struct.unpack_from("<H", data, 0x0096)[0] == 5
sp = 0xAFFA
cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
    cpu.reg_write(register, value)
cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) == (0xD000, 0xFFF0, 0xB000)
after = bytes(cpu.mem_read(base, 0x10000))
allocations = [dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for handle, (pointer, length) in sorted(heap.items())]
result = dict(sourceSha256=parent["sourceSha256"], parentFixtureSha256=PARENT_HASH,
    parentResultSha256=parent["resultSha256"], input=dict(dataSegment=data.hex(), allocations=source["allocations"],
    nextHandle=source["nextHandle"], nextPointer=source["nextPointer"]),
    result=dict(returnValue=cpu.reg_read(UC_X86_REG_AX), dataSegment=after.hex(), allocations=allocations,
    nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
    statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy()),
    limitation="One native Search from the captured alt43 frontier (player at 24,39) only; subsequent movement and stair route require separate native captures.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    resultSha256=result["resultSha256"], statusCalls=result["result"]["statusCalls"],
    clock=struct.unpack_from("<I", after, 0x3D0A)[0], rng=hex(struct.unpack_from("<I", after, 0x4FCA)[0]),
    hiddenWall=after[0x0CF2 + (40 * 64 + 24) * 3:0x0CF2 + (40 * 64 + 24) * 3 + 3].hex(), allocations=len(allocations)), indent=2))
