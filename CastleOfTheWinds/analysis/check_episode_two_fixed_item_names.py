"""Capture CASTLE2 fixed-name item families from the original formatter."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_SS, UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-fixed-item-names.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

assert hashlib.sha256(native["source"]).hexdigest() == SOURCE_HASH
cpu, segments, data_base = native["cpu"], native["segments"], 0xD0000


def call(segment_index, offset, arguments):
    stack = 0xE000
    cpu.mem_write(data_base + stack, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment_index]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=3_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_SP)) == (0xD000, stack + 12)
    return cpu.reg_read(UC_X86_REG_AX)


def slice_info(segment_index, offset, length):
    code = segments[segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())


rows, digest = [], hashlib.sha256()
for kind, subtypes in ((17, (0,)), (19, (0, 1))):
    for subtype in subtypes:
        handle = call(10, 0x07C0, [64, subtype, kind, 0])
        assert handle in native["heap"]
        pointer, length = native["heap"][handle]
        original = bytes(cpu.mem_read(data_base + pointer, length))
        assert original[0:2] == bytes((kind, subtype))
        for flags in range(8):
            item = bytearray(original)
            item[9] = flags
            rows.append((kind, subtype, flags, bytes(item)))

# Kind20's recovered name path reads only kind and quality flags; this probes that
# formatter branch directly because the C2 factory does not create kind20 records.
for flags in range(8):
    item = bytearray(22)
    item[0], item[9] = 20, flags
    rows.append((20, 0, flags, bytes(item)))

names = []
for kind, subtype, flags, item in rows:
    cpu.mem_write(data_base + 0x9000, item)
    cpu.mem_write(data_base + 0x8000, struct.pack("<H", 0x9000))
    cpu.mem_write(data_base + 0x9400, bytes(256))
    call(12, 0x0808, [0, 1, 0x9400, 0x8000])
    text = bytes(cpu.mem_read(data_base + 0x9400, 256)).split(b"\0")[0]
    assert text
    names.append(dict(kind=kind, subtype=subtype, flags=flags, itemHex=item.hex(), text=text.decode("latin1")))
    digest.update(struct.pack("<BBB", kind, subtype, flags) + item + text)

result = dict(sourceSha256=SOURCE_HASH, cases=len(names), resultsSha256=digest.hexdigest(), names=names,
              factorySlice=slice_info(10, 0x07C0, 615), namingSlice=slice_info(12, 0x0808, 1535),
              limitations=["Kinds17 and19 use original mode64 factory records and all eight identification/quality flag values.",
                           "Kind20 formatter outputs use synthetic records because the C2 factory has no kind20 record constructor.",
                           "This fixture validates item-name formatting only, not every creation or use path for these kinds."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps({key: value for key, value in result.items() if key != "names"}, indent=2))
