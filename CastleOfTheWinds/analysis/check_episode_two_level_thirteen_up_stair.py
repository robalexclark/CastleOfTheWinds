"""Capture the exact native level-thirteen up-stair return."""
import contextlib, gzip, hashlib, heapq, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-thirteen-search-after-first-fourth-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-up-stair-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "3f80d71c049cee2985cb938e83487e4c5fde4bd21138f8b7a67b69004ab1becf":
    raise AssertionError("Alternate fourth-frontier fixture changed.")
fixture = json.loads(gzip.decompress(source_bytes))
parent = next(item for item in fixture["parents"]
              if (item["parentAction"], item["action"], item["sourceAction"]) == (5, 6, 6))
branch = next(item for item in parent["branches"] if item["action"] == 6 and item["nativeReturn"] != 0)
if branch["position"] != [56, 34]:
    raise AssertionError("Selected stairward source moved from its captured location.")
source = branch["state"]
path_actions = [1, 42, 1, parent["parentAction"], parent["action"], parent["sourceAction"], branch["action"]]

with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]


def restore(state):
    data = bytes.fromhex(state["dataSegment"])
    cpu.mem_write(base, data)
    globals_["heap"].clear()
    globals_["global_blocks"].clear()
    for allocation in state["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        globals_["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    for allocation in state["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        globals_["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    globals_["next_handle"], globals_["next_pointer"] = state["nextHandle"], state["nextPointer"]
    globals_["next_global_handle"][0] = state["nextGlobalHandle"]
    globals_["next_global_offset"][0] = state["nextGlobalOffset"]
    globals_["next_global_segment"][0] = state["nextGlobalSegment"]
    episode["reusable_local_blocks"].clear()


def fingerprint(state):
    data = bytes.fromhex(state["dataSegment"])
    digest = hashlib.sha256()
    for allocation in sorted(state["allocations"], key=lambda item: item["handle"]):
        record = bytes.fromhex(allocation["hex"])
        digest.update(struct.pack("<HH", allocation["handle"], len(record)))
        digest.update(record)
    seen = {item["handle"] for item in state["allocations"]}
    for index in range(1, 256):
        handle = struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]
        if handle and handle not in seen:
            allocation = next(item for item in state["allocations"] if item["handle"] == handle)
            record = bytes.fromhex(allocation["hex"])
            digest.update(struct.pack("<HH", handle, len(record)))
            digest.update(record)
    return hashlib.sha256(data[:0x6000]).hexdigest() + ":" + digest.hexdigest()


frontiers, stair_result = [], None
visited_positions = {tuple([bytes.fromhex(source["dataSegment"])[0x4E23],
                            bytes.fromhex(source["dataSegment"])[0x4E22]])}
while len(frontiers) < 41:
    data = bytes.fromhex(source["dataSegment"])
    position = [data[0x4E23], data[0x4E22]]
    branches = []
    for action in range(1, 9):
        restore(source)
        globals_["status_calls"].clear()
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            trace = native["stop_transition_trace"]()
        state = native["capture"]()
        segment = bytes.fromhex(state["dataSegment"])
        branches.append({"action": action, "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
                         "trace": trace, "messages": globals_["status_calls"].copy(), "state": state,
                         "position": [segment[0x4E23], segment[0x4E22]]})
    frontier = {"sourceInput": fingerprint(source), "pathActions": path_actions,
                "source": source, "branches": branches}
    frontiers.append(frontier)
    if position == [59, 32]:
        restore(source)
        globals_["status_calls"].clear()
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](9)
        finally:
            trace = native["stop_transition_trace"]()
        stair_result = {"sourceInput": fingerprint(source), "pathActions": path_actions,
                        "source": source, "action": 9, "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
                        "trace": trace, "messages": globals_["status_calls"].copy(), "state": native["capture"]()}
        break
    distance = lambda point: abs(point[0] - 59) + abs(point[1] - 32)
    candidates = [item for item in branches if item["nativeReturn"] and
                  distance(item["position"]) <= distance(position) + 1 and tuple(item["position"]) not in visited_positions]
    if not candidates:
        break
    chosen = min(candidates, key=lambda item: (distance(item["position"]), item["action"]))
    source, path_actions = chosen["state"], path_actions + [chosen["action"]]
    visited_positions.add(tuple(chosen["position"]))

if stair_result is None and len(frontiers) > 37:
    alternate_parent = frontiers[37]
    alternate_branch = next(item for item in alternate_parent["branches"]
                            if item["action"] == 1 and item["nativeReturn"])
    source = alternate_branch["state"]
    path_actions = alternate_parent["pathActions"] + [alternate_branch["action"]]

    def player_position(state):
        data = bytes.fromhex(state["dataSegment"])
        return data[0x4E23], data[0x4E22]

    visited_positions = {player_position(item["source"]) for item in frontiers[:38]}
    visited_positions.add(player_position(source))
    queue, sequence = [], 0
    heapq.heappush(queue, (0, sequence, source, path_actions))
    alternate_count = 0
    while queue and alternate_count < 96:
        source, path_actions = heapq.heappop(queue)[2:]
        y, x = player_position(source)
        branches = []
        for action in range(1, 9):
            restore(source)
            globals_["status_calls"].clear()
            native["start_transition_trace"]()
            try:
                native["invoke_player_action"](action)
            finally:
                trace = native["stop_transition_trace"]()
            state = native["capture"]()
            branches.append({"action": action, "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
                             "trace": trace, "messages": globals_["status_calls"].copy(), "state": state,
                             "position": list(player_position(state))})
        frontiers.append({"sourceInput": fingerprint(source), "pathActions": path_actions,
                          "source": source, "branches": branches})
        alternate_count += 1
        for item in branches:
            point = tuple(item["position"])
            if item["nativeReturn"] and point == (59, 32):
                restore(item["state"])
                globals_["status_calls"].clear()
                native["start_transition_trace"]()
                try:
                    native["invoke_player_action"](9)
                finally:
                    trace = native["stop_transition_trace"]()
                stair_result = {"sourceInput": fingerprint(item["state"]),
                                "pathActions": path_actions + [item["action"]],
                                "source": item["state"], "action": 9,
                                "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
                                "trace": trace, "messages": globals_["status_calls"].copy(),
                                "state": native["capture"]()}
                break
            if item["nativeReturn"] and point not in visited_positions:
                visited_positions.add(point)
                sequence += 1
                distance = abs(point[0] - 59) + abs(point[1] - 32)
                heapq.heappush(queue, (distance + len(path_actions) * 0.01, sequence,
                                       item["state"], path_actions + [item["action"]]))
        if stair_result is not None:
            break

result = {"sourceFixtureSha256": hashlib.sha256(source_bytes).hexdigest(),
          "nativeSourceSha256": native["native"]["SOURCE_HASH"],
          "frontiers": frontiers, "stairResult": stair_result,
          "limits": ["A selected stairward path and at most 96 additional unique coordinates from one alternate branch.",
                     "Uncaptured level-thirteen states and alternate seeds remain unrecovered."]}
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps({"output": str(OUTPUT), "compressedSha256": hashlib.sha256(compressed).hexdigest(),
                  "frontiers": [{"pathActions": item["pathActions"], "sourcePosition": [bytes.fromhex(item["source"]["dataSegment"])[0x4E23], bytes.fromhex(item["source"]["dataSegment"])[0x4E22]],
                                "returns": [branch["nativeReturn"] for branch in item["branches"]]} for item in frontiers],
                  "stairReached": stair_result is not None,
                  "stairReturn": None if stair_result is None else stair_result["nativeReturn"]}, indent=2))
