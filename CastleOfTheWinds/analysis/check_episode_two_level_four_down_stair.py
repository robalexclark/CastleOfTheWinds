"""Capture the native level-four route continuation and descent to level five."""
import argparse
import contextlib
import datetime
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE, UC_HOOK_INTR, UC_HOOK_MEM_WRITE
from unicorn.x86_const import UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-generated-level-four-tile18-route-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-level-four-down-stair-oracle.json.gz"
PARENT_SHA256 = "ddd5c77b22c213ffcce688e3ff746c14f7132a51dc82d1025345468ae74ede4a"
parser = argparse.ArgumentParser()
parser.add_argument("--dos-date", default="2026-10-25")
parser.add_argument("--dos-time", default="10:41:03.40")
args = parser.parse_args()
dos_date = datetime.date.fromisoformat(args.dos_date)
dos_time = datetime.datetime.strptime(args.dos_time, "%H:%M:%S.%f").time()
if hashlib.sha256(PARENT.read_bytes()).hexdigest() != PARENT_SHA256:
    raise RuntimeError("Pinned level-four route fixture changed")

protected = [EVIDENCE / name for name in (
    "episode-2-floor-object-movement-oracle.json.gz",
    "episode-2-generated-kind22-trapdoor-oracle.json.gz",
    "episode-2-generated-level-transition-oracle.json.gz",
    "episode-2-generated-teleport-scroll-oracle.json.gz")]
saved = {path: path.read_bytes() for path in protected if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        parent = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_four_tile18_route.py"))
finally:
    for path, raw in saved.items(): path.write_bytes(raw)
native = parent["native"]
cpu, base, heap = native["native"]["cpu"], native["native"]["DATA_BASE"], native["native"]["heap"]
runtime = native["native"]["hook"].__globals__
source = parent["arrival"]
data = bytes.fromhex(source["dataSegment"])
if struct.unpack_from("<H", data, 0x96)[0] != 4:
    raise RuntimeError("Pinned constructor no longer creates level four")

def restore(snapshot):
    raw = bytes.fromhex(snapshot["dataSegment"])
    cpu.mem_write(base, raw)
    heap.clear()
    for allocation in snapshot["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", raw, handle)[0]
        heap[handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    runtime["next_handle"], runtime["next_pointer"] = snapshot["nextHandle"], snapshot["nextPointer"]

def snapshot():
    raw = bytes(cpu.mem_read(base, 0x10000))
    return dict(dataSegment=raw.hex(), allocations=[dict(handle=h, length=n,
        hex=bytes(cpu.mem_read(base + p, n)).hex()) for h, (p, n) in sorted(heap.items())],
        nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])

def globals_snapshot():
    return [dict(handle=h, **block, hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"],
        block["length"])).hex()) for h, block in sorted(runtime["global_blocks"].items())]

restore(source)
# Continue from the exact native tile18 endpoint, before its Search action.
tile18 = bytes.fromhex(parent["steps"][-1]["output"]["dataSegment"])
if (tile18[0x4e23], tile18[0x4e22]) != (10, 23):
    raise RuntimeError("Pinned route no longer ends at tile18 (10,23)")
restore(parent["steps"][-1]["output"])
actions = [3, 4, 4] + [5] * 9 + [4] + [2] * 10 + [3] + [2] * 4 + [3] * 10 + [4, 5, 5]
steps = []
for action in actions:
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    handlers, branches, random_calls = native["invoke_with_handler_trace"](action)
    output = snapshot()
    raw = bytes.fromhex(output["dataSegment"])
    steps.append(dict(action=action, nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        position=[raw[0x4e23], raw[0x4e22]], output=output,
        globalAllocations=globals_snapshot(), statusCalls=runtime["status_calls"].copy(),
        handlerCalls=handlers, branchCalls=branches, randomCalls=random_calls))

if len(steps) != 41 or steps[-1]["position"] != [40, 24]:
    raise RuntimeError(f"Continuation missed expected down-stair coordinate: {steps[-1]['position']}")
stair_source = steps[-1]["output"]
stair_data = bytes.fromhex(stair_source["dataSegment"])
if stair_data[0x0cf2 + (24 * 64 + 40) * 3] != 0x13:
    raise RuntimeError("Native level-four route endpoint is not the down-stair tile")

segments = native["segments"]
player_action_segment = segments[5]
world_segment = segments[7]
builder_segment = world_segment
constructor_events = []
creature_calls = []
pending_creature_calls = {}
cave_bear_pointer = None
cave_bear_clock_writes = []
def capture_constructor(uc, address, _size, _user):
    global cave_bear_pointer
    current_cs = uc.reg_read(UC_X86_REG_CS)
    current_ip = uc.reg_read(native["native"]["UC_X86_REG_IP"])
    completed = pending_creature_calls.pop((current_cs, current_ip), None)
    if completed is not None:
        completed.update(result=uc.reg_read(native["native"]["UC_X86_REG_AX"]), randomAfter=struct.unpack_from(
            "<I", uc.mem_read(base + 0x4fca, 4))[0])
        handle = completed["result"]
        if handle in heap:
            pointer, length = heap[handle]
            completed["record"] = bytes(uc.mem_read(base + pointer, length)).hex()
            if handle == 0x6234:
                cave_bear_pointer = pointer
    if address == segments[16]["address"] + 0x1d06:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_ip, return_cs, mode, species, group, x, y = struct.unpack(
            "<7H", uc.mem_read(base + sp, 14))
        call = dict(mode=mode, species=species, group=group, x=x, y=y,
                    randomBefore=struct.unpack_from("<I", uc.mem_read(base + 0x4fca, 4))[0])
        creature_calls.append(call)
        pending_creature_calls[(return_cs, return_ip)] = call
    offset = address - builder_segment["address"]
    names = {0x0c6c: "1038:0c6c entry", 0x0ca9: "1038:0ca9 generation entry", 0x1048: "1038:0c6c return"}
    if offset in names:
        event = snapshot()
        event.update(instruction=names[offset], globalAllocations=globals_snapshot())
        constructor_events.append(event)

hook = cpu.hook_add(UC_HOOK_CODE, capture_constructor)
def capture_cave_bear_clock_write(uc, _access, address, size, value, _user):
    if cave_bear_pointer is None or address >= base + cave_bear_pointer + 18 or address + size <= base + cave_bear_pointer + 14:
        return
    cs = uc.reg_read(UC_X86_REG_CS)
    ip = uc.reg_read(native["native"]["UC_X86_REG_IP"])
    segment_index = next(index for index, segment in enumerate(segments) if segment["address"] >> 4 == cs)
    cave_bear_clock_writes.append(dict(segmentIndex=segment_index, offset=ip,
        recordOffset=address - (base + cave_bear_pointer), size=size,
        old=bytes(uc.mem_read(address, size)).hex(), value=value.to_bytes(size, "little").hex()))
clock_write_hook = cpu.hook_add(UC_HOOK_MEM_WRITE, capture_cave_bear_clock_write)
def clock_interrupt(uc, interrupt, _):
    if interrupt != 0x21:
        return
    function = uc.reg_read(native["native"]["UC_X86_REG_AX"]) >> 8
    if function == 0x2a:
        uc.reg_write(native["native"]["UC_X86_REG_AX"],
            0x2a00 | (dos_date.weekday() + 1) % 7)
        uc.reg_write(native["native"]["UC_X86_REG_CX"], dos_date.year)
        uc.reg_write(native["native"]["UC_X86_REG_DX"], dos_date.month << 8 | dos_date.day)
    elif function == 0x2c:
        uc.reg_write(native["native"]["UC_X86_REG_CX"], dos_time.hour << 8 | dos_time.minute)
        uc.reg_write(native["native"]["UC_X86_REG_DX"], dos_time.second << 8 | dos_time.microsecond // 10000)
    else:
        raise RuntimeError(f"Unexpected DOS function during level-five entry: {function:02x}")
clock_hook = cpu.hook_add(UC_HOOK_INTR, clock_interrupt)
runtime["user_calls"].clear(); runtime["status_calls"].clear()
native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
stack = 0xff00
world_selector = world_segment["address"] >> 4
cpu.mem_write(base + stack, struct.pack("<HHH", 0x2f00, world_selector, 10))
for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                        (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xfe00), (UC_X86_REG_SP, stack)):
    cpu.reg_write(register, value)
cpu.emu_start(player_action_segment["address"], 0, count=60_000_000)
cpu.hook_del(clock_hook)
cpu.hook_del(clock_write_hook)
cpu.hook_del(hook)
if not cave_bear_clock_writes:
    raise RuntimeError("Native level-five arrival did not expose the Cave Bear clock write.")
clock_writer = cave_bear_clock_writes[-1]
clock_writer_segment = segments[clock_writer["segmentIndex"]]
clock_writer_start = max(0, clock_writer["offset"] - 8)
clock_writer_length = min(24, len(clock_writer_segment["original"]) - clock_writer_start)
clock_writer_slice = dict(segmentIndex=clock_writer["segmentIndex"], offset=clock_writer_start,
    length=clock_writer_length, sha256=hashlib.sha256(
        clock_writer_segment["original"][clock_writer_start:clock_writer_start + clock_writer_length]).hexdigest())
final = snapshot()
stopped = dict(cs=cpu.reg_read(native["UC_X86_REG_CS"]), ip=cpu.reg_read(native["UC_X86_REG_IP"]),
    sp=cpu.reg_read(UC_X86_REG_SP))
final_data = bytes.fromhex(final["dataSegment"])
if struct.unpack_from("<H", final_data, 0x96)[0] != 5:
    raise RuntimeError("Native level-four down stair did not enter level-five generation")
register_names = ("AX", "BX", "CX", "DX", "SI", "DI", "BP")
registers_at_stop = {name: cpu.reg_read(native["native"][f"UC_X86_REG_{name}"]) for name in register_names}
connection_retry = None
if (stopped["cs"], stopped["ip"]) == (world_selector, 0x1316):
    bp = registers_at_stop["BP"]
    room_record, direction, room_width, room_height, origin_x, origin_y = struct.unpack_from("<6H", final_data, bp + 6)
    if room_record == 0:
        if direction in (0, 4):
            candidates = [(origin_x + offset, origin_y - 1 if direction == 0 else origin_y + room_height)
                          for offset in range(1, room_width)]
        elif direction in (2, 6):
            candidates = [(origin_x + room_width if direction == 2 else origin_x - 1, origin_y + offset)
                          for offset in range(1, room_height)]
        else:
            candidates = []
        cells = [dict(x=x, y=y, tile=final_data[0x0cf2 + (y * 64 + x) * 3]
                      if 0 <= x < 64 and 0 <= y < 64 else None) for x, y in candidates]
        connection_retry = dict(direction=direction, roomWidth=room_width, roomHeight=room_height,
            origin=[origin_x, origin_y], candidateCells=cells,
            everyCandidateOccupied=bool(cells) and all(cell["tile"] not in (None, 0) for cell in cells))
transition = dict(action=10, dosDateTime=[args.dos_date, args.dos_time],
    axAtStop=cpu.reg_read(native["native"]["UC_X86_REG_AX"]), stoppedAt=stopped,
    registersAtStop=registers_at_stop, connectionRetry=connection_retry,
    **final, globalAllocations=globals_snapshot(), statusCalls=runtime["status_calls"].copy(),
    userCalls=runtime["user_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
    branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy(),
    constructorEvents=constructor_events, creatureCalls=creature_calls,
    caveBearClockWrites=cave_bear_clock_writes)
# Continue one native action from the exact post-arrival state through the normal dispatcher.
arrival_state = snapshot()
runtime["user_calls"].clear(); runtime["status_calls"].clear()
native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
move_stack = 0xf000
cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, 5))
for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                        (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
    cpu.reg_write(register, value)
cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
    raise RuntimeError("Native level-five follow-up did not return through the player action dispatcher")
followup_raw = bytes(cpu.mem_read(base, 0x10000))
followup = dict(action=5, **snapshot(), position=[followup_raw[0x4e23], followup_raw[0x4e22]],
    statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
    branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy())
second_followup_state = snapshot()
runtime["user_calls"].clear(); runtime["status_calls"].clear()
native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, 5))
for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                        (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
    cpu.reg_write(register, value)
cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
    raise RuntimeError("Native level-five second follow-up did not return through the player action dispatcher")
second_raw = bytes(cpu.mem_read(base, 0x10000))
second_followup = dict(action=5, **snapshot(), position=[second_raw[0x4e23], second_raw[0x4e22]],
    statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
    branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy())
third_source = snapshot()
runtime["user_calls"].clear(); runtime["status_calls"].clear()
native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, 5))
for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                        (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
    cpu.reg_write(register, value)
cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
    raise RuntimeError("Native level-five third follow-up did not return through the player action dispatcher")
third_raw = bytes(cpu.mem_read(base, 0x10000))
third_followup = dict(action=5, **snapshot(), position=[third_raw[0x4e23], third_raw[0x4e22]],
    statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
    branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy())
fourth_source = snapshot()
runtime["user_calls"].clear(); runtime["status_calls"].clear()
native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, 5))
for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                        (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
    cpu.reg_write(register, value)
cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
    raise RuntimeError("Native level-five fourth follow-up did not return through the player action dispatcher")
fourth_raw = bytes(cpu.mem_read(base, 0x10000))
fourth_followup = dict(action=5, **snapshot(), position=[fourth_raw[0x4e23], fourth_raw[0x4e22]],
    statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
    branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy())
fifth_source = snapshot()
runtime["user_calls"].clear(); runtime["status_calls"].clear()
native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, 5))
for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                        (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
    cpu.reg_write(register, value)
cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
    raise RuntimeError("Native level-five fifth follow-up did not return through the player action dispatcher")
fifth_raw = bytes(cpu.mem_read(base, 0x10000))
fifth_followup = dict(action=5, **snapshot(), position=[fifth_raw[0x4e23], fifth_raw[0x4e22]],
    statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
    branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy())
fifth_frontier_source = snapshot()
fifth_frontier = []
for action in range(1, 9):
    restore(fifth_frontier_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native level-five frontier action {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
seventh_frontier_source = next(state for state in fifth_frontier if state["action"] == 7)
seventh_frontier = []
for action in range(1, 9):
    restore(seventh_frontier_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native level-five second frontier action {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    seventh_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
arrow_miss = None
for seed in range(1, 257):
    restore(fifth_frontier_source)
    cpu.mem_write(base + 0x4fca, struct.pack("<I", seed))
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, 2))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError("Native level-five arrow probe did not return through the player action dispatcher")
    calls = runtime["status_calls"].copy()
    if any("arrow" in call[1].lower() and "miss" in call[1].lower() for call in calls):
        frontier_raw = bytes(cpu.mem_read(base, 0x10000))
        arrow_miss = dict(seed=seed, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
            statusCalls=calls, handlerCalls=native["handler_calls"].copy(),
            branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy())
        break
if arrow_miss is None:
    raise RuntimeError("Native level-five Bandit arrow miss was not found in the first 256 seeds")
arrow_miss_frontier = []
for action in range(1, 9):
    restore(arrow_miss)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native level-five arrow-miss frontier action {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    arrow_miss_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
fifth_action_three_source = next(state for state in fifth_frontier if state["action"] == 3)
fifth_action_three_frontier = []
for action in range(1, 9):
    restore(fifth_action_three_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native live level-five continuation action {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_action_three_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
fifth_action_one_source = next(state for state in fifth_frontier if state["action"] == 1)
fifth_action_one_frontier = []
for action in range(1, 9):
    restore(fifth_action_one_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native live level-five action-one continuation {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_action_one_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
fifth_action_one_three_source = next(state for state in fifth_action_one_frontier if state["action"] == 3)
fifth_action_one_three_frontier = []
for action in range(1, 9):
    restore(fifth_action_one_three_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native live level-five action-one/action-three continuation {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_action_one_three_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
fifth_action_one_four_source = next(state for state in fifth_action_one_frontier if state["action"] == 4)
fifth_action_one_four_frontier = []
for action in range(1, 9):
    restore(fifth_action_one_four_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native live level-five action-one/action-four continuation {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_action_one_four_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
fifth_action_one_four_three_source = next(state for state in fifth_action_one_four_frontier if state["action"] == 3)
fifth_action_one_four_three_frontier = []
for action in range(1, 9):
    restore(fifth_action_one_four_three_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native live level-five action-one/action-four/action-three continuation {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_action_one_four_three_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
fifth_action_one_four_seven_source = next(state for state in fifth_action_one_four_frontier if state["action"] == 7)
fifth_action_one_four_seven_frontier = []
for action in range(1, 9):
    restore(fifth_action_one_four_seven_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native live level-five action-one/action-four/action-seven continuation {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_action_one_four_seven_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
fifth_action_one_four_eight_source = next(state for state in fifth_action_one_four_frontier if state["action"] == 8)
fifth_action_one_four_eight_frontier = []
for action in range(1, 9):
    restore(fifth_action_one_four_eight_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native live level-five action-one/action-four/action-eight continuation {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_action_one_four_eight_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
fifth_action_one_four_eight_source = next(state for state in fifth_action_one_four_eight_frontier if state["action"] == 8)
fifth_action_one_four_eight_eight_frontier = []
for action in range(1, 9):
    restore(fifth_action_one_four_eight_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native live level-five action-one/action-four/action-eight/action-eight continuation {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_action_one_four_eight_eight_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
fifth_action_one_four_eight_one_source = next(state for state in fifth_action_one_four_eight_eight_frontier if state["action"] == 1)
fifth_action_one_four_eight_one_frontier = []
for action in range(1, 9):
    restore(fifth_action_one_four_eight_one_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native live level-five action-one/action-four/action-eight/action-eight/action-one continuation {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_action_one_four_eight_one_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
fifth_action_one_four_eight_eight_source = next(state for state in fifth_action_one_four_eight_eight_frontier if state["action"] == 7)
fifth_action_one_four_eight_eight_seven_frontier = []
for action in range(1, 9):
    restore(fifth_action_one_four_eight_eight_source)
    runtime["user_calls"].clear(); runtime["status_calls"].clear()
    native["handler_calls"].clear(); native["branch_calls"].clear(); native["random_calls"].clear()
    cpu.mem_write(base + move_stack, struct.pack("<HHH", 0x2f00, world_selector, action))
    for register, value in ((UC_X86_REG_CS, player_action_segment["address"] >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xef00), (UC_X86_REG_SP, move_stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(player_action_segment["address"], 0, count=10_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(native["native"]["UC_X86_REG_IP"])) != (world_selector, 0x2f00):
        raise RuntimeError(f"Native live level-five action-one/action-four/action-eight/action-eight/action-seven continuation {action} did not return through the player action dispatcher")
    frontier_raw = bytes(cpu.mem_read(base, 0x10000))
    fifth_action_one_four_eight_eight_seven_frontier.append(dict(action=action, **snapshot(), position=[frontier_raw[0x4e23], frontier_raw[0x4e22]],
        statusCalls=runtime["status_calls"].copy(), handlerCalls=native["handler_calls"].copy(),
        branchCalls=native["branch_calls"].copy(), randomCalls=native["random_calls"].copy()))
restore(fifth_frontier_source)
restore(fifth_source)
restore(fourth_source)
restore(third_source)
restore(second_followup_state)
restore(arrival_state)
result = dict(sourceSha256=parent["SOURCE_HASH"], parentFixtureSha256=PARENT_SHA256,
    parentResultSha256=parent["result"]["resultSha256"], source=source,
    routeSource=parent["steps"][-1]["output"], actions=actions, steps=steps,
    stairSource=stair_source, transition=transition, followup=followup, secondFollowup=second_followup,
    thirdFollowup=third_followup, fourthFollowup=fourth_followup, fifthFollowup=fifth_followup,
    fifthFrontier=fifth_frontier, seventhFrontier=seventh_frontier, arrowMiss=arrow_miss,
    arrowMissFrontier=arrow_miss_frontier, fifthActionThreeFrontier=fifth_action_three_frontier,
    fifthActionOneFrontier=fifth_action_one_frontier,
    fifthActionOneThreeFrontier=fifth_action_one_three_frontier,
    fifthActionOneFourFrontier=fifth_action_one_four_frontier,
    fifthActionOneFourThreeFrontier=fifth_action_one_four_three_frontier,
    fifthActionOneFourSevenFrontier=fifth_action_one_four_seven_frontier,
    fifthActionOneFourEightFrontier=fifth_action_one_four_eight_frontier,
    fifthActionOneFourEightOneFrontier=fifth_action_one_four_eight_one_frontier,
    fifthActionOneFourEightEightFrontier=fifth_action_one_four_eight_eight_frontier,
    fifthActionOneFourEightEightSevenFrontier=fifth_action_one_four_eight_eight_seven_frontier,
    instructionSlices={"movement": parent["result"]["instructionSlices"]["playerMovement"],
        "playerActionDispatcher": dict(segmentIndex=segments.index(player_action_segment), offset=0, length=0x80,
            sha256=hashlib.sha256(player_action_segment["original"][:0x80]).hexdigest()),
        "levelLoader": dict(segmentIndex=segments.index(world_segment), offset=0x0bf6, length=0x60,
            sha256=hashlib.sha256(world_segment["original"][0x0bf6:0x0c56]).hexdigest()),
        "roomConnection": dict(segmentIndex=segments.index(world_segment), offset=0x1130, length=0x21e,
            sha256=hashlib.sha256(world_segment["original"][0x1130:0x134e]).hexdigest()),
        "levelFiveCreaturePopulation": dict(segmentIndex=segments.index(world_segment), offset=0x1edc, length=0x47,
            sha256=hashlib.sha256(world_segment["original"][0x1edc:0x1f23]).hexdigest()),
        "randomCreatureCreation": dict(segmentIndex=segments.index(segments[16]), offset=0x1d06, length=0x94,
            sha256=hashlib.sha256(segments[16]["original"][0x1d06:0x1d9a]).hexdigest()),
        "randomCreaturePlacement": dict(segmentIndex=segments.index(segments[16]), offset=0x1d9a, length=0x55,
            sha256=hashlib.sha256(segments[16]["original"][0x1d9a:0x1def]).hexdigest()),
        "caveBearClockWriter": clock_writer_slice},
    limitations=["One exact native level-four arrival and tile18 route endpoint, followed by this 41-action continuation and the full player-action dispatcher.",
                 "The native dispatcher sentinel and constructor-return hook are both reached; C# matches this seed’s constructor and final stair-action state. This does not establish equivalence for other source states or clock-derived seeds.",
                 "A deterministic seed sweep from the exact fifth-move frontier captures the first native Bandit arrow miss at seed 11.",
                 "All eight actions from the seeded arrow-miss state are captured independently.",
                 "All eight actions from the live action-three result of that frontier are captured independently.",
                 "All eight actions from the surviving live action-one result of that frontier are captured independently.",
                 "All eight actions from the surviving action-three result of that action-one frontier are captured independently.",
                 "All eight actions from the surviving action-four result of that action-one frontier are captured independently.",
                 "All eight actions from the surviving action-three result of that action-one/action-four frontier are captured independently.",
                 "All eight actions from the surviving action-seven result of that action-one/action-four frontier are captured independently.",
                 "All eight actions from the surviving action-eight result of that action-one/action-four frontier are captured independently.",
                 "All eight actions from the surviving action-one result of that action-one/action-four/action-eight frontier are captured independently.",
                 "All eight actions from the surviving action-eight result of that action-one/action-four/action-eight frontier are captured independently.",
                 "All eight actions from the surviving action-seven result of that action-one/action-four/action-eight/action-eight frontier are captured independently.",
                 "Other level-four source states and uncaptured level-five actions are not covered."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(actions=len(steps), endpoint=steps[-1]["position"],
    dosDateTime=transition["dosDateTime"], seed=f"0x{struct.unpack_from('<I', final_data, 0x4f48 + 5 * 4)[0]:08x}",
    level=struct.unpack_from("<H", final_data, 0x96)[0], records=len(transition["allocations"]),
    nextHandle=f"0x{transition['nextHandle']:04x}", constructorEvents=[e["instruction"] for e in constructor_events],
    returnedToDispatcherSentinel=(stopped == dict(cs=world_selector, ip=0x2f00, sp=0xff06)),
    stoppedAt=stopped, resultSha256=result["resultSha256"],
    compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest()), indent=2))
