"""Capture every second direction from each native first-move state on level fourteen."""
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
SOURCE = EVIDENCE / "episode-2-level-fourteen-first-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-fourteen-second-moves-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "6eddffbf10dc79e5d79c06b5da07c260b4a363e6dc29ab96c38d982ebdc32a72":
    raise AssertionError("Level-fourteen first-move fixture changed; review this probe before reuse.")
first = json.loads(gzip.decompress(source_bytes))
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]


def restore(saved):
    data = bytes.fromhex(saved["dataSegment"])
    cpu.mem_write(base, data)
    globals_["heap"].clear()
    globals_["global_blocks"].clear()
    for allocation in saved["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        globals_["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    for allocation in saved["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        globals_["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    globals_["next_handle"] = saved["nextHandle"]
    globals_["next_pointer"] = saved["nextPointer"]
    globals_["next_global_handle"][0] = saved["nextGlobalHandle"]
    globals_["next_global_offset"][0] = saved["nextGlobalOffset"]
    globals_["next_global_segment"][0] = saved["nextGlobalSegment"]
    episode["reusable_local_blocks"].clear()


branches = []
source_data = bytes.fromhex(first["source"]["dataSegment"])
for parent in first["actions"]:
    first_state = parent["state"]
    first_data = bytes.fromhex(first_state["dataSegment"])
    if (first_data[0x4e22], first_data[0x4e23]) == (source_data[0x4e22], source_data[0x4e23]): continue
    first_action = parent["action"]
    for action in range(1, 9):
        restore(first_state)
        globals_["status_calls"].clear()
        globals_["user_calls"].clear()
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            trace = native["stop_transition_trace"]()
        state = native["capture"]()
        state_data = bytes.fromhex(state["dataSegment"])
        native_moved = (state_data[0x4e22], state_data[0x4e23]) != (bytes.fromhex(first_state["dataSegment"])[0x4e22], bytes.fromhex(first_state["dataSegment"])[0x4e23])
        branches.append(dict(firstAction=first_action, action=action, source=first_state, nativeMoved=native_moved,
                             nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace, state=state,
                             statusDelta=state["statusCalls"]))

fixture = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
               nativeSourceSha256=native["native"]["SOURCE_HASH"], branches=branches,
               limits=["Captures all 16 second actions from the two moved exact first-move outputs.",
                       "Does not establish third or later movement actions."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      branches=len(branches), moved=sum(branch["nativeMoved"] for branch in branches),
                      blocked=sum(not branch["nativeMoved"] for branch in branches),
                      randomCalls=sorted({len(branch["trace"]["randomCalls"]) for branch in branches}),
                      handlerCalls=sorted({len(branch["trace"]["handlerCalls"]) for branch in branches})), indent=2))
