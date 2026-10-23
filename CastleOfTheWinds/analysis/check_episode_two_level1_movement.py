"""Trace native ordinary movement from the fresh mode0 level1 connector entry."""
import gzip
import hashlib
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-level1-movement-oracle.json.gz"
RETURN_OUTPUT = EVIDENCE / "episode-2-level1-return-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
TRANSITION_HASH = "dd42eb5db63130926ce8abf6167e67742fcfd149299631277f3d20bdaa50b812"

n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
cpu, heap = n["cpu"], n["heap"]
assert hashlib.sha256(n["source" ]).hexdigest() == SOURCE_HASH
assert n["transition_result"]["resultSha256"] == TRANSITION_HASH


def reset_level_one():
    cpu.mem_write(n["DATA_BASE"], n["level_one_probe_data"])
    heap.clear()
    heap.update(n["level_one_probe_heap"])
    for handle, (pointer, length) in heap.items():
        cpu.mem_write(n["DATA_BASE"] + pointer, n["level_one_probe_records"][handle])
    n["next_handle"], n["next_pointer"] = n["level_one_probe_next_handle"], n["level_one_probe_next_pointer"]
    n["user_calls"].clear()


reset_level_one()

steps = []
movement_ranges = n["MOVEMENT_RANGES"]
for _ in range(10):
    n["user_calls"].clear()
    n["invoke_transition_action"](1)
    data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
    steps.append({
        "action": 1,
        "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
        "state": {name: data[offset:offset + length].hex() for name, (offset, length) in movement_ranges.items()},
        "mapSha256": hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
        "userCalls": n["user_calls"].copy(),
    })

assert [step["nativeReturn"] for step in steps] == [1] * 9 + [0]
assert [bytes.fromhex(step["state"]["focusAndHistory"])[0] for step in steps] == list(range(38, 29, -1)) + [30]
assert len(heap) == 43

digest = hashlib.sha256()
digest.update(bytes.fromhex(TRANSITION_HASH))
for step in steps:
    digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    for name in movement_ranges:
        digest.update(bytes.fromhex(step["state"][name]))
    digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    digest.update(bytes.fromhex(step["mapSha256"]))

result = {
    "sourceSha256": SOURCE_HASH,
    "transitionResultSha256": TRANSITION_HASH,
    "steps": steps,
    "resultSha256": digest.hexdigest(),
    "instructionSlices": n["transition_instruction_slices"],
    "emulator": "Unicorn UC_MODE_16 executes native CASTLE2 1028:0000 from the captured mode0 level1 connector result; USER presentation calls and movable-memory allocations are bounded shims.",
    "limitations": ["One northbound ordinary-movement path from the level1 start, ending at its native blocked tile.",
                    "Other level1 object events, off-route terrain classes, later level transitions and imported mode1 movement are not covered."],
}
with gzip.open(OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(result, stream, indent=2)
    stream.write("\n")
print(json.dumps({"steps": len(steps), "moved": sum(step["nativeReturn"] == 1 for step in steps),
                  "resultSha256": result["resultSha256"], "finalPosition": steps[-1]["state"]["focusAndHistory"],
                  "output": str(OUTPUT)}, indent=2))


# Re-enter the fixed level-zero world from its level-one stair.
reset_level_one()
return_ranges = dict(movement_ranges)
return_ranges.update({"level": (0x0096, 2), "levelDimensions": (0x0388, 4)})
return_actions = [1, 5]
return_steps = []
for action in return_actions:
    n["user_calls"].clear()
    n["invoke_transition_action"](action)
    data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
    return_steps.append({
        "action": action,
        "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
        "state": {name: data[offset:offset + length].hex() for name, (offset, length) in return_ranges.items()},
        "mapSha256": hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
        "userCalls": n["user_calls"].copy(),
    })

return_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
return_map = return_data[0x0CF2:0x0CF2 + 0x3000]
return_allocations = [dict(handle=handle, length=length,
                           hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                      for handle, (pointer, length) in sorted(heap.items())]
assert [step["nativeReturn"] for step in return_steps] == [1, 1]
assert return_data[0x0096:0x0098] == b"\0\0" and return_data[0x0388:0x038C] == b"0\x000\x00"
assert return_data[0x4E22:0x4E26] == b"\0\x14\x27\x33" and len(return_allocations) == 76

return_digest = hashlib.sha256()
return_digest.update(bytes.fromhex(TRANSITION_HASH))
for step in return_steps:
    return_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    for name in return_ranges:
        return_digest.update(bytes.fromhex(step["state"][name]))
    return_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    return_digest.update(bytes.fromhex(step["mapSha256"]))
return_digest.update(return_map)
for allocation in return_allocations:
    raw = bytes.fromhex(allocation["hex"])
    return_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)

return_result = {
    "sourceSha256": SOURCE_HASH,
    "transitionResultSha256": TRANSITION_HASH,
    "actions": return_actions,
    "steps": return_steps,
    "map": return_map.hex(),
    "mapSha256": hashlib.sha256(return_map).hexdigest(),
    "dataSegment": return_data.hex(),
    "allocations": return_allocations,
    "instructionSlices": n["transition_instruction_slices"],
    "resultSha256": return_digest.hexdigest(),
    "emulator": "Unicorn UC_MODE_16; original CASTLE2 level1 movement and fixed level-zero return execute after the captured mode0 connector entry; USER presentation calls and movable-memory allocations are bounded shims.",
    "limitations": ["One fresh mode0 return/reentry cycle and one return from that reentered level1; imported mode1 return and other level transitions remain unrecovered."],
}

# Walk south from the returned connector, then descend through it again.
repeat_ranges = dict(movement_ranges)
repeat_ranges.update({"level": (0x0096, 2), "levelDimensions": (0x0388, 4), "levelTable": (0x3D96, 0x3F0)})
repeat_actions = [5, 1]
repeat_steps = []
for action in repeat_actions:
    n["user_calls"].clear()
    n["invoke_transition_action"](action)
    data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
    repeat_steps.append({
        "action": action,
        "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
        "state": {name: data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
        "mapSha256": hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
        "userCalls": n["user_calls"].copy(),
    })

assert [step["nativeReturn"] for step in repeat_steps] == [1, 1]
repeat_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
repeat_map = repeat_data[0x0CF2:0x0CF2 + 0x3000]
repeat_allocations = [dict(handle=handle, length=length,
                           hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())]
assert repeat_data[0x0096:0x0098] == b"\x01\x00" and repeat_data[0x0388:0x038C] == b"\x28\x00\x40\x00"
assert repeat_data[0x4E22:0x4E26] == b"\x27\x33\x00\x14" and len(repeat_allocations) == 78
repeat_digest = hashlib.sha256()
repeat_digest.update(bytes.fromhex(return_result["resultSha256"]))
for step in repeat_steps:
    repeat_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    for name in repeat_ranges:
        repeat_digest.update(bytes.fromhex(step["state"][name]))
    repeat_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    repeat_digest.update(bytes.fromhex(step["mapSha256"]))
repeat_digest.update(repeat_map)
for allocation in repeat_allocations:
    raw = bytes.fromhex(allocation["hex"])
    repeat_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["repeatDescent"] = {
    "actions": repeat_actions,
    "steps": repeat_steps,
    "map": repeat_map.hex(),
    "mapSha256": hashlib.sha256(repeat_map).hexdigest(),
    "dataSegment": repeat_data.hex(),
    "allocations": repeat_allocations,
    "resultSha256": repeat_digest.hexdigest(),
    "limitations": ["One north/south return and repeat-entry cycle from the captured fresh mode0 level1 connector route."],
}

# Return once more from the reentered level-one stair.
second_return_actions = [1, 5]
second_return_steps = []
for action in second_return_actions:
    n["user_calls"].clear()
    n["invoke_transition_action"](action)
    data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
    second_return_steps.append({
        "action": action,
        "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
        "state": {name: data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
        "mapSha256": hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
        "userCalls": n["user_calls"].copy(),
    })

second_return_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
second_return_map = second_return_data[0x0CF2:0x0CF2 + 0x3000]
second_return_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                            for handle, (pointer, length) in sorted(heap.items())]
assert [step["nativeReturn"] for step in second_return_steps] == [1, 1]
assert second_return_data[0x0096:0x0098] == b"\0\0" and second_return_data[0x0388:0x038C] == b"0\x000\x00"
assert second_return_data[0x4E22:0x4E26] == b"\0\x14\x27\x33" and len(second_return_allocations) == 111
assert hashlib.sha256(second_return_map).hexdigest() == "8d6a57f1a12b2549f872b8c4293a761cd3d54c3c37b8b9353332808586df47a2"
second_return_digest = hashlib.sha256(bytes.fromhex(return_result["repeatDescent"]["resultSha256"]))
for step in second_return_steps:
    second_return_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    for name in repeat_ranges:
        second_return_digest.update(bytes.fromhex(step["state"][name]))
    second_return_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    second_return_digest.update(bytes.fromhex(step["mapSha256"]))
second_return_digest.update(second_return_map)
for allocation in second_return_allocations:
    raw = bytes.fromhex(allocation["hex"])
    second_return_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["secondReturn"] = {
    "actions": second_return_actions,
    "steps": second_return_steps,
    "map": second_return_map.hex(),
    "mapSha256": hashlib.sha256(second_return_map).hexdigest(),
    "dataSegment": second_return_data.hex(),
    "allocations": second_return_allocations,
    "resultSha256": second_return_digest.hexdigest(),
    "limitations": ["One return from the captured repeated-entry level1 stair; other return paths remain unrecovered."],
}

# Capture the ordinary step up to the next stair, but leave the following descent guarded.
n["user_calls"].clear()
n["invoke_transition_action"](5)
approach_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
approach_step = {
    "action": 5,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: approach_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(approach_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert approach_step["nativeReturn"] == 1 and approach_data[0x4E22:0x4E24] == b"\x01\x14"
assert approach_step["mapSha256"] == return_result["secondReturn"]["mapSha256"] and len(heap) == 111
approach_digest = hashlib.sha256(bytes.fromhex(return_result["secondReturn"]["resultSha256"]))
approach_digest.update(struct.pack("<HB", approach_step["action"], approach_step["nativeReturn"]))
for name in repeat_ranges:
    approach_digest.update(bytes.fromhex(approach_step["state"][name]))
approach_digest.update(json.dumps(approach_step["userCalls"], separators=(",", ":")).encode())
approach_digest.update(bytes.fromhex(approach_step["mapSha256"]))
return_result["nextDescentApproach"] = {"step": approach_step, "resultSha256": approach_digest.hexdigest()}

# Descend from the repeated-return connector after capturing its south approach.
n["user_calls"].clear()
n["invoke_transition_action"](1)
third_descent_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
third_descent_map = third_descent_data[0x0CF2:0x0CF2 + 0x3000]
third_descent_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                            for handle, (pointer, length) in sorted(heap.items())]
third_descent_step = {
    "action": 1,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: third_descent_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(third_descent_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert third_descent_step["nativeReturn"] == 1
assert third_descent_data[0x0096:0x0098] == b"\x01\0" and third_descent_data[0x0388:0x038C] == b"\x28\0\x40\0"
assert third_descent_data[0x4E22:0x4E26] == b"\x27\x33\0\x14" and len(third_descent_allocations) == 113
assert third_descent_step["mapSha256"] == "21add828b556090ce0ce4cc2432b19f60dc090dbb94e492b298bebb7807a0ad6"
third_descent_digest = hashlib.sha256(bytes.fromhex(return_result["nextDescentApproach"]["resultSha256"]))
third_descent_digest.update(struct.pack("<HB", third_descent_step["action"], third_descent_step["nativeReturn"]))
for name in repeat_ranges:
    third_descent_digest.update(bytes.fromhex(third_descent_step["state"][name]))
third_descent_digest.update(json.dumps(third_descent_step["userCalls"], separators=(",", ":")).encode())
third_descent_digest.update(bytes.fromhex(third_descent_step["mapSha256"]))
third_descent_digest.update(third_descent_map)
for allocation in third_descent_allocations:
    raw = bytes.fromhex(allocation["hex"])
    third_descent_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["thirdDescent"] = {
    "step": third_descent_step,
    "map": third_descent_map.hex(),
    "dataSegment": third_descent_data.hex(),
    "allocations": third_descent_allocations,
    "resultSha256": third_descent_digest.hexdigest(),
    "limitations": ["One repeated-return connector descent to the captured level-one map; other connector routes remain unrecovered."],
}

# Return from the stair reached by the repeated-return descent.
n["user_calls"].clear()
n["invoke_transition_action"](5)
third_return_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
third_return_map = third_return_data[0x0CF2:0x0CF2 + 0x3000]
third_return_allocations = [dict(handle=handle, length=length,
                                 hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                           for handle, (pointer, length) in sorted(heap.items())]
third_return_step = {
    "action": 5,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: third_return_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(third_return_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert third_return_step["nativeReturn"] == 1
assert third_return_data[0x0096:0x0098] == b"\0\0" and third_return_data[0x0388:0x038C] == b"0\x000\x00"
assert third_return_data[0x4E22:0x4E26] == b"\0\x14\x27\x33" and len(third_return_allocations) == 146
assert third_return_step["mapSha256"] == "1996615276e3bb7474156773cb67ab674f465cd451d54d7515129e81982021d9"
third_return_digest = hashlib.sha256(bytes.fromhex(return_result["thirdDescent"]["resultSha256"]))
third_return_digest.update(struct.pack("<HB", third_return_step["action"], third_return_step["nativeReturn"]))
for name in repeat_ranges:
    third_return_digest.update(bytes.fromhex(third_return_step["state"][name]))
third_return_digest.update(json.dumps(third_return_step["userCalls"], separators=(",", ":")).encode())
third_return_digest.update(bytes.fromhex(third_return_step["mapSha256"]))
third_return_digest.update(third_return_map)
for allocation in third_return_allocations:
    raw = bytes.fromhex(allocation["hex"])
    third_return_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["thirdReturn"] = {
    "step": third_return_step,
    "map": third_return_map.hex(),
    "dataSegment": third_return_data.hex(),
    "allocations": third_return_allocations,
    "resultSha256": third_return_digest.hexdigest(),
    "limitations": ["One south action from the captured third-descent stair; subsequent connector routes remain unrecovered."],
}

# Capture one more native connector cycle after the third level-zero return.
n["user_calls"].clear()
n["invoke_transition_action"](1)
fourth_descent_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
fourth_descent_map = fourth_descent_data[0x0CF2:0x0CF2 + 0x3000]
fourth_descent_allocations = [dict(handle=handle, length=length,
                                   hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
fourth_descent_step = {
    "action": 1,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: fourth_descent_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(fourth_descent_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert fourth_descent_step["nativeReturn"] == 1
assert fourth_descent_data[0x0096:0x0098] == b"\x01\0" and fourth_descent_data[0x0388:0x038C] == b"\x28\0\x40\0"
assert fourth_descent_data[0x4E22:0x4E26] == b"\x27\x33\0\x14" and len(fourth_descent_allocations) == 148
assert fourth_descent_step["mapSha256"] == "d582f5de692a2fac9e84eb2d9834fac533eb83685de6881a8613c7133082f6c5"
fourth_descent_digest = hashlib.sha256(bytes.fromhex(return_result["thirdReturn"]["resultSha256"]))
fourth_descent_digest.update(struct.pack("<HB", fourth_descent_step["action"], fourth_descent_step["nativeReturn"]))
for name in repeat_ranges:
    fourth_descent_digest.update(bytes.fromhex(fourth_descent_step["state"][name]))
fourth_descent_digest.update(json.dumps(fourth_descent_step["userCalls"], separators=(",", ":")).encode())
fourth_descent_digest.update(bytes.fromhex(fourth_descent_step["mapSha256"]))
fourth_descent_digest.update(fourth_descent_map)
for allocation in fourth_descent_allocations:
    raw = bytes.fromhex(allocation["hex"])
    fourth_descent_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["fourthDescent"] = {
    "step": fourth_descent_step,
    "map": fourth_descent_map.hex(),
    "dataSegment": fourth_descent_data.hex(),
    "allocations": fourth_descent_allocations,
    "resultSha256": fourth_descent_digest.hexdigest(),
    "limitations": ["One fourth connector descent after three captured level-zero returns; the next repeat remains unrecovered."],
}

n["user_calls"].clear()
n["invoke_transition_action"](5)
fourth_return_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
fourth_return_map = fourth_return_data[0x0CF2:0x0CF2 + 0x3000]
fourth_return_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                            for handle, (pointer, length) in sorted(heap.items())]
fourth_return_step = {
    "action": 5,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: fourth_return_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(fourth_return_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert fourth_return_step["nativeReturn"] == 1
assert fourth_return_data[0x0096:0x0098] == b"\0\0" and fourth_return_data[0x0388:0x038C] == b"0\0\x30\0"
assert fourth_return_data[0x4E22:0x4E26] == b"\0\x14\x27\x33" and len(fourth_return_allocations) == 181
assert fourth_return_step["mapSha256"] == "5a6482b2d8478c922c221dbe191c88f53a56ca1b065f5f62623bdd539f05c8ae"
fourth_return_digest = hashlib.sha256(bytes.fromhex(return_result["fourthDescent"]["resultSha256"]))
fourth_return_digest.update(struct.pack("<HB", fourth_return_step["action"], fourth_return_step["nativeReturn"]))
for name in repeat_ranges:
    fourth_return_digest.update(bytes.fromhex(fourth_return_step["state"][name]))
fourth_return_digest.update(json.dumps(fourth_return_step["userCalls"], separators=(",", ":")).encode())
fourth_return_digest.update(bytes.fromhex(fourth_return_step["mapSha256"]))
fourth_return_digest.update(fourth_return_map)
for allocation in fourth_return_allocations:
    raw = bytes.fromhex(allocation["hex"])
    fourth_return_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["fourthReturn"] = {
    "step": fourth_return_step,
    "map": fourth_return_map.hex(),
    "dataSegment": fourth_return_data.hex(),
    "allocations": fourth_return_allocations,
    "resultSha256": fourth_return_digest.hexdigest(),
    "limitations": ["One return from the fourth captured level-one entry; the fifth descent is captured separately below."],
}

# Execute the fifth native descent from the fourth returned level-zero state.
n["user_calls"].clear()
n["invoke_transition_action"](1)
fifth_descent_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
fifth_descent_map = fifth_descent_data[0x0CF2:0x0CF2 + 0x3000]
fifth_descent_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                            for handle, (pointer, length) in sorted(heap.items())]
fifth_descent_step = {
    "action": 1,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: fifth_descent_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(fifth_descent_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert fifth_descent_step["nativeReturn"] == 1
fifth_descent_digest = hashlib.sha256(bytes.fromhex(return_result["fourthReturn"]["resultSha256"]))
fifth_descent_digest.update(struct.pack("<HB", fifth_descent_step["action"], fifth_descent_step["nativeReturn"]))
for name in repeat_ranges:
    fifth_descent_digest.update(bytes.fromhex(fifth_descent_step["state"][name]))
fifth_descent_digest.update(json.dumps(fifth_descent_step["userCalls"], separators=(",", ":")).encode())
fifth_descent_digest.update(bytes.fromhex(fifth_descent_step["mapSha256"]))
fifth_descent_digest.update(fifth_descent_map)
for allocation in fifth_descent_allocations:
    raw = bytes.fromhex(allocation["hex"])
    fifth_descent_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["fifthDescent"] = {
    "step": fifth_descent_step,
    "map": fifth_descent_map.hex(),
    "dataSegment": fifth_descent_data.hex(),
    "allocations": fifth_descent_allocations,
    "resultSha256": fifth_descent_digest.hexdigest(),
    "limitations": ["The native return from this fifth level-one instance is captured separately below."],
}

n["user_calls"].clear()
n["invoke_transition_action"](5)
fifth_return_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
fifth_return_map = fifth_return_data[0x0CF2:0x0CF2 + 0x3000]
fifth_return_allocations = [dict(handle=handle, length=length,
                                 hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                           for handle, (pointer, length) in sorted(heap.items())]
fifth_return_step = {
    "action": 5,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: fifth_return_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(fifth_return_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert fifth_return_step["nativeReturn"] == 1
fifth_return_digest = hashlib.sha256(bytes.fromhex(return_result["fifthDescent"]["resultSha256"]))
fifth_return_digest.update(struct.pack("<HB", fifth_return_step["action"], fifth_return_step["nativeReturn"]))
for name in repeat_ranges:
    fifth_return_digest.update(bytes.fromhex(fifth_return_step["state"][name]))
fifth_return_digest.update(json.dumps(fifth_return_step["userCalls"], separators=(",", ":")).encode())
fifth_return_digest.update(bytes.fromhex(fifth_return_step["mapSha256"]))
fifth_return_digest.update(fifth_return_map)
for allocation in fifth_return_allocations:
    raw = bytes.fromhex(allocation["hex"])
    fifth_return_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["fifthReturn"] = {
    "step": fifth_return_step,
    "map": fifth_return_map.hex(),
    "dataSegment": fifth_return_data.hex(),
    "allocations": fifth_return_allocations,
    "resultSha256": fifth_return_digest.hexdigest(),
    "limitations": ["The sixth descent from this returned map is captured separately below."],
}

n["user_calls"].clear()
n["invoke_transition_action"](1)
sixth_descent_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
sixth_descent_map = sixth_descent_data[0x0CF2:0x0CF2 + 0x3000]
sixth_descent_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                            for handle, (pointer, length) in sorted(heap.items())]
sixth_descent_step = {
    "action": 1,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: sixth_descent_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(sixth_descent_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert sixth_descent_step["nativeReturn"] == 1
sixth_descent_digest = hashlib.sha256(bytes.fromhex(return_result["fifthReturn"]["resultSha256"]))
sixth_descent_digest.update(struct.pack("<HB", sixth_descent_step["action"], sixth_descent_step["nativeReturn"]))
for name in repeat_ranges:
    sixth_descent_digest.update(bytes.fromhex(sixth_descent_step["state"][name]))
sixth_descent_digest.update(json.dumps(sixth_descent_step["userCalls"], separators=(",", ":")).encode())
sixth_descent_digest.update(bytes.fromhex(sixth_descent_step["mapSha256"]))
sixth_descent_digest.update(sixth_descent_map)
for allocation in sixth_descent_allocations:
    raw = bytes.fromhex(allocation["hex"])
    sixth_descent_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["sixthDescent"] = {
    "step": sixth_descent_step,
    "map": sixth_descent_map.hex(),
    "dataSegment": sixth_descent_data.hex(),
    "allocations": sixth_descent_allocations,
    "resultSha256": sixth_descent_digest.hexdigest(),
    "limitations": ["The native return from this sixth level-one instance is captured separately below."],
}

n["user_calls"].clear()
n["invoke_transition_action"](5)
sixth_return_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
sixth_return_map = sixth_return_data[0x0CF2:0x0CF2 + 0x3000]
sixth_return_allocations = [dict(handle=handle, length=length,
                                 hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                           for handle, (pointer, length) in sorted(heap.items())]
sixth_return_step = {
    "action": 5,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: sixth_return_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(sixth_return_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert sixth_return_step["nativeReturn"] == 1
sixth_return_digest = hashlib.sha256(bytes.fromhex(return_result["sixthDescent"]["resultSha256"]))
sixth_return_digest.update(struct.pack("<HB", sixth_return_step["action"], sixth_return_step["nativeReturn"]))
for name in repeat_ranges:
    sixth_return_digest.update(bytes.fromhex(sixth_return_step["state"][name]))
sixth_return_digest.update(json.dumps(sixth_return_step["userCalls"], separators=(",", ":")).encode())
sixth_return_digest.update(bytes.fromhex(sixth_return_step["mapSha256"]))
sixth_return_digest.update(sixth_return_map)
for allocation in sixth_return_allocations:
    raw = bytes.fromhex(allocation["hex"])
    sixth_return_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["sixthReturn"] = {
    "step": sixth_return_step,
    "map": sixth_return_map.hex(),
    "dataSegment": sixth_return_data.hex(),
    "allocations": sixth_return_allocations,
    "resultSha256": sixth_return_digest.hexdigest(),
    "limitations": ["The next descent from this returned map is not captured."],
}

n["user_calls"].clear()
n["invoke_transition_action"](1)
seventh_descent_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
seventh_descent_map = seventh_descent_data[0x0CF2:0x0CF2 + 0x3000]
seventh_descent_allocations = [dict(handle=handle, length=length,
                                    hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                              for handle, (pointer, length) in sorted(heap.items())]
seventh_descent_step = {
    "action": 1,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: seventh_descent_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(seventh_descent_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert seventh_descent_step["nativeReturn"] == 1
seventh_descent_digest = hashlib.sha256(bytes.fromhex(return_result["sixthReturn"]["resultSha256"]))
seventh_descent_digest.update(struct.pack("<HB", seventh_descent_step["action"], seventh_descent_step["nativeReturn"]))
for name in repeat_ranges:
    seventh_descent_digest.update(bytes.fromhex(seventh_descent_step["state"][name]))
seventh_descent_digest.update(json.dumps(seventh_descent_step["userCalls"], separators=(",", ":")).encode())
seventh_descent_digest.update(bytes.fromhex(seventh_descent_step["mapSha256"]))
seventh_descent_digest.update(seventh_descent_map)
for allocation in seventh_descent_allocations:
    raw = bytes.fromhex(allocation["hex"])
    seventh_descent_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["seventhDescent"] = {
    "step": seventh_descent_step,
    "map": seventh_descent_map.hex(),
    "dataSegment": seventh_descent_data.hex(),
    "allocations": seventh_descent_allocations,
    "resultSha256": seventh_descent_digest.hexdigest(),
    "limitations": ["The native return from this seventh level-one instance is not captured."],
}

n["user_calls"].clear()
n["invoke_transition_action"](5)
seventh_return_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
seventh_return_map = seventh_return_data[0x0CF2:0x0CF2 + 0x3000]
seventh_return_allocations = [dict(handle=handle, length=length,
                                   hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
seventh_return_step = {
    "action": 5,
    "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
    "state": {name: seventh_return_data[offset:offset + length].hex() for name, (offset, length) in repeat_ranges.items()},
    "mapSha256": hashlib.sha256(seventh_return_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
}
assert seventh_return_step["nativeReturn"] == 1
seventh_return_digest = hashlib.sha256(bytes.fromhex(return_result["seventhDescent"]["resultSha256"]))
seventh_return_digest.update(struct.pack("<HB", seventh_return_step["action"], seventh_return_step["nativeReturn"]))
for name in repeat_ranges:
    seventh_return_digest.update(bytes.fromhex(seventh_return_step["state"][name]))
seventh_return_digest.update(json.dumps(seventh_return_step["userCalls"], separators=(",", ":")).encode())
seventh_return_digest.update(bytes.fromhex(seventh_return_step["mapSha256"]))
seventh_return_digest.update(seventh_return_map)
for allocation in seventh_return_allocations:
    raw = bytes.fromhex(allocation["hex"])
    seventh_return_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
return_result["seventhReturn"] = {
    "step": seventh_return_step,
    "map": seventh_return_map.hex(),
    "dataSegment": seventh_return_data.hex(),
    "allocations": seventh_return_allocations,
    "resultSha256": seventh_return_digest.hexdigest(),
    "limitations": ["The eighth descent from this returned map is not captured."],
}

with gzip.open(RETURN_OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(return_result, stream, indent=2)
    stream.write("\n")
print(json.dumps({"returnActions": return_actions, "finalLevel": int.from_bytes(return_data[0x0096:0x0098], "little"),
                  "finalPosition": return_data[0x4E22:0x4E26].hex(),
                  "mapSha256": return_result["mapSha256"], "allocations": len(return_allocations),
                  "resultSha256": return_result["resultSha256"],
                  "repeatDescentMapSha256": return_result["repeatDescent"]["mapSha256"],
                  "repeatDescentResultSha256": return_result["repeatDescent"]["resultSha256"],
                  "repeatDescentAllocations": len(repeat_allocations),
                  "secondReturnMapSha256": return_result["secondReturn"]["mapSha256"],
                  "secondReturnResultSha256": return_result["secondReturn"]["resultSha256"],
                  "secondReturnAllocations": len(second_return_allocations),
                  "nextDescentApproachResultSha256": return_result["nextDescentApproach"]["resultSha256"],
                  "thirdDescentMapSha256": return_result["thirdDescent"]["step"]["mapSha256"],
                  "thirdDescentResultSha256": return_result["thirdDescent"]["resultSha256"],
                  "thirdDescentAllocations": len(third_descent_allocations),
                  "thirdReturnMapSha256": return_result["thirdReturn"]["step"]["mapSha256"],
                  "thirdReturnResultSha256": return_result["thirdReturn"]["resultSha256"],
                  "thirdReturnAllocations": len(third_return_allocations),
                  "fourthDescentMapSha256": return_result["fourthDescent"]["step"]["mapSha256"],
                  "fourthDescentResultSha256": return_result["fourthDescent"]["resultSha256"],
                  "fourthDescentAllocations": len(fourth_descent_allocations),
                  "fourthReturnMapSha256": return_result["fourthReturn"]["step"]["mapSha256"],
                  "fourthReturnResultSha256": return_result["fourthReturn"]["resultSha256"],
                  "fourthReturnAllocations": len(fourth_return_allocations),
                  "output": str(RETURN_OUTPUT)}, indent=2))
