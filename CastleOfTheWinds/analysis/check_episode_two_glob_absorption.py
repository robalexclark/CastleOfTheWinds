"""Capture native species66 absorption of a generated-floor item list."""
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
source_path = EVIDENCE / "episode-2-glob-paralysis-oracle.json.gz"
source_bytes = source_path.read_bytes()
source = json.loads(gzip.decompress(source_bytes))
data = bytearray.fromhex(source["input"]["dataSegment"])
allocations = {item["handle"]: bytearray.fromhex(item["hex"])
               for item in source["input"]["allocations"]}
glob_handle = source["input"]["globHandle"]
glob = allocations[glob_handle]
cell = 0x0CF2 + (glob[22] * 64 + glob[23]) * 3
object_index = data[cell + 2]
object_handle = struct.unpack_from("<H", data, 0x4A66 + object_index * 2)[0]
object_record = allocations[object_handle]
if object_record[0:2] != struct.pack("<H", glob_handle) or struct.unpack_from("<H", object_record, 2)[0] != 0:
    raise AssertionError("captured Glob must own an empty native map-object contents list")

# Move one captured generated-floor contents list under the Glob without changing its records.
floor_index = next(index for index in range(1, 256)
                   if index != object_index and
                   struct.unpack_from("<H", data, 0x4A66 + index * 2)[0] in allocations and
                   len(allocations[struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]]) == 8 and
                   struct.unpack_from("<H", allocations[struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]], 2)[0] != 0)
floor_object_handle = struct.unpack_from("<H", data, 0x4A66 + floor_index * 2)[0]
floor_object = allocations[floor_object_handle]
floor_list = struct.unpack_from("<H", floor_object, 2)[0]
floor_container = allocations[floor_list]
if len(floor_container) < 45:
    raise AssertionError("captured floor list is not a native item container")
item_handle = struct.unpack_from("<H", floor_container, 43)[0]
if item_handle not in allocations:
    raise AssertionError("captured floor list does not link to its native item")
struct.pack_into("<H", object_record, 2, floor_list)
struct.pack_into("<H", floor_object, 2, 0)

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
cpu.mem_write(base, bytes(0x10000))
cpu.mem_write(base, bytes(data))
heap = runtime["heap"]
heap.clear()
for handle, record in allocations.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = (pointer, len(record))
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"] = source["input"]["nextHandle"]
runtime["next_pointer"] = source["input"]["nextPointer"]

random_calls, entered = [], []
def capture(uc, address, _size, _user):
    if address == segments[8]["address"] + 0x031A:
        sp = uc.reg_read(UC_X86_REG_SP)
        random_calls.append(struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0])
    if address in (segments[15]["address"] + 0x200E, segments[15]["address"] + 0x4204):
        entered.append(address - segments[15]["address"])

cpu.hook_add(UC_HOOK_CODE, capture)
runtime["status_calls"].clear()
stack = 0xBFF0
cpu.mem_write(base + stack, struct.pack("<7H", 0xFFF0, 0xD000, 0, 0, 0, 1, glob_handle))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x0ED4, 0xDFFF0, count=2_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
    raise AssertionError("native Glob absorption turn did not return to its sentinel")

result_data = bytes(cpu.mem_read(base, 0x10000))
result_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + address, length)).hex())
    for handle, (address, length) in sorted(heap.items())]
if struct.unpack_from("<H", allocations[glob_handle], 8)[0] != 0:
    raise AssertionError("native Glob input must begin without its own loot list")
instruction_slices = {}
for name, segment_index, offset, length in (
    ("globHandler", 15, 0x200E, 0x01F5),
    ("descriptorExecutor", 15, 0x4204, 0x0170),
    ("boundedRandom", 8, 0x031A, 0x0040),
):
    code = segments[segment_index]["original"][offset:offset + length]
    instruction_slices[name] = dict(segmentIndex=segment_index, offset=offset, length=length,
                                    sha256=hashlib.sha256(code).hexdigest())
result = dict(sourceSha256=native["SOURCE_HASH"], sourceFixture=source_path.name,
    sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
    input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=bytes(record).hex())
        for handle, record in sorted(allocations.items())], nextHandle=source["input"]["nextHandle"],
        nextPointer=source["input"]["nextPointer"], globHandle=glob_handle, objectHandle=object_handle,
        floorObjectHandle=floor_object_handle, floorIndex=floor_index, floorList=floor_list, itemHandle=item_handle),
    result=dict(dataSegment=result_data.hex(), allocations=result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        randomCalls=random_calls, statusCalls=runtime["status_calls"].copy()),
    enteredOffsets=entered, instructionSlices=instruction_slices,
    limitations=["Synthetic original-instruction case moves one captured floor-list link under an adjacent generated-floor Glob.",
                 "An already-nonempty Glob loot list and non-adjacent fallback remain unsupported."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, separators=(",", ":")).encode()).hexdigest()
output = EVIDENCE / "episode-2-glob-absorption-oracle.json.gz"
output.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(glob=hex(glob_handle), object=hex(object_handle), floorObject=hex(floor_object_handle),
    floorIndex=floor_index, floorList=hex(floor_list), item=hex(item_handle), entered=entered,
    randomCalls=random_calls, statuses=runtime["status_calls"], resultSha256=result["resultSha256"],
    fixtureSha256=hashlib.sha256(output.read_bytes()).hexdigest(), output=str(output)), indent=2))
