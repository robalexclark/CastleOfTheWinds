"""Capture isolated normal-color C2 generated-floor terrain tiles."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX


ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-generated-terrain-tiles-oracle.json.gz"
MOVEMENT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
SOURCE = ROOT / "castwind/castle2/CASTLE2.EXE"
SOURCE_SHA256 = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
SCENE_OUTPUTS = [EVIDENCE / name for name in (
    "episode-2-scene-oracle.json.gz", "episode-2-level1-scene-oracle.json.gz",
    "episode-2-level1-return-oracle.json.gz", "episode-2-new-player-oracle.json.gz",
    "episode-2-new-game-world-oracle.json.gz", "episode-2-player-movement-oracle.json.gz",
    "episode-2-level-transition-oracle.json.gz", "episode-2-level-two-entry-oracle.json.gz")]
SCENE_INPUTS = EVIDENCE / "episode-2-generated-scene-inputs-oracle.json.gz"
SPIDER_ROUTE = EVIDENCE / "episode-2-generated-spider-route-oracle.json.gz"
SPIDER_ROUTE = EVIDENCE / "episode-2-generated-spider-route-oracle.json.gz"

saved = {path: path.read_bytes() for path in SCENE_OUTPUTS if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        painter = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_scene.py"))
finally:
    for path in SCENE_OUTPUTS:
        if path in saved:
            path.write_bytes(saved[path])
        else:
            path.unlink(missing_ok=True)

assert hashlib.sha256(SOURCE.read_bytes()).hexdigest() == SOURCE_SHA256
cpu, base = painter["cpu"], painter["DATA_BASE"]
movement_bytes = MOVEMENT.read_bytes()
with gzip.open(io.BytesIO(movement_bytes), "rt", encoding="utf-8") as stream:
    movement = json.load(stream)
scene_inputs_bytes = SCENE_INPUTS.read_bytes()
assert hashlib.sha256(scene_inputs_bytes).hexdigest() == "b702779163f485a19ff0cc3616d4040aa9799de5c6f07aeaf4a7fe4bf37a4b52"
with gzip.open(io.BytesIO(scene_inputs_bytes), "rt", encoding="utf-8") as stream:
    scene_inputs = json.load(stream)
assert scene_inputs["sceneFixtureSha256"] == "ee9c2d6ba84cf92ef543d11e386c39beb24fb15801dbe2ece56af029ea2df32c"
pairs = {level: {(terrain, 0) for terrain in range(103)} for level in (3, 4, 5)}
source_by_pair = {}
capture_states = [("initial", movement["initial"])]
capture_states += [(f"movement-{index + 1}", state) for index, state in enumerate(movement["traces"])]
capture_states += [(f"additional-{index + 1}", state) for index, state in enumerate(movement["additionalLevelTraces"])]
capture_states += [(f"due-{index + 1}", state) for index, state in enumerate(movement["dueSequence"])]
capture_states += [(f"level-four-{index + 1}", state) for index, state in enumerate(movement["levelFourSequence"])]
capture_states += [(f"level-{level}-source", state)
                    for level, state in movement["additionalLevelStates"].items()]
with gzip.open(SPIDER_ROUTE, "rt", encoding="utf-8") as stream:
    route = json.load(stream)
capture_states += [("level4-arrival-source", route["levelFourArrival"])]
for source_label, state in capture_states:
    if "dataSegment" not in state:
        continue
    data = bytes.fromhex(state["dataSegment"])
    if struct.unpack_from("<H", data, 0x96)[0] not in (3, 4, 5):
        continue
    size = struct.unpack_from("<H", data, 0x388)[0]
    level = struct.unpack_from("<H", data, 0x96)[0]
    for y in range(size):
        for x in range(size):
            offset = 0x0CF2 + (y * 64 + x) * 3
            pair = (data[offset], data[offset + 1])
            pairs[level].add(pair)
            source_by_pair.setdefault((level, *pair), (source_label, state, x, y))

# Scene capture clears the original visible bits before storing its input state; retain the source cell pairs too.
for state in scene_inputs["frames"]:
    data = bytes.fromhex(state["sourceDataSegment"])
    level = struct.unpack_from("<H", data, 0x96)[0]
    size = struct.unpack_from("<H", data, 0x0388)[0]
    for cell in range(size * size):
        offset = 0x0CF2 + cell * 3
        pairs[level].add((data[offset], data[offset + 1]))

# Probe each source-observed terrain/flag value with the native visible bit set.
# 1088:03e0 only reaches 1088:0756 for these cells when bit 1 is present.
for level in (3, 4, 5):
    pairs[level].update((terrain, flags | 2) for terrain, flags in tuple(pairs[level]))

cell = 0x0CF2 + (32 * 64 + 32) * 3
cpu.mem_write(base + 0x0CF2, bytes(64 * 64 * 3))
cpu.mem_write(base + 0x4CEE, struct.pack("<H", 32))
cpu.mem_write(base + 0x3D92, struct.pack("<H", 32))
cpu.mem_write(base + 0x4A64, struct.pack("<H", 64))
cpu.mem_write(base + 0x4E6E, struct.pack("<H", 64))
cpu.mem_write(base + 0x4EE4, struct.pack("<H", 64))
cpu.mem_write(base + 0x3D06, struct.pack("<H", 64))
tiles = []
for level in (3, 4, 5):
    cpu.mem_write(base + 0x96, struct.pack("<H", level))
    for terrain, flags in sorted(pairs[level]):
        cpu.mem_write(base + cell, bytes((terrain, flags, 0)))
        painter["operations"].clear()
        painter["calls"].clear()
        painter["invoke"](17, 0x089E, (0, 0x2222, cell))
        operations = painter["operations"].copy()
        brushes = [painter["brush_specs"][key] for key in sorted(
            {operation[1] for operation in operations if operation[0] in (1, 4) and operation[1] in painter["brush_specs"]})]
        tiles.append({
            "level": level,
            "terrain": terrain,
            "flags": flags,
            "operations": operations,
            "operationsSha256": hashlib.sha256(json.dumps(operations, separators=(",", ":")).encode("ascii")).hexdigest(),
            "brushes": brushes,
        })

source_backed_tiles = []
for (level, terrain, flags), (source_label, source, x, y) in sorted(source_by_pair.items()):
    data = bytes.fromhex(source["dataSegment"])
    cpu.mem_write(base, data)
    painter["heap"].clear()
    pointer = 0xC000
    for allocation in source["allocations"]:
        record = bytes.fromhex(allocation["hex"])
        pointer = (pointer + 1) & ~1
        assert pointer + len(record) < 0xE000
        painter["heap"][allocation["handle"]] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
        pointer += len(record)
    for name in ("brush_by_handle", "brush_info", "brush_specs", "bitmap_by_handle", "bitmap_dimensions",
                 "icon_by_handle", "brush_origins", "selected", "current_points"):
        painter[name].clear()
    painter["operations"].clear()
    painter["calls"].clear()
    painter["next_handles"].update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
    size = struct.unpack_from("<H", data, 0x0388)[0]
    painter["api_hook"].__globals__["PAINT_WIDTH"] = painter["api_hook"].__globals__["PAINT_HEIGHT"] = size * 32
    painter["invoke"](1, 0x04CA)
    for index in range(1, 20):
        handle = struct.unpack("<H", cpu.mem_read(base + 0x3D0E + index * 2, 2))[0]
        if handle in painter["brush_info"]:
            painter["brush_by_handle"].setdefault(handle, index)
            painter["brush_specs"][index] = painter["describe_brush"](handle, index)
    cell_offset = 0x0CF2 + (y * 64 + x) * 3
    painter["invoke"](17, 0x089E, (0, 0x2222, cell_offset))
    operations = painter["operations"].copy()
    object_index = data[cell_offset + 2]
    object_handle = struct.unpack_from("<H", data, 0x4A66 + object_index * 2)[0] if object_index else 0
    object_record = next((bytes.fromhex(item["hex"]) for item in source["allocations"]
                          if item["handle"] == object_handle), b"")
    source_backed_tiles.append({
        "level": level,
        "terrain": terrain,
        "flags": flags,
        "objectIndex": object_index,
        "mapObjectFlags": object_record[4] & 0x7f if len(object_record) >= 5 else None,
        "sourceLabel": source_label,
        "position": [x, y],
        "viewportOrigin": [struct.unpack_from("<H", data, 0x4CEE)[0],
                           struct.unpack_from("<H", data, 0x3D92)[0]],
        "sourceDataSha256": hashlib.sha256(data).hexdigest(),
        "sourceAllocationsSha256": hashlib.sha256(json.dumps(
            source["allocations"], separators=(",", ":")).encode("ascii")).hexdigest(),
        "operations": operations,
        "operationsSha256": hashlib.sha256(json.dumps(operations, separators=(",", ":")).encode("ascii")).hexdigest(),
        "brushes": [painter["brush_specs"][key] for key in sorted(
            {operation[1] for operation in operations if operation[0] in (1, 4) and operation[1] in painter["brush_specs"]})],
    })
assert len(source_backed_tiles) == 75
synthetic_by_pair = {(tile["level"], tile["terrain"], tile["flags"]): tile["operations"] for tile in tiles}
objectless_pairs = map_object_pairs = overlay_icons = 0
for tile in source_backed_tiles:
    x, y = tile["position"]
    viewport_x, viewport_y = tile["viewportOrigin"]
    dx, dy = (x - viewport_x) * 32, (y - viewport_y) * 32
    normalized = [operation.copy() for operation in tile["operations"]]
    for operation in normalized:
        operation[2] -= dx
        operation[3] -= dy
    synthetic = synthetic_by_pair[(tile["level"], tile["terrain"], tile["flags"])]
    if tile["sourceLabel"] == "level4-arrival-source" and tile["position"] == [11, 17]:
        if normalized != [[1, 37376, 0, 0, 32, 32, 0, 0], [2, 14, 0, 0, 32, 32],
                          [2, 93, 0, 0, 32, 32]] or tile["mapObjectFlags"] != 3:
            raise AssertionError(("level-four container terrain selector differs", tile))
    elif normalized[:len(synthetic)] != synthetic:
        raise AssertionError(("captured tile prefix differs from synthetic probe", tile["level"],
                              tile["terrain"], tile["flags"], tile["sourceLabel"], tile["position"], normalized, synthetic))
    overlays = normalized[len(synthetic):]
    if tile["objectIndex"] == 0:
        objectless_pairs += 1
        if overlays:
            raise AssertionError(("objectless captured tile has unexpected overlays", tile))
    else:
        map_object_pairs += 1
        if any(operation[0] != 2 for operation in overlays):
            raise AssertionError(("captured map-object overlay is not an icon", tile))
        overlay_icons += len(overlays)
assert (objectless_pairs, map_object_pairs, overlay_icons) == (61, 14, 6)
map_object_overrides = []
for tile in source_backed_tiles:
    if tile["sourceLabel"] != "level4-arrival-source" or tile["position"] != [11, 17]:
        continue
    x, y = tile["position"]
    operations = [op.copy() for op in tile["operations"][:2]]
    for op in operations:
        op[2] -= x * 32
        op[3] -= y * 32
    map_object_overrides.append({"level": tile["level"], "terrain": tile["terrain"], "flags": tile["flags"],
                                 "mapObjectFlags": tile["mapObjectFlags"], "operations": operations,
                                 "brushes": tile["brushes"]})
scene_fixture_path = EVIDENCE / "episode-2-generated-scenes-oracle.json.gz"
with gzip.open(scene_fixture_path, "rt", encoding="utf-8") as stream:
    scene_fixture = json.load(stream)
scene = next(frame for frame in scene_fixture["frames"] if frame["label"] == "level4-spider-arrival-1")
cell_ops = [op.copy() for op in scene["operations"] if op[2:4] == [11 * 32, 18 * 32]]
assert [op[:2] for op in cell_ops] == [[1, 37376], [2, 20], [2, 149]]
input_frame = next(frame for frame in scene_inputs["frames"] if frame["label"] == "level4-spider-arrival-1")
data = bytes.fromhex(input_frame["sourceDataSegment"])
cell_offset = 0x0CF2 + (18 * 64 + 11) * 3
object_index = data[cell_offset + 2]
object_handle = struct.unpack_from("<H", data, 0x4A66 + object_index * 2)[0]
object_record = next(bytes.fromhex(item["hex"]) for item in input_frame["sourceAllocations"]
                     if item["handle"] == object_handle)
for op in cell_ops[:2]:
    op[2] -= 11 * 32
    op[3] -= 18 * 32
map_object_overrides.append({"level": 4, "terrain": 34, "flags": 3,
                             "mapObjectFlags": object_record[4] & 0x7f,
                             "operations": cell_ops[:2],
                             "brushes": [brush for brush in scene["brushes"] if brush["id"] == 37376]})
map_object_overrides.sort(key=lambda item: item["mapObjectFlags"])
assert len(map_object_overrides) == 2 and map_object_overrides[0]["level"] == 4 and \
    (map_object_overrides[0]["terrain"], map_object_overrides[0]["flags"],
     map_object_overrides[0]["mapObjectFlags"]) == (34, 3, 3) and \
    map_object_overrides[0]["operations"][1][1] == 14 and map_object_overrides[0]["operations"][1][2:4] == [0, 0] and \
    map_object_overrides[1]["mapObjectFlags"] == 9 and map_object_overrides[1]["operations"][1][1] == 20


empty_scenes = []
for level in (3, 4, 5):
    empty = movement["additionalLevelStates"].get(str(level), movement["initial"])
    data = bytearray.fromhex(empty["dataSegment"])
    size = struct.unpack_from("<H", data, 0x0388)[0]
    assert struct.unpack_from("<H", data, 0x0096)[0] == level and size in (48, 56, 64)
    data[0x0CF2:0x0CF2 + 0x3000] = bytes(0x3000)
    data[0x4FD2:0x4FD4] = bytes(2)
    cpu.mem_write(base, bytes(data))
    painter["heap"].clear()
    pointer = 0xC000
    for allocation in empty["allocations"]:
        record = bytes.fromhex(allocation["hex"])
        pointer = (pointer + 1) & ~1
        assert pointer + len(record) < 0xE000
        painter["heap"][allocation["handle"]] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
        pointer += len(record)
    for name in ("brush_by_handle", "brush_info", "brush_specs", "bitmap_by_handle", "bitmap_dimensions",
                 "icon_by_handle", "brush_origins", "selected", "current_points"):
        painter[name].clear()
    painter["operations"].clear()
    painter["calls"].clear()
    painter["next_handles"].update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
    painter["api_hook"].__globals__["PAINT_WIDTH"] = painter["api_hook"].__globals__["PAINT_HEIGHT"] = size * 32
    painter["invoke"](1, 0x04CA)
    assert cpu.reg_read(UC_X86_REG_AX) == 1
    cpu.mem_write(base + 0x4EF4, bytes(52))
    painter["invoke"](17, 0x21AA)
    gender = cpu.mem_read(base + 0x4E28, 1)[0]
    player_icon = painter["new_handle"]("icon")
    painter["icon_by_handle"][player_icon] = 0x144 - int(gender == 0)
    cpu.mem_write(base + 0x4E2A, struct.pack("<H", player_icon))
    for offset, value in ((0x4A64, size), (0x4E6E, size), (0x4EE4, size), (0x3D06, size)):
        cpu.mem_write(base + offset, struct.pack("<H", value))
    for index in range(1, 20):
        handle = struct.unpack("<H", cpu.mem_read(base + 0x3D0E + index * 2, 2))[0]
        if handle in painter["brush_info"]:
            painter["brush_by_handle"].setdefault(handle, index)
            painter["brush_specs"][index] = painter["describe_brush"](handle, index)
    painter["invoke"](17, 0x03E0, (0, 1))
    operations = painter["operations"].copy()
    empty_scenes.append({
        "level": level,
        "dimensions": [size, size],
        "mapSha256": hashlib.sha256(data[0x0CF2:0x0CF2 + size * 64 * 3]).hexdigest(),
        "operations": operations,
        "operationsSha256": hashlib.sha256(json.dumps(operations, separators=(",", ":")).encode("ascii")).hexdigest(),
        "brushes": [painter["brush_specs"][key] for key in sorted(
            {op[1] for op in operations if op[0] in (1, 4) and op[1] in painter["brush_specs"]})],
    })

mosaic_scenes = []
result_selector_probes = []
for level in (3, 4, 5):
    source = movement["additionalLevelStates"].get(str(level), movement["initial"])
    data = bytearray.fromhex(source["dataSegment"])
    size = struct.unpack_from("<H", data, 0x0388)[0]
    assert struct.unpack_from("<H", data, 0x0096)[0] == level and size in (48, 56, 64)
    data[0x0CF2:0x0CF2 + 0x3000] = bytes(0x3000)
    data[0x4FD2:0x4FD4] = bytes(2)
    data[0x4A66:0x4A66 + 512] = bytes(512)
    visible_pairs = sorted((terrain, flags) for terrain, flags in pairs[level] if flags & 2)
    assert len(visible_pairs) <= size * size
    for cell_index, (terrain, flags) in enumerate(visible_pairs):
        y, x = divmod(cell_index, size)
        offset = 0x0CF2 + (y * 64 + x) * 3
        data[offset:offset + 3] = bytes((terrain, flags, 1))
    cpu.mem_write(base, bytes(data))
    painter["heap"].clear()
    pointer = 0xC000
    for allocation in source["allocations"]:
        record = bytes.fromhex(allocation["hex"])
        pointer = (pointer + 1) & ~1
        assert pointer + len(record) < 0xE000
        painter["heap"][allocation["handle"]] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
        pointer += len(record)
    map_object_handle = 0x5F00
    assert map_object_handle not in painter["heap"]
    pointer = (pointer + 1) & ~1
    map_object = bytearray.fromhex("0000000016000000")
    assert pointer + len(map_object) < 0xE000 and map_object_handle not in painter["heap"]
    painter["heap"][map_object_handle] = (pointer, len(map_object))
    cpu.mem_write(base + pointer, bytes(map_object))
    data[map_object_handle:map_object_handle + 2] = struct.pack("<H", pointer)
    cpu.mem_write(base + map_object_handle, struct.pack("<H", pointer))
    data[0x4A68:0x4A6A] = struct.pack("<H", map_object_handle)
    cpu.mem_write(base + 0x4A68, struct.pack("<H", map_object_handle))
    pointer += len(map_object)
    for name in ("brush_by_handle", "brush_info", "brush_specs", "bitmap_by_handle", "bitmap_dimensions",
                 "icon_by_handle", "brush_origins", "selected", "current_points"):
        painter[name].clear()
    painter["operations"].clear()
    painter["calls"].clear()
    painter["next_handles"].update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
    painter["api_hook"].__globals__["PAINT_WIDTH"] = painter["api_hook"].__globals__["PAINT_HEIGHT"] = size * 32
    painter["invoke"](1, 0x04CA)
    assert cpu.reg_read(UC_X86_REG_AX) == 1
    cpu.mem_write(base + 0x4EF4, bytes(52))
    painter["invoke"](17, 0x21AA)
    player_icon = painter["new_handle"]("icon")
    gender = data[0x4E28]
    painter["icon_by_handle"][player_icon] = 0x144 - int(gender == 0)
    cpu.mem_write(base + 0x4E2A, struct.pack("<H", player_icon))
    for offset, value in ((0x4A64, size), (0x4E6E, size), (0x4EE4, size), (0x3D06, size)):
        cpu.mem_write(base + offset, struct.pack("<H", value))
    for index in range(1, 20):
        handle = struct.unpack("<H", cpu.mem_read(base + 0x3D0E + index * 2, 2))[0]
        if handle in painter["brush_info"]:
            painter["brush_by_handle"].setdefault(handle, index)
            painter["brush_specs"][index] = painter["describe_brush"](handle, index)
    painter["invoke"](17, 0x03E0, (0, 1))
    operations = painter["operations"].copy()
    mosaic_scenes.append({
        "level": level,
        "dimensions": [size, size],
        "mapObjectIndex": 1,
        "mapObjectHandle": map_object_handle,
        "mapObjectRecordHex": map_object.hex(),
        "visiblePairs": [{"terrain": terrain, "flags": flags} for terrain, flags in visible_pairs],
        "dataSegment": bytes(data[:0x6000]).hex(),
        "operations": operations,
        "operationsSha256": hashlib.sha256(json.dumps(operations, separators=(",", ":")).encode("ascii")).hexdigest(),
        "brushes": [painter["brush_specs"][key] for key in sorted(
            {op[1] for op in operations if op[0] in (1, 4) and op[1] in painter["brush_specs"]})],
    })
    if level == 4:
        selector_probes = []
        target_index = visible_pairs.index((34, 3))
        target_y, target_x = divmod(target_index, size)
        target_offset = 0x0CF2 + (target_y * 64 + target_x) * 3
        for selector in (0, 3, 4, 9, 22):
            map_object[4] = selector
            cpu.mem_write(base + pointer - len(map_object) + 4, bytes([selector]))
            painter["operations"].clear()
            painter["calls"].clear()
            painter["invoke"](17, 0x089E, (0, 0x2222, target_offset))
            selected_operations = [op for op in painter["operations"] if op[2:4] == [target_x * 32, target_y * 32]]
            selector_probes.append({"selector": selector, "expectedIcon": data[0x0516 + selector],
                                    "operations": selected_operations,
                                    "operationsSha256": hashlib.sha256(json.dumps(
                                        selected_operations, separators=(",", ":")).encode("ascii")).hexdigest()})
        result_selector_probes = selector_probes

actor_source = next(frame for frame in scene_inputs["frames"] if frame["label"] == "level3-spider-route-3")
actor_data = bytearray.fromhex(actor_source["sourceDataSegment"])
actor_allocations = {item["handle"]: bytearray.fromhex(item["hex"])
                     for item in actor_source["sourceAllocations"]}
actor_objects = []
for index in range(1, 256):
    handle = struct.unpack_from("<H", actor_data, 0x4A66 + index * 2)[0]
    if handle == 0:
        continue
    record = actor_allocations[handle]
    assert len(record) == 8
    record[2:4] = bytes(2)
    actor_objects.append({"index": index, "handle": handle, "recordHex": record.hex()})
assert actor_objects and all(bytes.fromhex(item["recordHex"])[2:4] == bytes(2) for item in actor_objects)
actor_list_handle = struct.unpack_from("<H", actor_data, 0x4FD2)[0]
actor_list = actor_allocations[actor_list_handle]
actor_handles = [struct.unpack_from("<H", actor_list, 4 + index * 2)[0]
                 for index in range(struct.unpack_from("<H", actor_list)[0])]
# Move the first roster actor and its existing map-object link next to the player
# so this synthetic full-scene call exercises a visible creature draw.
actor = actor_allocations[actor_handles[0]]
actor_before = bytes(actor)
actor[22:24] = bytes((22, 16))
old_cell = 0x0CF2 + (21 * 64 + 40) * 3
new_cell = 0x0CF2 + (22 * 64 + 16) * 3
assert actor_data[old_cell + 2] == 21 and actor_data[new_cell + 2] == 0
actor_data[old_cell + 2] = 0
actor_data[new_cell + 2] = 21
actor_data_bytes = bytes(actor_data)

def capture_actor_overlay(label, records, data_segment, actor_handle, source_position, target_position, source_record):
    cpu.mem_write(base, bytes(0x10000))
    cpu.mem_write(base, data_segment)
    painter["heap"].clear()
    pointer = 0xC000
    for handle, record in sorted(records.items()):
        pointer = (pointer + 1) & ~1
        assert pointer + len(record) < 0xE000
        painter["heap"][handle] = (pointer, len(record))
        cpu.mem_write(base + pointer, bytes(record))
        pointer += len(record)
    for handle, (record_pointer, _) in painter["heap"].items():
        assert handle >= 0x6000
        cpu.mem_write(base + handle, struct.pack("<H", record_pointer))
    for name in ("brush_by_handle", "brush_info", "brush_specs", "bitmap_by_handle", "bitmap_dimensions",
                 "icon_by_handle", "brush_origins", "selected", "current_points", "font_handles"):
        painter[name].clear()
    painter["operations"].clear()
    painter["unresolved_bitmap_calls"].clear()
    painter["calls"].clear()
    width, height = struct.unpack_from("<HH", data_segment, 0x0388)
    painter["api_hook"].__globals__["PAINT_WIDTH"] = width * 32
    painter["api_hook"].__globals__["PAINT_HEIGHT"] = height * 32
    painter["next_handles"].update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
    painter["invoke"](1, 0x04CA)
    assert cpu.reg_read(UC_X86_REG_AX) == 1
    cpu.mem_write(base + 0x4EF4, bytes(52))
    painter["invoke"](17, 0x21AA)
    player_icon = painter["new_handle"]("icon")
    painter["icon_by_handle"][player_icon] = 0x144 - int(data_segment[0x4E28] == 0)
    cpu.mem_write(base + 0x4E2A, struct.pack("<H", player_icon))
    for offset, value in ((0x4A64, width), (0x4E6E, width), (0x4EE4, width), (0x3D06, height)):
        cpu.mem_write(base + offset, struct.pack("<H", value))
    for index in range(1, 20):
        handle = struct.unpack("<H", cpu.mem_read(base + 0x3D0E + index * 2, 2))[0]
        if handle in painter["brush_info"]:
            painter["brush_by_handle"].setdefault(handle, index)
            painter["brush_specs"][index] = painter["describe_brush"](handle, index)
    paint_data = bytes(cpu.mem_read(base, 0x6000))
    actor_pointer = painter["heap"][actor_handle][0]
    painter["invoke"](15, 0x5210, (actor_pointer,))
    draw_gate = cpu.reg_read(UC_X86_REG_AX) != 0
    painter["invoke"](17, 0x03E0, (0, 1))
    operations = painter["operations"].copy()
    icons = [operation[1] for operation in operations if operation[0] == 2]
    assert operations and icons[-1] == 0x144 - int(data_segment[0x4E28] == 0)
    if not draw_gate:
        assert icons == [2, 0x170, 2, 0x170, 0x144 - int(data_segment[0x4E28] == 0)]
    else:
        assert any(operation[0] == 3 for operation in operations)
    drawn_pointer, drawn_size = painter["heap"][actor_handle]
    drawn_actor = bytes(cpu.mem_read(base + drawn_pointer, drawn_size))
    return {
        "label": label,
        "sourceLabel": actor_source["label"],
        "level": actor_source["level"],
        "dimensions": [width, height],
        "dataSegment": paint_data.hex(),
        "allocations": [dict(handle=handle, hex=record.hex()) for handle, record in sorted(records.items())],
        "mapObjects": actor_objects,
        "actorDrawGate": draw_gate,
        "syntheticActorMove": {"handle": actor_handle, "species": records[actor_handle][1],
                                "from": source_position, "to": target_position, "heading": records[actor_handle][21],
                                "sourceRecordHex": source_record.hex(), "inputRecordHex": bytes(records[actor_handle]).hex(),
                                "recordAfterHex": drawn_actor.hex()},
        "operations": operations,
        "operationsSha256": hashlib.sha256(json.dumps(operations, separators=(",", ":")).encode("ascii")).hexdigest(),
        "brushes": [painter["brush_specs"][key] for key in sorted(
            {op[1] for op in operations if op[0] in (1, 4) and op[1] in painter["brush_specs"]})],
        "unresolvedBitmapCalls": painter["unresolved_bitmap_calls"],
    }

actor_overlay_scene = capture_actor_overlay("native-visible-actor-overlay-probe-with-empty-floor-content",
    actor_allocations, actor_data_bytes, actor_handles[0], [40, 21], [16, 22], actor_before)
mirrored_allocations = {handle: bytearray(record) for handle, record in actor_allocations.items()}
mirrored_data = bytearray(actor_data_bytes)
mirrored_data[old_cell + 2] = 21
mirrored_data[new_cell + 2] = 0
mirrored_actor = mirrored_allocations[actor_handles[1]]
mirrored_old_position = [mirrored_actor[23], mirrored_actor[22]]
mirrored_old_cell = 0x0CF2 + (mirrored_actor[22] * 64 + mirrored_actor[23]) * 3
assert mirrored_data[mirrored_old_cell + 2] == 22
mirrored_data[mirrored_old_cell + 2] = 0
mirrored_data[new_cell + 2] = 22
mirrored_allocations[actor_handles[0]][22:24] = actor_before[22:24]
mirrored_actor[22:24] = bytes((22, 16))
mirrored_actor[21] = 4
mirrored_actor_overlay_scene = capture_actor_overlay("native-mirrored-actor-overlay-probe-with-empty-floor-content",
    mirrored_allocations, bytes(mirrored_data), actor_handles[1], mirrored_old_position, [16, 22],
    bytes.fromhex(next(item["hex"] for item in actor_source["sourceAllocations"] if item["handle"] == actor_handles[1])))

# Put a valid single-item floor list on the mirrored actor's map object. Native
# 1088:08fa captures the bitmap composite and returns before its floor-list draw.
mirror_floor_allocations = {handle: bytearray(record) for handle, record in mirrored_allocations.items()}
mirror_floor_data = bytearray(mirrored_data)
mirror_object_index = mirror_floor_data[new_cell + 2]
mirror_object_handle = struct.unpack_from("<H", mirror_floor_data, 0x4A66 + mirror_object_index * 2)[0]
mirror_object = mirror_floor_allocations[mirror_object_handle]
assert struct.unpack_from("<H", mirror_object)[0] == actor_handles[1]
floor_records = floor_container = floor_item = None
for candidate in scene_inputs["frames"]:
    candidate_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in candidate["sourceAllocations"]}
    for source_object in candidate["sourceObjects"]:
        source_record = bytes.fromhex(source_object["recordHex"])
        root_handle = struct.unpack_from("<H", source_record, 2)[0]
        root = candidate_records.get(root_handle)
        if root is None or len(root) < 45 or (root[9] & 0x80) == 0:
            continue
        count, capacity = struct.unpack_from("<HH", root, 36)
        if count != 1 or capacity < 1 or len(root) < 45:
            continue
        item_handle = struct.unpack_from("<H", root, 43)[0]
        if item_handle in candidate_records:
            floor_records, floor_container, floor_item = candidate_records, root, candidate_records[item_handle]
            break
    if floor_item is not None:
        break
assert floor_records is not None and floor_container is not None and floor_item is not None
new_container_handle, new_item_handle = max(mirror_floor_allocations) + 1, max(mirror_floor_allocations) + 2
copied_container = bytearray(floor_container)
struct.pack_into("<H", copied_container, 43, new_item_handle)
struct.pack_into("<H", mirror_object, 2, new_container_handle)
mirror_floor_allocations[new_container_handle] = copied_container
mirror_floor_allocations[new_item_handle] = bytearray(floor_item)
mirrored_actor_floor_item_scene = capture_actor_overlay("native-mirrored-actor-floor-item-overlay",
    mirror_floor_allocations, bytes(mirror_floor_data), actor_handles[1], mirrored_old_position, [16, 22],
    bytes.fromhex(next(item["hex"] for item in actor_source["sourceAllocations"] if item["handle"] == actor_handles[1])))
mirrored_actor_floor_item_scene["mapObjects"] = [dict(item) for item in actor_objects]
next(item for item in mirrored_actor_floor_item_scene["mapObjects"] if item["index"] == mirror_object_index)["recordHex"] = mirror_object.hex()

image = painter["segments"][17]["original"]
data_segment = painter["segments"][27]["original"]
instruction_slices = {
    name: {"segmentIndex": 17, "offset": offset, "length": length,
           "sha256": hashlib.sha256(image[offset:offset + length]).hexdigest()}
    for name, offset, length in (("fullMapPainter", 0x03E0, 0x0374), ("tileRun", 0x0756, 0x00F9),
                                 ("solidFill", 0x0850, 0x004D), ("tilePainter", 0x08FA, 0x0573),
                                 ("tileDispatcher", 0x089E, 0x005C))
}
result = {
    "sourceSha256": SOURCE_SHA256,
    "movementFixtureSha256": hashlib.sha256(movement_bytes).hexdigest(),
    "terrainDefinitionsSha256": hashlib.sha256(data_segment[0xF5:0x4F5]).hexdigest(),
    "tilePairs": len(tiles),
    "tiles": tiles,
    "sourceBackedTilePairs": len(source_backed_tiles),
    "sourceBackedTiles": source_backed_tiles,
    "mapObjectOverrides": map_object_overrides,
    "mapObjectSelectorProbes": result_selector_probes,
    "sourceBackedTileChecks": {"viewportNormalizedPrefixPairs": len(source_backed_tiles),
                                "objectlessPairs": objectless_pairs,
                                "mapObjectPairs": map_object_pairs,
                                "appendedIcons": overlay_icons},
    "emptyGeneratedScenes": empty_scenes,
    "visibleTerrainMosaicScenes": mosaic_scenes,
    "actorOverlayScene": actor_overlay_scene,
    "mirroredActorOverlayScene": mirrored_actor_overlay_scene,
    "mirroredActorFloorItemScene": mirrored_actor_floor_item_scene,
    "instructionSlices": instruction_slices,
    "emulator": "Unicorn invokes native CASTLE2 1088:089e for visible and hidden terrain/flag pairs and 59 representative cells with captured level3-5 data and logical heaps restored; complete normal-color 1088:03e0 passes also capture empty maps and mixed visible terrain mosaics from level3,4 and5 native inputs, including indexed map objects with no actor or floor-content handle. Two controlled actor probes clear floor-content handles, move a captured level-three actor next to the player, and invoke the complete scene painter with standard and mirrored facing states; a third adds a valid single-item floor list to the mirrored actor's map object.",
    "limitations": ["The synthetic tile probes change only level and tile/flag bytes; unrelated world globals remain harness state. The 59 source-backed probes restore captured data and heaps but call 1088:089e in isolation. The three full-painter mosaics execute original 1088:03e0 over maps containing every source-observed terrain/flag pair with the visible bit set and empty actor/floor-content handles; they establish terrain ordering for empty map-object slots only. The first two controlled actor probes clear floor-content handles and move one actor beside the player; the third links a copied captured item list to the mirrored actor and shows no item icon before the native bitmap branch returns, although four STRETCHBLT calls remain unresolved by the harness. Other actor/floor shapes, floor piles, building anchors103..128, unobserved terrain/flag combinations, color modes and nonzero viewport remain uncaptured."],
}
encoded = json.dumps(result, separators=(",", ":")).encode("utf-8")
result["resultSha256"] = hashlib.sha256(encoded).hexdigest()
with OUTPUT.open("wb") as target:
    with gzip.GzipFile(filename="", mode="wb", fileobj=target, mtime=0) as stream:
        stream.write(json.dumps(result, separators=(",", ":")).encode("utf-8"))
print(json.dumps({"output": str(OUTPUT), "tilePairs": len(tiles), "mosaicScenes": len(mosaic_scenes),
                  "resultSha256": result["resultSha256"]}, indent=2))
