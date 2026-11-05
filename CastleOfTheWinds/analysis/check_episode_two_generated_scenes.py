"""Capture native C2 scene operations on generated floors 3, 4 and 5."""
import contextlib
import copy
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-generated-scenes-oracle.json.gz"
INPUT_OUTPUT = EVIDENCE / "episode-2-generated-scene-inputs-oracle.json.gz"
SCENE_OUTPUTS = [EVIDENCE / name for name in (
    "episode-2-scene-oracle.json.gz", "episode-2-level1-scene-oracle.json.gz",
    "episode-2-level1-return-oracle.json.gz", "episode-2-new-player-oracle.json.gz",
    "episode-2-new-game-world-oracle.json.gz", "episode-2-player-movement-oracle.json.gz",
    "episode-2-level-transition-oracle.json.gz", "episode-2-level-two-entry-oracle.json.gz")]
SOURCE = ROOT / "castwind/castle2/CASTLE2.EXE"
SOURCE_SHA256 = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
MOVEMENT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
SPIDER_ROUTE = EVIDENCE / "episode-2-generated-spider-route-oracle.json.gz"
GENERATED_TERRAIN = EVIDENCE / "episode-2-generated-terrain-tiles-oracle.json.gz"


def floor_contents_hash(data, objects, records):
    digest = hashlib.sha256()
    objects_by_index = {obj["index"]: bytes.fromhex(obj["recordHex"]) for obj in objects}
    width, height = struct.unpack_from("<HH", data, 0x388)
    object_indexes, floor_indexes = set(), set()
    for y in range(height):
        for x in range(width):
            offset = 0x0CF2 + (y * 64 + x) * 3
            index = data[offset + 2]
            if index == 0:
                continue
            object_indexes.add(index)
            if data[offset + 1] & 2:
                floor_indexes.add(index)
    for index in sorted(object_indexes):
        digest.update(bytes([index]))
        map_object = objects_by_index.get(index)
        if map_object is None:
            digest.update(b"\0")
            continue
        normalized_map_object = bytearray(map_object)
        if len(normalized_map_object) >= 2:
            normalized_map_object[:2] = bytes(2)
        if len(normalized_map_object) >= 4:
            normalized_map_object[2:4] = bytes(2)
        digest.update(b"\1" + struct.pack("<I", len(normalized_map_object)) + normalized_map_object)
        if len(map_object) < 4:
            continue
        if index not in floor_indexes:
            continue
        root_handle = struct.unpack_from("<H", map_object, 2)[0]
        if root_handle == 0:
            digest.update(b"\0")
            continue
        digest.update(b"\1")
        root = records.get(root_handle)
        if root is None:
            digest.update(b"\2")
            continue
        if len(root) < 40 or (root[9] & 0x80) == 0:
            digest.update(b"\1" + struct.pack("<I", len(root)) + root)
            continue
        count, capacity = struct.unpack_from("<HH", root, 36)
        if count > capacity or len(root) < 40 + capacity * 5:
            digest.update(b"\1" + struct.pack("<I", len(root)) + root)
            continue
        normalized = bytearray(root)
        for slot in range(capacity):
            normalized[43 + slot * 5:45 + slot * 5] = bytes(2)
        digest.update(b"\1" + struct.pack("<I", len(normalized)) + normalized)
        for slot in range(count):
            item_handle = struct.unpack_from("<H", root, 43 + slot * 5)[0]
            item = records.get(item_handle) if item_handle else None
            if item is None:
                digest.update(b"\0")
            elif len(item) < 10:
                digest.update(b"\2\1" + struct.pack("<I", len(item)) + item)
            else:
                digest.update(b"\1" + struct.pack("<I", len(item)) + item[:2] + item[9:10])
    return digest.hexdigest()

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
with gzip.open(MOVEMENT, "rt", encoding="utf-8") as stream:
    movement = json.load(stream)

cases = []
additional_states = movement["additionalLevelStates"]
for level, state in additional_states.items():
    cases.append((f"level{level}-additional-source", state, {**state, "action": 0}))
for index, capture in enumerate(movement["additionalLevelTraces"]):
    level = capture["level"]
    source = (dict(dataSegment=capture["sourceDataSegment"], allocations=capture["sourceAllocations"])
              if capture.get("case") == "wake-roll-zero" else additional_states[str(level)])
    cases.append((f"level{level}-additional-{index + 1}", source, capture))
for index, capture in enumerate(movement["traces"]):
    cases.append((f"level5-independent-{index + 1}", movement["initial"], capture))
for field, label, initial in [("dueSequence", "level5-due", movement["initial"])]:
    source = initial
    for index, capture in enumerate(movement[field]):
        cases.append((f"{label}-{index + 1}", source, capture))
        source = capture
for field in ("levelFourSequence", "levelFourStairRoute"):
    for index, capture in enumerate(movement[field]):
        cases.append((f"{field}-{index + 1}", capture, capture))
with gzip.open(SPIDER_ROUTE, "rt", encoding="utf-8") as stream:
    route = json.load(stream)
source = route["input"]
for index, step in enumerate(route["steps"]):
    capture = {**step["output"], "action": step["action"]}
    cases.append((f"level3-spider-route-{index + 1}", source, capture))
    source = step["output"]
for index, step in enumerate(route["levelFourFirstMoves"]):
    cases.append((f"level4-spider-arrival-{index + 1}", route["levelFourArrival"],
                  {**step["output"], "action": step["action"]}))
for index, step in enumerate(route["levelFourSecondMoves"]):
    source = next(first["output"] for first in route["levelFourFirstMoves"]
                  if first["action"] == step["firstAction"])
    cases.append((f"level4-spider-frontier-{index + 1}", source,
                  {**step["output"], "action": step["action"]}))
for index, step in enumerate(route["levelFourThirdMoves"]):
    source = next(second["output"] for second in route["levelFourSecondMoves"]
                  if second["firstAction"] == step["firstAction"] and
                     second["action"] == step["secondAction"])
    cases.append((f"level4-spider-third-frontier-{index + 1}", source,
                  {**step["output"], "action": step["action"]}))
with gzip.open(EVIDENCE / "episode-2-level-two-story-event-oracle.json.gz", "rt", encoding="utf-8") as stream:
    story = json.load(stream)
descent = story["descent"]
states = [("level3-shade-story-arrival", {"dataSegment": descent["resultDataSegment"],
                                          "allocations": descent["allocations"], "action": 0})]
story_states = [story["levelThreeMove"], story["levelThreeFollowup"], *story["levelThreeContinuedMoves"],
                story["levelThreePickup"], *story["levelThreePostPickupMoves"]]
states.extend((f"level3-shade-story-step-{index + 1}", capture)
              for index, capture in enumerate(story_states))
managed_overrides = {0x0980: 0x3a, 0x0981: 0x0a, 0x0984: 0x80, 0x0985: 0x09,
                     0x0988: 0x84, 0x0989: 0x09, 0x098c: 0x88, 0x098d: 0x09,
                     0x0990: 0x8c, 0x0991: 0x09, 0x0994: 0x90, 0x0995: 0x09,
                     0x0998: 0x94, 0x0999: 0x09, 0x0a3a: 0xff, 0x0a3b: 0xff}
for label, capture in states:
    state = {"dataSegment": capture["dataSegment"], "allocations": capture["allocations"],
             "action": capture.get("action", 0)}
    cases.append((label, state, state))
    data = bytearray.fromhex(capture["dataSegment"])
    for offset, value in managed_overrides.items(): data[offset] = value
    data[0x4186:0x419a] = bytes(0x14)
    data[0x4ef8:0x4f20] = bytes(0x28)
    managed_state = {**state, "dataSegment": data.hex()}
    cases.append((f"{label}-managed-memory", managed_state, managed_state))
    if label == "level3-shade-story-arrival":
        for offset, delta in ((0x4E02, -1), (0x4E04, 1), (0x4E06, -1), (0x4E08, 1)):
            variant = bytearray(data)
            value = struct.unpack_from("<H", variant, offset)[0]
            struct.pack_into("<H", variant, offset, value + delta)
            cases.append((f"{label}-managed-memory-player-stat-{offset:04x}",
                          {**state, "dataSegment": variant.hex()},
                          {**managed_state, "dataSegment": variant.hex()}))
pile_source = copy.deepcopy(next(capture for label, _, capture in cases if label == "level3-spider-route-20"))
pile_data = bytes.fromhex(pile_source["dataSegment"])
pile_records = {item["handle"]: bytearray.fromhex(item["hex"]) for item in pile_source["allocations"]}
pile_cell = (15, 19)
cell_offset = 0x0CF2 + (pile_cell[1] * 64 + pile_cell[0]) * 3
object_index = pile_data[cell_offset + 2]
assert pile_data[cell_offset + 1] == 2 and object_index == 17
object_handle = struct.unpack_from("<H", pile_data, 0x4A66 + object_index * 2)[0]
container_handle = struct.unpack_from("<H", pile_records[object_handle], 2)[0]
container = pile_records[container_handle]
count, capacity = struct.unpack_from("<HH", container, 36)
assert count == 1 and capacity == 1
item_handle = struct.unpack_from("<H", container, 43)[0]
second_item_handle = max(pile_records) + 1
second_item = pile_records[item_handle].copy()
if capacity < 2:
    container.extend(bytes(50 - len(container)))
    struct.pack_into("<H", container, 38, 2)
struct.pack_into("<H", container, 36, 2)
struct.pack_into("<H", container, 48, second_item_handle)
pile_source["allocations"].append({"handle": second_item_handle, "hex": second_item.hex()})
next(item for item in pile_source["allocations"] if item["handle"] == container_handle)["hex"] = container.hex()
cases.append(("level3-native-generic-pile-overlay", pile_source, pile_source))
assert len(cases) == 694
cpu, base, heap = painter["cpu"], painter["DATA_BASE"], painter["heap"]
frames = []
native_select_trace = None
for label, source, capture in cases:
    data = bytes.fromhex(capture["dataSegment"])
    level = struct.unpack_from("<H", data, 0x96)[0]
    width, height = struct.unpack_from("<HH", data, 0x388)
    assert level in (3, 4, 5) and width == height and width in (48, 56, 64)
    allocations = capture["allocations"]
    heap.clear()
    pointer = 0xC000
    for allocation in allocations:
        record = bytes.fromhex(allocation["hex"])
        pointer = (pointer + 1) & ~1
        if pointer + len(record) >= 0xE000:
            raise AssertionError("Native scene fixture records overlap the Win16 call stack.")
        heap[allocation["handle"]] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
        pointer += len(record)
    cpu.mem_write(base, data[:0x6000])
    for handle, (record_pointer, _) in heap.items():
        if handle < 0x6000:
            raise AssertionError(f"Native scene handle overlaps C2 game data: {handle:#06x}")
        cpu.mem_write(base + handle, struct.pack("<H", record_pointer))
    for name in ("brush_by_handle", "brush_info", "brush_specs", "bitmap_by_handle", "bitmap_dimensions",
                 "icon_by_handle", "brush_origins", "selected", "current_points", "font_handles"):
        painter[name].clear()
    painter["operations"].clear()
    painter["unresolved_bitmap_calls"].clear()
    painter["calls"].clear()
    painter["next_handles"].update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
    painter["api_hook"].__globals__["PAINT_WIDTH"] = width * 32
    painter["api_hook"].__globals__["PAINT_HEIGHT"] = height * 32
    painter["invoke"](1, 0x04CA)
    assert cpu.reg_read(UC_X86_REG_AX) == 1
    cpu.mem_write(base + 0x4EF4, bytes(52))
    painter["invoke"](17, 0x21AA)
    gender = cpu.mem_read(base + 0x4E28, 1)[0]
    player_icon = painter["new_handle"]("icon")
    painter["icon_by_handle"][player_icon] = 0x144 - int(gender == 0)
    cpu.mem_write(base + 0x4E2A, struct.pack("<H", player_icon))
    for offset, value in ((0x4A64, width), (0x4E6E, width), (0x4EE4, width), (0x3D06, height)):
        cpu.mem_write(base + offset, struct.pack("<H", value))
    for index in range(1, 20):
        handle = struct.unpack("<H", cpu.mem_read(base + 0x3D0E + index * 2, 2))[0]
        if handle in painter["brush_info"]:
            painter["brush_by_handle"].setdefault(handle, index)
            painter["brush_specs"][index] = painter["describe_brush"](handle, index)
    if label == "level3-shade-story-step-9-managed-memory":
        original_return = painter["return_from_api"]

        def trace_select_return(pop, ax=0):
            global native_select_trace
            captured = painter["calls"][-1][:3] == ["SELECTOBJECT", 0x694B, 0x3100]
            if captured:
                bp = cpu.reg_read(UC_X86_REG_BP)
                saved_bp = struct.unpack("<H", cpu.mem_read(base + bp, 2))[0]
                parent_bp = (saved_bp - 1) & 0xFFFF
                return_offset, return_selector = struct.unpack("<HH", cpu.mem_read(base + bp + 2, 4))
                index = struct.unpack("<H", cpu.mem_read(base + parent_bp - 0x0C, 2))[0]
                source_offset = (0x4EF4 + index * 2) & 0xFFFF
                native_select_trace = {
                    "api": "SelectObject",
                    "requestedHandle": 0x694B,
                    "deviceContext": 0x3100,
                    "caller": {"segment": 0x1088, "offset": 0x0CBB},
                    "returnAddress": {"selector": return_selector, "offset": return_offset},
                    "callerLocalIndex": index,
                    "sourceOffset": source_offset,
                    "sourceValue": struct.unpack("<H", cpu.mem_read(base + source_offset, 2))[0],
                }
            result = original_return(pop, ax)
            if captured:
                native_select_trace["returnValue"] = cpu.reg_read(UC_X86_REG_AX)
            return result

        painter["api_hook"].__globals__["return_from_api"] = trace_select_return
    painter["invoke"](17, 0x03E0, (0, 1))
    if label == "level3-shade-story-step-9-managed-memory":
        painter["api_hook"].__globals__["return_from_api"] = original_return
        expected_trace = {"api": "SelectObject", "requestedHandle": 0x694B, "deviceContext": 0x3100,
                          "caller": {"segment": 0x1088, "offset": 0x0CBB},
                          "returnAddress": {"selector": painter["segments"][17]["address"] >> 4,
                                            "offset": 0x0CBE},
                          "callerLocalIndex": 0xFFD0, "sourceOffset": 0x4E94, "sourceValue": 0x694B,
                          "returnValue": 0}
        assert native_select_trace == expected_trace, native_select_trace
        assert not any(call[0] == "GETOBJECT" and call[-1] == 0x694B for call in painter["calls"])
    operations = painter["operations"].copy()
    assert operations
    if label == "level3-shade-story-step-9-managed-memory":
        assert struct.unpack_from("<H", data, 0x4E94)[0] == 0x694B
        assert ["SELECTOBJECT", 0x694B, 0x3100] in painter["calls"]
    records = {allocation["handle"]: bytes.fromhex(allocation["hex"]) for allocation in allocations}
    list_handle = struct.unpack_from("<H", data, 0x4FD2)[0]
    actor_list = records[list_handle]
    actor_count = struct.unpack_from("<H", actor_list)[0]
    actors = [(struct.unpack_from("<H", actor_list, 4 + index * 2)[0],
               records[struct.unpack_from("<H", actor_list, 4 + index * 2)[0]])
              for index in range(actor_count)]
    actor_digest = hashlib.sha256(b"".join(struct.pack("<H", handle) + record for handle, record in actors)).hexdigest()
    source_objects = []
    for index in range(1, 256):
        handle = struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]
        if handle in records:
            source_objects.append((index, records[handle]))
    source_object_digest = hashlib.sha256(b"".join(bytes([index]) + record for index, record in source_objects)).hexdigest()
    source_object_records = [{"index": index, "recordHex": record.hex()} for index, record in source_objects]
    floor_digest = floor_contents_hash(data, source_object_records, records)
    objects = []
    for index in range(1, 256):
        handle = struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]
        if handle:
            objects.append({"index": index, "recordHex": records[handle].hex()})
    brushes = [painter["brush_specs"][key] for key in sorted(
        {op[1] for op in operations if op[0] in (1, 4) and op[1] in painter["brush_specs"]})]
    frames.append({
        "label": label,
        "level": level,
        "dimensions": [width, height],
        "movementAction": capture["action"],
        "dataSegmentSha256": hashlib.sha256(data).hexdigest(),
        # The native painter call tree references globals below 0x5000; higher DS bytes hold emulator stack scratch.
        "gameDataSha256": hashlib.sha256(data[:0x6000]).hexdigest(),
        "sceneInputSha256": hashlib.sha256(data[:0x4E02] + bytes(8) + data[0x4E0A:0x6000]).hexdigest(),
        "mapSha256": hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
        "creatureRecordsSha256": actor_digest,
        "sourceObjectsSha256": source_object_digest,
        "floorContentsSha256": floor_digest,
        "playerPosition": [data[0x4E23], data[0x4E22]],
        "objects": objects,
        "operationCount": len(operations),
        "operationsSha256": hashlib.sha256(json.dumps(operations, separators=(",", ":")).encode("ascii")).hexdigest(),
        "operations": operations,
        "brushes": brushes,
        "nativeCalls": painter["calls"].copy(),
        "unresolvedBitmapCalls": painter["unresolved_bitmap_calls"].copy(),
        "nativeSelectObjectTrace": native_select_trace if label == "level3-shade-story-step-9-managed-memory" else None,
        "sourceDataSegment": data[:0x6000].hex(),
        "sourceAllocations": allocations,
    })

unique_frames = {}
for frame in frames:
    key = tuple(frame[name] for name in ("level", "mapSha256", "creatureRecordsSha256",
                                         "sourceObjectsSha256", "floorContentsSha256", "sceneInputSha256")) + tuple(frame["playerPosition"])
    if key in unique_frames:
        assert all(unique_frames[key][name] == frame[name]
                   for name in ("operationsSha256", "brushes", "nativeCalls", "objects"))
    else:
        unique_frames[key] = frame
frames = list(unique_frames.values())
assert 0 < len(frames) <= len(cases)
scene_inputs = []
for frame in frames:
    source_data = bytes.fromhex(frame["sourceDataSegment"])
    source_records = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                      for allocation in frame["sourceAllocations"]}
    source_objects = []
    for index in range(1, 256):
        handle = struct.unpack_from("<H", source_data, 0x4A66 + index * 2)[0]
        if handle in source_records:
            source_objects.append({"index": index, "handle": handle, "recordHex": source_records[handle].hex()})
    scene_inputs.append({**{name: frame[name] for name in ("label", "level", "sceneInputSha256", "mapSha256",
                                                              "creatureRecordsSha256", "sourceObjectsSha256",
                                                              "floorContentsSha256",
                                                              "playerPosition", "sourceDataSegment", "sourceAllocations")},
                         "sourceObjects": source_objects})
for frame in frames:
    del frame["sourceDataSegment"]
    del frame["sourceAllocations"]

image = painter["segments"][17]["original"]
instruction_slices = {
    name: {"segmentIndex": 17, "offset": offset, "length": length,
           "sha256": hashlib.sha256(image[offset:offset + length]).hexdigest()}
    for name, offset, length in (("fullMapPainter", 0x03E0, 0x0379),
                                 ("tileRunPainter", 0x0756, 0x00F9),
                                 ("tilePainter", 0x08FA, 0x0573),
                                 ("tileDispatch", 0x089E, 0x001A),
                                 ("compatibleBitmapBlit", 0x0E74, 0x007A))
}
result = {
    "sourceSha256": SOURCE_SHA256,
    "movementFixtureSha256": hashlib.sha256(MOVEMENT.read_bytes()).hexdigest(),
    "spiderRouteFixtureSha256": hashlib.sha256(SPIDER_ROUTE.read_bytes()).hexdigest(),
    "storyRouteFixtureSha256": hashlib.sha256((EVIDENCE / "episode-2-level-two-story-event-oracle.json.gz").read_bytes()).hexdigest(),
    "frames": frames,
    "instructionSlices": instruction_slices,
    "nativeSelectObjectTrace": native_select_trace,
    "emulator": "Unicorn executes CASTLE2 1088:03e0 over captured generated-floor states: independent moves, sequential level-three/four/five routes, species97 wake outcomes and the level-two story descent into level three; Win16 paint bounds and GDI/resource handles use the existing bounded scene harness.",
    "sceneInputExcludedRanges": [[0x4e02, 8]],
    "limitations": ["The native scene-input digest excludes only player HP, maximum HP, mana and maximum mana (DS:4e02..4e09); four native variants at the managed level-three story arrival reproduce the same paint operations. Other game data remains part of the exact scene-input key.",
                    "The captures establish painter outputs only for these 48 generated-floor map/actor states; they do not generalize tile, item or actor composition to other seeds or movement states.",
                    "For level3-shade-story-step-9-managed-memory, native 1088:0cbb indexes DS:4ef4 with wrapped index 0xffd0, resolving SelectObject handle 0x694b from DS:4e94. The bounded SelectObject shim accepts this unresolved handle; subsequent GetObject/BitBlt calls are shim-contingent and are not native evidence. Scene runtime refuses this state.",
                    "Full-map paint bounds and original Windows/browser pixel equivalence remain synthetic or unverified."],
}
encoded = json.dumps(result, separators=(",", ":")).encode("utf-8")
result["resultSha256"] = hashlib.sha256(encoded).hexdigest()
with OUTPUT.open("wb") as target:
    with gzip.GzipFile(filename="", mode="wb", fileobj=target, mtime=0) as stream:
        stream.write(json.dumps(result, separators=(",", ":")).encode("utf-8"))
inputs_result = {"sourceSha256": SOURCE_SHA256, "sceneFixtureSha256": hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                 "frames": scene_inputs}
inputs_encoded = json.dumps(inputs_result, separators=(",", ":")).encode("utf-8")
inputs_result["resultSha256"] = hashlib.sha256(inputs_encoded).hexdigest()
with INPUT_OUTPUT.open("wb") as target:
    with gzip.GzipFile(filename="", mode="wb", fileobj=target, mtime=0) as stream:
        stream.write(json.dumps(inputs_result, separators=(",", ":")).encode("utf-8"))
print(json.dumps({"output": str(OUTPUT), "inputOutput": str(INPUT_OUTPUT), "inputFrames": len(scene_inputs),
                  "inputResultSha256": inputs_result["resultSha256"],
                  "inputCompressedSha256": hashlib.sha256(INPUT_OUTPUT.read_bytes()).hexdigest(),
                  "frames": len(frames)}, indent=2))
