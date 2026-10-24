"""Capture C2's generated-level dispatcher from a normalized native level-two state."""
import contextlib
import argparse
import datetime
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE, UC_HOOK_INTR
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_CX,
                               UC_X86_REG_DS, UC_X86_REG_DX, UC_X86_REG_IP, UC_X86_REG_SP,
                               UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
parser = argparse.ArgumentParser()
parser.add_argument("--level", type=int, choices=(3, 4, 5), default=3)
parser.add_argument("--output", type=Path)
parser.add_argument("--dos-date", default="2026-10-23")
parser.add_argument("--dos-time", default="10:20:30.40")
parser.add_argument("--player-x", type=int)
parser.add_argument("--player-y", type=int)
args = parser.parse_args()
dos_date = datetime.date.fromisoformat(args.dos_date)
clock = datetime.datetime.strptime(args.dos_time, "%H:%M:%S.%f").time()
OUTPUT = args.output or (EVIDENCE / ("episode-2-generated-level-generator-oracle.json.gz"
                                    if args.level == 3 else
                                    f"episode-2-generated-level-generator-level{args.level}-oracle.json.gz"))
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

cpu, base, segments = native["cpu"], native["DATA_BASE"], native["segments"]
heap = native["heap"]
native_globals = native["invoke_world"].__globals__
assert native_globals["heap"] is heap
data = bytearray(native["level_two_data"])
heap.clear()
heap.update(native["level_two_heap"])
for allocation in native["level_two_allocations"]:
    pointer, length = heap[allocation["handle"]]
    raw = bytes.fromhex(allocation["hex"])
    assert len(raw) == length
    cpu.mem_write(base + pointer, raw)
native_globals["next_handle"] = native["level_two_next_handle"]
native_globals["next_pointer"] = native["level_two_next_pointer"]

level = args.level
descriptor = 0x3D96 + level * 36
data[0x0096:0x0098] = struct.pack("<H", level)
data[0x0388] = data[descriptor + 10]
data[0x038A] = data[descriptor + 11]
data[0x0CF2:0x3CF2] = bytes(0x3000)
data[0x4A66:0x4C66] = bytes(512)
data[0x4FD2:0x4FD4] = bytes(2)
if (args.player_x is None) != (args.player_y is None):
    raise SystemExit("--player-x and --player-y must be supplied together.")
if args.player_x is not None:
    if not 0 <= args.player_x < data[0x0388] or not 0 <= args.player_y < data[0x038A]:
        raise SystemExit("Player probe must be inside the generated map.")
    data[0x4E23], data[0x4E22] = args.player_x, args.player_y
cpu.mem_write(base, bytes(data))

dos_calls = []

def dos_interrupt(uc, interrupt, _):
    assert interrupt == 0x21
    function = uc.reg_read(UC_X86_REG_AX) >> 8
    dos_calls.append(function)
    if function == 0x2A:
        uc.reg_write(UC_X86_REG_AX, 0x2A00 | (dos_date.weekday() + 1) % 7)
        uc.reg_write(UC_X86_REG_CX, dos_date.year)
        uc.reg_write(UC_X86_REG_DX, dos_date.month << 8 | dos_date.day)
    elif function == 0x2C:
        uc.reg_write(UC_X86_REG_CX, clock.hour << 8 | clock.minute)
        uc.reg_write(UC_X86_REG_DX, clock.second << 8 | clock.microsecond // 10_000)
    else:
        raise AssertionError(f"Unrecovered DOS interrupt 21h function {function:02x}.")

cpu.hook_add(UC_HOOK_INTR, dos_interrupt)
stages = {}
room_placements = []
pending_room_placement = None
room_geometry = []
pending_geometry = {}
corridors = []
pending_corridors = {}
corridor_trace_enabled = True
connections = []
pending_connections = {}
active_connection = None
passages = []
pending_passages = {}
active_passage = None
selectors = []
pending_selectors = {}
selector_trace_enabled = True
floor_selections = []
pending_floor_selections = {}
trap_population = []
pending_trap_population = {}
special_room_calls = []
special_room_stages = {}
special_room_operations = []
pending_special_room_operations = {}
special_room_selections = []
room_spawn_calls = []
pending_room_spawn_calls = {}
world_segment = segments[7]
random_segment = segments[8]
world_selector = world_segment["address"] >> 4
special_room_data = {}
for generated_level in range(3, 6):
    table_entry = 0x9f + generated_level * 0x24
    table_pointer = struct.unpack("<H", cpu.mem_read(world_segment["address"] + table_entry, 2))[0]
    table_count = (struct.unpack("<H", cpu.mem_read(world_segment["address"] + table_pointer, 2))[0]
                   if table_pointer else 0)
    table_length = 2 + table_count * 0x1b if table_pointer else 0
    special_room_data[str(generated_level)] = dict(
        tableEntry=table_entry, tablePointer=table_pointer, tableCount=table_count,
        table=(bytes(cpu.mem_read(world_segment["address"] + table_pointer, table_length)).hex()
               if table_pointer else ""))
special_room_segment = segments[20]
special_room_assets = {}
for generated_level, table in special_room_data.items():
    if not table["tablePointer"]:
        special_room_assets[generated_level] = []
        continue
    raw_table = bytes.fromhex(table["table"])
    assets = []
    for index in range(table["tableCount"]):
        template_index = struct.unpack_from("<H", raw_table, 2 + index * 0x1b)[0]
        template_offset = 0x6e + template_index * 0x19
        template = bytes(cpu.mem_read(special_room_segment["address"] + template_offset, 0x19))
        room_type = template[0]
        descriptor_offset = struct.unpack(
            "<H", cpu.mem_read(special_room_segment["address"] + 0x43 + room_type * 2, 2))[0]
        room_offset = struct.unpack(
            "<H", cpu.mem_read(special_room_segment["address"] + 0x6c5 + room_type * 2, 2))[0]
        room_header = bytes(cpu.mem_read(special_room_segment["address"] + descriptor_offset, 0xc))
        width, height = room_header[0], room_header[1]
        room = bytes(cpu.mem_read(special_room_segment["address"] + room_offset, width * height))
        assets.append(dict(templateIndex=template_index, template=template.hex(),
                            descriptorOffset=descriptor_offset, roomOffset=room_offset,
                            descriptor=room_header.hex(), room=room.hex()))
    special_room_assets[generated_level] = assets
item_segment = segments[16]
assert item_segment["original"][0x1880:0x1885] == bytes.fromhex("1e58904555")
item_selector = item_segment["address"] >> 4
visibility_segment = segments[17]
assert visibility_segment["original"][0x1504:0x1509] == bytes.fromhex("1e58904555")
visibility_selector = visibility_segment["address"] >> 4
item_selections = []
pending_item_selections = {}
active_item_selections = []
item_visibility = []
active_item_visibility = None
item_factory_segment = segments[10]
item_factory_calls = []
pending_item_factory_calls = {}
item_property_calls = []
pending_item_property_calls = {}

def trace_item_factory(uc, address, _, __):
    offset = address - item_factory_segment["address"]
    if offset == 0x07c0:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, mode, subtype, kind, depth = struct.unpack("<6H", uc.mem_read(base + sp, 12))
        call = dict(mode=mode, subtype=subtype, kind=kind, depth=depth,
                    randomBefore=struct.unpack_from("<I", uc.mem_read(base, 0x10000), 0x4FCA)[0],
                    currencyPriceInputs=[struct.unpack_from("<H", uc.mem_read(base, 0x10000), 0x4D66)[0],
                                         struct.unpack_from("<H", uc.mem_read(base, 0x10000), 0x00A8)[0]],
                    nextHandleBefore=native_globals["next_handle"],
                    _handlesBefore=set(heap))
        pending_item_factory_calls.setdefault((return_cs, return_ip), []).append(call)
    else:
        selector = uc.reg_read(UC_X86_REG_CS)
        return_offset = address - (selector << 4)
        calls = pending_item_factory_calls.get((selector, return_offset))
        if calls:
            call = calls.pop()
            if not calls:
                del pending_item_factory_calls[(selector, return_offset)]
            handle = uc.reg_read(UC_X86_REG_AX)
            record = None
            if handle in heap:
                pointer, length = heap[handle]
                record = bytes(uc.mem_read(base + pointer, length)).hex()
            created = [dict(handle=created_handle, length=heap[created_handle][1],
                            hex=bytes(uc.mem_read(base + heap[created_handle][0], heap[created_handle][1])).hex())
                       for created_handle in sorted(set(heap) - call.pop("_handlesBefore"))]
            call.update(result=handle, record=record, allocations=created,
                        randomAfter=struct.unpack_from("<I", uc.mem_read(base, 0x10000), 0x4FCA)[0],
                        nextHandleAfter=native_globals["next_handle"])
            item_factory_calls.append(call)

def trace_item_property(uc, address, _, __):
    offset = address - item_factory_segment["address"]
    if offset == 0x0B7A:
        sp = uc.reg_read(UC_X86_REG_SP)
        values = struct.unpack("<9H", uc.mem_read(base + sp, 18))
        return_ip, return_cs, *arguments = values
        handle = arguments[6]
        record = None
        if handle in heap:
            pointer, length = heap[handle]
            record = bytes(uc.mem_read(base + pointer, length)).hex()
        call = dict(returnIp=return_ip, returnCs=return_cs, arguments=arguments,
                    handle=handle, recordBefore=record)
        pending_item_property_calls.setdefault((return_cs, return_ip), []).append(call)
        return
    selector = uc.reg_read(UC_X86_REG_CS)
    return_offset = address - (selector << 4)
    calls = pending_item_property_calls.get((selector, return_offset))
    if calls:
        call = calls.pop()
        if not calls:
            del pending_item_property_calls[(selector, return_offset)]
        handle = call["handle"]
        record = None
        if handle in heap:
            pointer, length = heap[handle]
            record = bytes(uc.mem_read(base + pointer, length)).hex()
        call.update(result=uc.reg_read(UC_X86_REG_AX), recordAfter=record)
        item_property_calls.append(call)

def trace_item_selection(uc, address, _, __):
    offset = address - item_segment["address"]
    if offset == 0x1880:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, kind, subtype, depth = struct.unpack("<5H", uc.mem_read(base + sp, 10))
        current = bytes(uc.mem_read(base, 0x10000))
        selection = dict(kind=kind, subtype=subtype, depth=depth,
                         randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0],
                         gameTime=struct.unpack_from("<HH", current, 0x3D0A), templates=[])
        pending_item_selections.setdefault(return_ip, []).append(selection)
        active_item_selections.append(selection)
    elif offset == 0x0000 and active_item_selections:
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

def trace_item_visibility(uc, address, _, __):
    global active_item_visibility
    offset = address - visibility_segment["address"]
    if offset == 0x1504:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, *arguments = struct.unpack("<6H", uc.mem_read(base + sp, 12))
        if (return_ip, return_cs) == (0x1DD1, item_selector):
            current = bytes(uc.mem_read(base, 0x10000))
            active_item_visibility = dict(arguments=arguments, map=current[0x0CF2:0x3CF2].hex(),
                                          cells=[])
    elif offset == 0x161C and active_item_visibility is not None:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, x, y = struct.unpack("<4H", uc.mem_read(base + sp, 8))
        active_item_visibility["cells"].append([x, y])
    elif address == item_segment["address"] + 0x1DD1 and active_item_visibility is not None:
        active_item_visibility.update(result=uc.reg_read(UC_X86_REG_AX))
        item_visibility.append(active_item_visibility)
        active_item_visibility = None

def trace_room_placement(uc, address, _, __):
    global pending_room_placement
    if address == world_segment["address"] + 0x17FC:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, room_height, room_width, y_pointer, x_pointer = struct.unpack(
            "<6H", uc.mem_read(base + sp, 12))
        if (return_cs, return_ip) == (world_selector, 0x0E68):
            current = bytes(uc.mem_read(base, 0x10000))
            height, width = current[0x038A], current[0x0388]
            pending_room_placement = dict(
                roomHeight=room_height, roomWidth=room_width, width=width, height=height,
                randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0],
                map=current[0x0CF2:0x0CF2 + height * 192].hex(),
                yPointer=y_pointer, xPointer=x_pointer)
    elif address == world_segment["address"] + 0x0E68 and pending_room_placement is not None:
        placement = pending_room_placement
        placement["placed"] = bool(uc.reg_read(UC_X86_REG_AX))
        if placement["placed"]:
            placement["origin"] = [
                struct.unpack("<H", uc.mem_read(base + placement.pop("xPointer"), 2))[0],
                struct.unpack("<H", uc.mem_read(base + placement.pop("yPointer"), 2))[0]]
        else:
            placement.pop("xPointer")
            placement.pop("yPointer")
        placement["randomAfter"] = struct.unpack(
            "<I", uc.mem_read(base + 0x4FCA, 4))[0]
        room_placements.append(placement)
        pending_room_placement = None

def trace_room_geometry(uc, address, _, __):
    offset = address - world_segment["address"]
    if offset in (0x104A, 0x1C9C):
        sp = uc.reg_read(UC_X86_REG_SP)
        count = 7 if offset == 0x104A else 6
        stack = struct.unpack("<" + "H" * count, uc.mem_read(base + sp, count * 2))
        return_ip, return_cs = stack[:2]
        assert return_cs == world_selector
        if offset == 0x104A:
            operation = dict(kind="carve",
                             nativeArgs=list(stack[2:]))
        else:
            operation = dict(kind="light",
                             nativeArgs=list(stack[2:]))
        current = bytes(uc.mem_read(base, 0x10000))
        operation["width"] = current[0x0388]
        operation["height"] = current[0x038A]
        operation["mapBefore"] = current[0x0CF2:0x3CF2].hex()
        pending_geometry[return_ip] = operation
    elif address == world_segment["address"] + 0x0C6C:
        return
    else:
        operation = pending_geometry.pop(offset, None)
        if operation is not None:
            current = bytes(uc.mem_read(base, 0x10000))
            before = bytes.fromhex(operation["mapBefore"])
            after = current[0x0CF2:0x3CF2]
            width, height = current[0x0388], current[0x038A]
            changed = [(x, y) for y in range(height) for x in range(width)
                       if before[(y * 64 + x) * 3:(y * 64 + x + 1) * 3] !=
                       after[(y * 64 + x) * 3:(y * 64 + x + 1) * 3]]
            assert changed
            left = min(point[0] for point in changed)
            right = max(point[0] for point in changed)
            top = min(point[1] for point in changed)
            bottom = max(point[1] for point in changed)
            assert len(changed) == (right - left + 1) * (bottom - top + 1)
            operation.update(origin=[left, top], roomWidth=right - left + 1,
                             roomHeight=bottom - top + 1, mapAfter=after.hex())
            room_geometry.append(operation)

def trace_corridor(uc, address, _, __):
    if not corridor_trace_enabled:
        return
    offset = address - world_segment["address"]
    if offset == 0x1350:
        sp = uc.reg_read(UC_X86_REG_SP)
        stack = struct.unpack("<9H", uc.mem_read(base + sp, 18))
        return_ip, return_cs = stack[:2]
        assert return_cs == world_selector
        current = bytes(uc.mem_read(base, 0x10000))
        pending_corridors[return_ip] = dict(
            nativeArgs=list(stack[2:]),
            dataBefore=current.hex(),
            mapBefore=current[0x0CF2:0x3CF2].hex(),
            tileAppearances=bytes(segments[17]["original"][0xF6 + tile * 4]
                                  for tile in range(256)).hex(),
            tileFloorClasses=bytes(segments[17]["original"][0xF5 + tile * 4]
                                 for tile in range(256)).hex(),
            objectHandlesBefore=current[0x4A66:0x4C66].hex(),
            randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0],
            allocationsBefore=[dict(handle=handle, length=length,
                                     hex=bytes(uc.mem_read(base + pointer, length)).hex())
                               for handle, (pointer, length) in sorted(heap.items())])
        if active_connection is not None:
            active_connection.setdefault("corridorArgs", []).append(list(stack[2:]))
        if active_passage is not None:
            active_passage.setdefault("corridorArgs", []).append(list(stack[2:]))
    else:
        corridor = pending_corridors.pop(offset, None)
        if corridor is not None:
            current = bytes(uc.mem_read(base, 0x10000))
            corridor.update(
                result=uc.reg_read(UC_X86_REG_AX),
                dataAfter=current.hex(),
                mapAfter=current[0x0CF2:0x3CF2].hex(),
                objectHandlesAfter=current[0x4A66:0x4C66].hex(),
                randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0],
                allocationsAfter=[dict(handle=handle, length=length,
                                       hex=bytes(uc.mem_read(base + pointer, length)).hex())
                                  for handle, (pointer, length) in sorted(heap.items())])
            corridors.append(corridor)

def trace_connection(uc, address, _, __):
    global active_connection
    offset = address - world_segment["address"]
    if offset == 0x1130:
        sp = uc.reg_read(UC_X86_REG_SP)
        stack = struct.unpack("<8H", uc.mem_read(base + sp, 16))
        return_ip, return_cs = stack[:2]
        assert return_cs == world_selector
        current = bytes(uc.mem_read(base, 0x10000))
        connection = dict(
            nativeArgs=list(stack[2:]), dataBefore=current.hex(),
            mapBefore=current[0x0CF2:0x3CF2].hex(),
            objectHandlesBefore=current[0x4A66:0x4C66].hex(),
            randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0], corridorArgs=[])
        pending_connections[return_ip] = connection
        active_connection = connection
    else:
        connection = pending_connections.pop(offset, None)
        if connection is not None:
            current = bytes(uc.mem_read(base, 0x10000))
            connection.update(dataAfter=current.hex(),
                              mapAfter=current[0x0CF2:0x3CF2].hex(),
                              objectHandlesAfter=current[0x4A66:0x4C66].hex(),
                              randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0])
            connections.append(connection)
            active_connection = None

def trace_passage(uc, address, _, __):
    global active_passage
    offset = address - world_segment["address"]
    if offset == 0x10CC:
        sp = uc.reg_read(UC_X86_REG_SP)
        stack = struct.unpack("<7H", uc.mem_read(base + sp, 14))
        return_ip, return_cs = stack[:2]
        assert return_cs == world_selector
        current = bytes(uc.mem_read(base, 0x10000))
        passage = dict(nativeArgs=list(stack[2:]), dataBefore=current.hex(),
                       randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0], corridorArgs=[])
        pending_passages[return_ip] = passage
        active_passage = passage
    else:
        passage = pending_passages.pop(offset, None)
        if passage is not None:
            current = bytes(uc.mem_read(base, 0x10000))
            passage.update(result=uc.reg_read(UC_X86_REG_AX), dataAfter=current.hex(),
                           randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0],
                           mapAfter=current[0x0CF2:0x3CF2].hex(),
                           objectHandlesAfter=current[0x4A66:0x4C66].hex())
            passages.append(passage)
            active_passage = None

def trace_selector(uc, address, _, __):
    if not selector_trace_enabled:
        return
    offset = address - world_segment["address"]
    if offset == 0x18FE:
        sp = uc.reg_read(UC_X86_REG_SP)
        stack = struct.unpack("<13H", uc.mem_read(base + sp, 26))
        return_ip, return_cs = stack[:2]
        assert return_cs == world_selector
        current = bytes(uc.mem_read(base, 0x10000))
        pending_selectors[return_ip] = dict(
            nativeArgs=list(stack[2:]), dataBefore=current.hex(),
            randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0])
    else:
        selector = pending_selectors.pop(offset, None)
        if selector is not None:
            current = bytes(uc.mem_read(base, 0x10000))
            pointers = selector["nativeArgs"][1:7]
            selector.update(outputs=[struct.unpack("<H", uc.mem_read(base + pointer, 2))[0]
                                     for pointer in pointers],
                            randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0])
            selectors.append(selector)

def trace_floor_selection(uc, address, _, __):
    offset = address - random_segment["address"]
    if offset == 0x04FA:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, mode, y_pointer, x_pointer = struct.unpack(
            "<5H", uc.mem_read(base + sp, 10))
        current = bytes(uc.mem_read(base, 0x10000))
        pending_floor_selections[return_ip] = dict(
            mode=mode, map=current[0x0CF2:0x3CF2].hex(),
            objectHandles=current[0x4A66:0x4C66].hex(),
            randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0],
            allocations=[dict(handle=handle, length=length,
                              hex=bytes(uc.mem_read(base + pointer, length)).hex())
                         for handle, (pointer, length) in sorted(heap.items())],
            yPointer=y_pointer, xPointer=x_pointer)
    elif offset == 0x062D:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip = struct.unpack("<H", uc.mem_read(base + sp, 2))[0]
        selection = pending_floor_selections.pop(return_ip, None)
        if selection is not None:
            current = bytes(uc.mem_read(base, 0x10000))
            selection.update(
                result=uc.reg_read(UC_X86_REG_AX),
                y=struct.unpack("<H", uc.mem_read(base + selection.pop("yPointer"), 2))[0],
                x=struct.unpack("<H", uc.mem_read(base + selection.pop("xPointer"), 2))[0],
                randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0])
            floor_selections.append(selection)

def trace_trap_population(uc, address, _, __):
    offset = address - world_segment["address"]
    if offset == 0x1F24:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<2H", uc.mem_read(base + sp, 4))
        current = bytes(uc.mem_read(base, 0x10000))
        pending_trap_population[return_ip] = dict(
            dataBefore=current.hex(),
            allocationsBefore=[dict(handle=handle, length=length,
                                    hex=bytes(uc.mem_read(base + pointer, length)).hex())
                               for handle, (pointer, length) in sorted(heap.items())])
    else:
        operation = pending_trap_population.pop(offset, None)
        if operation is not None:
            current = bytes(uc.mem_read(base, 0x10000))
            operation.update(dataAfter=current.hex(),
                             allocationsAfter=[dict(handle=handle, length=length,
                                                   hex=bytes(uc.mem_read(base + pointer, length)).hex())
                                               for handle, (pointer, length) in sorted(heap.items())])
            trap_population.append(operation)

def snapshot_stage(uc, address, _, __):
    for name, offset in (("beforeContainers", 0x1DA4), ("floorItems", 0x1EDC), ("beforeTraps", 0x1F24)):
        if address == world_segment["address"] + offset:
            current = bytes(uc.mem_read(base, 0x10000))
            records = [dict(handle=handle, length=length,
                            hex=bytes(uc.mem_read(base + pointer, length)).hex())
                       for handle, (pointer, length) in sorted(heap.items())]
            stages[name] = dict(data=current.hex(), map=current[0x0CF2:0x3CF2].hex(),
                                levelRecord=current[descriptor:descriptor + 36].hex(),
                                objectHandles=current[0x4A66:0x4C66].hex(),
                                random=current[0x4FCA:0x4FCE].hex(), allocations=records)

def trace_special_rooms(uc, address, _, __):
    offset = address - world_segment["address"]
    if offset in (0x0de5, 0x0de8):
        current = bytes(uc.mem_read(base, 0x10000))
        allocations = [dict(handle=handle, length=length,
                            hex=bytes(uc.mem_read(base + pointer, length)).hex())
                       for handle, (pointer, length) in sorted(heap.items())]
        name = "before" if offset == 0x0de5 else "after"
        special_room_stages[name] = dict(
            data=current.hex(), allocations=allocations,
            nextHandle=native_globals["next_handle"], nextPointer=native_globals["next_pointer"])
        return
    if uc.reg_read(UC_X86_REG_CS) == world_selector:
        completed = pending_special_room_operations.get(offset)
        if completed:
            operation = completed.pop(0)
            if not completed:
                del pending_special_room_operations[offset]
            current = bytes(uc.mem_read(base, 0x10000))
            operation.update(result=uc.reg_read(UC_X86_REG_AX), dataAfter=current.hex(),
                             allocationsAfter=[dict(handle=handle, length=length,
                                                   hex=bytes(uc.mem_read(base + pointer, length)).hex())
                                               for handle, (pointer, length) in sorted(heap.items())],
                             nextHandle=native_globals["next_handle"],
                             nextPointer=native_globals["next_pointer"])
            for pointer in operation.get("outputPointers", []):
                operation.setdefault("outputs", []).append(
                    struct.unpack("<H", uc.mem_read(base + pointer, 2))[0])
            special_room_operations.append(operation)
    if offset not in (0x21C4, 0x22EE, 0x24CE):
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    stack = bytes(uc.mem_read(base + sp, 24))
    current = bytes(uc.mem_read(base, 0x10000))
    values = struct.unpack("<12H", stack)
    call = dict(offset=offset, stack=stack.hex(), random=current[0x4FCA:0x4FCE].hex())
    special_room_calls.append(call)
    if offset in (0x21C4, 0x22EE):
        operation = dict(offset=offset, stack=stack.hex(), dataBefore=current.hex(),
                         allocationsBefore=[dict(handle=handle, length=length,
                                                 hex=bytes(uc.mem_read(base + pointer, length)).hex())
                                             for handle, (pointer, length) in sorted(heap.items())],
                         nextHandleBefore=native_globals["next_handle"],
                         nextPointerBefore=native_globals["next_pointer"],
                         randomBefore=current[0x4FCA:0x4FCE].hex())
        if offset == 0x21C4:
            operation["outputPointers"] = list(values[3:7])
        else:
            room_pointer, template_pointer = values[5:7]
            room_header = bytes(uc.mem_read(base + room_pointer, 12))
            room_length = 12 + room_header[0] * room_header[1]
            operation["roomRecord"] = bytes(uc.mem_read(base + room_pointer, room_length)).hex()
            operation["templateRecord"] = bytes(uc.mem_read(base + template_pointer, 0x19)).hex()
        pending_special_room_operations.setdefault(values[0], []).append(operation)

def trace_room_spawns(uc, address, _, __):
    cs, ip = uc.reg_read(UC_X86_REG_CS), uc.reg_read(UC_X86_REG_IP)
    if cs == world_selector:
        call = pending_room_spawn_calls.pop((cs, ip), None)
        if call is not None:
            current = bytes(uc.mem_read(base, 0x10000))
            call.update(result=uc.reg_read(UC_X86_REG_AX),
                        x=struct.unpack_from("<H", uc.mem_read(base + call["xPointer"], 2))[0],
                        y=struct.unpack_from("<H", uc.mem_read(base + call["yPointer"], 2))[0],
                        randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0])
            call.pop("xPointer")
            call.pop("yPointer")
            room_spawn_calls.append(call)
    if cs != random_segment["address"] >> 4 or address - random_segment["address"] != 0x0A50:
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    return_ip, return_cs, mode, x_pointer, y_pointer, rectangle_pointer = struct.unpack(
        "<6H", uc.mem_read(base + sp, 12))
    current = bytes(uc.mem_read(base, 0x10000))
    rectangle = struct.unpack("<4H", uc.mem_read(base + rectangle_pointer, 8))
    call = dict(level=struct.unpack_from("<H", current, 0x0096)[0], mode=mode,
                rectangle=list(rectangle), xPointer=x_pointer, yPointer=y_pointer,
                dataBefore=current.hex(),
                allocationsBefore=[dict(handle=handle, pointer=pointer, length=length,
                    hex=bytes(uc.mem_read(base + pointer, length)).hex())
                    for handle, (pointer, length) in sorted(heap.items())],
                objectsBefore=[dict(index=index, record=bytes(uc.mem_read(
                    base + struct.unpack_from("<H", uc.mem_read(base + struct.unpack_from(
                        "<H", current, 0x4A66 + index * 2)[0], 2))[0], 8)).hex())
                    for index in range(1, 256)
                    if struct.unpack_from("<H", current, 0x4A66 + index * 2)[0] != 0],
                randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0])
    pending_room_spawn_calls[(return_cs, return_ip)] = call

def trace_special_room_selection(uc, address, _, __):
    if address != special_room_segment["address"]:
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    return_ip, return_cs, template_index = struct.unpack("<3H", uc.mem_read(base + sp, 6))
    current = bytes(uc.mem_read(base, 0x10000))
    special_room_selections.append(dict(returnIp=return_ip, returnCs=return_cs,
                                        templateIndex=template_index,
                                        randomBefore=struct.unpack_from("<I", current, 0x4FCA)[0]))

cpu.hook_add(UC_HOOK_CODE, snapshot_stage)
cpu.hook_add(UC_HOOK_CODE, trace_room_placement)
cpu.hook_add(UC_HOOK_CODE, trace_room_geometry)
cpu.hook_add(UC_HOOK_CODE, trace_corridor)
cpu.hook_add(UC_HOOK_CODE, trace_connection)
cpu.hook_add(UC_HOOK_CODE, trace_passage)
cpu.hook_add(UC_HOOK_CODE, trace_selector)
cpu.hook_add(UC_HOOK_CODE, trace_floor_selection)
cpu.hook_add(UC_HOOK_CODE, trace_item_selection)
cpu.hook_add(UC_HOOK_CODE, trace_item_factory)
cpu.hook_add(UC_HOOK_CODE, trace_item_visibility)
cpu.hook_add(UC_HOOK_CODE, trace_trap_population)
cpu.hook_add(UC_HOOK_CODE, trace_special_rooms)
cpu.hook_add(UC_HOOK_CODE, trace_room_spawns)
cpu.hook_add(UC_HOOK_CODE, trace_special_room_selection)
cpu.hook_add(UC_HOOK_CODE, trace_item_property)
initial_data = bytes(cpu.mem_read(base, 0x10000))
initial_allocations = [dict(handle=handle, length=length,
                            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                       for handle, (pointer, length) in sorted(heap.items())]
initial_allocator = dict(nextHandle=native_globals["next_handle"], nextPointer=native_globals["next_pointer"])
native["invoke_world"](0x09D0, (level,))
final_data = bytes(cpu.mem_read(base, 0x10000))
final_allocator = dict(nextHandle=native_globals["next_handle"], nextPointer=native_globals["next_pointer"])
assert initial_data[0x0CE0:0x0CE2] == b"\0\0"
assert final_data[0x0CE0:0x0CE2] == b"\x01\0"
assert struct.unpack_from("<H", final_data, 0x0096)[0] == level
width, height = data[0x0388], data[0x038A]
assert (final_data[0x0388], final_data[0x038A]) == (width, height)
assert tuple(stages) == ("beforeContainers", "floorItems", "beforeTraps")
assert room_placements and all("placed" in placement for placement in room_placements)
assert room_geometry and not pending_geometry
assert corridors and not pending_corridors
assert len(trap_population) == 1 and not pending_trap_population
assert item_selections and not pending_item_selections and not active_item_selections
assert item_factory_calls and not pending_item_factory_calls, (len(item_factory_calls), pending_item_factory_calls)
assert item_visibility and active_item_visibility is None
for name in ("beforeContainers", "floorItems", "beforeTraps"):
    stage = stages[name]
    assert stage["allocations"]
    digest = hashlib.sha256()
    for key in ("map", "levelRecord", "objectHandles", "random"):
        digest.update(bytes.fromhex(stage[key]))
    for item in stage["allocations"]:
        digest.update(struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"]))
    stage["sha256"] = digest.hexdigest()
allocations = [dict(handle=handle, length=length,
                    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
               for handle, (pointer, length) in sorted(heap.items())]
code_slices = {
    name: dict(segmentIndex=segment, offset=offset, length=length,
               sha256=hashlib.sha256(segments[segment]["original"][offset:offset + length]).hexdigest())
    for name, segment, offset, length in (
        ("levelTypeDispatch", 7, 0x09D0, 79), ("generatedBuilder", 7, 0x0C6C, 989),
        ("itemFactoryDispatcher", 10, 0x07C0, 615),
        ("nativeSeedClock", 2, 0x0846, 145), ("nativeTimeConversion", 2, 0x201C, 251),
        ("nativeTimeZoneGuard", 2, 0x279A, 28), ("nativeTimeZoneParser", 2, 0x27B6, 259),
        ("randomBound", 8, 0x031A, 71),
        ("roomPlacement", 7, 0x17FC, 102), ("roomOverlap", 7, 0x1862, 156),
        ("corridorCarver", 7, 0x1350, 1020), ("corridorFloorCheck", 7, 0x1788, 114),
        ("roomConnection", 7, 0x1130, 540),
        ("passageDispatcher", 7, 0x10CC, 100), ("passageSelector", 7, 0x18FE, 919),
        ("corridorDirection", 8, 0x11AC, 153), ("corridorTileClass", 17, 0x2228, 38),
        ("corridorTileAppearance", 17, 0x224E, 65), ("corridorTrapSelector", 11, 0x29F8, 118),
        ("randomItemDepthTier", 16, 0x184E, 0x32), ("randomItemCategoryTemplate", 16, 0x1880, 0x338),
        ("itemLineOfSight", 17, 0x1504, 0x118), ("itemLineOfSightCell", 17, 0x161C, 0x38),
        ("itemTileOpacity", 17, 0x22E0, 0x28),
        ("generatedItemPlacement", 16, 0x1D06, 0x94), ("generatedItemSearch", 16, 0x1D9A, 0x55),
        ("itemMapPlacement", 15, 0x3ABE, 0x21A), ("floorItemListAppend", 16, 0x1C88, 0x7E),
        ("mapObjectAllocation", 15, 0x0000, 0x61), ("itemExpiration", 8, 0x113E, 0x35),
        ("itemRedraw", 17, 0x135C, 0x58),
        ("setRandomSeed", 8, 0x0394, 36), ("floorSelection", 8, 0x04FA, 310),
        ("trapTypeSelection", 11, 0x29F8, 118), ("trapPopulation", 7, 0x1F24, 238))}
initial_digest = hashlib.sha256(native["level_two_data"]).hexdigest()
generator_input_digest = hashlib.sha256(initial_data).hexdigest()
result_digest = hashlib.sha256(final_data + b"".join(
    struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"])
    for item in allocations)).hexdigest()
result = dict(
    sourceSha256=native["SOURCE_HASH"],
    setup=dict(sourceResultSha256=native["level_two_result"]["resultSha256"],
               initialDataSha256=initial_digest, level=level, dimensions=[width, height],
               generatorInputDataSha256=generator_input_digest,
               clearedRanges=[[0x0CF2, 0x3000], [0x4A66, 512], [0x4FD2, 2]],
               dosDateTime=[args.dos_date, args.dos_time],
               initialData=initial_data.hex(), initialAllocations=initial_allocations,
               initialAllocator=initial_allocator),
    specialRoomData=special_room_data,
    specialRoomAssets=special_room_assets,
    specialRoomSegment=special_room_segment["original"].hex(),
    specialRoomStages=special_room_stages,
    specialRoomOperations=special_room_operations,
    roomSpawnCalls=room_spawn_calls,
    specialRoomSelections=special_room_selections,
    instructionSlices=code_slices, dosCalls=dos_calls, stages=stages,
    itemSelections=item_selections, itemFactoryCalls=item_factory_calls, itemPropertyCalls=item_property_calls,
    itemVisibility=item_visibility,
    roomPlacements=room_placements,
    specialRoomCalls=special_room_calls,
    roomGeometry=room_geometry,
    corridors=corridors,
    connections=connections,
    passages=passages,
    selectors=selectors,
    floorSelections=floor_selections,
    trapPopulation=trap_population,
    dataSegment=final_data.hex(), allocations=allocations, allocator=final_allocator, resultSha256=result_digest,
    emulator="Unicorn UC_MODE_16 executes native CASTLE2 1038:09d0 and 1038:0c6c from the captured level-two state after selecting level index3, descriptor dimensions and empty map/object-table ranges. Native DOS date/time calls return fixed oracle values; Local* allocator and bounded Win16 APIs use the existing harness shims.",
    limitations=["This captures the native type-two level generator, not the 1038:07d4 stair transition or level cache lifecycle.",
                 "The captured level-two heap is retained while map and object-index tables are cleared; this is a normalized generator input, not a naturally walked level-three entry.",
                 "The generated-level dispatcher does not populate ordinary creatures on levels3–5; its 1038:2012 special cases are levels6 and27.",
                 "Special-room application and 10a0 template selection are captured only along the recorded normalized seed path.",
                 "Managed Episode II generated-level construction remains unconnected; levels3+ stay guarded."])
# Seed the native selector against the generated C2 map to exercise its other direction branches.
passage_selector_probes = []
selector_trace_enabled = False
probe_rooms = [(2, 2, 3, 3), (2, 2, 18, 3), (2, 2, 3, 8), (2, 2, 3, 13),
               (2, 2, 8, 13), (4, 5, 23, 8), (4, 5, 3, 13)]
for probe_index, (room_width, room_height, origin_x, origin_y) in enumerate(probe_rooms):
    seed = (0x9E3779B9 + probe_index * 0x10201) & 0xFFFFFFFF
    probe_data = bytearray(final_data)
    struct.pack_into("<I", probe_data, 0x4FCA, seed)
    cpu.mem_write(base, bytes(probe_data))
    output_pointers = [0xC000 + index * 2 for index in range(6)]
    arguments = [0, *output_pointers, room_width, room_height, origin_x, origin_y]
    stack = 0xE000
    cpu.mem_write(base + stack, struct.pack("<HH11H", 0x2F00, world_selector, *arguments))
    for register, value in ((UC_X86_REG_CS, world_selector), (UC_X86_REG_DS, 0xD000),
                            (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xE800),
                            (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(world_segment["address"] + 0x18FE, 0, count=3_000_000)
    outputs = [struct.unpack("<H", cpu.mem_read(base + pointer, 2))[0] for pointer in output_pointers]
    passage_selector_probes.append(dict(seed=seed, room=[room_width, room_height],
                                        origin=[origin_x, origin_y], outputs=outputs,
                                        randomAfter=struct.unpack_from("<I", cpu.mem_read(base + 0x4FCA, 4))[0]))
selector_trace_enabled = True
result["passageSelectorProbes"] = passage_selector_probes
# Exercise the trap branch with the same native corridor routine and a seeded native RNG state.
allocator = native["hook"].__globals__
trap_probe = None
corridor_trace_enabled = False
for candidate in corridors:
    before = bytes.fromhex(candidate["dataBefore"])
    saved_allocations = candidate["allocationsBefore"]
    saved_next_handle, saved_next_pointer = allocator["next_handle"], allocator["next_pointer"]
    for seed in range(1, 4097):
        cpu.mem_write(base, before)
        heap.clear()
        for allocation in saved_allocations:
            handle = allocation["handle"]
            pointer = struct.unpack_from("<H", before, handle)[0]
            raw = bytes.fromhex(allocation["hex"])
            heap[handle] = (pointer, allocation["length"])
            cpu.mem_write(base + pointer, raw)
        allocator["next_handle"], allocator["next_pointer"] = saved_next_handle, saved_next_pointer
        input_data = bytearray(before)
        struct.pack_into("<I", input_data, 0x4FCA, seed)
        cpu.mem_write(base, bytes(input_data))
        stack = 0xE000
        cpu.mem_write(base + stack, struct.pack("<HH", 0x2F00, world_selector) +
                      struct.pack("<" + "H" * len(candidate["nativeArgs"]), *candidate["nativeArgs"]))
        for register, value in ((UC_X86_REG_CS, world_selector), (UC_X86_REG_DS, 0xD000),
                                (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xE800),
                                (UC_X86_REG_SP, stack)):
            cpu.reg_write(register, value)
        cpu.emu_start(world_segment["address"] + 0x1350, 0, count=3_000_000)
        if len(heap) > len(saved_allocations):
            current = bytes(cpu.mem_read(base, 0x10000))
            new_allocations = [dict(handle=handle, length=length,
                                    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                               for handle, (pointer, length) in sorted(heap.items())
                               if handle not in {item["handle"] for item in saved_allocations}]
            trap_probe = dict(seed=seed, nativeArgs=candidate["nativeArgs"], dataBefore=bytes(input_data).hex(),
                              randomBefore=seed, dataAfter=current.hex(),
                              mapAfter=current[0x0CF2:0x3CF2].hex(),
                              objectHandlesBefore=before[0x4A66:0x4C66].hex(),
                              objectHandlesAfter=current[0x4A66:0x4C66].hex(),
                              randomAfter=struct.unpack_from("<I", current, 0x4FCA)[0],
                              result=cpu.reg_read(UC_X86_REG_AX),
                              newAllocations=new_allocations,
                              allocationsBefore=saved_allocations)
            break
    allocator["next_handle"], allocator["next_pointer"] = saved_next_handle, saved_next_pointer
    if trap_probe is not None:
        break
assert trap_probe is not None, "No seeded native corridor trap case found in 14 captured paths."
result["corridorTrapProbe"] = trap_probe
assert connections and not pending_connections
assert passages and not pending_passages and selectors and not pending_selectors
OUTPUT.parent.mkdir(parents=True, exist_ok=True)
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
assert not pending_special_room_operations
print(json.dumps(dict(level=level, dimensions=[width, height], allocations=len(allocations),
                      stageSha256={name: stage["sha256"] for name, stage in stages.items()},
                      roomPlacements=len(room_placements),
                      roomGeometry=len(room_geometry),
                      corridors=len(corridors),
                      connections=len(connections),
                      passages=len(passages), selectors=len(selectors),
                      floorSelections=len(floor_selections),
                      trapPopulation=len(trap_population),
                      dosCalls=dos_calls, resultSha256=result_digest,
                      specialRoomOperations=len(special_room_operations),
                      output=str(OUTPUT)), indent=2))
