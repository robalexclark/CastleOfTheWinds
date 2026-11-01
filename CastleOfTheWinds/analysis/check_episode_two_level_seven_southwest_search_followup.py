"""Capture the exact repeated-search secret-door reveal and movement frontier."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-southwest-search-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-seven-southwest-search-followup-oracle.json.gz"
parent_bytes = PARENT.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_seven_southwest_search.py"))
native, cpu = harness["native"], harness["native"]["cpu"]
g, base = native["globals_"], native["base"]

def restore(state):
    data = bytes.fromhex(state["dataSegment"])
    cpu.mem_write(base, data)
    g["heap"].clear()
    g["global_blocks"].clear()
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
    for name, key in (("next_global_handle", "nextGlobalHandle"),
                      ("next_global_offset", "nextGlobalOffset"),
                      ("next_global_segment", "nextGlobalSegment")):
        if key in state:
            g[name][0] = state[key]
    harness["harness"]["reusable_local_blocks"].clear()
    if native["capture"]()["sha256"] != state["sha256"]:
        raise RuntimeError("Restored southwest Search follow-up source differs.")

searches = []
for index in range(3):
    source = native["capture"]()
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        harness["invoke_dispatcher"](42)
    finally:
        trace = native["stop_transition_trace"]()
    state = native["capture"]()
    messages = g["status_calls"].copy()
    searches.append(dict(source=source, trace=trace, statusCalls=messages, state=state))
    tile = bytes.fromhex(state["dataSegment"])[0x0cf2 + (43 * 64 + 48) * 3]
    if index < 2 and (tile != 0x19 or messages):
        raise RuntimeError(f"Native repeated Search {index + 1} changed the captured secret wall or emitted text.")
    if index == 2 and (tile != 0x10 or messages != [[0, "You find a secret door!"]]):
        raise RuntimeError(f"Third native follow-up Search differs: tile={tile:#x}, messages={messages!r}.")

door_source = native["capture"]()
g["status_calls"].clear()
g["user_calls"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](5)
finally:
    door_trace = native["stop_transition_trace"]()
door_state = native["capture"]()
door_data = bytes.fromhex(door_state["dataSegment"])
if (door_data[0x4e23], door_data[0x4e22], door_data[0x0cf2 + (43 * 64 + 48) * 3]) != (48, 43, 0x11):
    raise RuntimeError("Native south step did not open and enter the revealed secret door.")

movement_cases = []
for action in range(1, 9):
    restore(door_state)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    movement_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

south_state1 = movement_cases[4]["state"]
restore(south_state1)
south_data = bytes.fromhex(south_state1["dataSegment"])
if (south_data[0x4e23], south_data[0x4e22]) != (48, 44):
    raise RuntimeError("Captured south exit from the secret door no longer reaches (48,44).")
next_movement_cases = []
for action in range(1, 9):
    restore(south_state1)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    next_movement_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

south_state2 = next_movement_cases[4]["state"]
restore(south_state2)
south_data = bytes.fromhex(south_state2["dataSegment"])
if (south_data[0x4e23], south_data[0x4e22]) != (48, 45):
    raise RuntimeError("Second captured south exit no longer reaches (48,45).")
third_movement_cases = []
for action in range(1, 9):
    restore(south_state2)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    third_movement_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

south_state3 = third_movement_cases[4]["state"]
restore(south_state3)
south_data = bytes.fromhex(south_state3["dataSegment"])
if (south_data[0x4e23], south_data[0x4e22]) != (48, 46):
    raise RuntimeError("Third captured south exit no longer reaches (48,46).")
fourth_movement_cases = []
for action in range(1, 9):
    restore(south_state3)
    g["status_calls"].clear()
    g["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    fourth_movement_cases.append(dict(action=action, trace=trace, state=native["capture"]()))

result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
              parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              parentResultSha256=parent["resultSha256"], searches=searches,
              doorEntry=dict(action=5, source=door_source, trace=door_trace, state=door_state),
              movementCases=movement_cases,
              nextFrontier=dict(action=5, source=south_state1, cases=next_movement_cases),
              nextFrontier2=dict(action=5, source=south_state2, cases=third_movement_cases),
              nextFrontier3=dict(action=5, source=south_state3, cases=fourth_movement_cases),
              limitation="Three repeated native Search actions reveal one door, followed by the captured south entry and four eight-direction movement frontiers.")
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
compressed = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
OUTPUT.write_bytes(compressed)
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(compressed).hexdigest(),
                      searchCount=len(searches), handlerCalls=[len(item["trace"]["handlerCalls"]) for item in searches],
                      randomCalls=[len(item["trace"]["randomCalls"]) for item in searches],
                      movementCount=len(movement_cases), nextMovementCount=len(next_movement_cases),
                      thirdMovementCount=len(third_movement_cases),
                      fourthMovementCount=len(fourth_movement_cases)), indent=2))
