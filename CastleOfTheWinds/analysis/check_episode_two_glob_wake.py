"""Capture a sleeping due C2 Glob that wakes and attacks on its native turn."""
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
with contextlib.redirect_stdout(io.StringIO()):
    ns = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_glob_paralysis.py"))
native, runtime = ns["native"], ns["runtime"]
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
data = bytearray(ns["data"])
allocations = {handle: bytearray(record) for handle, record in ns["allocations"].items()}
glob_handle = ns["glob_handle"]
glob = allocations[glob_handle]
struct.pack_into("<H", glob, 10, 0x000e)
now = struct.unpack_from("<I", glob, 14)[0] + 1
struct.pack_into("<I", data, 0x3D0A, now)
creature_code = segments[15]["original"]
creature_level = struct.unpack_from("<h", creature_code, 0x00BD + 66 * 0x12)[0]
modifier = struct.unpack_from("<h", data, 0x4E14)[0]
health = struct.unpack_from("<H", data, 0x4D66)[0]
mana = struct.unpack_from("<H", data, 0x00A4)[0]
basis = creature_level * 10 - struct.unpack_from("<b", data, 0x4E2E)[0] - modifier + 0x109
threshold = basis * basis // 1000 + (health - 1) * mana

def draw(state, bound):
    state = (state * 69069 + 1) & 0xFFFFFFFF
    return state, ((state >> 16) * bound) >> 16

seed = None
for candidate in range(1, 1_000_000):
    state, wake = draw(candidate, 2)
    state, selector = draw(state, 3)
    state, hit_roll = draw(state, 100)
    if wake != 0 and selector == 0 and hit_roll < threshold:
        seed = candidate
        break
if seed is None:
    raise AssertionError(f"could not seed a wake-and-hit sequence; threshold={threshold}")
struct.pack_into("<I", data, 0x4FCA, seed)

cpu.mem_write(base, bytes(data))
heap = runtime["heap"]
heap.clear()
for handle, record in allocations.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = (pointer, len(record))
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"] = ns["source"]["allocator"]["nextHandle"]
runtime["next_pointer"] = ns["source"]["allocator"]["nextPointer"]
runtime["status_calls"].clear()
ns["random_calls"].clear(); ns["descriptor_calls"].clear(); ns["handlers"].clear()
stack = 0xBFF0
cpu.mem_write(base + stack, struct.pack("<7H", 0xFFF0, 0xD000, 0, 0, 0, 1, glob_handle))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x0ED4, 0xDFFF0, count=2_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
    raise AssertionError("native Glob wake turn did not return to its sentinel")

result_data = bytes(cpu.mem_read(base, 0x10000))
result_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + address, length)).hex())
    for handle, (address, length) in sorted(heap.items())]
result = dict(sourceSha256=native["SOURCE_HASH"],
    sourceFixture="episode-2-generated-level-generator-level3-alt-seed-20261024.json.gz",
    sourceFixtureSha256=hashlib.sha256(ns["source_bytes"]).hexdigest(),
    input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=bytes(record).hex())
               for handle, record in sorted(allocations.items())],
               nextHandle=ns["source"]["allocator"]["nextHandle"], nextPointer=ns["source"]["allocator"]["nextPointer"],
               globHandle=glob_handle, worldClock=now, random=seed,
               playerX=data[0x4E23], playerY=data[0x4E22]),
    result=dict(dataSegment=result_data.hex(), allocations=result_allocations,
                nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                randomCalls=ns["random_calls"].copy(), statusCalls=runtime["status_calls"].copy()),
    enteredOffsets=ns["handlers"].copy(), descriptorCalls=ns["descriptor_calls"].copy(),
    instructionSlices=ns["instruction_slices"],
    limitations=["One sleeping, adjacent, due species66 mode1 turn wakes and lands the native paralysis attack."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, separators=(",", ":")).encode()).hexdigest()
output = EVIDENCE / "episode-2-glob-wake-oracle.json.gz"
output.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(seed=seed, threshold=threshold, randomCalls=result["result"]["randomCalls"],
    messages=result["result"]["statusCalls"], resultSha256=result["resultSha256"], output=str(output)), indent=2))
