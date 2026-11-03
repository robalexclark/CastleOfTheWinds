"""Capture thirty-third actions from the exact southward cached stair re-entry route."""
import ast, gzip, hashlib, json, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-return-reentry-south-thirty-second-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-return-reentry-south-thirty-third-movement-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
source = next(item["state"] for item in parent["cases"] if item["action"] == 1)

# Build the same native machine without replaying the harness's unrelated movement tree.
harness_path = ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"
tree = ast.parse(harness_path.read_text())
bootstrap = next(node for node in tree.body if isinstance(node, ast.Try) and any(
    isinstance(statement, ast.Assign) and any(isinstance(target, ast.Name) and target.id == "first_moves"
        for target in statement.targets) for statement in node.body))
stop = next(index for index, statement in enumerate(bootstrap.body) if isinstance(statement, ast.Assign) and
    any(isinstance(target, ast.Name) and target.id == "first_moves" for target in statement.targets))
module = ast.Module(body=[node for node in tree.body if node is not bootstrap] +
    [ast.If(test=ast.Constant(value=True), body=bootstrap.body[:stop], orelse=[])], type_ignores=[])
ast.fix_missing_locations(module)
harness = {"__name__": "__native_level_six_bootstrap__", "__file__": str(harness_path)}
exec(compile(module, str(harness_path), "exec"), harness)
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
    harness["reusable_local_blocks"][:] = [tuple(item) for item in source.get("reusableLocalBlocks", [])]
    if native["capture"]()["sha256"] != source["sha256"]:
        raise RuntimeError("Restored southern thirty-third-action source differs from native.")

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
              parentResultSha256=parent["resultSha256"], prefix=[5, 5, 5, 5, 5, 5, 5, 5, 5, 7, 7, 7, 7, 7, 8, 8, 8, 8, 8, 6, 1, 3, 3, 3, 3, 3, 3, 3, 2, 1, 1, 1],
              sourceStateSha256=source["sha256"], cases=cases,
              limitation="All thirty-third actions from the branch after nine south moves then five action7 inputs then five action8 inputs then action6 then action1 then action3 then action3 then action3 then action3 then action3 then action3 then action2 then action1 then action1 from cached level-seven stair re-entry.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(compressed).hexdigest(), cases=len(cases)), indent=2))
