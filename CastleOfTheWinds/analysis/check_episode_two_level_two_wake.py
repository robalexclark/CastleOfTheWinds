"""Capture the first level-two actor wake and same-tick movement in CASTLE2."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-level2-wake-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
ENTRY_HASH = "7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11"

with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
cpu, heap = n["cpu"], n["heap"]
assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
assert n["level_two_result"]["resultSha256"] == ENTRY_HASH
base = n["DATA_BASE"]
cpu.mem_write(base, n["level_two_data"])
heap.clear()
heap.update(n["level_two_heap"])
for allocation in n["level_two_allocations"]:
    pointer, length = heap[allocation["handle"]]
    cpu.mem_write(base + pointer, bytes.fromhex(allocation["hex"]))
n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
n["story_page_mode"] = False

def capture_allocations():
    return [dict(handle=handle, length=length,
                 hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]

steps = []
entries = {"defaultCreatureHandler": 0x1142, "adjacentActionLoop": 0x4198,
           "descriptorAction": 0x4204, "hitCheck": 0x4374, "ordinaryDamage": 0x440c}
code_base = n["segments"][15]["address"]
call_entries = []
random_entry = n["segments"][8]["address"] + 0x31a
random_return = n["segments"][8]["address"] + 0x35e
random_calls = []
current_step = -1

def trace_entry(_cpu, address, _size, _user):
    offset = address - code_base
    for name, entry in entries.items():
        if offset == entry:
            call_entries[current_step].append(name)

cpu.hook_add(UC_HOOK_CODE, trace_entry)

def trace_random(_cpu, address, _size, _user):
    if address == random_entry:
        sp = _cpu.reg_read(UC_X86_REG_SP)
        ss = _cpu.reg_read(UC_X86_REG_SS)
        stack = ((ss << 4) + sp + 4) & 0xfffff
        bound = struct.unpack("<H", _cpu.mem_read(stack, 2))[0]
        random_calls[current_step].append(dict(input=bytes(_cpu.mem_read(base + 0x4fca, 4)).hex(),
                                               bound=bound, output=None, value=None))
    elif address == random_return:
        call = random_calls[current_step][-1]
        call["output"] = bytes(_cpu.mem_read(base + 0x4fca, 4)).hex()
        call["value"] = _cpu.reg_read(UC_X86_REG_AX) & 0xffff

cpu.hook_add(UC_HOOK_CODE, trace_random)
for index, action in enumerate([1] * 9 + [7] * 9):
    current_step = index
    call_entries.append([])
    random_calls.append([])
    n["user_calls"].clear()
    n["status_calls"].clear()
    n["invoke_transition_action"](action)
    data = bytes(cpu.mem_read(base, 0x10000))
    x, y = data[0x4E23], data[0x4E22]
    expected = (12, 23 - index) if index < 9 else (12 - (index - 8), 15)
    assert (x, y) == expected, (index, (x, y), expected)
    allocations = capture_allocations()
    list_handle = struct.unpack_from("<H", data, 0x4FD2)[0]
    list_record = next(item for item in allocations if item["handle"] == list_handle)
    list_bytes = bytes.fromhex(list_record["hex"])
    actors = []
    for offset in range(struct.unpack_from("<H", list_bytes)[0]):
        handle = struct.unpack_from("<H", list_bytes, 4 + offset * 2)[0]
        record = next(item for item in allocations if item["handle"] == handle)
        actors.append(dict(handle=handle, record=record["hex"]))
    steps.append(dict(action=action, nativeReturn=cpu.reg_read(UC_X86_REG_AX), position=[x, y],
                      clock=data[0x3D0A:0x3D0E].hex(), random=data[0x4FCA:0x4FCE].hex(),
                      mapSha256=hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
                      dataSegmentSha256=hashlib.sha256(data).hexdigest(), dataSegment=data.hex(),
                      actors=actors, allocations=allocations, callEntries=call_entries[index],
                      rngCalls=random_calls[index],
                      userCalls=n["user_calls"].copy(), statusCalls=n["status_calls"].copy()))

final = steps[-1]
actor = bytes.fromhex(final["actors"][0]["record"])
assert actor[1] == 19 and actor[10] == 0x0F and (actor[23], actor[22]) == (2, 14)
assert (actor[25], actor[24]) == (3, 15) and final["nativeReturn"] == 0
assert [call["name"] for call in final["userCalls"]].count("PEEKMESSAGE") == 2
assert all(call["result"] == 0 for call in final["userCalls"] if call["name"] == "PEEKMESSAGE")
assert not final["statusCalls"]
assert all(not calls for calls in random_calls[:16])
assert random_calls[16] == [dict(input="6b17dc22", bound=2, output="b02fda2e", value=0)]
assert random_calls[17] == [dict(input="b02fda2e", bound=2, output="f11fd4c8", value=1)]

instruction_slices = {
    "episodeTwoRandom": (8, 0x031a, 0x47), "creatureDispatcher": (15, 0x0ED4, 342),
    "defaultCreatureHandler": (15, 0x1142, 665), "followPlayer": (15, 0x3724, 43),
    "positionTowardTarget": (15, 0x3794, 493), "validateMove": (15, 0x3CDA, 303),
    "relocateCreature": (15, 0x3ABE, 538),
}
slices = {name: dict(segmentIndex=segment, offset=offset, length=length,
                     sha256=hashlib.sha256(n["segments"][segment]["original"][offset:offset + length]).hexdigest())
          for name, (segment, offset, length) in instruction_slices.items()}
digest = hashlib.sha256()
digest.update(bytes.fromhex(ENTRY_HASH))
for step in steps:
    digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    digest.update(bytes.fromhex(step["dataSegmentSha256"]))
    digest.update(json.dumps(step["callEntries"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["rngCalls"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["statusCalls"], separators=(",", ":")).encode())
    for item in step["actors"]:
        digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))

result = dict(sourceSha256=SOURCE_HASH, levelTwoEntryResultSha256=ENTRY_HASH,
              actions=[step["action"] for step in steps], steps=steps,
              instructionSlices=slices, resultSha256=digest.hexdigest(),
              emulator="Unicorn executes the original C2 movement, scheduler, creature dispatcher and default species-19 handler. PEEKMESSAGE returns false because the scripted trace injects no Win16 queue messages; RNG is seeded at entry and advanced normally.",
              limitations=["Captures the native first species-19 wake and movement to adjacency. Managed integration is exercised separately; other wake seeds, later turns, and presentation remain unrecovered."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, indent=2)
    output.write("\n")
print(json.dumps(dict(steps=len(steps), finalPosition=final["position"],
                      nativeReturn=final["nativeReturn"], actor=final["actors"][0],
                      callEntries=final["callEntries"],
                      rngCalls=random_calls[16:],
                      peekMessageCalls=sum(call["name"] == "PEEKMESSAGE" for call in final["userCalls"]),
                      resultSha256=result["resultSha256"], output=str(OUTPUT)), indent=2))
