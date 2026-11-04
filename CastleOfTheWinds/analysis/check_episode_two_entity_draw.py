"""Compare C2's native per-actor scene draw gate with randomized records."""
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
OUTPUT = EVIDENCE / "episode-2-entity-draw-oracle.json.gz"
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

cpu, base, segments = painter["cpu"], painter["DATA_BASE"], painter["segments"]
code = segments[15]["original"]
definitions = code[0xc2:0xc2 + 256 * 0x12]
source_hash = hashlib.sha256(painter["source"]).hexdigest()
rng = random.Random(0x1078_5210)
data = bytearray(65536)
cases = []
for index in range(2048):
    species = rng.randrange(256)
    actor = bytearray(rng.randbytes(38))
    actor[1] = species
    actor[10] = rng.randrange(256)
    actor[21] = 0xff if index < 256 else rng.randrange(256)
    actor[23] = rng.randrange(64)
    data[0x4e23] = rng.randrange(64)
    cpu.mem_write(base, bytes(data))
    actor_offset = 0xf000
    cpu.mem_write(base + actor_offset, bytes(actor))
    painter["invoke"](15, 0x5210, (actor_offset,))
    cases.append({"species": species, "flags": actor[10], "heading": actor[21],
                  "actorX": actor[23], "playerX": data[0x4e23],
                  "draw": bool(cpu.reg_read(UC_X86_REG_AX))})

icons = []
for species in range(256):
    painter["invoke"](15, 0x3e0c, (species,))
    handle = cpu.reg_read(UC_X86_REG_AX)
    icons.append({"species": species, "resourceId": painter["icon_by_handle"][handle]})

result = {
    "sourceSha256": source_hash,
    "creatureDefinitionsSha256": hashlib.sha256(definitions).hexdigest(),
    "cases": cases,
    "speciesIcons": icons,
    "instructionSlices": {
        "iconResourceResolver": {"segmentIndex": 15, "offset": 0x3e0c, "length": 0x2e,
                                 "sha256": hashlib.sha256(code[0x3e0c:0x3e3a]).hexdigest()},
        "actorDrawGate": {"segmentIndex": 15, "offset": 0x5210, "length": 0x4f,
                          "sha256": hashlib.sha256(code[0x5210:0x525f]).hexdigest()},
        "traitPredicate": {"segmentIndex": 15, "offset": 0x50d6, "length": 0x3a,
                           "sha256": hashlib.sha256(code[0x50d6:0x5110]).hexdigest()},
    },
    "emulator": "Unicorn executes original C2 1078:5210 and 1078:50d6 over deterministic randomized actor records and player X values.",
}
encoded = json.dumps(result, separators=(",", ":")).encode("utf-8")
result["resultSha256"] = hashlib.sha256(encoded).hexdigest()
with OUTPUT.open("wb") as target:
    with gzip.GzipFile(filename="", mode="wb", fileobj=target, mtime=0) as stream:
        stream.write(json.dumps(result, separators=(",", ":")).encode("utf-8"))
print(json.dumps({"output": str(OUTPUT), "cases": len(cases), "drawn": sum(row["draw"] for row in cases),
                  "resultSha256": result["resultSha256"]}, indent=2))
