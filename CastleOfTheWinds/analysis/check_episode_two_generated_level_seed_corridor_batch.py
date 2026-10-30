"""Capture six chained all-direction frontiers along the native level-five east corridor."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level-seed-search-room-east11-frontier-20261028-oracle.json.gz"
PARENT_HASH = "07501d5e0ab11edb19c6b21f8193174441f6eba8195db409c618a12d592caab6"
parent = json.loads(gzip.decompress(PARENT.read_bytes()))
assert hashlib.sha256(PARENT.read_bytes()).hexdigest() == PARENT_HASH
assert parent["resultSha256"] == "25db42ab1f40069d7599698c3c099830fd3eb5719e784186b3dffd10c5f253b1"
protected = [EVIDENCE / name for name in (
    "episode-2-generated-level-transition-oracle.json.gz",
    "episode-2-generated-teleport-scroll-oracle.json.gz")]
saved = {path: path.read_bytes() for path in protected if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for path, raw in saved.items(): path.write_bytes(raw)
native = harness["native"]
cpu, base, runtime = native["cpu"], native["DATA_BASE"], native["hook"].__globals__
segments = runtime["segments"]
dispatcher = next(segment for segment in segments if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
source = next(branch for branch in parent["branches"] if branch["action"] == 3 and branch["nativeReturn"] == 1)
parent_hash, parent_result = PARENT_HASH, parent["resultSha256"]
for step in range(1, 7):
    branches = []
    for direction in range(1, 9):
        data = bytes.fromhex(source["dataSegment"])
        cpu.mem_write(base, bytes(0x10000)); cpu.mem_write(base, data)
        heap = runtime["heap"]; heap.clear()
        for item in source["allocations"]:
            handle, raw = item["handle"], bytes.fromhex(item["hex"])
            pointer = struct.unpack_from("<H", data, handle)[0]
            assert pointer and len(raw) == item["length"]
            heap[handle] = pointer, len(raw); cpu.mem_write(base + pointer, raw)
        runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
        runtime["user_calls"].clear(); runtime["status_calls"].clear()
        sp = 0xAFFA; cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, direction))
        for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
            cpu.reg_write(register, value)
        cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
        assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) == (0xD000, 0xFFF0, 0xB000)
        after = bytes(cpu.mem_read(base, 0x10000))
        allocations = [dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]
        gameplay = after[:0x6000] + after[0x7000:0xAE8C] + after[0xB000:0xD000]
        branches.append(dict(action=direction, nativeReturn=cpu.reg_read(UC_X86_REG_AX), dataSegment=after.hex(),
            allocations=allocations, nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
            statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy(),
            gameplayDataSha256=hashlib.sha256(gameplay).hexdigest()))
    route_action = 89 + step
    result = dict(sourceSha256=parent["sourceSha256"], parentFixtureSha256=parent_hash,
        parentResultSha256=parent_result, route=dict(source=source, **{f"action{route_action}": 3}), branches=branches,
        limitations=["All eight directions from the selected native east-corridor route only.",
                     "Gameplay digest excludes DS:0xae8c..0xafff native call-stack scratch.",
                     "The down-stair route remains uncaptured beyond this frontier."])
    result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    output = EVIDENCE / f"episode-2-generated-level-seed-search-corridor{step}-frontier-20261028-oracle.json.gz"
    output.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
    parent_hash = hashlib.sha256(output.read_bytes()).hexdigest()
    parent_result = result["resultSha256"]
    next_source = next((branch for branch in branches if branch["action"] == 3 and branch["nativeReturn"] == 1), None)
    next_position = None
    if next_source is not None:
        current_data = bytes.fromhex(next_source["dataSegment"])
        next_position = [current_data[0x4e23], current_data[0x4e22]]
    print(json.dumps(dict(step=step, output=output.name, compressedSha256=parent_hash,
        resultSha256=parent_result, nextPosition=next_position)))
    if next_source is None: break
    source = next_source
