"""Capture native Search from the exact C2 level-ten descent state."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
TRANSITION = EVIDENCE / "episode-2-level-seven-transition-episode-2.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-ten-search-oracle.json.gz"
transition = json.loads(gzip.decompress(TRANSITION.read_bytes()))
fixture = transition["level10Descent"]["state"]
if transition["sourceSha256"] != SOURCE_HASH:
    raise AssertionError("C2 level-ten state targets a different executable")
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
data = bytes.fromhex(fixture["dataSegment"])
cpu.mem_write(base, bytes(0x10000))
cpu.mem_write(base, data)
heap = runtime["heap"]
heap.clear()
for item in fixture["allocations"]:
    handle, raw = item["handle"], bytes.fromhex(item["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    if pointer == 0 or len(raw) != item["length"] or pointer + len(raw) > 0x10000:
        raise AssertionError(("invalid local block", handle, pointer, len(raw)))
    heap[handle] = (pointer, len(raw))
    cpu.mem_write(base + pointer, raw)
global_blocks = runtime["global_blocks"]
global_blocks.clear()
for block in fixture["globalAllocations"]:
    global_blocks[block["handle"]] = {name: block[name] for name in ("offset", "length", "segment")}
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
runtime["next_handle"], runtime["next_pointer"] = fixture["nextHandle"], fixture["nextPointer"]
runtime["next_global_handle"][0] = fixture["nextGlobalHandle"]
runtime["next_global_offset"][0] = fixture["nextGlobalOffset"]
runtime["next_global_segment"][0] = fixture["nextGlobalSegment"]
runtime["user_calls"].clear()
runtime["status_calls"].clear()
dispatcher, = [segment for segment in segments
               if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555")]
sp = 0xCFFA
cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4), (UC_X86_REG_DS, 0xD000),
                        (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
    cpu.reg_write(register, value)
cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (0xD000, 0xFFF0, 0xD000):
    raise AssertionError("native level-ten Search did not return")
after = bytes(cpu.mem_read(base, 0x10000))
allocations = [dict(handle=h, length=n, hex=bytes(cpu.mem_read(base + p, n)).hex())
               for h, (p, n) in sorted(heap.items())]
global_allocations = [dict(handle=h, **block,
    hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
    for h, block in sorted(global_blocks.items())]

def digest(segment, blocks):
    result = hashlib.sha256(segment[:0xD000])
    for block in blocks:
        result.update(struct.pack("<HH", block["handle"], block["length"]))
        result.update(bytes.fromhex(block["hex"]))
    return result.hexdigest()

result = dict(sourceSha256=SOURCE_HASH, inputSha256=digest(data, fixture["allocations"]),
    resultsSha256=digest(after, allocations),
    instructionSlices=dict(dispatcher=dict(segmentIndex=15, offset=0x0ed4, length=0x156,
        sha256=hashlib.sha256(segments[15]["original"][0x0ed4:0x102a]).hexdigest()),
        species77=dict(segmentIndex=15, offset=0x278c, length=0x2d7,
        sha256=hashlib.sha256(segments[15]["original"][0x278c:0x2a63]).hexdigest())),
    input=dict(dataSegment=data.hex(), allocations=fixture["allocations"],
               nextHandle=fixture["nextHandle"], nextPointer=fixture["nextPointer"],
               globalAllocations=fixture["globalAllocations"],
               nextGlobalHandle=fixture["nextGlobalHandle"],
               nextGlobalOffset=fixture["nextGlobalOffset"],
               nextGlobalSegment=fixture["nextGlobalSegment"]),
    result=dict(returnValue=cpu.reg_read(UC_X86_REG_AX), dataSegment=after.hex(), allocations=allocations,
                nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                globalAllocations=global_allocations,
                nextGlobalHandle=runtime["next_global_handle"][0],
                nextGlobalOffset=runtime["next_global_offset"][0],
                nextGlobalSegment=runtime["next_global_segment"][0],
                statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy()))
if (global_allocations != fixture["globalAllocations"] or
    runtime["next_global_handle"][0] != fixture["nextGlobalHandle"] or
    runtime["next_global_offset"][0] != fixture["nextGlobalOffset"] or
    runtime["next_global_segment"][0] != fixture["nextGlobalSegment"]):
    raise AssertionError("native level-ten Search changed the captured global allocations")
OUTPUT.write_bytes(gzip.compress((json.dumps(result, separators=(",", ":")) + "\n").encode(), mtime=0))
print(f"wrote {OUTPUT.relative_to(ROOT)} input={result['inputSha256']} result={result['resultsSha256']} "+
      f"return={result['result']['returnValue']} clock={struct.unpack_from('<I', data, 0x3D0A)[0]}->"+
      f"{struct.unpack_from('<I', after, 0x3D0A)[0]} allocations={len(fixture['allocations'])}")
