"""Execute the native C2 level-two entry archway, north corridor and y15 hallway."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-level2-movement-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
ENTRY_HASH = "7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11"

with contextlib.redirect_stdout(io.StringIO()):
    generated = [EVIDENCE / name for name in (
        "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
        "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
        "episode-2-level-two-entry-oracle.json.gz")]
    saved = {path: path.read_bytes() for path in generated if path.exists()}
    try:
        n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
    finally:
        for path, raw in saved.items():
            path.write_bytes(raw)
cpu, heap = n["cpu"], n["heap"]
assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
assert n["level_two_result"]["resultSha256"] == ENTRY_HASH
cpu.mem_write(n["DATA_BASE"], n["level_two_data"])
heap.clear()
heap.update(n["level_two_heap"])
for allocation in n["level_two_allocations"]:
    pointer, length = heap[allocation["handle"]]
    cpu.mem_write(n["DATA_BASE"] + pointer, bytes.fromhex(allocation["hex"]))
n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
n["story_page_mode"] = False

state_ranges = dict(n["MOVEMENT_RANGES"])
state_ranges.update({"movementPending": (0x023E, 2), "gameRandomState": (0x4FCA, 4)})
calendar_ranges = {
    "healthAndMana": (0x4E02, 8), "hourListA": (0x040C, 2), "hourListB": (0x040E, 2),
    "dayListA": (0x4DEC, 2), "dayListB": (0x4F1E, 2), "dayListC": (0x425A, 2),
    "dayListD": (0x4EE6, 2), "levelTwoSpawnLimit": (0x3D98 + 2 * 0x24, 2),
}
instruction_slices = {
    "playerAction": (5, 0x0000, 990), "focusAndViewport": (5, 0x0464, 295),
    "terrainEntry": (5, 0x0804, 75), "directionOffsets": (8, 0x11AC, 153),
    "actionTime": (8, 0x10FA, 68), "timeScaling": (8, 0x10B6, 67),
    "timeAndScheduler": (8, 0x0BB6, 922), "tileEventHandler": (14, 0x0C64, 3387),
    "tileAppearanceChange": (9, 0x135C, 88), "terrainCategory": (9, 0x224E, 65),
    "tilePassability": (9, 0x230A, 41), "visibilityReveal": (5, 0x11D2, 171),
    "creatureDispatcher": (15, 0x0ED4, 342), "defaultCreatureHandler": (15, 0x1142, 665),
    "distanceAndRange": (8, 0x1176, 53), "lineOfSight": (17, 0x1504, 277),
    "randomBound": (8, 0x031A, 71),
}
slices = {
    name: dict(segmentIndex=index, offset=offset, length=length,
               sha256=hashlib.sha256(n["segments"][index]["original"][offset:offset + length]).hexdigest())
    for name, (index, offset, length) in instruction_slices.items()
}

def capture_allocations():
    return [dict(handle=handle, length=length,
                 hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]

def capture_state():
    data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
    return (data,
            {name: data[offset:offset + length].hex() for name, (offset, length) in state_ranges.items()},
            {name: data[offset:offset + length].hex() for name, (offset, length) in calendar_ranges.items()},
            hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest())

actions = [1] * 9 + [7] * 7 + [3] * 13 + [7] * 6 + [1] * 10
positions = ([(12, 23 - index) for index in range(9)] +
             [(12 - index, 15) for index in range(1, 8)] +
             [(5 + index, 15) for index in range(1, 14)] +
             [(18 - index, 15) for index in range(1, 7)] +
             [(12, 49 - index) for index in range(35, 45)])
assert len(actions) == len(positions) == 45
steps = []
for action, position in zip(actions, positions):
    n["user_calls"].clear()
    n["status_calls"].clear()
    n["invoke_transition_action"](action)
    assert cpu.reg_read(UC_X86_REG_AX) == 1
    data, state, calendar, map_hash = capture_state()
    assert (data[0x4E23], data[0x4E22]) == position
    steps.append(dict(action=action, nativeReturn=1, state=state, calendarEffects=calendar,
                      map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash, userCalls=n["user_calls"].copy(),
                      statusCalls=n["status_calls"].copy(), allocations=capture_allocations(),
                      dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest()))
    assert all(bytes.fromhex(item["hex"])[10] == 0x0E for item in steps[-1]["allocations"]
               if item["handle"] in (0x606A, 0x6074, 0x607C))

assert steps[0]["statusCalls"] == [[0, "You feel a chill run down your spine as you pass under the archway!"]]
assert all(not step["statusCalls"] for step in steps[1:])
assert steps[-1]["state"]["focusAndHistory"][:4] == "050c"

before_data, before_state, before_calendar, before_map_hash = capture_state()
before_allocations = capture_allocations()
n["user_calls"].clear()
n["status_calls"].clear()
n["invoke_transition_action"](1)
assert cpu.reg_read(UC_X86_REG_AX) == 0
data, state, calendar, map_hash = capture_state()
allocations = capture_allocations()
assert state == before_state and calendar == before_calendar and map_hash == before_map_hash
assert allocations == before_allocations and not n["user_calls"] and not n["status_calls"]
blocked = dict(action=1, nativeReturn=0, state=state, calendarEffects=calendar,
               map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash,
               userCalls=[], statusCalls=[], allocations=allocations,
               dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest())

digest = hashlib.sha256()
digest.update(bytes.fromhex(ENTRY_HASH))
for case in [*steps, blocked]:
    digest.update(struct.pack("<HB", case["action"], case["nativeReturn"]))
    for name in state_ranges:
        digest.update(bytes.fromhex(case["state"][name]))
    for name in calendar_ranges:
        digest.update(bytes.fromhex(case["calendarEffects"][name]))
    digest.update(json.dumps(case["userCalls"], separators=(",", ":")).encode())
    digest.update(json.dumps(case["statusCalls"], separators=(",", ":")).encode())
    digest.update(bytes.fromhex(case["mapSha256"]))
    digest.update(bytes.fromhex(case["dataSegmentSha256"]))
    for item in case["allocations"]:
        raw = bytes.fromhex(item["hex"])
        digest.update(struct.pack("<HH", item["handle"], item["length"]) + raw)

south_return = []
for index in range(18):
    n["user_calls"].clear()
    n["status_calls"].clear()
    n["invoke_transition_action"](5)
    assert cpu.reg_read(UC_X86_REG_AX) == 1
    data, state, calendar, map_hash = capture_state()
    assert (data[0x4E23], data[0x4E22]) == (12, index + 6)
    south_return.append(dict(action=5, nativeReturn=1, state=state, calendarEffects=calendar,
                             map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash,
                             userCalls=n["user_calls"].copy(), statusCalls=n["status_calls"].copy(),
                             allocations=capture_allocations(), dataSegment=data.hex(),
                             dataSegmentSha256=hashlib.sha256(data).hexdigest()))
assert all(not step["statusCalls"] for step in south_return[:-1])
assert south_return[-1]["statusCalls"] == [[0, "You feel a sense of relief as you pass under the archway!"]]
south_digest = hashlib.sha256(bytes.fromhex(digest.hexdigest()))
for case in south_return:
    south_digest.update(struct.pack("<HB", case["action"], case["nativeReturn"]))
    for name in state_ranges:
        south_digest.update(bytes.fromhex(case["state"][name]))
    for name in calendar_ranges:
        south_digest.update(bytes.fromhex(case["calendarEffects"][name]))
    south_digest.update(json.dumps(case["userCalls"], separators=(",", ":")).encode())
    south_digest.update(json.dumps(case["statusCalls"], separators=(",", ":")).encode())
    south_digest.update(bytes.fromhex(case["mapSha256"]))
    south_digest.update(bytes.fromhex(case["dataSegmentSha256"]))
    for item in case["allocations"]:
        south_digest.update(struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"]))

south_result_hash = south_digest.hexdigest()
n["user_calls"].clear()
n["status_calls"].clear()
n["invoke_transition_action"](5)
assert cpu.reg_read(UC_X86_REG_AX) == 1
data, state, calendar, map_hash = capture_state()
assert data[0x0096:0x0098] == b"\x01\x00"
assert (data[0x4E23], data[0x4E22]) == (12, 0)
level_one_return = dict(action=5, nativeReturn=1, state=state, calendarEffects=calendar,
                        map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash,
                        level=data[0x0096:0x0098].hex(), dimensions=data[0x0388:0x038C].hex(),
                        levelTable=data[0x3D96:0x4186].hex(),
                        userCalls=n["user_calls"].copy(), statusCalls=n["status_calls"].copy(),
                        allocations=capture_allocations(), dataSegment=data.hex(),
                        dataSegmentSha256=hashlib.sha256(data).hexdigest())
return_digest = hashlib.sha256(bytes.fromhex(south_result_hash))
return_digest.update(struct.pack("<HB", 5, 1))
for name in state_ranges:
    return_digest.update(bytes.fromhex(state[name]))
for name in calendar_ranges:
    return_digest.update(bytes.fromhex(calendar[name]))
return_digest.update(bytes.fromhex(level_one_return["level"]))
return_digest.update(bytes.fromhex(level_one_return["dimensions"]))
return_digest.update(bytes.fromhex(level_one_return["levelTable"]))
return_digest.update(bytes.fromhex(map_hash))
return_digest.update(json.dumps(level_one_return["userCalls"], separators=(",", ":")).encode())
return_digest.update(json.dumps(level_one_return["statusCalls"], separators=(",", ":")).encode())
return_digest.update(bytes.fromhex(level_one_return["dataSegmentSha256"]))
for item in level_one_return["allocations"]:
    return_digest.update(struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"]))

level_one_return_exit_step = None
return_exit_digest = hashlib.sha256(bytes.fromhex(return_digest.hexdigest()))
n["user_calls"].clear()
n["status_calls"].clear()
n["invoke_transition_action"](5)
assert cpu.reg_read(UC_X86_REG_AX) == 1
data, state, calendar, map_hash = capture_state()
assert data[0x0096:0x0098] == b"\x01\x00" and (data[0x4E23], data[0x4E22]) == (12, 1)
level_one_return_exit_step = dict(action=5, nativeReturn=1, state=state, calendarEffects=calendar,
                                 map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash,
                                 dimensions=data[0x0388:0x038C].hex(), levelTable=data[0x3D96:0x4186].hex(),
                                 userCalls=n["user_calls"].copy(), statusCalls=n["status_calls"].copy(),
                                 allocations=capture_allocations(), dataSegment=data.hex(),
                                 dataSegmentSha256=hashlib.sha256(data).hexdigest())
return_exit_digest.update(struct.pack("<HB", 5, 1))
for name in state_ranges:
    return_exit_digest.update(bytes.fromhex(state[name]))
for name in calendar_ranges:
    return_exit_digest.update(bytes.fromhex(calendar[name]))
return_exit_digest.update(bytes.fromhex(map_hash))
return_exit_digest.update(json.dumps(level_one_return_exit_step["userCalls"], separators=(",", ":")).encode())
return_exit_digest.update(json.dumps(level_one_return_exit_step["statusCalls"], separators=(",", ":")).encode())
return_exit_digest.update(bytes.fromhex(level_one_return_exit_step["dataSegmentSha256"]))
for item in level_one_return_exit_step["allocations"]:
    return_exit_digest.update(struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"]))

native_globals = n["invoke_transition_action"].__globals__
native_globals["next_handle"] = n["next_handle"]
native_globals["next_pointer"] = n["next_pointer"]
n["user_calls"].clear()
n["status_calls"].clear()
n["invoke_transition_action"](1)
assert cpu.reg_read(UC_X86_REG_AX) == 1
data, state, calendar, map_hash = capture_state()
assert data[0x0096:0x0098] == b"\x02\x00" and (data[0x4E23], data[0x4E22]) == (12, 24)
level_two_reentry = dict(action=1, nativeReturn=1, state=state, calendarEffects=calendar,
                         map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash,
                         level=data[0x0096:0x0098].hex(), dimensions=data[0x0388:0x038C].hex(),
                         levelTable=data[0x3D96:0x4186].hex(), userCalls=n["user_calls"].copy(),
                         statusCalls=n["status_calls"].copy(), allocations=capture_allocations(),
                         dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest())
native_globals["next_handle"] = n["next_handle"] = native_globals["next_handle"]
native_globals["next_pointer"] = n["next_pointer"] = native_globals["next_pointer"]
reentry_digest = hashlib.sha256(bytes.fromhex(return_exit_digest.hexdigest()))
reentry_digest.update(struct.pack("<HB", 1, 1))
for name in state_ranges:
    reentry_digest.update(bytes.fromhex(state[name]))
for name in calendar_ranges:
    reentry_digest.update(bytes.fromhex(calendar[name]))
reentry_digest.update(bytes.fromhex(level_two_reentry["level"]))
reentry_digest.update(bytes.fromhex(level_two_reentry["dimensions"]))
reentry_digest.update(bytes.fromhex(level_two_reentry["levelTable"]))
reentry_digest.update(bytes.fromhex(map_hash))
reentry_digest.update(json.dumps(level_two_reentry["userCalls"], separators=(",", ":")).encode())
reentry_digest.update(json.dumps(level_two_reentry["statusCalls"], separators=(",", ":")).encode())
reentry_digest.update(bytes.fromhex(level_two_reentry["dataSegmentSha256"]))
for item in level_two_reentry["allocations"]:
    reentry_digest.update(struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"]))

n["user_calls"].clear()
n["status_calls"].clear()
n["invoke_transition_action"](1)
assert cpu.reg_read(UC_X86_REG_AX) == 1
data, state, calendar, map_hash = capture_state()
level_two_reentry_archway = dict(action=1, nativeReturn=1, state=state, calendarEffects=calendar,
                                 map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash,
                                 level=data[0x0096:0x0098].hex(), dimensions=data[0x0388:0x038C].hex(),
                                 levelTable=data[0x3D96:0x4186].hex(), userCalls=n["user_calls"].copy(),
                                 statusCalls=n["status_calls"].copy(), allocations=capture_allocations(),
                                 dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest())
reentry_archway_digest = hashlib.sha256(bytes.fromhex(reentry_digest.hexdigest()))
reentry_archway_digest.update(struct.pack("<HB", 1, 1))
for name in state_ranges:
    reentry_archway_digest.update(bytes.fromhex(state[name]))
for name in calendar_ranges:
    reentry_archway_digest.update(bytes.fromhex(calendar[name]))
reentry_archway_digest.update(bytes.fromhex(level_two_reentry_archway["level"]))
reentry_archway_digest.update(bytes.fromhex(level_two_reentry_archway["dimensions"]))
reentry_archway_digest.update(bytes.fromhex(level_two_reentry_archway["levelTable"]))
reentry_archway_digest.update(bytes.fromhex(map_hash))
reentry_archway_digest.update(json.dumps(level_two_reentry_archway["userCalls"], separators=(",", ":")).encode())
reentry_archway_digest.update(json.dumps(level_two_reentry_archway["statusCalls"], separators=(",", ":")).encode())
reentry_archway_digest.update(bytes.fromhex(level_two_reentry_archway["dataSegmentSha256"]))
for item in level_two_reentry_archway["allocations"]:
    reentry_archway_digest.update(struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"]))

n["user_calls"].clear()
n["status_calls"].clear()
n["invoke_transition_action"](1)
assert cpu.reg_read(UC_X86_REG_AX) == 1
data, state, calendar, map_hash = capture_state()
level_two_reentry_corridor = dict(action=1, nativeReturn=1, state=state, calendarEffects=calendar,
                                  map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash,
                                  level=data[0x0096:0x0098].hex(), dimensions=data[0x0388:0x038C].hex(),
                                  levelTable=data[0x3D96:0x4186].hex(), userCalls=n["user_calls"].copy(),
                                  statusCalls=n["status_calls"].copy(), allocations=capture_allocations(),
                                  dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest())
reentry_corridor_digest = hashlib.sha256(bytes.fromhex(reentry_archway_digest.hexdigest()))
reentry_corridor_digest.update(struct.pack("<HB", 1, 1))
for name in state_ranges:
    reentry_corridor_digest.update(bytes.fromhex(state[name]))
for name in calendar_ranges:
    reentry_corridor_digest.update(bytes.fromhex(calendar[name]))
reentry_corridor_digest.update(bytes.fromhex(level_two_reentry_corridor["level"]))
reentry_corridor_digest.update(bytes.fromhex(level_two_reentry_corridor["dimensions"]))
reentry_corridor_digest.update(bytes.fromhex(level_two_reentry_corridor["levelTable"]))
reentry_corridor_digest.update(bytes.fromhex(map_hash))
reentry_corridor_digest.update(json.dumps(level_two_reentry_corridor["userCalls"], separators=(",", ":")).encode())
reentry_corridor_digest.update(json.dumps(level_two_reentry_corridor["statusCalls"], separators=(",", ":")).encode())
reentry_corridor_digest.update(bytes.fromhex(level_two_reentry_corridor["dataSegmentSha256"]))
for item in level_two_reentry_corridor["allocations"]:
    reentry_corridor_digest.update(struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"]))

level_two_reentry_north = []
reentry_north_digest = hashlib.sha256(bytes.fromhex(reentry_corridor_digest.hexdigest()))
for y in range(21, 4, -1):
    n["user_calls"].clear()
    n["status_calls"].clear()
    n["invoke_transition_action"](1)
    assert cpu.reg_read(UC_X86_REG_AX) == 1
    data, state, calendar, map_hash = capture_state()
    assert (data[0x4E23], data[0x4E22]) == (12, y)
    step = dict(action=1, nativeReturn=1, state=state, calendarEffects=calendar,
                map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash,
                level=data[0x0096:0x0098].hex(), dimensions=data[0x0388:0x038C].hex(),
                levelTable=data[0x3D96:0x4186].hex(), userCalls=n["user_calls"].copy(),
                statusCalls=n["status_calls"].copy(), allocations=capture_allocations(),
                dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest())
    level_two_reentry_north.append(step)
    reentry_north_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    for name in state_ranges:
        reentry_north_digest.update(bytes.fromhex(step["state"][name]))
    for name in calendar_ranges:
        reentry_north_digest.update(bytes.fromhex(step["calendarEffects"][name]))
    reentry_north_digest.update(bytes.fromhex(step["level"]))
    reentry_north_digest.update(bytes.fromhex(step["dimensions"]))
    reentry_north_digest.update(bytes.fromhex(step["levelTable"]))
    reentry_north_digest.update(bytes.fromhex(step["mapSha256"]))
    reentry_north_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    reentry_north_digest.update(json.dumps(step["statusCalls"], separators=(",", ":")).encode())
    reentry_north_digest.update(bytes.fromhex(step["dataSegmentSha256"]))
    for item in step["allocations"]:
        reentry_north_digest.update(struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"]))
    assert all(bytes.fromhex(item["hex"])[10] == 0x0E for item in step["allocations"]
               if item["handle"] in (0x606A, 0x6074, 0x607C))
assert all(not step["statusCalls"] for step in level_two_reentry_north)

before_state, before_calendar, before_map_hash = capture_state()[1:]
before_allocations = capture_allocations()
n["user_calls"].clear()
n["status_calls"].clear()
n["invoke_transition_action"](1)
assert cpu.reg_read(UC_X86_REG_AX) == 0
data, state, calendar, map_hash = capture_state()
allocations = capture_allocations()
assert state == before_state and calendar == before_calendar and map_hash == before_map_hash
assert allocations == before_allocations and not n["user_calls"] and not n["status_calls"]
level_two_reentry_north_blocked = dict(action=1, nativeReturn=0, state=state, calendarEffects=calendar,
                                       map=data[0x0CF2:0x0CF2 + 0x3000].hex(), mapSha256=map_hash,
                                       userCalls=[], statusCalls=[], allocations=allocations,
                                       dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest())

result = dict(
    sourceSha256=SOURCE_HASH, levelTwoEntryResultSha256=ENTRY_HASH,
    steps=steps, blocked=blocked, mapSha256=steps[0]["mapSha256"],
    southReturn=south_return, southReturnResultSha256=south_result_hash,
    levelOneReturn=level_one_return, levelOneReturnResultSha256=return_digest.hexdigest(),
    levelOneReturnExitStep=level_one_return_exit_step, levelOneReturnExitStepSha256=return_exit_digest.hexdigest(),
    levelTwoReentry=level_two_reentry, levelTwoReentryResultSha256=reentry_digest.hexdigest(),
    levelTwoReentryArchway=level_two_reentry_archway,
    levelTwoReentryArchwayResultSha256=reentry_archway_digest.hexdigest(),
    levelTwoReentryCorridor=level_two_reentry_corridor,
    levelTwoReentryCorridorResultSha256=reentry_corridor_digest.hexdigest(),
    levelTwoReentryNorth=level_two_reentry_north,
    levelTwoReentryNorthResultSha256=reentry_north_digest.hexdigest(),
    levelTwoReentryNorthBlocked=level_two_reentry_north_blocked,
    instructionSlices=slices, resultSha256=digest.hexdigest(),
    emulator="Unicorn UC_MODE_16 executes CASTLE2 movement, the level-two tile-event dispatcher, world clock/scheduler and creature handlers. USER calls and movable-memory backing are bounded shims; no RNG values are forced.",
    limitations=["One fresh mode0 level-two north corridor plus the horizontal hallway from x5 through x18 at y15, its southward return to the arrival archway, one return to level1, the first southward step, stair re-entry, and northward movement to the y5 wall after re-entry.",
                 "Other return states, movement directions, tile events, waking or active creatures, viewport scrolling, UI pixels and later turns remain outside this trace."],
)
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, indent=2)
    output.write("\n")
print(json.dumps({"steps": len(steps), "moved": sum(case["nativeReturn"] == 1 for case in steps),
                  "blocked": blocked["nativeReturn"] == 0, "message": steps[0]["statusCalls"],
                  "clock": steps[-1]["state"]["clock"], "southReturn": len(south_return),
                  "southReturnResultSha256": result["southReturnResultSha256"],
    "levelOneReturn": {"level": level_one_return["level"], "position": [12, 0],
                       "mapSha256": level_one_return["mapSha256"], "resultSha256": result["levelOneReturnResultSha256"]},
    "levelOneReturnExitStepSha256": result["levelOneReturnExitStepSha256"],
    "levelTwoReentry": {"level": level_two_reentry["level"], "position": [12, 24],
                        "mapSha256": level_two_reentry["mapSha256"],
                        "resultSha256": result["levelTwoReentryResultSha256"],
                        "allocations": len(level_two_reentry["allocations"])},
    "levelTwoReentryArchway": {"level": level_two_reentry_archway["level"], "position": [12, 23],
                                "mapSha256": level_two_reentry_archway["mapSha256"],
                                "resultSha256": result["levelTwoReentryArchwayResultSha256"],
                                "allocations": len(level_two_reentry_archway["allocations"]),
                                "statusCalls": level_two_reentry_archway["statusCalls"]},
    "levelTwoReentryCorridor": {"level": level_two_reentry_corridor["level"], "position": [12, 22],
                                 "mapSha256": level_two_reentry_corridor["mapSha256"],
                                 "resultSha256": result["levelTwoReentryCorridorResultSha256"],
                                 "allocations": len(level_two_reentry_corridor["allocations"]),
                                 "statusCalls": level_two_reentry_corridor["statusCalls"]},
    "levelTwoReentryNorth": {"moves": len(level_two_reentry_north),
                              "firstPosition": [12, 21], "lastPosition": [12, 5],
                              "resultSha256": result["levelTwoReentryNorthResultSha256"]},
                  "resultSha256": result["resultSha256"],
                  "output": str(OUTPUT)}, indent=2))
