"""Replay native C2 movement from preloaded and cold application-save states."""
import gzip
import hashlib
import json
import runpy
import struct
from contextlib import redirect_stdout
from io import StringIO
from pathlib import Path
from unicorn import UC_HOOK_MEM_WRITE

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SAVE_TRACE = EVIDENCE / "episode-2-application-save-page15-oracle.json"
OUTPUT = EVIDENCE / "episode-2-application-save-movement-oracle.json.gz"

with redirect_stdout(StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
with SAVE_TRACE.open(encoding="utf-8") as stream:
    reload_trace = json.load(stream)
assert reload_trace["episodeTwoExecutableSha256"] == native["SOURCE_HASH"]
data = bytes.fromhex(reload_trace["loadedData"])
cpu, heap, data_base = native["cpu"], native["heap"], native["DATA_BASE"]
cpu.mem_write(data_base, data)
heap.clear()
for allocation in reload_trace["loadedAllocations"]:
    record = bytes.fromhex(allocation["record"])
    handle, pointer = allocation["handle"], allocation["pointer"]
    assert len(record) == allocation["length"] and pointer + len(record) <= 0x10000
    heap[handle] = (pointer, len(record))
    cpu.mem_write(data_base + pointer, record)

native["user_calls"].clear()
native["status_calls"].clear()
native["invoke_transition_action"](1)
after = bytes(cpu.mem_read(data_base, 0x10000))
native_return = cpu.reg_read(native["UC_X86_REG_AX"])
assert native_return == 1 and (after[0x4E23], after[0x4E22]) == (data[0x4E23], data[0x4E22] - 1)
assert not native["status_calls"]

state = {name: after[offset:offset + length].hex()
         for name, (offset, length) in native["MOVEMENT_RANGES"].items()}
calendar_effects = {name: after[offset:offset + length].hex()
                    for name, (offset, length) in native["calendar_effect_ranges"].items()}
game_map = after[0x0CF2:0x3CF2]
result = {
    "sourceSha256": native["SOURCE_HASH"],
    "loadedDataSha256": hashlib.sha256(data).hexdigest(),
    "action": 1,
    "nativeReturn": native_return,
    "stateRanges": {name: list(value) for name, value in native["MOVEMENT_RANGES"].items()},
    "calendarRanges": {name: list(value) for name, value in native["calendar_effect_ranges"].items()},
    "state": state,
    "calendarEffects": calendar_effects,
    "map": game_map.hex(),
    "mapSha256": hashlib.sha256(game_map).hexdigest(),
    "userCalls": native["user_calls"],
    "statusCalls": native["status_calls"],
    "allocations": [
        {"handle": handle, "length": length, "record": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
        for handle, (pointer, length) in sorted(heap.items())
    ],
    "instructionSegment": 5,
    "instructionSha256": hashlib.sha256(native["segments"][5]["original"]).hexdigest(),
    "emulator": "Unicorn UC_MODE_16 executes the original C2 1028 movement dispatcher on the captured native 1098:0e0c post-load data and heap; USER/status calls use the existing bounded native harness.",
    "limitations": ["One northward floor move from the captured page15-imported level-zero save only.",
                    "Other post-load routes, object interactions, connector/cache transitions, scrolling and real Win16 presentation remain unverified."],
}
digest = hashlib.sha256()
digest.update(bytes.fromhex(result["loadedDataSha256"]))
digest.update(struct.pack("<HB", result["action"], result["nativeReturn"]))
for name in native["MOVEMENT_RANGES"]:
    digest.update(bytes.fromhex(state[name]))
for name in native["calendar_effect_ranges"]:
    digest.update(bytes.fromhex(calendar_effects[name]))
digest.update(bytes.fromhex(result["mapSha256"]))
digest.update(json.dumps(result["userCalls"], separators=(",", ":")).encode())
result["resultSha256"] = digest.hexdigest()

# The cold native loader materializes an additional initial-data segment and rebuilds the floor objects.
cold = reload_trace["coldLoad"]
cold_data = bytes.fromhex(cold["loadedData"])
cpu.mem_write(data_base, cold_data)
heap.clear()
for allocation in cold["loadedAllocations"]:
    record = bytes.fromhex(allocation["record"])
    handle, pointer = allocation["handle"], allocation["pointer"]
    assert len(record) == allocation["length"] and pointer + len(record) <= 0x10000
    heap[handle] = (pointer, len(record))
    cpu.mem_write(data_base + pointer, record)
native["global_blocks"].clear()
native["next_global_handle"][:] = [0xA000]
native["next_global_offset"][:] = [0x1000]
native["user_calls"].clear()
native["status_calls"].clear()
connector_random_calls = []
connector_rng_writes = []
random_entry = native["segments"][8]["address"] + 0x031A
def trace_connector_random(cpu, address, size, user):
    if address == random_entry:
        sp = cpu.reg_read(native["UC_X86_REG_SP"])
        return_offset, return_segment = struct.unpack("<HH", cpu.mem_read(data_base + sp, 4))
        segment_index = next(i for i, segment in enumerate(native["segments"])
                             if segment["address"] >> 4 == return_segment)
        connector_random_calls.append({"callerSegmentIndex": segment_index,
                                       "callerOffset": return_offset,
                                       "state": bytes(cpu.mem_read(data_base + 0x4FCA, 4)).hex()})
def trace_connector_rng_write(cpu, access, address, size, value, user):
    target = data_base + 0x4FCA
    if address <= target < address + size:
        cs, ip = cpu.reg_read(native["UC_X86_REG_CS"]), cpu.reg_read(native["UC_X86_REG_IP"])
        segment_index = next(i for i, segment in enumerate(native["segments"])
                             if segment["address"] >> 4 == cs)
        connector_rng_writes.append({"segmentIndex": segment_index, "offset": ip,
                                     "addressOffset": address - data_base,
                                     "size": size, "value": value})
connector_random_hook = cpu.hook_add(native["UC_HOOK_CODE"], trace_connector_random)
connector_rng_write_hook = cpu.hook_add(UC_HOOK_MEM_WRITE, trace_connector_rng_write)
cold_allocator_before = (native["next_handle"], native["next_pointer"])
native["invoke_transition_action"](1)
cpu.hook_del(connector_random_hook)
cpu.hook_del(connector_rng_write_hook)
cold_after = bytes(cpu.mem_read(data_base, 0x10000))
cold_map = cold_after[0x0CF2:0x3CF2]
cold_connector_heap = heap.copy()
cold_connector_global = bytes(cpu.mem_read(0xE0000, 0x10000))
cold_connector_blocks = {handle: block.copy() for handle, block in native["global_blocks"].items()}
cold_allocator_after = (native["next_handle"], native["next_pointer"])
cold_state = {name: cold_after[offset:offset + length].hex()
              for name, (offset, length) in native["MOVEMENT_RANGES"].items()}
cold_state.update({name: cold_after[offset:offset + length].hex() for name, (offset, length) in {
    "level": (0x0096, 2), "levelDimensions": (0x0388, 4), "levelTable": (0x3D96, 0x3F0)
}.items()})
cold_transition = {
    "sourceSha256": native["SOURCE_HASH"],
    "loadedDataSha256": cold["loadedDataSha256"],
    "action": 1,
    "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
    "generationRng": cold_after[0x4FCA:0x4FCE].hex(),
    "generationRandomCalls": connector_random_calls,
    "generationRngWrites": connector_rng_writes,
    "stateRanges": {name: list(value) for name, value in native["MOVEMENT_RANGES"].items()},
    "state": cold_state,
    "map": cold_map.hex(),
    "mapSha256": hashlib.sha256(cold_map).hexdigest(),
    "userCalls": native["user_calls"],
    "statusCalls": native["status_calls"],
    "globalBlocks": [{"handle": handle, "length": block["length"],
                      "bytes": bytes(cpu.mem_read(0xE0000 + block["offset"], block["length"])).hex()}
                     for handle, block in sorted(native["global_blocks"].items())],
    "allocations": [
        {"handle": handle, "length": length,
         "record": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
        for handle, (pointer, length) in sorted(heap.items())
    ],
    "instructionSegment": 5,
    "instructionSha256": hashlib.sha256(native["segments"][5]["original"]).hexdigest(),
    "limitations": ["Cold-start directions 2..8, the connector, ten north-corridor actions, junction probes and the level-two stair approach use the captured variant1 save only.",
                    "Other post-load routes, later cache re-entry, scrolling and real Win16 presentation remain unverified."],
}
assert cold_transition["nativeReturn"] == 1 and cold_after[0x0096:0x0098] == b"\x01\x00"
assert (cold_after[0x4E23], cold_after[0x4E22]) == (51, 39) and not cold_transition["statusCalls"]

cold_level_one_steps = []
for action in [1] * 10:
    native["user_calls"].clear()
    native["invoke_transition_action"](action)
    step_data = bytes(cpu.mem_read(data_base, 0x10000))
    step_map = step_data[0x0CF2:0x3CF2]
    step_state = {name: step_data[offset:offset + length].hex()
                  for name, (offset, length) in native["MOVEMENT_RANGES"].items()}
    cold_level_one_steps.append({"action": action, "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
                                 "state": step_state, "mapSha256": hashlib.sha256(step_map).hexdigest(),
                                 "userCalls": native["user_calls"].copy()})
cold_transition["levelOneSteps"] = cold_level_one_steps
cold_probe_base = bytes(cpu.mem_read(data_base, 0x10000))
cold_probe_global = bytes(cpu.mem_read(0xE0000, 0x10000))
cold_probe_heap = heap.copy()
cold_probe_blocks = {handle: block.copy() for handle, block in native["global_blocks"].items()}
cold_wall_probes = []
for action in range(1, 9):
    cpu.mem_write(data_base, cold_probe_base)
    cpu.mem_write(0xE0000, cold_probe_global)
    heap.clear()
    heap.update(cold_probe_heap)
    native["global_blocks"].clear()
    native["global_blocks"].update({handle: block.copy() for handle, block in cold_probe_blocks.items()})
    native["user_calls"].clear()
    native["status_calls"].clear()
    native["invoke_transition_action"](action)
    probe_after = bytes(cpu.mem_read(data_base, 0x10000))
    probe_map = probe_after[0x0CF2:0x3CF2]
    cold_wall_probes.append({
        "action": action,
        "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
        "state": {name: probe_after[offset:offset + length].hex()
                  for name, (offset, length) in native["MOVEMENT_RANGES"].items()},
        "mapSha256": hashlib.sha256(probe_map).hexdigest(),
        "userCalls": native["user_calls"].copy(),
        "statusCalls": native["status_calls"].copy(),
    })
cold_transition["wallProbes"] = cold_wall_probes
cold_digest = hashlib.sha256()
cold_digest.update(bytes.fromhex(cold_transition["loadedDataSha256"]))
cold_digest.update(struct.pack("<HB", cold_transition["action"], cold_transition["nativeReturn"]))
cold_digest.update(bytes.fromhex(cold_transition["generationRng"]))
cold_digest.update(json.dumps(connector_random_calls, separators=(",", ":")).encode())
cold_digest.update(json.dumps(connector_rng_writes, separators=(",", ":")).encode())
for name in cold_state:
    cold_digest.update(bytes.fromhex(cold_state[name]))
cold_digest.update(bytes.fromhex(cold_transition["mapSha256"]))
cold_digest.update(json.dumps(cold_transition["userCalls"], separators=(",", ":")).encode())
for block in cold_transition["globalBlocks"]:
    cold_digest.update(struct.pack("<HH", block["handle"], block["length"]) + bytes.fromhex(block["bytes"]))
for allocation in cold_transition["allocations"]:
    cold_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + bytes.fromhex(allocation["record"]))
for step in cold_level_one_steps:
    cold_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    for name in native["MOVEMENT_RANGES"]:
        cold_digest.update(bytes.fromhex(step["state"][name]))
    cold_digest.update(bytes.fromhex(step["mapSha256"]))
    cold_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
for probe in cold_wall_probes:
    cold_digest.update(struct.pack("<HB", probe["action"], probe["nativeReturn"]))
    for name in native["MOVEMENT_RANGES"]:
        cold_digest.update(bytes.fromhex(probe["state"][name]))
    cold_digest.update(bytes.fromhex(probe["mapSha256"]))
    cold_digest.update(json.dumps(probe["userCalls"], separators=(",", ":")).encode())
    cold_digest.update(json.dumps(probe["statusCalls"], separators=(",", ":")).encode())
cold_level_two_actions = [8] * 15 + [7] + [8] * 23
cpu.mem_write(data_base, cold_after)
cpu.mem_write(0xE0000, cold_connector_global)
heap.clear()
heap.update(cold_connector_heap)
native["global_blocks"].clear()
native["global_blocks"].update({handle: block.copy() for handle, block in cold_connector_blocks.items()})
cold_level_two_route = []
for action in cold_level_two_actions:
    native["user_calls"].clear()
    native["status_calls"].clear()
    native["invoke_transition_action"](action)
    route_data = bytes(cpu.mem_read(data_base, 0x10000))
    route_map = route_data[0x0CF2:0x3CF2]
    cold_level_two_route.append({
        "action": action,
        "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
        "state": {name: route_data[offset:offset + length].hex()
                  for name, (offset, length) in native["MOVEMENT_RANGES"].items()},
        "generationRng": route_data[0x4FCA:0x4FCE].hex(),
        "mapSha256": hashlib.sha256(route_map).hexdigest(),
        "userCalls": native["user_calls"].copy(),
        "statusCalls": native["status_calls"].copy(),
    })
cold_transition["levelTwoApproach"] = cold_level_two_route
cold_transition["levelTwoConnectorAction"] = 1
cold_route_end = bytes(cpu.mem_read(data_base, 0x10000))
cold_transition["levelTwoApproachEnd"] = {
    "generationRng": cold_route_end[0x4FCA:0x4FCE].hex(),
    "movementRng": cold_route_end[0x4EB2:0x4EB6].hex(),
    "clock": cold_route_end[0x3D0A:0x3D0E].hex(),
}
native["user_calls"].clear()
native["status_calls"].clear()
generation_random_calls = []
random_entry = native["segments"][8]["address"] + 0x031A
def trace_generation_random(cpu, address, size, user):
    if address == random_entry:
        sp = cpu.reg_read(native["UC_X86_REG_SP"])
        return_offset, return_segment = struct.unpack("<HH", cpu.mem_read(data_base + sp, 4))
        segment_index = next(i for i, segment in enumerate(native["segments"])
                             if segment["address"] >> 4 == return_segment)
        generation_random_calls.append({"callerSegmentIndex": segment_index,
                                        "callerOffset": return_offset,
                                        "state": bytes(cpu.mem_read(data_base + 0x4FCA, 4)).hex()})
random_hook = cpu.hook_add(native["UC_HOOK_CODE"], trace_generation_random)
native["invoke_transition_action"](cold_transition["levelTwoConnectorAction"])
cpu.hook_del(random_hook)
cold_level_two_data = bytes(cpu.mem_read(data_base, 0x10000))
cold_level_two_map = cold_level_two_data[0x0CF2:0x3CF2]
cold_transition["levelTwoConnector"] = {
    "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
    "state": {name: cold_level_two_data[offset:offset + length].hex()
              for name, (offset, length) in native["MOVEMENT_RANGES"].items()},
    "level": cold_level_two_data[0x0096:0x0098].hex(),
    "levelDimensions": cold_level_two_data[0x0388:0x038C].hex(),
    "levelTable": cold_level_two_data[0x3D96:0x4186].hex(),
    "map": cold_level_two_map.hex(),
    "mapSha256": hashlib.sha256(cold_level_two_map).hexdigest(),
    "generationRandomCalls": generation_random_calls,
    "userCalls": native["user_calls"].copy(),
    "statusCalls": native["status_calls"].copy(),
    "globalBlocks": [{"handle": handle, "length": block["length"],
                      "bytes": bytes(cpu.mem_read(0xE0000 + block["offset"], block["length"])).hex()}
                     for handle, block in sorted(native["global_blocks"].items())],
    "allocations": [
        {"handle": handle, "length": length,
         "record": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
        for handle, (pointer, length) in sorted(heap.items())
    ],
}
assert cold_route_end[0x4E22:0x4E24] == b"\x01\x0c"
cold_transition["levelTwoConnector"]["routeEndSha256"] = hashlib.sha256(cold_route_end).hexdigest()
cold_digest.update(bytes.fromhex(hashlib.sha256(cold_after).hexdigest()))
for step in cold_level_two_route:
    cold_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    for name in native["MOVEMENT_RANGES"]:
        cold_digest.update(bytes.fromhex(step["state"][name]))
    cold_digest.update(bytes.fromhex(step["generationRng"]))
    cold_digest.update(bytes.fromhex(step["mapSha256"]))
    cold_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    cold_digest.update(json.dumps(step["statusCalls"], separators=(",", ":")).encode())
cold_digest.update(struct.pack("<B", cold_transition["levelTwoConnector"]["nativeReturn"]))
for name in native["MOVEMENT_RANGES"]:
    cold_digest.update(bytes.fromhex(cold_transition["levelTwoConnector"]["state"][name]))
cold_digest.update(bytes.fromhex(cold_transition["levelTwoConnector"]["mapSha256"]))
cold_digest.update(json.dumps(cold_transition["levelTwoConnector"]["userCalls"], separators=(",", ":")).encode())
cold_digest.update(json.dumps(cold_transition["levelTwoConnector"]["statusCalls"], separators=(",", ":")).encode())
cold_digest.update(json.dumps(generation_random_calls, separators=(",", ":")).encode())
cold_digest.update(bytes.fromhex(cold_transition["levelTwoConnector"]["level"]))
cold_digest.update(bytes.fromhex(cold_transition["levelTwoConnector"]["levelDimensions"]))
cold_digest.update(bytes.fromhex(cold_transition["levelTwoConnector"]["levelTable"]))
cold_digest.update(bytes.fromhex(cold_transition["levelTwoConnector"]["routeEndSha256"]))

# Capture the alternate cold connector after the direct-entry trace is complete.
cpu.mem_write(data_base, cold_data)
cpu.mem_write(0xE0000, bytes(0x10000))
heap.clear()
for allocation in cold["loadedAllocations"]:
    record = bytes.fromhex(allocation["record"])
    handle, pointer = allocation["handle"], allocation["pointer"]
    heap[handle] = (pointer, len(record))
    cpu.mem_write(data_base + pointer, record)
native["global_blocks"].clear()
native["next_handle"], native["next_pointer"] = cold_allocator_before
native["next_global_handle"][:] = [0xA000]
native["next_global_offset"][:] = [0x1000]
native["user_calls"].clear()
native["status_calls"].clear()
native["invoke_transition_action"](5)
walk_step_data = bytes(cpu.mem_read(data_base, 0x10000))
walk_step_map = walk_step_data[0x0CF2:0x3CF2]
walk_step = {
    "action": 5,
    "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
    "state": {name: walk_step_data[offset:offset + length].hex()
              for name, (offset, length) in native["MOVEMENT_RANGES"].items()},
    "map": walk_step_map.hex(),
    "mapSha256": hashlib.sha256(walk_step_map).hexdigest(),
    "userCalls": native["user_calls"].copy(),
    "statusCalls": native["status_calls"].copy(),
}
assert walk_step["nativeReturn"] == 1 and (walk_step_data[0x4E23], walk_step_data[0x4E22]) == (20, 1)
native["user_calls"].clear()
native["status_calls"].clear()
native["invoke_transition_action"](1)
walk_transition_data = bytes(cpu.mem_read(data_base, 0x10000))
walk_transition_map = walk_transition_data[0x0CF2:0x3CF2]
walk_transition = {
    "action": 1,
    "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
    "state": {name: walk_transition_data[offset:offset + length].hex()
              for name, (offset, length) in native["MOVEMENT_RANGES"].items()},
    "level": walk_transition_data[0x0096:0x0098].hex(),
    "levelDimensions": walk_transition_data[0x0388:0x038C].hex(),
    "levelTable": walk_transition_data[0x3D96:0x4186].hex(),
    "map": walk_transition_map.hex(),
    "mapSha256": hashlib.sha256(walk_transition_map).hexdigest(),
    "userCalls": native["user_calls"].copy(),
    "statusCalls": native["status_calls"].copy(),
    "globalBlocks": [{"handle": handle, "length": block["length"],
                      "bytes": bytes(cpu.mem_read(0xE0000 + block["offset"], block["length"])).hex()}
                     for handle, block in sorted(native["global_blocks"].items())],
    "allocations": [
        {"handle": handle, "length": length,
         "record": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
        for handle, (pointer, length) in sorted(heap.items())
    ],
}
assert walk_transition["nativeReturn"] == 1 and walk_transition_data[0x0096:0x0098] == b"\x01\x00"
cold_transition["walkedConnector"] = {"step": walk_step, "transition": walk_transition}
cold_digest.update(struct.pack("<HB", walk_step["action"], walk_step["nativeReturn"]))
for name in native["MOVEMENT_RANGES"]:
    cold_digest.update(bytes.fromhex(walk_step["state"][name]))
cold_digest.update(bytes.fromhex(walk_step["mapSha256"]))
cold_digest.update(json.dumps(walk_step["userCalls"], separators=(",", ":")).encode())
cold_digest.update(json.dumps(walk_step["statusCalls"], separators=(",", ":")).encode())
cold_digest.update(struct.pack("<HB", walk_transition["action"], walk_transition["nativeReturn"]))
for name in native["MOVEMENT_RANGES"]:
    cold_digest.update(bytes.fromhex(walk_transition["state"][name]))
cold_digest.update(bytes.fromhex(walk_transition["mapSha256"]))
cold_digest.update(json.dumps(walk_transition["userCalls"], separators=(",", ":")).encode())
cold_digest.update(json.dumps(walk_transition["statusCalls"], separators=(",", ":")).encode())
cold_digest.update(bytes.fromhex(walk_transition["level"]))
cold_digest.update(bytes.fromhex(walk_transition["levelDimensions"]))
cold_digest.update(bytes.fromhex(walk_transition["levelTable"]))
for block in walk_transition["globalBlocks"]:
    cold_digest.update(struct.pack("<HH", block["handle"], block["length"]) + bytes.fromhex(block["bytes"]))
for allocation in walk_transition["allocations"]:
    cold_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + bytes.fromhex(allocation["record"]))

# Probe every non-stair direction independently from the exact cold loader state.
cold_start_probes = []
for action in range(2, 9):
    cpu.mem_write(data_base, cold_data)
    cpu.mem_write(0xE0000, bytes(0x10000))
    heap.clear()
    for allocation in cold["loadedAllocations"]:
        record = bytes.fromhex(allocation["record"])
        handle, pointer = allocation["handle"], allocation["pointer"]
        heap[handle] = (pointer, len(record))
        cpu.mem_write(data_base + pointer, record)
    native["global_blocks"].clear()
    native["next_handle"], native["next_pointer"] = cold_allocator_before
    native["next_global_handle"][:] = [0xA000]
    native["next_global_offset"][:] = [0x1000]
    native["user_calls"].clear()
    native["status_calls"].clear()
    native["invoke_transition_action"](action)
    probe_data = bytes(cpu.mem_read(data_base, 0x10000))
    probe_map = probe_data[0x0CF2:0x3CF2]
    probe = {
        "action": action,
        "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
        "position": {"x": probe_data[0x4E23], "y": probe_data[0x4E22]},
        "state": {name: probe_data[offset:offset + length].hex()
                  for name, (offset, length) in native["MOVEMENT_RANGES"].items()},
        "map": probe_map.hex(),
        "mapSha256": hashlib.sha256(probe_map).hexdigest(),
        "userCalls": native["user_calls"].copy(),
        "statusCalls": native["status_calls"].copy(),
    }
    cold_start_probes.append(probe)
    cold_digest.update(struct.pack("<HB", action, probe["nativeReturn"]))
    cold_digest.update(bytes((probe["position"]["x"], probe["position"]["y"])))
    for name in native["MOVEMENT_RANGES"]:
        cold_digest.update(bytes.fromhex(probe["state"][name]))
    cold_digest.update(bytes.fromhex(probe["mapSha256"]))
    cold_digest.update(json.dumps(probe["userCalls"], separators=(",", ":")).encode())
    cold_digest.update(json.dumps(probe["statusCalls"], separators=(",", ":")).encode())
cold_transition["startActionProbes"] = cold_start_probes

# Capture both diagonal approaches to the same cold-start stair.
alternate_connector_routes = []
alternate_connector_digest = hashlib.sha256()
for first_action, entry_action in ((4, 8), (6, 2)):
    cpu.mem_write(data_base, cold_data)
    cpu.mem_write(0xE0000, bytes(0x10000))
    heap.clear()
    for allocation in cold["loadedAllocations"]:
        record = bytes.fromhex(allocation["record"])
        handle, pointer = allocation["handle"], allocation["pointer"]
        heap[handle] = (pointer, len(record))
        cpu.mem_write(data_base + pointer, record)
    native["global_blocks"].clear()
    native["next_handle"], native["next_pointer"] = cold_allocator_before
    native["next_global_handle"][:] = [0xA000]
    native["next_global_offset"][:] = [0x1000]
    native["user_calls"].clear()
    native["status_calls"].clear()
    native["invoke_transition_action"](first_action)
    first_data = bytes(cpu.mem_read(data_base, 0x10000))
    first_probe = next(probe for probe in cold_start_probes if probe["action"] == first_action)
    assert first_data[0x0CF2:0x3CF2] == bytes.fromhex(first_probe["map"])
    for name, (offset, length) in native["MOVEMENT_RANGES"].items():
        assert first_data[offset:offset + length].hex() == first_probe["state"][name]
    native["user_calls"].clear()
    native["status_calls"].clear()
    native["invoke_transition_action"](entry_action)
    route_data = bytes(cpu.mem_read(data_base, 0x10000))
    route_map = route_data[0x0CF2:0x3CF2]
    transition = {
        "action": entry_action,
        "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
        "state": {name: route_data[offset:offset + length].hex()
                  for name, (offset, length) in native["MOVEMENT_RANGES"].items()},
        "level": route_data[0x0096:0x0098].hex(),
        "levelDimensions": route_data[0x0388:0x038C].hex(),
        "levelTable": route_data[0x3D96:0x4186].hex(),
        "map": route_map.hex(),
        "mapSha256": hashlib.sha256(route_map).hexdigest(),
        "userCalls": native["user_calls"].copy(),
        "statusCalls": native["status_calls"].copy(),
        "globalBlocks": [{"handle": handle, "length": block["length"],
                          "bytes": bytes(cpu.mem_read(0xE0000 + block["offset"], block["length"])).hex()}
                         for handle, block in sorted(native["global_blocks"].items())],
        "allocations": [
            {"handle": handle, "length": length,
             "record": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
            for handle, (pointer, length) in sorted(heap.items())
        ],
    }
    assert transition["nativeReturn"] == 1 and route_data[0x0096:0x0098] == b"\x01\x00"
    route = {"firstAction": first_action, "transition": transition}
    alternate_connector_routes.append(route)
    alternate_connector_digest.update(struct.pack("<HHB", first_action, entry_action, transition["nativeReturn"]))
    for name in native["MOVEMENT_RANGES"]:
        alternate_connector_digest.update(bytes.fromhex(transition["state"][name]))
    alternate_connector_digest.update(bytes.fromhex(transition["mapSha256"]))
    alternate_connector_digest.update(json.dumps(transition["userCalls"], separators=(",", ":")).encode())
    alternate_connector_digest.update(json.dumps(transition["statusCalls"], separators=(",", ":")).encode())
    alternate_connector_digest.update(bytes.fromhex(transition["level"]))
    alternate_connector_digest.update(bytes.fromhex(transition["levelDimensions"]))
    alternate_connector_digest.update(bytes.fromhex(transition["levelTable"]))
    for block in transition["globalBlocks"]:
        alternate_connector_digest.update(struct.pack("<HH", block["handle"], block["length"]) + bytes.fromhex(block["bytes"]))
    for allocation in transition["allocations"]:
        alternate_connector_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + bytes.fromhex(allocation["record"]))
cold_transition["alternateConnectorRoutes"] = alternate_connector_routes
cold_transition["alternateConnectorRoutesSha256"] = alternate_connector_digest.hexdigest()

# Capture the unobstructed south passage from the cold-start stair.
cpu.mem_write(data_base, cold_data)
cpu.mem_write(0xE0000, bytes(0x10000))
heap.clear()
for allocation in cold["loadedAllocations"]:
    record = bytes.fromhex(allocation["record"])
    handle, pointer = allocation["handle"], allocation["pointer"]
    heap[handle] = (pointer, len(record))
    cpu.mem_write(data_base + pointer, record)
native["global_blocks"].clear()
native["next_handle"], native["next_pointer"] = cold_allocator_before
native["next_global_handle"][:] = [0xA000]
native["next_global_offset"][:] = [0x1000]
cold_floor_steps = []
cold_floor_digest = hashlib.sha256()
for index in range(16):
    native["user_calls"].clear()
    native["status_calls"].clear()
    native["invoke_transition_action"](5)
    step_data = bytes(cpu.mem_read(data_base, 0x10000))
    step_map = step_data[0x0CF2:0x3CF2]
    step = {
        "action": 5,
        "nativeReturn": cpu.reg_read(native["UC_X86_REG_AX"]),
        "state": {name: step_data[offset:offset + length].hex()
                  for name, (offset, length) in native["MOVEMENT_RANGES"].items()},
        "map": step_map.hex(),
        "mapSha256": hashlib.sha256(step_map).hexdigest(),
        "userCalls": native["user_calls"].copy(),
        "statusCalls": native["status_calls"].copy(),
    }
    cold_floor_steps.append(step)
    cold_floor_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    for name in native["MOVEMENT_RANGES"]:
        cold_floor_digest.update(bytes.fromhex(step["state"][name]))
    cold_floor_digest.update(bytes.fromhex(step["mapSha256"]))
    cold_floor_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    cold_floor_digest.update(json.dumps(step["statusCalls"], separators=(",", ":")).encode())
    if index < 15:
        assert step["nativeReturn"] == 1 and step_data[0x4E22:0x4E24] == bytes((index + 1, 20))
    else:
        assert step["nativeReturn"] == 0 and step_data[0x4E22:0x4E24] == bytes((15, 20))
cold_transition["southFloorPath"] = {
    "steps": cold_floor_steps,
    "allocations": [
        {"handle": handle, "length": length,
         "record": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
        for handle, (pointer, length) in sorted(heap.items())
    ],
    "resultSha256": cold_floor_digest.hexdigest(),
}
cold_transition["resultSha256"] = cold_digest.hexdigest()
result["coldStart"] = cold_transition
with gzip.open(OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(result, stream, indent=2)
    stream.write("\n")
print(json.dumps({"nativeReturn": native_return, "positionYX": [after[0x4E22], after[0x4E23]],
                  "mapSha256": result["mapSha256"], "resultSha256": result["resultSha256"],
                  "coldStartLevel": int.from_bytes(cold_after[0x0096:0x0098], "little"),
                  "coldStartPositionYX": [cold_after[0x4E22], cold_after[0x4E23]],
                  "coldStartMapSha256": cold_transition["mapSha256"],
                  "coldStartResultSha256": cold_transition["resultSha256"],
                  "output": str(OUTPUT)}, indent=2))
