"""Capture the exact cached level-six return from the level-seven southwest stair route."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-southwest-search-followup-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-southwest-return-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native, cpu = harness["native"], harness["native"]["cpu"]
g, base = native["globals_"], native["base"]

# Restore the native door-entry capture, then replay the evidenced southwest stair route.
state = parent["doorEntry"]["state"]
data = bytes.fromhex(state["dataSegment"])
cpu.mem_write(base, data)
g["heap"].clear(); g["global_blocks"].clear()
for item in state["allocations"]:
    handle, record = item["handle"], bytes.fromhex(item["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    g["heap"][handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
for item in state.get("globalAllocations", []):
    block = {key: item[key] for key in ("offset", "length", "segment")}
    g["global_blocks"][item["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(item["hex"]))
g["next_handle"], g["next_pointer"] = state["nextHandle"], state["nextPointer"]
for name, key in (("next_global_handle", "nextGlobalHandle"), ("next_global_offset", "nextGlobalOffset"),
                  ("next_global_segment", "nextGlobalSegment")):
    if key in state: g[name][0] = state[key]
harness["reusable_local_blocks"].clear()
if native["capture"]()["sha256"] != state["sha256"]:
    raise RuntimeError("Restored native southwest door-entry state differs.")

route = [1, 1, 1, 1, 1, 1, 1, 2, 3, 3, 3, 3, 3, 3, 2, 2, 2, 3]
steps = []
for action in route:
    source = native["capture"]()
    g["status_calls"].clear(); g["user_calls"].clear()
    native["start_transition_trace"]()
    try: native["invoke_player_action"](action)
    finally: trace = native["stop_transition_trace"]()
    steps.append(dict(action=action, sourceSha256=source["sha256"], trace=trace, state=native["capture"]()))
source = native["capture"]()
if (bytes.fromhex(source["dataSegment"])[0x4e23], bytes.fromhex(source["dataSegment"])[0x4e22]) != (59, 32):
    raise RuntimeError("Southwest route no longer reaches level-seven up stair (59,32).")
g["status_calls"].clear(); g["user_calls"].clear()
native["start_transition_trace"]()
try: native["invoke_player_action"](9)
finally: trace = native["stop_transition_trace"]()
returned = native["capture"]()
result = dict(sourceSha256=native["native"]["SOURCE_HASH"], parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              route=route, steps=steps, source=source, trace=trace, returned=returned,
              limitation="Exact 18-action southwest route and cached level-seven-to-six up-stair return, including its five-day cached effect advancement.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(compressed).hexdigest(),
                      routeActions=len(route), handlerCalls=len(trace["handlerCalls"]),
                      randomCalls=trace["randomCalls"], statusCalls=returned["statusCalls"],
                      returnedLevel=int.from_bytes(bytes.fromhex(returned["dataSegment"])[0x96:0x98], "little")), indent=2))
