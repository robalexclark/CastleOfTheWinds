"""Capture C2 Detect Monsters learning and casting through native entries."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_IP, UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-detect-monsters-spell-cast-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_spell_cast.py"))["n"]

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]
spell_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x00E4:0x00E9]) == bytes.fromhex("1e58904555"))
effect_segment = spell_segment

def call(offset, arguments):
    sp = 0xE000
    cpu.mem_write(base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    cpu.reg_write(UC_X86_REG_CS, segments[spell_segment]["address"] >> 4)
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.emu_start(segments[spell_segment]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=[
        dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())])

def slice_info(segment_index, offset, length):
    code = segments[segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

cpu.mem_write(base, n["level_two_data"])
heap.clear()
heap.update(n["level_two_heap"])
for allocation in n["level_two_allocations"]:
    handle = allocation["handle"]
    raw = bytes.fromhex(allocation["hex"])
    pointer, length = heap[handle]
    assert len(raw) == length
    cpu.mem_write(base + pointer, raw)
n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
n["status_calls"].clear()
assert call(0, [8]) == 0
assert struct.unpack_from("<h", cpu.mem_read(base + 0x73A, 2))[0] == 8
n["status_calls"].clear()
before = snapshot()
native_return = call(0x00E4, [8])
after = snapshot()
before_data, after_data = bytes.fromhex(before["dataSegment"]), bytes.fromhex(after["dataSegment"])
mana_cost = struct.unpack_from("<h", before_data, 0x4E06)[0] - struct.unpack_from("<h", after_data, 0x4E06)[0]
assert native_return == 0 and n["status_calls"] == [[1, "You sense monsters"]]
assert struct.unpack_from("<H", after_data, 0x4A48)[0] == struct.unpack_from("<H", before_data, 0x4A48)[0] + 1
assert struct.unpack_from("<HHH", after_data, 0x4F1E) == (16, 93, 0xFFFF)
assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 300
assert after_data[0x4FCA:0x4FCE] == before_data[0x4FCA:0x4FCE]
assert mana_cost == 3

trace = dict(name="detect-monsters-spell-level-two", setup=dict(spellIndex=8, manaCost=mana_cost, castingTime=300,
    duration=struct.unpack_from("<H", after_data, 0x4F1E)[0], learningSlice=slice_info(spell_segment, 0, 225),
    castSlice=slice_info(spell_segment, 0x00E4, 251),
    effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
    effectSlice=slice_info(effect_segment, 0x1112, 87)),
    before=before, after=after, nativeReturn=native_return, statusCalls=n["status_calls"].copy())
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=trace["resultSha256"], traces=[trace], limits=[
    "Native1090:0000 learns spell index8 and1090:00e4 executes the cast;1090:1112 forwards callback93 to1068:0000.",
    "One level-two cast and captured dormant actor roster are covered; spell-menu drawing is a presentation shim.",
    "Existing detection effects, active or waking actors, and later expiry advancement remain outside this fixture."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=trace["resultSha256"], traces=1, output=str(OUTPUT)), indent=2))
