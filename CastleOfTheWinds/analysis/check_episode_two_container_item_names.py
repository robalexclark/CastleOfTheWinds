"""Capture CASTLE2 base names for cloaks and container records."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import (
    UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP,
    UC_X86_REG_SS,
)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-container-item-names.json.gz"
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

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments, data_base = n["cpu"], n["heap"], n["segments"], 0xD0000
FACTORY_SEGMENT, NAMING_SEGMENT, DEFINITIONS_SEGMENT = 10, 12, 12


def call(segment_index, offset, arguments):
    sp = 0xE000
    cpu.mem_write(data_base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment_index]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=3_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)


def instruction_slice(segment_index, offset, length):
    code = segments[segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())


def reset():
    cpu.mem_write(data_base, n["level_two_data"])
    heap.clear(); heap.update(n["level_two_heap"])
    for allocation in n["level_two_allocations"]:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer, length = heap[handle]
        assert len(raw) == length
        cpu.mem_write(data_base + pointer, raw)
    hook = n["hook"].__globals__
    hook["next_handle"] = max(heap) + 2
    hook["next_pointer"] = max(pointer + ((length + 15) & ~15) for pointer, length in heap.values())
    n["status_calls"].clear(); n["user_calls"].clear()


def base_name(item, mode=1):
    cpu.mem_write(data_base + 0x9000, bytes(item))
    cpu.mem_write(data_base + 0x8000, struct.pack("<H", 0x9000))
    cpu.mem_write(data_base + 0x9400, bytes(256))
    call(NAMING_SEGMENT, 0x808, [0, mode, 0x9400, 0x8000])
    text = bytes(cpu.mem_read(data_base + 0x9400, 256)).split(b"\0")[0]
    assert text and len(text) < 255
    return text.decode("latin1")


cases, digest = [], hashlib.sha256()
for kind, count in ((12, 8), (16, 14)):
    for subtype in range(count):
        reset()
        handle = call(FACTORY_SEGMENT, 0x07C0, [64, subtype, kind, 0])
        assert handle in heap, (kind, subtype, "factory failed")
        pointer, length = heap[handle]
        item = bytes(cpu.mem_read(data_base + pointer, length))
        assert (item[0], item[1]) == (kind, subtype) and length >= 22
        flag_values = sorted({0, 1, 2, 3, 4, 5, 6, 7, item[9], item[9] & ~1,
                              item[9] | 1, item[9] | 0x80})
        for flags in flag_values:
            probe = bytearray(item); probe[9] = flags
            text = base_name(probe)
            case = dict(kind=kind, subtype=subtype, flags=flags, itemHex=bytes(probe).hex(), text=text)
            cases.append(case)
            digest.update(struct.pack("<BBB", kind, subtype, flags) + bytes.fromhex(case["itemHex"]) + text.encode("latin1"))

# Snapshot naming ignores item+6; Get follows it to a native NUL-terminated string.
reset()
handle = call(FACTORY_SEGMENT, 0x07C0, [64, 2, 12, 0])
pointer, length = heap[handle]
custom_named = bytearray(cpu.mem_read(data_base + pointer, length))
struct.pack_into("<H", custom_named, 6, 0xA000)
text = base_name(custom_named)
case = dict(kind=12, subtype=2, flags=custom_named[9], itemHex=bytes(custom_named).hex(),
            text=text, tableNameMode=True)
cases.append(case)
digest.update(struct.pack("<BBB", case["kind"], case["subtype"], case["flags"]) +
              bytes.fromhex(case["itemHex"]) + text.encode("latin1"))
custom_named[6:8] = struct.pack("<H", 0x8100)
cpu.mem_write(data_base + 0x8100, struct.pack("<H", 0x9200))
custom_text = b"Oracle Custom Cloak\0"
cpu.mem_write(data_base + 0x9200, custom_text)
text = base_name(custom_named, mode=0)
case = dict(kind=12, subtype=2, flags=custom_named[9], itemHex=bytes(custom_named).hex(),
            text=text, getNameMode=True, customText=custom_text[:-1].decode("latin1"))
cases.append(case)
digest.update(struct.pack("<BBB", case["kind"], case["subtype"], case["flags"]) +
              bytes.fromhex(case["itemHex"]) + text.encode("latin1"))

result = dict(sourceSha256=SOURCE_HASH, cases=len(cases), resultsSha256=digest.hexdigest(),
              factorySlice=instruction_slice(FACTORY_SEGMENT, 0x07C0, 615),
              namingSlice=instruction_slice(NAMING_SEGMENT, 0x808, 320),
              definitionsSegment=DEFINITIONS_SEGMENT, names=cases,
              limitations=[
                  "Actual CASTLE2 mode64 factory records and 1078:0808 base-name mode1, 1060:0000 text lookup and formatter execute.",
                  "Only colours12 cloaks and colours16 packs/purses; wands/staves, other categories and full detail screens remain separate.",
                  "Flags cover identified, unidentified and all three quality prefixes for every captured subtype."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps({key: value for key, value in result.items() if key != "names"}, indent=2))
