"""Capture all first actions after the exact southwest cached return to level six."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-southwest-return-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-southwest-return-followup-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native, cpu = harness["native"], harness["native"]["cpu"]
g, base = native["globals_"], native["base"]
source = parent["returned"]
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
    raise RuntimeError("Restored native southwest-return state differs.")

def restore_source():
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
        raise RuntimeError("Restored native southwest-return frontier differs.")

cases = []
for action in range(1, 9):
    restore_source()
    g["status_calls"].clear(); g["user_calls"].clear()
    native["start_transition_trace"]()
    try: native["invoke_player_action"](action)
    finally: trace = native["stop_transition_trace"]()
    cases.append(dict(action=action, sourceSha256=source["sha256"], trace=trace,
                      statusCalls=g["status_calls"].copy(), state=native["capture"]()))
result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
              parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              parentResultSha256=parent["resultSha256"], source=source, cases=cases,
              limitation="Eight native player actions from the exact level-six stair-return state at (9,45).")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(compressed).hexdigest(),
                      actions=len(cases), moves=sum((bytes.fromhex(case["state"]["dataSegment"])[0x4e22:0x4e24] != data[0x4e22:0x4e24]) for case in cases),
                      handlerCalls=[len(case["trace"]["handlerCalls"]) for case in cases],
                      randomCalls=[len(case["trace"]["randomCalls"]) for case in cases]), indent=2))
