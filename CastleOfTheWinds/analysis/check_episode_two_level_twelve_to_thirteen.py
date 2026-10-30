"""Capture a native level-twelve stair route and its level-thirteen descent."""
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
SOURCE = EVIDENCE / "episode-2-level-twelve-first-move-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twelve-to-thirteen-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))["native"]
source_bytes = SOURCE.read_bytes()
source = json.loads(gzip.decompress(source_bytes))
state = source["continuation3"]["state"]
data = bytearray.fromhex(state["dataSegment"])
# A synthetic strong character separates route reachability from the captured three-HP test state.
struct.pack_into("<HH", data, 0x4e02, 100, 100)
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
cpu.mem_write(base, bytes(data))
globals_["heap"].clear()
globals_["global_blocks"].clear()
for allocation in state["allocations"]:
    handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    globals_["heap"][handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
for allocation in state["globalAllocations"]:
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    globals_["global_blocks"][allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
globals_["next_handle"] = state["nextHandle"]
globals_["next_pointer"] = state["nextPointer"]
globals_["next_global_handle"][0] = state["nextGlobalHandle"]
globals_["next_global_offset"][0] = state["nextGlobalOffset"]
globals_["next_global_segment"][0] = state["nextGlobalSegment"]
route_source = native["capture"]()

actions = [4, 5, 6, 6, *([5] * 7), 4, 6, *([5] * 8), 4, 6, 6, 7, 7, *([8] * 4), *([1] * 9)]
steps = []
for index, action in enumerate(actions):
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    native_return = cpu.reg_read(native["UC_X86_REG_AX"])
    result = native["capture"]()
    result_data = bytes.fromhex(result["dataSegment"])
    position = (result_data[0x4e23], result_data[0x4e22])
    if native_return != 1 or result_data[0x4fce] == 4:
        raise AssertionError(f"Native level-twelve route stopped at action {index + 1}: {position}, return {native_return}.")
    steps.append(dict(action=action, nativeReturn=native_return, trace=trace, state=result))
final_data = bytes.fromhex(steps[-1]["state"]["dataSegment"])
if len(actions) != 39 or (final_data[0x4e23], final_data[0x4e22]) != (16, 45):
    raise AssertionError("Captured level-twelve route no longer ends on the recorded down stair.")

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
    stair_trace = native["stop_transition_trace"]()
    cpu.hook_del(generation_hook)
    cpu.hook_del(output_hook)
stair_return = cpu.reg_read(native["UC_X86_REG_AX"])
result = native["capture"]()
result_data = bytes.fromhex(result["dataSegment"])
level = struct.unpack_from("<H", result_data, 0x0096)[0]
if stair_return != 1 or level != 13 or (result_data[0x4e23], result_data[0x4e22]) != (59, 32):
    raise AssertionError(f"Native captured down stair no longer reaches level 13: level {level}, position {(result_data[0x4e23], result_data[0x4e22])}.")
fixture = dict(
    sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
    nativeSourceSha256=native["native"]["SOURCE_HASH"],
    sourceStateSha256=state["sha256"],
    syntheticPlayerHealth=100,
    routeActions=actions,
    routeSource=route_source,
    steps=steps,
    generationStages=generation_stages,
    stair=dict(action=10, nativeReturn=stair_return, trace=stair_trace, state=result),
    limits=[
        "Starts from the captured level-twelve north/east/north/north continuation with synthetic player health 100/100; the fixture RNG advances normally.",
        "Captures one native 39-move route to the recorded down stair and the resulting level-thirteen constructor output.",
        "Does not imply general recovery of player damage, supplies or other level-twelve routes.",
    ],
)
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      steps=len(steps), stairStateSha256=result["sha256"], level=level,
                      position=[result_data[0x4e23], result_data[0x4e22]],
                      handlerCalls=len(stair_trace["handlerCalls"]), randomCalls=len(stair_trace["randomCalls"]),
                      generationStages=list(generation_stages)), indent=2))
