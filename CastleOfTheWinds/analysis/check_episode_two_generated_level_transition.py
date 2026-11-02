"""Capture native C2 generated-level loading and down-stair action paths."""
import contextlib
import copy
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE, UC_HOOK_INTR
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_CX, UC_X86_REG_DS, UC_X86_REG_DX, UC_X86_REG_IP, UC_X86_REG_SI, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-generated-level-transition-oracle.json.gz"
TELEPORT_OUTPUT = EVIDENCE / "episode-2-generated-teleport-scroll-oracle.json.gz"
GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path in GENERATED:
        if path in saved:
            path.write_bytes(saved[path])
        else:
            path.unlink(missing_ok=True)

globals_ = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], globals_["segments"]
heap = globals_["heap"]
heap.clear()
globals_["next_handle"], globals_["next_pointer"] = 0x6000, 0xF000
globals_["status_calls"].clear()
globals_["user_calls"].clear()
cpu.mem_write(base, bytes(0x10000))
cpu.mem_write(base, native["initial_data"])
cpu.mem_write(base + 0x4DF2, bytes([45] * 4))
for register, value in ((UC_X86_REG_CS, segments[1]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xF800), (UC_X86_REG_SP, 0xF000)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[1]["address"] + 0x3168, segments[1]["address"] + 0x32F7, count=100000)
assert cpu.reg_read(UC_X86_REG_CS) == segments[1]["address"] >> 4
assert cpu.reg_read(UC_X86_REG_IP) == 0x32F7
native["invoke_world"](0x0000)
native["invoke_world"](0x07D4, (0, 0, 0))

dos_calls = []

def dos_interrupt(uc, interrupt, _):
    assert interrupt == 0x21, (f"unmodeled interrupt {interrupt:02x} at "
                               f"{uc.reg_read(UC_X86_REG_CS):04x}:{uc.reg_read(UC_X86_REG_IP):04x} "
                               f"AX={uc.reg_read(UC_X86_REG_AX):04x} CX={uc.reg_read(UC_X86_REG_CX):04x}")
    function = uc.reg_read(UC_X86_REG_AX) >> 8
    dos_calls.append(function)
    if function == 0x2A:
        uc.reg_write(UC_X86_REG_AX, 0x2A05)
        uc.reg_write(UC_X86_REG_CX, 2026)
        uc.reg_write(UC_X86_REG_DX, 0x0A17)
    elif function == 0x2C:
        uc.reg_write(UC_X86_REG_CX, 0x0A14)
        uc.reg_write(UC_X86_REG_DX, 0x1E28)
    else:
        raise AssertionError(f"Unrecovered DOS interrupt 21h function {function:02x}.")

cpu.hook_add(UC_HOOK_INTR, dos_interrupt)
data = bytearray(cpu.mem_read(base, 0x10000))
data[0x4FCE] = 1
cpu.mem_write(base, bytes(data))
# Leave the native stack at DS:0xe000 and use the free high data-segment arena for shimmed LocalAlloc blocks.
globals_["next_pointer"] = 0xD000
globals_["user_calls"].clear()
globals_["status_calls"].clear()
world_segment = segments[7]
world_selector = world_segment["address"] >> 4
stage_offsets = {0x1DA4: "beforeContainers", 0x1EDC: "floorItems", 0x1F24: "beforeTraps",
                 0x103A: "afterTraps"}
stage_captures = {level: {} for level in (3, 4, 5, 6)}
stair_action_captures = []
stair_return_captures = []
generated_level_inputs = []
generated_level_outputs = []
generated_level_scene_stages = []
generated_loader_events = []
transition_handler_calls = []
transition_branch_calls = []
transition_random_calls = []
transition_trace_enabled = [False]
transition_species = [None]
container_calls = {level: [] for level in (3, 4, 5)}
pending_container_calls = {}
active_container_calls = []
next_container_call_id = [0]
item_property_calls = {level: [] for level in (3, 4, 5)}
pending_item_property_calls = {}
container_stage_level = [0]
factory_segment = next(segment for segment in segments
                       if segment["original"][0x07C0:0x07C5] == bytes.fromhex("1e58904555"))
item_segment = segments[16]
item_selections = []
pending_item_selections = {}
active_item_selections = []
special_room_stages = {level: [] for level in (3, 4, 5)}
special_room_dispatcher_stages = {level: {} for level in (3, 4, 5)}
pending_special_rooms = {}
special_room_placement_calls = {level: [] for level in (3, 4, 5)}
special_room_creature_calls = {level: [] for level in (3, 4, 5)}
pending_special_room_placements = {}
pending_special_room_creatures = {}

def trace_special_room_stage(uc, address, _, __):
    cs = uc.reg_read(UC_X86_REG_CS)
    ip = uc.reg_read(UC_X86_REG_IP)
    if cs == segments[7]["address"] >> 4:
        completed = pending_special_room_placements.pop((cs, ip), None)
        if completed is not None:
            data = bytes(uc.mem_read(base, 0x10000))
            completed.update(result=uc.reg_read(UC_X86_REG_AX),
                             x=struct.unpack_from("<H", uc.mem_read(base + completed["xPointer"], 2))[0],
                             y=struct.unpack_from("<H", uc.mem_read(base + completed["yPointer"], 2))[0],
                             randomAfter=struct.unpack_from("<I", data, 0x4FCA)[0])
            completed.pop("xPointer")
            completed.pop("yPointer")
        completed = pending_special_room_creatures.pop((cs, ip), None)
        if completed is not None:
            handle = uc.reg_read(UC_X86_REG_AX)
            completed["result"] = handle
            if handle in heap:
                pointer, length = heap[handle]
                completed["record"] = bytes(uc.mem_read(base + pointer, length)).hex()
            completed["randomAfter"] = struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]

    offset = address - segments[7]["address"]
    if cs == segments[8]["address"] >> 4 and address - segments[8]["address"] == 0x0A50:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, mode, x_pointer, y_pointer, rectangle_pointer = struct.unpack(
            "<6H", uc.mem_read(base + sp, 12))
        level = struct.unpack_from("<H", uc.mem_read(base + 0x0096, 2))[0]
        if level in special_room_placement_calls and return_ip in (0x2876, 0x28DE):
            rectangle = struct.unpack("<4H", uc.mem_read(base + rectangle_pointer, 8))
            data = bytes(uc.mem_read(base, 0x10000))
            left, top, right, bottom = rectangle
            indices = sorted({data[0x0cf2 + (y * 64 + x) * 3 + 2]
                              for y in range(top, bottom) for x in range(left, right)} - {0})
            objects = []
            for index in indices:
                handle = struct.unpack_from("<H", data, 0x4a66 + index * 2)[0]
                assert handle in heap, (level, index, handle)
                pointer, length = heap[handle]
                objects.append(dict(index=index, record=bytes(uc.mem_read(base + pointer, length)).hex()))
            call = dict(mode=mode, rectangle=list(rectangle), xPointer=x_pointer,
                        yPointer=y_pointer,
                        map=data[0x0cf2:0x3cf2].hex(), objects=objects,
                        randomBefore=struct.unpack_from("<I", data, 0x4FCA)[0])
            special_room_placement_calls[level].append(call)
            pending_special_room_placements[(return_cs, return_ip)] = call
        return
    if cs == segments[16]["address"] >> 4 and address - segments[16]["address"] == 0x1D06:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, mode, species, group, x, y = struct.unpack(
            "<7H", uc.mem_read(base + sp, 14))
        level = struct.unpack_from("<H", uc.mem_read(base + 0x0096, 2))[0]
        if level in special_room_creature_calls and return_ip in (0x2708, 0x27E1, 0x2895, 0x28FD):
            call = dict(mode=mode, species=species, group=group, y=y, x=x,
                        randomBefore=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0])
            special_room_creature_calls[level].append(call)
            pending_special_room_creatures[(return_cs, return_ip)] = call
        return
    if offset in (0x0DE5, 0x0DE8):
        data = bytes(uc.mem_read(base, 0x10000))
        level = struct.unpack_from("<H", data, 0x0096)[0]
        if level in special_room_dispatcher_stages and (offset == 0x0DE5 or
                "before" in special_room_dispatcher_stages[level]):
            name = "before" if offset == 0x0DE5 else "after"
            special_room_dispatcher_stages[level][name] = dict(
                data=data.hex(), allocations=[dict(handle=handle, length=length,
                    hex=bytes(uc.mem_read(base + pointer, length)).hex())
                    for handle, (pointer, length) in sorted(heap.items())],
                nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])
        return
    if offset == 0x21C4:
        sp = uc.reg_read(UC_X86_REG_SP)
        call_words = struct.unpack("<8H", uc.mem_read(base + sp, 16))
        return_ip = call_words[0]
        data = bytes(uc.mem_read(base, 0x10000))
        level = struct.unpack_from("<H", data, 0x0096)[0]
        if return_ip != 0x252D and not (level == 8 and return_ip in (0x0E3B, 0x0E68)) and level != 11:
            return
        if level in special_room_stages:
            stage = dict(before=dict(data=data.hex(), allocations=[dict(handle=handle, length=length,
                    hex=bytes(uc.mem_read(base + pointer, length)).hex())
                    for handle, (pointer, length) in sorted(heap.items())],
                    nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"]),
                returnIp=return_ip)
            if level == 8:
                stage["arguments"] = list(call_words[2:])
            special_room_stages[level].append(stage)
            pending_special_rooms.setdefault(return_ip, []).append(special_room_stages[level][-1])
    elif offset in (0x252D, 0x0E3B, 0x0E68):
        calls = pending_special_rooms.get(offset)
        if calls:
            call = calls.pop()
            if not calls:
                del pending_special_rooms[offset]
            data = bytes(uc.mem_read(base, 0x10000))
            call["after"] = dict(data=data.hex(), allocations=[dict(handle=handle, length=length,
                hex=bytes(uc.mem_read(base + pointer, length)).hex())
                for handle, (pointer, length) in sorted(heap.items())],
                nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])
            call.pop("returnIp")

special_room_hook = cpu.hook_add(UC_HOOK_CODE, trace_special_room_stage)

def trace_item_selection(uc, address, _, __):
    offset = address - item_segment["address"]
    if offset == 0x1880:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, kind, subtype, depth = struct.unpack("<5H", uc.mem_read(base + sp, 10))
        current = bytes(uc.mem_read(base, 0x10000))
        selection = dict(level=struct.unpack_from("<H", current, 0x0096)[0], kind=kind,
                         subtype=subtype, depth=depth,
                         randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0], templates=[])
        pending_item_selections.setdefault(return_ip, []).append(selection)
        active_item_selections.append(selection)
    elif offset == 0 and active_item_selections:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, template = struct.unpack("<3H", uc.mem_read(base + sp, 6))
        current = bytes(uc.mem_read(base, 0x10000))
        active_item_selections[-1]["templates"].append(
            dict(index=template, randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0]))
    else:
        calls = pending_item_selections.get(offset)
        if calls:
            selection = calls.pop()
            if not calls:
                del pending_item_selections[offset]
            current = bytes(uc.mem_read(base, 0x10000))
            handle = uc.reg_read(UC_X86_REG_AX)
            record = None
            if handle in heap:
                pointer, length = heap[handle]
                record = bytes(uc.mem_read(base + pointer, length)).hex()
            selection.update(result=handle, record=record,
                             randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0])
            item_selections.append(selection)
            if active_item_selections and active_item_selections[-1] is selection:
                active_item_selections.pop()

def trace_container_factory(uc, address, _, __):
    current_cs = uc.reg_read(UC_X86_REG_CS)
    current_ip = uc.reg_read(UC_X86_REG_IP)
    return_key = (current_cs, current_ip)
    calls = pending_container_calls.get(return_key)
    if calls:
        call = calls.pop()
        if not calls:
            del pending_container_calls[return_key]
        current = bytes(uc.mem_read(base, 0x10000))
        handle = uc.reg_read(UC_X86_REG_AX)
        record = None
        if handle in heap:
            pointer, length = heap[handle]
            record = bytes(uc.mem_read(base + pointer, length)).hex()
        call.update(result=handle, record=record,
                    randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0])
        call["newAllocations"] = [dict(handle=key, length=length,
            hex=bytes(uc.mem_read(base + pointer, length)).hex())
            for key, (pointer, length) in sorted(heap.items()) if key not in call["handlesBefore"]]
        call.pop("handlesBefore")
        assert active_container_calls and active_container_calls[-1] is call
        active_container_calls.pop()
        container_calls[call["level"]].append(call)

    if address != factory_segment["address"] + 0x07C0 or container_stage_level[0] == 0:
        if address == factory_segment["address"] + 0x082D and active_container_calls:
            active_container_calls[-1]["selectedKind"] = uc.reg_read(UC_X86_REG_SI)
            active_container_calls[-1]["selectionRandom"] = struct.unpack_from(
                "<I", uc.mem_read(base + 0x4FCA, 4))[0]
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    return_ip, return_cs, param1, param2, param3, param4 = struct.unpack(
        "<6H", uc.mem_read(base + sp, 12))
    current = bytes(uc.mem_read(base, 0x10000))
    call_id = next_container_call_id[0]
    next_container_call_id[0] += 1
    call = dict(level=container_stage_level[0], arguments=[param1, param2, param3, param4],
                callId=call_id, parentId=active_container_calls[-1]["callId"] if active_container_calls else None,
                caller=[uc.reg_read(UC_X86_REG_CS), struct.unpack_from("<H", uc.mem_read(base + sp, 2))[0]],
                returnAddress=[return_cs, return_ip], randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0],
                handlesBefore=set(heap))
    pending_container_calls.setdefault((return_cs, return_ip), []).append(call)
    active_container_calls.append(call)

def trace_item_property_append(uc, address, _, __):
    current_cs = uc.reg_read(UC_X86_REG_CS)
    current_ip = uc.reg_read(UC_X86_REG_IP)
    calls = pending_item_property_calls.get((current_cs, current_ip))
    if calls:
        call = calls.pop()
        if not calls:
            del pending_item_property_calls[(current_cs, current_ip)]
        current = bytes(uc.mem_read(base, 0x10000))
        handle = call["handle"]
        record = None
        if handle in heap:
            pointer, length = heap[handle]
            record = bytes(uc.mem_read(base + pointer, length)).hex()
        call.update(result=uc.reg_read(UC_X86_REG_AX), recordAfter=record,
                    randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0])
        item_property_calls[call["level"]].append(call)

    if address != factory_segment["address"] + 0x0B7A or container_stage_level[0] == 0:
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    words = struct.unpack("<9H", uc.mem_read(base + sp, 18))
    return_ip, return_cs, param1, param2, param3, param4, param5, param6, handle = words
    current = bytes(uc.mem_read(base, 0x10000))
    record_before = None
    if handle in heap:
        pointer, length = heap[handle]
        record_before = bytes(uc.mem_read(base + pointer, length)).hex()
    call = dict(level=container_stage_level[0], handle=handle,
                arguments=[param1, param2, param3, param4, param5, param6],
                returnAddress=[return_cs, return_ip], recordBefore=record_before,
                randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0])
    pending_item_property_calls.setdefault((return_cs, return_ip), []).append(call)

def capture_stage(uc, address, _, __):
    offset = address - segments[7]["address"]
    name = stage_offsets.get(offset)
    current_level = struct.unpack_from("<H", uc.mem_read(base + 0x0096, 2))[0]
    if offset == 0x1DA4 and current_level in stage_captures:
        container_stage_level[0] = current_level
    elif offset == 0x1EDC:
        container_stage_level[0] = 0
    if name is None:
        return
    data = bytes(uc.mem_read(base, 0x10000))
    level = struct.unpack_from("<H", data, 0x0096)[0]
    if level not in stage_captures or name in stage_captures[level]:
        return
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    stage_captures[level][name] = dict(data=data.hex(), allocations=allocations,
                                       nextHandle=globals_["next_handle"],
                                       nextPointer=globals_["next_pointer"],
                                       heapPointers=[dict(handle=handle, pointer=pointer)
                                                     for handle, (pointer, _) in sorted(heap.items())])

stage_hook = cpu.hook_add(UC_HOOK_CODE, capture_stage)
item_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_selection)
container_hook = cpu.hook_add(UC_HOOK_CODE, trace_container_factory)
property_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_property_append)
native["invoke_world"](0x07D4, (0, 0, 3))

creature_segment = segments[15]
random_segment = segments[8]
transition_handlers = {0x0ED4: "dispatch", 0x1142: "default", 0x15B0: "common",
                       0x2206: "type19", 0x3074: "type83"}
transition_branches = {offset: f"{offset:04x}" for offset in (0x3672, 0x3724, 0x3750, 0x3794, 0x3986,
    0x3ABE, 0x3CDA, 0x4022, 0x4198, 0x4204, 0x4C26, 0x5078)}

def capture_transition_handler(uc, address, _size, _user):
    if not transition_trace_enabled[0]: return
    name = transition_handlers.get(address - creature_segment["address"])
    if name is None: return
    sp = uc.reg_read(UC_X86_REG_SP)
    words = struct.unpack("<7H", uc.mem_read(base + sp, 14))
    record_argument = words[6]
    if record_argument in (0, 0xFFFF):
        if name == "dispatch": transition_species[0] = None
        transition_handler_calls.append(dict(handler=name, mode=words[5], recordPointer=record_argument, species=None))
        return
    if record_argument in heap:
        pointer, length = heap[record_argument]
    elif record_argument + 32 <= 0x10000:
        pointer, length = record_argument, 32
    else:
        raise KeyError(f"{name} entity argument {record_argument:04x} is outside DS record storage")
    record = bytes(uc.mem_read(base + pointer, length))
    if name == "dispatch": transition_species[0] = record[1]
    call = (dict(handler=name, mode=words[5], handle=record_argument, species=record[1])
            if record_argument in heap else
            dict(handler=name, mode=words[5], recordPointer=record_argument, species=record[1]))
    transition_handler_calls.append(call)

def capture_transition_branch(_uc, address, _size, _user):
    if not transition_trace_enabled[0]: return
    name = transition_branches.get(address - creature_segment["address"])
    if name is not None: transition_branch_calls.append(dict(routine=name, species=transition_species[0]))

def capture_transition_random(uc, _address, _size, _user):
    if not transition_trace_enabled[0]: return
    sp = uc.reg_read(UC_X86_REG_SP)
    bound = struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0]
    state = struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]
    transition_random_calls.append(dict(species=transition_species[0], bound=bound, state=state))

transition_hooks = [cpu.hook_add(UC_HOOK_CODE, capture_transition_handler,
    begin=creature_segment["address"] + offset, end=creature_segment["address"] + offset)
    for offset in transition_handlers]
transition_hooks += [cpu.hook_add(UC_HOOK_CODE, capture_transition_branch,
    begin=creature_segment["address"] + offset, end=creature_segment["address"] + offset)
    for offset in transition_branches]
transition_hooks.append(cpu.hook_add(UC_HOOK_CODE, capture_transition_random,
    begin=random_segment["address"] + 0x031A, end=random_segment["address"] + 0x031A))

def capture_generated_level_input(uc, address, _size, _user):
    offset = address - world_segment["address"]
    if offset not in (0x07D4, 0x09D0, 0x093D, 0x094B, 0x0A10, 0x0C6C):
        return
    data = bytes(uc.mem_read(base, 0x10000))
    level = struct.unpack_from("<H", data, 0x0096)[0]
    generated_loader_events.append(dict(offset=offset, level=level,
        dataSha256=hashlib.sha256(data).hexdigest(), nextHandle=globals_["next_handle"],
        nextPointer=globals_["next_pointer"],
        returnAddress=uc.reg_read(UC_X86_REG_IP)))
    if offset in (0x093D, 0x094B) and level in (4, 5):
        allocations = [dict(handle=handle, length=length,
                            hex=bytes(uc.mem_read(base + pointer, length)).hex())
                       for handle, (pointer, length) in sorted(heap.items())]
        generated_level_scene_stages.append(dict(stage="afterScene" if offset == 0x093D else "afterScheduler",
            level=level, dataSegment=data.hex(), allocations=allocations,
            nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"]))
    if offset != 0x0C6C:
        if offset == 0x0A10 and level in (4, 5):
            allocations = [dict(handle=handle, length=length,
                                hex=bytes(uc.mem_read(base + pointer, length)).hex())
                           for handle, (pointer, length) in sorted(heap.items())]
            generated_level_outputs.append(dict(level=level, dataSegment=data.hex(), allocations=allocations,
                nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"]))
        return
    if level not in (4, 5):
        return
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    blocks = [dict(handle=handle, **block,
                   hex=bytes(uc.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
              for handle, block in sorted(globals_["global_blocks"].items())]
    generated_level_inputs.append(dict(level=level, dataSegment=data.hex(), allocations=allocations,
        nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
        globalAllocations=blocks, nextGlobalHandle=globals_["next_global_handle"][0],
        nextGlobalOffset=globals_["next_global_offset"][0],
        nextGlobalSegment=globals_["next_global_segment"][0]))

generated_level_input_hook = cpu.hook_add(UC_HOOK_CODE, capture_generated_level_input,
    begin=world_segment["address"] + 0x07D4, end=world_segment["address"] + 0x0C6C)

def start_transition_trace():
    transition_handler_calls.clear(); transition_branch_calls.clear(); transition_random_calls.clear()
    transition_species[0] = None
    transition_trace_enabled[0] = True

def stop_transition_trace():
    transition_trace_enabled[0] = False
    return dict(handlerCalls=transition_handler_calls.copy(), branchCalls=transition_branch_calls.copy(),
                randomCalls=transition_random_calls.copy())

def capture():
    current = bytes(cpu.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    digest = hashlib.sha256()
    digest.update(current)
    for item in allocations:
        digest.update(struct.pack("<HH", item["handle"], item["length"]))
        digest.update(bytes.fromhex(item["hex"]))
    global_allocations = [dict(handle=handle, **block,
                               hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
                         for handle, block in sorted(globals_["global_blocks"].items())]
    return dict(dataSegment=current.hex(), allocations=allocations,
                nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
                globalAllocations=global_allocations,
                nextGlobalHandle=globals_["next_global_handle"][0],
                nextGlobalOffset=globals_["next_global_offset"][0],
                nextGlobalSegment=globals_["next_global_segment"][0],
                userCalls=globals_["user_calls"].copy(), statusCalls=globals_["status_calls"].copy(),
                sha256=digest.hexdigest())

def capture_generated_teleport_scroll(level_state):
    saved_data = bytes(cpu.mem_read(base, 0x10000))
    saved_heap = heap.copy()
    saved_records = {handle: bytes(cpu.mem_read(base + pointer, length))
                     for handle, (pointer, length) in saved_heap.items()}
    saved_globals = copy.deepcopy(globals_["global_blocks"])
    saved_global_bytes = {handle: bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"]))
                          for handle, block in saved_globals.items()}
    saved_allocator = (globals_["next_handle"], globals_["next_pointer"],
                       globals_["next_global_handle"][0], globals_["next_global_offset"][0],
                       globals_["next_global_segment"][0])
    saved_calls = globals_["user_calls"].copy(), globals_["status_calls"].copy()
    saved_cursor = globals_["cursor_position"].copy()
    try:
        item_fixture = json.loads(gzip.decompress(
            (EVIDENCE / "episode-2-item-use-oracle.json.gz").read_bytes()))
        item_trace = next(trace for trace in item_fixture["traces"]
                          if trace["name"] == "generated-teleport-scroll")
        item_record = bytes.fromhex(item_trace["setup"]["itemRecord"])
        data = bytearray(saved_data)
        data[0x4FCE] = 0
        cpu.mem_write(base, bytes(data))
        player_handle = struct.unpack_from("<H", data, 0x4EF0)[0]
        player_pointer, player_length = heap[player_handle]
        player = bytearray(cpu.mem_read(base + player_pointer, player_length))
        bag = struct.unpack_from("<H", player, 108)[0]
        bag_pointer, bag_length = heap[bag]
        bag_record = bytearray(cpu.mem_read(base + bag_pointer, bag_length))
        count, capacity = struct.unpack_from("<HH", bag_record, 36)
        assert count < capacity, (count, capacity)
        item_handle = globals_["next_handle"]
        item_pointer = (globals_["next_pointer"] + 1) & ~1
        heap[item_handle] = (item_pointer, len(item_record))
        cpu.mem_write(base + item_pointer, item_record)
        cpu.mem_write(base + item_handle, struct.pack("<H", item_pointer))
        globals_["next_handle"] = item_handle + 2
        globals_["next_pointer"] = item_pointer + ((len(item_record) + 15) & ~15)
        struct.pack_into("<HH", bag_record, 36, count + 1, capacity)
        struct.pack_into("<H", bag_record, 43 + count * 2, item_handle)
        cpu.mem_write(base + bag_pointer, bytes(bag_record))
        struct.pack_into("<H", player, 0x3F, bag)
        cpu.mem_write(base + player_pointer, bytes(player))
        before = dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
                      allocations=[dict(handle=handle, length=length,
                                        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                                   for handle, (pointer, length) in sorted(heap.items())],
                      nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])
        globals_["user_calls"].clear()
        globals_["status_calls"].clear()
        stack_pointer = 0xC000
        cpu.mem_write(base + stack_pointer, struct.pack("<HHH", 0xFFF0, 0xD000, 15))
        for register, value in ((UC_X86_REG_CS, segments[10]["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_SP, stack_pointer)):
            cpu.reg_write(register, value)
        cpu.emu_start(segments[10]["address"] + 0x1538, 0xDFFF0, count=2_000_000)
        assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
        after = dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
                     allocations=[dict(handle=handle, length=length,
                                       hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                                  for handle, (pointer, length) in sorted(heap.items())],
                     nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])
        use_return = cpu.reg_read(UC_X86_REG_AX)
        use_status_calls = globals_["status_calls"].copy()
        use_user_calls = globals_["user_calls"].copy()
        target_data = bytearray(cpu.mem_read(base, 0x10000))
        viewport_width, viewport_height = struct.unpack_from("<HH", target_data, 0x0388)
        for offset, value in ((0x3D92, 0), (0x4CEE, 0), (0x4EE4, viewport_width),
                              (0x3D06, viewport_height), (0x4A64, viewport_width),
                              (0x4E6E, viewport_height)):
            struct.pack_into("<H", target_data, offset, value)
        struct.pack_into("<HH", target_data, 0x4232, viewport_width * 32, viewport_height * 32)
        cpu.mem_write(base, bytes(target_data))
        globals_["cursor_position"][:] = [16, 16]
        globals_["user_calls"].clear()
        globals_["status_calls"].clear()
        target_before = dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
                             allocations=[dict(handle=handle, length=length,
                                               hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                                          for handle, (pointer, length) in sorted(heap.items())],
                             nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])
        target_stack_pointer = 0xC000
        cpu.mem_write(base + target_stack_pointer, struct.pack("<HH", 0xFFF0, 0xD000))
        for register, value in ((UC_X86_REG_CS, segments[18]["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_SP, target_stack_pointer)):
            cpu.reg_write(register, value)
        start_transition_trace()
        try:
            cpu.emu_start(segments[18]["address"] + 0x0332, 0xDFFF0, count=10_000_000)
        finally:
            actor_trace = stop_transition_trace()
        assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
        target_after = dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
                            allocations=[dict(handle=handle, length=length,
                                              hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                                         for handle, (pointer, length) in sorted(heap.items())],
                            nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])
        target = dict(setup=dict(cursorPosition=[16, 16], viewport=[0, 0, viewport_width, viewport_height],
                                 stackOffset=target_stack_pointer,
                                 targetSlice=dict(segmentIndex=18, offset=0x0332, length=283,
                                                  sha256=hashlib.sha256(segments[18]["original"][0x0332:0x0332 + 283]).hexdigest()),
                                 cursorConversionSlice=dict(segmentIndex=8, offset=0x0066, length=130,
                                                            sha256=hashlib.sha256(segments[8]["original"][0x0066:0x0066 + 130]).hexdigest()),
                                 clairvoyanceSlice=dict(segmentIndex=18, offset=0x0E20, length=111,
                                                        sha256=hashlib.sha256(segments[18]["original"][0x0E20:0x0E20 + 111]).hexdigest()),
                                 targetEffectSlice=dict(segmentIndex=18, offset=0x2F12, length=233,
                                                        sha256=hashlib.sha256(segments[18]["original"][0x2F12:0x2F12 + 233]).hexdigest())),
                      before=target_before, after=target_after, nativeReturn=cpu.reg_read(UC_X86_REG_AX),
                      statusCalls=globals_["status_calls"].copy(), userCalls=globals_["user_calls"].copy(),
                      actorTrace=actor_trace)
        target["resultSha256"] = hashlib.sha256(json.dumps(
            target, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
        use_slice = dict(segmentIndex=10, offset=0x1538, length=590,
                         sha256=hashlib.sha256(segments[10]["original"][0x1538:0x1538 + 590]).hexdigest())
        level = struct.unpack_from("<H", bytes.fromhex(level_state["dataSegment"]), 0x0096)[0]
        trace = dict(name=f"generated-level{level}-teleport-scroll-pending",
                     setup=dict(level=level, sourceSha256=level_state["sha256"], itemHandle=item_handle,
                                factoryRecord=item_record.hex(),
                                factorySlice=item_trace["setup"]["factorySlice"], useSlot=15,
                                activeContainerOffset=0x3F, stackOffset=stack_pointer, useSlice=use_slice),
                     before=before, after=after, nativeReturn=use_return,
                     statusCalls=use_status_calls, userCalls=use_user_calls,
                     target=target)
        trace["resultSha256"] = hashlib.sha256(json.dumps(
            trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
        return trace
    finally:
        cpu.mem_write(base, saved_data)
        heap.clear()
        heap.update(saved_heap)
        for handle, raw in saved_records.items():
            cpu.mem_write(base + heap[handle][0], raw)
        globals_["global_blocks"].clear()
        globals_["global_blocks"].update(saved_globals)
        for handle, raw in saved_global_bytes.items():
            block = saved_globals[handle]
            cpu.mem_write(block["segment"] * 16 + block["offset"], raw)
        (globals_["next_handle"], globals_["next_pointer"], globals_["next_global_handle"][0],
         globals_["next_global_offset"][0], globals_["next_global_segment"][0]) = saved_allocator
        globals_["user_calls"][:] = saved_calls[0]
        globals_["status_calls"][:] = saved_calls[1]
        globals_["cursor_position"][:] = saved_cursor

def invoke_player_action(action: int):
    cpu.mem_write(base + 0xFF00, struct.pack("<HHH", 0x2F00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, segments[5]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xFE00), (UC_X86_REG_SP, 0xFF00)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[5]["address"], 0, count=30_000_000)
    assert cpu.reg_read(UC_X86_REG_CS) == world_selector
    assert cpu.reg_read(UC_X86_REG_IP) == 0x2F00
    assert cpu.reg_read(UC_X86_REG_SP) == 0xFF06

level3 = capture()
teleport_traces = [capture_generated_teleport_scroll(level3)]
world_selector = segments[7]["address"] >> 4
stack = 0xFF00

def enter_next_generated_level(level: int, expected_dimensions: int):
    global stage_hook, special_room_hook, item_hook, container_hook, property_hook
    data = bytearray(cpu.mem_read(base, 0x10000))
    current_level = struct.unpack_from("<H", data, 0x0096)[0]
    connection = 2
    descriptor = 0x3D96 + current_level * 36
    stair_y, stair_x, destination_level, destination_entry = struct.unpack_from(
        "<4B", data, descriptor + 12 + connection * 4)
    stair_tile = data[0x0CF2 + (stair_y * 64 + stair_x) * 3]
    assert (stair_tile, destination_level, destination_entry) == (19, level, 0)
    assert data[0x0388] == data[0x038A] == expected_dimensions - 8

    # Native movement has placed the player on the stair before 1028:0000 dispatches 1038:0bf6.
    data[0x4E22], data[0x4E23] = stair_y, stair_x
    cpu.mem_write(base, bytes(data))
    globals_["user_calls"].clear()
    globals_["status_calls"].clear()
    before_action_data = bytes(cpu.mem_read(base, 0x10000))
    before_action_heap = heap.copy()
    before_action_records = {handle: bytes(cpu.mem_read(base + pointer, length))
                             for handle, (pointer, length) in before_action_heap.items()}
    before_next_handle, before_next_pointer = globals_["next_handle"], globals_["next_pointer"]
    before_global_blocks = copy.deepcopy(globals_["global_blocks"])
    before_next_global_handle = globals_["next_global_handle"][0]
    before_next_global_offset = globals_["next_global_offset"][0]
    before_next_global_segment = globals_["next_global_segment"][0]
    before_action_state = capture()
    for token in (stage_hook, special_room_hook, item_hook, container_hook, property_hook):
        cpu.hook_del(token)
    if level == 6:
        stage_hook = cpu.hook_add(UC_HOOK_CODE, capture_stage)
        special_room_hook = cpu.hook_add(UC_HOOK_CODE, trace_special_room_stage)
        item_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_selection)
        container_hook = cpu.hook_add(UC_HOOK_CODE, trace_container_factory)
        property_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_property_append)
    start_transition_trace()
    try:
        invoke_player_action(10)
    finally:
        action_trace = stop_transition_trace()
    action_state = capture()
    stair_action_captures.append(dict(action=10, sourceLevel=current_level,
                                      destinationLevel=level, source=before_action_state,
                                      trace=action_trace, state=action_state))
    cpu.mem_write(base, before_action_data)
    heap.clear()
    heap.update(before_action_heap)
    for handle, raw in before_action_records.items():
        cpu.mem_write(base + heap[handle][0], raw)
    globals_["next_handle"], globals_["next_pointer"] = before_next_handle, before_next_pointer
    globals_["global_blocks"].clear()
    globals_["global_blocks"].update(before_global_blocks)
    globals_["next_global_handle"][0] = before_next_global_handle
    globals_["next_global_offset"][0] = before_next_global_offset
    globals_["next_global_segment"][0] = before_next_global_segment
    if level != 6:
        stage_hook = cpu.hook_add(UC_HOOK_CODE, capture_stage)
        special_room_hook = cpu.hook_add(UC_HOOK_CODE, trace_special_room_stage)
        item_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_selection)
        container_hook = cpu.hook_add(UC_HOOK_CODE, trace_container_factory)
        property_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_property_append)
    cpu.mem_write(base + stack, struct.pack("<HHHH", 0x2F00, world_selector,
                                            destination_entry, destination_level))
    for register, value in ((UC_X86_REG_CS, world_selector), (UC_X86_REG_DS, 0xD000),
                            (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xFE00),
                            (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    minimum_sp = [stack]

    def track_stack(uc, address, size, _):
        minimum_sp[0] = min(minimum_sp[0], uc.reg_read(UC_X86_REG_SP))

    stack_hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
    try:
        cpu.emu_start(segments[7]["address"] + 0x0BF6, 0, count=30_000_000)
    finally:
        cpu.hook_del(stack_hook)
    assert cpu.reg_read(UC_X86_REG_CS) == world_selector
    assert cpu.reg_read(UC_X86_REG_IP) == 0x2F00
    result = capture()
    final = bytes.fromhex(result["dataSegment"])
    assert struct.unpack_from("<H", final, 0x0096)[0] == level
    assert (final[0x0388], final[0x038A]) == (expected_dimensions, expected_dimensions)
    assert globals_["next_pointer"] < minimum_sp[0] - 0x100
    if level in (4, 5):
        before_return_data = bytes(cpu.mem_read(base, 0x10000))
        before_return_heap = heap.copy()
        before_return_records = {handle: bytes(cpu.mem_read(base + pointer, length))
                                 for handle, (pointer, length) in before_return_heap.items()}
        before_return_next = globals_["next_handle"], globals_["next_pointer"]
        before_return_blocks = copy.deepcopy(globals_["global_blocks"])
        before_return_global_contents = {handle: bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"]))
                                         for handle, block in before_return_blocks.items()}
        before_return_global_cursors = (globals_["next_global_handle"][0], globals_["next_global_offset"][0],
                                        globals_["next_global_segment"][0])
        stair_y, stair_x = struct.unpack_from("<2B", final, 0x3da2 + level * 36)
        return_input = bytearray(before_return_data)
        return_input[0x4e22], return_input[0x4e23] = stair_y, stair_x
        cpu.mem_write(base, bytes(return_input))
        before_return_state = capture()
        for token in (stage_hook, special_room_hook, item_hook, container_hook, property_hook):
            cpu.hook_del(token)
        start_transition_trace()
        try:
            invoke_player_action(9)
        finally:
            return_trace = stop_transition_trace()
        return_state = capture()
        stair_return_captures.append(dict(action=9, sourceLevel=level,
                                          destinationLevel=level - 1, source=before_return_state,
                                          trace=return_trace, state=return_state))
        cpu.mem_write(base, before_return_data)
        heap.clear()
        heap.update(before_return_heap)
        for handle, raw in before_return_records.items():
            cpu.mem_write(base + heap[handle][0], raw)
        globals_["next_handle"], globals_["next_pointer"] = before_return_next
        globals_["global_blocks"].clear()
        globals_["global_blocks"].update(before_return_blocks)
        for handle, raw in before_return_global_contents.items():
            block = before_return_blocks[handle]
            cpu.mem_write(block["segment"] * 16 + block["offset"], raw)
        (globals_["next_global_handle"][0], globals_["next_global_offset"][0],
         globals_["next_global_segment"][0]) = before_return_global_cursors
        stage_hook = cpu.hook_add(UC_HOOK_CODE, capture_stage)
        special_room_hook = cpu.hook_add(UC_HOOK_CODE, trace_special_room_stage)
        item_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_selection)
        container_hook = cpu.hook_add(UC_HOOK_CODE, trace_container_factory)
        property_hook = cpu.hook_add(UC_HOOK_CODE, trace_item_property_append)
    return result, dict(connection=connection, position=[stair_x, stair_y],
                        destinationEntry=destination_entry, destinationLevel=destination_level,
                        minimumStackPointer=minimum_sp[0])


level3["stages"] = stage_captures[3]
level4, transition3 = enter_next_generated_level(4, 56)
level4["stages"] = stage_captures[4]
teleport_traces.append(capture_generated_teleport_scroll(level4))
level5, transition4 = enter_next_generated_level(5, 64)
level5["stages"] = stage_captures[5]
teleport_traces.append(capture_generated_teleport_scroll(level5))

teleport_fixture = dict(teleport_traces[0], additionalLevels=teleport_traces[1:])
teleport_fixture.pop("resultSha256")
teleport_fixture["resultSha256"] = hashlib.sha256(json.dumps(
    teleport_fixture, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
TELEPORT_OUTPUT.write_bytes(gzip.compress(
    json.dumps(teleport_fixture, separators=(",", ":")).encode(), mtime=0))
generated_teleport_use_result_sha256 = teleport_fixture["resultSha256"]

# Replay the native container stage from its captured entry with ordinary seeded RNG states.
saved_runtime = dict(data=bytes(cpu.mem_read(base, 0x10000)), heap=heap.copy(),
                     nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
                     containerCalls=copy.deepcopy(container_calls),
                     itemSelections=copy.deepcopy(item_selections),
                     itemPropertyCalls=copy.deepcopy(item_property_calls),
                     userCalls=globals_["user_calls"].copy(), statusCalls=globals_["status_calls"].copy())
container_variant = None
container_stage = stage_captures[3]["beforeContainers"]
for seed in range(1, 257):
    variant_data = bytearray.fromhex(container_stage["data"])
    variant_data[0x4FCA:0x4FCE] = struct.pack("<I", seed)
    cpu.mem_write(base, bytes(variant_data))
    heap.clear()
    pointers = {entry["handle"]: entry["pointer"] for entry in container_stage["heapPointers"]}
    for allocation in container_stage["allocations"]:
        handle = allocation["handle"]
        pointer = pointers[handle]
        raw = bytes.fromhex(allocation["hex"])
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)
    globals_["next_handle"] = container_stage["nextHandle"]
    globals_["next_pointer"] = container_stage["nextPointer"]
    container_calls[3].clear()
    item_selections.clear()
    item_property_calls[3].clear()
    container_stage_level[0] = 3
    native["invoke_world"](0x1DA4)
    container_stage_level[0] = 0
    if any(call.get("selectedKind") == 15 for call in container_calls[3]):
        after_data = bytes(cpu.mem_read(base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
        container_variant = dict(seed=seed,
            before=dict(data=bytes(variant_data).hex(), allocations=container_stage["allocations"],
                        nextHandle=container_stage["nextHandle"], nextPointer=container_stage["nextPointer"]),
            after=dict(data=after_data.hex(), allocations=after_allocations,
                       nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"]),
            calls=copy.deepcopy(container_calls[3]))
        break

cpu.mem_write(base, saved_runtime["data"])
heap.clear()
heap.update(saved_runtime["heap"])
globals_["next_handle"], globals_["next_pointer"] = saved_runtime["nextHandle"], saved_runtime["nextPointer"]
container_calls.clear()
container_calls.update(saved_runtime["containerCalls"])
item_selections[:] = saved_runtime["itemSelections"]
item_property_calls.clear()
item_property_calls.update(saved_runtime["itemPropertyCalls"])
globals_["user_calls"][:] = saved_runtime["userCalls"]
globals_["status_calls"][:] = saved_runtime["statusCalls"]
assert container_variant is not None, "seed search did not select category15 in the native container stage"

cpu.hook_del(stage_hook)
cpu.hook_del(special_room_hook)
cpu.hook_del(item_hook)
cpu.hook_del(container_hook)
cpu.hook_del(property_hook)
cpu.hook_del(generated_level_input_hook)
assert [len(state["allocations"]) for state in (level3, level4, level5)] == [74, 78, 80]
assert all(tuple(stage_captures[level]) == tuple(stage_offsets.values()) for level in (3, 4, 5))
assert not pending_item_selections and not active_item_selections
assert not pending_container_calls
assert not active_container_calls
assert not pending_item_property_calls
assert not pending_special_rooms
assert [len(special_room_stages[level]) for level in (3, 4, 5)] == [1, 1, 0]
assert [tuple(special_room_dispatcher_stages[level]) for level in (3, 4, 5)] == [
    ("before", "after"), ("before", "after"), ()], {
        level: tuple(stages) for level, stages in special_room_dispatcher_stages.items()}
assert not pending_special_room_placements and not pending_special_room_creatures, (
    pending_special_room_placements, pending_special_room_creatures)

code_slices = {
    name: dict(segmentIndex=segment, offset=offset, length=length,
               sha256=hashlib.sha256(segments[segment]["original"][offset:offset + length]).hexdigest())
    for name, segment, offset, length in (
        ("levelLoader", 7, 0x07D4, 461), ("stairCaller", 7, 0x0BF6, 73),
        ("stairConnectionFinder", 7, 0x0BAC, 72), ("playerAction", 5, 0x0000, 0x03E0),
        ("levelDispatcher", 7, 0x09D0, 79), ("generatedBuilder", 7, 0x0C6C, 989),
        ("freeFloorObjects", 7, 0x1D36, 110), ("clearFloorMap", 7, 0x1D08, 45),
        ("saveCompanionsToFloor", 14, 0x1A3C, 89), ("writeFloorCache", 19, 0x1D8E, 618),
        ("containerPopulation", 7, 0x1DA4, 311),
        ("nativeSeedClock", 2, 0x0846, 145), ("randomBound", 8, 0x031A, 71),
        ("setRandomSeed", 8, 0x0394, 36),
        ("arrivalSceneEntry", 5, 0x07A4, 96), ("markNearby", 5, 0x11D2, 171),
        ("hiddenRoomReveal", 17, 0x17AC, 635),
        ("randomItemFactoryDispatcher", segments.index(factory_segment), 0x07C0, 0x0267))}
result = dict(
    sourceSha256=native["SOURCE_HASH"],
    setup=dict(attributes=[45, 45, 45, 45], initialLevel=0, directLevel3LoaderArguments=[0, 0, 3],
               activeSessionFlag=1, localAllocationStart=0xD000, transitionStackOffset=stack,
               transitions=[transition3, transition4], stairActionCaptures=stair_action_captures,
               stairReturnCaptures=stair_return_captures, generatedLevelInputs=generated_level_inputs,
               generatedLevelOutputs=generated_level_outputs, generatedLevelSceneStages=generated_level_scene_stages,
               generatedLoaderEvents=generated_loader_events),
    instructionSlices=code_slices, dosCalls=dos_calls,
    level3=level3, level4=level4, level5=level5,
    itemSelections=item_selections,
    containerFactoryCalls=container_calls,
    categoryFifteenContainerVariant=container_variant,
    itemPropertyCalls=item_property_calls,
    specialRoomStages=special_room_stages,
    specialRoomDispatcherStages=special_room_dispatcher_stages,
    specialRoomPlacementCalls=special_room_placement_calls,
    specialRoomCreatureCalls=special_room_creature_calls,
    containerKindThresholds=factory_segment["original"][0x0A59:0x0A59 + 42].hex(),
    emulator="Unicorn UC_MODE_16 executes original CASTLE2 level loaders, generated terrain, population and two generated stair callers. DOS date/time is fixed input; LocalAlloc and bounded Win16 APIs use the existing harness shims. Stair callers use DS:0xff00 for the return/argument stack while shimmed allocations occupy the free DS:0xd000+ arena.",
    limitations=["Level3 is entered by direct 1038:07d4(0,0,3) from the fresh level0 world; a natural level2-to-level3 route is not captured.",
                 "For action10 traces, the player is placed on each generated down stair before the original 1028:0000 action; walking onto the stair is not part of this fixture.",
                 "Native action10 captures levels3-to4 and4-to5, but managed level caching, companion transfer, stair revisits and generated-level transitions remain unconnected."])
digest = hashlib.sha256()
for state in (level3, level4, level5):
    digest.update(bytes.fromhex(state["sha256"]))
digest.update(json.dumps(dict(dosCalls=dos_calls, transitions=result["setup"]["transitions"],
                             stairActions=[(trace["sourceLevel"], trace["destinationLevel"],
                                            trace["source"]["sha256"], trace["source"]["nextHandle"],
                                            trace["source"]["nextPointer"], trace["trace"], trace["state"]["sha256"])
                                           for trace in stair_action_captures],
                             stairReturns=[(trace["sourceLevel"], trace["destinationLevel"],
                                            trace["source"]["sha256"], trace["source"]["nextHandle"],
                                            trace["source"]["nextPointer"], trace["trace"], trace["state"]["sha256"])
                                           for trace in stair_return_captures],
                             generatedLevelInputs=[(item["level"], hashlib.sha256(bytes.fromhex(item["dataSegment"])).hexdigest(),
                                                    item["nextHandle"], item["nextPointer"])
                                                   for item in generated_level_inputs],
                             generatedLevelOutputs=[(item["level"], hashlib.sha256(bytes.fromhex(item["dataSegment"])).hexdigest(),
                                                     item["nextHandle"], item["nextPointer"])
                                                    for item in generated_level_outputs],
                             generatedLevelSceneStages=[(item["stage"], item["level"],
                                 hashlib.sha256(bytes.fromhex(item["dataSegment"])).hexdigest(),
                                 item["nextHandle"], item["nextPointer"])
                                for item in generated_level_scene_stages],
                             generatedLoaderEvents=generated_loader_events),
                         separators=(",", ":")).encode())
result["resultSha256"] = digest.hexdigest()
OUTPUT.parent.mkdir(parents=True, exist_ok=True)
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(level3Sha256=level3["sha256"], level3Allocations=len(level3["allocations"]),
                      level4Sha256=level4["sha256"], level4Allocations=len(level4["allocations"]),
                      level5Sha256=level5["sha256"], level5Allocations=len(level5["allocations"]),
                      level5MapSha256=hashlib.sha256(bytes.fromhex(level5["dataSegment"])[0x0CF2:0x3CF2]).hexdigest(),
                      resultSha256=result["resultSha256"],
                      dosCalls=dos_calls, localHeapEnd=hex(globals_["next_pointer"]),
                      minimumStackPointers=[hex(item["minimumStackPointer"]) for item in (transition3, transition4)],
                      output=str(OUTPUT)), indent=2))
