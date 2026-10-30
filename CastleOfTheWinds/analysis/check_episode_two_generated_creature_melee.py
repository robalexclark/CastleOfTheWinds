"""Capture the original C2 generated-floor descriptor attack loop for species 53."""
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
                               UC_X86_REG_IP, UC_X86_REG_SI, UC_X86_REG_SP,
                               UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-generated-search-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-creature-melee-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
native = harness["native"]
runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
fixture = json.loads(gzip.decompress(SOURCE.read_bytes()))["input"]
data = bytearray.fromhex(fixture["dataSegment"])
allocations = {item["handle"]: bytes.fromhex(item["hex"]) for item in fixture["allocations"]}

cpu.mem_write(base, bytes(0x10000))
cpu.mem_write(base, bytes(data))
heap = runtime["heap"]
heap.clear()
for handle, raw in allocations.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    if pointer == 0 or pointer + len(raw) > 0x10000:
        raise AssertionError(("invalid C2 generated-floor actor allocation", handle, pointer, len(raw)))
    heap[handle] = (pointer, len(raw))
    cpu.mem_write(base + pointer, raw)
runtime["next_handle"], runtime["next_pointer"] = fixture["nextHandle"], fixture["nextPointer"]

actor_handle = next(handle for handle, raw in allocations.items()
                    if len(raw) >= 50 and raw[1] == 53 and raw[18] == 4)
actor = bytearray(allocations[actor_handle])
actor_pointer = struct.unpack_from("<H", data, actor_handle)[0]
actor[19] = 0
actor[20] = 2
struct.pack_into("<I", actor, 14, 1)
struct.pack_into("<H", data, 0x4E02, 100)
data[0x4FCE] = 0
cpu.mem_write(base, bytes(data))
cpu.mem_write(base + actor_pointer, bytes(actor))
allocations[actor_handle] = bytes(actor)

attacks = []
def capture_attack(uc, address, _size, _user):
    if address != segments[15]["address"] + 0x4204:
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    charge, descriptor_pointer, record_pointer = struct.unpack("<3H", uc.mem_read(base + sp + 4, 6))
    record = bytes(uc.mem_read(base + record_pointer, 50))
    index = record[19]
    attacks.append(dict(charge=charge, species=record[1], descriptorIndex=index,
                        descriptor=bytes(uc.mem_read(base + descriptor_pointer, 4)).hex()))

random_calls = []
def capture_random(uc, address, _size, _user):
    if address != segments[8]["address"] + 0x031A:
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    random_calls.append(dict(bound=struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0],
                              state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))

attack_hook = cpu.hook_add(UC_HOOK_CODE, capture_attack)
random_hook = cpu.hook_add(UC_HOOK_CODE, capture_random)
runtime["status_calls"].clear()

stack = 0xA000
cpu.mem_write(base + stack, struct.pack("<3H", 0xFFF0, 0xD000, actor_pointer))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB000), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x4198, 0xDFFF0, count=5_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
        0xD000, 0xFFF0, stack + 6):
    raise AssertionError("Native C2 generated-floor attack loop did not return to its sentinel")

result_data = bytes(cpu.mem_read(base, 0x10000))
result_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for handle, (pointer, length) in sorted(heap.items())]
result = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
    input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(raw), hex=raw.hex())
               for handle, raw in sorted(allocations.items())],
               nextHandle=fixture["nextHandle"], nextPointer=fixture["nextPointer"]),
    result=dict(dataSegment=result_data.hex(), allocations=result_allocations,
                nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                statusCalls=runtime["status_calls"].copy(), randomCalls=random_calls),
    actorHandle=actor_handle, descriptorAttacks=attacks,
    instructionSlices={
        "4198": dict(segmentIndex=15, offset=0x4198, length=0x6a,
            sha256=hashlib.sha256(segments[15]["original"][0x4198:0x4202]).hexdigest()),
        "4204": dict(segmentIndex=15, offset=0x4204, length=0x170,
            sha256=hashlib.sha256(segments[15]["original"][0x4204:0x4374]).hexdigest()),
        "0e48": dict(segmentIndex=2, offset=0x0E48, length=0x26e,
            sha256=hashlib.sha256(segments[2]["original"][0x0E48:0x10B6]).hexdigest())},
    limitations=["This fixture executes the native descriptor loop from a captured level-five actor record.",
                 "It does not claim wake, visibility, scheduling, or species-53 creation behavior."])
result["descriptorAttacks"] = attacks.copy()
result["result"]["randomCalls"] = random_calls.copy()

# Replay descriptor zero from the same captured species-53 record. It has two repeats.
repeat_data = bytearray.fromhex(fixture["dataSegment"])
repeat_allocations = {item["handle"]: bytearray.fromhex(item["hex"])
                      for item in fixture["allocations"]}
repeat_actor = repeat_allocations[actor_handle]
repeat_actor[19], repeat_actor[20] = 3, 1
struct.pack_into("<I", repeat_actor, 14, 1)
struct.pack_into("<H", repeat_data, 0x4E02, 100)
repeat_data[0x4FCE] = 0
repeat_pointer = struct.unpack_from("<H", repeat_data, actor_handle)[0]
cpu.mem_write(base, bytes(0x10000))
cpu.mem_write(base, bytes(repeat_data))
heap.clear()
for handle, raw in repeat_allocations.items():
    pointer = struct.unpack_from("<H", repeat_data, handle)[0]
    heap[handle] = (pointer, len(raw))
    cpu.mem_write(base + pointer, bytes(raw))
runtime["next_handle"], runtime["next_pointer"] = fixture["nextHandle"], fixture["nextPointer"]
cpu.mem_write(base + repeat_pointer, bytes(repeat_actor))
attacks.clear()
random_calls.clear()
runtime["status_calls"].clear()
cpu.mem_write(base + stack, struct.pack("<3H", 0xFFF0, 0xD000, repeat_pointer))
for register, value in ((UC_X86_REG_CS, segments[15]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xB000), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[15]["address"] + 0x4198, 0xDFFF0, count=5_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
        0xD000, 0xFFF0, stack + 6):
    raise AssertionError("Native C2 repeated generated-floor attack did not return to its sentinel")
repeat_result_data = bytes(cpu.mem_read(base, 0x10000))
repeat_result_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
    for handle, (pointer, length) in sorted(heap.items())]
result["repeatCase"] = dict(
    input=dict(dataSegment=bytes(repeat_data).hex(), actorHandle=actor_handle,
               actor=bytes(repeat_actor).hex()),
    descriptorAttacks=attacks.copy(),
    result=dict(dataSegment=repeat_result_data.hex(), allocations=repeat_result_allocations,
                randomCalls=random_calls.copy(), statusCalls=runtime["status_calls"].copy()))
cpu.hook_del(attack_hook)
cpu.hook_del(random_hook)
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(actorHandle=actor_handle, attacks=attacks,
    randomCalls=result["repeatCase"]["result"]["randomCalls"],
    statusCalls=result["repeatCase"]["result"]["statusCalls"],
    repeatResultSha256=hashlib.sha256(repeat_result_data).hexdigest(),
    resultSha256=hashlib.sha256(result_data).hexdigest()), indent=2))
