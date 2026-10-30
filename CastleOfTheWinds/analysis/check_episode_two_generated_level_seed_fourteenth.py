"""Capture all action14 directions from successful action13 states on the pinned level-five seed."""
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
PARENT = EVIDENCE / "episode-2-generated-level-seed-thirteenth-20261028-oracle.json.gz"
PARENT_HASH = "1cd6061f466cf0dc94ad6fb14dd6c95012b05fd20148fc84fd63db498b5998fe"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-fourteenth-20261028-oracle.json.gz"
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

if hashlib.sha256(PARENT.read_bytes()).hexdigest() != PARENT_HASH:
    raise AssertionError("Pinned thirteenth-action fixture changed; review its frontiers before continuing.")
parent = json.loads(gzip.decompress(PARENT.read_bytes()))
native = harness["native"]
cpu, base = native["cpu"], native["DATA_BASE"]
runtime = native["hook"].__globals__

def restore(source):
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

def global_allocation_hash(allocations):
    digest = hashlib.sha256()
    for allocation in allocations:
        digest.update(struct.pack("<HHHH", allocation["handle"], allocation["offset"],
                                  allocation["length"], allocation["segment"]))
        digest.update(bytes.fromhex(allocation["hex"]))
    return digest.hexdigest()

minimum_stack = [0x10000]
def track_stack(uc, _address, _size, _user):
    minimum_stack[0] = min(minimum_stack[0], uc.reg_read(UC_X86_REG_SP))

hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
frontiers = []
try:
    for parent_frontier in parent["frontiers"]:
        for parent_branch in parent_frontier["branches"]:
            if parent_branch["nativeReturn"] != 1:
                continue
            source = dict(dataSegment=parent_branch["dataSegment"],
                          allocations=parent_branch["allocations"],
                          globalAllocations=parent_branch["globalAllocations"],
                          cursorPosition=parent_branch["cursorPosition"],
                          nextHandle=parent_branch["nextHandle"], nextPointer=parent_branch["nextPointer"],
                          nextGlobalHandle=parent_branch["nextGlobalHandle"],
                          nextGlobalOffset=parent_branch["nextGlobalOffset"],
                          nextGlobalSegment=parent_branch["nextGlobalSegment"])
            branches = []
            for action in range(1, 9):
                restore(source)
                runtime["user_calls"].clear()
                runtime["status_calls"].clear()
                harness["start_transition_trace"]()
                stack, selector = 0xE000, harness["world_selector"]
                cpu.mem_write(base + stack, struct.pack("<HHH", 0x2F00, selector, action))
                for register, value in ((UC_X86_REG_CS, native["segments"][5]["address"] >> 4),
                                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                        (UC_X86_REG_BP, stack - 0x200), (UC_X86_REG_SP, stack)):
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
                                     allocations=state["allocations"],
                                     globalAllocationsSha256=global_allocation_hash(state["globalAllocations"]),
                                     cursorPosition=state["cursorPosition"], nextHandle=state["nextHandle"],
                                     nextPointer=state["nextPointer"], nextGlobalHandle=state["nextGlobalHandle"],
                                     nextGlobalOffset=state["nextGlobalOffset"],
                                     nextGlobalSegment=state["nextGlobalSegment"],
                                     userCalls=state["userCalls"], statusCalls=state["statusCalls"],
                                     gameplayDataSha256=hashlib.sha256(gameplay_data).hexdigest(),
                                     trace=trace, minimumStackPointer=minimum_stack[0]))
            frontiers.append(dict(parentAction=parent_frontier["parentAction"],
                                  parentDirection=parent_frontier["parentDirection"],
                                  parentContinuation=parent_branch["action"], branches=branches))
finally:
    cpu.hook_del(hook)

result = dict(sourceSha256=parent["sourceSha256"], parentFixtureSha256=PARENT_HASH,
              parentResultSha256=parent["resultSha256"], frontiers=frontiers,
              gameplayDataRanges=[[0, 0x6000], [0x7000, 0xD000]],
              limits=["Eight directions after each successful action13 across the captured action12 frontier.",
                      "Later actions, other sources, seeds and public descent routes remain unverified."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True,
                                                    separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(),
                                 compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=result["resultSha256"], frontiers=len(frontiers),
                      outcomes=sum(len(frontier["branches"]) for frontier in frontiers),
                      moved=sum(branch["nativeReturn"] == 1 for frontier in frontiers
                                for branch in frontier["branches"]),
                      actorCalls=sum(len(branch["trace"]["handlerCalls"]) for frontier in frontiers
                                     for branch in frontier["branches"]),
                      randomCalls=sum(len(branch["trace"]["randomCalls"]) for frontier in frontiers
                                      for branch in frontier["branches"]),
                      minimumStackPointer=min(branch["minimumStackPointer"] for frontier in frontiers
                                              for branch in frontier["branches"])), indent=2))
