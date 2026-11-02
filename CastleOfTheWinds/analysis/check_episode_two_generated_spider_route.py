"""Capture the native level-three route, level-four return and movement frontiers."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path
from unicorn import UC_HOOK_CODE

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
MOVEMENT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
SOURCE = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261102.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-spider-route-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
previous_oracle = json.loads(gzip.decompress(OUTPUT.read_bytes()))
ACTIONS = [2, 2, 3, 3, 3, 3, 4, 4, 3, 2, 2, 1, 1, 42, 8] + [7] * 9 + [8, 1, 3, 4, 5, 6, 7] + [2] * 3 + [6, 4, 4, 3] + [2] * 14 + [1] * 4 + [2] * 4 + [4] * 4 + [5] * 7 + [10]

movement_bytes = MOVEMENT.read_bytes()
source_bytes = SOURCE.read_bytes()
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_movement.py"))
finally:
    MOVEMENT.write_bytes(movement_bytes)

source = json.loads(gzip.decompress(source_bytes))
entry_source = source
runtime = native["native"]["hook"].__globals__
cpu, base, heap = native["native"]["cpu"], native["native"]["DATA_BASE"], native["native"]["heap"]
data = bytearray.fromhex(source["dataSegment"])
assert struct.unpack_from("<H", data, 0x96)[0] == 3
assert (data[0x4E23], data[0x4E22]) == (12, 24)
records = {item["handle"]: bytes.fromhex(item["hex"]) for item in source["allocations"]}
spiders = [record for record in records.values() if len(record) == 38 and record[1] == 105]
assert len(spiders) == 1 and spiders[0][34:38] == bytes.fromhex("022a0081")
cpu.mem_write(base, bytes(data))
heap.clear()
runtime["next_handle"], runtime["next_pointer"] = source["allocator"]["nextHandle"], source["allocator"]["nextPointer"]
for handle, record in records.items():
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)

base_state = native["transition"]["level3"]
runtime["global_blocks"].clear()
for block in base_state.get("globalAllocations", []):
    runtime["global_blocks"][block["handle"]] = dict(offset=block["offset"], length=block["length"], segment=block["segment"])
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
runtime["next_global_handle"][0] = base_state.get("nextGlobalHandle", runtime["next_global_handle"][0])
runtime["next_global_offset"][0] = base_state.get("nextGlobalOffset", runtime["next_global_offset"][0])
runtime["next_global_segment"][0] = base_state.get("nextGlobalSegment", runtime["next_global_segment"][0])
segments = native["segments"]
search_index = next(index for index, segment in enumerate(segments)
    if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
        allocations=[dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())],
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])

steps = []
level_four_global_allocations = None
level_four_global_cursors = None
for action in ACTIONS:
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    if action == 10:
        blocks = {handle: (bytes(cpu.mem_read(base + pointer, length)), length)
                  for handle, (pointer, length) in runtime["heap"].items()}
        pointer = 0x8000
        for handle, (record, length) in sorted(blocks.items()):
            pointer = (pointer + 1) & ~1
            cpu.mem_write(base + pointer, record)
            runtime["heap"][handle] = (pointer, length)
            cpu.mem_write(base + handle, struct.pack("<H", pointer))
            pointer += (length + 15) & ~15
        runtime["next_pointer"] = pointer
    if action == 42:
        dispatcher = next(segment for segment in native["segments"]
            if segment["original"][0x04A4:0x04A9] == bytes.fromhex("1e58904555"))
        sp = 0xAFFA
        cpu.mem_write(base + sp, struct.pack("<HHH", 0xFFF0, 0xD000, action))
        from unicorn.x86_const import UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_SS, UC_X86_REG_BP, UC_X86_REG_SP
        for register, value in ((UC_X86_REG_CS, dispatcher["address"] >> 4), (UC_X86_REG_DS, 0xD000),
                                (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xB800), (UC_X86_REG_SP, sp)):
            cpu.reg_write(register, value)
        cpu.emu_start(dispatcher["address"] + 0x04A4, 0xDFFF0, count=30_000_000)
        handler_calls, branch_calls, random_calls = [], [], []
    else:
        handler_calls, branch_calls, random_calls = native["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    steps.append(dict(action=action, output=snapshot(),
        nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), handlerCalls=handler_calls,
        branchCalls=branch_calls, randomCalls=random_calls))
    if action == 10:
        level_four_global_allocations = [dict(handle=handle, **block,
            hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
            for handle, block in sorted(runtime["global_blocks"].items())]
        level_four_global_cursors = [runtime["next_global_handle"][0], runtime["next_global_offset"][0],
                                     runtime["next_global_segment"][0]]

assert [step["nativeReturn"] for step in steps[:13]] == [1, 1, 1, 1, 1, 0, 1, 1, 1, 1, 1, 1, 1]
assert steps[13]["statusCalls"] == [[0, "You find a secret door!"]]
assert steps[24]["statusCalls"] == [[0, "You are sprayed with acid!"]]
assert steps[25]["statusCalls"] == [[0, "You trigger a teleport trap!"]]
assert steps[-3]["statusCalls"] == [[0, "You trigger a hidden glyph!"]]
assert [bytes.fromhex(steps[-2]["output"]["dataSegment"])[0x4E23],
        bytes.fromhex(steps[-2]["output"]["dataSegment"])[0x4E22]] == [29, 31]
assert struct.unpack_from("<H", bytes.fromhex(steps[-1]["output"]["dataSegment"]), 0x96)[0] == 4
arrival_state = steps[-1]["output"]
arrival_state["globalAllocations"] = level_four_global_allocations
arrival_state["nextGlobalHandle"], arrival_state["nextGlobalOffset"], arrival_state["nextGlobalSegment"] = level_four_global_cursors
runtime["user_calls"].clear()
runtime["status_calls"].clear()
return_handlers, return_branches, return_random = native["invoke_with_handler_trace"](9)
for call in runtime["user_calls"]:
    if call["name"] == "SETRECT":
        bottom, right, top, left, offset, segment = call["arguments"]
        cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
level_four_return = dict(action=9, source=arrival_state, output=snapshot(),
    globalAllocations=[dict(handle=handle, **block,
        hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
        for handle, block in sorted(runtime["global_blocks"].items())],
    nextGlobalHandle=runtime["next_global_handle"][0], nextGlobalOffset=runtime["next_global_offset"][0],
    nextGlobalSegment=runtime["next_global_segment"][0], nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
    statusCalls=runtime["status_calls"].copy(), handlerCalls=return_handlers,
    branchCalls=return_branches, randomCalls=return_random, userCalls=runtime["user_calls"].copy())
return_data = bytes.fromhex(level_four_return["output"]["dataSegment"])
assert struct.unpack_from("<H", return_data, 0x96)[0] == 3
assert (return_data[0x4e23], return_data[0x4e22]) == (26, 35)
runtime["user_calls"].clear()
runtime["status_calls"].clear()
return_source = level_four_return["output"]
cpu.mem_write(base, bytes.fromhex(return_source["dataSegment"]))
heap.clear()
for allocation in return_source["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", bytes.fromhex(return_source["dataSegment"]), handle)[0]
    heap[handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
runtime["next_handle"], runtime["next_pointer"] = return_source["nextHandle"], return_source["nextPointer"]
return_global_allocations = level_four_return["globalAllocations"]
runtime["global_blocks"].clear()
for block in return_global_allocations:
    runtime["global_blocks"][block["handle"]] = {name: block[name] for name in ("offset", "length", "segment")}
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
runtime["next_global_handle"][0] = level_four_return["nextGlobalHandle"]
runtime["next_global_offset"][0] = level_four_return["nextGlobalOffset"]
runtime["next_global_segment"][0] = level_four_return["nextGlobalSegment"]
special_room_stage = []
world_segment = native["segments"][7]
def capture_base_room(uc, address, _size, _user):
    offset = address - world_segment["address"]
    if offset == 0x0de5:
        special_room_stage.append(dict(stage="before", state=snapshot(), random=struct.unpack_from("<I", uc.mem_read(base, 0x4fce + 4), 0x4fca)[0]))
    elif offset == 0x0de8:
        special_room_stage.append(dict(stage="after", state=snapshot(), random=struct.unpack_from("<I", uc.mem_read(base, 0x4fce + 4), 0x4fca)[0]))
special_room_hook = cpu.hook_add(UC_HOOK_CODE, capture_base_room)
reentry_handlers, reentry_branches, reentry_random = native["invoke_with_handler_trace"](10)
cpu.hook_del(special_room_hook)
for call in runtime["user_calls"]:
    if call["name"] == "SETRECT":
        bottom, right, top, left, offset, segment = call["arguments"]
        cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
level_three_return_descent = dict(action=10, source=return_source,
    globalAllocations=return_global_allocations, nextGlobalHandle=level_four_return["nextGlobalHandle"],
    nextGlobalOffset=level_four_return["nextGlobalOffset"], nextGlobalSegment=level_four_return["nextGlobalSegment"],
    output=snapshot(), globalAllocationsAfter=[dict(handle=handle, **block,
        hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
        for handle, block in sorted(runtime["global_blocks"].items())],
    nextGlobalHandleAfter=runtime["next_global_handle"][0], nextGlobalOffsetAfter=runtime["next_global_offset"][0],
    nextGlobalSegmentAfter=runtime["next_global_segment"][0], nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
    statusCalls=runtime["status_calls"].copy(), handlerCalls=reentry_handlers,
    branchCalls=reentry_branches, randomCalls=reentry_random, userCalls=runtime["user_calls"].copy(),
    specialRoomStage=special_room_stage)
reentry_data = bytes.fromhex(level_three_return_descent["output"]["dataSegment"])
assert struct.unpack_from("<H", reentry_data, 0x96)[0] == 4
reentry_state = level_three_return_descent["output"]
reentry_global_allocations = level_three_return_descent["globalAllocationsAfter"]
reentry_moves = []
for action in range(1, 9):
    cpu.mem_write(base, reentry_data)
    heap.clear()
    for allocation in reentry_state["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", reentry_data, handle)[0]
        heap[handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    runtime["next_handle"], runtime["next_pointer"] = reentry_state["nextHandle"], reentry_state["nextPointer"]
    runtime["global_blocks"].clear()
    for block in reentry_global_allocations:
        runtime["global_blocks"][block["handle"]] = {name: block[name] for name in ("offset", "length", "segment")}
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
    runtime["next_global_handle"][0] = level_three_return_descent["nextGlobalHandleAfter"]
    runtime["next_global_offset"][0] = level_three_return_descent["nextGlobalOffsetAfter"]
    runtime["next_global_segment"][0] = level_three_return_descent["nextGlobalSegmentAfter"]
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    move_handlers, move_branches, move_random = native["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    reentry_moves.append(dict(action=action, output=snapshot(), nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), handlerCalls=move_handlers,
        branchCalls=move_branches, randomCalls=move_random, userCalls=runtime["user_calls"].copy(),
        globalAllocations=[dict(handle=handle, **block,
            hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
            for handle, block in sorted(runtime["global_blocks"].items())],
        nextGlobalHandle=runtime["next_global_handle"][0], nextGlobalOffset=runtime["next_global_offset"][0],
        nextGlobalSegment=runtime["next_global_segment"][0]))
reentry_second_source = next(step for step in reentry_moves if step["action"] == 2)
reentry_second_state = reentry_second_source["output"]
reentry_second_data = bytes.fromhex(reentry_second_state["dataSegment"])
cpu.mem_write(base, reentry_second_data)
heap.clear()
for allocation in reentry_second_state["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", reentry_second_data, handle)[0]
    heap[handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
runtime["next_handle"], runtime["next_pointer"] = reentry_second_state["nextHandle"], reentry_second_state["nextPointer"]
runtime["global_blocks"].clear()
for block in reentry_second_source["globalAllocations"]:
    runtime["global_blocks"][block["handle"]] = {name: block[name] for name in ("offset", "length", "segment")}
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
runtime["next_global_handle"][0] = reentry_second_source["nextGlobalHandle"]
runtime["next_global_offset"][0] = reentry_second_source["nextGlobalOffset"]
runtime["next_global_segment"][0] = reentry_second_source["nextGlobalSegment"]
reentry_second_moves = []
for action in range(1, 9):
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    move_handlers, move_branches, move_random = native["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    reentry_second_moves.append(dict(action=action, output=snapshot(),
        nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), handlerCalls=move_handlers,
        branchCalls=move_branches, randomCalls=move_random, userCalls=runtime["user_calls"].copy(),
        globalAllocations=[dict(handle=handle, **block,
            hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
            for handle, block in sorted(runtime["global_blocks"].items())],
        nextGlobalHandle=runtime["next_global_handle"][0], nextGlobalOffset=runtime["next_global_offset"][0],
        nextGlobalSegment=runtime["next_global_segment"][0]))
assert len(reentry_second_moves) == 8
reentry_third_source = next(step for step in reentry_second_moves if step["action"] == 4)
reentry_third_state = reentry_third_source["output"]
reentry_third_data = bytes.fromhex(reentry_third_state["dataSegment"])
reentry_third_moves = []
for action in range(1, 9):
    cpu.mem_write(base, reentry_third_data)
    heap.clear()
    for allocation in reentry_third_state["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", reentry_third_data, handle)[0]
        heap[handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    runtime["next_handle"], runtime["next_pointer"] = reentry_third_state["nextHandle"], reentry_third_state["nextPointer"]
    runtime["global_blocks"].clear()
    for block in reentry_third_source["globalAllocations"]:
        runtime["global_blocks"][block["handle"]] = {name: block[name] for name in ("offset", "length", "segment")}
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
    runtime["next_global_handle"][0] = reentry_third_source["nextGlobalHandle"]
    runtime["next_global_offset"][0] = reentry_third_source["nextGlobalOffset"]
    runtime["next_global_segment"][0] = reentry_third_source["nextGlobalSegment"]
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    move_handlers, move_branches, move_random = native["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    reentry_third_moves.append(dict(action=action, output=snapshot(),
        nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), handlerCalls=move_handlers,
        branchCalls=move_branches, randomCalls=move_random, userCalls=runtime["user_calls"].copy(),
        globalAllocations=[dict(handle=handle, **block,
            hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
            for handle, block in sorted(runtime["global_blocks"].items())],
        nextGlobalHandle=runtime["next_global_handle"][0], nextGlobalOffset=runtime["next_global_offset"][0],
        nextGlobalSegment=runtime["next_global_segment"][0]))
assert len(reentry_third_moves) == 8
runtime["global_blocks"].clear()
for block in level_four_global_allocations:
    runtime["global_blocks"][block["handle"]] = {name: block[name] for name in ("offset", "length", "segment")}
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
runtime["next_global_handle"][0], runtime["next_global_offset"][0], runtime["next_global_segment"][0] = level_four_global_cursors
arrival_data = bytes.fromhex(arrival_state["dataSegment"])
cpu.mem_write(base, arrival_data)
heap.clear()
for allocation in arrival_state["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", arrival_data, handle)[0]
    heap[handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
runtime["next_handle"], runtime["next_pointer"] = arrival_state["nextHandle"], arrival_state["nextPointer"]
continuation = []
for action in range(1, 9):
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    handler_calls, branch_calls, random_calls = native["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    continuation.append(dict(action=action, output=snapshot(),
        nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), handlerCalls=handler_calls,
        branchCalls=branch_calls, randomCalls=random_calls))
continuation_second = []
for first_index, first in enumerate(continuation):
    source = first["output"]
    for handle, pointer_length in list(runtime["heap"].items()):
        del runtime["heap"][handle]
    source_data = bytes.fromhex(source["dataSegment"])
    cpu.mem_write(base, source_data)
    for allocation in source["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", source_data, handle)[0]
        runtime["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
    for action in range(1, 9):
        runtime["user_calls"].clear()
        runtime["status_calls"].clear()
        handler_calls, branch_calls, random_calls = native["invoke_with_handler_trace"](action)
        for call in runtime["user_calls"]:
            if call["name"] == "SETRECT":
                bottom, right, top, left, offset, segment = call["arguments"]
                cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
        continuation_second.append(dict(firstAction=first["action"], action=action, output=snapshot(),
            nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
            statusCalls=runtime["status_calls"].copy(), handlerCalls=handler_calls,
            branchCalls=branch_calls, randomCalls=random_calls))
assert len(continuation) == 8 and len(continuation_second) == 64
assert sum(step["nativeReturn"] != 0 for step in continuation_second) == 56
assert sum(step["nativeReturn"] == 0 for step in continuation_second) == 8
assert all(not step["handlerCalls"] and not step["randomCalls"] for step in continuation_second)
assert {(step["firstAction"], step["action"]) for step in continuation_second} == {
    (first, second) for first in range(1, 9) for second in range(1, 9)}
continuation_third = []
for second in continuation_second:
    parent = next(first["output"] for first in continuation if first["action"] == second["firstAction"])
    source = second["output"]
    parent_data = bytes.fromhex(parent["dataSegment"])
    source_data = bytes.fromhex(source["dataSegment"])
    if (parent_data[0x4e23], parent_data[0x4e22]) == (source_data[0x4e23], source_data[0x4e22]):
        continue
    cpu.mem_write(base, source_data)
    heap.clear()
    for allocation in source["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", source_data, handle)[0]
        heap[handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
    for action in range(1, 9):
        runtime["user_calls"].clear()
        runtime["status_calls"].clear()
        handler_calls, branch_calls, random_calls = native["invoke_with_handler_trace"](action)
        for call in runtime["user_calls"]:
            if call["name"] == "SETRECT":
                bottom, right, top, left, offset, segment = call["arguments"]
                cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
        continuation_third.append(dict(firstAction=second["firstAction"], secondAction=second["action"],
            action=action, output=snapshot(), nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
            statusCalls=runtime["status_calls"].copy(), handlerCalls=handler_calls,
            branchCalls=branch_calls, randomCalls=random_calls))
assert len(continuation_third) == 480
assert all(not step["handlerCalls"] and not step["randomCalls"] for step in continuation_third)
fourth_source = next(step for step in continuation_third
    if (step["firstAction"], step["secondAction"], step["action"]) == (8, 7, 3))["output"]
fourth_data = bytes.fromhex(fourth_source["dataSegment"])
cpu.mem_write(base, fourth_data)
heap.clear()
for allocation in fourth_source["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", fourth_data, handle)[0]
    heap[handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
runtime["next_handle"], runtime["next_pointer"] = fourth_source["nextHandle"], fourth_source["nextPointer"]
continuation_fourth = []
for action in range(1, 9):
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    handler_calls, branch_calls, random_calls = native["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    continuation_fourth.append(dict(action=action, output=snapshot(),
        nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), handlerCalls=handler_calls,
        branchCalls=branch_calls, randomCalls=random_calls))
assert len(continuation_fourth) == 8
assert all(not step["handlerCalls"] and not step["randomCalls"] for step in continuation_fourth)
fifth_source = continuation_fourth[-1]["output"]
fifth_data = bytes.fromhex(fifth_source["dataSegment"])
cpu.mem_write(base, fifth_data)
heap.clear()
for allocation in fifth_source["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", fifth_data, handle)[0]
    heap[handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
runtime["next_handle"], runtime["next_pointer"] = fifth_source["nextHandle"], fifth_source["nextPointer"]
continuation_fifth = []
for action in [4] * 8:
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    handler_calls, branch_calls, random_calls = native["invoke_with_handler_trace"](action)
    for call in runtime["user_calls"]:
        if call["name"] == "SETRECT":
            bottom, right, top, left, offset, segment = call["arguments"]
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
    continuation_fifth.append(dict(action=action, output=snapshot(),
        nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), handlerCalls=handler_calls,
        branchCalls=branch_calls, randomCalls=random_calls))
assert len(continuation_fifth) == 8
assert all(not step["handlerCalls"] and not step["randomCalls"] for step in continuation_fifth)
result = dict(sourceSha256=SOURCE_HASH, sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
    movementFixtureSha256=hashlib.sha256(movement_bytes).hexdigest(),
    input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=record.hex())
        for handle, record in sorted(records.items())], nextHandle=entry_source["allocator"]["nextHandle"],
        nextPointer=entry_source["allocator"]["nextPointer"], globalAllocations=base_state.get("globalAllocations", []),
        nextGlobalHandle=base_state.get("nextGlobalHandle"), nextGlobalOffset=base_state.get("nextGlobalOffset"),
        nextGlobalSegment=base_state.get("nextGlobalSegment")),
    actions=ACTIONS, steps=steps, levelFourArrival=arrival_state, levelFourUpStairReturn=level_four_return,
    levelThreeReturnDownStair=level_three_return_descent, levelThreeReturnDownStairMoves=reentry_moves,
    levelThreeReturnDownStairSecondSource=dict(firstAction=2, output=reentry_second_state,
        globalAllocations=reentry_second_source["globalAllocations"],
        nextGlobalHandle=reentry_second_source["nextGlobalHandle"],
        nextGlobalOffset=reentry_second_source["nextGlobalOffset"],
        nextGlobalSegment=reentry_second_source["nextGlobalSegment"]),
    levelThreeReturnDownStairSecondMoves=reentry_second_moves,
    levelThreeReturnDownStairThirdSource=dict(actions=[1, 2, 3, 4], output=reentry_third_state,
        globalAllocations=reentry_third_source["globalAllocations"],
        nextGlobalHandle=reentry_third_source["nextGlobalHandle"],
        nextGlobalOffset=reentry_third_source["nextGlobalOffset"],
        nextGlobalSegment=reentry_third_source["nextGlobalSegment"]),
    levelThreeReturnDownStairThirdMoves=reentry_third_moves,
    levelFourFirstMoves=continuation,
    levelFourSecondMoves=continuation_second, levelFourThirdMoves=continuation_third,
    levelFourFourthSource=dict(firstAction=8, secondAction=7, thirdAction=3, output=fourth_source),
    levelFourFourthMoves=continuation_fourth,
    levelFourFifthSource=fifth_source, levelFourFifthActions=[4] * 8, levelFourFifthMoves=continuation_fifth,
    instructionSlices={
        "playerMovement": dict(segmentIndex=5, offset=0, length=0x3E2,
            sha256=hashlib.sha256(segments[5]["original"][:0x3E2]).hexdigest()),
        "searchDispatcher": dict(segmentIndex=search_index, offset=0x04A4, length=715,
            sha256=hashlib.sha256(segments[search_index]["original"][0x04A4:0x04A4 + 715]).hexdigest()),
        "trapDispatcher": dict(segmentIndex=14, offset=0x0C64, length=0x1A23 - 0x0C64,
            sha256=hashlib.sha256(segments[14]["original"][0x0C64:0x1A23]).hexdigest())},
    limitation="Native-generated entry, map, actor, clock and RNG are retained; this exact route triggers acid, teleport and kind-19 hidden glyph traps, reaches the level-three down stair at (29,31), enters level four, and captures eight first moves, all64 second-direction branches, all480 third-direction branches, and two pinned eight-action continuations. Emulator LocalAlloc blocks occupy the captured 0x8000–0x9b00 range; replay compares their logical records separately from native data bytes.")
# These later route frontiers were captured separately and remain valid for this same arrival.
assert previous_oracle["sourceSha256"] == SOURCE_HASH
assert bytes.fromhex(previous_oracle["levelFourArrival"]["dataSegment"])[:0x6000] == bytes.fromhex(arrival_state["dataSegment"])[:0x6000]
for key in ("levelFourSixthSource", "levelFourSixthMoves", "levelFourSeventhSource", "levelFourSeventhMoves"):
    result[key] = previous_oracle[key]
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
final = bytes.fromhex(steps[-1]["output"]["dataSegment"])
print(json.dumps(dict(actions=len(steps), finalPlayer=[final[0x4E23], final[0x4E22]],
    fourthMoves=len(continuation_fourth), fourthReturns=[step["nativeReturn"] for step in continuation_fourth],
    fifthReturns=[step["nativeReturn"] for step in continuation_fifth],
    resultSha256=result["resultSha256"], fixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(), output=str(OUTPUT)), indent=2))
