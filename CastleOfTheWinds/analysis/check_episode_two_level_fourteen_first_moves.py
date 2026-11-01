"""Explore first movement directions from native level-fourteen construction."""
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
SOURCE = EVIDENCE / "episode-2-level-thirteen-to-fourteen-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-fourteen-first-moves-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))["native"]
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "89fd9b4279fcab28baa6e61291b5843f587485c2c47198d38fb791ae13e9c9c3":
    raise AssertionError("Level-fourteen constructor fixture changed; review this capture before reuse.")
source_fixture = json.loads(gzip.decompress(source_bytes))
source = source_fixture["state"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]


def restore():
    data = bytes.fromhex(source["dataSegment"])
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


results = []
for action in range(1, 9):
    restore()
    before_status_count = len(source["statusCalls"])
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    result = native["capture"]()
    result_data = bytes.fromhex(result["dataSegment"])
    results.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace,
                        state=result, statusDelta=result["statusCalls"][before_status_count:]))

fixture = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
               nativeSourceSha256=native["native"]["SOURCE_HASH"], source=source, actions=results,
               limits=["Each direction starts independently from the exact level-fourteen constructor result.",
                       "Captures only the first action; it does not establish later movement or actor-turn coverage."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      actions=len(results), returns=[result["nativeReturn"] for result in results],
                      positions=[(bytes.fromhex(result["state"]["dataSegment"])[0x4e23],
                                  bytes.fromhex(result["state"]["dataSegment"])[0x4e22]) for result in results],
                      handlerCalls=[len(result["trace"]["handlerCalls"]) for result in results],
                      randomCalls=[len(result["trace"]["randomCalls"]) for result in results]), indent=2))
