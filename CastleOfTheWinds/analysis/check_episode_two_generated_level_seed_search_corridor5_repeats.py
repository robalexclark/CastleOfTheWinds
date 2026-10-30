"""Capture five consecutive native Search actions from the level-five corridor5 state."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)
ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level-seed-search-corridor5-20261029-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-search-corridor5-repeats-20261029-oracle.json.gz"
PARENT_HASH = "06f630040523d02fc73ab467ce59ca53c1c109f3039a9cddafd311027b6172f1"
saved = {}
for name in ("episode-2-generated-level-transition-oracle.json.gz", "episode-2-generated-teleport-scroll-oracle.json.gz"):
    path = EVIDENCE / name
    if path.exists(): saved[path] = path.read_bytes()
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for path, raw in saved.items(): path.write_bytes(raw)
assert hashlib.sha256(PARENT.read_bytes()).hexdigest() == PARENT_HASH
parent = json.loads(gzip.decompress(PARENT.read_bytes()))
assert parent["resultSha256"] == "f25863d2ba74771765165473b76c4461fed7d5ae9f0fd89ab98aed13c110a17d"
native = harness["native"]
cpu, base, runtime = native["cpu"], native["DATA_BASE"], native["hook"].__globals__
dispatcher = next(segment for segment in runtime["segments"]
    if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
state = parent["result"]
searches = []
for repeat in range(1, 6):
    data = bytes.fromhex(state["dataSegment"])
    cpu.mem_write(base, bytes(0x10000)); cpu.mem_write(base, data)
    heap = runtime["heap"]; heap.clear()
    for item in state["allocations"]:
        handle, raw = item["handle"], bytes.fromhex(item["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        assert pointer and len(raw) == item["length"]
        heap[handle] = pointer, len(raw); cpu.mem_write(base + pointer, raw)
    runtime["next_handle"], runtime["next_pointer"] = state["nextHandle"], state["nextPointer"]
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    sp = 0xAFFA; cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
    for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) == (0xD000, 0xFFF0, 0xB000)
    after = bytes(cpu.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    state = dict(dataSegment=after.hex(), allocations=allocations, nextHandle=runtime["next_handle"],
        nextPointer=runtime["next_pointer"])
    searches.append(dict(repeat=repeat, returnValue=cpu.reg_read(UC_X86_REG_AX), state=state,
        statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy()))
result = dict(sourceSha256=parent["sourceSha256"], parentFixtureSha256=PARENT_HASH,
    parentResultSha256=parent["resultSha256"], input=parent["result"], searches=searches,
    limitation="Five consecutive Search actions from the captured level-five corridor5 state only.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    resultSha256=result["resultSha256"], searches=[dict(repeat=s["repeat"], returnValue=s["returnValue"],
        messages=[c[1] for c in s["statusCalls"]], allocations=len(s["state"]["allocations"])) for s in searches]), indent=2))
