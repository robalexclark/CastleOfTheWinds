"""Capture native Search from the exact level-thirteen 7/8/8 movement state."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-thirteen-third-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-search-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "6f1c62033e0ca7040d2212183d589b7e245d1878b86370f16f479254e1c9d784":
    raise AssertionError("Level-thirteen third-move fixture changed; review Search probe before reuse.")
fixture = json.loads(gzip.decompress(source_bytes))
source = next(branch["state"] for branch in fixture["branches"]
              if (branch["firstAction"], branch["secondAction"], branch["action"], branch["nativeReturn"]) == (7, 8, 8, 1))
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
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
globals_["next_handle"], globals_["next_pointer"] = source["nextHandle"], source["nextPointer"]
globals_["next_global_handle"][0] = source["nextGlobalHandle"]
globals_["next_global_offset"][0] = source["nextGlobalOffset"]
globals_["next_global_segment"][0] = source["nextGlobalSegment"]
episode["reusable_local_blocks"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](42)
finally:
    trace = native["stop_transition_trace"]()
state = native["capture"]()
result = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
              nativeSourceSha256=native["native"]["SOURCE_HASH"], source=source, action=42,
              nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace, state=state,
              limits=["Captures one Search from the exact native 7/8/8 movement output.",
                      "Does not establish later Search or movement routes."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), sha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      nativeReturn=result["nativeReturn"], randomCalls=len(trace["randomCalls"]),
                      handlers=len(trace["handlerCalls"]), position=[bytes.fromhex(state["dataSegment"])[0x4e23],
                      bytes.fromhex(state["dataSegment"])[0x4e22]], digest=state["sha256"]), indent=2))
