"""Capture action10 from the native level-nineteen down stair reached by the recorded route."""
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
OUTPUT = EVIDENCE / "episode-2-level-nineteen-to-twenty-oracle.json.gz"
RETURN_OUTPUT = EVIDENCE / "episode-2-level-twenty-arrival-action9-oracle.json.gz"
REPEAT_OUTPUT = EVIDENCE / "episode-2-level-twenty-arrival-action9-repeat-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    route = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_nineteen_down_stair_route.py"))
native, harness = route["native"], route["harness"]
cpu, base = native["cpu"], native["base"]
globals_ = native["globals_"]
source = native["capture"]()
if struct.unpack_from("<H", bytes.fromhex(source["dataSegment"]), 0x0096)[0] != 19:
    raise AssertionError("The route generator did not leave the player on level nineteen.")
minimum_sp = [0x10000]
def track_stack(uc, _address, _size, _user):
    minimum_sp[0] = min(minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))
hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    trace = native["stop_transition_trace"]()
    cpu.hook_del(hook)
result = native["capture"]()
down_native_return = cpu.reg_read(native["UC_X86_REG_AX"])
down_reusable_blocks = harness["reusable_local_blocks"].copy()
data = bytes.fromhex(result["dataSegment"])
level = struct.unpack_from("<H", data, 0x0096)[0]
if level != 20:
    raise AssertionError(f"The recorded level-nineteen down stair reached level {level}, not level 20.")
descriptor = 0x3DA2 + level * 36
up_y, up_x = struct.unpack_from("<BB", data, descriptor)
if (data[0x4E22], data[0x4E23]) != (up_y, up_x) or data[0x0CF2 + (up_y * 64 + up_x) * 3] != 0x12:
    raise AssertionError("Native level-twenty arrival is no longer on its recorded level-nineteen up stair.")
return_minimum_sp = [0x10000]
def track_return_stack(uc, _address, _size, _user):
    return_minimum_sp[0] = min(return_minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))
return_hook = cpu.hook_add(UC_HOOK_CODE, track_return_stack)
# The synthetic LocalAlloc shim places level-twenty constructor temporaries at the
# top of DS. Compact logical allocations before the second action so its native
# stack has the same safe gap used by the movement oracles.
return_source_data = bytearray(data)
cpu.mem_write(base, bytes(return_source_data))
globals_["heap"].clear()
pointer = 0xD000
for allocation in sorted(result["allocations"], key=lambda item: item["handle"]):
    handle = allocation["handle"]
    record = bytes.fromhex(allocation["hex"])
    struct.pack_into("<H", return_source_data, handle, pointer)
    cpu.mem_write(base + handle, struct.pack("<H", pointer))
    globals_["heap"][handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
    pointer += (len(record) + 15) & ~15
if pointer > 0x10000:
    raise AssertionError(f"Compacted level-twenty allocations exceed the native data segment: {pointer:#x}.")
globals_["global_blocks"].clear()
for allocation in result["globalAllocations"]:
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    globals_["global_blocks"][allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
globals_["next_handle"], globals_["next_pointer"] = result["nextHandle"], pointer
globals_["next_global_handle"][0] = result["nextGlobalHandle"]
globals_["next_global_offset"][0] = result["nextGlobalOffset"]
globals_["next_global_segment"][0] = result["nextGlobalSegment"]
harness["reusable_local_blocks"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](9)
finally:
    return_trace = native["stop_transition_trace"]()
    cpu.hook_del(return_hook)
return_result = native["capture"]()
return_level = struct.unpack_from("<H", bytes.fromhex(return_result["dataSegment"]), 0x0096)[0]
if return_level != 20:
    raise AssertionError(f"Native level-twenty occupied-stair action9 unexpectedly left for level {return_level}.")
fixture = dict(routeFixtureSha256=hashlib.sha256((EVIDENCE / "episode-2-level-nineteen-down-stair-route-oracle.json.gz").read_bytes()).hexdigest(),
               action=10, nativeSourceSha256=native["native"]["SOURCE_HASH"],
               source=source, reusableLocalBlocksBefore=down_reusable_blocks,
               nativeReturn=down_native_return, trace=trace,
               minimumStackPointer=minimum_sp[0], result=result,
               reusableLocalBlocksAfter=down_reusable_blocks,
               limits=["Captures only action10 from the route's first recorded level-nineteen down stair.",
                       "Other level-nineteen routes/seeds and level-twenty actions are not covered."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
return_fixture = dict(sourceFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      nativeSourceSha256=native["native"]["SOURCE_HASH"], action=9,
                      source=result, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                      trace=return_trace, minimumStackPointer=return_minimum_sp[0],
                      result=return_result,
                      limits=["Captures action9 from the level-twenty arrival stair occupied by the Horned Devil.",
                              "The captured stair collision and resulting actor pass do not establish other level-twenty states."])
RETURN_OUTPUT.write_bytes(gzip.compress(json.dumps(return_fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
repeat_source_data = bytearray.fromhex(return_result["dataSegment"])
cpu.mem_write(base, bytes(repeat_source_data))
globals_["heap"].clear()
pointer = 0xD000
for allocation in sorted(return_result["allocations"], key=lambda item: item["handle"]):
    handle = allocation["handle"]
    record = bytes.fromhex(allocation["hex"])
    struct.pack_into("<H", repeat_source_data, handle, pointer)
    cpu.mem_write(base + handle, struct.pack("<H", pointer))
    globals_["heap"][handle] = pointer, len(record)
    cpu.mem_write(base + pointer, record)
    pointer += (len(record) + 15) & ~15
if pointer > 0x10000:
    raise AssertionError(f"Compacted repeated-action allocations exceed DS:ffff: {pointer:#x}.")
globals_["global_blocks"].clear()
for allocation in return_result["globalAllocations"]:
    block = {key: allocation[key] for key in ("offset", "length", "segment")}
    globals_["global_blocks"][allocation["handle"]] = block
    cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
globals_["next_handle"], globals_["next_pointer"] = return_result["nextHandle"], pointer
globals_["next_global_handle"][0] = return_result["nextGlobalHandle"]
globals_["next_global_offset"][0] = return_result["nextGlobalOffset"]
globals_["next_global_segment"][0] = return_result["nextGlobalSegment"]
harness["reusable_local_blocks"].clear()
repeat_minimum_sp = [0x10000]
def track_repeat_stack(uc, _address, _size, _user):
    repeat_minimum_sp[0] = min(repeat_minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))
repeat_hook = cpu.hook_add(UC_HOOK_CODE, track_repeat_stack)
native["start_transition_trace"]()
try:
    native["invoke_player_action"] (9)
finally:
    repeat_trace = native["stop_transition_trace"]()
    cpu.hook_del(repeat_hook)
repeat_result = native["capture"]()
repeat_fixture = dict(sourceFixtureSha256=hashlib.sha256(RETURN_OUTPUT.read_bytes()).hexdigest(),
    nativeSourceSha256=native["native"]["SOURCE_HASH"], action=9,
    source=return_result, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
    trace=repeat_trace, minimumStackPointer=repeat_minimum_sp[0], result=repeat_result,
    limits=["Captures a second action9 from the captured first arrival-collision result.",
            "Other level-twenty source states and stair actions remain unverified."])
REPEAT_OUTPUT.write_bytes(gzip.compress(json.dumps(repeat_fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      returnOutput=str(RETURN_OUTPUT), returnCompressedSha256=hashlib.sha256(RETURN_OUTPUT.read_bytes()).hexdigest(),
                      repeatOutput=str(REPEAT_OUTPUT), repeatCompressedSha256=hashlib.sha256(REPEAT_OUTPUT.read_bytes()).hexdigest(),
                      sourceLevel=19, destinationLevel=level, nativeReturn=fixture["nativeReturn"],
                      action9Level=return_level, action9Message=return_result["statusCalls"][-1][1] if return_result["statusCalls"] else None,
                      trace={key: len(value) if isinstance(value, list) else value for key, value in trace.items()},
                      stack=minimum_sp[0], sourceAllocations=len(source["allocations"]),
                      destinationAllocations=len(result["allocations"])), indent=2))
