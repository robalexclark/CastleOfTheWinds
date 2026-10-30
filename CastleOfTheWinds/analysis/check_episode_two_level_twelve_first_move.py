"""Capture three native actions from the level-twelve stair entry."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-twelve-transition-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twelve-first-move-oracle.json.gz"

with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))["native"]

source_bytes = SOURCE.read_bytes()
source = json.loads(gzip.decompress(source_bytes))["state"]
data = bytes.fromhex(source["dataSegment"])
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
cpu.mem_write(base, data)
globals_["heap"].clear()
globals_["global_blocks"].clear()
for allocation in source["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    globals_["heap"][handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
for allocation in source["globalAllocations"]:
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    globals_["global_blocks"][allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
globals_["next_handle"] = source["nextHandle"]
globals_["next_pointer"] = source["nextPointer"]
globals_["next_global_handle"][0] = source["nextGlobalHandle"]
globals_["next_global_offset"][0] = source["nextGlobalOffset"]
globals_["next_global_segment"][0] = source["nextGlobalSegment"]

native["start_transition_trace"]()
try:
    native["invoke_player_action"](1)
finally:
    trace = native["stop_transition_trace"]()
native_return = cpu.reg_read(native["UC_X86_REG_AX"])
state = native["capture"]()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](2)
finally:
    continuation_trace = native["stop_transition_trace"]()
continuation_return = cpu.reg_read(native["UC_X86_REG_AX"])
continuation_state = native["capture"]()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](1)
finally:
    continuation2_trace = native["stop_transition_trace"]()
continuation2_return = cpu.reg_read(native["UC_X86_REG_AX"])
continuation2_state = native["capture"]()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](1)
finally:
    continuation3_trace = native["stop_transition_trace"]()
continuation3_return = cpu.reg_read(native["UC_X86_REG_AX"])
continuation3_state = native["capture"]()
result = dict(
    sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
    sourceSha256=native["native"]["SOURCE_HASH"],
    action=1,
    nativeReturn=native_return,
    source=source,
    trace=trace,
    state=state,
    continuation=dict(action=2, nativeReturn=continuation_return, trace=continuation_trace,
                      state=continuation_state),
    continuation2=dict(action=1, nativeReturn=continuation2_return, trace=continuation2_trace,
                       state=continuation2_state),
    continuation3=dict(action=1, nativeReturn=continuation3_return, trace=continuation3_trace,
                       state=continuation3_state),
    limitation="One native level-twelve source state, followed by the captured north/east/north/north action sequence only.",
)
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(
    output=str(OUTPUT),
    compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    resultSha256=state["sha256"],
    actorHandlers=len(trace["handlerCalls"]),
    randomCalls=len(trace["randomCalls"]),
    position=[bytes.fromhex(state["dataSegment"])[0x4e23], bytes.fromhex(state["dataSegment"])[0x4e22]],
    continuationSha256=continuation_state["sha256"],
    continuationHandlers=len(continuation_trace["handlerCalls"]),
    continuationRandomCalls=len(continuation_trace["randomCalls"]),
    continuation2Sha256=continuation2_state["sha256"],
    continuation2Handlers=len(continuation2_trace["handlerCalls"]),
    continuation2RandomCalls=len(continuation2_trace["randomCalls"]),
    continuation3Sha256=continuation3_state["sha256"],
    continuation3Handlers=len(continuation3_trace["handlerCalls"]),
    continuation3RandomCalls=len(continuation3_trace["randomCalls"]),
), indent=2))
