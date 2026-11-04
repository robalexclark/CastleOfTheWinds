"""Capture the native inactive/default branch for a generated-floor species96 actor."""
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
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261029.json.gz"
OUTPUT = EVIDENCE / "episode-2-species-96-dormant-turn-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
source = json.loads(gzip.decompress(source_bytes))
protected = [EVIDENCE / name for name in (
    "episode-2-floor-object-movement-oracle.json.gz",
    "episode-2-generated-kind22-trapdoor-oracle.json.gz",
    "episode-2-generated-level-transition-oracle.json.gz",
    "episode-2-generated-teleport-scroll-oracle.json.gz")]
saved = {path: path.read_bytes() for path in protected if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for path, raw in saved.items(): path.write_bytes(raw)
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
data = bytearray.fromhex(source["dataSegment"])
allocations = {item["handle"]: bytearray.fromhex(item["hex"]) for item in source["allocations"]}
handle, actor = next((handle, record) for handle, record in allocations.items()
                     if len(record) == 38 and record[1] == 96)
world_clock = struct.unpack_from("<I", data, 0x3D0A)[0]
if world_clock != 0x65A or actor[10] != 0x0E or struct.unpack_from("<I", actor, 14)[0] != 0x67B:
    raise AssertionError("native species96 source actor changed")
input_state = dict(dataSegment=data.hex(), allocations=[
    dict(handle=key, length=len(record), hex=record.hex()) for key, record in sorted(allocations.items())],
    nextHandle=source["allocator"]["nextHandle"], nextPointer=source["allocator"]["nextPointer"],
    actorHandle=handle, sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest())

cpu.mem_write(base, bytes(data))
heap = runtime["heap"]
heap.clear()
for key, record in allocations.items():
    pointer = struct.unpack_from("<H", data, key)[0]
    heap[key] = (pointer, len(record))
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"] = source["allocator"]["nextHandle"]
runtime["next_pointer"] = source["allocator"]["nextPointer"]
runtime["status_calls"].clear()
handler_offsets, random_bounds = [], []
helper_calls = []

def capture(uc, address, _size, _user):
    if address in (segments[15]["address"] + offset for offset in (0x0ED4, 0x1142, 0x1364, 0x1371, 0x1964)):
        handler_offsets.append(address - segments[15]["address"])
    for segment_index, offset in ((15, 0x3672), (15, 0x3CDA), (15, 0x3ABE), (8, 0x11AC)):
        if address == segments[segment_index]["address"] + offset:
            helper_calls.append([segment_index, offset])
    if address == segments[8]["address"] + 0x031A:
        sp = uc.reg_read(UC_X86_REG_SP)
        random_bounds.append(struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0])

cpu.hook_add(UC_HOOK_CODE, capture)
# Keep the emulator stack in the unallocated gap between captured heap ranges.
stack = 0xEF00
cpu.mem_write(base + stack, struct.pack("<7H", 0xFFF0, 0xD000, 0, 0, 0, 1, handle))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x0ED4, 0xDFFF0, count=2_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
    raise AssertionError("native species96 handler did not return to its sentinel")

result_data = bytes(cpu.mem_read(base, 0x10000))
result_allocations = [dict(handle=key, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for key, (pointer, length) in sorted(heap.items())]
instruction_slices = {}
for name, segment_index, offset, length in (("dispatcher", 15, 0x0ED4, 0x0156),
                                              ("defaultHandler", 15, 0x1142, 0x0289),
                                              ("species96Handler", 15, 0x1964, 0x00CC),
                                              ("species96RandomFlee", 15, 0x3672, 0x008A),
                                              ("species96Relocation", 15, 0x3ABE, 0x011C),
                                              ("species96FleeMovement", 15, 0x3CDA, 0x0132),
                                              ("species96Direction", 8, 0x11AC, 0x00BA)):
    code = bytes(segments[segment_index]["original"])[offset:offset + length]
    instruction_slices[name] = dict(segmentIndex=segment_index, offset=offset, length=length,
                                    sha256=hashlib.sha256(code).hexdigest(), bytes=code.hex())
digest = hashlib.sha256(result_data[:0xB000])
for item in result_allocations:
    digest.update(struct.pack("<HH", item["handle"], item["length"]))
    digest.update(bytes.fromhex(item["hex"]))
payload = dict(sourceSha256=native["SOURCE_HASH"], sourceFixture=SOURCE.name,
    sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(), actorHandle=handle,
    input=input_state, result=dict(dataSegment=result_data.hex(), allocations=result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(), statusCalls=runtime["status_calls"].copy()),
    handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(),
    instructionSlices=instruction_slices, resultSha256=digest.hexdigest())

# Replay the same retained actor through the active/due default branch. The actor stays
# far from the player, so the native dispatcher selects its ordinary RNG(8) wander.
active_data = bytearray.fromhex(input_state["dataSegment"])
active_allocations = {item["handle"]: bytearray.fromhex(item["hex"])
                      for item in input_state["allocations"]}
active_actor = active_allocations[handle]
active_actor[10] |= 1
struct.pack_into("<I", active_actor, 14, world_clock - 1)
cpu.mem_write(base, bytes(active_data))
heap.clear()
for key, record in active_allocations.items():
    pointer = struct.unpack_from("<H", active_data, key)[0]
    heap[key] = pointer, len(record)
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"], runtime["next_pointer"] = input_state["nextHandle"], input_state["nextPointer"]
runtime["status_calls"].clear()
handler_offsets.clear()
random_bounds.clear()
helper_calls.clear()
cpu.mem_write(base + stack, struct.pack("<7H", 0xFFF0, 0xD000, 0, 0, 0, 1, handle))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x0ED4, 0xDFFF0, count=2_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
    raise AssertionError("native species96 active handler did not return to its sentinel")
active_result_data = bytes(cpu.mem_read(base, 0x10000))
active_result_allocations = [dict(handle=key, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for key, (pointer, length) in sorted(heap.items())]
active_digest = hashlib.sha256(active_result_data[:0xB000])
for item in active_result_allocations:
    active_digest.update(struct.pack("<HH", item["handle"], item["length"]))
    active_digest.update(bytes.fromhex(item["hex"]))
payload["activeTurn"] = dict(
    input=dict(dataSegment=bytes(active_data).hex(), actorHandle=handle,
               actor=bytes(active_actor).hex(), worldClock=world_clock,
               sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest()),
    result=dict(dataSegment=active_result_data.hex(), allocations=active_result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(),
        statusCalls=runtime["status_calls"].copy()),
    handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(),
    resultSha256=active_digest.hexdigest())

# Replay the due actor with the player one cell away. Native 1078:1371 selects
# the generic creature attack path before attempting a movement step.
attack_data = bytearray.fromhex(input_state["dataSegment"])
attack_data[0x4e23], attack_data[0x4e22] = 2, 8
attack_allocations = {item["handle"]: bytearray.fromhex(item["hex"])
                      for item in input_state["allocations"]}
attack_actor = attack_allocations[handle]
attack_actor[10] |= 1
struct.pack_into("<I", attack_actor, 14, world_clock - 1)
cpu.mem_write(base, bytes(attack_data))
heap.clear()
for key, record in attack_allocations.items():
    pointer = struct.unpack_from("<H", attack_data, key)[0]
    heap[key] = pointer, len(record)
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"], runtime["next_pointer"] = input_state["nextHandle"], input_state["nextPointer"]
runtime["status_calls"].clear()
handler_offsets.clear()
random_bounds.clear()
helper_calls.clear()
cpu.mem_write(base + stack, struct.pack("<7H", 0xFFF0, 0xD000, 0, 0, 0, 1, handle))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x0ED4, 0xDFFF0, count=2_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
    raise AssertionError("native species96 adjacent attack did not return to its sentinel")
attack_result_data = bytes(cpu.mem_read(base, 0x10000))
attack_result_allocations = [dict(handle=key, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for key, (pointer, length) in sorted(heap.items())]
attack_digest = hashlib.sha256(attack_result_data[:0xB000])
for item in attack_result_allocations:
    attack_digest.update(struct.pack("<HH", item["handle"], item["length"]))
    attack_digest.update(bytes.fromhex(item["hex"]))
payload["adjacentAttack"] = dict(
    input=dict(dataSegment=bytes(attack_data).hex(), actorHandle=handle,
               actor=bytes(attack_actor).hex(), worldClock=world_clock,
               sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest()),
    result=dict(dataSegment=attack_result_data.hex(), allocations=attack_result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(),
        statusCalls=runtime["status_calls"].copy()),
    handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(),
    resultSha256=attack_digest.hexdigest())

# Seed the species-specific adjacent branch whose RNG(2) result is nonzero.
special_data = bytearray(attack_data)
struct.pack_into("<I", special_data, 0x4FCA, 0x7974)
special_allocations = {key: bytearray(value) for key, value in attack_allocations.items()}
cpu.mem_write(base, bytes(special_data))
heap.clear()
for key, record in special_allocations.items():
    pointer = struct.unpack_from("<H", special_data, key)[0]
    heap[key] = pointer, len(record)
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"], runtime["next_pointer"] = input_state["nextHandle"], input_state["nextPointer"]
runtime["status_calls"].clear()
handler_offsets.clear()
random_bounds.clear()
helper_calls.clear()
cpu.mem_write(base + stack, struct.pack("<7H", 0xFFF0, 0xD000, 0, 0, 0, 1, handle))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x0ED4, 0xDFFF0, count=2_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
    raise AssertionError("native species96 special adjacent turn did not return to its sentinel")
special_result_data = bytes(cpu.mem_read(base, 0x10000))
special_result_allocations = [dict(handle=key, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for key, (pointer, length) in sorted(heap.items())]
special_digest = hashlib.sha256(special_result_data[:0xB000])
for item in special_result_allocations:
    special_digest.update(struct.pack("<HH", item["handle"], item["length"]))
    special_digest.update(bytes.fromhex(item["hex"]))
payload["adjacentSpecial"] = dict(
    input=dict(dataSegment=bytes(special_data).hex(), actorHandle=handle,
               actor=bytes(special_allocations[handle]).hex(), worldClock=world_clock,
               sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest()),
    result=dict(dataSegment=special_result_data.hex(), allocations=special_result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(),
        helperCalls=helper_calls.copy(),
        statusCalls=runtime["status_calls"].copy()),
    handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(), helperCalls=helper_calls.copy(),
    resultSha256=special_digest.hexdigest())

# Seed the first adjacent flee attempt to select the open tile at (2,7).
flee_data = bytearray(attack_data)
struct.pack_into("<I", flee_data, 0x4FCA, 0x7979)
flee_allocations = {key: bytearray(value) for key, value in attack_allocations.items()}
cpu.mem_write(base, bytes(flee_data))
heap.clear()
for key, record in flee_allocations.items():
    pointer = struct.unpack_from("<H", flee_data, key)[0]
    heap[key] = pointer, len(record)
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"], runtime["next_pointer"] = input_state["nextHandle"], input_state["nextPointer"]
runtime["status_calls"].clear()
handler_offsets.clear()
random_bounds.clear()
helper_calls.clear()
cpu.mem_write(base + stack, struct.pack("<7H", 0xFFF0, 0xD000, 0, 0, 0, 1, handle))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x0ED4, 0xDFFF0, count=2_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
    raise AssertionError("native species96 adjacent flee move did not return to its sentinel")
flee_result_data = bytes(cpu.mem_read(base, 0x10000))
flee_result_allocations = [dict(handle=key, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for key, (pointer, length) in sorted(heap.items())]
flee_digest = hashlib.sha256(flee_result_data[:0xB000])
for item in flee_result_allocations:
    flee_digest.update(struct.pack("<HH", item["handle"], item["length"]))
    flee_digest.update(bytes.fromhex(item["hex"]))
payload["adjacentFlee"] = dict(
    input=dict(dataSegment=bytes(flee_data).hex(), actorHandle=handle,
               actor=bytes(flee_allocations[handle]).hex(), worldClock=world_clock,
               sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest()),
    result=dict(dataSegment=flee_result_data.hex(), allocations=flee_result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(),
        helperCalls=helper_calls.copy(), statusCalls=runtime["status_calls"].copy()),
    handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(),
    helperCalls=helper_calls.copy(), resultSha256=flee_digest.hexdigest())

# Seed flee north onto the existing walkable floor list at (1,7).
contents_flee_data = bytearray(attack_data)
struct.pack_into("<I", contents_flee_data, 0x4FCA, 0x7978)
contents_flee_allocations = {key: bytearray(value) for key, value in attack_allocations.items()}
cpu.mem_write(base, bytes(contents_flee_data))
heap.clear()
for key, record in contents_flee_allocations.items():
    pointer = struct.unpack_from("<H", contents_flee_data, key)[0]
    heap[key] = pointer, len(record)
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"], runtime["next_pointer"] = input_state["nextHandle"], input_state["nextPointer"]
runtime["status_calls"].clear(); handler_offsets.clear(); random_bounds.clear(); helper_calls.clear()
cpu.mem_write(base + stack, struct.pack("<7H", 0xFFF0, 0xD000, 0, 0, 0, 1, handle))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x0ED4, 0xDFFF0, count=2_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
    raise AssertionError("native species96 floor-list flee did not return to its sentinel")
contents_flee_result_data = bytes(cpu.mem_read(base, 0x10000))
contents_flee_result_allocations = [dict(handle=key, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for key, (pointer, length) in sorted(heap.items())]
contents_flee_digest = hashlib.sha256(contents_flee_result_data[:0xB000])
for item in contents_flee_result_allocations:
    contents_flee_digest.update(struct.pack("<HH", item["handle"], item["length"]))
    contents_flee_digest.update(bytes.fromhex(item["hex"]))
payload["adjacentFleeOntoContents"] = dict(
    input=dict(dataSegment=bytes(contents_flee_data).hex(), actorHandle=handle,
               actor=bytes(contents_flee_allocations[handle]).hex(), worldClock=world_clock,
               sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest()),
    result=dict(dataSegment=contents_flee_result_data.hex(), allocations=contents_flee_result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(),
        helperCalls=helper_calls.copy(), statusCalls=runtime["status_calls"].copy()),
    handlerOffsets=handler_offsets.copy(), randomBounds=random_bounds.copy(),
    helperCalls=helper_calls.copy(), resultSha256=contents_flee_digest.hexdigest())
OUTPUT.write_bytes(gzip.compress(json.dumps(payload, sort_keys=True, separators=(",", ":")).encode(), mtime=0))
dormant_result_actor = next(item["hex"] for item in result_allocations if item["handle"] == handle)
active_result_actor = next(item["hex"] for item in active_result_allocations if item["handle"] == handle)
print(json.dumps(dict(output=str(OUTPUT), actorHandle=handle,
    inputActor=actor.hex(), resultActor=dormant_result_actor,
    handlerOffsets=payload["handlerOffsets"], randomBounds=payload["randomBounds"],
    activeTurn=dict(inputActor=bytes(active_actor).hex(),
        resultActor=active_result_actor,
        handlerOffsets=payload["activeTurn"]["handlerOffsets"],
        randomBounds=payload["activeTurn"]["randomBounds"],
        resultSha256=payload["activeTurn"]["resultSha256"]),
    adjacentAttack=dict(resultActor=next(item["hex"] for item in attack_result_allocations if item["handle"] == handle),
        handlerOffsets=payload["adjacentAttack"]["handlerOffsets"],
        randomBounds=payload["adjacentAttack"]["randomBounds"],
        statusCalls=payload["adjacentAttack"]["result"]["statusCalls"],
        resultSha256=payload["adjacentAttack"]["resultSha256"]),
    adjacentSpecial=dict(handlerOffsets=payload["adjacentSpecial"]["handlerOffsets"],
        randomBounds=payload["adjacentSpecial"]["randomBounds"],
        statusCalls=payload["adjacentSpecial"]["result"]["statusCalls"],
        resultSha256=payload["adjacentSpecial"]["resultSha256"]),
    resultSha256=payload["resultSha256"], fixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest()), indent=2))
