"""Capture the C2 generated-floor Poison Gas branch through native Search."""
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
SEARCH = EVIDENCE / "episode-2-generated-search-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-poison-gas-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
source_bytes = SEARCH.read_bytes()
source_fixture = json.loads(gzip.decompress(source_bytes))
source = source_fixture["input"]
data = bytearray.fromhex(source["dataSegment"])
allocations = {item["handle"]: bytearray.fromhex(item["hex"]) for item in source["allocations"]}
actor_handle = next(handle for handle, record in allocations.items()
                    if len(record) >= 50 and record[1] == 53)
actor = allocations[actor_handle]
old_x, old_y = actor[23], actor[22]
object_index = data[0x0CF2 + (old_y * 64 + old_x) * 3 + 2]
old_cell, new_cell = 0x0CF2 + (old_y * 64 + old_x) * 3, 0x0CF2 + (32 * 64 + 58) * 3
if object_index == 0 or data[new_cell] != 1 or data[new_cell + 2] != 0:
    raise AssertionError("captured species-53 actor or adjacent fixture cell changed")
data[old_cell + 2] = 0
data[new_cell + 2] = object_index
actor[21], actor[22], actor[23] = 0xFF, 32, 58
actor[10] |= 0x80
struct.pack_into("<I", actor, 14, 1)
struct.pack_into("<H", actor, 32, 1)
struct.pack_into("<I", data, 0x4FCA, 0)

cpu.mem_write(base, bytes(0x10000))
cpu.mem_write(base, bytes(data))
heap = runtime["heap"]
heap.clear()
for handle, record in allocations.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    if pointer == 0 or pointer + len(record) > 0x10000:
        raise AssertionError(("invalid C2 local block", handle, pointer, len(record)))
    heap[handle] = (pointer, len(record))
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
runtime["status_calls"].clear()
runtime["user_calls"].clear()

creature_segment, effect_segment, random_segment = segments[15], segments[13], segments[8]
handler_calls, descriptors, effect_calls, effect_ticks, random_calls, damage_calls = [], [], [], [], [], []

def capture(uc, address, _size, _user):
    sp = uc.reg_read(UC_X86_REG_SP)
    if address == creature_segment["address"] + 0x15B0:
        words = struct.unpack("<7H", uc.mem_read(base + sp, 14))
        handle = words[6]
        pointer, length = heap[handle]
        record = bytes(uc.mem_read(base + pointer, length))
        handler_calls.append(dict(mode=words[5], handle=handle, species=record[1],
            flags=struct.unpack_from("<H", record, 10)[0], due=struct.unpack_from("<I", record, 14)[0],
            actionCounter=struct.unpack_from("<H", record, 32)[0],
            worldClock=struct.unpack_from("<I", uc.mem_read(base + 0x3D0A, 4))[0]))
    elif address == creature_segment["address"] + 0x440C:
        words = struct.unpack("<7H", uc.mem_read(base + sp, 14))
        descriptors.append(dict(descriptor=bytes(uc.mem_read(base + words[3], 4)).hex()))
    elif address == effect_segment["address"] + 0x03E0:
        effect_calls.append([hex(value) for value in struct.unpack("<8H", uc.mem_read(base + sp, 16))])
    elif address == effect_segment["address"] + 0x0618:
        words = struct.unpack("<4H", uc.mem_read(base + sp, 8))
        effect_ticks.append(dict(count=words[2], pointer=words[3]))
    elif address == effect_segment["address"] + 0x070A:
        words = struct.unpack("<8H", uc.mem_read(base + sp, 16))
        effect_ticks.append(dict(dispatch=[hex(value) for value in words[2:8]]))
    elif address == creature_segment["address"] + 0x484A:
        damage_calls.append([hex(value) for value in struct.unpack("<4H", uc.mem_read(base + sp, 8))])
    elif address == random_segment["address"] + 0x031A:
        random_calls.append(dict(bound=struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0],
            state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))

hook = cpu.hook_add(UC_HOOK_CODE, capture)
dispatcher = next(segment for segment in segments
    if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
if sum(segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555") for segment in segments) != 1:
    raise AssertionError("C2 action dispatcher segment is ambiguous")
stack = 0xAFFA
cpu.mem_write(base + stack, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
        0xD000, 0xFFF0, 0xB000):
    raise AssertionError("native C2 Search dispatcher did not return to its sentinel")

after = bytes(cpu.mem_read(base, 0x10000))
result_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for handle, (pointer, length) in sorted(heap.items())]
baseline_effect_ticks, baseline_damage_calls = effect_ticks.copy(), damage_calls.copy()
baseline_status_calls = runtime["status_calls"].copy()
callback_cases = []
resistance_index = struct.unpack_from("<h", creature_segment["original"], 0x73 + 5 * 2)[0]
next_handle, next_pointer = runtime["next_handle"], runtime["next_pointer"]
for name, health, resistance in (("lethal", 1, 0), ("resisted", 10, 1)):
    case_data = bytearray(after)
    struct.pack_into("<H", case_data, 0x4E02, health)
    if resistance_index >= 0:
        struct.pack_into("<h", case_data, 0x4A1E + resistance_index * 2, resistance)
    case_allocations = [dict(allocation) for allocation in result_allocations]
    effect_handle = struct.unpack_from("<H", case_data, 0x040E)[0]
    effect_allocation = next(allocation for allocation in case_allocations if allocation["handle"] == effect_handle)
    effect_record = bytearray.fromhex(effect_allocation["hex"])
    struct.pack_into("<H", effect_record, 4, 1)
    effect_allocation["hex"] = effect_record.hex()
    cpu.mem_write(base, bytes(case_data))
    heap.clear()
    for allocation in case_allocations:
        handle, length = allocation["handle"], allocation["length"]
        pointer = struct.unpack_from("<H", case_data, handle)[0]
        raw = bytes.fromhex(allocation["hex"])
        heap[handle] = (pointer, length)
        cpu.mem_write(base + pointer, raw)
    runtime["next_handle"], runtime["next_pointer"] = next_handle, next_pointer
    runtime["status_calls"].clear()
    runtime["user_calls"].clear()
    effect_ticks.clear()
    damage_calls.clear()
    stack = 0xAFFA
    cpu.mem_write(base + stack, struct.pack("<4H", 0xFFF0, 0xD000, 1, 0x040E))
    cpu.reg_write(UC_X86_REG_CS, effect_segment["address"] >> 4)
    cpu.reg_write(UC_X86_REG_SP, stack)
    cpu.emu_start(effect_segment["address"] + 0x0618, 0xDFFF0, count=2_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
        raise AssertionError(f"native {name} poison callback did not return")
    callback_data = bytes(cpu.mem_read(base, 0x10000))
    callback_allocations = [dict(handle=handle, length=length,
        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())]
    callback_cases.append(dict(name=name, health=health, resistance=resistance,
        resistanceIndex=resistance_index, inputDataSegment=bytes(case_data).hex(),
        inputAllocations=case_allocations, inputNextHandle=next_handle,
        inputNextPointer=next_pointer, resultDataSegment=callback_data.hex(),
        resultAllocations=callback_allocations, resultNextHandle=next_handle,
        resultNextPointer=next_pointer, effectTicks=effect_ticks.copy(),
        damageCalls=damage_calls.copy(), statusCalls=runtime["status_calls"].copy()))
result = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
    input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=record.hex())
        for handle, record in sorted(allocations.items())], nextHandle=source["nextHandle"], nextPointer=source["nextPointer"]),
    result=dict(dataSegment=after.hex(), allocations=result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"]),
    handlerCalls=handler_calls, descriptors=descriptors, effectCalls=effect_calls,
    effectTicks=baseline_effect_ticks, randomCalls=random_calls, damageCalls=baseline_damage_calls,
    callbackCases=callback_cases,
    statusCalls=baseline_status_calls,
    instructionSlices={key: dict(segmentIndex=segment_index, offset=offset, length=length,
        sha256=hashlib.sha256(segments[segment_index]["original"][offset:offset + length]).hexdigest())
        for key, segment_index, offset, length in (("0ed4", 15, 0x0ED4, 0x26E),
            ("15b0", 15, 0x15B0, 0x3B2), ("440c", 15, 0x440C, 0x3F2),
            ("484a", 15, 0x484A, 0x54), ("0618", 13, 0x0618, 0x0F0),
            ("070a", 13, 0x070A, 0x7C0))},
    limitations=["Runs the original Search dispatcher on a controlled species-53 state.",
                 "Covers the due, visible RNG(4)==0 Poison Gas action and its first effect tick."])
cpu.hook_del(hook)
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(sourceFixtureSha256=result["sourceFixtureSha256"], handlerCalls=handler_calls,
    descriptors=descriptors, effectCalls=effect_calls, effectTicks=effect_ticks,
    randomCalls=random_calls, damageCalls=damage_calls, statusCalls=result["statusCalls"],
    callbacks=[dict(name=case["name"], health=struct.unpack_from("<h", bytes.fromhex(case["resultDataSegment"]), 0x4E02)[0],
        phase=bytes.fromhex(case["resultDataSegment"])[0x4FCE],
        death=bytes.fromhex(case["resultDataSegment"])[0x4E94:0x4EE4].split(b"\0")[0].decode("latin1"),
        pointer=struct.unpack_from("<H", bytes.fromhex(case["resultDataSegment"]), 0x040E)[0])
        for case in callback_cases],
    playerHealth=struct.unpack_from("<H", after, 0x4E02)[0],
    effectHandle=struct.unpack_from("<H", after, 0x40E)[0],
    effectBytes=next((allocation["hex"] for allocation in result_allocations
        if allocation["handle"] == struct.unpack_from("<H", after, 0x40E)[0]), None),
    resultSha256=hashlib.sha256(after[:0x6000]).hexdigest()), indent=2))
