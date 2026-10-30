"""Capture every second direction from each native first-move state on level thirteen."""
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
SOURCE = EVIDENCE / "episode-2-level-thirteen-first-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-second-moves-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "aab9c340010fb1bd511c789da6f8bca1f9e4ca70ccef1227e43932c292160ae9":
    raise AssertionError("Level-thirteen first-move fixture changed; review this probe before reuse.")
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
for parent in first["actions"]:
    first_action = parent["action"]
    first_state = parent["state"]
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
        branches.append(dict(firstAction=first_action, action=action,
                             nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace, state=state,
                             statusDelta=state["statusCalls"]))

fixture = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
               nativeSourceSha256=native["native"]["SOURCE_HASH"], branches=branches,
               limits=["Captures all 64 second actions from the eight exact first-move outputs.",
                       "Does not establish third or later movement actions."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      branches=len(branches), moved=sum(branch["nativeReturn"] == 1 for branch in branches),
                      blocked=sum(branch["nativeReturn"] != 1 for branch in branches),
                      randomCalls=sorted({len(branch["trace"]["randomCalls"]) for branch in branches}),
                      handlerCalls=sorted({len(branch["trace"]["handlerCalls"]) for branch in branches})), indent=2))
