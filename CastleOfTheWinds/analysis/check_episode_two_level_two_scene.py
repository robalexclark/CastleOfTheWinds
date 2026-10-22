"""Capture native C2 painter operations for the corridor and encounter route maps."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-level2-scene-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    movement = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_two_movement.py"))
    attack = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_two_attack.py"))
    east_room = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_two_east_room.py"))
    west_north = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_two_west_north.py"))
    scene = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_scene.py"))

native = movement["n"]
paint_cpu, paint_heap = scene["cpu"], scene["heap"]
paint_data = scene["DATA_BASE"]
assert hashlib.sha256(native["source"]).hexdigest() == SOURCE_HASH
assert native["level_two_result"]["resultSha256"] == movement["ENTRY_HASH"]
assert hashlib.sha256(native["level_two_data"]).hexdigest() == native["level_two_result"]["dataSegmentSha256"]
assert scene["n"]["level_two_data"] == native["level_two_data"]
assert scene["n"]["level_two_allocations"] == native["level_two_allocations"]
assert attack["wake"]["resultSha256"] == attack["WAKE_HASH"] and len(attack["steps"]) == 44
assert len(attack["result"]["playerMeleeContinuation"]["steps"]) == 10
assert len(attack["result"]["postMeleeWestward"]["steps"]) == 3
assert len(attack["result"]["postMeleeWestwardApproach"]["steps"]) == 1
assert len(attack["result"]["postMeleeWestwardCombat"]["steps"]) == 1
assert len(attack["result"]["postMeleeWestwardRepeat"]["steps"]) == 1
assert len(attack["result"]["postMeleeWestwardDue"]["steps"]) == 1
assert len(attack["result"]["postMeleeWestwardNext"]["steps"]) == 1
assert len(attack["result"]["postMeleeWestwardLethal"]["steps"]) == 1
assert east_room["west_ogre"]["resultSha256"] == "658a0e69ec0cc2886bac1dbca6dcfc35b369b28de17de0bdaa538f2ca6af1c4e"
assert len(east_room["west_ogre"]["steps"]) == 2
assert west_north["result"]["resultSha256"] == "657315d90c29f255bd559ccd16107b274a46564a8b15e0b6458ebac069ee087c"
assert len(west_north["steps"]) == 7

heap_layout = dict(scene["n"]["level_two_heap"])
initial_allocations = native["level_two_allocations"]
snapshots = [("entry", native["level_two_data"], initial_allocations)]
snapshots.extend((f"step-{index + 1}", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for index, step in enumerate(movement["steps"]))
snapshots.append(("blocked", bytes.fromhex(movement["blocked"]["dataSegment"]), movement["blocked"]["allocations"]))
snapshots.extend((f"wake-{index + 1}", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for index, step in enumerate(attack["wake"]["steps"]))
snapshots.extend((f"attack-{index + 1}", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for index, step in enumerate(attack["steps"]))
snapshots.extend((f"post-melee-{index + 1}", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for index, step in enumerate(attack["result"]["playerMeleeContinuation"]["steps"]))
snapshots.extend((f"post-melee-west-{index + 1}", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for index, step in enumerate(attack["result"]["postMeleeWestward"]["steps"]))
snapshots.extend(("post-melee-west-approach-1", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for step in attack["result"]["postMeleeWestwardApproach"]["steps"])
snapshots.extend(("post-melee-west-combat-1", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for step in attack["result"]["postMeleeWestwardCombat"]["steps"])
snapshots.extend(("post-melee-west-repeat-1", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for step in attack["result"]["postMeleeWestwardRepeat"]["steps"])
snapshots.extend(("post-melee-west-due-1", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for step in attack["result"]["postMeleeWestwardDue"]["steps"])
snapshots.extend(("post-melee-west-next-1", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for step in attack["result"]["postMeleeWestwardNext"]["steps"])
snapshots.extend(("post-melee-west-lethal-1", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for step in attack["result"]["postMeleeWestwardLethal"]["steps"])
snapshots.extend((f"east-room-{index + 1}", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for index, step in enumerate(east_room["steps"]))
snapshots.extend((f"west-ogre-{index + 1}", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for index, step in enumerate(east_room["west_ogre"]["steps"]))
snapshots.extend((f"west-north-{index + 1}", bytes.fromhex(step["dataSegment"]), step["allocations"])
                 for index, step in enumerate(west_north["steps"]))

manifest = json.loads((ROOT / "CastleOfTheWinds/recovered/episode-2/manifest.json").read_text())
source = (ROOT / "castwind/castle2/CASTLE2.EXE").read_bytes()
bitmap_sizes = {
    int(resource["Name"]): struct.unpack_from("<ii", source, resource["Offset"] + 4)
    for resource in manifest["Resources"] if resource["Type"] == "bitmap"
}


def creature_records_hash(data, allocations):
    records = {item["handle"]: bytes.fromhex(item["hex"]) for item in allocations}
    list_handle = struct.unpack_from("<H", data, 0x4FD2)[0]
    entity_list = records[list_handle]
    digest = hashlib.sha256()
    for index in range(struct.unpack_from("<H", entity_list)[0]):
        handle = struct.unpack_from("<H", entity_list, 4 + index * 2)[0]
        digest.update(struct.pack("<H", handle) + records[handle])
    return digest.hexdigest()


def reset_painter():
    for state in (scene["brush_by_handle"], scene["brush_info"], scene["brush_specs"], scene["bitmap_by_handle"],
                  scene["bitmap_dimensions"], scene["icon_by_handle"], scene["brush_origins"],
                  scene["selected"], scene["current_points"]):
        state.clear()
    scene["operations"].clear()
    scene["calls"].clear()
    scene["next_handles"].update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})


def paint(data, allocations):
    paint_cpu.mem_write(paint_data, data)
    records = {item["handle"]: item for item in allocations}
    assert set(records) == set(heap_layout) and len(records) == 64
    paint_heap.clear()
    paint_heap.update(heap_layout)
    for handle, item in records.items():
        pointer, length = paint_heap[handle]
        raw = bytes.fromhex(item["hex"])
        assert length == item["length"] == len(raw)
        paint_cpu.mem_write(paint_data + pointer, raw)

    reset_painter()
    scene["PAINT_WIDTH"] = scene["PAINT_HEIGHT"] = 25 * 32
    scene["invoke"](1, 0x04CA)
    assert paint_cpu.reg_read(scene["UC_X86_REG_AX"]) == 1
    paint_cpu.mem_write(paint_data + 0x4EF4, bytes(26 * 2))
    scene["invoke"](17, 0x21AA)
    gender = paint_cpu.mem_read(paint_data + 0x4E28, 1)[0]
    player_icon = scene["new_handle"]("icon")
    player_icon_resource = 0x144 - int(gender == 0)
    scene["icon_by_handle"][player_icon] = player_icon_resource
    paint_cpu.mem_write(paint_data + 0x4E2A, struct.pack("<H", player_icon))
    for offset in (0x4A64, 0x4E6E, 0x4EE4, 0x3D06):
        paint_cpu.mem_write(paint_data + offset, struct.pack("<H", 25))
    for index in range(1, 20):
        handle = struct.unpack("<H", paint_cpu.mem_read(paint_data + 0x3D0E + index * 2, 2))[0]
        assert handle in scene["brush_info"], ("unmapped level-two terrain brush", index, hex(handle))
        scene["brush_by_handle"].setdefault(handle, index)
        scene["brush_specs"][index] = scene["describe_brush"](handle, index)
    scene["invoke"](17, 0x03E0, (0, 1))
    operations = scene["operations"].copy()
    assert operations
    assert not [op for op in operations if op[0] in (1, 4) and op[1] == 0]
    assert not sorted({op[1] for op in operations if op[0] == 3 and op[1] not in bitmap_sizes and op[1] != 0})

    object_records = {handle: item["hex"] for handle, item in records.items()}
    map_objects = []
    for index in range(1, 256):
        handle = struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]
        if handle in object_records:
            map_objects.append({"index": index, "handle": handle, "recordHex": object_records[handle]})
    return operations, map_objects


frames = []
frame_by_key = {}
unmodeled_frames = []
objects = None
for label, data, allocations in snapshots:
    assert len(data) == 0x10000
    data_hash = hashlib.sha256(data).hexdigest()
    if label.startswith("step-"):
        step = movement["steps"][int(label[5:]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label == "blocked":
        assert data_hash == movement["blocked"]["dataSegmentSha256"]
    elif label == "entry":
        assert data_hash == native["level_two_result"]["dataSegmentSha256"]
    elif label.startswith("wake-"):
        step = attack["wake"]["steps"][int(label[5:]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("attack-"):
        step = attack["steps"][int(label[7:]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("post-melee-west-approach-"):
        step = attack["result"]["postMeleeWestwardApproach"]["steps"][int(label.rsplit("-", 1)[1]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("post-melee-west-combat-"):
        step = attack["result"]["postMeleeWestwardCombat"]["steps"][int(label.rsplit("-", 1)[1]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("post-melee-west-repeat-"):
        step = attack["result"]["postMeleeWestwardRepeat"]["steps"][int(label.rsplit("-", 1)[1]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("post-melee-west-due-"):
        step = attack["result"]["postMeleeWestwardDue"]["steps"][int(label.rsplit("-", 1)[1]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("post-melee-west-next-"):
        step = attack["result"]["postMeleeWestwardNext"]["steps"][int(label.rsplit("-", 1)[1]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("post-melee-west-lethal-"):
        step = attack["result"]["postMeleeWestwardLethal"]["steps"][int(label.rsplit("-", 1)[1]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("east-room-"):
        step = east_room["steps"][int(label.rsplit("-", 1)[1]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("west-ogre-"):
        step = east_room["west_ogre"]["steps"][int(label.rsplit("-", 1)[1]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("west-north-"):
        step = west_north["steps"][int(label.rsplit("-", 1)[1]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("post-melee-west-"):
        step = attack["result"]["postMeleeWestward"]["steps"][int(label[16:]) - 1]
        assert data_hash == step["dataSegmentSha256"]
    elif label.startswith("post-melee-"):
        step_index = int(label[len("post-melee-"):].split("-")[0]) - 1
        step = attack["result"]["playerMeleeContinuation"]["steps"][step_index]
        assert data_hash == step["dataSegmentSha256"]
    map_hash = hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest()
    creature_hash = creature_records_hash(data, allocations)
    operations, current_objects = paint(data, allocations)
    if objects is None:
        objects = current_objects
    else:
        assert current_objects == objects, f"native level-two map objects changed at {label}"
    native_player = [op for op in operations if op[0] == 2 and op[1] in (0x143, 0x144)]
    expected_player = [] if data[0x4E20] & 1 else [[2, 0x144 - int(data[0x4E28] == 0),
                                                       data[0x4E23] * 32, data[0x4E22] * 32, 32, 32]]
    assert native_player == expected_player, (label, native_player, expected_player)
    zero_bitmap_draws = [op for op in operations if op[0] == 3 and op[1] == 0]
    native_gdi_operations = None
    if zero_bitmap_draws:
        compatible_bitmaps = [call for call in scene["calls"] if call[0] == "CREATECOMPATIBLEBITMAP"]
        stretches = [call for call in scene["calls"] if call[0] == "STRETCHBLT"]
        assert (label.startswith("east-room-") or label.startswith("west-north-")) and step["sceneSupported"]
        assert len(zero_bitmap_draws) == 4 and len(compatible_bitmaps) == 2 and len(stretches) == 4
        assert all(call[1:] == [32, 32, 8738] for call in compatible_bitmaps)
        creature = bytes.fromhex(step["actors"][2]["record"])
        destination_x, destination_y = creature[23] * 32, creature[22] * 32
        stretches_expected = [
            ["STRETCHBLT", 32, 204, 32, 65504, 0, 31, 12544, 32, 32, 0, 0, 12546],
            ["STRETCHBLT", 32, 204, 32, 65504, 0, 31, 12546, 32, 32, destination_y, destination_x, 8738],
        ] * 2
        assert stretches == stretches_expected
        native_gdi_operations = operations.copy()
        translated = []
        index = 0
        while index < len(operations):
            if index + 3 < len(operations) and operations[index][:6] == [1, 37376, 0, 0, 32, 32] and operations[index + 1][0:2] == [3, 0]:
                source_fill, source_copy, creature_icon, output_copy = operations[index:index + 4]
                assert source_fill == [1, 37376, 0, 0, 32, 32, 0, 0]
                assert source_copy == [3, 0, 0, 0, 32, 32, 31, 0, 65504, 32, 32, 204]
                assert creature_icon == [2, 317, 0, 0, 32, 32]
                assert output_copy == [3, 0, destination_x, destination_y, 32, 32, 31, 0, 65504, 32, 32, 204]
                translated.extend([
                    [1, source_fill[1], destination_x, destination_y, 32, 32, 1, source_fill[6], source_fill[7]],
                    [2, creature_icon[1], destination_x, destination_y, 32, 32],
                ])
                index += 4
            elif index + 4 < len(operations) and operations[index][:6] == [1, 37376, 0, 0, 32, 32] and operations[index + 1][0:2] == [2, 33] and operations[index + 2][0:2] == [3, 0]:
                source_fill, tile_icon, source_copy, creature_icon, output_copy = operations[index:index + 5]
                assert source_fill[:6] == [1, 37376, 0, 0, 32, 32] and source_fill[6:] == [0, 0]
                assert tile_icon == [2, 33, 0, 0, 32, 32]
                assert source_copy == [3, 0, 0, 0, 32, 32, 31, 0, 65504, 32, 32, 204]
                assert creature_icon == [2, 317, 0, 0, 32, 32]
                assert output_copy == [3, 0, destination_x, destination_y, 32, 32, 31, 0, 65504, 32, 32, 204]
                translated.extend([
                    [1, source_fill[1], destination_x, destination_y, 32, 32, 1, source_fill[6], source_fill[7]],
                    [2, tile_icon[1], destination_x, destination_y, 32, 32, 1],
                    [2, creature_icon[1], destination_x, destination_y, 32, 32],
                ])
                index += 5
            else:
                translated.append(operations[index])
                index += 1
        assert len([op for op in translated if op[:2] == [1, 37376] and len(op) == 9 and op[6] == 1]) == 2
        operations = translated
    operation_hash = hashlib.sha256(json.dumps(operations, separators=(",", ":")).encode("ascii")).hexdigest()
    static_operations = [op for op in operations if not (op[0] == 2 and op[1] in (0x143, 0x144))]
    brushes = [scene["brush_specs"][key] for key in sorted({op[1] for op in operations if op[0] in (1, 4)})]
    frame_key = (map_hash, creature_hash)
    existing = frame_by_key.get(frame_key)
    if existing is not None:
        prior = [op for op in existing["operations"] if not (op[0] == 2 and op[1] in (0x143, 0x144))]
        assert static_operations == prior, f"same-map native scene changed beyond the live player icon at {label}"
        assert brushes == existing["brushes"], f"same-map native scene brushes changed at {label}"
        continue
    frame = {
        "mapSha256": map_hash,
        "creatureRecordsSha256": creature_hash,
        "operations": operations,
        "operationCount": len(operations),
        "simpleOperationSha256": operation_hash,
        "brushes": brushes,
        "nativeCalls": scene["calls"].copy(),
    }
    if native_gdi_operations is not None:
        frame["nativeGdiOperations"] = native_gdi_operations
    frame_by_key[frame_key] = frame
    frames.append(frame)

assert len(frames) > 28 and len(frame_by_key) == len(frames)
digest = hashlib.sha256()
digest.update(bytes.fromhex(movement["ENTRY_HASH"]))
digest.update(bytes.fromhex(movement["result"]["resultSha256"]))
digest.update(bytes.fromhex(attack["result"]["resultSha256"]))
digest.update(bytes.fromhex(attack["result"]["playerMeleeContinuation"]["resultSha256"]))
digest.update(bytes.fromhex(attack["result"]["postMeleeWestward"]["resultSha256"]))
digest.update(bytes.fromhex(attack["result"]["postMeleeWestwardApproach"]["resultSha256"]))
digest.update(bytes.fromhex(attack["result"]["postMeleeWestwardCombat"]["resultSha256"]))
digest.update(bytes.fromhex(attack["result"]["postMeleeWestwardRepeat"]["resultSha256"]))
digest.update(bytes.fromhex(attack["result"]["postMeleeWestwardDue"]["resultSha256"]))
digest.update(bytes.fromhex(attack["result"]["postMeleeWestwardNext"]["resultSha256"]))
digest.update(bytes.fromhex(attack["result"]["postMeleeWestwardLethal"]["resultSha256"]))
digest.update(bytes.fromhex(east_room["result"]["resultSha256"]))
digest.update(bytes.fromhex(east_room["west_ogre"]["resultSha256"]))
digest.update(bytes.fromhex(west_north["result"]["resultSha256"]))
for frame in frames:
    digest.update(bytes.fromhex(frame["mapSha256"]))
    digest.update(bytes.fromhex(frame["creatureRecordsSha256"]))
    digest.update(bytes.fromhex(frame["simpleOperationSha256"]))
    digest.update(json.dumps(frame["brushes"], separators=(",", ":")).encode("ascii"))
    digest.update(json.dumps(frame["nativeCalls"], separators=(",", ":")).encode("ascii"))
    if "nativeGdiOperations" in frame:
        digest.update(json.dumps(frame["nativeGdiOperations"], separators=(",", ":")).encode("ascii"))
for frame in unmodeled_frames:
    digest.update(bytes.fromhex(frame["mapSha256"]))
    digest.update(bytes.fromhex(frame["creatureRecordsSha256"]))
    digest.update(json.dumps(frame["operations"], separators=(",", ":")).encode("ascii"))
    digest.update(json.dumps(frame["nativeCalls"], separators=(",", ":")).encode("ascii"))
    digest.update(frame["refusal"].encode())
result = {
    "sourceSha256": SOURCE_HASH,
    "levelTwoEntryResultSha256": movement["ENTRY_HASH"],
    "eastRoomResultSha256": east_room["result"]["resultSha256"],
    "westOgreResultSha256": east_room["west_ogre"]["resultSha256"],
    "westNorthResultSha256": west_north["result"]["resultSha256"],
    "movementResultSha256": movement["result"]["resultSha256"],
    "encounterResultSha256": attack["result"]["resultSha256"],
    "postMeleeResultSha256": attack["result"]["playerMeleeContinuation"]["resultSha256"],
    "postMeleeWestwardResultSha256": attack["result"]["postMeleeWestward"]["resultSha256"],
    "postMeleeWestwardApproachResultSha256": attack["result"]["postMeleeWestwardApproach"]["resultSha256"],
    "postMeleeWestwardCombatResultSha256": attack["result"]["postMeleeWestwardCombat"]["resultSha256"],
    "postMeleeWestwardRepeatResultSha256": attack["result"]["postMeleeWestwardRepeat"]["resultSha256"],
    "postMeleeWestwardDueResultSha256": attack["result"]["postMeleeWestwardDue"]["resultSha256"],
    "postMeleeWestwardNextResultSha256": attack["result"]["postMeleeWestwardNext"]["resultSha256"],
    "postMeleeWestwardLethalResultSha256": attack["result"]["postMeleeWestwardLethal"]["resultSha256"],
    "objects": objects,
    "frames": frames,
    "unmodeledFrames": unmodeled_frames,
    "instructionSlices": scene["result"]["instructionSlices"],
    "resultSha256": digest.hexdigest(),
    "emulator": "Unicorn UC_MODE_16 executes the original CASTLE2 painter for native level-two corridor, wake, Huge Ogre encounters, pursuit and lethal outcomes, plus the east-room route through Carrion Creeper's six captured due pursuits, west/south/east continuation, three northward steps, north-wall stop, east-room return, south exit, 20 westward hallway moves, species19's wake, the seven-step north/east route followed by a lethal Carrion Creeper attack, and the separate westward branch followed by a lethal northward Ogre bump. Original terrain, actor, icon and bitmap helpers execute; Win16 GDI handles, paint bounds and system presentation calls are bounded shims.",
    "limitations": ["Only the fresh mode0 north corridor, y15 hallway, captured Huge Ogre route and seeded east-room route through Carrion Creeper's wake, first due attack, cooldown, six due pursuit moves, captured west/south/east continuation, three northward steps ending at (22,9), the north-wall no-op, west/south/east follow-ups, one eastward move to (23,12) with its east-wall no-op, three southward moves to (23,15) with a south-wall no-op, 20 westward moves to (3,15), species19 waking to (2,14), and the captured seven-step north/east route ending with a lethal Carrion Creeper attack, plus the separate westward route followed by a lethal northward Ogre bump, are represented; other level-two maps and routes remain unsupported.",
                    "Player icon position is taken from live session state; full-map paint bounds and zero scroll are synthetic.",
                    "The final west-facing Carrion Creeper frame's temporary-bitmap composition is normalized from the captured 1088:08fa SRCCOPY calls; compatible-bitmap pixels and original Windows output are not independently captured.",
                    "Original window sizing, viewport scrolling, Windows pixels and browser Canvas equivalence are not established."],
}
with gzip.open(OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(result, stream, indent=2)
    stream.write("\n")
print(json.dumps({"frames": len(frames), "mapStates": [frame["mapSha256"] for frame in frames],
                  "operations": [frame["operationCount"] for frame in frames],
                  "resultSha256": result["resultSha256"], "output": str(OUTPUT)}, indent=2))
