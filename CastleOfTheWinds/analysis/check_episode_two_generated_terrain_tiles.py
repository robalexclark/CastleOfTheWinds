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
pairs = {(terrain, 0) for terrain in range(103)}
for state in [movement["initial"], *movement["traces"], *movement["additionalLevelTraces"],
              *movement["dueSequence"], *movement["levelFourSequence"],
              *movement["additionalLevelStates"].values()]:
    if "dataSegment" not in state:
        continue
    data = bytes.fromhex(state["dataSegment"])
    if struct.unpack_from("<H", data, 0x96)[0] not in (3, 4, 5):
        continue
    size = struct.unpack_from("<H", data, 0x388)[0]
    pairs.update((data[offset], data[offset + 1])
                 for y in range(size) for x in range(size)
                 for offset in (0x0CF2 + (y * 64 + x) * 3,))

cell = 0x0CF2 + (32 * 64 + 32) * 3
cpu.mem_write(base + 0x0CF2, bytes(64 * 64 * 3))
cpu.mem_write(base + 0x4CEE, struct.pack("<H", 32))
cpu.mem_write(base + 0x3D92, struct.pack("<H", 32))
cpu.mem_write(base + 0x4A64, struct.pack("<H", 64))
cpu.mem_write(base + 0x4E6E, struct.pack("<H", 64))
cpu.mem_write(base + 0x4EE4, struct.pack("<H", 64))
cpu.mem_write(base + 0x3D06, struct.pack("<H", 64))
tiles = []
for terrain, flags in sorted(pairs):
    cpu.mem_write(base + cell, bytes((terrain, flags, 0)))
    painter["operations"].clear()
    painter["calls"].clear()
    painter["invoke"](17, 0x089E, (2, 0x2222, cell))
    operations = painter["operations"].copy()
    brushes = [painter["brush_specs"][key] for key in sorted(
        {operation[1] for operation in operations if operation[0] in (1, 4) and operation[1] in painter["brush_specs"]})]
    tiles.append({
        "terrain": terrain,
        "flags": flags,
        "operations": operations,
        "operationsSha256": hashlib.sha256(json.dumps(operations, separators=(",", ":")).encode("ascii")).hexdigest(),
        "brushes": brushes,
    })

empty = movement["initial"]
data = bytearray.fromhex(empty["dataSegment"])
size = struct.unpack_from("<H", data, 0x0388)[0]
assert struct.unpack_from("<H", data, 0x0096)[0] == 5 and size == 64
for y in range(size):
    for x in range(size):
        data[0x0CF2 + (y * 64 + x) * 3 + 2] = 0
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
painter["PAINT_WIDTH"] = painter["PAINT_HEIGHT"] = size * 32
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
empty_scene_operations = painter["operations"].copy()
empty_scene = {
    "level": 5,
    "dimensions": [size, size],
    "mapSha256": hashlib.sha256(data[0x0CF2:0x0CF2 + size * 64 * 3]).hexdigest(),
    "operations": empty_scene_operations,
    "operationsSha256": hashlib.sha256(json.dumps(empty_scene_operations, separators=(",", ":")).encode("ascii")).hexdigest(),
    "brushes": [painter["brush_specs"][key] for key in sorted(
        {op[1] for op in empty_scene_operations if op[0] in (1, 4) and op[1] in painter["brush_specs"]})],
}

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
    "emptyGeneratedScene": empty_scene,
    "instructionSlices": instruction_slices,
    "emulator": "Unicorn invokes native CASTLE2 1088:089e with flag2 to skip floor objects and actor overlays, normal color mode, and a centered 64x64 map cell.",
    "limitations": ["The catalog covers terrain IDs0..102 with zero flags and terrain/flag pairs observed on captured generated levels3..5; building anchors103..128, unobserved flag combinations, map symbols, color modes and overlays are not generalized."],
}
encoded = json.dumps(result, separators=(",", ":")).encode("utf-8")
result["resultSha256"] = hashlib.sha256(encoded).hexdigest()
with OUTPUT.open("wb") as target:
    with gzip.GzipFile(filename="", mode="wb", fileobj=target, mtime=0) as stream:
        stream.write(json.dumps(result, separators=(",", ":")).encode("utf-8"))
print(json.dumps({"output": str(OUTPUT), "tilePairs": len(tiles),
                  "resultSha256": result["resultSha256"]}, indent=2))
