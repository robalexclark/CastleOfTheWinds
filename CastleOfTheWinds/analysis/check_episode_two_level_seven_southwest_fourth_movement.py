"""Capture fourth actions from every moved level-seven southwest-entry third-action result."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-southwest-third-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-southwest-fourth-movement-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
if len(parent["cases"]) != 512:
    raise RuntimeError("Parent fixture must contain all 512 third-action branches")

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = harness["native"]
g, cpu, base = native["globals_"], native["cpu"], native["base"]

def restore(state):
    segment = bytes.fromhex(state["dataSegment"])
    cpu.mem_write(base, segment)
    g["heap"].clear()
    g["global_blocks"].clear()
    for allocation in state["allocations"]:
        handle = allocation["handle"]
        record = bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", segment, handle)[0]
        g["heap"][handle] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
    for allocation in state.get("globalAllocations", []):
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        g["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    g["next_handle"], g["next_pointer"] = state["nextHandle"], state["nextPointer"]
    for name, key in (("next_global_handle", "nextGlobalHandle"), ("next_global_offset", "nextGlobalOffset"),
                      ("next_global_segment", "nextGlobalSegment")):
        if key in state:
            g[name][0] = state[key]
    harness["reusable_local_blocks"].clear()
    if native["capture"]()["sha256"] != state["sha256"]:
        raise RuntimeError("Restored native level-seven frontier digest differs")

parent_frontiers = {(item["firstAction"], item["secondAction"]): item["state"] for item in parent["frontiers"]}
frontiers, cases = [], []
for parent_case in parent["cases"]:
    source = parent_case["state"]
    before = bytes.fromhex(parent_frontiers[(parent_case["firstAction"], parent_case["secondAction"])]["dataSegment"])
    after = bytes.fromhex(source["dataSegment"])
    if (before[0x4e23], before[0x4e22]) == (after[0x4e23], after[0x4e22]):
        continue
    first_action, second_action, third_action = (parent_case["firstAction"], parent_case["secondAction"], parent_case["action"])
    frontiers.append(dict(firstAction=first_action, secondAction=second_action, thirdAction=third_action, state=source))
    for action in range(1, 9):
        restore(source)
        g["status_calls"].clear()
        g["user_calls"].clear()
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            trace = native["stop_transition_trace"]()
        cases.append(dict(firstAction=first_action, secondAction=second_action, thirdAction=third_action,
                          action=action, sourceSha256=source["sha256"], trace=trace, state=native["capture"]()))

result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
              parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              parentResultSha256=parent["resultSha256"], frontiers=frontiers, cases=cases,
              limitation="All fourth actions are captured from every moved third-action result of the exact southwest level-seven entry.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
frontier_positions = {item["state"]["sha256"]: (bytes.fromhex(item["state"]["dataSegment"])[0x4e23],
                                                  bytes.fromhex(item["state"]["dataSegment"])[0x4e22]) for item in frontiers}
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(), frontiers=len(frontiers),
                      cases=len(cases), moved=sum((bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                   bytes.fromhex(case["state"]["dataSegment"])[0x4e22]) !=
                                                  frontier_positions[case["sourceSha256"]] for case in cases),
                      handlers=sum(len(case["trace"]["handlerCalls"]) for case in cases),
                      randomCalls=sum(len(case["trace"]["randomCalls"]) for case in cases)), indent=2))
