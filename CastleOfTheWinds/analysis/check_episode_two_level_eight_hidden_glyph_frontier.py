"""Capture the level-eight hidden-glyph crossing and its next movement frontier."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path
from unicorn.x86_const import (
    UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP,
    UC_X86_REG_SP, UC_X86_REG_SS,
)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-transition-episode-2.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-eight-hidden-glyph-frontier-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
source = parent["level8Descent"]["hiddenDoorAttempt"]["state"]

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = harness["native"]
globals_ = native["globals_"]
cpu, base, segments = native["cpu"], native["base"], native["segments"]

def restore(state):
    data = bytes.fromhex(state["dataSegment"])
    cpu.mem_write(base, data)
    globals_["heap"].clear()
    globals_["global_blocks"].clear()
    for allocation in state["allocations"]:
        handle = allocation["handle"]
        pointer = struct.unpack_from("<H", data, handle)[0]
        raw = bytes.fromhex(allocation["hex"])
        globals_["heap"][handle] = pointer, len(raw)
        cpu.mem_write(base + pointer, raw)
    for allocation in state.get("globalAllocations", []):
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        globals_["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    globals_["next_handle"], globals_["next_pointer"] = state["nextHandle"], state["nextPointer"]
    for name, key in (("next_global_handle", "nextGlobalHandle"),
                      ("next_global_offset", "nextGlobalOffset"),
                      ("next_global_segment", "nextGlobalSegment")):
        if key in state:
            globals_[name][0] = state[key]
    harness["reusable_local_blocks"].clear()
    if native["capture"]()["sha256"] != state["sha256"]:
        raise RuntimeError("Restored level-eight source differs from the captured state.")

dispatcher = next(segment for segment in segments
                  if segment["original"][0x04a4:0x04a9] == bytes.fromhex("1e58904555"))
def invoke_dispatcher(action):
    stack = 0xC000
    selector = segments[7]["address"] >> 4
    cpu.mem_write(base + stack, struct.pack("<HHH", 0x2F00, selector, action))
    for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, stack - 0x200), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(dispatcher["address"] + 0x04A4, 0, count=30_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) != (
            selector, 0x2F00, stack + 6):
        raise RuntimeError(f"Native C2 action{action} did not return through the dispatcher sentinel.")

def capture_action(action):
    globals_["status_calls"].clear()
    globals_["user_calls"].clear()
    native["start_transition_trace"]()
    invoke_dispatcher(action)
    trace = native["stop_transition_trace"]()
    return dict(action=action, trace=trace, state=native["capture"]())

restore(source)
entry_source = native["capture"]()
entry = capture_action(1)
branches = []
for action in range(1, 9):
    restore(entry["state"])
    branches.append(capture_action(action))
north_source = branches[0]["state"]
north_continuation = []
for action in range(1, 9):
    restore(north_source)
    north_continuation.append(capture_action(action))
far_north_source = north_continuation[0]["state"]
far_north_continuation = []
for action in range(1, 9):
    restore(far_north_source)
    far_north_continuation.append(capture_action(action))
final_north_source = far_north_continuation[0]["state"]
final_north_continuation = []
for action in range(1, 9):
    restore(final_north_source)
    final_north_continuation.append(capture_action(action))
next_north_source = final_north_continuation[0]["state"]
next_north_continuation = []
for action in range(1, 9):
    restore(next_north_source)
    next_north_continuation.append(capture_action(action))
top_north_source = next_north_continuation[0]["state"]
top_north_continuation = []
for action in range(1, 9):
    restore(top_north_source)
    top_north_continuation.append(capture_action(action))
result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
              parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              parentResultSha256=parent["resultSha256"], sourceStateSha256=entry_source["sha256"],
              entry=dict(sourceSha256=entry_source["sha256"], **entry), branches=branches,
              northContinuationSourceSha256=north_source["sha256"], northContinuation=north_continuation,
              farNorthContinuationSourceSha256=far_north_source["sha256"],
              farNorthContinuation=far_north_continuation,
              finalNorthContinuationSourceSha256=final_north_source["sha256"],
              finalNorthContinuation=final_north_continuation,
              nextNorthContinuationSourceSha256=next_north_source["sha256"],
              nextNorthContinuation=next_north_continuation,
              topNorthContinuationSourceSha256=top_north_source["sha256"],
              topNorthContinuation=top_north_continuation,
              limitation="The native level-eight kind-17 hidden-glyph crossing and all eight next direction outcomes from its exact post-trap state.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      branches=len(branches), northContinuation=len(north_continuation),
                      farNorthContinuation=len(far_north_continuation),
                      finalNorthContinuation=len(final_north_continuation),
                      nextNorthContinuation=len(next_north_continuation),
                      topNorthContinuation=len(top_north_continuation)), indent=2))
