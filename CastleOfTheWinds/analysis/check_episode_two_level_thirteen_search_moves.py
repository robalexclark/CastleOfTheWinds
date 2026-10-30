"""Capture each native movement action following the connected level-thirteen Search."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SEARCH = EVIDENCE / "episode-2-level-thirteen-search-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-search-moves-oracle.json.gz"
search_bytes = SEARCH.read_bytes()
if hashlib.sha256(search_bytes).hexdigest() != "c4e2e539cfb9380a18669e96f4fe39d514d31d1d9757f4e5c76c17febf9f3080":
    raise AssertionError("Level-thirteen Search fixture changed; review this probe before reuse.")
search_fixture = json.loads(gzip.decompress(search_bytes))
search_source_before = search_fixture["source"]
source = search_fixture["state"]
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]

def restore(saved=source):
    data = bytes.fromhex(saved["dataSegment"])
    cpu.mem_write(base, data)
    globals_["heap"].clear()
    globals_["global_blocks"].clear()
    for allocation in saved["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        globals_["heap"][handle] = struct.unpack_from("<H", data, handle)[0], len(record)
        cpu.mem_write(base + globals_["heap"][handle][0], record)
    for allocation in saved["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        globals_["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    globals_["next_handle"], globals_["next_pointer"] = saved["nextHandle"], saved["nextPointer"]
    globals_["next_global_handle"][0] = saved["nextGlobalHandle"]
    globals_["next_global_offset"][0] = saved["nextGlobalOffset"]
    globals_["next_global_segment"][0] = saved["nextGlobalSegment"]
    episode["reusable_local_blocks"].clear()

actions = []
for action in range(1, 9):
    restore()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    state = native["capture"]()
    data = bytes.fromhex(state["dataSegment"])
    actions.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                        trace=trace, state=state, position=[data[0x4e23], data[0x4e22]]))

south = next(action for action in actions if action["action"] == 5)
if south["nativeReturn"] != 1:
    raise AssertionError("The captured south step after Search no longer succeeds.")
continuation = []
for action in range(1, 9):
    restore(south["state"])
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    continuation.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                             trace=trace, state=native["capture"]()))

second_south = next(branch for branch in continuation if branch["action"] == 5)
if second_south["nativeReturn"] != 1:
    raise AssertionError("The second captured south step after Search no longer succeeds.")
third_continuation = []
for action in range(1, 9):
    restore(second_south["state"])
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    third_continuation.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                                   trace=trace, state=native["capture"]()))

third_south = next(branch for branch in third_continuation if branch["action"] == 5)
if third_south["nativeReturn"] != 1:
    raise AssertionError("The third captured south step after Search no longer succeeds.")
fourth_continuation = []
for action in range(1, 9):
    restore(third_south["state"])
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    fourth_continuation.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                                    trace=trace, state=native["capture"]()))

south_route = []
south_state = next(branch["state"] for branch in fourth_continuation if branch["action"] == 5)
south_route_source = south_state
for step in range(20):
    restore(south_state)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](5)
    finally:
        trace = native["stop_transition_trace"]()
    state = native["capture"]()
    result = dict(step=step + 1, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace, state=state)
    south_route.append(result)
    if result["nativeReturn"] != 1:
        break
    south_state = state

endpoint = []
for action in range(1, 9):
    restore(south_state)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    endpoint.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                         trace=trace, state=native["capture"]()))

endpoint_followups = []
for branch in endpoint:
    if branch["nativeReturn"] == 0:
        continue
    followups = []
    for action in range(1, 9):
        restore(branch["state"])
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            trace = native["stop_transition_trace"]()
        followups.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                              trace=trace, state=native["capture"]()))
    endpoint_followups.append(dict(firstAction=branch["action"], source=branch["state"], branches=followups))

endpoint_followup_continuations = []
for first in endpoint_followups:
    for second in first["branches"]:
        if second["nativeReturn"] == 0:
            continue
        branches = []
        for action in range(1, 9):
            restore(second["state"])
            native["start_transition_trace"]()
            try:
                native["invoke_player_action"](action)
            finally:
                trace = native["stop_transition_trace"]()
            branches.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                                 trace=trace, state=native["capture"]()))
        endpoint_followup_continuations.append(dict(firstAction=first["firstAction"],
            secondAction=second["action"], source=second["state"], branches=branches))

stair_approach = next(item for item in endpoint_followup_continuations
                      if item["firstAction"] == 2 and item["secondAction"] == 2)
stair_approach_branch = next(item for item in stair_approach["branches"] if item["action"] == 2)
stair_approach_source = stair_approach_branch["state"]
stair_approach_actions = []
for action in range(1, 9):
    restore(stair_approach_source)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    stair_approach_actions.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                                       trace=trace, state=native["capture"]()))
stair_approach_north = next(item for item in stair_approach_actions if item["action"] == 1)
stair_approach_continuation = []
for action in range(1, 9):
    restore(stair_approach_north["state"])
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    stair_approach_continuation.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                                             trace=trace, state=native["capture"]()))
stair_north_route = []
stair_north_state = stair_approach_north["state"]
for step in range(8):
    restore(stair_north_state)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](1)
    finally:
        trace = native["stop_transition_trace"]()
    state = native["capture"]()
    data = bytes.fromhex(state["dataSegment"])
    stair_north_route.append(dict(step=step + 1, action=1, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                                  trace=trace, state=state,
                                  position=[data[0x4e22], data[0x4e23]]))
    if data[0x0cf2 + (data[0x4e22] * 64 + data[0x4e23]) * 3] == 0x12:
        break
    if cpu.reg_read(native["UC_X86_REG_AX"]) == 0:
        raise AssertionError("The captured north path stopped before reaching the native level-thirteen up stair.")
    stair_north_state = state
else:
    raise AssertionError("The captured north path did not reach the native level-thirteen up stair.")

fixture = dict(sourceSha256=hashlib.sha256(search_bytes).hexdigest(),
               nativeSourceSha256=native["native"]["SOURCE_HASH"], searchSourceBefore=search_source_before,
               searchSource=source, actions=actions,
               continuation=dict(firstAction=5, source=south["state"], branches=continuation),
               thirdContinuation=dict(firstAction=5, secondAction=5, source=second_south["state"],
                                      branches=third_continuation),
               fourthContinuation=dict(firstAction=5, secondAction=5, thirdAction=5, source=third_south["state"],
                                       branches=fourth_continuation),
               southRouteSource=south_route_source, southRoute=south_route,
               endpointSource=south_state, endpoint=endpoint, endpointFollowups=endpoint_followups,
               endpointFollowupContinuations=endpoint_followup_continuations,
               stairApproach=dict(firstAction=2, secondAction=2, thirdAction=2,
                                  source=stair_approach_source, actions=stair_approach_actions,
                                  northSource=stair_approach_north["state"], northContinuation=stair_approach_continuation,
                                  northRoute=stair_north_route),
               limits=["Captures actions 1..8 from the exact level-thirteen Search result, successive south steps to a block or 20 steps, and all actions from that endpoint."])
compressed = gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps(dict(output=str(OUTPUT), sha256=hashlib.sha256(compressed).hexdigest(),
                      positions=[action["position"] for action in actions],
                      returns=[action["nativeReturn"] for action in actions],
                      endpointFollowups=len(endpoint_followups),
                      endpointFollowupContinuations=len(endpoint_followup_continuations),
                      stairApproachActions=len(stair_approach_actions), stairApproachContinuation=len(stair_approach_continuation),
                      stairNorthRoute=len(stair_north_route), stairPosition=stair_north_route[-1]["position"],
                      southRoute=[dict(step=step["step"], moved=step["nativeReturn"],
                                       position=[bytes.fromhex(step["state"]["dataSegment"])[0x4e23],
                                                 bytes.fromhex(step["state"]["dataSegment"])[0x4e22]]) for step in south_route]), indent=2))
