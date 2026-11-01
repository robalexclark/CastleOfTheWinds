"""Capture all fifth actions from the exact southward cached stair re-entry route."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-return-reentry-fourth-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-return-reentry-south-fifth-movement-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
frontier = next(item for item in parent["frontiers"]
                if (item["firstAction"], item["secondAction"], item["thirdAction"]) == (5, 5, 5))
source = next(item["state"] for item in frontier["cases"] if item["action"] == 5)
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native, cpu = harness["native"], harness["native"]["cpu"]
g, base = native["globals_"], native["base"]

def restore():
    data = bytes.fromhex(source["dataSegment"])
    cpu.mem_write(base, data)
    g["heap"].clear(); g["global_blocks"].clear()
    for item in source["allocations"]:
        handle, record = item["handle"], bytes.fromhex(item["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        g["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    for item in source.get("globalAllocations", []):
        block = {key: item[key] for key in ("offset", "length", "segment")}
        g["global_blocks"][item["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(item["hex"]))
    g["next_handle"], g["next_pointer"] = source["nextHandle"], source["nextPointer"]
    for name, key in (("next_global_handle", "nextGlobalHandle"), ("next_global_offset", "nextGlobalOffset"),
                      ("next_global_segment", "nextGlobalSegment")):
        if key in source: g[name][0] = source[key]
    harness["reusable_local_blocks"].clear()
    if native["capture"]()["sha256"] != source["sha256"]:
        raise RuntimeError("Restored southern fifth-action source differs from native.")

cases = []
for action in range(1, 9):
    restore()
    g["status_calls"].clear(); g["user_calls"].clear()
    native["start_transition_trace"]()
    try: native["invoke_player_action"](action)
    finally: trace = native["stop_transition_trace"]()
    cases.append(dict(action=action, sourceSha256=source["sha256"], trace=trace,
                      statusCalls=g["status_calls"].copy(), state=native["capture"]()))
result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
              parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              parentResultSha256=parent["resultSha256"], prefix=[5, 5, 5, 5],
              sourceStateSha256=source["sha256"], cases=cases,
              limitation="All fifth actions from the exact four-south-move route after the cached level-seven stair re-entry.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(compressed).hexdigest(), cases=len(cases)), indent=2))
