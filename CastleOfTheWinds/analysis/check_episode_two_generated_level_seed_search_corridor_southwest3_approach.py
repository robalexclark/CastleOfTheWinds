"""Capture native action-five and action-six responses from the southwest3 action-seven frontier."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import (
    UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
    UC_X86_REG_SP, UC_X86_REG_SS,
)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level-seed-search-corridor-southwest3-frontier-20261028-oracle.json.gz"
PARENT_HASH = "b002bb8ea5d5f643e9b6414bd5728ce08984fd87b43367ee0bce2bf9eadac17c"
PARENT_RESULT_HASH = "5ce7ebaa4d411e4c4a87663c4b11e508ad8299d6060ecbe78f8d4e7c26d90e8b"
OUTPUT = EVIDENCE / "episode-2-generated-level-seed-search-corridor-southwest3-approach-frontier-20261029-oracle.json.gz"
TRANSITION_FILES = [EVIDENCE / name for name in (
    "episode-2-generated-level-transition-oracle.json.gz",
    "episode-2-generated-teleport-scroll-oracle.json.gz")]
saved = {path: path.read_bytes() for path in TRANSITION_FILES if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

if hashlib.sha256(PARENT.read_bytes()).hexdigest() != PARENT_HASH:
    raise AssertionError("The pinned southwest3 frontier changed; review this continuation before reuse.")
parent = json.loads(gzip.decompress(PARENT.read_bytes()))
if parent["resultSha256"] != PARENT_RESULT_HASH:
    raise AssertionError("The southwest3 frontier result changed; review this continuation before reuse.")
source = next(branch for branch in parent["branches"] if branch["action"] == 7)
native = harness["native"]
cpu, base = native["cpu"], native["DATA_BASE"]
runtime = native["hook"].__globals__
segments = runtime["segments"]
dispatcher = next(segment for segment in segments
                  if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
traces = []
for action in (5, 6):
    data = bytes.fromhex(source["dataSegment"])
    cpu.mem_write(base, bytes(0x10000))
    cpu.mem_write(base, data)
    heap = runtime["heap"]
    heap.clear()
    for item in source["allocations"]:
        handle, raw = item["handle"], bytes.fromhex(item["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        if pointer == 0 or len(raw) != item["length"]:
            raise AssertionError(f"Invalid source allocation {handle:#06x}.")
        heap[handle] = pointer, len(raw)
        cpu.mem_write(base + pointer, raw)
    runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()

    minimum_sp = [0xFFFF]
    def track_stack(uc, _address, _size, _user):
        minimum_sp[0] = min(minimum_sp[0], uc.reg_read(UC_X86_REG_SP))

    stack_hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
    try:
        stack = 0xAFFA
        cpu.mem_write(base + stack, struct.pack("<HHH", 0xFFF0, 0xD000, action))
        for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
            cpu.reg_write(register, value)
        cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
    finally:
        cpu.hook_del(stack_hook)

    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_SP)) != (0xD000, 0xB000):
        raise AssertionError("Native user-action dispatcher did not return through the captured far frame.")
    after = bytes(cpu.mem_read(base, 0x10000))
    if struct.unpack_from("<h", after, 0x4E02)[0] != -1:
        raise AssertionError(f"The captured action{action} dragon response did not leave native player health at -1.")
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                  for handle, (pointer, length) in sorted(heap.items())]
    gameplay = after[:0x6000] + after[0x7000:minimum_sp[0]] + after[0xB000:0xD000]
    trace = dict(action=action, nativeReturn=cpu.reg_read(UC_X86_REG_AX), dataSegment=after.hex(),
                 allocations=allocations, nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                 statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy(),
                 minimumStackPointer=minimum_sp[0],
                 gameplayDataSha256=hashlib.sha256(gameplay).hexdigest())
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append((trace, after))

traces.sort(key=lambda pair: pair[0]["action"])
fixture_traces = [trace for trace, _after in traces]
fixture = dict(sourceSha256=parent["sourceSha256"], parentFixtureSha256=PARENT_HASH,
               parentResultSha256=PARENT_RESULT_HASH,
               route=dict(source=source, action7=7), branches=fixture_traces,
               limitations=["Native actions5 and6 follow the exact southwest3 action7 branch and its unforced RNG state.",
                            "Gameplay comparison excludes only measured SS=DS native stack scratch.",
                            "These two lethal actor-response branches do not establish general dragon combat or route reachability."])
fixture["resultSha256"] = hashlib.sha256(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=fixture["resultSha256"], traces=[dict(action=trace["action"],
                      resultSha256=trace["resultSha256"], position=[after[0x4E23], after[0x4E22]],
                      health=struct.unpack_from("<h", after, 0x4E02)[0],
                      messages=[call[1] for call in trace["statusCalls"]], minimumStackPointer=trace["minimumStackPointer"])
                      for trace, after in traces]), indent=2))
