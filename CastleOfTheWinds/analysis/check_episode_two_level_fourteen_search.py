"""Capture native Search from the exact eighth-frontier level-fourteen state."""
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
SOURCE = EVIDENCE / "episode-2-level-fourteen-eighth-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-fourteen-search-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "102d7167e7ffbb34533faded9df2ae8412d27ab7da830317c83eedfef4c18d2b":
    raise AssertionError("Level-fourteen eighth-move fixture changed; review this Search capture before reuse.")
fixture = json.loads(gzip.decompress(source_bytes))
parent = next(branch for branch in fixture["branches"] if branch["nativeMoved"])
source = parent["state"]
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
data = bytes.fromhex(source["dataSegment"])
if (data[0x4e22], data[0x4e23]) != (44, 15):
    raise AssertionError("Selected eighth-frontier result is not the recorded Search position.")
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
globals_["next_handle"], globals_["next_pointer"] = source["nextHandle"], source["nextPointer"]
globals_["next_global_handle"][0] = source["nextGlobalHandle"]
globals_["next_global_offset"][0] = source["nextGlobalOffset"]
globals_["next_global_segment"][0] = source["nextGlobalSegment"]
episode["reusable_local_blocks"].clear()
globals_["status_calls"].clear()
globals_["user_calls"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](42)
finally:
    trace = native["stop_transition_trace"]()
state = native["capture"]()
result = dict(sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
              nativeSourceSha256=native["native"]["SOURCE_HASH"], source=source, action=42,
              nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace, state=state,
              statusDelta=state["statusCalls"],
              limits=["Captures Search from the exact eighth-frontier result at (44,15).",
                      "Other level-fourteen Search inputs remain unverified."])
encoded = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(encoded)
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(encoded).hexdigest(),
                      nativeReturn=result["nativeReturn"], messages=state["statusCalls"],
                      randomCalls=len(trace["randomCalls"]), handlers=len(trace["handlerCalls"]),
                      resultSha256=state["sha256"]), indent=2))
