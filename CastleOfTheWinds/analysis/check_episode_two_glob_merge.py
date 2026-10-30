"""Capture native C2 Glob absorption into an existing one-item loot list."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
import sys
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import (UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
source_path = EVIDENCE / "episode-2-glob-paralysis-oracle.json.gz"
source_bytes = source_path.read_bytes()
source = json.loads(gzip.decompress(source_bytes))
source_count = 5 if "--five" in sys.argv else 4 if "--four" in sys.argv else 3 if "--three" in sys.argv else 2 if "--multi" in sys.argv else 1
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
    raise AssertionError("captured Glob must stand on a native map object with an empty floor list")

containers = []
for index in range(1, 256):
    handle = struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]
    record = allocations.get(handle)
    if index == object_index or record is None or len(record) != 8:
        continue
    list_handle = struct.unpack_from("<H", record, 2)[0]
    container = allocations.get(list_handle)
    if container is None or len(container) != 45 or struct.unpack_from("<H", container, 36)[0] != 1:
        continue
    item_handle = struct.unpack_from("<H", container, 43)[0]
    if item_handle in allocations:
        containers.append((index, handle, list_handle, item_handle))
needed = source_count + 1
if len(containers) < needed or struct.unpack_from("<H", glob, 8)[0] != 0:
    raise AssertionError(f"captured floor must provide {needed} one-item lists and an empty Glob loot list")

# Relocate captured floor-list links; --multi builds a synthetic two-child source container.
(destination_index, destination_object_handle, destination_list, destination_item), \
(source_index, source_object_handle, source_list, source_item) = containers[:2]
struct.pack_into("<H", allocations[destination_object_handle], 2, 0)
struct.pack_into("<H", allocations[source_object_handle], 2, 0)
source_container = allocations[source_list]
source_container.extend(bytes(5 * (source_count - 1)))
struct.pack_into("<HH", source_container, 36, source_count, source_count)
for index, (extra_index, extra_object_handle, _, extra_item) in enumerate(containers[2:needed], 1):
    struct.pack_into("<H", allocations[extra_object_handle], 2, 0)
    struct.pack_into("<H", source_container, 43 + index * 5, extra_item)
struct.pack_into("<H", object_record, 2, source_list)
struct.pack_into("<H", glob, 8, destination_list)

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
    if address == segments[10]["address"] + 0x0572:
        entered.append("merge")
    if address == segments[10]["address"] + 0x0162:
        entered.append("append")
    if address in (segments[15]["address"] + 0x200E, segments[15]["address"] + 0x4204):
        entered.append(hex(address - segments[15]["address"]))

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
    raise AssertionError("native Glob merge turn did not return to its sentinel")

result_data = bytes(cpu.mem_read(base, 0x10000))
result_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + address, length)).hex())
    for handle, (address, length) in sorted(heap.items())]
instruction_slices = {}
for name, segment_index, offset, length in (
    ("globHandler", 15, 0x200E, 0x01F5),
    ("mergeInventory", 10, 0x0572, 0x00C4),
    ("appendInventory", 10, 0x0162, 0x0090),
    ("freeWrapper", 8, 0x1FAA, 0x0020),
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
        destinationIndex=destination_index, destinationObjectHandle=destination_object_handle,
        destinationList=destination_list, destinationItem=destination_item,
        sourceIndex=source_index, sourceObjectHandle=source_object_handle, sourceList=source_list, sourceItem=source_item,
        sourceCount=source_count,
        additionalItems=[dict(objectIndex=index, objectHandle=object_handle, itemHandle=item)
                         for index, object_handle, _, item in containers[2:needed]]),
    result=dict(dataSegment=result_data.hex(), allocations=result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        randomCalls=random_calls, statusCalls=runtime["status_calls"].copy()),
    entered=entered, instructionSlices=instruction_slices,
    limitations=["Synthetic original-instruction case combines captured one-item lists under the adjacent generated-floor Glob.",
                 "Append failure, purses, and non-adjacent fallback remain unsupported."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, separators=(",", ":")).encode()).hexdigest()
output = EVIDENCE / {1: "episode-2-glob-merge-oracle.json.gz", 2: "episode-2-glob-multi-merge-oracle.json.gz",
                     3: "episode-2-glob-three-merge-oracle.json.gz", 4: "episode-2-glob-four-merge-oracle.json.gz",
                     5: "episode-2-glob-five-merge-oracle.json.gz"}[source_count]
output.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(glob=hex(glob_handle), object=hex(object_handle), destination=hex(destination_list),
    source=hex(source_list), entered=entered, randomCalls=random_calls, statuses=runtime["status_calls"],
    resultSha256=result["resultSha256"], fixtureSha256=hashlib.sha256(output.read_bytes()).hexdigest(),
    output=str(output)), indent=2))
