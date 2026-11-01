"""Capture all seventh directions after the exact westward southwest prefix."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-southwest-sixth-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-southwest-seventh-movement-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
source_case = next((case for case in parent["cases"] if case["action"] == 7), None)
if source_case is None:
    raise RuntimeError("The exact westward sixth-action source is absent")
source = source_case["state"]

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = harness["native"]
g, cpu, base = native["globals_"], native["cpu"], native["base"]
data = bytes.fromhex(source["dataSegment"])

def restore_source():
    cpu.mem_write(base, data)
    g["heap"].clear()
    g["global_blocks"].clear()
    for allocation in source["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        g["heap"][handle] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
    for allocation in source.get("globalAllocations", []):
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        g["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    g["next_handle"], g["next_pointer"] = source["nextHandle"], source["nextPointer"]
    for name, key in (("next_global_handle", "nextGlobalHandle"), ("next_global_offset", "nextGlobalOffset"),
                      ("next_global_segment", "nextGlobalSegment")):
        if key in source:
            g[name][0] = source[key]
    harness["reusable_local_blocks"].clear()
    if native["capture"]()["sha256"] != source["sha256"]:
        raise RuntimeError("Restored native southwest sixth-action source differs")

cases = []
for action in range(1, 9):
    restore_source()
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    cases.append(dict(action=action, trace=trace, state=native["capture"]()))

result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
              parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              parentResultSha256=parent["resultSha256"],
              sourcePrefix=[6, 6, 6, 7, 7, 7], sourceStateSha256=source["sha256"],
              sourcePosition=[data[0x4e23], data[0x4e22]], cases=cases,
              limitation="All eight seventh-action directions from one exact sixth-action southwest frontier branch.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(compressed).hexdigest(),
                      actions=[case["action"] for case in cases],
                      positions=[[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                  bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in cases]), indent=2))
