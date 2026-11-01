"""Capture all native movement directions from the alternate level-thirteen Search result."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-thirteen-search-after-first-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-search-after-first-moves-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "7aec529e53627db09929b066e99355984d35eb3d63a35ddd194d6070ad464da0":
    raise AssertionError("Alternate level-thirteen Search fixture changed; review movement probe before reuse.")
fixture = json.loads(gzip.decompress(source_bytes))
source = fixture["state"]
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]

def restore():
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
branches = []
for action in range(1, 9):
    restore()
    native["start_transition_trace"]()
    try: native["invoke_player_action"](action)
    finally: trace = native["stop_transition_trace"]()
    state = native["capture"]()
    data = bytes.fromhex(state["dataSegment"])
    branches.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace, state=state, position=[data[0x4e23],data[0x4e22]]))
result = dict(sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(), nativeSourceSha256=native["native"]["SOURCE_HASH"], source=source, branches=branches, limits=["Captures all eight directions from the exact alternate Search result.","Does not establish subsequent movement from moved outputs."])
encoded = gzip.compress(json.dumps(result,separators=(",", ":")).encode(),compresslevel=9,mtime=0)
OUTPUT.write_bytes(encoded)
print(json.dumps(dict(output=str(OUTPUT),compressedSha256=hashlib.sha256(encoded).hexdigest(),returns=[b["nativeReturn"] for b in branches],positions=[b["position"] for b in branches],handlers=[len(b["trace"]["handlerCalls"]) for b in branches]),indent=2))
