"""Capture all second actions from an independent native level-five seed frontier."""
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
FIRST_MOVE = EVIDENCE / "episode-2-generated-level-seed-movement-20261028-oracle.json.gz"
FIRST_MOVE_HASH = "fbcfb3d54585c142a4ce9de5e18d07e24a6cae5fb8676b9d2fac2aa0279899b1"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-followup-20261028-oracle.json.gz"
TRANSITION_FILES = [EVIDENCE / name for name in (
    "episode-2-generated-level-transition-oracle.json.gz",
    "episode-2-generated-teleport-scroll-oracle.json.gz")]
saved = {path: path.read_bytes() for path in TRANSITION_FILES if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

for path, expected in ((BUILDER, BUILDER_HASH), (FIRST_MOVE, FIRST_MOVE_HASH)):
    if hashlib.sha256(path.read_bytes()).hexdigest() != expected:
        raise AssertionError(f"Pinned fixture {path.name} changed; review this route before reuse.")
builder = json.loads(gzip.decompress(BUILDER.read_bytes()))
first_fixture = json.loads(gzip.decompress(FIRST_MOVE.read_bytes()))
native = harness["native"]
cpu, base = native["cpu"], native["DATA_BASE"]
runtime = native["hook"].__globals__
heap = runtime["heap"]

data = bytes.fromhex(builder["dataSegment"])
cpu.mem_write(base, data)
heap.clear()
for allocation in builder["allocations"]:
    handle = allocation["handle"]
    pointer = struct.unpack_from("<H", data, handle)[0]
    raw = bytes.fromhex(allocation["hex"])
    if pointer == 0 or len(raw) != allocation["length"]:
        raise AssertionError(f"Invalid logical allocation {handle:#06x} in level-five fixture.")
    heap[handle] = (pointer, len(raw))
    cpu.mem_write(base + pointer, raw)
runtime["next_handle"] = builder["allocator"]["nextHandle"]
runtime["next_pointer"] = builder["allocator"]["nextPointer"]
harness["start_transition_trace"]()
harness["invoke_player_action"](1)
first_trace = first_fixture["trace"]
if (bytes(cpu.mem_read(base, 0x10000)) != bytes.fromhex(first_trace["dataSegment"]) or
        runtime["next_handle"] != first_trace["nextHandle"] or
        runtime["next_pointer"] != first_trace["nextPointer"]):
    raise AssertionError("Action1 no longer reproduces the pinned independent-seed fixture.")
source = harness["capture"]()
if source["allocations"] != first_trace["allocations"]:
    raise AssertionError("Action1 logical heap no longer reproduces the pinned fixture.")
source_cursor = runtime["cursor_position"][:]
source["cursorPosition"] = source_cursor.copy()

def restore_state(saved_state, cursor):
    saved_data = bytes.fromhex(saved_state["dataSegment"])
    cpu.mem_write(base, saved_data)
    heap.clear()
    for allocation in saved_state["allocations"]:
        handle = allocation["handle"]
        pointer = struct.unpack_from("<H", saved_data, handle)[0]
        raw = bytes.fromhex(allocation["hex"])
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)
    runtime["global_blocks"].clear()
    for allocation in saved_state["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        runtime["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    runtime["next_handle"], runtime["next_pointer"] = saved_state["nextHandle"], saved_state["nextPointer"]
    runtime["next_global_handle"][0] = saved_state["nextGlobalHandle"]
    runtime["next_global_offset"][0] = saved_state["nextGlobalOffset"]
    runtime["next_global_segment"][0] = saved_state["nextGlobalSegment"]
    runtime["cursor_position"][:] = cursor

branches = []
minimum_sp = [0x10000]
def track_stack(uc, _address, _size, _user):
    minimum_sp[0] = min(minimum_sp[0], uc.reg_read(UC_X86_REG_SP))

stack_hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
def invoke_action(saved_state, cursor, action):
    restore_state(saved_state, cursor)
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    harness["start_transition_trace"]()
    # This seed's heap occupies C000; use the measured free gap below its F000 frontier.
    stack, selector = 0xE000, harness["world_selector"]
    cpu.mem_write(base + stack, struct.pack("<HHH", 0x2F00, selector, action))
    for register, value in ((UC_X86_REG_CS, native["segments"][5]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, stack - 0x200), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    minimum_sp[0] = 0x10000
    cpu.emu_start(native["segments"][5]["address"], 0, count=30_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["UC_X86_REG_IP"]),
            cpu.reg_read(UC_X86_REG_SP)) != (selector, 0x2F00, stack + 6):
        raise AssertionError(f"Native action {action} did not return through the movement boundary.")
    trace = harness["stop_transition_trace"]()
    state = harness["capture"]()
    if minimum_sp[0] < 0xCE08:
        raise AssertionError(f"Native stack left the measured free interval at {minimum_sp[0]:#06x}.")
    cursor = runtime["cursor_position"][:]
    return dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                dataSegment=state["dataSegment"], allocations=state["allocations"],
                userCalls=state["userCalls"], statusCalls=state["statusCalls"],
                trace=trace, state=state, cursorPosition=cursor,
                minimumStackPointer=minimum_sp[0])

try:
    for action in range(1, 9):
        branches.append(invoke_action(source, source_cursor, action))
    third_frontiers = []
    for parent in branches:
        if parent["nativeReturn"] != 1:
            continue
        third_branches = [invoke_action(parent["state"], parent["cursorPosition"], action)
                          for action in range(1, 9)]
        third_frontiers.append(dict(secondAction=parent["action"], source=parent["state"],
                                    cursorPosition=parent["cursorPosition"], branches=third_branches))
    fourth_frontiers = []
    for third_frontier in third_frontiers:
        for parent in third_frontier["branches"]:
            if parent["nativeReturn"] != 1:
                continue
            fourth_branches = [invoke_action(parent["state"], parent["cursorPosition"], action)
                               for action in range(1, 9)]
            fourth_frontiers.append(dict(secondAction=third_frontier["secondAction"],
                                         thirdAction=parent["action"], source=parent["state"],
                                         cursorPosition=parent["cursorPosition"], branches=fourth_branches))
    fifth_frontiers = []
    for fourth_frontier in fourth_frontiers:
        for parent in fourth_frontier["branches"]:
            if parent["nativeReturn"] != 1:
                continue
            fifth_branches = [invoke_action(parent["state"], parent["cursorPosition"], action)
                              for action in range(1, 9)]
            fifth_frontiers.append(dict(secondAction=fourth_frontier["secondAction"],
                                        thirdAction=fourth_frontier["thirdAction"],
                                        fourthAction=parent["action"], source=parent["state"],
                                        cursorPosition=parent["cursorPosition"], branches=fifth_branches))
finally:
    cpu.hook_del(stack_hook)

compact_fifth_frontiers = []
for frontier in fifth_frontiers:
    compact_branches = []
    for branch in frontier["branches"]:
        state = branch["state"]
        native_data = bytes.fromhex(state["dataSegment"])
        gameplay_data = native_data[:0x6000] + native_data[0x7000:0xD000]
        compact_branches.append(dict(action=branch["action"], nativeReturn=branch["nativeReturn"],
                                     gameplayDataSha256=hashlib.sha256(gameplay_data).hexdigest(),
                                     allocations=state["allocations"],
                                     nextHandle=state["nextHandle"], nextPointer=state["nextPointer"],
                                     userCalls=state["userCalls"], statusCalls=state["statusCalls"],
                                     trace=branch["trace"], minimumStackPointer=branch["minimumStackPointer"]))
    compact_fifth_frontiers.append(dict(secondAction=frontier["secondAction"],
                                        thirdAction=frontier["thirdAction"],
                                        fourthAction=frontier["fourthAction"],
                                        sourceDataSha256=hashlib.sha256(bytes.fromhex(
                                            frontier["source"]["dataSegment"])).hexdigest(),
                                        branches=compact_branches))

result = dict(sourceSha256=native["SOURCE_HASH"], builderFixtureSha256=BUILDER_HASH,
              firstMoveFixtureSha256=FIRST_MOVE_HASH, firstMoveResultSha256=first_trace["resultSha256"],
              source=source, branches=branches, thirdFrontiers=third_frontiers,
              fourthFrontiers=fourth_frontiers, fifthFrontiers=compact_fifth_frontiers,
              fifthGameplayDataRanges=[[0, 0x6000], [0x7000, 0xD000]],
              limits=["Captures second through fifth actions after action1 from one independent level-five seed.",
                      "The lower isolated native stack is required for the deeper actor turns; other seeds and later actions are not covered."])
result["resultSha256"] = hashlib.sha256(
    json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(),
                                 compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=result["resultSha256"], outcomes=len(branches),
                      moved=sum(branch["nativeReturn"] == 1 for branch in branches),
                      thirdFrontiers=len(third_frontiers),
                      thirdOutcomes=sum(len(frontier["branches"]) for frontier in third_frontiers),
                      thirdMoved=sum(branch["nativeReturn"] == 1 for frontier in third_frontiers
                                     for branch in frontier["branches"]),
                      fourthFrontiers=len(fourth_frontiers),
                      fourthOutcomes=sum(len(frontier["branches"]) for frontier in fourth_frontiers),
                      fourthMoved=sum(branch["nativeReturn"] == 1 for frontier in fourth_frontiers
                                      for branch in frontier["branches"]),
                      fifthFrontiers=len(fifth_frontiers),
                      fifthOutcomes=sum(len(frontier["branches"]) for frontier in fifth_frontiers),
                      fifthMoved=sum(branch["nativeReturn"] == 1 for frontier in fifth_frontiers
                                     for branch in frontier["branches"]),
                      actorCalls=sum(len(branch["trace"]["handlerCalls"]) for branch in branches),
                      randomCalls=sum(len(branch["trace"]["randomCalls"]) for branch in branches),
                      minimumStackPointer=min(branch["minimumStackPointer"] for branch in branches)), indent=2))
