"""Capture CASTLE2's level-eleven down stair and native level-twelve construction."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_CS, UC_X86_REG_IP, UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-eleven-transition-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twelve-transition-oracle.json.gz"

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))

native = harness["native"]
globals_ = native["globals_"]
cpu, base = native["cpu"], native["base"]
for name in ("stage_captures", "container_calls", "item_property_calls", "special_room_stages",
             "special_room_dispatcher_stages", "special_room_placement_calls", "special_room_creature_calls"):
    native[name][12] = {} if name in ("stage_captures", "special_room_dispatcher_stages") else []
transition = json.loads(gzip.decompress(SOURCE.read_bytes()))
source_state = transition["state"]
data = bytes.fromhex(source_state["dataSegment"])
cpu.mem_write(base, data)
globals_["heap"].clear()
globals_["global_blocks"].clear()
for allocation in source_state["allocations"]:
    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    globals_["heap"][handle] = pointer, len(raw)
    cpu.mem_write(base + pointer, raw)
for allocation in source_state["globalAllocations"]:
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    globals_["global_blocks"][allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
globals_["next_handle"], globals_["next_pointer"] = source_state["nextHandle"], source_state["nextPointer"]
globals_["next_global_handle"][0] = source_state["nextGlobalHandle"]
globals_["next_global_offset"][0] = source_state["nextGlobalOffset"]
globals_["next_global_segment"][0] = source_state["nextGlobalSegment"]

# Entering the recorded stair is equivalent to arriving at it after walking the level.
stair = 0x3da2 + 11 * 36 + 2 * 4
x, y = data[stair], data[stair + 1]
if data[0x0cf2 + (x * 64 + y) * 3] != 0x13:
    raise RuntimeError("Captured C2 level-eleven down stair no longer matches its map cell.")
data = bytearray(data)
data[0x4e22], data[0x4e23] = x, y
cpu.mem_write(base, bytes(data))
source_state = native["capture"]()
generation_stages = {}
room_call_inputs = []
room_call_outputs = []
room_item_factory_calls = []
pending_room_returns = []
pending_room_items = {}

def capture_generation_stage(uc, address, _size, _user):
    offset = address - native["segments"][7]["address"]
    if offset not in (0x0c6c, 0x0a10):
        return
    stage_data = bytes(uc.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(uc.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    generation_stages["input" if offset == 0x0c6c else "output"] = dict(
        dataSegment=stage_data.hex(), allocations=allocations,
        nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"])

generation_hook = cpu.hook_add(UC_HOOK_CODE, capture_generation_stage,
    begin=native["segments"][7]["address"] + 0x0c6c,
    end=native["segments"][7]["address"] + 0x0c6c)
output_hook = cpu.hook_add(UC_HOOK_CODE, capture_generation_stage,
    begin=native["segments"][7]["address"] + 0x0a10,
    end=native["segments"][7]["address"] + 0x0a10)

def capture_room_call(uc, _address, _size, _user):
    sp = uc.reg_read(UC_X86_REG_SP)
    words = struct.unpack("<8H", uc.mem_read(base + sp, 16))
    current = bytes(uc.mem_read(base, 0x10000))
    if struct.unpack_from("<H", current, 0x0096)[0] != 12:
        return
    allocations = [(handle, bytes(uc.mem_read(base + pointer, length)))
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    digest = hashlib.sha256()
    digest.update(current[:0x6000])
    for handle, record in allocations:
        digest.update(struct.pack("<HH", handle, len(record)))
        digest.update(record)
    room_call_inputs.append(dict(returnIp=words[0], returnCs=words[1], arguments=list(words[2:]),
        random=struct.unpack_from("<I", current, 0x4fca)[0], nextHandle=globals_["next_handle"],
        nextPointer=globals_["next_pointer"], recordCount=len(allocations), logicalSha256=digest.hexdigest(),
        data=current.hex(), allocations=[dict(handle=handle, length=len(record), hex=record.hex())
                                         for handle, record in allocations]))
    pending_room_returns.append(words[0])

room_hook = cpu.hook_add(UC_HOOK_CODE, capture_room_call,
    begin=native["segments"][7]["address"] + 0x21c4,
    end=native["segments"][7]["address"] + 0x21c4)

def capture_room_return(uc, address, _size, _user):
    offset = address - native["segments"][7]["address"]
    if not pending_room_returns or offset != pending_room_returns[0]:
        return
    current = bytes(uc.mem_read(base, 0x10000))
    allocations = [(handle, bytes(uc.mem_read(base + pointer, length)))
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    digest = hashlib.sha256(); digest.update(current[:0x6000])
    for handle, record in allocations:
        digest.update(struct.pack("<HH", handle, len(record))); digest.update(record)
    room_call_outputs.append(dict(returnIp=offset, random=struct.unpack_from("<I", current, 0x4fca)[0],
        nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
        recordCount=len(allocations), logicalSha256=digest.hexdigest(), data=current.hex(),
        allocations=[dict(handle=handle, length=len(record), hex=record.hex()) for handle, record in allocations]))
    pending_room_returns.pop(0)

room_return_hook = cpu.hook_add(UC_HOOK_CODE, capture_room_return,
    begin=native["segments"][7]["address"],
    end=native["segments"][7]["address"] + len(native["segments"][7]["original"]) - 1)

item_factory_segment = next(segment for segment in native["segments"]
                            if segment["original"][0x07c0:0x07c5] == bytes.fromhex("1e58904555"))

def capture_room_item_factory(uc, address, _size, _user):
    if address != item_factory_segment["address"] + 0x07c0:
        return
    sp = uc.reg_read(UC_X86_REG_SP)
    words = struct.unpack("<6H", uc.mem_read(base + sp, 12))
    current = bytes(uc.mem_read(base, 0x10000))
    if struct.unpack_from("<H", current, 0x0096)[0] != 12 or words[0] not in (0x2615, 0x2687):
        return
    call = dict(returnIp=words[0], arguments=list(words[2:]),
                randomBefore=struct.unpack_from("<I", current, 0x4fca)[0],
                nextHandle=globals_["next_handle"],
                handlesBefore=sorted(globals_["heap"]), allocationsBefore=len(globals_["heap"]))
    room_item_factory_calls.append(call)
    pending_room_items.setdefault(words[0], []).append(call)

def capture_room_item_return(uc, address, _size, _user):
    if uc.reg_read(UC_X86_REG_CS) != native["segments"][7]["address"] >> 4:
        return
    offset = address - native["segments"][7]["address"]
    calls = pending_room_items.get(offset)
    if not calls:
        return
    call = calls.pop()
    if not calls:
        del pending_room_items[offset]
    current = bytes(uc.mem_read(base, 0x10000))
    call.update(result=uc.reg_read(native["UC_X86_REG_AX"]),
                randomAfter=struct.unpack_from("<I", current, 0x4fca)[0],
                nextHandle=globals_["next_handle"],
                newAllocations=[dict(handle=handle, length=length,
                                     hex=bytes(uc.mem_read(base + pointer, length)).hex())
                                for handle, (pointer, length) in sorted(globals_["heap"].items())
                                if handle not in call["handlesBefore"]])
    call.pop("handlesBefore")

item_factory_hook = cpu.hook_add(UC_HOOK_CODE, capture_room_item_factory,
    begin=item_factory_segment["address"] + 0x07c0,
    end=item_factory_segment["address"] + 0x07c0)
room_item_return_hook = cpu.hook_add(UC_HOOK_CODE, capture_room_item_return,
    begin=native["segments"][7]["address"],
    end=native["segments"][7]["address"] + len(native["segments"][7]["original"]) - 1)
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    trace = native["stop_transition_trace"]()
    cpu.hook_del(generation_hook)
    cpu.hook_del(output_hook)
    cpu.hook_del(room_hook)
    cpu.hook_del(room_return_hook)
    cpu.hook_del(item_factory_hook)
    cpu.hook_del(room_item_return_hook)
result_state = native["capture"]()
result_data = bytes.fromhex(result_state["dataSegment"])
if struct.unpack_from("<H", result_data, 0x0096)[0] != 12 or struct.unpack_from("<HH", result_data, 0x0388) != (64, 64):
    raise RuntimeError("Native level-eleven down stair did not construct a 64x64 level-twelve floor.")

result = dict(sourceSha256=transition["sourceSha256"], sourceFixtureSha256=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
              positionedSource=source_state, generationStages=generation_stages, trace=trace, state=result_state,
              populationStages=native["stage_captures"][12], containerCalls=native["container_calls"][12],
              itemPropertyCalls=native["item_property_calls"][12], itemSelections=native["item_selections"],
              specialRoomStages=native["special_room_stages"][12],
              specialRoomDispatcherStages=native["special_room_dispatcher_stages"][12],
              specialRoomPlacementCalls=native["special_room_placement_calls"][12],
              specialRoomCreatureCalls=native["special_room_creature_calls"][12],
              roomCallInputs=room_call_inputs,
              roomCallOutputs=room_call_outputs,
              roomItemFactoryCalls=room_item_factory_calls,
              resultSha256=result_state["sha256"], limits=["The fixture sets the player on the recorded level-eleven stair.",
              "The level-twelve stair traversal and constructor are one native state and seed."])
actor_count = sum(1 for allocation in result_state["allocations"]
                  if len(bytes.fromhex(allocation["hex"])) >= 38 and
                  bytes.fromhex(allocation["hex"])[1] < 139)
if (actor_count != 56 or len(room_call_inputs) != 4 or len(room_call_outputs) != 4 or
        len(room_item_factory_calls) != 2 or pending_room_items or
        len(trace["randomCalls"]) != 582 or
        (room_call_inputs[0]["random"], room_call_inputs[0]["nextHandle"], room_call_inputs[0]["recordCount"]) !=
        (0x5fd6568c, 0x6608, 8) or
        (room_call_outputs[0]["random"], room_call_outputs[0]["nextHandle"]) != (0x921b1fd2, 0x660c) or
        (room_call_inputs[1]["returnIp"], room_call_inputs[1]["random"],
         room_call_inputs[1]["nextHandle"], room_call_inputs[1]["recordCount"]) !=
        (0x0e3b, 0x762b929c, 0x662a, 23) or
        (room_call_outputs[1]["random"], room_call_outputs[1]["nextHandle"]) != (0xa33e587b, 0x662e)):
    raise RuntimeError("Native level-twelve constructor trace is missing its captured actors, room calls, or RNG sequence.")
payload = json.dumps(result, separators=(",", ":")).encode()
OUTPUT.write_bytes(gzip.compress(payload, compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=result["resultSha256"], level=12,
                      actorCount=actor_count)))
