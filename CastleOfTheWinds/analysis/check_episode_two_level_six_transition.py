"""Capture the native C2 level-five-to-six stair loader with a stack-safe heap layout."""
import contextlib
import copy
import gzip
import hashlib
import inspect
import io
import json
import os
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
TRANSITION = EVIDENCE / "episode-2-generated-level-transition-oracle.json.gz"
OUTPUT = Path(os.environ.get("CASTLE_L6_OUTPUT", EVIDENCE / "episode-2-level-six-transition-episode-2.json.gz"))
MOVES_OUTPUT = Path(os.environ.get("CASTLE_L6_MOVES_OUTPUT", EVIDENCE / "episode-2-level-six-transition-first-moves-oracle.json.gz"))
GAS_FOLLOWUP_OUTPUT = Path(os.environ.get("CASTLE_L6_GAS_FOLLOWUP_OUTPUT", EVIDENCE / "episode-2-level-six-gas-followup-oracle.json.gz"))
transition_before = TRANSITION.read_bytes()

try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))

    globals_ = native["globals_"]
    hook = globals_["hook"]
    reusable_local_blocks = []

    def allocate_local_block(length):
        size = (length + 15) & ~15
        for index, (pointer, available) in enumerate(reusable_local_blocks):
            if available < size:
                continue
            if available == size:
                reusable_local_blocks.pop(index)
            else:
                reusable_local_blocks[index] = pointer + size, available - size
            return pointer
        pointer = globals_["next_pointer"]
        globals_["next_pointer"] += size
        assert globals_["next_pointer"] <= 0x10000, ("synthetic LocalAlloc exhausted its stack-safe range",
                                                      hex(pointer), length)
        return pointer

    def free_local_block(pointer, length):
        reusable_local_blocks.append((pointer, (length + 15) & ~15))
        reusable_local_blocks.sort()
        merged = []
        for start, size in reusable_local_blocks:
            if merged and merged[-1][0] + merged[-1][1] == start:
                merged[-1] = merged[-1][0], merged[-1][1] + size
            else:
                merged.append((start, size))
        while merged and merged[-1][0] + merged[-1][1] == globals_["next_pointer"]:
            globals_["next_pointer"] = merged.pop()[0]
        reusable_local_blocks[:] = merged

    hook_source = inspect.getsource(hook)
    hook_source = hook_source.replace(
        'pointer = next_pointer\n            next_pointer += (length + 15) & ~15\n            assert next_pointer <= 0x10000, ("synthetic LocalAlloc exhausted its stack-safe range", hex(pointer), length)',
        "pointer = allocate_local_block(length)")
    hook_source = hook_source.replace(
        'pointer = next_pointer\n                next_pointer += (length + 15) & ~15\n                assert next_pointer <= 0x10000, ("synthetic LocalReAlloc exhausted its stack-safe range", hex(pointer), length)',
        "old_pointer = pointer\n                pointer = allocate_local_block(length)")
    hook_source = hook_source.replace(
        'cpu.mem_write(DATA_BASE + pointer, bytes(cpu.mem_read(DATA_BASE + heap[handle][0], old_length)) + bytes(length - old_length))\n                cpu.mem_write(DATA_BASE + handle, struct.pack("<H", pointer))',
        'cpu.mem_write(DATA_BASE + pointer, bytes(cpu.mem_read(DATA_BASE + old_pointer, old_length)) + bytes(length - old_length))\n                cpu.mem_write(DATA_BASE + handle, struct.pack("<H", pointer))\n                free_local_block(old_pointer, old_length)')
    hook_source = hook_source.replace(
        "heap.pop(handle)\n        ret(2)",
        "pointer, length = heap.pop(handle)\n        if handle >= 0x6060:\n            free_local_block(pointer, length)\n        ret(2)")
    if hook_source.count("allocate_local_block(length)") != 2 or hook_source.count("free_local_block(") != 2:
        raise RuntimeError("C2 level-six return harness did not attach the reusable LocalAlloc shim.")
    hook_globals = hook.__globals__
    hook_globals.update(allocate_local_block=allocate_local_block, free_local_block=free_local_block)
    exec(hook_source, hook_globals)
    hook.__code__ = hook_globals["hook"].__code__

    native["stage_offsets"].update({0x1DA4: "beforeContainers", 0x1EDC: "floorItems",
                                    0x1F24: "beforeTraps", 0x103A: "afterTraps"})
    for name, value in (("stage_captures", {6: {}}), ("container_calls", []), ("item_property_calls", []),
                        ("special_room_stages", []), ("special_room_dispatcher_stages", {}),
                        ("special_room_placement_calls", []), ("special_room_creature_calls", [])):
        native[name][6] = value

    # The default level-three-through-five fixture puts SS:BP at the top of DS. Level six adds enough LocalAlloc
    # blocks to reach that frame, so keep the native stack in the free 0xc000 range below the 0xd000 heap.
    for key, callback in (("stage_hook", "capture_stage"), ("special_room_hook", "trace_special_room_stage"),
                          ("item_hook", "trace_item_selection"), ("container_hook", "trace_container_factory"),
                          ("property_hook", "trace_item_property_append")):
        native[key] = native["cpu"].hook_add(UC_HOOK_CODE, native[callback])
    native["stack"] = 0xC000
    level_six_clock_override = [os.environ.get("CASTLE_L6_ALT_CLOCK") == "1" or
                                "CASTLE_L6_DOS_DATE" in os.environ or "CASTLE_L6_DOS_TIME" in os.environ]
    dos_date = os.environ.get("CASTLE_L6_DOS_DATE", "2026-10-18")
    dos_time = os.environ.get("CASTLE_L6_DOS_TIME", "10:59:28.40")
    year, month, day = (int(part) for part in dos_date.split("-"))
    hour, minute, second, hundredth = (int(part) for part in dos_time.replace(".", ":").split(":"))

    def override_level_six_clock(uc, interrupt, _):
        if not level_six_clock_override[0] or interrupt != 0x21:
            return
        function = uc.reg_read(native["UC_X86_REG_AX"]) >> 8
        if function == 0x2A:
            uc.reg_write(native["UC_X86_REG_AX"], 0x2A05)
            uc.reg_write(native["UC_X86_REG_CX"], year)
            uc.reg_write(native["UC_X86_REG_DX"], month << 8 | day)
        elif function == 0x2C:
            uc.reg_write(native["UC_X86_REG_CX"], hour << 8 | minute)
            uc.reg_write(native["UC_X86_REG_DX"], second << 8 | hundredth)

    native["cpu"].hook_add(native["UC_HOOK_INTR"], override_level_six_clock)

    # The level-six roster can extend into the old FF00 action stack during a due actor turn.
    def invoke_player_action_level_six(action):
        cpu, base, segments = native["cpu"], native["base"], native["segments"]
        selector = segments[7]["address"] >> 4
        stack = 0xC000
        cpu.mem_write(base + stack, struct.pack("<HHH", 0x2F00, selector, action))
        for register, value in ((native["UC_X86_REG_CS"], segments[5]["address"] >> 4),
                                (native["UC_X86_REG_DS"], 0xD000), (native["UC_X86_REG_SS"], 0xD000),
                                (native["UC_X86_REG_BP"], stack - 0x200),
                                (native["UC_X86_REG_SP"], stack)):
            cpu.reg_write(register, value)
        cpu.emu_start(segments[5]["address"], 0, count=30_000_000)
        assert cpu.reg_read(native["UC_X86_REG_CS"]) == selector
        assert cpu.reg_read(native["UC_X86_REG_IP"]) == 0x2F00
        assert cpu.reg_read(native["UC_X86_REG_SP"]) == stack + 6

    native["invoke_player_action"] = invoke_player_action_level_six

    def reject_map_backed_actor_record(uc, address, _size, _user):
        if address != native["segments"][15]["address"] + 0x3672:
            return
        sp = uc.reg_read(native["UC_X86_REG_SP"])
        return_ip, return_cs, record = struct.unpack("<3H", uc.mem_read(native["base"] + sp, 6))
        if 0x0CF2 <= record < 0x3CF2:
            raise AssertionError(f"Native level-six handler received map address DS:{record:04x} "
                                 f"as an actor record (caller {return_cs:04x}:{return_ip:04x}).")

    native["cpu"].hook_add(native["UC_HOOK_CODE"], reject_map_backed_actor_record)
    source = inspect.getsource(native["enter_next_generated_level"])
    source = source.replace("== expected_dimensions - 8",
                            "== (expected_dimensions - 8 if level < 6 else expected_dimensions)")
    if source.count("if level in (4, 5):") != 1:
        raise RuntimeError("C2 transition harness no longer has one level-four/five stair-return branch.")
    action_restore = '''    stair_action_captures.append(dict(action=10, sourceLevel=current_level,
                                      destinationLevel=level, source=before_action_state,
                                      trace=action_trace, state=action_state))
    cpu.mem_write(base, before_action_data)'''
    action_return = '''    stair_action_captures.append(dict(action=10, sourceLevel=current_level,
                                      destinationLevel=level, source=before_action_state,
                                      trace=action_trace, state=action_state))
    if level == 6:
        after_action = bytes(cpu.mem_read(base, 0x10000))
        globals_["level6MoveSnapshot"] = dict(memory=bytes(cpu.mem_read(0, 0x200000)),
            context=cpu.context_save(), data=after_action, heap=heap.copy(),
            records={handle: bytes(cpu.mem_read(base + pointer, length)) for handle, (pointer, length) in heap.items()},
            nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
            globalBlocks=copy.deepcopy(globals_["global_blocks"]),
            globalBytes={handle: bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"]))
                for handle, block in globals_["global_blocks"].items()},
            globalCursors=(globals_["next_global_handle"][0], globals_["next_global_offset"][0],
                globals_["next_global_segment"][0]), reusableLocalBlocks=reusable_local_blocks.copy())
        stair_y, stair_x = struct.unpack_from("<2B", after_action, 0x3da2 + level * 36)
        return_input = bytearray(after_action)
        return_input[0x4e22], return_input[0x4e23] = stair_y, stair_x
        cpu.mem_write(base, bytes(return_input))
        return_source = capture()
        start_transition_trace()
        try:
            invoke_player_action(9)
        finally:
            return_trace = stop_transition_trace()
        stair_return_captures.append(dict(action=9, sourceLevel=6, destinationLevel=5,
                                          source=return_source, trace=return_trace, state=capture()))
    cpu.mem_write(base, before_action_data)'''
    if source.count(action_restore) != 1:
        raise RuntimeError("C2 transition harness no longer has one action-state restore point.")
    source = source.replace(action_restore, action_return)
    source = source.replace("UC_X86_REG_BP, 0xFE00", "UC_X86_REG_BP, 0xBE00 if level == 6 else 0xFE00")
    source = source.replace(
        "for token in (stage_hook, special_room_hook, item_hook, container_hook, property_hook):\n        cpu.hook_del(token)",
        "for token in (stage_hook, special_room_hook, item_hook, container_hook, property_hook):\n        cpu.hook_del(token)\n    if level == 6:\n        stage_hook = cpu.hook_add(UC_HOOK_CODE, capture_stage)\n        special_room_hook = cpu.hook_add(UC_HOOK_CODE, trace_special_room_stage)\n        item_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_selection)\n        container_hook = cpu.hook_add(UC_HOOK_CODE, trace_container_factory)\n        property_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_property_append)")
    source = source.replace(
        "stage_hook = cpu.hook_add(UC_HOOK_CODE, capture_stage)\n    special_room_hook = cpu.hook_add(UC_HOOK_CODE, trace_special_room_stage)\n    item_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_selection)\n    container_hook = cpu.hook_add(UC_HOOK_CODE, trace_container_factory)\n    property_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_property_append)\n    cpu.mem_write(base + stack",
        "if level != 6:\n        stage_hook = cpu.hook_add(UC_HOOK_CODE, capture_stage)\n        special_room_hook = cpu.hook_add(UC_HOOK_CODE, trace_special_room_stage)\n        item_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_selection)\n        container_hook = cpu.hook_add(UC_HOOK_CODE, trace_container_factory)\n        property_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_property_append)\n    cpu.mem_write(base + stack")
    if "if level == 6:\n        stage_hook = cpu.hook_add" not in source or "if level != 6:\n        stage_hook = cpu.hook_add" not in source:
        raise RuntimeError("C2 level-six population capture hooks were not retained across transition dispatch.")
    source = source.replace('assert globals_["next_pointer"] < minimum_sp[0] - 0x100',
                            'assert 0x6000 < minimum_sp[0] <= stack < 0xD000')
    native["reusable_local_blocks"] = reusable_local_blocks
    exec(source, native)

    generation_stages = {}

    def capture_level_six_generation(uc, address, _size, _user):
        offset = address - native["segments"][7]["address"]
        if offset not in (0x0C6C, 0x0A10):
            return
        data = bytes(uc.mem_read(native["base"], 0x10000))
        allocations = [dict(handle=handle, length=length,
                            hex=bytes(uc.mem_read(native["base"] + pointer, length)).hex())
                       for handle, (pointer, length) in sorted(native["heap"].items())]
        generation_stages["input" if offset == 0x0C6C else "output"] = dict(
            dataSegment=data.hex(), allocations=allocations,
            nextHandle=native["globals_"]["next_handle"],
            nextPointer=native["globals_"]["next_pointer"])

    generation_hook = native["cpu"].hook_add(UC_HOOK_CODE, capture_level_six_generation,
        begin=native["segments"][7]["address"] + 0x0C6C,
        end=native["segments"][7]["address"] + 0x0C6C)
    output_hook = native["cpu"].hook_add(UC_HOOK_CODE, capture_level_six_generation,
        begin=native["segments"][7]["address"] + 0x0A10,
        end=native["segments"][7]["address"] + 0x0A10)
    stage_offsets = {0x1DA4: "beforeContainers", 0x1EDC: "floorItems",
                     0x1F24: "beforeTraps", 0x103A: "afterTraps"}

    def capture_level_six_stage(uc, address, _size, _user):
        name = stage_offsets.get(address - native["segments"][7]["address"])
        stages = native["stage_captures"][6]
        if name is None or name in stages:
            return
        data = bytes(uc.mem_read(native["base"], 0x10000))
        allocations = [dict(handle=handle, length=length,
                            hex=bytes(uc.mem_read(native["base"] + pointer, length)).hex())
                       for handle, (pointer, length) in sorted(native["heap"].items())]
        stages[name] = dict(data=data.hex(), allocations=allocations,
                            nextHandle=native["globals_"]["next_handle"],
                            nextPointer=native["globals_"]["next_pointer"])

    stage_hook = native["cpu"].hook_add(UC_HOOK_CODE, capture_level_six_stage)
    level6, transition = native["enter_next_generated_level"](6, 64)
    native["cpu"].hook_del(generation_hook)
    native["cpu"].hook_del(output_hook)
    native["cpu"].hook_del(stage_hook)
    assert tuple(generation_stages) == ("input", "output")
    level6_return = copy.deepcopy(native["stair_return_captures"][-1])
    assert level6_return["sourceLevel"] == 6 and level6_return["destinationLevel"] == 5
    move_snapshot = globals_["level6MoveSnapshot"]
    stair_action = native["stair_action_captures"][-1]
    def capture_level_six_move_snapshot():
        return dict(memory=bytes(native["cpu"].mem_read(0, 0x200000)), context=native["cpu"].context_save(),
            data=bytes(native["cpu"].mem_read(native["base"], 0x10000)), heap=native["heap"].copy(),
            records={handle: bytes(native["cpu"].mem_read(native["base"] + pointer, length))
                for handle, (pointer, length) in native["heap"].items()},
            nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
            globalBlocks=copy.deepcopy(globals_["global_blocks"]),
            globalBytes={handle: bytes(native["cpu"].mem_read(block["segment"] * 16 + block["offset"], block["length"]))
                for handle, block in globals_["global_blocks"].items()},
            globalCursors=(globals_["next_global_handle"][0], globals_["next_global_offset"][0],
                globals_["next_global_segment"][0]), reusableLocalBlocks=reusable_local_blocks.copy())

    def restore_level_six_move_snapshot(snapshot=move_snapshot):
        native["cpu"].mem_write(0, snapshot["memory"])
        native["cpu"].context_restore(snapshot["context"])
        native["cpu"].mem_write(native["base"], snapshot["data"])
        native["heap"].clear()
        native["heap"].update(snapshot["heap"])
        for handle, record in snapshot["records"].items():
            pointer, _length = native["heap"][handle]
            native["cpu"].mem_write(native["base"] + pointer, record)
        globals_["next_handle"], globals_["next_pointer"] = snapshot["nextHandle"], snapshot["nextPointer"]
        globals_["global_blocks"].clear()
        globals_["global_blocks"].update(snapshot["globalBlocks"])
        for handle, record in snapshot["globalBytes"].items():
            block = globals_["global_blocks"][handle]
            native["cpu"].mem_write(block["segment"] * 16 + block["offset"], record)
        (globals_["next_global_handle"][0], globals_["next_global_offset"][0],
         globals_["next_global_segment"][0]) = snapshot["globalCursors"]
        reusable_local_blocks[:] = snapshot["reusableLocalBlocks"]
    first_moves = []
    gas_followup_moves = []
    gas_third_moves = []
    gas_fourth_moves = []
    gas_fifth_moves = []
    gas_sixth_moves = []
    gas_seventh_moves = []
    gas_eighth_moves = []
    restore_level_six_move_snapshot()
    restored_entry = native["capture"]()
    if restored_entry["sha256"] != stair_action["state"]["sha256"] or \
            restored_entry["nextHandle"] != stair_action["state"]["nextHandle"] or \
            restored_entry["globalAllocations"] != stair_action["state"]["globalAllocations"]:
        raise AssertionError(f"Native isolated level-six movement source differs from parent fixture: "
            f"state {restored_entry['sha256']}/{stair_action['state']['sha256']}, "
            f"handles {restored_entry['nextHandle']}/{stair_action['state']['nextHandle']}, "
            f"allocations {len(restored_entry['allocations'])}/{len(stair_action['state']['allocations'])}, "
            f"globals {len(restored_entry['globalAllocations'])}/{len(stair_action['state']['globalAllocations'])}.")
    for action in range(1, 9):
        restore_level_six_move_snapshot()
        globals_["user_calls"].clear()
        globals_["status_calls"].clear()
        native["start_transition_trace"]()
        native["invoke_player_action"](action)
        trace = native["stop_transition_trace"]()
        state = native["capture"]()
        first_moves.append(dict(action=action, actionAx=native["cpu"].reg_read(native["UC_X86_REG_AX"]),
                                trace=trace, state=state))
        if action == 1:
            gas_source_hash = state["sha256"]
            gas_snapshot = capture_level_six_move_snapshot()
            for followup_action in range(1, 9):
                restore_level_six_move_snapshot(gas_snapshot)
                globals_["user_calls"].clear()
                globals_["status_calls"].clear()
                native["start_transition_trace"]()
                native["invoke_player_action"](followup_action)
                followup_trace = native["stop_transition_trace"]()
                followup_state = native["capture"]()
                gas_followup_moves.append(dict(firstAction=1, action=followup_action,
                    actionAx=native["cpu"].reg_read(native["UC_X86_REG_AX"]),
                    trace=followup_trace, state=followup_state))
                if followup_action in (1, 5):
                    followup_snapshot = capture_level_six_move_snapshot()
                    for third_action in range(1, 9):
                        restore_level_six_move_snapshot(followup_snapshot)
                        globals_["user_calls"].clear()
                        globals_["status_calls"].clear()
                        native["start_transition_trace"]()
                        native["invoke_player_action"](third_action)
                        third_trace = native["stop_transition_trace"]()
                        third_state = native["capture"]()
                        gas_third_moves.append(dict(firstAction=1, secondAction=followup_action,
                            action=third_action, actionAx=native["cpu"].reg_read(native["UC_X86_REG_AX"]),
                            trace=third_trace, state=third_state))
                        previous_data = bytes.fromhex(followup_state["dataSegment"])
                        current_data = bytes.fromhex(third_state["dataSegment"])
                        if (current_data[0x4e23] != previous_data[0x4e23] or current_data[0x4e22] != previous_data[0x4e22]):
                            third_snapshot = capture_level_six_move_snapshot()
                            for fourth_action in range(1, 9):
                                restore_level_six_move_snapshot(third_snapshot)
                                globals_["user_calls"].clear()
                                globals_["status_calls"].clear()
                                native["start_transition_trace"]()
                                native["invoke_player_action"](fourth_action)
                                fourth_trace = native["stop_transition_trace"]()
                                fourth_state = native["capture"]()
                                gas_fourth_moves.append(dict(firstAction=1, secondAction=followup_action,
                                    thirdAction=third_action, action=fourth_action,
                                    actionAx=native["cpu"].reg_read(native["UC_X86_REG_AX"]),
                                    trace=fourth_trace, state=fourth_state))
                                third_data = bytes.fromhex(third_state["dataSegment"])
                                current_data = bytes.fromhex(fourth_state["dataSegment"])
                                if (current_data[0x4e23] != third_data[0x4e23] or current_data[0x4e22] != third_data[0x4e22]):
                                    fourth_snapshot = capture_level_six_move_snapshot()
                                    for fifth_action in range(1, 9):
                                        restore_level_six_move_snapshot(fourth_snapshot)
                                        globals_["user_calls"].clear()
                                        globals_["status_calls"].clear()
                                        native["start_transition_trace"]()
                                        native["invoke_player_action"](fifth_action)
                                        fifth_trace = native["stop_transition_trace"]()
                                        fifth_state = native["capture"]()
                                        gas_fifth_moves.append(dict(firstAction=1, secondAction=followup_action,
                                            thirdAction=third_action, fourthAction=fourth_action,
                                            action=fifth_action,
                                            actionAx=native["cpu"].reg_read(native["UC_X86_REG_AX"]),
                                            trace=fifth_trace, state=fifth_state))
                                        fourth_data = bytes.fromhex(fourth_state["dataSegment"])
                                        current_data = bytes.fromhex(fifth_state["dataSegment"])
                                        if (current_data[0x4e23] != fourth_data[0x4e23] or current_data[0x4e22] != fourth_data[0x4e22]):
                                            fifth_snapshot = capture_level_six_move_snapshot()
                                            for sixth_action in range(1, 9):
                                                restore_level_six_move_snapshot(fifth_snapshot)
                                                globals_["user_calls"].clear()
                                                globals_["status_calls"].clear()
                                                native["start_transition_trace"]()
                                                native["invoke_player_action"](sixth_action)
                                                sixth_trace = native["stop_transition_trace"]()
                                                sixth_state = native["capture"]()
                                                gas_sixth_moves.append(dict(firstAction=1, secondAction=followup_action,
                                                    thirdAction=third_action, fourthAction=fourth_action,
                                                    fifthAction=fifth_action, action=sixth_action,
                                                    actionAx=native["cpu"].reg_read(native["UC_X86_REG_AX"]),
                                                    trace=sixth_trace, state=sixth_state))
                                                fifth_data = bytes.fromhex(fifth_state["dataSegment"])
                                                current_data = bytes.fromhex(sixth_state["dataSegment"])
                                                if (current_data[0x4e23] != fifth_data[0x4e23] or current_data[0x4e22] != fifth_data[0x4e22]):
                                                    sixth_snapshot = capture_level_six_move_snapshot()
                                                    for seventh_action in range(1, 9):
                                                        restore_level_six_move_snapshot(sixth_snapshot)
                                                        globals_["user_calls"].clear()
                                                        globals_["status_calls"].clear()
                                                        native["start_transition_trace"]()
                                                        native["invoke_player_action"](seventh_action)
                                                        seventh_trace = native["stop_transition_trace"]()
                                                        seventh_state = native["capture"]()
                                                        gas_seventh_moves.append(dict(firstAction=1, secondAction=followup_action,
                                                            thirdAction=third_action, fourthAction=fourth_action,
                                                            fifthAction=fifth_action, sixthAction=sixth_action,
                                                            action=seventh_action,
                                                            actionAx=native["cpu"].reg_read(native["UC_X86_REG_AX"]),
                                                            trace=seventh_trace, state=seventh_state))
                                                        sixth_data = bytes.fromhex(sixth_state["dataSegment"])
                                                        current_data = bytes.fromhex(seventh_state["dataSegment"])
                                                        if (current_data[0x4e23] != sixth_data[0x4e23] or current_data[0x4e22] != sixth_data[0x4e22]):
                                                            seventh_snapshot = capture_level_six_move_snapshot()
                                                            for eighth_action in range(1, 9):
                                                                restore_level_six_move_snapshot(seventh_snapshot)
                                                                globals_["user_calls"].clear()
                                                                globals_["status_calls"].clear()
                                                                native["start_transition_trace"]()
                                                                native["invoke_player_action"](eighth_action)
                                                                eighth_trace = native["stop_transition_trace"]()
                                                                eighth_state = native["capture"]()
                                                                gas_eighth_moves.append(dict(firstAction=1, secondAction=followup_action,
                                                                    thirdAction=third_action, fourthAction=fourth_action,
                                                                    fifthAction=fifth_action, sixthAction=sixth_action,
                                                                    seventhAction=seventh_action, action=eighth_action,
                                                                    actionAx=native["cpu"].reg_read(native["UC_X86_REG_AX"]),
                                                                    trace=eighth_trace, state=eighth_state))
    level6["stages"] = native["stage_captures"][6]
    primary_builder_stages = copy.deepcopy(generation_stages)
    primary_special_room_stages = copy.deepcopy(native["special_room_stages"][6])
    primary_special_room_dispatcher_stages = copy.deepcopy(native["special_room_dispatcher_stages"][6])
    primary_special_room_placement_calls = copy.deepcopy(native["special_room_placement_calls"][6])
    primary_special_room_creature_calls = copy.deepcopy(native["special_room_creature_calls"][6])
    data = bytes.fromhex(level6["dataSegment"])
    assert transition["destinationLevel"] == 6 and stair_action["destinationLevel"] == 6
    assert struct.unpack_from("<H", data, 0x0096)[0] == 6
    assert (data[0x0388], data[0x038A]) == (64, 64)
    if not level_six_clock_override[0]:
        assert len(level6["allocations"]) == 95
        assert struct.unpack_from("<I", data, 0x4FCA)[0] == 0x9A6B445D
        assert data[0x3DA2 + 6 * 36 + 2:0x3DA2 + 6 * 36 + 4] == bytes((5, 2))
        assert data[0x3DA2 + 6 * 36 + 6:0x3DA2 + 6 * 36 + 8] == bytes((5, 3))
    else:
        assert len(level6["allocations"]) > 8
        assert struct.unpack_from("<I", data, 0x4F60)[0] != 0

    slices = native["code_slices"]
    effect_slices = {
        "baseRoomStateEffect": dict(segmentIndex=7, offset=0x2012, length=0x15a,
            sha256=hashlib.sha256(native["segments"][7]["original"][0x2012:0x216c]).hexdigest()),
        "timedEffectInsertion": dict(segmentIndex=14, offset=0, length=0x1a3,
            sha256=hashlib.sha256(native["segments"][14]["original"][:0x1a3]).hexdigest()),
    }
    world_code = native["segments"][7]["original"]
    room_table_pointer = struct.unpack_from("<H", world_code, 0x9F + 6 * 0x24)[0]
    catalog = native["segments"][20]["original"]
    template_offset = 0x6E + 14 * 0x19
    template = catalog[template_offset:template_offset + 0x19]
    room_type = template[0]
    header_offset = struct.unpack_from("<H", catalog, 0x43 + room_type * 2)[0]
    room_offset = struct.unpack_from("<H", catalog, 0x6C5 + room_type * 2)[0]
    header = catalog[header_offset:header_offset + 12]
    room = catalog[room_offset:room_offset + header[0] * header[1]]
    result = dict(sourceSha256=native["native"]["SOURCE_HASH"],
        input=dict(source=stair_action["source"], actionTrace=stair_action["trace"],
                   actionState=stair_action["state"]),
        transition=transition, level6=level6,
        baseRoom=dict(pointer=room_table_pointer, bytes=world_code[room_table_pointer:room_table_pointer + 0x30].hex()),
        specialRoomAsset=dict(templateIndex=14, type=room_type, template=template.hex(),
            header=header.hex(), room=room.hex()),
        level6Generation=dict(builderStages=primary_builder_stages,
            specialRoomStages=primary_special_room_stages,
            specialRoomDispatcherStages=primary_special_room_dispatcher_stages,
            specialRoomPlacementCalls=primary_special_room_placement_calls,
            specialRoomCreatureCalls=primary_special_room_creature_calls),
        level6Return=level6_return,
        instructionSlices={**{name: slices[name] for name in ("stairCaller", "stairConnectionFinder", "levelLoader",
            "levelDispatcher", "generatedBuilder", "containerPopulation", "arrivalSceneEntry", "markNearby")},
            **effect_slices},
        emulator="Original CASTLE2 action10 and 1038:0bf6 level loader in Unicorn. DOS date/time and RNG are seeded inputs; local allocations begin at DS:0xd000 and the native stack frame remains below DS:0xd000.",
        limitations=["Player is placed on the native level-five down stair before action10; the walking approach is outside this trace.",
                     "The level6 return trace starts on the first up stair after native 1038:0bf6 construction; walking to the stair is outside this trace.",
                     "Win16 drawing, message windows and graphics are represented by the existing bounded import shims."])
    digest = hashlib.sha256()
    digest.update(bytes.fromhex(result["sourceSha256"]))
    digest.update(bytes.fromhex(result["input"]["source"]["sha256"]))
    digest.update(bytes.fromhex(level6["sha256"]))
    digest.update(bytes.fromhex(result["baseRoom"]["bytes"]))
    digest.update(bytes.fromhex(result["specialRoomAsset"]["template"]))
    digest.update(bytes.fromhex(result["specialRoomAsset"]["header"]))
    digest.update(bytes.fromhex(result["specialRoomAsset"]["room"]))
    digest.update(bytes.fromhex(level6_return["state"]["sha256"]))
    digest.update(json.dumps(dict(transition=transition, trace=stair_action["trace"], slices=result["instructionSlices"]),
                             separators=(",", ":")).encode())
    digest.update(json.dumps(dict(trace=level6_return["trace"], sourceSha256=level6_return["source"]["sha256"]),
                             separators=(",", ":")).encode())
    result["resultSha256"] = digest.hexdigest()
    OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
    first_moves_result = dict(sourceSha256=result["sourceSha256"],
        parentFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
        parentResultSha256=result["resultSha256"],
        levelSixSeed=struct.unpack_from("<I", bytes.fromhex(stair_action["state"]["dataSegment"]), 0x4F60)[0],
        sourceStateSha256=stair_action["state"]["sha256"], cases=first_moves,
        instructionSlices={name: slices[name] for name in ("playerAction", "levelDispatcher")},
        emulator="Original CASTLE2 player-action dispatcher and generated-floor movement in Unicorn, replayed independently from the captured level-six entry state for each direction.",
        limitations=["These are the eight first actions from one captured level-six seed and source state; later actions and other seeds are outside this fixture."])
    movement_digest = hashlib.sha256()
    movement_digest.update(bytes.fromhex(first_moves_result["parentResultSha256"]))
    movement_digest.update(bytes.fromhex(first_moves_result["sourceStateSha256"]))
    for case in first_moves:
        movement_digest.update(bytes.fromhex(case["state"]["sha256"]))
        movement_digest.update(json.dumps(dict(action=case["action"], actionAx=case["actionAx"], trace=case["trace"]),
                                         separators=(",", ":")).encode())
    first_moves_result["resultSha256"] = movement_digest.hexdigest()
    MOVES_OUTPUT.write_bytes(gzip.compress(json.dumps(first_moves_result, separators=(",", ":")).encode(), mtime=0))
    gas_followup_result = dict(sourceSha256=first_moves_result["sourceSha256"],
        parentFixtureSha256=hashlib.sha256(MOVES_OUTPUT.read_bytes()).hexdigest(),
        parentResultSha256=first_moves_result["resultSha256"],
        sourceStateSha256=gas_source_hash, firstAction=1, cases=gas_followup_moves,
        instructionSlices={name: slices[name] for name in ("playerAction", "levelDispatcher")},
        emulator="Original CASTLE2 player-action dispatcher in Unicorn, continuing each direction from the exact native poison-gas first-action result.",
        limitations=["These are the eight second actions from the one captured level-six gas-trap result; later actions and other level-six sources remain outside this fixture."])
    followup_digest = hashlib.sha256()
    followup_digest.update(bytes.fromhex(gas_followup_result["parentResultSha256"]))
    followup_digest.update(bytes.fromhex(gas_followup_result["sourceStateSha256"]))
    for case in gas_followup_moves:
        followup_digest.update(bytes.fromhex(case["state"]["sha256"]))
        followup_digest.update(json.dumps(dict(firstAction=case["firstAction"], action=case["action"],
            actionAx=case["actionAx"], trace=case["trace"]), separators=(",", ":")).encode())
    gas_followup_result["resultSha256"] = followup_digest.hexdigest()
    GAS_FOLLOWUP_OUTPUT.write_bytes(gzip.compress(json.dumps(gas_followup_result, separators=(",", ":")).encode(), mtime=0))
    third_result = dict(sourceSha256=gas_followup_result["sourceSha256"],
        parentFixtureSha256=hashlib.sha256(GAS_FOLLOWUP_OUTPUT.read_bytes()).hexdigest(),
        parentResultSha256=gas_followup_result["resultSha256"],
        cases=gas_third_moves,
        instructionSlices={name: slices[name] for name in ("playerAction", "levelDispatcher")},
        emulator="Original CASTLE2 player-action dispatcher in Unicorn, continuing each moving native post-gas second action from its exact captured result.",
        limitations=["These are third actions from the two moving second actions of one captured level-six gas-trap result; later actions and other level-six sources remain outside this fixture."])
    third_digest = hashlib.sha256()
    third_digest.update(bytes.fromhex(third_result["parentResultSha256"]))
    for case in gas_third_moves:
        third_digest.update(bytes.fromhex(case["state"]["sha256"]))
        third_digest.update(json.dumps(dict(firstAction=case["firstAction"], secondAction=case["secondAction"],
            action=case["action"], actionAx=case["actionAx"], trace=case["trace"]), separators=(",", ":")).encode())
    third_result["resultSha256"] = third_digest.hexdigest()
    third_path = EVIDENCE / "episode-2-level-six-gas-third-moves-oracle.json.gz"
    third_path.write_bytes(gzip.compress(json.dumps(third_result, separators=(",", ":")).encode(), mtime=0))
    fourth_result = dict(sourceSha256=third_result["sourceSha256"],
        parentFixtureSha256=hashlib.sha256(third_path.read_bytes()).hexdigest(),
        parentResultSha256=third_result["resultSha256"], cases=gas_fourth_moves,
        instructionSlices={name: slices[name] for name in ("playerAction", "levelDispatcher")},
        emulator="Original CASTLE2 player-action dispatcher in Unicorn, continuing each moving native third action from its exact captured result.",
        limitations=["These are fourth actions from the moving native third actions of two captured post-gas branches; later actions and other level-six sources remain outside this fixture."])
    fourth_digest = hashlib.sha256()
    fourth_digest.update(bytes.fromhex(fourth_result["parentResultSha256"]))
    for case in gas_fourth_moves:
        fourth_digest.update(bytes.fromhex(case["state"]["sha256"]))
        fourth_digest.update(json.dumps(dict(firstAction=case["firstAction"], secondAction=case["secondAction"],
            thirdAction=case["thirdAction"], action=case["action"], actionAx=case["actionAx"],
            trace=case["trace"]), separators=(",", ":")).encode())
    fourth_result["resultSha256"] = fourth_digest.hexdigest()
    fourth_path = EVIDENCE / "episode-2-level-six-gas-fourth-moves-oracle.json.gz"
    fourth_path.write_bytes(gzip.compress(json.dumps(fourth_result, separators=(",", ":")).encode(), mtime=0))
    fifth_result = dict(sourceSha256=fourth_result["sourceSha256"],
        parentFixtureSha256=hashlib.sha256(fourth_path.read_bytes()).hexdigest(),
        parentResultSha256=fourth_result["resultSha256"], cases=gas_fifth_moves,
        instructionSlices={name: slices[name] for name in ("playerAction", "levelDispatcher")},
        emulator="Original CASTLE2 player-action dispatcher in Unicorn, continuing each moving native fourth action from its exact captured result.",
        limitations=["These are fifth actions from the moving native fourth actions of the captured post-gas route; later actions and other level-six sources remain outside this fixture."])
    fifth_digest = hashlib.sha256()
    fifth_digest.update(bytes.fromhex(fifth_result["parentResultSha256"]))
    for case in gas_fifth_moves:
        fifth_digest.update(bytes.fromhex(case["state"]["sha256"]))
        fifth_digest.update(json.dumps(dict(firstAction=case["firstAction"], secondAction=case["secondAction"],
            thirdAction=case["thirdAction"], fourthAction=case["fourthAction"], action=case["action"],
            actionAx=case["actionAx"], trace=case["trace"]), separators=(",", ":")).encode())
    fifth_result["resultSha256"] = fifth_digest.hexdigest()
    fifth_path = EVIDENCE / "episode-2-level-six-gas-fifth-moves-oracle.json.gz"
    fifth_path.write_bytes(gzip.compress(json.dumps(fifth_result, separators=(",", ":")).encode(), mtime=0))
    sixth_result = dict(sourceSha256=fifth_result["sourceSha256"],
        parentFixtureSha256=hashlib.sha256(fifth_path.read_bytes()).hexdigest(),
        parentResultSha256=fifth_result["resultSha256"], cases=gas_sixth_moves,
        instructionSlices={name: slices[name] for name in ("playerAction", "levelDispatcher")},
        emulator="Original CASTLE2 player-action dispatcher in Unicorn, continuing each moving native fifth action from its exact captured result.",
        limitations=["These are sixth actions from the moving native fifth actions of the captured post-gas route; later actions and other level-six sources remain outside this fixture."])
    sixth_digest = hashlib.sha256()
    sixth_digest.update(bytes.fromhex(sixth_result["parentResultSha256"]))
    for case in gas_sixth_moves:
        sixth_digest.update(bytes.fromhex(case["state"]["sha256"]))
        sixth_digest.update(json.dumps(dict(firstAction=case["firstAction"], secondAction=case["secondAction"],
            thirdAction=case["thirdAction"], fourthAction=case["fourthAction"], fifthAction=case["fifthAction"],
            action=case["action"], actionAx=case["actionAx"], trace=case["trace"]), separators=(",", ":")).encode())
    sixth_result["resultSha256"] = sixth_digest.hexdigest()
    sixth_path = EVIDENCE / "episode-2-level-six-gas-sixth-moves-oracle.json.gz"
    sixth_path.write_bytes(gzip.compress(json.dumps(sixth_result, separators=(",", ":")).encode(), mtime=0))
    seventh_result = dict(sourceSha256=sixth_result["sourceSha256"],
        parentFixtureSha256=hashlib.sha256(sixth_path.read_bytes()).hexdigest(),
        parentResultSha256=sixth_result["resultSha256"], cases=gas_seventh_moves,
        instructionSlices={name: slices[name] for name in ("playerAction", "levelDispatcher")},
        emulator="Original CASTLE2 player-action dispatcher in Unicorn, continuing each moving native sixth action from its exact captured result.",
        limitations=["These are seventh actions from the moving native sixth actions of the captured post-gas route; later actions and other level-six sources remain outside this fixture."])
    seventh_digest = hashlib.sha256()
    seventh_digest.update(bytes.fromhex(seventh_result["parentResultSha256"]))
    for case in gas_seventh_moves:
        seventh_digest.update(bytes.fromhex(case["state"]["sha256"]))
        seventh_digest.update(json.dumps(dict(firstAction=case["firstAction"], secondAction=case["secondAction"],
            thirdAction=case["thirdAction"], fourthAction=case["fourthAction"], fifthAction=case["fifthAction"],
            sixthAction=case["sixthAction"], action=case["action"], actionAx=case["actionAx"],
            trace=case["trace"]), separators=(",", ":")).encode())
    seventh_result["resultSha256"] = seventh_digest.hexdigest()
    seventh_path = EVIDENCE / "episode-2-level-six-gas-seventh-moves-oracle.json.gz"
    seventh_path.write_bytes(gzip.compress(json.dumps(seventh_result, separators=(",", ":")).encode(), mtime=0))
    eighth_result = dict(sourceSha256=seventh_result["sourceSha256"],
        parentFixtureSha256=hashlib.sha256(seventh_path.read_bytes()).hexdigest(),
        parentResultSha256=seventh_result["resultSha256"], cases=gas_eighth_moves,
        instructionSlices={name: slices[name] for name in ("playerAction", "levelDispatcher")},
        emulator="Original CASTLE2 player-action dispatcher in Unicorn, continuing each moving native seventh action from its exact captured result.",
        limitations=["These are eighth actions from moving native seventh actions of the captured post-gas route; later actions and other level-six sources remain outside this fixture."])
    eighth_digest = hashlib.sha256()
    eighth_digest.update(bytes.fromhex(eighth_result["parentResultSha256"]))
    for case in gas_eighth_moves:
        eighth_digest.update(bytes.fromhex(case["state"]["sha256"]))
        eighth_digest.update(json.dumps(dict(firstAction=case["firstAction"], secondAction=case["secondAction"],
            thirdAction=case["thirdAction"], fourthAction=case["fourthAction"], fifthAction=case["fifthAction"],
            sixthAction=case["sixthAction"], seventhAction=case["seventhAction"], action=case["action"],
            actionAx=case["actionAx"], trace=case["trace"]), separators=(",", ":")).encode())
    eighth_result["resultSha256"] = eighth_digest.hexdigest()
    eighth_path = EVIDENCE / "episode-2-level-six-gas-eighth-moves-oracle.json.gz"
    chunk_size = 1000
    chunk_count = (len(gas_eighth_moves) + chunk_size - 1) // chunk_size
    chunks = []
    for chunk_index in range(chunk_count):
        chunk_name = f"episode-2-level-six-gas-eighth-moves-part-{chunk_index + 1:02d}-of-{chunk_count:02d}.json.gz"
        chunk = {key: value for key, value in eighth_result.items() if key not in ("cases", "resultSha256")}
        chunk.update(chunkIndex=chunk_index + 1, chunkCount=chunk_count,
                     cases=gas_eighth_moves[chunk_index * chunk_size:(chunk_index + 1) * chunk_size])
        chunk_bytes = gzip.compress(json.dumps(chunk, separators=(",", ":")).encode(), mtime=0)
        chunk_path = EVIDENCE / chunk_name
        chunk_path.write_bytes(chunk_bytes)
        chunks.append(dict(name=chunk_name, sha256=hashlib.sha256(chunk_bytes).hexdigest(),
                           caseCount=len(chunk["cases"])))
    manifest = {key: value for key, value in eighth_result.items() if key not in ("cases",)}
    manifest.update(caseCount=len(gas_eighth_moves), chunkCount=chunk_count, chunks=chunks)
    eighth_path.write_bytes(gzip.compress(json.dumps(manifest, separators=(",", ":")).encode(), mtime=0))
    print(json.dumps(dict(level6Sha256=level6["sha256"], allocations=len(level6["allocations"]),
                          seed=hex(struct.unpack_from("<I", data, 0x4F60)[0]),
                          nextPointer=level6["nextPointer"],
                          rng=hex(struct.unpack_from("<I", data, 0x4FCA)[0]),
                          level6ReturnSha256=level6_return["state"]["sha256"],
                          level6ReturnTrace={"handlers": len(level6_return["trace"]["handlerCalls"]),
                                             "branches": len(level6_return["trace"]["branchCalls"]),
                                             "random": len(level6_return["trace"]["randomCalls"])},
                          resultSha256=result["resultSha256"], output=str(OUTPUT),
                          gasFollowupResultSha256=gas_followup_result["resultSha256"],
                          gasFollowupOutput=str(GAS_FOLLOWUP_OUTPUT),
                          gasThirdResultSha256=third_result["resultSha256"],
                          gasThirdOutput=str(third_path), gasFourthResultSha256=fourth_result["resultSha256"],
                          gasFourthOutput=str(fourth_path), gasFifthResultSha256=fifth_result["resultSha256"],
                          gasFifthOutput=str(fifth_path), gasSixthResultSha256=sixth_result["resultSha256"],
                          gasSixthOutput=str(sixth_path), gasSeventhResultSha256=seventh_result["resultSha256"],
                          gasSeventhOutput=str(seventh_path), gasEighthResultSha256=eighth_result["resultSha256"],
                          gasEighthOutput=str(eighth_path)), indent=2))
finally:
    TRANSITION.write_bytes(transition_before)
