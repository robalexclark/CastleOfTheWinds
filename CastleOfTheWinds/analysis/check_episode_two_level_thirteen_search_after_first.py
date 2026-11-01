"""Capture native Search after the captured first level-thirteen movement."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-thirteen-first-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-search-after-first-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "aab9c340010fb1bd511c789da6f8bca1f9e4ca70ccef1227e43932c292160ae9":
    raise AssertionError("Level-thirteen first-move fixture changed; review Search probe before reuse.")
fixture = json.loads(gzip.decompress(source_bytes))
source = next(a["state"] for a in fixture["actions"] if a["action"] == 1)
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
data = bytes.fromhex(source["dataSegment"])
cpu.mem_write(base, data)
globals_["heap"].clear(); globals_["global_blocks"].clear()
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
try: native["invoke_player_action"](42)
finally: trace = native["stop_transition_trace"]()
state = native["capture"]()
result = dict(entry=fixture["source"], sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(), nativeSourceSha256=native["native"]["SOURCE_HASH"], source=source, action=42, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace, state=state, limits=["Captures Search after the exact native first northbound action from the recorded level-thirteen entry.", "Does not establish other Search sources or later movement routes."])
encoded = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(encoded)
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(encoded).hexdigest(), nativeReturn=result["nativeReturn"], position=[bytes.fromhex(state["dataSegment"])[0x4e23],bytes.fromhex(state["dataSegment"])[0x4e22]], randomCalls=len(trace["randomCalls"]), handlers=len(trace["handlerCalls"]), resultSha256=state["sha256"]), indent=2))
