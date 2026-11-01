"""Capture third actions from all moved second-action southwest-return frontiers."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-southwest-return-second-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-southwest-return-third-movement-oracle.json.gz"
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

frontiers = []
for parent_frontier in parent["frontiers"]:
    for parent_case in parent_frontier["cases"]:
        state = parent_case["state"]
        source_data = bytes.fromhex(parent_frontier["source"]["dataSegment"])
        data = bytes.fromhex(state["dataSegment"])
        if data[0x4e22:0x4e24] == source_data[0x4e22:0x4e24]:
            continue
        restore(state)
        cases = []
        for action in range(1, 9):
            restore(state)
            g["status_calls"].clear(); g["user_calls"].clear()
            native["start_transition_trace"]()
            try: native["invoke_player_action"](action)
            finally: trace = native["stop_transition_trace"]()
            cases.append(dict(action=action, sourceSha256=state["sha256"], trace=trace,
                              statusCalls=g["status_calls"].copy(), state=native["capture"]()))
        frontiers.append(dict(firstAction=parent_frontier["firstAction"], secondAction=parent_case["action"],
                              source=state, cases=cases))
if len(frontiers) != 27:
    raise RuntimeError(f"Expected 27 moved second-action frontiers, got {len(frontiers)}.")
result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
              parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              parentResultSha256=parent["resultSha256"], frontiers=frontiers,
              limitation="All eight third actions from each of the 27 moved second-action branches at the exact level-six cached return.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
moved = sum(bytes.fromhex(case["state"]["dataSegment"])[0x4e22:0x4e24] !=
            bytes.fromhex(frontier["source"]["dataSegment"])[0x4e22:0x4e24]
            for frontier in frontiers for case in frontier["cases"])
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(compressed).hexdigest(),
                      frontiers=len(frontiers), cases=sum(len(frontier["cases"]) for frontier in frontiers),
                      moved=moved), indent=2))
