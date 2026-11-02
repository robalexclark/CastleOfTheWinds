"""Capture native C2 scene operations on generated floors 3, 4 and 5."""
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
OUTPUT = EVIDENCE / "episode-2-generated-scenes-oracle.json.gz"
SCENE_OUTPUTS = [EVIDENCE / name for name in (
    "episode-2-scene-oracle.json.gz", "episode-2-level1-scene-oracle.json.gz",
    "episode-2-level1-return-oracle.json.gz", "episode-2-new-player-oracle.json.gz",
    "episode-2-new-game-world-oracle.json.gz", "episode-2-player-movement-oracle.json.gz",
    "episode-2-level-transition-oracle.json.gz", "episode-2-level-two-entry-oracle.json.gz")]
SOURCE = ROOT / "castwind/castle2/CASTLE2.EXE"
SOURCE_SHA256 = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
MOVEMENT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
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
with gzip.open(MOVEMENT, "rt", encoding="utf-8") as stream:
    movement = json.load(stream)

cases = []
additional_states = movement["additionalLevelStates"]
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
assert len(cases) == 647
cpu, base, heap = painter["cpu"], painter["DATA_BASE"], painter["heap"]
frames = []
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
    cpu.mem_write(base, data)
    for name in ("brush_by_handle", "brush_info", "brush_specs", "bitmap_by_handle", "bitmap_dimensions",
                 "icon_by_handle", "brush_origins", "selected", "current_points"):
        painter[name].clear()
    painter["operations"].clear()
    painter["calls"].clear()
    painter["next_handles"].update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
    painter["PAINT_WIDTH"] = width * 32
    painter["PAINT_HEIGHT"] = height * 32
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
    painter["invoke"](17, 0x03E0, (0, 1))
    operations = painter["operations"].copy()
    assert operations
    records = {allocation["handle"]: bytes.fromhex(allocation["hex"]) for allocation in allocations}
    list_handle = struct.unpack_from("<H", data, 0x4FD2)[0]
    actor_list = records[list_handle]
    actor_count = struct.unpack_from("<H", actor_list)[0]
    actors = [(struct.unpack_from("<H", actor_list, 4 + index * 2)[0],
               records[struct.unpack_from("<H", actor_list, 4 + index * 2)[0]])
              for index in range(actor_count)]
    actor_digest = hashlib.sha256(b"".join(struct.pack("<H", handle) + record for handle, record in actors)).hexdigest()
    object_data = data
    object_records = records
    if not label.startswith("level3-spider-route-"):
        object_data = bytes.fromhex(source["dataSegment"])
        object_records = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                          for allocation in source["allocations"]}
    source_objects = []
    for index in range(1, 256):
        handle = struct.unpack_from("<H", object_data, 0x4A66 + index * 2)[0]
        if handle in object_records:
            source_objects.append((index, object_records[handle]))
    source_object_digest = hashlib.sha256(b"".join(bytes([index]) + record for index, record in source_objects)).hexdigest()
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
        "mapSha256": hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
        "creatureRecordsSha256": actor_digest,
        "sourceObjectsSha256": source_object_digest,
        "playerPosition": [data[0x4E23], data[0x4E22]],
        "objects": objects,
        "operationCount": len(operations),
        "operationsSha256": hashlib.sha256(json.dumps(operations, separators=(",", ":")).encode("ascii")).hexdigest(),
        "operations": operations,
        "brushes": brushes,
        "nativeCalls": painter["calls"].copy(),
    })

unique_frames = {}
for frame in frames:
    key = tuple(frame[name] for name in ("level", "mapSha256", "creatureRecordsSha256",
                                         "sourceObjectsSha256", "gameDataSha256")) + tuple(frame["playerPosition"])
    if key in unique_frames:
        assert all(unique_frames[key][name] == frame[name]
                   for name in ("operationsSha256", "brushes", "nativeCalls", "objects"))
    else:
        unique_frames[key] = frame
frames = list(unique_frames.values())
assert len(frames) == 479

image = painter["segments"][17]["original"]
instruction_slices = {
    name: {"segmentIndex": 17, "offset": offset, "length": length,
           "sha256": hashlib.sha256(image[offset:offset + length]).hexdigest()}
    for name, offset, length in (("fullMapPainter", 0x03E0, 0x0379),
                                 ("tileRunPainter", 0x0756, 0x00F9),
                                 ("tilePainter", 0x08FA, 0x0573),
                                 ("tileDispatch", 0x089E, 0x001A))
}
result = {
    "sourceSha256": SOURCE_SHA256,
    "movementFixtureSha256": hashlib.sha256(MOVEMENT.read_bytes()).hexdigest(),
    "spiderRouteFixtureSha256": hashlib.sha256(SPIDER_ROUTE.read_bytes()).hexdigest(),
    "frames": frames,
    "instructionSlices": instruction_slices,
    "emulator": "Unicorn executes CASTLE2 1088:03e0 over captured generated-floor states: independent moves, sequential level-three/four/five routes and species97 wake outcomes; Win16 paint bounds and GDI/resource handles use the existing bounded scene harness.",
    "limitations": ["The captures establish painter outputs only for these 30 generated-floor map/actor states; they do not generalize tile, item or actor composition to other seeds or movement states.",
                    "Full-map paint bounds and original Windows/browser pixel equivalence remain synthetic or unverified."],
}
encoded = json.dumps(result, separators=(",", ":")).encode("utf-8")
result["resultSha256"] = hashlib.sha256(encoded).hexdigest()
with OUTPUT.open("wb") as target:
    with gzip.GzipFile(filename="", mode="wb", fileobj=target, mtime=0) as stream:
        stream.write(json.dumps(result, separators=(",", ":")).encode("utf-8"))
print(json.dumps({"output": str(OUTPUT), "frames": [(f["level"], f["operationCount"], f["operationsSha256"]) for f in frames]}, indent=2))
