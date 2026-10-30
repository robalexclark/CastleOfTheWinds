"""Capture the ninth-action frontier from the pinned independent level-five seed route."""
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
SOURCE = EVIDENCE / "episode-2-generated-level-seed-sixth-seventh-20261028-oracle.json.gz"
SOURCE_HASH = "df7548688e47f410a7dabca4cb9deef2e115c01f1b87ff376f968ed09116c2ef"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-ninth-20261028-oracle.json.gz"
TRANSITION_FILES = [EVIDENCE / name for name in (
    "episode-2-generated-level-transition-oracle.json.gz",
    "episode-2-generated-teleport-scroll-oracle.json.gz")]
original = {path: path.read_bytes() for path in TRANSITION_FILES if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for path, raw in original.items():
        path.write_bytes(raw)

if hashlib.sha256(SOURCE.read_bytes()).hexdigest() != SOURCE_HASH:
    raise AssertionError("Pinned eighth-action fixture changed; review its source before continuing.")
fixture = json.loads(gzip.decompress(SOURCE.read_bytes()))
native = harness["native"]
cpu, base = native["cpu"], native["DATA_BASE"]
runtime = native["hook"].__globals__
source = fixture["eighthBranches"][0]["state"]
data = bytes.fromhex(source["dataSegment"])
cpu.mem_write(base, data)
runtime["heap"].clear()
for allocation in source["allocations"]:
    handle = allocation["handle"]
    pointer = struct.unpack_from("<H", data, handle)[0]
    raw = bytes.fromhex(allocation["hex"])
    if pointer == 0 or len(raw) != allocation["length"]:
        raise AssertionError(f"Invalid source allocation {handle:#06x}.")
    runtime["heap"][handle] = (pointer, len(raw))
    cpu.mem_write(base + pointer, raw)
runtime["global_blocks"].clear()
for allocation in source.get("globalAllocations", []):
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    runtime["global_blocks"][allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
runtime["next_global_handle"][0] = source.get("nextGlobalHandle", 0xA000)
runtime["next_global_offset"][0] = source.get("nextGlobalOffset", 0x1000)
runtime["next_global_segment"][0] = source.get("nextGlobalSegment", 0xE000)
runtime["cursor_position"][:] = source["cursorPosition"]

def restore_source():
    cpu.mem_write(base, data)
    runtime["heap"].clear()
    for allocation in source["allocations"]:
        handle = allocation["handle"]
        pointer = struct.unpack_from("<H", data, handle)[0]
        raw = bytes.fromhex(allocation["hex"])
        runtime["heap"][handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)
    runtime["global_blocks"].clear()
    for allocation in source.get("globalAllocations", []):
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        runtime["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
    runtime["next_global_handle"][0] = source.get("nextGlobalHandle", 0xA000)
    runtime["next_global_offset"][0] = source.get("nextGlobalOffset", 0x1000)
    runtime["next_global_segment"][0] = source.get("nextGlobalSegment", 0xE000)
    runtime["cursor_position"][:] = source["cursorPosition"]

branches = []
minimum_stack = [0x10000]
def track_stack(uc, _address, _size, _user):
    minimum_stack[0] = min(minimum_stack[0], uc.reg_read(UC_X86_REG_SP))

hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
try:
    for action in range(1, 9):
        restore_source()
        runtime["user_calls"].clear()
        runtime["status_calls"].clear()
        harness["start_transition_trace"]()
        stack, selector = 0xE000, harness["world_selector"]
        cpu.mem_write(base + stack, struct.pack("<HHH", 0x2F00, selector, action))
        for register, value in ((UC_X86_REG_CS, native["segments"][5]["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_BP, stack - 0x200),
                                (UC_X86_REG_SP, stack)):
            cpu.reg_write(register, value)
        minimum_stack[0] = 0x10000
        cpu.emu_start(native["segments"][5]["address"], 0, count=30_000_000)
        if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["UC_X86_REG_IP"]),
                cpu.reg_read(UC_X86_REG_SP)) != (selector, 0x2F00, stack + 6):
            raise AssertionError(f"Native action {action} did not return through the movement boundary.")
        trace = harness["stop_transition_trace"]()
        state = harness["capture"]()
        if minimum_stack[0] < 0xCE08:
            raise AssertionError(f"Native stack crossed the measured free interval at {minimum_stack[0]:#06x}.")
        state["cursorPosition"] = runtime["cursor_position"][:]
        native_data = bytes.fromhex(state["dataSegment"])
        gameplay_data = native_data[:0x6000] + native_data[0x7000:0xD000]
        branches.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                             dataSegment=state["dataSegment"], allocations=state["allocations"],
                             userCalls=state["userCalls"], statusCalls=state["statusCalls"],
                             gameplayDataSha256=hashlib.sha256(gameplay_data).hexdigest(),
                             trace=trace, state=state, minimumStackPointer=minimum_stack[0]))
finally:
    cpu.hook_del(hook)

result = dict(sourceSha256=fixture["sourceSha256"], parentFixtureSha256=SOURCE_HASH,
              parentResultSha256=fixture["resultSha256"], source=source, branches=branches,
              gameplayDataRanges=[[0, 0x6000], [0x7000, 0xD000]],
              limits=["Eight directions from action1 of the captured eighth-action frontier on one independent level-five seed.",
                      "Later actions and other source states, seeds, and descent routes remain unverified."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True,
                                                    separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(),
                                 compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=result["resultSha256"], outcomes=len(branches),
                      moved=sum(branch["nativeReturn"] == 1 for branch in branches),
                      actorCalls=sum(len(branch["trace"]["handlerCalls"]) for branch in branches),
                      randomCalls=sum(len(branch["trace"]["randomCalls"]) for branch in branches),
                      minimumStackPointer=min(branch["minimumStackPointer"] for branch in branches)), indent=2))
