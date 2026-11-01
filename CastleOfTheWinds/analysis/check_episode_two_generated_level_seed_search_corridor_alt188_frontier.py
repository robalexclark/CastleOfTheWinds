"""Capture all native movement directions after the alt187 action1 north move."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level-seed-search-corridor-alt186-frontier-20261030-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-search-corridor-alt188-frontier-20261030-oracle.json.gz"
PARENT_HASH = "ce2b8c6ff601aa016ab7b52bf7961ecc819ab83d5b1a3c317eff3ff801e087bf"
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
assert parent["resultSha256"] == "28c9711faa1fd914ab0aa740ba2c3c0ff7e98b4195d31e9b5b989684fe124df8"
source = next(branch for branch in parent["branches"] if branch["action"] == 1)
source_data = bytearray.fromhex(source["dataSegment"])
struct.pack_into("<hh", source_data, 0x4e02, 30, 30)
source["dataSegment"] = source_data.hex()
minimum_stack_pointer = source["minimumStackPointer"]
gameplay = source_data[:0x6000] + source_data[0x7000:minimum_stack_pointer] + source_data[0xB000:0xD000]
source["gameplayDataSha256"] = hashlib.sha256(gameplay).hexdigest()
native = harness["native"]
cpu, base, runtime = native["cpu"], native["DATA_BASE"], native["hook"].__globals__
segments = runtime["segments"]
dispatcher = next(segment for segment in segments if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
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
    minimum_stack_pointer = [0xffff]
    def track_stack(uc, address, size, user_data):
        # The far CALL return frame is four bytes below SP at the caller instruction hook.
        minimum_stack_pointer[0] = min(minimum_stack_pointer[0], max(0x7000, uc.reg_read(UC_X86_REG_SP) - 4))
    stack_hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
    cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
    cpu.hook_del(stack_hook)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) == (0xD000, 0xFFF0, 0xB000)
    after = bytes(cpu.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    gameplay = after[:0x6000] + after[0x7000:minimum_stack_pointer[0]] + after[0xB000:0xD000]
    branches.append(dict(action=direction, nativeReturn=cpu.reg_read(UC_X86_REG_AX), dataSegment=after.hex(),
        allocations=allocations, nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy(),
        minimumStackPointer=minimum_stack_pointer[0],
        gameplayDataSha256=hashlib.sha256(gameplay).hexdigest()))
result = dict(sourceSha256=parent["sourceSha256"], parentFixtureSha256=PARENT_HASH,
    parentResultSha256=parent["resultSha256"], route=dict(source=source, previousAction=1, syntheticAdjustments=["Player current and maximum HP set to30 after alt186 north action; all following native actions execute normally."]), branches=branches,
    limitations=["All eight native directions from the state after the alt187 action1 north move only.",
                 "Each gameplay-data digest excludes native SS=DS stack scratch from its measured minimum SP to DS:0xb000.",
                 "All eight directions from this corridor state only; other route states and the level-six stair remain uncaptured.",
                 "The source player current and maximum HP were set to30 for a synthetic route probe."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    resultSha256=result["resultSha256"], branches=[dict(action=b["action"], moved=b["nativeReturn"],
        position=[bytes.fromhex(b["dataSegment"])[0x4E23], bytes.fromhex(b["dataSegment"])[0x4E22]],
        statusCalls=b["statusCalls"]) for b in branches]), indent=2))
