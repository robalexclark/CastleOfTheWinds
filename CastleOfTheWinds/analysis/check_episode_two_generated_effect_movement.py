"""Capture native generated-floor movement with a native type-32 creature timer."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
MOVEMENT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
POISON = EVIDENCE / "episode-2-generated-poison-gas-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-effect-movement-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

movement_bytes, poison_bytes = MOVEMENT.read_bytes(), POISON.read_bytes()
movement = json.loads(gzip.decompress(movement_bytes))
poison = json.loads(gzip.decompress(poison_bytes))
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_movement.py"))
native = harness["native"]
cpu, base, heap = native["cpu"], native["DATA_BASE"], native["heap"]
runtime, segments = native["hook"].__globals__, native["hook"].__globals__["segments"]
initial = movement["initial"]
data = bytes.fromhex(initial["dataSegment"])
records = {item["handle"]: bytes.fromhex(item["hex"]) for item in initial["allocations"]}
cpu.mem_write(base, data)
heap.clear()
runtime["next_handle"], runtime["next_pointer"] = initial["nextHandle"], initial["nextPointer"]
for handle, record in records.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = (pointer, len(record))
    cpu.mem_write(base + pointer, record)
runtime["status_calls"].clear()
runtime["user_calls"].clear()

effect_segment = segments[13]
effect_calls, effect_ticks = [], []

def capture_effects(uc, address, _size, _user):
    sp = uc.reg_read(harness["UC_X86_REG_SP"])
    if address == effect_segment["address"] + 0x03E0:
        effect_calls.append([hex(value) for value in struct.unpack("<8H", uc.mem_read(base + sp, 16))])
    elif address == effect_segment["address"] + 0x0618:
        effect_ticks.append([hex(value) for value in struct.unpack("<4H", uc.mem_read(base + sp, 8))])

effect_hook = cpu.hook_add(UC_HOOK_CODE, capture_effects)

def far_call(segment_index, offset, args):
    stack = 0xAFFA
    cpu.mem_write(base + stack, struct.pack("<HH" + "H" * len(args), 0xFFF0, 0xD000, *args))
    cpu.reg_write(harness["UC_X86_REG_CS"], segments[segment_index]["address"] >> 4)
    cpu.reg_write(harness["UC_X86_REG_SP"], stack)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    if (cpu.reg_read(harness["UC_X86_REG_CS"]), cpu.reg_read(harness["UC_X86_REG_IP"])) != (0xD000, 0xFFF0):
        raise AssertionError(f"native call {segment_index}:{offset:04x} did not return")

far_call(13, 0x03E0, [0, 0, 1, 32, 24, 0x040E])
input_data = bytes(cpu.mem_read(base, 0x10000))
input_records = [dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for handle, (pointer, length) in sorted(heap.items())]
input_state = dict(dataSegment=input_data.hex(), allocations=input_records,
    nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])

steps = []
for action in (1, 3):
    effect_ticks.clear()
    runtime["status_calls"].clear()
    runtime["user_calls"].clear()
    harness["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    step_data = bytes(cpu.mem_read(base, 0x10000))
    step_records = [dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    steps.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
        dataSegment=step_data.hex(), allocations=step_records, nextHandle=runtime["next_handle"],
        nextPointer=runtime["next_pointer"], statusCalls=runtime["status_calls"].copy(),
        userCalls=runtime["user_calls"].copy(), effectTicks=effect_ticks.copy()))

instruction_slices = {}
for key, segment_index, offset, length in (("movement", 5, 0x0000, 0x03DE),
        ("effectInsert", 13, 0x03E0, 0x010A), ("effectTick", 13, 0x0618, 0x00F0),
        ("effectDispatch", 13, 0x070A, 0x07C0)):
    instruction_slices[key] = dict(segmentIndex=segment_index, offset=offset, length=length,
        sha256=hashlib.sha256(segments[segment_index]["original"][offset:offset + length]).hexdigest())

result = dict(sourceSha256=SOURCE_HASH,
    sourceMovementFixtureSha256=hashlib.sha256(movement_bytes).hexdigest(),
    sourcePoisonFixtureSha256=hashlib.sha256(poison_bytes).hexdigest(),
    input=input_state, effectCalls=effect_calls, steps=steps, instructionSlices=instruction_slices,
    limitations=["Native C2 level-five movement with one type-32 callback inserted by original 1068:03e0.",
        "Two captured 25-unit actions cross one native five-minute effect boundary; other actor/effect combinations are not established."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
cpu.hook_del(effect_hook)
MOVEMENT.write_bytes(movement_bytes)
print(json.dumps(dict(sourceMovementFixtureSha256=result["sourceMovementFixtureSha256"],
    effectCalls=effect_calls,
    steps=[dict(action=step["action"], position=[bytes.fromhex(step["dataSegment"])[0x4E23],
        bytes.fromhex(step["dataSegment"])[0x4E22]], clock=struct.unpack_from("<I", bytes.fromhex(step["dataSegment"]), 0x3D0A)[0],
        health=struct.unpack_from("<h", bytes.fromhex(step["dataSegment"]), 0x4E02)[0],
        effectTicks=step["effectTicks"], effect=struct.unpack_from("<H", bytes.fromhex(step["dataSegment"]), 0x040E)[0])
        for step in steps], output=str(OUTPUT)), indent=2))
