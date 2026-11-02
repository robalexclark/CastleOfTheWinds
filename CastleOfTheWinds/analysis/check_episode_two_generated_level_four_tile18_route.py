"""Capture native movement from the exact level-four arrival to tile 0x12."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-generated-spider-route-oracle.json.gz"
MOVEMENT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level-four-tile18-route-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
SOURCE_FIXTURE_HASH = "a5ef6543df712c76687cac1dd618bfe634c2645e2b2f1a78fc7f8c3ed33e671c"
SOURCE_RESULT_HASH = "0273221b4f9ad9b868044ffd5de6876be0528dd3dab76d0321c499b37b0cfbbb"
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

segments = native["segments"]
result = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
    sourceResultSha256=SOURCE_RESULT_HASH, levelFourArrival=arrival, actions=ACTIONS, steps=steps,
    instructionSlices={
        "playerMovement": dict(segmentIndex=5, offset=0, length=0x3e2,
            sha256=hashlib.sha256(segments[5]["original"][:0x3e2]).hexdigest()),
        "terrainDefinitions": dict(segmentIndex=17, offset=0xf6, length=256 * 4,
            sha256=hashlib.sha256(segments[17]["original"][0xf6:0xf6 + 256 * 4]).hexdigest()),
        "trapDispatcher": dict(segmentIndex=14, offset=0x0c64, length=0x1a23 - 0x0c64,
            sha256=hashlib.sha256(segments[14]["original"][0x0c64:0x1a23]).hexdigest())},
    limitation="One exact native-generated level-four arrival follows 45 captured moves to tile 0x12 at (10,23). The coordinate is absent from the native level-four stair-connection table, so no stair transition is claimed. The route triggers the recorded hidden-glyph slow effect; no actor handler or RNG executes.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(actions=len(steps), finalPosition=steps[-1]["position"],
    messages=[step["statusCalls"] for step in steps if step["statusCalls"]],
    resultSha256=result["resultSha256"], fixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest()), indent=2))
