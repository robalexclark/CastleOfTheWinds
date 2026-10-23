"""Trace the ordinary native corridor route from the C2 level-one entry to level two."""
import gzip
import hashlib
import json
import runpy
import struct
from collections import deque
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-level1-stair-route-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
TRANSITION_HASH = "dd42eb5db63130926ce8abf6167e67742fcfd149299631277f3d20bdaa50b812"

# The shared setup script emits its own fixtures; preserve the current worktree copies.
generated = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in generated if path.exists()}
try:
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
data = n["level_one_probe_data"]
tile_data = n["segments"][17]["original"]
map_bytes = data[0x0CF2:0x0CF2 + 0x3000]

def enter(x, y):
    cell = (y * 64 + x) * 3
    tile, _, object_index = map_bytes[cell:cell + 3]
    return (tile_data[0xF6 + tile * 4] & 0x80) != 0 and object_index == 0

start, target = (51, 39), (12, 1)
directions = ((0, -1, 1), (1, 0, 3), (0, 1, 5), (-1, 0, 7))
pending, previous = deque([start]), {start: None}
while pending and target not in previous:
    x, y = pending.popleft()
    for dx, dy, action in directions:
        point = (x + dx, y + dy)
        if 0 <= point[0] < 64 and 0 <= point[1] < 40 and point not in previous and enter(*point):
            previous[point] = ((x, y), action)
            pending.append(point)
assert target in previous, "No ordinary-floor route connects the captured level-one entry to its stair."
actions = []
point = target
while previous[point] is not None:
    point, action = previous[point]
    actions.append(action)
actions.reverse()
assert len(actions) == 77

cpu, heap = n["cpu"], n["heap"]
cpu.mem_write(n["DATA_BASE"], data)
heap.clear(); heap.update(n["level_one_probe_heap"])
for handle, (pointer, length) in heap.items():
    cpu.mem_write(n["DATA_BASE"] + pointer, n["level_one_probe_records"][handle])
n["next_handle"], n["next_pointer"] = n["level_one_probe_next_handle"], n["level_one_probe_next_pointer"]
n["user_calls"].clear()
movement_ranges = n["MOVEMENT_RANGES"]
steps = []
for action in actions:
    n["user_calls"].clear()
    n["invoke_transition_action"](action)
    state_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
    steps.append({
        "action": action,
        "nativeReturn": cpu.reg_read(UC_X86_REG_AX),
        "state": {name: state_data[offset:offset + length].hex() for name, (offset, length) in movement_ranges.items()},
        "mapSha256": hashlib.sha256(state_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
        "userCalls": n["user_calls"].copy(),
    })

final_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
assert [step["nativeReturn"] for step in steps] == [1] * len(actions)
assert final_data[0x4E23] == target[0] and final_data[0x4E22] == target[1]
assert final_data[0x0096:0x0098] == b"\x01\x00" and len(heap) == len(n["level_one_probe_heap"])
route_map = final_data[0x0CF2:0x0CF2 + 0x3000]
route_allocations = [dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                    for handle, (pointer, length) in sorted(heap.items())]

digest = hashlib.sha256(bytes.fromhex(TRANSITION_HASH))
for step in steps:
    digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    for name in movement_ranges:
        digest.update(bytes.fromhex(step["state"][name]))
    digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    digest.update(bytes.fromhex(step["mapSha256"]))

route_hash = digest.hexdigest()
n["user_calls"].clear()
n["invoke_transition_action"](1)
entry_return = cpu.reg_read(UC_X86_REG_AX)
entry_data = bytes(cpu.mem_read(n["DATA_BASE"], 0x10000))
entry_map = entry_data[0x0CF2:0x0CF2 + 0x3000]
entry_ranges = {name: entry_data[offset:offset + length].hex()
                for name, (offset, length) in movement_ranges.items()}
entry_allocations = [dict(handle=handle, length=length,
                           hex=bytes(cpu.mem_read(n["DATA_BASE"] + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())]
entry = {
    "action": 1,
    "nativeReturn": entry_return,
    "state": entry_ranges,
    "level": entry_data[0x0096:0x0098].hex(),
    "levelDimensions": entry_data[0x0388:0x038C].hex(),
    "levelTable": entry_data[0x3D96:0x3D96 + 0x3F0].hex(),
    "map": entry_map.hex(),
    "mapSha256": hashlib.sha256(entry_map).hexdigest(),
    "userCalls": n["user_calls"].copy(),
    "allocations": entry_allocations,
}
entry_digest = hashlib.sha256(bytes.fromhex(route_hash))
entry_digest.update(struct.pack("<HB", entry["action"], entry_return))
for name in movement_ranges:
    entry_digest.update(bytes.fromhex(entry_ranges[name]))
for name in ("level", "levelDimensions", "levelTable"):
    entry_digest.update(bytes.fromhex(entry[name]))
entry_digest.update(entry_map)
entry_digest.update(json.dumps(entry["userCalls"], separators=(",", ":")).encode())
for allocation in entry_allocations:
    entry_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]))
    entry_digest.update(bytes.fromhex(allocation["hex"]))
entry["resultSha256"] = entry_digest.hexdigest()
assert entry_return == 1 and entry["level"] == "0200" and entry["levelDimensions"] == "19001900"

result = {
    "sourceSha256": SOURCE_HASH,
    "transitionResultSha256": TRANSITION_HASH,
    "start": {"x": start[0], "y": start[1]},
    "target": {"x": target[0], "y": target[1]},
    "actions": actions,
    "steps": steps,
    "map": route_map.hex(),
    "allocations": route_allocations,
    "stairEntry": entry,
    "instructionSlices": n["transition_instruction_slices"],
    "resultSha256": digest.hexdigest(),
    "emulator": "Unicorn executes original CASTLE2 1028:0000 movement after the captured fresh level-one connector entry; no RNG values are forced.",
    "limitations": ["One deterministic ordinary-floor route from the captured level-one entry to its level-two stair, followed by its native connector; occupied objects, special terrain and creature turns are not added by this fixture."],
}
with gzip.open(OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(result, stream, indent=2)
    stream.write("\n")
print(json.dumps({"steps": len(steps), "resultSha256": result["resultSha256"],
                  "stairEntrySha256": entry["resultSha256"], "target": result["target"],
                  "levelTwoMapSha256": entry["mapSha256"], "output": str(OUTPUT)}, indent=2))
