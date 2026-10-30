"""Capture C2's level-six down stair and native level-seven construction."""
import contextlib
import gzip
import hashlib
import io
import json
import os
import runpy
import struct
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_IP, UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-level-seven-transition-episode-2.json.gz"
MOVEMENT_TREE_OUTPUT = EVIDENCE / "episode-2-level-six-movement-tree-oracle.json.gz"

with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))

native = episode["native"]
episode["level_six_clock_override"][0] = True
globals_ = native["globals_"]
cpu, base = native["cpu"], native["base"]
heap = globals_["heap"]
global_blocks = globals_["global_blocks"]
level_six = episode["level6"]
level_six_action = episode["stair_action"]
source_state = level_six_action["state"]

data = bytes.fromhex(source_state["dataSegment"])
cpu.mem_write(base, data)
heap.clear()
for allocation in source_state["allocations"]:
    handle = allocation["handle"]
    pointer = struct.unpack_from("<H", data, handle)[0]
    raw = bytes.fromhex(allocation["hex"])
    heap[handle] = pointer, len(raw)
    cpu.mem_write(base + pointer, raw)
global_blocks.clear()
for allocation in source_state["globalAllocations"]:
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    global_blocks[allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
globals_["next_handle"], globals_["next_pointer"] = source_state["nextHandle"], source_state["nextPointer"]
globals_["next_global_handle"][0] = source_state["nextGlobalHandle"]
globals_["next_global_offset"][0] = source_state["nextGlobalOffset"]
globals_["next_global_segment"][0] = source_state["nextGlobalSegment"]
episode["reusable_local_blocks"].clear()
if native["capture"]()["sha256"] != source_state["sha256"]:
    raise RuntimeError("Restored native level-six action state does not reproduce its captured digest.")

for name, value in (("stage_captures", {}), ("container_calls", []), ("item_property_calls", []),
                    ("special_room_stages", []), ("special_room_dispatcher_stages", {}),
                    ("special_room_placement_calls", []), ("special_room_creature_calls", [])):
    native[name][7] = value

generation_stages = {}

def capture_generation_stage(uc, address, _size, _user):
    offset = address - native["segments"][7]["address"]
    if offset not in (0x0c6c, 0x0a10):
        return
    stage_data = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    generation_stages["input" if offset == 0x0c6c else "output"] = dict(
        dataSegment=stage_data.hex(), allocations=allocations,
        nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])

generation_hooks = [cpu.hook_add(UC_HOOK_CODE, capture_generation_stage,
    begin=native["segments"][7]["address"] + offset,
    end=native["segments"][7]["address"] + offset) for offset in (0x0c6c, 0x0a10)]
stair = 0x3da2 + 6 * 36 + 2 * 4
y, x = data[stair], data[stair + 1]
cell = 0x0cf2 + (y * 64 + x) * 3
if data[cell] != 0x13 or data[cell + 2] != 0:
    raise RuntimeError("Captured level-six down stair no longer matches its map descriptor.")
data = bytearray(data)
data[0x4e22], data[0x4e23] = y, x
cpu.mem_write(base, bytes(data))
source = native["capture"]()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    trace = native["stop_transition_trace"]()
    for hook in generation_hooks:
        cpu.hook_del(hook)
state = native["capture"]()
result_data = bytes.fromhex(state["dataSegment"])
if struct.unpack_from("<H", result_data, 0x0096)[0] != 7 or \
        struct.unpack_from("<HH", result_data, 0x0388) != (64, 64):
    raise RuntimeError("Native level-six down stair did not construct the expected level-seven floor.")
return_source = state
native["start_transition_trace"]()
try:
    native["invoke_player_action"](9)
finally:
    return_trace = native["stop_transition_trace"]()
return_state = native["capture"]()
returned_data = bytes.fromhex(return_state["dataSegment"])
if struct.unpack_from("<H", returned_data, 0x0096)[0] != 6:
    raise RuntimeError("Native level-seven up stair did not restore its cached level-six floor.")

def restore_native_state(saved):
    saved_data = bytes.fromhex(saved["dataSegment"])
    cpu.mem_write(base, saved_data)
    heap.clear()
    for allocation in saved["allocations"]:
        handle = allocation["handle"]
        pointer = struct.unpack_from("<H", saved_data, handle)[0]
        raw = bytes.fromhex(allocation["hex"])
        heap[handle] = pointer, len(raw)
        cpu.mem_write(base + pointer, raw)
    global_blocks.clear()
    for allocation in saved["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        global_blocks[allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    globals_["next_handle"], globals_["next_pointer"] = saved["nextHandle"], saved["nextPointer"]
    globals_["next_global_handle"][0] = saved["nextGlobalHandle"]
    globals_["next_global_offset"][0] = saved["nextGlobalOffset"]
    globals_["next_global_segment"][0] = saved["nextGlobalSegment"]
    episode["reusable_local_blocks"].clear()

level6_initial_movement_cases = []
for action in range(1, 9):
    restore_native_state(source_state)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    action_state = native["capture"]()
    action_data = bytes.fromhex(action_state["dataSegment"])
    if struct.unpack_from("<H", action_data, 0x0096)[0] != 6:
        raise RuntimeError(f"Fresh native level-six movement action{action} left the generated floor.")
    level6_initial_movement_cases.append(dict(action=action, source=source_state,
                                               trace=action_trace, state=action_state))

level6_initial_movement_followup = []
level6_initial_movement_tree = []
for initial in level6_initial_movement_cases:
    restore_native_state(initial["state"])
    followup_source = native["capture"]()
    for action in range(1, 9):
        restore_native_state(followup_source)
        globals_["status_calls"].clear()
        globals_["user_calls"].clear()
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            action_trace = native["stop_transition_trace"]()
        action_state = native["capture"]()
        action_data = bytes.fromhex(action_state["dataSegment"])
        if struct.unpack_from("<H", action_data, 0x0096)[0] != 6:
            raise RuntimeError(f"Native level-six follow-up movement action{action} left the generated floor.")
        case = dict(initialAction=initial["action"], action=action, source=followup_source,
                    trace=action_trace, state=action_state)
        level6_initial_movement_tree.append(case)
        if initial["action"] == 3:
            level6_initial_movement_followup.append(dict(action=action, source=followup_source,
                                                         trace=action_trace, state=action_state))
if len(level6_initial_movement_tree) != 64 or len(level6_initial_movement_followup) != 8:
    raise RuntimeError("Native fresh level-six movement tree did not capture all64 second actions.")

level6_initial_movement_third = []
for second in level6_initial_movement_tree:
    restore_native_state(second["state"])
    third_source = native["capture"]()
    for action in range(1, 9):
        restore_native_state(third_source)
        globals_["status_calls"].clear()
        globals_["user_calls"].clear()
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            action_trace = native["stop_transition_trace"]()
        action_state = native["capture"]()
        action_data = bytes.fromhex(action_state["dataSegment"])
        if struct.unpack_from("<H", action_data, 0x0096)[0] != 6:
            raise RuntimeError(f"Native level-six third movement action{action} left the generated floor.")
        level6_initial_movement_third.append(dict(initialAction=second["initialAction"],
            secondAction=second["action"], action=action, source=third_source,
            trace=action_trace, state=action_state))

selected_level_six_third = next(case for case in level6_initial_movement_third
    if (case["initialAction"], case["secondAction"], case["action"]) == (3, 3, 3))
restore_native_state(selected_level_six_third["state"])
level6_initial_movement_fourth_source = native["capture"]()
level6_initial_movement_fourth = []
for action in range(1, 9):
    restore_native_state(level6_initial_movement_fourth_source)
    globals_["status_calls"].clear()
    globals_["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level6_initial_movement_fourth.append(dict(firstAction=3, secondAction=3, thirdAction=3,
        action=action, source=level6_initial_movement_fourth_source,
        trace=action_trace, state=native["capture"]()))

level6_initial_movement_fifth = []
for fourth in level6_initial_movement_fourth:
    restore_native_state(fourth["state"])
    fifth_source = native["capture"]()
    for action in range(1, 9):
        restore_native_state(fifth_source)
        globals_["status_calls"].clear()
        globals_["user_calls"].clear()
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            action_trace = native["stop_transition_trace"]()
        action_state = native["capture"]()
        action_data = bytes.fromhex(action_state["dataSegment"])
        if struct.unpack_from("<H", action_data, 0x0096)[0] != 6:
            raise RuntimeError(f"Native level-six fifth movement action{action} left the generated floor.")
        level6_initial_movement_fifth.append(dict(firstAction=3, secondAction=3, thirdAction=3,
            fourthAction=fourth["action"], action=action, source=fifth_source,
            trace=action_trace, state=action_state))

selected_level_six_fifth = next(case for case in level6_initial_movement_fifth
    if (case["fourthAction"], case["action"]) == (3, 3))
restore_native_state(selected_level_six_fifth["state"])
level6_initial_movement_sixth_source = native["capture"]()
level6_initial_movement_sixth = []
for action in range(1, 9):
    restore_native_state(level6_initial_movement_sixth_source)
    globals_["status_calls"].clear()
    globals_["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    action_state = native["capture"]()
    action_data = bytes.fromhex(action_state["dataSegment"])
    if struct.unpack_from("<H", action_data, 0x0096)[0] != 6:
        raise RuntimeError(f"Native level-six sixth movement action{action} left the generated floor.")
    level6_initial_movement_sixth.append(dict(firstAction=3, secondAction=3, thirdAction=3,
        fourthAction=3, fifthAction=3, action=action, source=level6_initial_movement_sixth_source,
        trace=action_trace, state=action_state))

selected_level_six_sixth = next(case for case in level6_initial_movement_sixth if case["action"] == 5)
restore_native_state(selected_level_six_sixth["state"])
level6_initial_movement_seventh_source = native["capture"]()
level6_initial_movement_seventh = []
for action in range(1, 9):
    restore_native_state(level6_initial_movement_seventh_source)
    globals_["status_calls"].clear()
    globals_["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    action_state = native["capture"]()
    action_data = bytes.fromhex(action_state["dataSegment"])
    if struct.unpack_from("<H", action_data, 0x0096)[0] != 6:
        raise RuntimeError(f"Native level-six seventh movement action{action} left the generated floor.")
    level6_initial_movement_seventh.append(dict(firstAction=3, secondAction=3, thirdAction=3,
        fourthAction=3, fifthAction=3, sixthAction=selected_level_six_sixth["action"], action=action,
        source=level6_initial_movement_seventh_source, trace=action_trace, state=action_state))

restore_native_state(source_state)
level6_fresh_south_route = []
for action in [5] * 7:
    route_source = native["capture"]()
    globals_["status_calls"].clear()
    globals_["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        route_trace = native["stop_transition_trace"]()
    route_state = native["capture"]()
    if struct.unpack_from("<H", bytes.fromhex(route_state["dataSegment"]), 0x0096)[0] != 6:
        raise RuntimeError("Fresh level-six south route unexpectedly left the floor before the stair action.")
    level6_fresh_south_route.append(dict(action=action, source=route_source, trace=route_trace, state=route_state))
level6_fresh_south_stair_source = native["capture"]()
globals_["status_calls"].clear()
globals_["user_calls"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    level6_fresh_south_stair_trace = native["stop_transition_trace"]()
level6_fresh_south_stair_entry = native["capture"]()

restore_native_state(return_state)
# Keep the synthetic global-heap growth below DS; the captured return has filled E000/F000.
globals_["next_global_segment"][0] = 0x5000
globals_["next_global_offset"][0] = 0x1000
reentry_memory = bytes(cpu.mem_read(0, 0x200000))
reentry_heap = heap.copy()
reentry_blocks = {handle: block.copy() for handle, block in global_blocks.items()}
reentry_allocator = (globals_["next_handle"], globals_["next_pointer"],
                     globals_["next_global_handle"][0], globals_["next_global_offset"][0],
                     globals_["next_global_segment"][0])
reentry_local_blocks = episode["reusable_local_blocks"].copy()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    level6_reentry_trace = native["stop_transition_trace"]()
level6_reentry_state = native["capture"]()
reentry_data = bytes.fromhex(level6_reentry_state["dataSegment"])
if struct.unpack_from("<H", reentry_data, 0x0096)[0] != 7:
    raise RuntimeError("Native level-six down stair did not restore the cached level-seven floor.")
level6_reentry = dict(action=10, source=return_state, trace=level6_reentry_trace,
                      state=level6_reentry_state)
level7_reentry_memory = bytes(cpu.mem_read(0, 0x200000))
level7_reentry_movement = []
for action in range(1, 9):
    cpu.mem_write(0, level7_reentry_memory)
    restore_native_state(level6_reentry_state)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        movement_trace = native["stop_transition_trace"]()
    movement_state = native["capture"]()
    movement_data = bytes.fromhex(movement_state["dataSegment"])
    if struct.unpack_from("<H", movement_data, 0x0096)[0] != 7:
        raise RuntimeError(f"Native level-seven re-entry movement action{action} left the cached floor.")
    level7_reentry_movement.append(dict(action=action, source=level6_reentry_state,
                                        trace=movement_trace, state=movement_state))
cpu.mem_write(0, reentry_memory)
heap.clear()
heap.update(reentry_heap)
global_blocks.clear()
global_blocks.update(reentry_blocks)
(globals_["next_handle"], globals_["next_pointer"], globals_["next_global_handle"][0],
 globals_["next_global_offset"][0], globals_["next_global_segment"][0]) = reentry_allocator
episode["reusable_local_blocks"][:] = reentry_local_blocks

level6_movement_cases = []
for action in range(1, 9):
    restore_native_state(return_state)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    action_state = native["capture"]()
    action_data = bytes.fromhex(action_state["dataSegment"])
    if struct.unpack_from("<H", action_data, 0x0096)[0] != 6:
        raise RuntimeError(f"Native level-six movement action{action} left the cached floor.")
    level6_movement_cases.append(dict(action=action, source=return_state,
                                      trace=action_trace, state=action_state))

movement_cases = []
for action in range(1, 9):
    restore_native_state(state)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    action_state = native["capture"]()
    action_data = bytes.fromhex(action_state["dataSegment"])
    if struct.unpack_from("<H", action_data, 0x0096)[0] != 7:
        raise RuntimeError(f"Native level-seven movement action{action} left the generated floor.")
    movement_cases.append(dict(action=action, source=state, trace=action_trace, state=action_state))
movement_positions = [[case["action"], bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                       bytes.fromhex(case["state"]["dataSegment"])[0x4e22]] for case in movement_cases]

movement_followups = []
for first in movement_cases:
    for action in range(1, 9):
        restore_native_state(first["state"])
        native["globals_"]["status_calls"].clear()
        native["globals_"]["user_calls"].clear()
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            action_trace = native["stop_transition_trace"]()
        action_state = native["capture"]()
        action_data = bytes.fromhex(action_state["dataSegment"])
        if struct.unpack_from("<H", action_data, 0x0096)[0] != 7:
            raise RuntimeError(f"Native level-seven follow-up action{action} left the generated floor.")
        movement_followups.append(dict(firstAction=first["action"], action=action,
                                       source=first["state"], trace=action_trace, state=action_state))

movement_third_actions = []
for second in movement_followups:
    for action in range(1, 9):
        restore_native_state(second["state"])
        native["globals_"]["status_calls"].clear()
        native["globals_"]["user_calls"].clear()
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            action_trace = native["stop_transition_trace"]()
        action_state = native["capture"]()
        action_data = bytes.fromhex(action_state["dataSegment"])
        if struct.unpack_from("<H", action_data, 0x0096)[0] != 7:
            raise RuntimeError(f"Native level-seven third action{action} left the generated floor.")
        movement_third_actions.append(dict(firstAction=second["firstAction"],
                                           secondAction=second["action"], action=action,
                                           source=second["state"], trace=action_trace, state=action_state))

route_fork = next(case for case in movement_third_actions
                  if case["firstAction"] == 5 and case["secondAction"] == 5 and case["action"] == 5)
route_fourth_actions = []
for action in range(1, 9):
    restore_native_state(route_fork["state"])
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    action_state = native["capture"]()
    action_data = bytes.fromhex(action_state["dataSegment"])
    if struct.unpack_from("<H", action_data, 0x0096)[0] != 7:
        raise RuntimeError(f"Native level-seven route-fork action{action} left the generated floor.")
    route_fourth_actions.append(dict(prefix=[5, 5, 5], action=action,
                                     source=route_fork["state"], trace=action_trace, state=action_state))

# Follow the ordinary route to the hidden wall beside the entry room, then record
# two Search attempts so the native scheduler's interruption path stays explicit.
search_entries = []
search_segments = [(index, segment) for index, segment in enumerate(native["segments"])
                   if segment["original"][0x16aa:0x16af] == bytes.fromhex("1e58904555")]
if len(search_segments) != 1:
    raise RuntimeError(f"Expected one C2 1028:16aa code segment, found {[index for index, _ in search_segments]}.")
search_segment_index, search_segment = search_segments[0]
dispatcher = next(segment for segment in native["segments"]
                  if segment["original"][0x04a4:0x04a9] == bytes.fromhex("1e58904555"))
def invoke_dispatcher(action):
    stack = 0xC000
    selector = native["segments"][7]["address"] >> 4
    cpu.mem_write(base + stack, struct.pack("<HHH", 0x2f00, selector, action))
    for register, value in ((native["UC_X86_REG_CS"], dispatcher["address"] >> 4),
                            (native["UC_X86_REG_DS"], 0xD000),
                            (native["UC_X86_REG_SS"], 0xD000),
                            (native["UC_X86_REG_BP"], stack - 0x200),
                            (native["UC_X86_REG_SP"], stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(dispatcher["address"] + 0x04a4, 0, count=30_000_000)
    if (cpu.reg_read(native["UC_X86_REG_CS"]), cpu.reg_read(native["UC_X86_REG_IP"]),
            cpu.reg_read(native["UC_X86_REG_SP"])) != (selector, 0x2f00, stack + 6):
        raise RuntimeError(f"C2 native action{action} did not return through the dispatcher sentinel.")
def capture_search_entry(uc, address, _size, _user):
    if address == search_segment["address"] + 0x16aa:
        search_entries.append(dict(segmentIndex=search_segment_index,
                                   x=uc.mem_read(base + 0x4e23, 1)[0],
                                   y=uc.mem_read(base + 0x4e22, 1)[0],
                                   clock=struct.unpack("<I", uc.mem_read(base + 0x3d0a, 4))[0]))
search_entry_hook = cpu.hook_add(UC_HOOK_CODE, capture_search_entry,
                                 begin=search_segment["address"] + 0x16aa,
                                 end=search_segment["address"] + 0x16aa)
restore_native_state(state)
secret_approach = []
for action in (5, 5, 5, 4, 4, 4, 42, 42):
    action_source = native["capture"]()
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        invoke_dispatcher(action) if action == 42 else native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    secret_approach.append(dict(action=action, source=action_source, trace=action_trace,
                                state=native["capture"]()))
restore_native_state(secret_approach[6]["state"])
native["globals_"]["status_calls"].clear()
native["globals_"]["user_calls"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](5)
finally:
    hidden_door_trace = native["stop_transition_trace"]()
hidden_door_entry = dict(action=5, source=secret_approach[6]["state"],
                         trace=hidden_door_trace, state=native["capture"]())
cpu.hook_del(search_entry_hook)
restore_native_state(hidden_door_entry["state"])
level7_descent_route = []
for action in ([8, 7, 7, 8, 7, 8, 8] + [7] * 23 + [6, 5, 5, 5, 5, 6, 4] + [3] * 9):
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        invoke_dispatcher(action)
    finally:
        route_trace = native["stop_transition_trace"]()
    route_state = native["capture"]()
    route_data = bytes.fromhex(route_state["dataSegment"])
    level7_descent_route.append(dict(action=action, trace=route_trace, state=route_state))
if (route_data[0x4e23], route_data[0x4e22]) != (30, 12) or route_data[0x0cf2 + (12 * 64 + 30) * 3] != 0x13:
    raise RuntimeError("Native level-seven route no longer reaches the captured second down stair.")
level8_descent_source = native["capture"]()
for name, value in (("stage_captures", {}), ("container_calls", []), ("item_property_calls", []),
                    ("special_room_stages", []), ("special_room_dispatcher_stages", {}),
                    ("special_room_placement_calls", []), ("special_room_creature_calls", [])):
    native[name][8] = value
level8_generation_stages = {}

def capture_level8_generation_stage(uc, address, _size, _user):
    offset = address - native["segments"][7]["address"]
    if offset not in (0x0c6c, 0x0a10):
        return
    stage_data = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    level8_generation_stages["input" if offset == 0x0c6c else "output"] = dict(
        dataSegment=stage_data.hex(), allocations=allocations,
        nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])

level8_generation_hooks = [cpu.hook_add(UC_HOOK_CODE, capture_level8_generation_stage,
    begin=native["segments"][7]["address"] + offset,
    end=native["segments"][7]["address"] + offset) for offset in (0x0c6c, 0x0a10)]
native["globals_"]["status_calls"].clear()
native["globals_"]["user_calls"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    level8_descent_trace = native["stop_transition_trace"]()
    for hook in level8_generation_hooks:
        cpu.hook_del(hook)
level8_descent_state = native["capture"]()
level8_data = bytes.fromhex(level8_descent_state["dataSegment"])
if struct.unpack_from("<H", level8_data, 0x0096)[0] != 8:
    raise RuntimeError("Native level-seven second down stair no longer constructs level eight.")
level8_movement = []
for action in range(1, 9):
    restore_native_state(level8_descent_state)
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level8_movement.append(dict(action=action, trace=action_trace, state=native["capture"]()))
restore_native_state(level8_descent_state)
level8_east_route = []
for _ in range(12):
    route_source = native["capture"]()
    source_data = bytes.fromhex(route_source["dataSegment"])
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](3)
    finally:
        action_trace = native["stop_transition_trace"]()
    route_state = native["capture"]()
    route_data = bytes.fromhex(route_state["dataSegment"])
    level8_east_route.append(dict(action=3, source=route_source, trace=action_trace, state=route_state))
    if (route_data[0x4e23], route_data[0x4e22]) == (source_data[0x4e23], source_data[0x4e22]):
        break
level8_east_continuation = []
for _ in range(20):
    route_source = native["capture"]()
    source_data = bytes.fromhex(route_source["dataSegment"])
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](3)
    finally:
        action_trace = native["stop_transition_trace"]()
    route_state = native["capture"]()
    route_data = bytes.fromhex(route_state["dataSegment"])
    level8_east_continuation.append(dict(action=3, source=route_source, trace=action_trace, state=route_state))
    if (route_data[0x4e23], route_data[0x4e22]) == (source_data[0x4e23], source_data[0x4e22]):
        break
level8_post_corridor_source = native["capture"]()
level8_post_corridor_movement = []
for action in range(1, 9):
    restore_native_state(level8_post_corridor_source)
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level8_post_corridor_movement.append(dict(action=action, trace=action_trace, state=native["capture"]()))
level8_after_north_source = next(case["state"] for case in level8_post_corridor_movement if case["action"] == 2)
level8_after_north_movement = []
for action in range(1, 9):
    restore_native_state(level8_after_north_source)
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level8_after_north_movement.append(dict(action=action, trace=action_trace, state=native["capture"]()))
level8_north_east_route = []
restore_native_state(level8_after_north_source)
for _ in range(20):
    route_source = native["capture"]()
    source_data = bytes.fromhex(route_source["dataSegment"])
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](3)
    finally:
        action_trace = native["stop_transition_trace"]()
    route_state = native["capture"]()
    route_data = bytes.fromhex(route_state["dataSegment"])
    level8_north_east_route.append(dict(action=3, source=route_source, trace=action_trace, state=route_state))
    if (route_data[0x4e23], route_data[0x4e22]) == (source_data[0x4e23], source_data[0x4e22]):
        break
level8_north_east_source = native["capture"]()
level8_after_north_east_movement = []
for action in range(1, 9):
    restore_native_state(level8_north_east_source)
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level8_after_north_east_movement.append(dict(action=action, trace=action_trace, state=native["capture"]()))
restore_native_state(level8_north_east_source)
level8_upper_corridor_source = next(case["state"] for case in level8_after_north_east_movement if case["action"] == 1)
level8_after_upper_corridor_movement = []
for action in range(1, 9):
    restore_native_state(level8_upper_corridor_source)
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level8_after_upper_corridor_movement.append(dict(action=action, trace=action_trace, state=native["capture"]()))
restore_native_state(level8_upper_corridor_source)
level8_upper_corridor_west_route = []
for _ in range(20):
    route_source = native["capture"]()
    source_data = bytes.fromhex(route_source["dataSegment"])
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](7)
    finally:
        action_trace = native["stop_transition_trace"]()
    route_state = native["capture"]()
    route_data = bytes.fromhex(route_state["dataSegment"])
    level8_upper_corridor_west_route.append(dict(action=7, source=route_source, trace=action_trace, state=route_state))
    if (route_data[0x4e23], route_data[0x4e22]) == (source_data[0x4e23], source_data[0x4e22]):
        break
level8_after_west_source = native["capture"]()
level8_after_west_movement = []
for action in range(1, 9):
    restore_native_state(level8_after_west_source)
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level8_after_west_movement.append(dict(action=action, trace=action_trace, state=native["capture"]()))
level8_west_route_source = next(case["state"] for case in level8_after_west_movement if case["action"] == 6)
level8_after_west_route_movement = []
for action in range(1, 9):
    restore_native_state(level8_west_route_source)
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level8_after_west_route_movement.append(dict(action=action, trace=action_trace, state=native["capture"]()))
level8_west_south_source = next(case["state"] for case in level8_after_west_route_movement if case["action"] == 4)
level8_after_west_south_movement = []
for action in range(1, 9):
    restore_native_state(level8_west_south_source)
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level8_after_west_south_movement.append(dict(action=action, trace=action_trace, state=native["capture"]()))
level8_west_south_route = []
restore_native_state(next(case["state"] for case in level8_after_west_south_movement if case["action"] == 5))
for _ in range(20):
    route_source = native["capture"]()
    source_data = bytes.fromhex(route_source["dataSegment"])
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](5)
    finally:
        action_trace = native["stop_transition_trace"]()
    route_state = native["capture"]()
    route_data = bytes.fromhex(route_state["dataSegment"])
    level8_west_south_route.append(dict(action=5, source=route_source, trace=action_trace, state=route_state))
    if (route_data[0x4e23], route_data[0x4e22]) == (source_data[0x4e23], source_data[0x4e22]):
        break
level8_west_south_route_endpoint = native["capture"]()
level8_search_source = level8_west_south_route_endpoint
level8_memory = bytes(cpu.mem_read(0, 0x200000))
native["globals_"]["status_calls"].clear()
native["globals_"]["user_calls"].clear()
native["start_transition_trace"]()
try:
    invoke_dispatcher(42)
finally:
    level8_search_trace = native["stop_transition_trace"]()
level8_search_state = native["capture"]()
cpu.mem_write(0, level8_memory)
restore_native_state(level8_search_state)
level8_hidden_wall_route = []
for action in (1, 1, 1, 3, 3, 1):
    route_source = native["capture"]()
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level8_hidden_wall_route.append(dict(action=action, source=route_source, trace=action_trace,
                                         state=native["capture"]()))
level8_hidden_wall_searches = []
for _ in range(2):
    search_source = native["capture"]()
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        invoke_dispatcher(42)
    finally:
        action_trace = native["stop_transition_trace"]()
    search_state = native["capture"]()
    level8_hidden_wall_searches.append(dict(source=search_source, trace=action_trace, state=search_state))
level8_hidden_door_attempt_source = native["capture"]()
native["globals_"]["status_calls"].clear()
native["globals_"]["user_calls"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](1)
finally:
    level8_hidden_door_attempt_trace = native["stop_transition_trace"]()
level8_hidden_door_attempt = dict(source=level8_hidden_door_attempt_source,
                                  trace=level8_hidden_door_attempt_trace, state=native["capture"]())
cpu.mem_write(0, level8_memory)
restore_native_state(level8_search_source)
level8_after_west_south_route_movement = []
for action in range(1, 9):
    restore_native_state(level8_west_south_route_endpoint)
    native["globals_"]["status_calls"].clear()
    native["globals_"]["user_calls"].clear()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        action_trace = native["stop_transition_trace"]()
    level8_after_west_south_route_movement.append(dict(action=action, trace=action_trace, state=native["capture"]()))
restore_native_state(level8_descent_state)
globals_["next_global_segment"][0] = 0x5000
globals_["next_global_offset"][0] = 0x1000
cpu.mem_write(base + 0x4e23, bytes([22]))
cpu.mem_write(base + 0x4e22, bytes([1]))
for name, value in (("stage_captures", {}), ("container_calls", []), ("item_property_calls", []),
                    ("special_room_stages", []), ("special_room_dispatcher_stages", {}),
                    ("special_room_placement_calls", []), ("special_room_creature_calls", [])):
    native[name][9] = value
level9_descent_source = native["capture"]()
level9_generation_stages = {}
level9_cache_save_input = {}
level9_item_factory_calls = []
pending_level9_item_factory_calls = {}
factory_segment = next(segment for segment in native["segments"]
                       if segment["original"][0x07c0:0x07c5] == bytes.fromhex("1e58904555"))
cache_save_segment = native["segments"][19]

def capture_level9_cache_save_input(uc, address, _size, _user):
    if address == cache_save_segment["address"] + 0x1d8e:
        level9_cache_save_input["state"] = native["capture"]()

level9_cache_save_hook = cpu.hook_add(UC_HOOK_CODE, capture_level9_cache_save_input,
    begin=cache_save_segment["address"] + 0x1d8e,
    end=cache_save_segment["address"] + 0x1d8e)

def trace_level9_item_factory(uc, address, _size, _user):
    cs = uc.reg_read(UC_X86_REG_CS)
    ip = uc.reg_read(UC_X86_REG_IP)
    pending = pending_level9_item_factory_calls.get((cs, ip))
    completed = pending.pop() if pending else None
    if pending == []:
        del pending_level9_item_factory_calls[(cs, ip)]
    if completed is not None:
        completed.update(result=uc.reg_read(UC_X86_REG_AX),
                         randomAfter=struct.unpack("<I", uc.mem_read(base + 0x4fca, 4))[0])
    if cs == factory_segment["address"] >> 4 and address in (
            factory_segment["address"] + 0x07c0, factory_segment["address"] + 0x0162):
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, *arguments = struct.unpack("<6H", uc.mem_read(base + sp, 12))
        operation = "factory" if address == factory_segment["address"] + 0x07c0 else "append"
        call = dict(operation=operation, arguments=arguments,
                    randomBefore=struct.unpack("<I", uc.mem_read(base + 0x4fca, 4))[0])
        level9_item_factory_calls.append(call)
        pending_level9_item_factory_calls.setdefault((return_cs, return_ip), []).append(call)

level9_item_factory_hook = cpu.hook_add(UC_HOOK_CODE, trace_level9_item_factory)

def capture_level9_generation_stage(uc, address, _size, _user):
    offset = address - native["segments"][7]["address"]
    if offset not in (0x0c6c, 0x0a10):
        return
    stage_data = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    level9_generation_stages["input" if offset == 0x0c6c else "output"] = dict(
        dataSegment=stage_data.hex(), allocations=allocations,
        nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])

level9_generation_hooks = [cpu.hook_add(UC_HOOK_CODE, capture_level9_generation_stage,
    begin=native["segments"][7]["address"] + offset,
    end=native["segments"][7]["address"] + offset) for offset in (0x0c6c, 0x0a10)]
native["globals_"]["status_calls"].clear()
native["globals_"]["user_calls"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    level9_descent_trace = native["stop_transition_trace"]()
    for hook in level9_generation_hooks:
        cpu.hook_del(hook)
    cpu.hook_del(level9_item_factory_hook)
    cpu.hook_del(level9_cache_save_hook)
if pending_level9_item_factory_calls:
    raise RuntimeError("Native level-nine item-factory capture ended inside an item or append call.")
if "state" not in level9_cache_save_input:
    raise RuntimeError("Native level-nine descent did not reach the cache-save entry.")
level9_descent_state = native["capture"]()
level9_data = bytes.fromhex(level9_descent_state["dataSegment"])
if struct.unpack_from("<H", level9_data, 0x0096)[0] != 9:
    raise RuntimeError("Native level-eight down stair did not construct level nine.")

restore_native_state(level9_descent_state)
level9_data = bytearray.fromhex(level9_descent_state["dataSegment"])
level9_down = 0x3da2 + 9 * 36 + 2 * 4
down_y, down_x = level9_data[level9_down:level9_down + 2]
down_cell = 0x0cf2 + (down_y * 64 + down_x) * 3
if level9_data[down_cell] != 0x13 or level9_data[down_cell + 2] != 0:
    raise RuntimeError("Captured level-nine down stair no longer matches its map descriptor.")
level9_data[0x4e22], level9_data[0x4e23] = down_y, down_x
cpu.mem_write(base, bytes(level9_data))
for name, value in (("stage_captures", {}), ("container_calls", []), ("item_property_calls", []),
                    ("special_room_stages", []), ("special_room_dispatcher_stages", {}),
                    ("special_room_placement_calls", []), ("special_room_creature_calls", [])):
    native[name][10] = value
level10_descent_source = native["capture"]()
level10_generation_stages = {}

def capture_level10_generation_stage(uc, address, _size, _user):
    offset = address - native["segments"][7]["address"]
    if offset not in (0x0c6c, 0x0a10):
        return
    stage_data = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    level10_generation_stages["input" if offset == 0x0c6c else "output"] = dict(
        dataSegment=stage_data.hex(), allocations=allocations,
        nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])

level10_generation_hooks = [cpu.hook_add(UC_HOOK_CODE, capture_level10_generation_stage,
    begin=native["segments"][7]["address"] + offset,
    end=native["segments"][7]["address"] + offset) for offset in (0x0c6c, 0x0a10)]
native["globals_"]["status_calls"].clear()
native["globals_"]["user_calls"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    level10_descent_trace = native["stop_transition_trace"]()
    for hook in level10_generation_hooks:
        cpu.hook_del(hook)
level10_descent_state = native["capture"]()
level10_data = bytes.fromhex(level10_descent_state["dataSegment"])
if struct.unpack_from("<H", level10_data, 0x0096)[0] != 10:
    raise RuntimeError("Native level-nine down stair did not construct level ten.")

restore_native_state(level8_upper_corridor_source)
restore_native_state(level8_post_corridor_source)
secret_approach_positions = [[case["action"], bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                              bytes.fromhex(case["state"]["dataSegment"])[0x4e22]]
                             for case in secret_approach]
restore_native_state(return_source)

transition_fixture = json.loads(gzip.decompress(
    (EVIDENCE / "episode-2-level-six-transition-episode-2.json.gz").read_bytes()))
result = dict(
    sourceSha256=transition_fixture["sourceSha256"],
    input=dict(source=source),
    transition=dict(action=10, sourceLevel=6, destinationLevel=7, stair=[x, y]),
    level7=dict(state=state, stages=native["stage_captures"][7],
                generationStages=generation_stages,
                containerCalls=native["container_calls"][7],
                itemPropertyCalls=native["item_property_calls"][7],
                specialRoomStages=native["special_room_stages"][7],
                specialRoomDispatcherStages=native["special_room_dispatcher_stages"][7],
                specialRoomPlacementCalls=native["special_room_placement_calls"][7],
                specialRoomCreatureCalls=native["special_room_creature_calls"][7]),
    level7Return=dict(source=return_source, trace=return_trace, state=return_state),
    level6FreshEntry=dict(source=level_six_action["source"], trace=level_six_action["trace"], state=source_state),
    level6Reentry=level6_reentry,
    level7ReentryMovement=level7_reentry_movement,
    level6InitialMovement=level6_initial_movement_cases,
    level6InitialMovementFollowup=level6_initial_movement_followup,
    level6Movement=level6_movement_cases,
    level7Movement=movement_cases,
    level7MovementFollowups=movement_followups,
    level7MovementThirdActions=movement_third_actions,
    level7RouteFourthActions=route_fourth_actions,
    level7SecretApproach=secret_approach,
    level7SearchHandlerEntries=search_entries,
    level7SecretDoorEntry=hidden_door_entry,
    level7DescentRoute=level7_descent_route,
    level8Descent=dict(source=level8_descent_source, trace=level8_descent_trace,
                       generationStages=level8_generation_stages,
                       stages=native["stage_captures"][8],
                       containerCalls=native["container_calls"][8],
                       itemPropertyCalls=native["item_property_calls"][8],
                       specialRoomStages=native["special_room_stages"][8],
                       specialRoomDispatcherStages=native["special_room_dispatcher_stages"][8],
                       specialRoomPlacementCalls=native["special_room_placement_calls"][8],
                       specialRoomCreatureCalls=native["special_room_creature_calls"][8],
                       state=level8_descent_state,
                       search=dict(source=level8_search_source, trace=level8_search_trace,
                                   state=level8_search_state),
                       hiddenWallRoute=level8_hidden_wall_route,
                       hiddenWallSearches=level8_hidden_wall_searches,
                       hiddenDoorAttempt=level8_hidden_door_attempt,
                       movement=level8_movement,
                       eastRoute=level8_east_route, eastContinuation=level8_east_continuation,
                       postCorridorMovement=level8_post_corridor_movement,
                       afterNorthMovement=level8_after_north_movement,
                       northEastRoute=level8_north_east_route,
                       afterNorthEastMovement=level8_after_north_east_movement,
                       afterUpperCorridorMovement=level8_after_upper_corridor_movement,
                       upperCorridorWestRoute=level8_upper_corridor_west_route,
                       afterWestMovement=level8_after_west_movement,
                       afterWestRouteMovement=level8_after_west_route_movement,
                       afterWestSouthMovement=level8_after_west_south_movement,
                       westSouthRoute=level8_west_south_route,
                       afterWestSouthRouteMovement=level8_after_west_south_route_movement),
    level9Descent=dict(source=level9_descent_source, trace=level9_descent_trace,
                       cacheSaveInput=level9_cache_save_input["state"],
                       generationStages=level9_generation_stages,
                       stages=native["stage_captures"][9],
                       containerCalls=native["container_calls"][9],
                       itemPropertyCalls=native["item_property_calls"][9],
                       specialRoomStages=native["special_room_stages"][9],
                       specialRoomDispatcherStages=native["special_room_dispatcher_stages"][9],
                       specialRoomPlacementCalls=native["special_room_placement_calls"][9],
                       specialRoomCreatureCalls=native["special_room_creature_calls"][9],
                       itemSelections=[selection for selection in native["item_selections"]
                                       if selection["level"] == 9],
                       itemFactoryCalls=level9_item_factory_calls,
                       state=level9_descent_state),
    level10Descent=dict(source=level10_descent_source, trace=level10_descent_trace,
                        generationStages=level10_generation_stages,
                        stages=native["stage_captures"][10],
                        containerCalls=native["container_calls"][10],
                        itemPropertyCalls=native["item_property_calls"][10],
                        specialRoomStages=native["special_room_stages"][10],
                        specialRoomDispatcherStages=native["special_room_dispatcher_stages"][10],
                        specialRoomPlacementCalls=native["special_room_placement_calls"][10],
                        specialRoomCreatureCalls=native["special_room_creature_calls"][10],
                        itemSelections=[selection for selection in native["item_selections"]
                                        if selection["level"] == 10],
                        state=level10_descent_state),
    instructionSlices=transition_fixture["instructionSlices"],
    emulator="Original CASTLE2 action10 and level loader in Unicorn. The C2 level-six fixture supplies the native post-descent input; DOS clock and RNG remain seeded inputs. The LocalAlloc shim reuses blocks released by the previous cached-floor return.",
    limitations=["Level-six movement covers one action from the captured return point, followed by cached level-seven re-entry and one direction from that re-entry state; other level-six positions, seeds and rosters are not implied.",
                 "This captures one level-seven seed and input state; other levels, seeds and floor variants are not implied.",
                 "Win16 drawing, message windows and graphics use the existing bounded import shims."])
digest = hashlib.sha256()
digest.update(bytes.fromhex(result["sourceSha256"]))
digest.update(bytes.fromhex(source["sha256"]))
digest.update(bytes.fromhex(state["sha256"]))
digest.update(bytes.fromhex(return_state["sha256"]))
digest.update(bytes.fromhex(level6_reentry_state["sha256"]))
for movement_case in level7_reentry_movement:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for movement_case in level6_movement_cases:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for movement_case in movement_cases:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for approach_case in secret_approach:
    digest.update(bytes.fromhex(approach_case["state"]["sha256"]))
digest.update(bytes.fromhex(hidden_door_entry["state"]["sha256"]))
digest.update(bytes.fromhex(level8_descent_state["sha256"]))
digest.update(bytes.fromhex(level9_descent_source["sha256"]))
digest.update(bytes.fromhex(level9_descent_state["sha256"]))
digest.update(json.dumps(level9_descent_trace, separators=(",", ":")).encode())
digest.update(json.dumps(result["level9Descent"], separators=(",", ":")).encode())
digest.update(bytes.fromhex(level10_descent_source["sha256"]))
digest.update(bytes.fromhex(level10_descent_state["sha256"]))
digest.update(json.dumps(level10_descent_trace, separators=(",", ":")).encode())
digest.update(json.dumps(result["level10Descent"], separators=(",", ":")).encode())
for route_case in level8_hidden_wall_route:
    digest.update(bytes.fromhex(route_case["state"]["sha256"]))
for search_case in level8_hidden_wall_searches:
    digest.update(bytes.fromhex(search_case["state"]["sha256"]))
digest.update(bytes.fromhex(level8_hidden_door_attempt["state"]["sha256"]))
for movement_case in level8_movement:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for route_case in level8_east_route:
    digest.update(bytes.fromhex(route_case["state"]["sha256"]))
for route_case in level8_east_continuation:
    digest.update(bytes.fromhex(route_case["state"]["sha256"]))
for movement_case in level8_post_corridor_movement:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for movement_case in level8_after_north_movement:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for route_case in level8_north_east_route:
    digest.update(bytes.fromhex(route_case["state"]["sha256"]))
for movement_case in level8_after_north_east_movement:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for movement_case in level8_after_upper_corridor_movement:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for route_case in level8_upper_corridor_west_route:
    digest.update(bytes.fromhex(route_case["state"]["sha256"]))
for movement_case in level8_after_west_movement:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for movement_case in level8_after_west_route_movement:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for movement_case in level8_after_west_south_movement:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for route_case in level8_west_south_route:
    digest.update(bytes.fromhex(route_case["state"]["sha256"]))
for movement_case in level8_after_west_south_route_movement:
    digest.update(bytes.fromhex(movement_case["state"]["sha256"]))
for route_case in level7_descent_route:
    digest.update(bytes.fromhex(route_case["state"]["sha256"]))
digest.update(json.dumps(result["level7"]["generationStages"], separators=(",", ":")).encode())
digest.update(json.dumps(dict(transition=result["transition"], trace=trace,
                              returnTrace=return_trace,
                              level6ReentryTrace=level6_reentry_trace,
                              level7ReentryMovementTraces=[case["trace"] for case in level7_reentry_movement],
                              level6MovementTraces=[case["trace"] for case in level6_movement_cases],
                              movementTraces=[case["trace"] for case in movement_cases],
                              secretApproachTraces=[case["trace"] for case in secret_approach],
                              secretDoorEntryTrace=hidden_door_trace,
                              level8DescentTrace=level8_descent_trace,
                              level8HiddenWallRouteTraces=[case["trace"] for case in level8_hidden_wall_route],
                              level8HiddenWallSearchTraces=[case["trace"] for case in level8_hidden_wall_searches],
                              level8HiddenDoorAttemptTrace=level8_hidden_door_attempt_trace,
                              level8MovementTraces=[case["trace"] for case in level8_movement],
                              level8EastRouteTraces=[case["trace"] for case in level8_east_route],
                              level8EastContinuationTraces=[case["trace"] for case in level8_east_continuation],
                              level8PostCorridorMovementTraces=[case["trace"] for case in level8_post_corridor_movement],
                              level8AfterNorthMovementTraces=[case["trace"] for case in level8_after_north_movement],
                              level8NorthEastRouteTraces=[case["trace"] for case in level8_north_east_route],
                              level8AfterNorthEastMovementTraces=[case["trace"] for case in level8_after_north_east_movement],
                              level8AfterUpperCorridorMovementTraces=[case["trace"] for case in level8_after_upper_corridor_movement],
                              level8UpperCorridorWestRouteTraces=[case["trace"] for case in level8_upper_corridor_west_route],
                              level8AfterWestMovementTraces=[case["trace"] for case in level8_after_west_movement],
                              level8AfterWestRouteMovementTraces=[case["trace"] for case in level8_after_west_route_movement],
                              level8AfterWestSouthMovementTraces=[case["trace"] for case in level8_after_west_south_movement],
                              level8WestSouthRouteTraces=[case["trace"] for case in level8_west_south_route],
                              level8AfterWestSouthRouteMovementTraces=[case["trace"] for case in level8_after_west_south_route_movement],
                              searchHandlerEntries=search_entries,
                              instructionSlices=result["instructionSlices"]),
                         separators=(",", ":")).encode())
result["trace"] = trace
result["resultSha256"] = digest.hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
movement_tree = dict(sourceSha256=result["sourceSha256"],
    entryStateSha256=source_state["sha256"],
    movementInstructionSlices={name: result["instructionSlices"][name]
        for name in ("actionDispatcher", "playerMovement", "generatedActorScheduler")
        if name in result["instructionSlices"]},
    cases=level6_initial_movement_tree, thirdCases=level6_initial_movement_third,
    fourthCases=level6_initial_movement_fourth, fifthCases=level6_initial_movement_fifth,
    sixthCases=level6_initial_movement_sixth,
    seventhCases=level6_initial_movement_seventh,
    southRoute=level6_fresh_south_route,
    southStairEntry=dict(source=level6_fresh_south_stair_source,
        trace=level6_fresh_south_stair_trace, state=level6_fresh_south_stair_entry))
movement_tree["resultSha256"] = hashlib.sha256(json.dumps(dict(
    source=movement_tree["entryStateSha256"], cases=[dict(firstAction=case["initialAction"], action=case["action"],
        source=case["source"]["sha256"], result=case["state"]["sha256"], trace=case["trace"])
        for case in level6_initial_movement_tree], thirdCases=[dict(firstAction=case["initialAction"],
        secondAction=case["secondAction"], action=case["action"], source=case["source"]["sha256"],
        result=case["state"]["sha256"], trace=case["trace"]) for case in level6_initial_movement_third],
    southRoute=[dict(action=case["action"], source=case["source"]["sha256"],
        result=case["state"]["sha256"], trace=case["trace"]) for case in level6_fresh_south_route],
    fourthCases=[dict(firstAction=case["firstAction"], secondAction=case["secondAction"],
        thirdAction=case["thirdAction"], action=case["action"], source=case["source"]["sha256"],
        result=case["state"]["sha256"], trace=case["trace"]) for case in level6_initial_movement_fourth],
    fifthCases=[dict(firstAction=case["firstAction"], secondAction=case["secondAction"],
        thirdAction=case["thirdAction"], fourthAction=case["fourthAction"], action=case["action"],
        source=case["source"]["sha256"], result=case["state"]["sha256"], trace=case["trace"])
        for case in level6_initial_movement_fifth],
    sixthCases=[dict(firstAction=case["firstAction"], secondAction=case["secondAction"],
        thirdAction=case["thirdAction"], fourthAction=case["fourthAction"], fifthAction=case["fifthAction"],
        action=case["action"], source=case["source"]["sha256"], result=case["state"]["sha256"],
        trace=case["trace"]) for case in level6_initial_movement_sixth],
    seventhCases=[dict(firstAction=case["firstAction"], secondAction=case["secondAction"],
        thirdAction=case["thirdAction"], fourthAction=case["fourthAction"], fifthAction=case["fifthAction"],
        sixthAction=case["sixthAction"], action=case["action"], source=case["source"]["sha256"],
        result=case["state"]["sha256"], trace=case["trace"]) for case in level6_initial_movement_seventh],
    southStairEntry=dict(source=level6_fresh_south_stair_source["sha256"],
        result=level6_fresh_south_stair_entry["sha256"], trace=level6_fresh_south_stair_trace)),
    separators=(",", ":")).encode()).hexdigest()
MOVEMENT_TREE_OUTPUT.write_bytes(gzip.compress(json.dumps(movement_tree, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(seed=hex(struct.unpack_from("<I", result_data, 0x4f48 + 7 * 4)[0]),
                      clock=struct.unpack_from("<I", result_data, 0x3d0a)[0],
                      allocations=len(state["allocations"]), nextHandle=hex(state["nextHandle"]),
                      returnLevel=struct.unpack_from("<H", returned_data, 0x0096)[0],
                      reentryLevel=struct.unpack_from("<H", reentry_data, 0x0096)[0],
                      movementPositions=movement_positions,
                      movementFollowupBranches=len(movement_followups),
                      movementThirdActionBranches=len(movement_third_actions),
                      movementRouteFourthActions=len(route_fourth_actions),
                      freshLevelSixSecondActions=len(level6_initial_movement_tree),
                      freshLevelSixThirdActions=len(level6_initial_movement_third),
                      freshLevelSixSouthRoute=len(level6_fresh_south_route),
                      freshLevelSixSouthStairLevel=struct.unpack_from("<H", bytes.fromhex(level6_fresh_south_stair_entry["dataSegment"]), 0x0096)[0],
                      freshLevelSixSouthRoutePositions=[[case["action"],
                          bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                          bytes.fromhex(case["state"]["dataSegment"])[0x4e22]]
                          for case in level6_fresh_south_route],
                      movementTreeResultSha256=movement_tree["resultSha256"],
                      movementTreeOutput=str(MOVEMENT_TREE_OUTPUT),
                      movementTreeCompressedSha256=hashlib.sha256(MOVEMENT_TREE_OUTPUT.read_bytes()).hexdigest(),
                      secretApproachPositions=secret_approach_positions,
                      secretDoorEntryPosition=[bytes.fromhex(hidden_door_entry["state"]["dataSegment"])[0x4e23],
                                               bytes.fromhex(hidden_door_entry["state"]["dataSegment"])[0x4e22]],
                      level8=struct.unpack_from("<H", level8_data, 0x0096)[0],
                      level8Movement=[dict(action=case["action"],
                                           position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                     bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                           message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                       for case in level8_movement],
                      level8PostCorridorMovement=[dict(action=case["action"],
                                                       position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                                 bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                       message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                       for case in level8_post_corridor_movement],
                      level8AfterNorthMovement=[dict(action=case["action"],
                                                     position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                               bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                     message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                     for case in level8_after_north_movement],
                      level8NorthEastRoute=[dict(action=case["action"],
                                                 position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                           bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                 message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                 for case in level8_north_east_route],
                      level8AfterNorthEastMovement=[dict(action=case["action"],
                                                         position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                                   bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                         message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                         for case in level8_after_north_east_movement],
                      level8AfterUpperCorridorMovement=[dict(action=case["action"],
                                                             position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                                       bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                             message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                             for case in level8_after_upper_corridor_movement],
                      level8UpperCorridorWestRoute=[dict(action=case["action"],
                                                         position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                                   bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                         message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                         for case in level8_upper_corridor_west_route],
                      level8AfterWestMovement=[dict(action=case["action"],
                                                    position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                              bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                    message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                    for case in level8_after_west_movement],
                      level8AfterWestRouteMovement=[dict(action=case["action"],
                                                         position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                                   bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                         message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                         for case in level8_after_west_route_movement],
                      level8AfterWestSouthMovement=[dict(action=case["action"],
                                                         position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                                   bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                         message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                         for case in level8_after_west_south_movement],
                      level8WestSouthRoute=[dict(action=case["action"],
                                                 position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                           bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                 message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                 for case in level8_west_south_route],
                      level8AfterWestSouthRouteMovement=[dict(action=case["action"],
                                                              position=[bytes.fromhex(case["state"]["dataSegment"])[0x4e23],
                                                                        bytes.fromhex(case["state"]["dataSegment"])[0x4e22]],
                                                              message="\n".join(call[1] for call in case["state"]["statusCalls"]))
                                                              for case in level8_after_west_south_route_movement],
                      level8Seed=hex(struct.unpack_from("<I", level8_data, 0x4f48 + 8 * 4)[0]),
                      searchHandlerEntries=search_entries,
                      stageKeys=list(native["stage_captures"][7]),
                      randomCalls=len(trace["randomCalls"]), resultSha256=result["resultSha256"],
                      output=str(OUTPUT)), indent=2))
