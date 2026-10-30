"""Capture an adjacent species-53 attack through the original C2 Search dispatcher."""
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
OUTPUT = EVIDENCE / "episode-2-generated-common-melee-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
search_hash = hashlib.sha256(SEARCH.read_bytes()).hexdigest()
search_fixture = json.loads(gzip.decompress(SEARCH.read_bytes()))
source = search_fixture["input"]
data = bytearray.fromhex(source["dataSegment"])
allocations = {item["handle"]: bytearray.fromhex(item["hex"]) for item in source["allocations"]}
actor_handle = next(handle for handle, record in allocations.items()
                    if len(record) >= 50 and record[1] == 53)
actor = allocations[actor_handle]
old_x, old_y = actor[23], actor[22]
object_index = data[0x0CF2 + (old_y * 64 + old_x) * 3 + 2]
if object_index == 0 or (actor[10] & 1) == 0:
    raise AssertionError("captured species-53 actor is not active on a map object")
new_x, new_y = 58, 32
old_cell = 0x0CF2 + (old_y * 64 + old_x) * 3
new_cell = 0x0CF2 + (new_y * 64 + new_x) * 3
if data[new_cell] != 1 or data[new_cell + 2] != 0:
    raise AssertionError("adjacent species-53 probe cell is not an empty floor tile")
data[old_cell + 2] = 0
data[new_cell + 2] = object_index
actor[21], actor[22], actor[23] = 0xFF, new_y, new_x
struct.pack_into("<I", actor, 14, 1)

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

creature_segment = segments[15]
handler_calls = []
def capture_handler(uc, address, _size, _user):
    if address != creature_segment["address"] + 0x15B0:
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    words = struct.unpack("<7H", uc.mem_read(base + sp, 14))
    handle = words[6]
    if handle not in heap:
        raise AssertionError(("native common handler received unknown actor handle", handle, words))
    pointer, length = heap[handle]
    record = bytes(uc.mem_read(base + pointer, length))
    handler_calls.append(dict(mode=words[5], handle=handle, species=record[1],
        flags=struct.unpack_from("<H", record, 10)[0], due=struct.unpack_from("<I", record, 14)[0],
        x=record[23], y=record[22], actionCounter=struct.unpack_from("<H", record, 32)[0],
        worldClock=struct.unpack_from("<I", uc.mem_read(base + 0x3D0A, 4))[0]))

attack_calls = []
def capture_attack(uc, address, _size, _user):
    if address != creature_segment["address"] + 0x4204:
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    words = struct.unpack("<5H", uc.mem_read(base + sp, 10))
    charge, descriptor_pointer, record_pointer = words[2:5]
    record = bytes(uc.mem_read(base + record_pointer, 50))
    attack_calls.append(dict(charge=charge, species=record[1], descriptorIndex=record[19],
        descriptor=bytes(uc.mem_read(base + descriptor_pointer, 4)).hex()))

random_calls = []
random_segment = segments[8]
def capture_random(uc, address, _size, _user):
    if address != random_segment["address"] + 0x031A:
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    random_calls.append(dict(bound=struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0],
        state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))

hooks = [cpu.hook_add(UC_HOOK_CODE, capture_handler),
         cpu.hook_add(UC_HOOK_CODE, capture_attack),
         cpu.hook_add(UC_HOOK_CODE, capture_random)]
dispatcher = next(segment for segment in segments
    if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
if sum(segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555") for segment in segments) != 1:
    raise AssertionError("C2 action dispatcher segment is ambiguous")
runtime["status_calls"].clear()
runtime["user_calls"].clear()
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
result = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=search_hash,
    input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=bytes(record).hex())
        for handle, record in sorted(allocations.items())], nextHandle=source["nextHandle"], nextPointer=source["nextPointer"]),
    result=dict(dataSegment=after.hex(), allocations=result_allocations,
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"]),
    handlerCalls=handler_calls, descriptorAttacks=attack_calls, randomCalls=random_calls,
    statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy(),
    instructionSlices={
        "0ed4": dict(segmentIndex=15, offset=0x0ED4, length=0x26E,
            sha256=hashlib.sha256(segments[15]["original"][0x0ED4:0x1142]).hexdigest()),
        "15b0": dict(segmentIndex=15, offset=0x15B0, length=0x3B2,
            sha256=hashlib.sha256(segments[15]["original"][0x15B0:0x1962]).hexdigest()),
        "4204": dict(segmentIndex=15, offset=0x4204, length=0x170,
            sha256=hashlib.sha256(segments[15]["original"][0x4204:0x4374]).hexdigest())},
    limitations=["Runs the original Search dispatcher and mode1 common handler on a captured generated-floor state.",
                 "Only the captured due, adjacent, in-viewport species-53 attack is covered."])
for hook in hooks:
    cpu.hook_del(hook)
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(sourceFixtureSha256=search_hash, handlerCalls=handler_calls,
    descriptorAttacks=attack_calls, randomCalls=random_calls, statusCalls=result["statusCalls"],
    playerHealth=struct.unpack_from("<H", after, 0x4E02)[0],
    resultSha256=hashlib.sha256(after[:0x6000]).hexdigest()), indent=2))
