"""Capture the native level-three entry route through a secret door and traps."""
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
OUTPUT = EVIDENCE / "episode-2-generated-spider-route-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
ACTIONS = ([2, 2, 3, 3, 3, 3, 4, 4, 3, 2, 2, 1, 1, 42, 8] + [7] * 9 + [8, 1, 3, 4, 5, 6, 7] + [2] * 3 + [6, 4, 4, 3] + [2] * 14 + [1] * 4 + [2] * 4 + [4] * 4 + [5] * 7)[:-2]

movement_bytes = MOVEMENT.read_bytes()
source_bytes = SOURCE.read_bytes()
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_movement.py"))
finally:
    MOVEMENT.write_bytes(movement_bytes)

source = json.loads(gzip.decompress(source_bytes))
runtime = native["native"]["hook"].__globals__
cpu, base, heap = native["native"]["cpu"], native["native"]["DATA_BASE"], native["native"]["heap"]
data = bytearray.fromhex(source["dataSegment"])
assert struct.unpack_from("<H", data, 0x96)[0] == 3
assert (data[0x4E23], data[0x4E22]) == (12, 24)
records = {item["handle"]: bytes.fromhex(item["hex"]) for item in source["allocations"]}
spiders = [record for record in records.values() if len(record) == 38 and record[1] == 105]
assert len(spiders) == 1 and spiders[0][34:38] == bytes.fromhex("022a0081")
cpu.mem_write(base, bytes(data))
heap.clear()
runtime["next_handle"], runtime["next_pointer"] = source["allocator"]["nextHandle"], source["allocator"]["nextPointer"]
for handle, record in records.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)

base_state = native["transition"]["level3"]
runtime["global_blocks"].clear()
for block in base_state.get("globalAllocations", []):
    runtime["global_blocks"][block["handle"]] = dict(offset=block["offset"], length=block["length"], segment=block["segment"])
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
runtime["next_global_handle"][0] = base_state.get("nextGlobalHandle", runtime["next_global_handle"][0])
runtime["next_global_offset"][0] = base_state.get("nextGlobalOffset", runtime["next_global_offset"][0])
runtime["next_global_segment"][0] = base_state.get("nextGlobalSegment", runtime["next_global_segment"][0])
segments = native["segments"]
search_index = next(index for index, segment in enumerate(segments)
    if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
        allocations=[dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())])

steps = []
for action in ACTIONS:
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    if action == 42:
        dispatcher = next(segment for segment in native["segments"]
            if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
        sp = 0xAFFA
        cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, action))
        from unicorn.x86_const import UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_SS, UC_X86_REG_BP, UC_X86_REG_SP
        for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4), (UC_X86_REG_DS, 0xD000),
                                (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
            cpu.reg_write(register, value)
        cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
        handler_calls, branch_calls, random_calls = [], [], []
    else:
        handler_calls, branch_calls, random_calls = native["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    steps.append(dict(action=action, output=snapshot(),
        nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), handlerCalls=handler_calls,
        branchCalls=branch_calls, randomCalls=random_calls))

assert [step["nativeReturn"] for step in steps[:13]] == [1, 1, 1, 1, 1, 0, 1, 1, 1, 1, 1, 1, 1]
assert steps[13]["statusCalls"] == [[0, "You find a secret door!"]]
assert steps[24]["statusCalls"] == [[0, "You are sprayed with acid!"]]
assert steps[25]["statusCalls"] == [[0, "You trigger a teleport trap!"]]
assert [bytes.fromhex(steps[-1]["output"]["dataSegment"])[0x4E23],
        bytes.fromhex(steps[-1]["output"]["dataSegment"])[0x4E22]] == [29, 29]
result = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
    movementFixtureSha256=hashlib.sha256(movement_bytes).hexdigest(),
    input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=record.hex())
        for handle, record in sorted(records.items())], nextHandle=source["allocator"]["nextHandle"],
        nextPointer=source["allocator"]["nextPointer"], globalAllocations=base_state.get("globalAllocations", []),
        nextGlobalHandle=base_state.get("nextGlobalHandle"), nextGlobalOffset=base_state.get("nextGlobalOffset"),
        nextGlobalSegment=base_state.get("nextGlobalSegment")),
    actions=ACTIONS, steps=steps,
    instructionSlices={
        "playerMovement": dict(segmentIndex=5, offset=0, length=0x3E2,
            sha256=hashlib.sha256(segments[5]["original"][:0x3E2]).hexdigest()),
        "searchDispatcher": dict(segmentIndex=search_index, offset=0x04A4, length=715,
            sha256=hashlib.sha256(segments[search_index]["original"][0x04A4:0x04A4 + 715]).hexdigest()),
        "trapDispatcher": dict(segmentIndex=14, offset=0x0C64, length=0x1A23 - 0x0C64,
            sha256=hashlib.sha256(segments[14]["original"][0x0C64:0x1A23]).hexdigest())},
    limitation="Native-generated entry, map, actor, clock and RNG are retained; this exact route triggers an acid spray and teleport, then reaches (29,29); the kind-19 hidden glyph at (29,30) and down stair remain guarded.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
final = bytes.fromhex(steps[-1]["output"]["dataSegment"])
print(json.dumps(dict(actions=len(steps), finalPlayer=[final[0x4E23], final[0x4E22]],
    resultSha256=result["resultSha256"], fixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(), output=str(OUTPUT)), indent=2))
