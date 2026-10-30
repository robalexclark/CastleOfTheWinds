"""Capture one sixth-action frontier from the independent level-five seed route."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import (UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
BUILDER = EVIDENCE / "episode-2-generated-level-generator-level5-alt-seed-20261028.json.gz"
BUILDER_HASH = "644506a68c4ccc43edd618f42be0ca60438ffba5a36088a23c799dfc6fcab779"
FIRST_MOVE_HASH = "fbcfb3d54585c142a4ce9de5e18d07e24a6cae5fb8676b9d2fac2aa0279899b1"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-sixth-seventh-20261028-oracle.json.gz"
TRANSITION_FILES = [EVIDENCE / name for name in (
    "episode-2-generated-level-transition-oracle.json.gz",
    "episode-2-generated-teleport-scroll-oracle.json.gz")]
original_transitions = {path: path.read_bytes() for path in TRANSITION_FILES if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for path, raw in original_transitions.items():
        path.write_bytes(raw)

for path, digest in ((BUILDER, BUILDER_HASH),
                     (EVIDENCE / "episode-2-generated-level-seed-movement-20261028-oracle.json.gz", FIRST_MOVE_HASH)):
    if hashlib.sha256(path.read_bytes()).hexdigest() != digest:
        raise AssertionError(f"Pinned fixture {path.name} changed.")
builder = json.loads(gzip.decompress(BUILDER.read_bytes()))
native = harness["native"]
cpu, base = native["cpu"], native["DATA_BASE"]
runtime = native["hook"].__globals__
heap = runtime["heap"]

def restore(state, cursor):
    data = bytes.fromhex(state["dataSegment"])
    cpu.mem_write(base, data)
    heap.clear()
    for allocation in state["allocations"]:
        handle = allocation["handle"]
        pointer = struct.unpack_from("<H", data, handle)[0]
        raw = bytes.fromhex(allocation["hex"])
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)
    runtime["global_blocks"].clear()
    for allocation in state.get("globalAllocations", []):
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        runtime["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    runtime["next_handle"], runtime["next_pointer"] = state["nextHandle"], state["nextPointer"]
    runtime["next_global_handle"][0] = state.get("nextGlobalHandle", 0xA000)
    runtime["next_global_offset"][0] = state.get("nextGlobalOffset", 0x1000)
    runtime["next_global_segment"][0] = state.get("nextGlobalSegment", 0xE000)
    runtime["cursor_position"][:] = cursor

def move(state, cursor, action):
    restore(state, cursor)
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    harness["start_transition_trace"]()
    stack, selector = 0xE000, harness["world_selector"]
    cpu.mem_write(base + stack, struct.pack("<HHH", 0x2F00, selector, action))
    for register, value in ((UC_X86_REG_CS, native["segments"][5]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, stack - 0x200), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    minimum = [0x10000]
    hook = cpu.hook_add(UC_HOOK_CODE, lambda uc, _address, _size, _user: minimum.__setitem__(
        0, min(minimum[0], uc.reg_read(UC_X86_REG_SP))))
    try:
        cpu.emu_start(native["segments"][5]["address"], 0, count=30_000_000)
    finally:
        cpu.hook_del(hook)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["UC_X86_REG_IP"]),
            cpu.reg_read(UC_X86_REG_SP)) != (selector, 0x2F00, stack + 6):
        raise AssertionError(f"Action {action} did not return through the native movement boundary.")
    trace = harness["stop_transition_trace"]()
    captured = harness["capture"]()
    if minimum[0] < 0xCE08:
        raise AssertionError(f"Native stack crossed the measured free interval at {minimum[0]:#06x}.")
    captured["cursorPosition"] = runtime["cursor_position"][:]
    native_data = bytes.fromhex(captured["dataSegment"])
    gameplay_data = native_data[:0x6000] + native_data[0x7000:0xD000]
    return dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                dataSegment=captured["dataSegment"], allocations=captured["allocations"],
                userCalls=captured["userCalls"], statusCalls=captured["statusCalls"],
                gameplayDataSha256=hashlib.sha256(gameplay_data).hexdigest(),
                trace=trace, state=captured, minimumStackPointer=minimum[0])

data = bytes.fromhex(builder["dataSegment"])
cpu.mem_write(base, data)
heap.clear()
for allocation in builder["allocations"]:
    pointer = struct.unpack_from("<H", data, allocation["handle"])[0]
    raw = bytes.fromhex(allocation["hex"])
    heap[allocation["handle"]] = (pointer, len(raw))
    cpu.mem_write(base + pointer, raw)
runtime["next_handle"] = builder["allocator"]["nextHandle"]
runtime["next_pointer"] = builder["allocator"]["nextPointer"]
source = harness["capture"]()
source["cursorPosition"] = runtime["cursor_position"][:]
prefix = []
for _ in range(5):
    outcome = move(source, source["cursorPosition"], 1)
    if outcome["nativeReturn"] != 1:
        raise AssertionError("Chosen five-action north route stopped moving before the sixth frontier.")
    source = outcome["state"]
    prefix.append(outcome)
branches = [move(source, source["cursorPosition"], action) for action in range(1, 9)]
if branches[0]["nativeReturn"] != 1:
    raise AssertionError("The first sixth action did not reach the selected seventh-action frontier.")
seventh_source = branches[0]["state"]
seventh_branches = [move(seventh_source, seventh_source["cursorPosition"], action) for action in range(1, 9)]
if seventh_branches[0]["nativeReturn"] != 1:
    raise AssertionError("The first seventh action did not reach the selected eighth-action frontier.")
eighth_source = seventh_branches[0]["state"]
eighth_branches = [move(eighth_source, eighth_source["cursorPosition"], action) for action in range(1, 9)]

fixture = dict(sourceSha256=builder["sourceSha256"], builderFixtureSha256=BUILDER_HASH,
               firstMoveFixtureSha256=FIRST_MOVE_HASH, prefix=prefix, source=source, branches=branches,
               seventhSource=seventh_source, seventhBranches=seventh_branches,
               eighthSource=eighth_source, eighthBranches=eighth_branches,
               limitations=["One native sixth-action frontier after five northward actions from one independent level-five seed.",
                             "One seventh frontier and one eighth frontier follow action1; other sources and seeds are not covered."])
fixture["resultSha256"] = hashlib.sha256(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=fixture["resultSha256"], prefix=len(prefix), branches=len(branches),
                      moved=sum(branch["nativeReturn"] == 1 for branch in branches),
                      actorCalls=sum(len(branch["trace"]["handlerCalls"]) for branch in branches),
                      randomCalls=sum(len(branch["trace"]["randomCalls"]) for branch in branches),
                      seventhMoved=sum(branch["nativeReturn"] == 1 for branch in seventh_branches),
                      seventhActorCalls=sum(len(branch["trace"]["handlerCalls"]) for branch in seventh_branches),
                      seventhRandomCalls=sum(len(branch["trace"]["randomCalls"]) for branch in seventh_branches),
                      eighthMoved=sum(branch["nativeReturn"] == 1 for branch in eighth_branches),
                      eighthActorCalls=sum(len(branch["trace"]["handlerCalls"]) for branch in eighth_branches),
                      eighthRandomCalls=sum(len(branch["trace"]["randomCalls"]) for branch in eighth_branches),
                      minimumStackPointer=min(branch["minimumStackPointer"] for branch in branches)), indent=2))
