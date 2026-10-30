"""Capture a full generated-floor player move that schedules a Glob paralysis turn."""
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
SOURCE = EVIDENCE / "episode-2-glob-paralysis-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-glob-player-move-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
source = json.loads(gzip.decompress(source_bytes))
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
data = bytearray.fromhex(source["input"]["dataSegment"])
allocations = {item["handle"]: bytes.fromhex(item["hex"]) for item in source["input"]["allocations"]}
glob_handle = source["input"]["globHandle"]
glob = allocations[glob_handle]
assert struct.unpack_from("<I", data, 0x3D0A)[0] == struct.unpack_from("<I", glob, 14)[0] + 1
destination = 0x0CF2 + ((data[0x4E22] - 1) * 64 + data[0x4E23]) * 3
assert data[destination] == 1 and data[destination + 2] == 0

heap = runtime["heap"]
heap.clear()
for handle, record in allocations.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = (pointer, len(record))
    cpu.mem_write(base + pointer, record)
cpu.mem_write(base, bytes(data))
runtime["next_handle"] = source["input"]["nextHandle"]
runtime["next_pointer"] = source["input"]["nextPointer"]
creatures = segments[15]
map_reveal = segments[17]
entered = []
map_reveal_calls = []
random_calls = []
descriptor_calls = []
current_species = [None]

def capture(uc, address, _size, _user):
    if address == map_reveal["address"] + 0x17AC:
        map_reveal_calls.append(0x17AC)
    offset = address - creatures["address"]
    if offset == 0x0ED4:
        sp = uc.reg_read(UC_X86_REG_SP)
        handle = struct.unpack("<7H", uc.mem_read(base + sp, 14))[6]
        pointer, length = heap[handle]
        current_species[0] = bytes(uc.mem_read(base + pointer, length))[1]
    if current_species[0] == 66 and offset in (0x0ED4, 0x200E, 0x4204, 0x440C):
        entered.append(offset)
    if address == segments[8]["address"] + 0x031A:
        sp = uc.reg_read(UC_X86_REG_SP)
        if current_species[0] == 66:
            random_calls.append(struct.unpack_from("<H", uc.mem_read(base + sp + 4, 2))[0])
    if current_species[0] == 66 and address == creatures["address"] + 0x4204:
        sp = uc.reg_read(UC_X86_REG_SP)
        charge, descriptor, _actor = struct.unpack("<3H", uc.mem_read(base + sp + 4, 6))
        descriptor_calls.append(dict(charge=charge, descriptor=bytes(uc.mem_read(base + descriptor, 4)).hex()))

cpu.hook_add(UC_HOOK_CODE, capture)
runtime["status_calls"].clear()
runtime["user_calls"].clear()
stack, world_stop = 0xE000, 0x2F00
selector = segments[7]["address"] >> 4
cpu.mem_write(base + stack, struct.pack("<HHH", world_stop, selector, 1))
for register, value in ((UC_X86_REG_CS, segments[5]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, stack + 0x800), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[5]["address"], 0, count=3_000_000)
assert cpu.reg_read(UC_X86_REG_CS) == selector
assert cpu.reg_read(UC_X86_REG_IP) == world_stop and cpu.reg_read(UC_X86_REG_SP) == stack + 6

result_data = bytes(cpu.mem_read(base, 0x10000))
result_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for handle, (pointer, length) in sorted(heap.items())]
assert entered == [0x0ED4, 0x200E, 0x4204, 0x440C], entered
assert map_reveal_calls == [0x17AC], map_reveal_calls
assert descriptor_calls == [dict(charge=1, descriptor="01420001")], descriptor_calls
assert random_calls == [3, 100], random_calls
assert [call[1] for call in runtime["status_calls"]] == [
    "The Gelatinous Glob paralyzes you!", "You can't move!"]

slices = {
    "playerAction": (5, 0x0000, 0x03E0),
    "timeAndScheduler": (8, 0x0BB6, 0x039C),
    "roomReveal": (17, 0x17AC, 0x0280),
    "speciesDispatcher": (15, 0x0ED4, 0x0173),
    "globHandler": (15, 0x200E, 0x0170),
    "descriptorExecutor": (15, 0x4204, 0x0170),
    "paralysisEffect": (15, 0x440C, 0x03F2),
    "boundedRandom": (8, 0x031A, 0x0040),
}
instruction_slices = {name: dict(segmentIndex=index, offset=offset, length=length,
    sha256=hashlib.sha256(segments[index]["original"][offset:offset + length]).hexdigest())
    for name, (index, offset, length) in slices.items()}
result = dict(sourceSha256=native["SOURCE_HASH"],
    sourceFixture="episode-2-glob-paralysis-oracle.json.gz",
    sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(), action=1,
    input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=record.hex())
        for handle, record in sorted(allocations.items())], nextHandle=source["input"]["nextHandle"],
        nextPointer=source["input"]["nextPointer"]),
    result=dict(dataSegment=result_data.hex(), allocations=result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
        statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy()),
    enteredOffsets=entered, mapRevealCalls=map_reveal_calls, randomBounds=random_calls,
    descriptorCalls=descriptor_calls,
    instructionSlices=instruction_slices,
    limitations=["One native north move from the captured adjacent player tile; no later queued-action timer is run."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(output=str(OUTPUT), enteredOffsets=entered, mapRevealCalls=map_reveal_calls,
    randomBounds=random_calls,
    descriptorCalls=descriptor_calls, statuses=runtime["status_calls"],
    resultSha256=result["resultSha256"], fixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest()), indent=2))
