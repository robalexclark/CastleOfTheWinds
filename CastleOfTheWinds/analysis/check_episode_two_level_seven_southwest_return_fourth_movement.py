"""Capture fourth actions from every moved third-action southwest-return frontier."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-southwest-return-third-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-southwest-return-fourth-movement-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native, cpu = harness["native"], harness["native"]["cpu"]
g, base = native["globals_"], native["base"]

def restore(state):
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
        raise RuntimeError("Restored native southwest-return movement source differs.")

frontiers, cases = [], []
for parent_frontier in parent["frontiers"]:
    for parent_case in parent_frontier["cases"]:
        source = parent_frontier["source"]
        state = parent_case["state"]
        source_data, data = bytes.fromhex(source["dataSegment"]), bytes.fromhex(state["dataSegment"])
        if data[0x4e22:0x4e24] == source_data[0x4e22:0x4e24]:
            continue
        frontier = dict(firstAction=parent_frontier["firstAction"], secondAction=parent_frontier["secondAction"],
                        thirdAction=parent_case["action"], source=state)
        frontiers.append(frontier)
        for action in range(1, 9):
            restore(state)
            g["status_calls"].clear(); g["user_calls"].clear()
            native["start_transition_trace"]()
            try: native["invoke_player_action"](action)
            finally: trace = native["stop_transition_trace"]()
            cases.append(dict(firstAction=frontier["firstAction"], secondAction=frontier["secondAction"],
                              thirdAction=frontier["thirdAction"], action=action, sourceSha256=state["sha256"],
                              trace=trace, statusCalls=g["status_calls"].copy(), state=native["capture"]()))
if len(frontiers) != 152 or len(cases) != 1216:
    raise RuntimeError(f"Expected 152 moved frontiers and 1216 actions, got {len(frontiers)} and {len(cases)}.")
result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
              parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(), parentResultSha256=parent["resultSha256"],
              frontiers=frontiers, cases=cases,
              limitation="All eight fourth actions from each moved third-action branch at the exact level-six cached return.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
moved = sum(bytes.fromhex(case["state"]["dataSegment"])[0x4e22:0x4e24] !=
            bytes.fromhex(next(frontier["source"]["dataSegment"] for frontier in frontiers
                               if frontier["firstAction"] == case["firstAction"] and
                               frontier["secondAction"] == case["secondAction"] and
                               frontier["thirdAction"] == case["thirdAction"]))[0x4e22:0x4e24]
            for case in cases)
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(compressed).hexdigest(), frontiers=len(frontiers),
                      cases=len(cases), moved=moved, blocked=len(cases)-moved), indent=2))
