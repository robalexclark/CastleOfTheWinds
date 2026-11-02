"""Capture the native level-four route continuation and descent to level five."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level-four-tile18-route-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level-four-down-stair-oracle.json.gz"
PARENT_SHA256 = "ddd5c77b22c213ffcce688e3ff746c14f7132a51dc82d1025345468ae74ede4a"
if hashlib.sha256(PARENT.read_bytes()).hexdigest() != PARENT_SHA256:
    raise RuntimeError("Pinned level-four route fixture changed")

with contextlib.redirect_stdout(io.StringIO()):
    parent = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_four_tile18_route.py"))
native = parent["native"]
cpu, base, heap = native["native"]["cpu"], native["native"]["DATA_BASE"], native["native"]["heap"]
runtime = native["native"]["hook"].__globals__
source = parent["arrival"]
data = bytes.fromhex(source["dataSegment"])
if struct.unpack_from("<H", data, 0x96)[0] != 4:
    raise RuntimeError("Pinned constructor no longer creates level four")

def restore(snapshot):
    raw = bytes.fromhex(snapshot["dataSegment"])
    cpu.mem_write(base, raw)
    heap.clear()
    for allocation in snapshot["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", raw, handle)[0]
        heap[handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    runtime["next_handle"], runtime["next_pointer"] = snapshot["nextHandle"], snapshot["nextPointer"]

def snapshot():
    raw = bytes(cpu.mem_read(base, 0x10000))
    return dict(dataSegment=raw.hex(), allocations=[dict(handle=h, length=n,
        hex=bytes(cpu.mem_read(base + p, n)).hex()) for h, (p, n) in sorted(heap.items())],
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])

def globals_snapshot():
    return [dict(handle=h, **block, hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"],
        block["length"])).hex()) for h, block in sorted(runtime["global_blocks"].items())]

restore(source)
# Continue from the exact native tile18 endpoint, before its Search action.
tile18 = bytes.fromhex(parent["steps"][-1]["output"]["dataSegment"])
if (tile18[0x4e23], tile18[0x4e22]) != (10, 23):
    raise RuntimeError("Pinned route no longer ends at tile18 (10,23)")
restore(parent["steps"][-1]["output"])
actions = [3, 4, 4] + [5] * 9 + [4] + [2] * 10 + [3] + [2] * 4 + [3] * 10 + [4, 5, 5]
steps = []
for action in actions:
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    handlers, branches, random_calls = native["invoke_with_handler_trace"](action)
    output = snapshot()
    raw = bytes.fromhex(output["dataSegment"])
    steps.append(dict(action=action, nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        position=[raw[0x4e23], raw[0x4e22]], output=output,
        globalAllocations=globals_snapshot(), statusCalls=runtime["status_calls"].copy(),
        handlerCalls=handlers, branchCalls=branches, randomCalls=random_calls))

if len(steps) != 41 or steps[-1]["position"] != [40, 24]:
    raise RuntimeError(f"Continuation missed expected down-stair coordinate: {steps[-1]['position']}")
stair_source = steps[-1]["output"]
stair_data = bytes.fromhex(stair_source["dataSegment"])
if stair_data[0x0cf2 + (24 * 64 + 40) * 3] != 0x13:
    raise RuntimeError("Native level-four route endpoint is not the down-stair tile")

segments = native["segments"]
dispatcher = next(segment for segment in segments if segment["original"][0x04a4:0x04a9] == bytes.fromhex("1e58904555"))
builder_segment = segments[7]
constructor_events = []
def capture_constructor(uc, address, _size, _user):
    offset = address - builder_segment["address"]
    names = {0x0c6c: "1038:0c6c entry", 0x0ca9: "1038:0ca9 generation entry", 0x1048: "1038:0c6c return"}
    if offset in names:
        event = snapshot()
        event.update(instruction=names[offset], globalAllocations=globals_snapshot())
        constructor_events.append(event)

hook = cpu.hook_add(UC_HOOK_CODE, capture_constructor)
runtime["user_calls"].clear(); runtime["status_calls"].clear()
native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
stack = 0xaffa
cpu.mem_write(base + stack, struct.pack("<HHH", 0xfff0, 0xd000, 10))
for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                        (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xb800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(dispatcher["address"] + 0x04a4, 0xdfff0, count=60_000_000)
cpu.hook_del(hook)
final = snapshot()
stopped = dict(cs=cpu.reg_read(native["UC_X86_REG_CS"]), ip=cpu.reg_read(native["UC_X86_REG_IP"]),
    sp=cpu.reg_read(UC_X86_REG_SP))
final_data = bytes.fromhex(final["dataSegment"])
if struct.unpack_from("<H", final_data, 0x96)[0] != 5:
    raise RuntimeError("Native level-four down stair did not generate level five")
transition = dict(action=10, axAtStop=cpu.reg_read(native["native"]["UC_X86_REG_AX"]), stoppedAt=stopped,
    **final, globalAllocations=globals_snapshot(), statusCalls=runtime["status_calls"].copy(),
    userCalls=runtime["user_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
    branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy(),
    constructorEvents=constructor_events)
result = dict(sourceSha256=parent["SOURCE_HASH"], parentFixtureSha256=PARENT_SHA256,
    parentResultSha256=parent["result"]["resultSha256"], source=source,
    routeSource=parent["steps"][-1]["output"], actions=actions, steps=steps,
    stairSource=stair_source, transition=transition,
    instructionSlices={"movement": parent["result"]["instructionSlices"]["playerMovement"],
        "stairDispatcher": dict(segmentIndex=segments.index(dispatcher), offset=0x04a4, length=0x80,
            sha256=hashlib.sha256(dispatcher["original"][0x04a4:0x0524]).hexdigest())},
    limitations=["One exact native level-four arrival and tile18 route endpoint, followed by this 41-action continuation and level-five descent.",
                 "The 60-million-instruction capture did not reach the constructor return hook at 1038:1048. It records level 5 after constructor entry but does not demonstrate completed floor generation.",
                 "Other level-four source states and uncaptured level-five actions are not covered."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(actions=len(steps), endpoint=steps[-1]["position"],
    level=struct.unpack_from("<H", final_data, 0x96)[0], records=len(transition["allocations"]),
    nextHandle=f"0x{transition['nextHandle']:04x}", constructorEvents=[e["instruction"] for e in constructor_events],
    stoppedAt=stopped, resultSha256=result["resultSha256"],
    compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest()), indent=2))
