"""Capture native movement to level-four tile 0x12 and its follow-up Search."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import (UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-generated-spider-route-oracle.json.gz"
MOVEMENT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level-four-tile18-route-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
SOURCE_FIXTURE_HASH = "d0f49b2e567fd54aab694929f4a282e910dc700bc2845d83e930130859cfaf2c"
SOURCE_RESULT_HASH = "e93302b62e6a2276e3f8c53469de233d6ebcb32cd96e6d1212bd53fe9a70a552"
ACTIONS = [2, 4, 4, 4, 5, 6, 6, 4] + [3] * 10 + [4] + [6] * 10 + [7] + [6] * 3 + [8, 8, 7, 8, 8, 7] + [6] * 3 + [7, 8, 8]
POSITIONS = [
    (23, 5), (24, 6), (25, 7), (26, 8), (26, 9), (25, 10), (24, 11), (25, 12),
    (26, 12), (27, 12), (28, 12), (29, 12), (30, 12), (31, 12), (32, 12),
    (33, 12), (34, 12), (35, 12), (36, 13), (35, 14), (34, 15), (33, 16),
    (32, 17), (31, 18), (30, 19), (29, 20), (28, 21), (27, 22), (26, 23),
    (25, 23), (24, 24), (23, 25), (22, 26), (21, 25), (20, 24), (19, 24),
    (18, 23), (17, 22), (16, 22), (15, 23), (14, 24), (13, 25), (12, 25),
    (11, 24), (10, 23),
]

source_bytes = SOURCE.read_bytes()
movement_bytes = MOVEMENT.read_bytes()
source = json.loads(gzip.decompress(source_bytes))
assert hashlib.sha256(source_bytes).hexdigest() == SOURCE_FIXTURE_HASH
assert source["resultSha256"] == SOURCE_RESULT_HASH
assert source["sourceSha256"] == SOURCE_HASH
arrival = source["levelFourArrival"]
arrival_data = bytes.fromhex(arrival["dataSegment"])
assert struct.unpack_from("<H", arrival_data, 0x96)[0] == 4
assert (arrival_data[0x4e23], arrival_data[0x4e22]) == (22, 6)
assert len(ACTIONS) == len(POSITIONS) == 45

try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_movement.py"))
finally:
    MOVEMENT.write_bytes(movement_bytes)

cpu, base, heap = native["native"]["cpu"], native["native"]["DATA_BASE"], native["native"]["heap"]
runtime = native["native"]["hook"].__globals__
data = bytes.fromhex(arrival["dataSegment"])
cpu.mem_write(base, data)
heap.clear()
for allocation in arrival["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
runtime["next_handle"], runtime["next_pointer"] = arrival["nextHandle"], arrival["nextPointer"]

steps = []
for action, expected_position in zip(ACTIONS, POSITIONS, strict=True):
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    handlers, branches, random_calls = native["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    output = dict(
        dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
        allocations=[dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())],
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])
    position = (bytes.fromhex(output["dataSegment"])[0x4e23], bytes.fromhex(output["dataSegment"])[0x4e22])
    assert position == expected_position, (action, position, expected_position)
    steps.append(dict(action=action, position=list(position), nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        output=output, statusCalls=runtime["status_calls"].copy(), handlerCalls=handlers,
        branchCalls=branches, randomCalls=random_calls))

# Continue from the exact terminal route state through the original action dispatcher.
runtime["user_calls"].clear()
runtime["status_calls"].clear()
native["handler_calls"].clear()
native["branch_calls"].clear()
native["random_calls"].clear()
dispatcher = next(segment for segment in native["segments"]
    if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
search_stack = 0xAFFA
cpu.mem_write(base + search_stack, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, search_stack)):
    cpu.reg_write(register, value)
cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
        0xD000, 0xFFF0, 0xB000):
    raise AssertionError("Native post-route Search did not return to its sentinel.")
search_handlers = native["handler_calls"].copy()
search_branches = native["branch_calls"].copy()
search_random_calls = native["random_calls"].copy()
search_data = bytes(cpu.mem_read(base, 0x10000))
search_output = dict(
    dataSegment=search_data.hex(),
    allocations=[dict(handle=handle, length=length,
                      hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                 for handle, (pointer, length) in sorted(heap.items())],
    nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])
post_route_search = dict(action=42, nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
    output=search_output, statusCalls=runtime["status_calls"].copy(), handlerCalls=search_handlers,
    branchCalls=search_branches, randomCalls=search_random_calls)

runtime["user_calls"].clear()
runtime["status_calls"].clear()
post_search_handlers, post_search_branches, post_search_random = native["invoke_with_handler_trace"](5)
post_search_data = bytes(cpu.mem_read(base, 0x10000))
post_search_output = dict(
    dataSegment=post_search_data.hex(),
    allocations=[dict(handle=handle, length=length,
                      hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                 for handle, (pointer, length) in sorted(heap.items())],
    nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])
post_search_movement = dict(action=5, nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
    position=[post_search_data[0x4e23], post_search_data[0x4e22]], output=post_search_output,
    statusCalls=runtime["status_calls"].copy(), handlerCalls=post_search_handlers,
    branchCalls=post_search_branches, randomCalls=post_search_random)

post_search_continuation = []
for action in (5, 3):
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    handlers, branches, random_calls = native["invoke_with_handler_trace"](action)
    step_data = bytes(cpu.mem_read(base, 0x10000))
    step_output = dict(
        dataSegment=step_data.hex(),
        allocations=[dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())],
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])
    post_search_continuation.append(dict(action=action,
        nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        position=[step_data[0x4e23], step_data[0x4e22]], output=step_output,
        statusCalls=runtime["status_calls"].copy(), handlerCalls=handlers,
        branchCalls=branches, randomCalls=random_calls))

segments = native["segments"]
result = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
    sourceResultSha256=SOURCE_RESULT_HASH, levelFourArrival=arrival, actions=ACTIONS, steps=steps,
    postRouteSearch=post_route_search, postSearchMovement=post_search_movement,
    postSearchContinuation=post_search_continuation,
    instructionSlices={
        "playerMovement": dict(segmentIndex=5, offset=0, length=0x3e2,
            sha256=hashlib.sha256(segments[5]["original"][:0x3e2]).hexdigest()),
        "searchDispatcher": dict(segmentIndex=next(index for index, segment in enumerate(segments)
            if segment is dispatcher), offset=0x04a4, length=0x80,
            sha256=hashlib.sha256(dispatcher["original"][0x04a4:0x0524]).hexdigest()),
        "timeScaler": dict(segmentIndex=8, offset=0x10b6, length=0x41,
            sha256=hashlib.sha256(segments[8]["original"][0x10b6:0x10f7]).hexdigest()),
        "terrainDefinitions": dict(segmentIndex=17, offset=0xf6, length=256 * 4,
            sha256=hashlib.sha256(segments[17]["original"][0xf6:0xf6 + 256 * 4]).hexdigest()),
        "trapDispatcher": dict(segmentIndex=14, offset=0x0c64, length=0x1a23 - 0x0c64,
            sha256=hashlib.sha256(segments[14]["original"][0x0c64:0x1a23]).hexdigest())},
    limitation="One exact native-generated level-four arrival follows 45 captured moves to tile 0x12 at (10,23), executes Search through the original action dispatcher, then follows captured south and east steps to (11,25). The route triggers the recorded hidden-glyph slow effect; this does not establish the path to the level-five stair or general level-four movement.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(actions=len(steps), finalPosition=steps[-1]["position"],
    messages=[step["statusCalls"] for step in steps if step["statusCalls"]],
    searchClock=struct.unpack_from("<I", search_data, 0x3D0A)[0], searchHandlers=len(search_handlers),
    searchRandomCalls=len(search_random_calls), searchMessages=post_route_search["statusCalls"],
    followupPosition=post_search_movement["position"], followupHandlers=len(post_search_handlers),
    followupRandomCalls=len(post_search_random), followupMessages=post_search_movement["statusCalls"],
    continuationPositions=[step["position"] for step in post_search_continuation],
    resultSha256=result["resultSha256"], fixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest()), indent=2))
