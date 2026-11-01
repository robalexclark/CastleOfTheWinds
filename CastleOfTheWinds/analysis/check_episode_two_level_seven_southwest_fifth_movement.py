"""Capture fifth actions from every moved level-seven southwest-entry fourth-action result."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-southwest-fourth-movement-oracle.json.gz"
FRONTIERS = EVIDENCE / "episode-2-level-seven-southwest-fifth-frontiers.jsonl.gz"
CASES = EVIDENCE / "episode-2-level-seven-southwest-fifth-cases.jsonl.gz"
METADATA = EVIDENCE / "episode-2-level-seven-southwest-fifth-metadata.json"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
if len(parent["cases"]) != 3672:
    raise RuntimeError("Parent fixture must contain all 3,672 fourth-action branches")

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

parent_frontiers = {(item["firstAction"], item["secondAction"], item["thirdAction"]): item["state"]
                    for item in parent["frontiers"]}
limitation = "All fifth actions are captured from every moved fourth-action result of the exact southwest level-seven entry."
parent_fixture_sha = hashlib.sha256(parent_bytes).hexdigest()
result_hash = hashlib.sha256()
result_hash.update(b'{"cases":[')
frontiers, case_count, moved, handlers, random_calls = [], 0, 0, 0, 0
with CASES.open("wb") as raw_cases:
    with gzip.GzipFile(fileobj=raw_cases, mode="wb", compresslevel=9, mtime=0) as cases_gzip:
        for parent_case in parent["cases"]:
            source = parent_case["state"]
            key = (parent_case["firstAction"], parent_case["secondAction"], parent_case["thirdAction"])
            before = bytes.fromhex(parent_frontiers[key]["dataSegment"])
            after = bytes.fromhex(source["dataSegment"])
            if (before[0x4e23], before[0x4e22]) == (after[0x4e23], after[0x4e22]):
                continue
            fourth_action = parent_case["action"]
            frontiers.append(dict(firstAction=key[0], secondAction=key[1], thirdAction=key[2], fourthAction=fourth_action,
                                  state=source))
            for action in range(1, 9):
                restore(source)
                g["status_calls"].clear()
                g["user_calls"].clear()
                native["start_transition_trace"]()
                try:
                    native["invoke_player_action"](action)
                finally:
                    trace = native["stop_transition_trace"]()
                case = dict(firstAction=key[0], secondAction=key[1], thirdAction=key[2], fourthAction=fourth_action,
                            action=action, sourceSha256=source["sha256"], trace=trace, state=native["capture"]())
                if case_count:
                    result_hash.update(b",")
                result_hash.update(json.dumps(case, sort_keys=True, separators=(",", ":")).encode("ascii"))
                cases_gzip.write(json.dumps(case, separators=(",", ":")).encode("ascii") + b"\n")
                result_state = bytes.fromhex(case["state"]["dataSegment"])
                moved += (result_state[0x4e23], result_state[0x4e22]) != (after[0x4e23], after[0x4e22])
                handlers += len(trace["handlerCalls"])
                random_calls += len(trace["randomCalls"])
                case_count += 1

result_hash.update(b'],"frontiers":[')
with FRONTIERS.open("wb") as raw_frontiers:
    with gzip.GzipFile(fileobj=raw_frontiers, mode="wb", compresslevel=9, mtime=0) as frontiers_gzip:
        for index, frontier in enumerate(frontiers):
            if index:
                result_hash.update(b",")
            result_hash.update(json.dumps(frontier, sort_keys=True, separators=(",", ":")).encode("ascii"))
            frontiers_gzip.write(json.dumps(frontier, separators=(",", ":")).encode("ascii") + b"\n")
result_hash.update(b'],"limitation":')
result_hash.update(json.dumps(limitation).encode("ascii"))
result_hash.update(b',"parentFixtureSha256":')
result_hash.update(json.dumps(parent_fixture_sha).encode("ascii"))
result_hash.update(b',"parentResultSha256":')
result_hash.update(json.dumps(parent["resultSha256"]).encode("ascii"))
result_hash.update(b',"sourceSha256":')
result_hash.update(json.dumps(native["native"]["SOURCE_HASH"]).encode("ascii"))
result_hash.update(b"}")
metadata = dict(sourceSha256=native["native"]["SOURCE_HASH"], parentFixtureSha256=parent_fixture_sha,
                parentResultSha256=parent["resultSha256"], limitation=limitation, resultSha256=result_hash.hexdigest(),
                frontierCount=len(frontiers), caseCount=case_count,
                frontiersCompressedSha256=hashlib.sha256(FRONTIERS.read_bytes()).hexdigest(),
                casesCompressedSha256=hashlib.sha256(CASES.read_bytes()).hexdigest())
METADATA.write_text(json.dumps(metadata, sort_keys=True, separators=(",", ":")) + "\n")
print(json.dumps(dict(metadata=str(METADATA), resultSha256=metadata["resultSha256"],
                      metadataSha256=hashlib.sha256(METADATA.read_bytes()).hexdigest(),
                      frontiersCompressedSha256=metadata["frontiersCompressedSha256"],
                      casesCompressedSha256=metadata["casesCompressedSha256"], frontiers=len(frontiers),
                      cases=case_count, moved=moved, handlers=handlers, randomCalls=random_calls), indent=2))
