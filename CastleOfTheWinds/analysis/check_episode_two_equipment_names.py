"""Execute CASTLE2's original equipment naming, text lookup and formatter."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "equipment-names-oracle-episode-2.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

source = n["source"]
assert hashlib.sha256(source).hexdigest() == SOURCE_HASH
cpu, segments, data_base = n["cpu"], n["segments"], 0xD0000


def call(segment_index, offset, arguments):
    sp = 0xE000
    cpu.mem_write(data_base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment_index]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)


def names_for(flag_values):
    names, digest = [], hashlib.sha256()
    for kind, count in ((6, 18), (7, 11), (8, 14), (9, 9), (10, 3), (11, 7)):
        for subtype in range(count):
            for flags in flag_values:
                item = bytearray(22)
                item[0], item[1], item[9] = kind, subtype, flags
                cpu.mem_write(data_base + 0x9000, bytes(item))
                cpu.mem_write(data_base + 0x8000, struct.pack("<H", 0x9000))
                cpu.mem_write(data_base + 0x9400, bytes(256))
                call(12, 0x808, [0, 1, 0x9400, 0x8000])
                text = bytes(cpu.mem_read(data_base + 0x9400, 256)).split(b"\0")[0]
                assert text and len(text) < 255
                digest.update(struct.pack("<H", len(text)) + text)
                names.append(dict(kind=kind, subtype=subtype, flags=flags, text=text.decode("latin1")))
    return names, digest.hexdigest()


known, known_digest = names_for((1, 3, 5, 7))
unidentified, unidentified_digest = names_for((0, 2, 4, 6))

result = dict(sourceSha256=SOURCE_HASH, cases=len(known), resultsSha256=known_digest,
              names=known, unidentifiedCases=len(unidentified),
              unidentifiedResultsSha256=unidentified_digest, unidentifiedNames=unidentified,
              limitations=[
                  "Actual CASTLE2 1078:0808 equipment naming, 1060:0000 text lookup and formatter execute in base-name mode1.",
                  "Only ordinary equipment kinds6..11; custom-name handle resolution, other item categories and full detail screens remain separate.",
                  "Known flags1/3/5/7 and unidentified flags0/2/4/6 cover all captured subtype/quality combinations."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps({key: value for key, value in result.items()
                  if key not in ("names", "unidentifiedNames")}, indent=2))
