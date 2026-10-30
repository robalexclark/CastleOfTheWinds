"""Capture CASTLE2's level-ten down stair and native level-eleven construction."""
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
SOURCE = EVIDENCE / "episode-2-level-seven-transition-episode-2.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-eleven-transition-oracle.json.gz"

with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))

native = harness["native"]
globals_ = native["globals_"]
cpu, base = native["cpu"], native["base"]
for name in ("stage_captures", "container_calls", "item_property_calls", "special_room_stages",
             "special_room_dispatcher_stages", "special_room_placement_calls", "special_room_creature_calls"):
    native[name][11] = {} if name in ("stage_captures", "special_room_dispatcher_stages") else []
transition = json.loads(gzip.decompress(SOURCE.read_bytes()))
source_state = transition["level10Descent"]["state"]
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
stair = 0x3da2 + 10 * 36 + 2 * 4
x, y = data[stair], data[stair + 1]
if data[0x0cf2 + (x * 64 + y) * 3] != 0x13:
    raise RuntimeError("Captured C2 level-ten down stair no longer matches its map cell.")
data = bytearray(data)
data[0x4e22], data[0x4e23] = x, y
cpu.mem_write(base, bytes(data))
source_state = native["capture"]()
generation_stages = {}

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
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    trace = native["stop_transition_trace"]()
    cpu.hook_del(generation_hook)
    cpu.hook_del(output_hook)
result_state = native["capture"]()
result_data = bytes.fromhex(result_state["dataSegment"])
if struct.unpack_from("<H", result_data, 0x0096)[0] != 11 or struct.unpack_from("<HH", result_data, 0x0388) != (64, 64):
    raise RuntimeError("Native level-ten down stair did not construct a 64x64 level-eleven floor.")

result = dict(sourceSha256=transition["sourceSha256"], sourceFixtureSha256=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
              positionedSource=source_state, generationStages=generation_stages, trace=trace, state=result_state,
              populationStages=native["stage_captures"][11], containerCalls=native["container_calls"][11],
              itemPropertyCalls=native["item_property_calls"][11], itemSelections=native["item_selections"],
              specialRoomStages=native["special_room_stages"][11],
              specialRoomDispatcherStages=native["special_room_dispatcher_stages"][11],
              specialRoomPlacementCalls=native["special_room_placement_calls"][11],
              specialRoomCreatureCalls=native["special_room_creature_calls"][11],
              resultSha256=result_state["sha256"], limits=["The fixture sets the player on the recorded level-ten stair.",
              "The level-eleven stair traversal and constructor are one native state and seed."])
payload = json.dumps(result, separators=(",", ":")).encode()
OUTPUT.write_bytes(gzip.compress(payload, compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=result["resultSha256"], level=11,
                      actorCount=sum(1 for allocation in result_state["allocations"]
                                     if len(bytes.fromhex(allocation["hex"])) >= 38 and
                                     bytes.fromhex(allocation["hex"])[1] < 139))))
