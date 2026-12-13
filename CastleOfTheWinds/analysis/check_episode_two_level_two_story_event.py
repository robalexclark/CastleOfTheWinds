"""Capture the native level-two story event that activates the level-three link."""
import contextlib
import datetime
import gzip
import hashlib
import io
import json
import runpy
import struct
import sys
from pathlib import Path

from unicorn import UC_HOOK_CODE, UC_HOOK_INTR, UC_HOOK_MEM_READ, UC_HOOK_MEM_WRITE
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_CX, UC_X86_REG_DS,
                               UC_X86_REG_DX, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
ENTRY = EVIDENCE / "episode-2-level-two-entry-oracle.json.gz"
STAIR_ROUTE = EVIDENCE / "episode-2-level1-stair-route-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-two-story-event-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
generated = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in generated if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path in generated:
        if path in saved:
            path.write_bytes(saved[path])
        else:
            path.unlink(missing_ok=True)

entry = json.loads(gzip.decompress(ENTRY.read_bytes()))
stair_route = json.loads(gzip.decompress(STAIR_ROUTE.read_bytes()))
if entry["sourceSha256"] != SOURCE_HASH or stair_route["sourceSha256"] != SOURCE_HASH or \
        len(stair_route["actions"]) != 77:
    raise AssertionError("fresh level-two source fixtures target different executables or routes")

g = harness["invoke_transition_action"].__globals__
cpu, base, data, heap = g["cpu"], g["DATA_BASE"], harness["level_one_probe_data"], g["heap"]
cpu.mem_write(base, data)
heap.clear()
heap.update(harness["level_one_probe_heap"])
for handle, (pointer, length) in heap.items():
    cpu.mem_write(base + pointer, harness["level_one_probe_records"][handle])
g["next_handle"], g["next_pointer"] = harness["level_one_probe_next_handle"], harness["level_one_probe_next_pointer"]
unclassified_data_accesses = []
entry_difference_accesses = []
def capture_unclassified_data_access(cpu, access, address, size, value, user_data):
    unclassified_data_accesses.append(dict(access="read" if access == 16 else "write",
        offset=address - base, size=size, value=value,
        cs=cpu.reg_read(UC_X86_REG_CS), ip=cpu.reg_read(UC_X86_REG_IP)))
def capture_entry_difference_access(cpu, access, address, size, value, user_data):
    entry_difference_accesses.append(dict(access="read" if access == 16 else "write",
        offset=address - base, size=size, value=value,
        cs=cpu.reg_read(UC_X86_REG_CS), ip=cpu.reg_read(UC_X86_REG_IP)))
cpu.hook_add(UC_HOOK_MEM_READ | UC_HOOK_MEM_WRITE, capture_unclassified_data_access,
             begin=base + 0x0980, end=base + 0x099F)
for start, end in ((0x0A3A, 0x0A3B), (0x4186, 0x4199), (0x4EF8, 0x4F1F)):
    cpu.hook_add(UC_HOOK_MEM_READ | UC_HOOK_MEM_WRITE, capture_entry_difference_access,
                 begin=base + start, end=base + end)
corridor_steps = int(sys.argv[2]) if len(sys.argv) == 3 and sys.argv[1] == "--verify-corridor" else None
verify_search = sys.argv[1:] == ["--verify-search"]
if verify_search:
    corridor_steps = 39

def search():
    # Movement entry alone does not dispatch Search.
    entry = next(segment["address"] for segment in g["segments"]
                 if segment["original"][0x4a4:0x4a9] == bytes.fromhex("1e58904555"))
    cpu.mem_write(base + 0xe000, struct.pack("<HHH", g["WORLD_STOP"], g["movement_selector"], 42))
    for register, value in ((UC_X86_REG_CS, entry >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xe800), (UC_X86_REG_SP, 0xe000)):
        cpu.reg_write(register, value)
    cpu.emu_start(entry + 0x4a4, 0, count=30_000_000)
    assert cpu.reg_read(UC_X86_REG_IP) == g["WORLD_STOP"] and cpu.reg_read(UC_X86_REG_SP) == 0xe006

actions = stair_route["actions"]
if corridor_steps is not None:
    if corridor_steps not in range(39, 78, 2):
        raise ValueError("Expected an odd corridor length from 39 to 77.")
    actions = [8] * 15 + [1, 5] * ((corridor_steps - 39) // 2) + [7] + [8] * 23
if verify_search:
    # This fixture begins on Level 1. Both fixed-area searches cost 600 ticks.
    search()
    search()
for action in actions:
    g["invoke_transition_action"](action)
g["user_calls"].clear()
g["invoke_transition_action"](stair_route["stairEntry"]["action"])
data = bytes(cpu.mem_read(base, 0x10000))
entry_allocations = [dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                    for handle, (pointer, length) in sorted(heap.items())]
if (data[0x0096:0x0098] != bytes((2, 0)) or
        data[0x0CF2:0x0CF2 + 0x3000].hex() != stair_route["stairEntry"]["map"] or
        (corridor_steps is None and entry_allocations != stair_route["stairEntry"]["allocations"])):
    raise AssertionError("native replay did not reach the captured fresh level-two stair entry")
source_fixture_sha256 = stair_route["resultSha256"]
fresh_entry_data = data.hex()
fresh_entry_allocations = entry_allocations
data = bytearray(data)
if verify_search:
    search()
route_actions = [1] * 19 + [7] * 8
shade_approach_event = None
route_steps = []
for route_index, action in enumerate(route_actions):
    g["status_calls"].clear()
    g["user_calls"].clear()
    if route_index == 20:
        event_input = bytes(cpu.mem_read(base, 0x10000))
        event_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
        g["status_calls"].clear()
        g["user_calls"].clear()
    g["invoke_transition_action"](action)
    route_data = bytes(cpu.mem_read(base, 0x10000))
    route_allocations = [dict(handle=handle, length=length,
                              hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                         for handle, (pointer, length) in sorted(heap.items())]
    route_steps.append(dict(action=action, dataSegment=route_data.hex(), allocations=route_allocations,
                            returnAx=cpu.reg_read(UC_X86_REG_AX), statusCalls=g["status_calls"].copy(),
                            userCalls=g["user_calls"].copy()))
    if route_index == 20:
        event_result = bytes(cpu.mem_read(base, 0x10000))
        event_result_allocations = [dict(handle=handle, length=length,
                                         hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                                    for handle, (pointer, length) in sorted(heap.items())]
        shade_approach_event = dict(
            action=action, input=dict(dataSegment=event_input.hex(), allocations=event_allocations),
            result=dict(dataSegment=event_result.hex(), allocations=event_result_allocations,
                        returnAx=cpu.reg_read(UC_X86_REG_AX), statusCalls=g["status_calls"].copy(),
                        userCalls=g["user_calls"].copy()))
if (cpu.mem_read(base + 0x4E23, 2) != bytes((4, 5)) or
        cpu.mem_read(base + 0x0CF2 + (5 * 64 + 3) * 3, 3) != bytes((0x0B, 0x27, 39))):
    raise AssertionError("native route did not reach the captured shade event")
if (shade_approach_event is None or
        bytes.fromhex(shade_approach_event["input"]["dataSegment"])[0x4E23:0x4E24] != b"\x0b" or
        bytes.fromhex(shade_approach_event["input"]["dataSegment"])[0x4E22:0x4E23] != b"\x05" or
        bytes.fromhex(shade_approach_event["result"]["dataSegment"])[0x4E23:0x4E24] != b"\x0a" or
        shade_approach_event["result"]["statusCalls"] != [[0, "You see a shadowy figure on a throne, who motions to you to come closer!"]]):
    raise AssertionError("native shade-approach tile event changed position or exact message")

g["story_page_mode"] = True
for name in ("story_page_calls", "status_calls", "user_calls"):
    g[name].clear()
source = bytes(cpu.mem_read(base, 0x10000))
source_allocations = [dict(handle=handle, length=length,
                           hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                      for handle, (pointer, length) in sorted(heap.items())]
g["invoke_transition_action"](7)
result = bytes(cpu.mem_read(base, 0x10000))
event_return_ax = cpu.reg_read(UC_X86_REG_AX)
event_status_calls = g["status_calls"].copy()
result_allocations = [dict(handle=handle, length=length,
                           hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                      for handle, (pointer, length) in sorted(heap.items())]
if cpu.reg_read(UC_X86_REG_AX) != 1 or result[0x4E37] != 1 or \
        result[0x0CF2 + (14 * 64 + 9) * 3] != 0x13:
    raise AssertionError("native shade event did not set the story flag and activate the link")

g["status_calls"].clear()
descent_actions = [3] * 9 + [5] * 10 + [7] * 3 + [1]
descent_steps = []
for action in descent_actions:
    g["status_calls"].clear()
    g["user_calls"].clear()
    g["invoke_transition_action"](action)
    route_data = bytes(cpu.mem_read(base, 0x10000))
    route_allocations = [dict(handle=handle, length=length,
                              hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                         for handle, (pointer, length) in sorted(heap.items())]
    descent_steps.append(dict(action=action, dataSegment=route_data.hex(), allocations=route_allocations,
                              returnAx=cpu.reg_read(UC_X86_REG_AX), statusCalls=g["status_calls"].copy(),
                              userCalls=g["user_calls"].copy()))
source_for_descent = bytes(cpu.mem_read(base, 0x10000))
source_allocations_for_descent = [dict(handle=handle, length=length,
                                       hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                                  for handle, (pointer, length) in sorted(heap.items())]
if source_for_descent[0x4E23] != 9 or source_for_descent[0x4E22] != 14 or \
        source_for_descent[0x0CF2 + (14 * 64 + 9) * 3] != 0x13:
    raise AssertionError("native return route did not reach the activated down stair")

dos_date = datetime.date(2026, 10, 25)
dos_time = datetime.time(10, 20, 30, 400000)
dos_calls = []
def dos_interrupt(uc, interrupt, _):
    function = uc.reg_read(UC_X86_REG_AX) >> 8
    if interrupt != 0x21:
        raise AssertionError(("unexpected DOS interrupt", interrupt))
    dos_calls.append(function)
    if function == 0x2A:
        uc.reg_write(UC_X86_REG_AX, 0x2A00 | (dos_date.weekday() + 1) % 7)
        uc.reg_write(UC_X86_REG_CX, dos_date.year)
        uc.reg_write(UC_X86_REG_DX, dos_date.month << 8 | dos_date.day)
    elif function == 0x2C:
        uc.reg_write(UC_X86_REG_CX, dos_time.hour << 8 | dos_time.minute)
        uc.reg_write(UC_X86_REG_DX, dos_time.second << 8 | dos_time.microsecond // 10_000)
    else:
        raise AssertionError(f"unrecovered DOS interrupt 21h function {function:02x}")
cpu.hook_add(UC_HOOK_INTR, dos_interrupt)
generator_entry = []
first_room_placement = []
generator_exit = []
world_segment = g["segments"][7]
def capture_generator_entry(uc, address, _size, _):
    if uc.reg_read(UC_X86_REG_CS) != world_segment["address"] >> 4:
        return
    ip = uc.reg_read(UC_X86_REG_IP)
    if ip == 0x0C6C and not generator_entry:
        generator_data = bytes(uc.mem_read(base, 0x10000))
        generator_allocations = [dict(handle=handle, length=length,
                                      hex=bytes(uc.mem_read(base + pointer, length)).hex())
                                for handle, (pointer, length) in sorted(heap.items())]
        generator_entry.append(dict(dataSegment=generator_data.hex(), allocations=generator_allocations))
    elif ip == 0x17FC and not first_room_placement:
        sp = uc.reg_read(UC_X86_REG_SP)
        args = struct.unpack("<6H", uc.mem_read(base + sp, 12))
        generator_data = bytes(uc.mem_read(base, 0x10000))
        generator_allocations = [dict(handle=handle, length=length,
                                      hex=bytes(uc.mem_read(base + pointer, length)).hex())
                                for handle, (pointer, length) in sorted(heap.items())]
        first_room_placement.append(dict(stack=list(args), dataSegment=generator_data.hex(),
                                         allocations=generator_allocations))
    elif ip == 0x1048 and generator_entry and not generator_exit:
        generator_data = bytes(uc.mem_read(base, 0x10000))
        generator_allocations = [dict(handle=handle, length=length,
                                      hex=bytes(uc.mem_read(base + pointer, length)).hex())
                                for handle, (pointer, length) in sorted(heap.items())]
        generator_exit.append(dict(dataSegment=generator_data.hex(), allocations=generator_allocations,
                                   nextHandle=g["next_handle"], nextPointer=g["next_pointer"]))
cpu.hook_add(UC_HOOK_CODE, capture_generator_entry)
g["invoke_transition_action"](10)
descent_result = bytes(cpu.mem_read(base, 0x10000))
descent_allocations = [dict(handle=handle, length=length,
                            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                       for handle, (pointer, length) in sorted(heap.items())]
if struct.unpack_from("<H", descent_result, 0x0096)[0] != 3 or \
        struct.unpack_from("<HH", descent_result, 0x0388) != (48, 48) or \
        descent_result[0x4E23:0x4E25] != bytes((28, 14)) or dos_calls != [0x2A, 0x2C, 0x2A]:
    raise AssertionError(("unexpected level-three descent result", dos_calls,
                          struct.unpack_from("<H", descent_result, 0x0096)[0],
                          descent_result[0x4E23:0x4E25].hex()))
descent_status_calls = g["status_calls"].copy()
descent_user_calls = g["user_calls"].copy()
descent_dos_calls = dos_calls.copy()

# Continue once on the generated floor so the public route proves it can take a turn after entry.
g["status_calls"].clear()
g["user_calls"].clear()
g["invoke_transition_action"](1)
level_three_move_data = bytes(cpu.mem_read(base, 0x10000))
level_three_move = dict(action=1, returnAx=cpu.reg_read(UC_X86_REG_AX),
    dataSegment=level_three_move_data.hex(),
    allocations=[dict(handle=handle, length=length,
                      hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                 for handle, (pointer, length) in sorted(heap.items())],
    statusCalls=g["status_calls"].copy(), userCalls=g["user_calls"].copy())
if struct.unpack_from("<H", level_three_move_data, 0x0096)[0] != 3:
    raise AssertionError("first native movement after level-three entry left the generated floor")

g["status_calls"].clear()
g["user_calls"].clear()
g["invoke_transition_action"](1)
level_three_followup_data = bytes(cpu.mem_read(base, 0x10000))
level_three_followup = dict(action=1, returnAx=cpu.reg_read(UC_X86_REG_AX),
    dataSegment=level_three_followup_data.hex(),
    allocations=[dict(handle=handle, length=length,
                      hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                 for handle, (pointer, length) in sorted(heap.items())],
    statusCalls=g["status_calls"].copy(), userCalls=g["user_calls"].copy())
if struct.unpack_from("<H", level_three_followup_data, 0x0096)[0] != 3:
    raise AssertionError("second native movement after level-three entry left the generated floor")

level_three_continued_moves = []
for _ in range(3):
    g["status_calls"].clear()
    g["user_calls"].clear()
    g["invoke_transition_action"](1)
    continued_data = bytes(cpu.mem_read(base, 0x10000))
    level_three_continued_moves.append(dict(action=1, returnAx=cpu.reg_read(UC_X86_REG_AX),
        dataSegment=continued_data.hex(),
        allocations=[dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())],
        statusCalls=g["status_calls"].copy(), userCalls=g["user_calls"].copy()))
    if struct.unpack_from("<H", continued_data, 0x0096)[0] != 3:
        raise AssertionError("continued native movement after level-three entry left the generated floor")

g["status_calls"].clear()
g["user_calls"].clear()
stack = 0xE000
cpu.mem_write(base + stack, struct.pack("<HH", 0xFFF0, 0xD000))
for register, value in ((UC_X86_REG_CS, g["segments"][4]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(g["segments"][4]["address"] + 0x0AF6, 0xDFFF0, count=2_000_000)
if cpu.reg_read(UC_X86_REG_IP) != 0xFFF0 or cpu.reg_read(UC_X86_REG_AX) != 1:
    raise AssertionError("native Get did not complete for the level-three route floor object")
level_three_pickup_data = bytes(cpu.mem_read(base, 0x10000))
level_three_pickup = dict(returnAx=cpu.reg_read(UC_X86_REG_AX),
    dataSegment=level_three_pickup_data.hex(),
    allocations=[dict(handle=handle, length=length,
                      hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                 for handle, (pointer, length) in sorted(heap.items())],
    statusCalls=g["status_calls"].copy(), userCalls=g["user_calls"].copy())
level_three_post_pickup_moves = []
for _ in range(3):
    g["status_calls"].clear()
    g["user_calls"].clear()
    g["invoke_transition_action"](5)
    route_data = bytes(cpu.mem_read(base, 0x10000))
    level_three_post_pickup_moves.append(dict(action=5, returnAx=cpu.reg_read(UC_X86_REG_AX),
        dataSegment=route_data.hex(),
        allocations=[dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())],
        statusCalls=g["status_calls"].copy(), userCalls=g["user_calls"].copy()))
    if struct.unpack_from("<H", route_data, 0x0096)[0] != 3:
        raise AssertionError("native level-three melee approach left the generated floor")

entry_slices = entry["instructionSlices"]
segments = g["segments"]
event_segment = segments[14]["original"]
story_segment = event_segment
def code_slice(offset, length, segment_index=14):
    source_segment = story_segment if segment_index == 14 else segments[segment_index]["original"]
    code = source_segment[offset:offset + length]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code).hexdigest())

if unclassified_data_accesses:
    raise AssertionError(f"Native fresh-entry/story route accessed unclassified DS block 0980..099f: {unclassified_data_accesses}")
if entry_difference_accesses:
    raise AssertionError(f"Native fresh-entry/story route accessed mismatching C# entry bytes: {entry_difference_accesses}")

payload = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=source_fixture_sha256,
               unclassifiedDataInstructionAccessesAt0980Through099F=unclassified_data_accesses,
               freshEntryDifferenceInstructionAccesses=entry_difference_accesses,
               freshEntry=dict(dataSegment=fresh_entry_data, allocations=fresh_entry_allocations),
               routeActions=route_actions,
               routeSteps=route_steps,
               shadeApproachEvent=shade_approach_event,
               input=dict(dataSegment=source.hex(),
                          dataSegmentSha256=hashlib.sha256(source).hexdigest(),
                          allocations=source_allocations),
               instructionSlices={
                   "playerAction": entry_slices["playerAction"],
                   "eventHandler": entry_slices["connectorHandler"],
                   "storyPage": code_slice(0x1BBE, 0x15C),
                   "creatureDispatcher": code_slice(0x0ED4, 0x26E, 15),
                   "commonCreatureHandler": code_slice(0x15B0, 0x3B4, 15),
                   "defaultCreatureHandler": code_slice(0x1142, 0x46E, 15),
                   "generatedPlayerAttackDispatch": dict(segmentIndex=5, offset=0x125A, length=0x24,
                       sha256=hashlib.sha256(segments[5]["original"][0x125A:0x127E]).hexdigest()),
                   "generatedFloorGet": dict(segmentIndex=4, offset=0x0AF6, length=820,
                       sha256=hashlib.sha256(segments[4]["original"][0x0AF6:0x0E2A]).hexdigest()),
                   "generatedLevelClock": dict(segmentIndex=2, offset=0x0846, length=0x91,
                       sha256=hashlib.sha256(segments[2]["original"][0x0846:0x08D7]).hexdigest()),
                   "generatedLevelBuilder": dict(segmentIndex=7, offset=0x0C6C, length=0x3DD,
                       sha256=hashlib.sha256(segments[7]["original"][0x0C6C:0x1049]).hexdigest())},
               result=dict(returnAx=event_return_ax, dataSegment=result.hex(),
                           dataSegmentSha256=hashlib.sha256(result).hexdigest(),
                           allocations=result_allocations,
                           statusCalls=event_status_calls, userCalls=g["user_calls"].copy(),
                           storyPageCalls=g["story_page_calls"].copy()),
               descent=dict(routeActions=descent_actions, routeSteps=descent_steps,
                            sourceDataSegment=source_for_descent.hex(),
                            sourceDataSegmentSha256=hashlib.sha256(source_for_descent).hexdigest(),
                            sourceAllocations=source_allocations_for_descent, action=10,
                            dosDate=dos_date.isoformat(), dosTime="10:20:30.40", dosCalls=descent_dos_calls,
                            resultDataSegment=descent_result.hex(),
                            resultDataSegmentSha256=hashlib.sha256(descent_result).hexdigest(),
                            allocations=descent_allocations, generatorEntry=generator_entry,
                            firstRoomPlacement=first_room_placement, generatorExit=generator_exit,
                            statusCalls=descent_status_calls, userCalls=descent_user_calls),
               levelThreeMove=level_three_move,
               levelThreeFollowup=level_three_followup,
               levelThreeContinuedMoves=level_three_continued_moves,
               levelThreePickup=level_three_pickup,
               levelThreePostPickupMoves=level_three_post_pickup_moves)
if corridor_steps is not None:
    reference = json.loads(gzip.decompress(OUTPUT.read_bytes()))["descent"]
    delta = (77 - corridor_steps) * 25 - (1800 if verify_search else 0)
    for block, records in (("sourceDataSegment", "sourceAllocations"), ("resultDataSegment", "allocations")):
        expected = bytearray.fromhex(reference[block])
        clock = struct.unpack_from("<I", expected, 0x3d0a)[0] - delta
        struct.pack_into("<I", expected, 0x3d0a, clock)
        expected[0x4d5b:0x4d5f] = bytes(((clock-1)//600, (clock-1)//50%12, (clock-1)//10%5, (clock-1)%10))
        assert expected[:0x6000] == bytes.fromhex(payload["descent"][block])[:0x6000], block
        roster = struct.unpack_from("<H", expected, 0x4fd2)[0]
        raw = bytes.fromhex(next(r["hex"] for r in reference[records] if r["handle"] == roster))
        actors = struct.unpack_from(f"<{int.from_bytes(raw[:2], 'little')}H", raw, 4)
        for record in reference[records]:
            if record["handle"] in actors:
                actor = bytearray.fromhex(record["hex"])
                struct.pack_into("<I", actor, 14, struct.unpack_from("<I", actor, 14)[0] - delta)
                record["hex"] = actor.hex()
        assert reference[records] == payload["descent"][records], records
    print(f"PASS native Shade descent with {corridor_steps} corridor steps and {3 if verify_search else 0} searches")
    raise SystemExit(0)
encoded = json.dumps(payload, sort_keys=True, separators=(",", ":")).encode()
with OUTPUT.open("wb") as output:
    with gzip.GzipFile(fileobj=output, mode="wb", mtime=0, compresslevel=9) as compressed:
        compressed.write(encoded)
print(f"Wrote {OUTPUT.relative_to(ROOT)} ({len(encoded)} bytes uncompressed)")
print(f"route reaches shade at (4,5); action7 sets link tile 0x13 and page flag; {len(source_allocations)} allocations")
