"""Capture a due, non-adjacent C2 Glob forwarding to the native default handler."""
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
player_x, player_y = glob_x + 5, glob_y
player_cell = 0x0CF2 + (player_y * 64 + player_x) * 3
if data[player_cell] != 1 or data[player_cell + 2] != 0:
    raise AssertionError("captured Glob has no open player cell five tiles away")
data[0x4E23], data[0x4E22] = player_x, player_y
now = struct.unpack_from("<I", glob, 14)[0] + 1
struct.pack_into("<I", data, 0x3D0A, now)
struct.pack_into("<I", data, 0x4FCA, 0x12345678)
glob[10] = 0x0F

cpu.mem_write(base, bytes(data))
heap = runtime["heap"]
heap.clear()
for handle, record in allocations.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = (pointer, len(record))
    cpu.mem_write(base + pointer, bytes(record))
runtime["next_handle"] = source["allocator"]["nextHandle"]
runtime["next_pointer"] = source["allocator"]["nextPointer"]
runtime["status_calls"].clear()

stack = 0xBFF0
cpu.mem_write(base + stack, struct.pack("<7H", 0xFFF0, 0xD000, 0, 0, 0, 1, glob_handle))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x0ED4, 0xDFFF0, count=2_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xD000, 0xFFF0):
    raise AssertionError("native non-adjacent Glob turn did not return to its sentinel")

result_data = bytes(cpu.mem_read(base, 0x10000))
result_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + address, length)).hex())
    for handle, (address, length) in sorted(heap.items())]
instruction_slices = {}
for name, segment_index, offset, length in (
    ("speciesDispatcher", 15, 0x0ED4, 0x0173),
    ("globHandler", 15, 0x200E, 0x0170),
    ("defaultTurn", 15, 0x0874, 0x03E8),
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
               globHandle=glob_handle, globX=glob_x, globY=glob_y, worldClock=now, random=0x12345678,
               playerX=player_x, playerY=player_y),
    result=dict(dataSegment=result_data.hex(), allocations=result_allocations,
                nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                statusCalls=runtime["status_calls"].copy()),
    instructionSlices=instruction_slices,
    limitations=["One awake, due species66 turn five cells from the player; native 0874 executes the captured default movement branch."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, separators=(",", ":")).encode()).hexdigest()
output = EVIDENCE / "episode-2-glob-distance-fallback-oracle.json.gz"
output.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(glob=hex(glob_handle), position=[glob_x, glob_y], player=[player_x, player_y],
    now=now, resultSha256=result["resultSha256"], output=str(output)), indent=2))
