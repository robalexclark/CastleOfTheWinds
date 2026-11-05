"""Capture CASTLE2 item icon selection from its original item graphics handler."""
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
OUTPUT = EVIDENCE / "episode-2-item-graphics-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
SCENE_OUTPUTS = [EVIDENCE / name for name in (
    "episode-2-scene-oracle.json.gz", "episode-2-level1-scene-oracle.json.gz",
    "episode-2-level1-return-oracle.json.gz", "episode-2-new-player-oracle.json.gz",
    "episode-2-new-game-world-oracle.json.gz", "episode-2-player-movement-oracle.json.gz",
    "episode-2-level-transition-oracle.json.gz", "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in SCENE_OUTPUTS if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_scene.py"))
finally:
    for path in SCENE_OUTPUTS:
        if path in saved:
            path.write_bytes(saved[path])
        else:
            path.unlink(missing_ok=True)

assert hashlib.sha256(native["source"]).hexdigest() == SOURCE_HASH
cpu, data_base, invoke = native["cpu"], native["DATA_BASE"], native["invoke"]
icons = native["icon_by_handle"]
data_segment = bytearray(cpu.mem_read(data_base, 65536))
digest = hashlib.sha256()
cases = 0


def add(item_pointer):
    global cases
    invoke(10, 0x0CAA, (item_pointer,))
    handle = cpu.reg_read(native["UC_X86_REG_AX"])
    icon = icons[handle]
    digest.update(struct.pack("<H", icon))
    cases += 1


add(0)
knowledge_offsets = {1: 0x3D7C, 2: 0x3D8C, 3: 0x41F2, 4: 0x3D91}
for kind in list(range(21)) + [255]:
    for subtype in range(48):
        for flags in range(8):
            for known in range(2):
                item = bytearray(45)
                item[0], item[1], item[9] = kind, subtype, flags
                cpu.mem_write(data_base + 0x5000, bytes(item))
                for offset, length in ((0x3D7C, 32), (0x41F2, 8)):
                    cpu.mem_write(data_base + offset, bytes(length))
                knowledge = knowledge_offsets.get(kind)
                if known and knowledge is not None:
                    bit = bytes((1 << (subtype & 7),))
                    cpu.mem_write(data_base + knowledge + (subtype >> 3), bit)
                add(0x5000)

result = {
    "sourceSha256": SOURCE_HASH,
    "cases": cases,
    "resultsSha256": digest.hexdigest(),
    "order": "null; kind0..20 then255; subtype0..47; flags9=0..7; global knowledge absent/present",
    "instructionSlices": {
        "itemIconSelector": {"segmentIndex": 10, "offset": 0x0CAA, "length": 0x4ED,
                             "sha256": hashlib.sha256(native["segments"][10]["original"][0x0CAA:0x1197]).hexdigest()},
        "knowledgeLookup": {"segmentIndex": 10, "offset": 0x196C, "length": 0x90,
                            "sha256": hashlib.sha256(native["segments"][10]["original"][0x196C:0x19FC]).hexdigest()},
    },
    "limits": [
        "Original CASTLE2 1050:0caa and its 196c knowledge helper execute; LOADICON supplies the requested resource ID.",
        "Raw subtype coverage includes values outside factory ranges and proves selector behavior only, not item creation or GDI pixels.",
    ],
}
encoded = json.dumps(result, indent=2).encode("ascii") + b"\n"
with OUTPUT.open("wb") as raw:
    with gzip.GzipFile(fileobj=raw, mode="wb", mtime=0) as stream:
        stream.write(encoded)
print(json.dumps({"cases": cases, "resultsSha256": result["resultsSha256"], "output": str(OUTPUT)}, indent=2))
