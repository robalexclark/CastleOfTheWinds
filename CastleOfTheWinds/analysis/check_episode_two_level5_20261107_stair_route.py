"""Replay a native level-five route to its generated down stair on the pinned seed."""
import contextlib
import gzip
import hashlib
import inspect
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE, UC_HOOK_MEM_WRITE
from unicorn.x86_const import (
    UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS,
)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level-generator-level5-alt-seed-20261107.json.gz"
PARENT_HASH = "8b2fcbb4861b2949d8c62fcb6f7a204e87f6495d74b7ac9b954d323598397528"
OUTPUT = EVIDENCE / "episode-2-generated-level5-20261107-stair-route-oracle.json.gz"
FRONTIER_OUTPUT = EVIDENCE / "episode-2-generated-level5-stair-frontier-oracle.json.gz"
TRANSITION_FILES = [EVIDENCE / name for name in (
    "episode-2-generated-level-transition-oracle.json.gz",
    "episode-2-generated-teleport-scroll-oracle.json.gz")]
saved = {path: path.read_bytes() for path in TRANSITION_FILES if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
finally:
    for path in TRANSITION_FILES:
        if path in saved:
            path.write_bytes(saved[path])
        else:
            path.unlink(missing_ok=True)

if hashlib.sha256(PARENT.read_bytes()).hexdigest() != PARENT_HASH:
    raise AssertionError("The pinned alternate-seed level-five constructor changed.")
parent = json.loads(gzip.decompress(PARENT.read_bytes()))
if parent["sourceSha256"] != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e":
    raise AssertionError("The level-five constructor source changed.")

native = harness["native"]
cpu, base = native["cpu"], native["DATA_BASE"]
runtime = native["hook"].__globals__
segments, heap = runtime["segments"], runtime["heap"]
dispatcher = next(segment for segment in segments
                  if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
data = bytes.fromhex(parent["dataSegment"])
if struct.unpack_from("<H", data, 0x0096)[0] != 5 or (data[0x4E23], data[0x4E22]) != (12, 24):
    raise AssertionError("The pinned constructor is not the expected level-five entry state.")
cpu.mem_write(base, bytes(0x10000))
cpu.mem_write(base, data)
heap.clear()
for allocation in parent["allocations"]:
    handle = allocation["handle"]
    pointer = struct.unpack_from("<H", data, handle)[0]
    raw = bytes.fromhex(allocation["hex"])
    if pointer == 0 or len(raw) != allocation["length"]:
        raise AssertionError(f"Invalid native allocation {handle:#06x}.")
    heap[handle] = pointer, len(raw)
    cpu.mem_write(base + pointer, raw)
runtime["next_handle"] = parent["allocator"]["nextHandle"]
runtime["next_pointer"] = parent["allocator"]["nextPointer"]

# C2's movable LocalAlloc blocks can be compacted when the synthetic arena fills.
# Keep LocalLock blocks fixed, compact the other live blocks around them, and
# reclaim blocks returned by LocalFree or moved by LocalReAlloc.
reusable_local_blocks = []
local_lock_counts = {}
local_heap_compactions = []

def free_local_block(pointer, length):
    reusable_local_blocks.append((pointer, (length + 15) & ~15))
    reusable_local_blocks.sort()
    merged = []
    for start, size in reusable_local_blocks:
        if merged and merged[-1][0] + merged[-1][1] == start:
            merged[-1] = merged[-1][0], merged[-1][1] + size
        else:
            merged.append((start, size))
    reusable_local_blocks[:] = merged

def compact_dynamic_heap():
    records = []
    for handle, (pointer, length) in heap.items():
        if handle >= 0x6060:
            records.append([handle, pointer, length,
                            bytes(cpu.mem_read(base + pointer, length)),
                            local_lock_counts.get(handle, 0) > 0])
    records.sort(key=lambda record: record[1])
    occupied = [[record[1], record[1] + ((record[2] + 15) & ~15)]
                for record in records if record[4]]
    assignments = {}
    for handle, old_pointer, length, raw, locked in records:
        if locked:
            continue
        size = (length + 15) & ~15
        candidate = 0xD000
        while True:
            candidate = (candidate + 15) & ~15
            collision = next((end for start, end in sorted(occupied)
                              if candidate < end and start < candidate + size), None)
            if collision is None:
                break
            candidate = collision
        if candidate + size > 0x10000 or candidate > old_pointer:
            candidate = old_pointer
            if any(candidate < end and start < candidate + size for start, end in occupied):
                raise AssertionError(("Unable to compact a movable C2 block without crossing a locked block",
                                      hex(handle), hex(old_pointer), length))
        occupied.append([candidate, candidate + size])
        assignments[handle] = (candidate, raw, length)

    moved = 0
    for handle, (pointer, raw, length) in assignments.items():
        old_pointer = heap[handle][0]
        if pointer != old_pointer:
            moved += 1
        cpu.mem_write(base + pointer, raw)
        cpu.mem_write(base + handle, struct.pack("<H", pointer))
        heap[handle] = pointer, length

    occupied.sort()
    reusable_local_blocks.clear()
    cursor = 0xD000
    for start, end in occupied:
        if cursor < start:
            reusable_local_blocks.append((cursor, start - cursor))
        cursor = max(cursor, end)
    if cursor < 0x10000:
        reusable_local_blocks.append((cursor, 0x10000 - cursor))
    runtime["next_pointer"] = cursor
    local_heap_compactions.append(dict(movedBlocks=moved, liveDynamicBlocks=len(records),
                                       lockedHandles=[record[0] for record in records if record[4]],
                                       freeBytes=sum(size for _, size in reusable_local_blocks),
                                       largestFreeBlock=max((size for _, size in reusable_local_blocks), default=0)))

def allocate_local_block(length):
    size = (length + 15) & ~15
    for attempt in range(2):
        for index, (start, available) in enumerate(reusable_local_blocks):
            pointer = (start + 15) & ~15
            end = start + available
            if pointer + size > end:
                continue
            reusable_local_blocks.pop(index)
            if start < pointer:
                reusable_local_blocks.append((start, pointer - start))
            if pointer + size < end:
                reusable_local_blocks.append((pointer + size, end - pointer - size))
            reusable_local_blocks.sort()
            runtime["next_pointer"] = max(runtime["next_pointer"], pointer + size)
            return pointer
        if attempt == 0:
            compact_dynamic_heap()
    raise AssertionError(("Synthetic movable C2 LocalAlloc arena exhausted", length,
                          {hex(handle): count for handle, count in local_lock_counts.items() if count},
                          reusable_local_blocks))

local_hook = runtime["hook"]
local_hook_source = inspect.getsource(local_hook)
local_hook_source = local_hook_source.replace(
    'pointer = next_pointer\n            next_pointer += (length + 15) & ~15\n'
    '            assert next_pointer <= 0x10000, ("synthetic LocalAlloc exhausted its stack-safe range", hex(pointer), length)',
    'pointer = allocate_local_block(length)')
local_hook_source = local_hook_source.replace(
    'pointer = next_pointer\n                next_pointer += (length + 15) & ~15\n'
    '                assert next_pointer <= 0x10000, ("synthetic LocalReAlloc exhausted its stack-safe range", hex(pointer), length)',
    'old_pointer = pointer\n                pointer = allocate_local_block(length)')
local_hook_source = local_hook_source.replace(
    'cpu.mem_write(DATA_BASE + pointer, bytes(cpu.mem_read(DATA_BASE + heap[handle][0], old_length)) + bytes(length - old_length))\n'
    '                cpu.mem_write(DATA_BASE + handle, struct.pack("<H", pointer))',
    'cpu.mem_write(DATA_BASE + pointer, bytes(cpu.mem_read(DATA_BASE + old_pointer, old_length)) + bytes(length - old_length))\n'
    '                cpu.mem_write(DATA_BASE + handle, struct.pack("<H", pointer))\n'
    '                free_local_block(old_pointer, old_length)')
local_hook_source = local_hook_source.replace(
    'heap.pop(handle)\n        ret(2)',
    'pointer, length = heap.pop(handle)\n'
    '        if handle >= 0x6060:\n'
    '            free_local_block(pointer, length)\n'
    '        ret(2)')
local_hook_source = local_hook_source.replace(
    'ret(2, heap[handle][0] if handle in heap else handle)',
    'local_lock_counts[handle] = local_lock_counts.get(handle, 0) + 1\n'
    '        ret(2, heap[handle][0] if handle in heap else handle)')
local_hook_source = local_hook_source.replace(
    'elif ordinal == 9:\n'
    '        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]\n'
    '        ret(2)',
    'elif ordinal == 9:\n'
    '        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]\n'
    '        local_lock_counts[handle] = max(0, local_lock_counts.get(handle, 0) - 1)\n'
    '        ret(2)')
if (local_hook_source.count("allocate_local_block(length)") != 2 or
        local_hook_source.count("free_local_block(") != 2 or
        "local_lock_counts[handle] = local_lock_counts.get(handle, 0) + 1" not in local_hook_source or
        "local_lock_counts[handle] = max(0, local_lock_counts.get(handle, 0) - 1)" not in local_hook_source):
    raise RuntimeError("C2 movable LocalAlloc hooks no longer match the native import shim.")
local_hook.__globals__.update(allocate_local_block=allocate_local_block,
                              free_local_block=free_local_block,
                              local_lock_counts=local_lock_counts)
exec(local_hook_source, local_hook.__globals__)
local_hook.__code__ = local_hook.__globals__["hook"].__code__

action_source = inspect.getsource(harness["invoke_player_action"])
action_source = action_source.replace("0xFF00", "0xC000").replace("0xFE00", "0xBE00")
action_source = action_source.replace("0xFF06", "0xC006")
action_globals = harness["invoke_player_action"].__globals__
exec(action_source, action_globals)
safe_stack_player_action = action_globals["invoke_player_action"]

route = [(12, 24), (13, 24), (14, 23), (15, 22), (16, 22), (17, 23), (18, 24),
         (19, 24), (20, 23), (21, 23), (22, 22), (23, 21), (24, 20), (25, 19),
         (26, 18), (27, 18), (28, 19), (29, 20), (30, 20), (31, 21), (32, 21),
         (33, 21), (34, 21), (35, 21), (36, 21), (37, 20), (36, 19), (35, 18),
         (34, 17), (33, 16), (33, 15), (32, 14), (31, 13), (30, 13), (29, 12)]
directions = {(0, -1): 1, (1, -1): 2, (1, 0): 3, (1, 1): 4,
              (0, 1): 5, (-1, 1): 6, (-1, 0): 7, (-1, -1): 8}

def tile(x, y):
    return cpu.mem_read(base + 0x0CF2 + (y * 64 + x) * 3, 1)[0]

def player():
    state = bytes(cpu.mem_read(base, 0x6000))
    return dict(x=state[0x4E23], y=state[0x4E22], health=struct.unpack_from("<h", state, 0x4E02)[0],
                clock=struct.unpack_from("<I", state, 0x3D0A)[0])

def invoke_search():
    stack = 0xAFFA
    cpu.mem_write(base + stack, struct.pack("<HHH", 0xFFF0, 0xD000, 42))
    for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4), (UC_X86_REG_DS, 0xD000),
                            (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_SP)) != (0xD000, 0xB000):
        raise AssertionError("Native Search did not return through its far frame.")

def stack_write_ranges(written):
    ranges = []
    for offset in sorted(written):
        if ranges and ranges[-1][0] + ranges[-1][1] == offset:
            ranges[-1][1] += 1
        else:
            ranges.append([offset, 1])
    return ranges

def snapshot(action, kind, minimum_stack, written):
    current = bytes(cpu.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    return dict(action=action, kind=kind, player=player(), dataSegment=current.hex(), allocations=allocations,
                nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                minimumStackPointer=minimum_stack, stackWrites=stack_write_ranges(written),
                statusCalls=runtime["status_calls"].copy(),
                userCalls=runtime["user_calls"].copy())

steps = []
for target_x, target_y in route[1:]:
    if tile(target_x, target_y) == 0x19:
        minimum = [0xFFFF]
        hook = cpu.hook_add(UC_HOOK_CODE, lambda uc, _a, _s, _u: minimum.__setitem__(0, min(minimum[0], uc.reg_read(UC_X86_REG_SP))))
        written = set()
        write_hook = cpu.hook_add(UC_HOOK_MEM_WRITE,
            lambda _uc, _access, address, size, _value, _user: written.update(
                offset for offset in range(address - base, address - base + size) if 0xA000 <= offset < 0xAFFA))
        runtime["status_calls"].clear(); runtime["user_calls"].clear()
        try:
            invoke_search()
        finally:
            cpu.hook_del(write_hook)
            cpu.hook_del(hook)
        if tile(target_x, target_y) != 0x10:
            raise AssertionError(f"Search did not reveal the route wall at {(target_x, target_y)}.")
        written.update(range(0xAFFA, 0xB000))  # The native far-return frame and its three-word arguments.
        steps.append(snapshot(42, "search", minimum[0], written))

    source = player()
    delta = target_x - source["x"], target_y - source["y"]
    if delta not in directions:
        raise AssertionError(f"Route discontinuity from {(source['x'], source['y'])} to {(target_x, target_y)}.")
    minimum = [0xFFFF]
    hook = cpu.hook_add(UC_HOOK_CODE, lambda uc, _a, _s, _u: minimum.__setitem__(0, min(minimum[0], uc.reg_read(UC_X86_REG_SP))))
    written = set()
    write_hook = cpu.hook_add(UC_HOOK_MEM_WRITE,
        lambda _uc, _access, address, size, _value, _user: written.update(
            offset for offset in range(address - base, address - base + size) if 0xA000 <= offset < 0xAFFA))
    runtime["status_calls"].clear(); runtime["user_calls"].clear()
    try:
        harness["invoke_player_action"](directions[delta])
        if player()["x"] != target_x or player()["y"] != target_y:
            raise AssertionError(f"Native movement did not reach {(target_x, target_y)}; got {player()}.")
        if player()["health"] <= 0:
            raise AssertionError(f"The player died before the stair at {(target_x, target_y)}.")
    finally:
        cpu.hook_del(write_hook)
        cpu.hook_del(hook)
    steps.append(snapshot(directions[delta], "move", minimum[0], written))

if player()["x"] != 29 or player()["y"] != 12 or tile(29, 12) != 0x13:
    raise AssertionError("Native route did not reach the captured level-five down stair.")

def global_allocations_snapshot():
    return [dict(handle=handle, **block, hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"],
        block["length"])).hex()) for handle, block in sorted(runtime["global_blocks"].items())]

stair_source = snapshot(0, "stair", 0xFFFF, set())
stair_globals = global_allocations_snapshot()
stair_reusable = reusable_local_blocks.copy()
stair_locks = local_lock_counts.copy()
stair_compactions = local_heap_compactions.copy()

def restore_snapshot(value, global_allocations):
    raw = bytes.fromhex(value["dataSegment"])
    cpu.mem_write(base, raw)
    heap.clear()
    for allocation in value["allocations"]:
        handle = allocation["handle"]
        record = bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", raw, handle)[0]
        heap[handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    runtime["next_handle"], runtime["next_pointer"] = value["nextHandle"], value["nextPointer"]
    reusable_local_blocks[:] = stair_reusable
    local_lock_counts.clear(); local_lock_counts.update(stair_locks)
    local_heap_compactions[:] = stair_compactions
    for allocation in global_allocations:
        block = runtime["global_blocks"][allocation["handle"]]
        if (block["segment"], block["offset"], block["length"]) != (
                allocation["segment"], allocation["offset"], allocation["length"]):
            raise AssertionError("Native stair-frontier GlobalAlloc layout changed.")
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))

stair_frontier = []
for action in range(1, 9):
    restore_snapshot(stair_source, stair_globals)
    minimum = [0xFFFF]
    hook = cpu.hook_add(UC_HOOK_CODE, lambda uc, _a, _s, _u: minimum.__setitem__(0, min(minimum[0], uc.reg_read(UC_X86_REG_SP))))
    written = set()
    write_hook = cpu.hook_add(UC_HOOK_MEM_WRITE,
        lambda _uc, _access, address, size, _value, _user: written.update(
            offset for offset in range(address - base, address - base + size) if 0xA000 <= offset < 0xAFFA))
    runtime["status_calls"].clear(); runtime["user_calls"].clear()
    try:
        harness["invoke_player_action"](action)
    finally:
        cpu.hook_del(write_hook)
        cpu.hook_del(hook)
    stair_frontier.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                               output=snapshot(action, "move", minimum[0], written),
                               globalAllocations=global_allocations_snapshot(),
                               statusDelta=runtime["status_calls"].copy(),
                               userDelta=runtime["user_calls"].copy()))
restore_snapshot(stair_source, stair_globals)
runtime["status_calls"].clear(); runtime["user_calls"].clear()
world_segment = segments[7]
generator_inputs = []

def capture_level_six_generator_input(uc, address, _size, _user):
    if address != world_segment["address"] + 0x0C6C:
        return
    current = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    generator_inputs.append(dict(dataSegment=current.hex(), allocations=allocations,
                                 nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"]))

generator_input_hook = cpu.hook_add(UC_HOOK_CODE, capture_level_six_generator_input,
    begin=world_segment["address"] + 0x0C6C, end=world_segment["address"] + 0x0C6C)
base_room_stages = []

def capture_level_six_base_room_stage(uc, address, _size, _user):
    if address != world_segment["address"] + 0x0DF2:
        return
    bp = uc.reg_read(UC_X86_REG_BP)
    current = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    coords = {name: struct.unpack("<H", uc.mem_read(base + bp + offset, 2))[0]
              for name, offset in (("returnedY", -0x12), ("returnedX", -0x14),
                                   ("baseX", -0x0C), ("baseY", -0x0E))}
    base_room_stages.append(dict(dataSegment=current.hex(), allocations=allocations, coordinates=coords,
                                 nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"]))

base_room_stage_hook = cpu.hook_add(UC_HOOK_CODE, capture_level_six_base_room_stage,
    begin=world_segment["address"] + 0x0DF2, end=world_segment["address"] + 0x0DF2)
for name, value in (("stage_captures", {}), ("container_calls", []), ("item_property_calls", []),
                    ("special_room_stages", []), ("special_room_dispatcher_stages", {}),
                    ("special_room_placement_calls", []), ("special_room_creature_calls", [])):
    harness[name][6] = value
level6_capture_hooks = [
    cpu.hook_add(UC_HOOK_CODE, harness["capture_stage"]),
    cpu.hook_add(UC_HOOK_CODE, harness["trace_special_room_stage"]),
    cpu.hook_add(UC_HOOK_CODE, harness["trace_item_selection"]),
    cpu.hook_add(UC_HOOK_CODE, harness["trace_container_factory"]),
    cpu.hook_add(UC_HOOK_CODE, harness["trace_item_property_append"]),
]
dispatcher_returned = True
dispatcher_stop = None
descent_minimum_stack = [0xFFFF]
descent_stack_writes = set()
# Keep the native action stack clear of its initial movable LocalAlloc block at DS:C000.
stack_collision_handle = 0x6050
stack_collision_pointer, stack_collision_length = heap[stack_collision_handle]
if local_lock_counts.get(stack_collision_handle, 0) or stack_collision_pointer != 0xC000:
    raise AssertionError(("Unexpected C2 stack-collision allocation state", hex(stack_collision_pointer)))
stack_collision_bytes = bytes(cpu.mem_read(base + stack_collision_pointer, stack_collision_length))
if any(start < 0x7100 + stack_collision_length and 0x7100 < start + length
       for start, length in (value for value in heap.values())):
    raise AssertionError("C2 action10 stack-safe LocalAlloc destination is occupied.")
cpu.mem_write(base + 0x7100, stack_collision_bytes)
cpu.mem_write(base + stack_collision_handle, struct.pack("<H", 0x7100))
heap[stack_collision_handle] = (0x7100, stack_collision_length)
descent_stack_hook = cpu.hook_add(UC_HOOK_CODE, lambda uc, _address, _size, _user:
    descent_minimum_stack.__setitem__(0, min(descent_minimum_stack[0], uc.reg_read(UC_X86_REG_SP))))
descent_write_hook = cpu.hook_add(UC_HOOK_MEM_WRITE,
    lambda _uc, _access, address, size, _value, _user: descent_stack_writes.update(
        offset for offset in range(address - base, address - base + size) if 0xA000 <= offset < 0xD000))
try:
    safe_stack_player_action(10)
except AssertionError:
    if cpu.reg_read(UC_X86_REG_CS) != 0 or cpu.reg_read(UC_X86_REG_SP) <= 0:
        raise
    dispatcher_returned = False
    dispatcher_stop = [cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)]
finally:
    cpu.hook_del(descent_write_hook)
    cpu.hook_del(descent_stack_hook)
    cpu.hook_del(generator_input_hook)
    cpu.hook_del(base_room_stage_hook)
    for capture_hook in level6_capture_hooks:
        cpu.hook_del(capture_hook)
descent_data = bytes(cpu.mem_read(base, 0x10000))
if struct.unpack_from("<H", descent_data, 0x0096)[0] != 6:
    raise AssertionError("The original level-five down-stair dispatcher did not enter level six.")
if len(generator_inputs) != 1 or struct.unpack_from("<H", bytes.fromhex(generator_inputs[0]["dataSegment"]), 0x0096)[0] != 6:
    raise AssertionError(f"Expected exactly one original level-six generator input, found {len(generator_inputs)}.")
if len(base_room_stages) != 1:
    raise AssertionError(f"Expected exactly one original level-six base-room stage, found {len(base_room_stages)}.")
if not dispatcher_returned:
    raise AssertionError(f"Safe-stack level-six native dispatcher did not return: {dispatcher_stop}.")
descent_allocations = [dict(handle=handle, length=length,
                            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                      for handle, (pointer, length) in sorted(heap.items())]
stack_overlaps = []
for handle, (pointer, length) in heap.items():
    if any(pointer <= offset < pointer + length for offset in descent_stack_writes):
        stack_overlaps.append(hex(handle))
if stack_overlaps:
    raise AssertionError(("C2 level-six native stack overwrote live LocalAlloc records", stack_overlaps[:10]))
fixture = dict(sourceSha256=parent["sourceSha256"], parentFixtureSha256=PARENT_HASH,
               parentResultSha256=parent["resultSha256"], entry=dict(x=12, y=24), stair=dict(x=29, y=12),
               steps=steps,
               descent=dict(action=10, generatorInput=generator_inputs[0],
                                         baseRoomStage=base_room_stages[0],
                                         stages=harness["stage_captures"][6],
                                         containerCalls=harness["container_calls"][6],
                                         itemPropertyCalls=harness["item_property_calls"][6],
                                         itemSelections=[selection for selection in harness["item_selections"]
                                                         if selection["level"] == 6],
                                         specialRoomStages=harness["special_room_stages"][6],
                                         specialRoomDispatcherStages=harness["special_room_dispatcher_stages"][6],
                                         specialRoomPlacementCalls=harness["special_room_placement_calls"][6],
                                         specialRoomCreatureCalls=harness["special_room_creature_calls"][6],
                                         localHeapCompactions=local_heap_compactions,
                                         localLockCounts={hex(handle): count for handle, count in local_lock_counts.items()
                                                          if count},
                                         minimumStackPointer=descent_minimum_stack[0],
                                         stackWrites=stack_write_ranges(descent_stack_writes),
                                         dataSegment=descent_data.hex(), allocations=descent_allocations,
                                         nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"],
                                         dispatcherReturned=dispatcher_returned, dispatcherStop=dispatcher_stop,
                                         statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy()),
               limitations=["This is one native movement/Search route on one pinned level-five constructor seed.",
                            "Stair descent captures one exact level-five source and does not establish other source states or general reachability.",
                            "LocalAlloc handle identities and placement are emulator shims; the original C2 dungeon, population, and item-factory instructions execute natively.",
                            "Each action uses the original dispatcher and unforced native RNG."])
fixture["resultSha256"] = hashlib.sha256(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
frontier_fixture = dict(sourceSha256=fixture["sourceSha256"],
                        parentFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                        parentResultSha256=fixture["resultSha256"],
                        source=stair_source, globalAllocations=stair_globals, cases=stair_frontier,
                        limitations=["Eight native directional actions from the level-five stair tile on this pinned constructor seed.",
                                      "The route source and actor roster are exact-state evidence; other seeds and later states are not covered.",
                                      "The native action10 transition is a separate fixture and is not part of this movement frontier."])
frontier_fixture["resultSha256"] = hashlib.sha256(json.dumps(frontier_fixture, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
FRONTIER_OUTPUT.write_bytes(gzip.compress(json.dumps(frontier_fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=fixture["resultSha256"], steps=len(steps), final=player(),
                      searches=sum(step["kind"] == "search" for step in steps),
                      dispatcherReturned=dispatcher_returned, dispatcherStop=dispatcher_stop,
                      level6Stages=list(fixture["descent"]["stages"]),
                      level6Records=len(descent_allocations),
                      localHeapCompactions=local_heap_compactions,
                      frontierOutput=str(FRONTIER_OUTPUT),
                      frontierCompressedSha256=hashlib.sha256(FRONTIER_OUTPUT.read_bytes()).hexdigest(),
                      frontierResultSha256=frontier_fixture["resultSha256"],
                      stairTile=tile(29, 12)), indent=2))
