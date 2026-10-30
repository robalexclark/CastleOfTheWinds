"""Capture one native species-one default-handler turn on a generated floor."""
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
SOURCE = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261026.json.gz"
OUTPUT = EVIDENCE / "episode-2-species-one-default-turn-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
source = json.loads(gzip.decompress(source_bytes))
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
data = bytearray.fromhex(source["dataSegment"])
allocations = {item["handle"]: bytearray.fromhex(item["hex"]) for item in source["allocations"]}
handle, actor = next((handle, record) for handle, record in allocations.items()
                     if len(record) == 38 and record[1] == 1 and record[23] < 48 and record[22] < 48)
world_clock = struct.unpack_from("<I", data, 0x3D0A)[0]
if world_clock != 0x65A or (data[0x4E23], data[0x4E22]) != (12, 24):
    raise AssertionError("native species-one source floor changed")
actor[10] = 0x0F
struct.pack_into("<I", actor, 14, world_clock - 1)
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
branches, random_calls = [], []

def capture(uc, address, _size, _user):
    if address == segments[15]["address"] + 0x0ED4:
        branches.append(0x0ED4)
    if address == segments[15]["address"] + 0x1142:
        branches.append(0x1142)
    if address in (segments[15]["address"] + 0x3612, segments[15]["address"] + 0x3986):
        branches.append(address - segments[15]["address"])
    if address == segments[8]["address"] + 0x031A:
        sp = uc.reg_read(UC_X86_REG_SP)
        random_calls.append(struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0])

cpu.hook_add(UC_HOOK_CODE, capture)
stack = 0xBFF0
cpu.mem_write(base + stack, struct.pack("<7H", 0xFFF0, 0xD000, 0, 0, 0, 1, handle))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x0ED4, 0xDFFF0, count=2_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
    raise AssertionError("native species-one handler did not return to its sentinel")

result_data = bytes(cpu.mem_read(base, 0x10000))
result_allocations = [dict(handle=key, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for key, (pointer, length) in sorted(heap.items())]
result = dict(dataSegment=result_data.hex(), allocations=result_allocations,
    nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
    handlerOffsets=branches, randomBounds=random_calls, statusCalls=runtime["status_calls"].copy())
instruction_slices = {}
for name, segment_index, offset, length in (
    ("dispatcher", 15, 0x0ED4, 0x0156), ("defaultHandler", 15, 0x1142, 0x0289),
    ("movementDirection", 15, 0x3612, 0x0060), ("random", 8, 0x031A, 0x0020)):
    code = bytes(segments[segment_index]["original"])[offset:offset + length]
    instruction_slices[name] = dict(segmentIndex=segment_index, offset=offset, length=length,
                                    sha256=hashlib.sha256(code).hexdigest(), bytes=code.hex())
digest = hashlib.sha256(result_data[:0xB000])
for item in result_allocations:
    digest.update(struct.pack("<HH", item["handle"], item["length"]))
    digest.update(bytes.fromhex(item["hex"]))
payload = dict(sourceSha256=native["SOURCE_HASH"], sourceFixture=SOURCE.name,
    sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(), actorHandle=handle,
    input=input_state, result=result, randomBounds=random_calls, handlerOffsets=branches,
    instructionSlices=instruction_slices, resultSha256=digest.hexdigest())
encoded = json.dumps(payload, sort_keys=True, separators=(",", ":")).encode()
OUTPUT.write_bytes(gzip.compress(encoded, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), actorHandle=handle, sourceDataSha256=hashlib.sha256(data).hexdigest(),
    inputActor=actor.hex(), resultActor=bytes(cpu.mem_read(base + heap[handle][0], 38)).hex(),
    handlerOffsets=branches, randomBounds=random_calls, statusCalls=runtime["status_calls"],
    fixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest()), indent=2))
