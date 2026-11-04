"""Compare the C2 native creature-display predicate with generated test maps."""
import contextlib
import gzip
import hashlib
import io
import json
import random
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-entity-visibility-oracle.json.gz"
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

cpu, base = painter["cpu"], painter["DATA_BASE"]
code = painter["segments"][15]["original"]
terrain = painter["segments"][17]["original"]
source_hash = hashlib.sha256(painter["source"]).hexdigest()
opaque = [tile for tile in range(256) if terrain[0xf6 + tile * 4] & 0x40]
transparent = [tile for tile in range(256) if not terrain[0xf6 + tile * 4] & 0x40]
assert opaque and transparent
base_terrain = transparent[0]

data = bytearray(65536)
empty_map = bytes((base_terrain, 0, 0)) * (64 * 64)
data[0x0cf2:0x0cf2 + 0x3000] = empty_map
cpu.mem_write(base, bytes(data))
rng = random.Random(0x2e0_161c)
cases = []
for index in range(1024):
    target = (rng.randrange(64), rng.randrange(64))
    player = (rng.randrange(64), rng.randrange(64))
    left, right = sorted((rng.randrange(64), rng.randrange(64)))
    top, bottom = sorted((rng.randrange(64), rng.randrange(64)))
    species = rng.randrange(121)
    map_mode = rng.randrange(2)
    reveal = rng.randrange(2)
    target_lit = rng.randrange(2)
    walls = []
    for _ in range(rng.randrange(65)):
        point = (rng.randrange(64), rng.randrange(64))
        if point not in (target, player):
            walls.append([point[0], point[1], rng.choice(opaque)])

    data[0x0cf2:0x0cf2 + 0x3000] = empty_map
    for x, y, tile in walls:
        data[0x0cf2 + (y * 64 + x) * 3] = tile
    target_offset = 0x0cf2 + (target[1] * 64 + target[0]) * 3
    data[target_offset + 1] = 4 if target_lit else 0
    data[0x4e23], data[0x4e22] = player
    struct.pack_into("<H", data, 0x4a48, reveal)
    for offset, value in ((0x4cee, top), (0x3d06, bottom), (0x3d92, left), (0x4ee4, right)):
        struct.pack_into("<H", data, offset, value)
    cpu.mem_write(base, bytes(data))
    actor = bytearray(38)
    actor[1] = species
    actor_offset = 0xf000
    cpu.mem_write(base + actor_offset, bytes(actor))
    painter["invoke"](8, 0x1626, (4 if map_mode else 0, target[0], target[1], actor_offset))
    cases.append({
        "target": list(target), "player": list(player), "bounds": [left, top, right, bottom],
        "species": species, "mapMode": bool(map_mode), "reveal": bool(reveal),
        "targetLit": bool(target_lit), "walls": walls,
        "visible": bool(cpu.reg_read(UC_X86_REG_AX)),
    })

slices = {
    "displayPredicate": (8, 0x1626, 141), "viewport": (8, 0x1266, 60),
    "distance": (8, 0x1176, 53), "displayRange": (15, 0x5162, 38),
    "lineOfSight": (17, 0x1504, 277), "lineCell": (17, 0x161c, 57),
    "tileOpacity": (17, 0x22e0, 42),
}
instruction_slices = {}
for name, (segment, offset, length) in slices.items():
    original = painter["segments"][segment]["original"]
    instruction_slices[name] = {
        "segmentIndex": segment, "offset": offset, "length": length,
        "sha256": hashlib.sha256(original[offset:offset + length]).hexdigest(),
    }
result = {
    "sourceSha256": source_hash,
    "baseTerrain": base_terrain,
    "terrainDefinitionsSha256": hashlib.sha256(terrain[0xf5:0xf5 + 256 * 4]).hexdigest(),
    "cases": cases,
    "instructionSlices": instruction_slices,
    "emulator": "Native C2 1040:1626 with original species/terrain tables and randomized viewport, lighting, reveal and wall states.",
}
encoded = json.dumps(result, separators=(",", ":")).encode("utf-8")
result["resultSha256"] = hashlib.sha256(encoded).hexdigest()
with OUTPUT.open("wb") as target_file:
    with gzip.GzipFile(filename="", mode="wb", fileobj=target_file, mtime=0) as stream:
        stream.write(json.dumps(result, separators=(",", ":")).encode("utf-8"))
print(json.dumps({"output": str(OUTPUT), "cases": len(cases), "visible": sum(row["visible"] for row in cases),
                  "resultSha256": result["resultSha256"]}, indent=2))
