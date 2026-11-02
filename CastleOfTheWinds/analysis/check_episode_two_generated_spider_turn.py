"""Capture a generated level-three Spider scheduled turn from native movement."""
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
MOVEMENT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
SOURCE = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261102.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-spider-turn-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

movement_bytes = MOVEMENT.read_bytes()
source_bytes = SOURCE.read_bytes()
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_movement.py"))
finally:
    MOVEMENT.write_bytes(movement_bytes)

source = json.loads(gzip.decompress(source_bytes))
transition = native["transition"]
runtime = native["native"]["hook"].__globals__
cpu, base, heap = native["native"]["cpu"], native["native"]["DATA_BASE"], native["native"]["heap"]
data = bytearray.fromhex(source["dataSegment"])
records = {item["handle"]: bytes.fromhex(item["hex"]) for item in source["allocations"]}
spiders = [(handle, record) for handle, record in records.items() if len(record) >= 38 and record[1] == 105]
assert len(spiders) == 1
spider_handle, spider = spiders[0]
assert (spider[23], spider[22], struct.unpack_from("<H", spider, 10)[0]) == (7, 12, 0x000F)
assert spider[34:38] == bytes.fromhex("022a0081")

# This source uses a valid native floor cell and seeded native RNG; the position is a controlled probe input.
data[0x4E23], data[0x4E22] = 8, 11
struct.pack_into("<I", data, 0x4FCA, 0)
cpu.mem_write(base, bytes(data))
heap.clear()
runtime["next_handle"], runtime["next_pointer"] = source["allocator"]["nextHandle"], source["allocator"]["nextPointer"]
for handle, record in records.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)

base_state = transition["level3"]
runtime["global_blocks"].clear()
for block in base_state.get("globalAllocations", []):
    runtime["global_blocks"][block["handle"]] = dict(offset=block["offset"], length=block["length"], segment=block["segment"])
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
runtime["next_global_handle"][0] = base_state.get("nextGlobalHandle", runtime["next_global_handle"][0])
runtime["next_global_offset"][0] = base_state.get("nextGlobalOffset", runtime["next_global_offset"][0])
runtime["next_global_segment"][0] = base_state.get("nextGlobalSegment", runtime["next_global_segment"][0])

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
        allocations=[dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())])

steps = []
for action in (5, 1, 5):
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    handler_calls, branch_calls, random_calls = native["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    steps.append(dict(action=action, output=snapshot(),
        nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), handlerCalls=handler_calls,
        branchCalls=branch_calls, randomCalls=random_calls))

assert [struct.unpack_from("<I", bytes.fromhex(step["output"]["dataSegment"]), 0x3D0A)[0]
        for step in steps] == [0x673, 0x68C, 0x6A5]
assert steps[0]["statusCalls"] == [] and steps[1]["statusCalls"] == []
assert [call[1] for call in steps[2]["statusCalls"]] == ["The Giant Trapdoor Spider bites you!"]
result = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
    movementFixtureSha256=hashlib.sha256(movement_bytes).hexdigest(), spiderHandle=spider_handle,
    input=dict(dataSegment=bytes(data).hex(),
        allocations=[dict(handle=handle, length=len(record), hex=record.hex()) for handle, record in sorted(records.items())],
        nextHandle=source["allocator"]["nextHandle"], nextPointer=source["allocator"]["nextPointer"],
        globalAllocations=base_state.get("globalAllocations", []),
        nextGlobalHandle=base_state.get("nextGlobalHandle"), nextGlobalOffset=base_state.get("nextGlobalOffset"),
        nextGlobalSegment=base_state.get("nextGlobalSegment")),
    actions=[5, 1, 5], steps=steps,
    instructionSlices={"playerMovementDispatcher": dict(segmentIndex=5, offset=0, length=0x3E2,
        sha256=hashlib.sha256(native["segments"][5]["original"][:0x3E2]).hexdigest()),
        "creatureDispatcher": dict(segmentIndex=15, offset=0x0ED4, length=0xB0,
        sha256=hashlib.sha256(native["segments"][15]["original"][0x0ED4:0x0F84]).hexdigest())},
    limitation="The source map and actor are native-generated. Player position and RNG seed are controlled probe inputs, not a public stair-route capture.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(actions=len(steps), attack=steps[-1]["statusCalls"],
    resultSha256=result["resultSha256"], fixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    output=str(OUTPUT)), indent=2))
