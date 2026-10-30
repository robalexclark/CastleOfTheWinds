"""Capture an original generated-floor Gelatinous Glob paralysis turn."""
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
source_path = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261024.json.gz"
source_bytes = source_path.read_bytes()
source = json.loads(gzip.decompress(source_bytes))
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
data = bytearray.fromhex(source["dataSegment"])
allocations = {item["handle"]: bytearray.fromhex(item["hex"]) for item in source["allocations"]}
glob_handle = next(handle for handle, record in allocations.items()
                  if len(record) == 38 and record[1] == 66 and
                  struct.unpack_from("<H", record, 28)[0] == handle)
glob = allocations[glob_handle]
glob_x, glob_y = glob[23], glob[22]
cell = 0x0CF2 + (glob_y * 64 + glob_x) * 3
object_index = data[cell + 2]
object_handle = struct.unpack_from("<H", data, 0x4A66 + object_index * 2)[0]
object_record = allocations[object_handle]
if object_index == 0 or len(object_record) != 8 or struct.unpack_from("<H", object_record, 2)[0] != 0:
    raise AssertionError("fixture Glob must stand on a native map object with an empty floor list")

# Keep the native constructor record and map-object link; select an adjacent open player cell.
player_x, player_y = glob_x + 1, glob_y
player_cell = 0x0CF2 + (player_y * 64 + player_x) * 3
if data[player_cell] != 1 or data[player_cell + 2] != 0:
    raise AssertionError("captured Glob has no adjacent empty floor cell")
data[0x4E23], data[0x4E22] = player_x, player_y
now = struct.unpack_from("<I", glob, 14)[0] + 1
struct.pack_into("<I", data, 0x3D0A, now)
struct.pack_into("<I", data, 0x4FCA, 0)
glob[10] = 0x0F

cpu.mem_write(base, bytes(0x10000))
cpu.mem_write(base, bytes(data))
heap = runtime["heap"]
heap.clear()
for handle, record in allocations.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = (pointer, len(record))
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"] = source["allocator"]["nextHandle"]
runtime["next_pointer"] = source["allocator"]["nextPointer"]
pointer = struct.unpack_from("<H", data, glob_handle)[0]

random_calls, descriptor_calls, handlers = [], [], []
def capture(uc, address, _size, _user):
    if address == segments[8]["address"] + 0x031A:
        sp = uc.reg_read(UC_X86_REG_SP)
        random_calls.append(dict(bound=struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0],
                                 before=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))
    if address == segments[15]["address"] + 0x4204:
        sp = uc.reg_read(UC_X86_REG_SP)
        charge, descriptor_pointer, actor_pointer = struct.unpack("<3H", uc.mem_read(base + sp + 4, 6))
        descriptor_calls.append(dict(charge=charge, descriptor=bytes(uc.mem_read(base + descriptor_pointer, 4)).hex(),
                                     actorPointer=actor_pointer))
    for offset in (0x0ED4, 0x200E, 0x4204, 0x440C):
        if address == segments[15]["address"] + offset:
            handlers.append(offset)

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
    raise AssertionError("native generated-floor Glob turn did not return to its sentinel")

result_data = bytes(cpu.mem_read(base, 0x10000))
result_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + address, length)).hex())
    for handle, (address, length) in sorted(heap.items())]
instruction_slices = {}
for name, segment_index, offset, length in (
    ("speciesDispatcher", 15, 0x0ED4, 0x0173),
    ("globHandler", 15, 0x200E, 0x0170),
    ("descriptorExecutor", 15, 0x4204, 0x0170),
    ("paralysisEffect", 15, 0x440C, 0x03F2),
    ("attackTextDispatcher", 2, 0x0E48, 0x026E),
    ("boundedRandom", 8, 0x031A, 0x0040),
):
    code = segments[segment_index]["original"][offset:offset + length]
    instruction_slices[name] = dict(segmentIndex=segment_index, offset=offset, length=length,
                                    sha256=hashlib.sha256(code).hexdigest())
result = dict(sourceSha256=native["SOURCE_HASH"],
    sourceFixture="episode-2-generated-level-generator-level3-alt-seed-20261024.json.gz",
    sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
    input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=bytes(record).hex())
               for handle, record in sorted(allocations.items())],
               nextHandle=source["allocator"]["nextHandle"], nextPointer=source["allocator"]["nextPointer"],
               globHandle=glob_handle, objectHandle=object_handle, worldClock=now, random=0,
               playerX=player_x, playerY=player_y),
    result=dict(dataSegment=result_data.hex(), allocations=result_allocations,
                nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                randomCalls=random_calls, statusCalls=runtime["status_calls"].copy()),
    enteredOffsets=handlers, descriptorCalls=descriptor_calls, instructionSlices=instruction_slices,
    limitations=["One captured species66 adjacent, due, active mode1 attack with an empty floor list.",
                 "Wake, non-adjacent, RNG miss, floor absorption, and modes0/2/3 remain outside this fixture."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, separators=(",", ":")).encode()).hexdigest()
output = EVIDENCE / "episode-2-glob-paralysis-oracle.json.gz"
output.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(glob=hex(glob_handle), object=hex(object_handle), position=[glob_x, glob_y],
    enteredOffsets=handlers, descriptorCalls=descriptor_calls, randomCalls=random_calls,
    statusCalls=runtime["status_calls"], resultSha256=result["resultSha256"], output=str(output)), indent=2))
