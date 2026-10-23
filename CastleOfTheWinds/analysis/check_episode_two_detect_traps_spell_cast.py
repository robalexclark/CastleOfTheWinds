"""Capture C2 Detect Traps learning and casting through native entries."""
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
OUTPUT = EVIDENCE / "episode-2-detect-traps-spell-cast-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_spell_cast.py"))["n"]

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]
spell_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x00E4:0x00E9]) == bytes.fromhex("1e58904555"))
trap_segment = next(i for i, segment in enumerate(segments)
                    if bytes(segment["original"][0x1036:0x103B]) == bytes.fromhex("1e58904555"))
animation_segment = next(i for i, segment in enumerate(segments)
                         if bytes(segment["original"][0x2096:0x209B]) == bytes.fromhex("1e58904555"))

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
# The native trap scan calls a presentation-only sweep animation before changing map visibility.
cpu.mem_write(segments[animation_segment]["address"] + 0x2096, b"\xcb")
trap_cells = [[11, 24, 34], [12, 13, 61], [0, 0, 161], [24, 0, 34]]
for x, y, tile in trap_cells:
    cell = 0x0CF2 + (y * 64 + x) * 3
    cpu.mem_write(base + cell, bytes([tile, cpu.mem_read(base + cell + 1, 1)[0] | 0x10,
                                      cpu.mem_read(base + cell + 2, 1)[0]]))
n["status_calls"].clear()
assert call(0, [9]) == 0
assert bytes(cpu.mem_read(base + 0x55C + 9 * 12, 1)) != b"\xff"
assert struct.unpack_from("<H", cpu.mem_read(base + 0x73A, 2))[0] == 9
n["status_calls"].clear()
before = snapshot()
native_return = call(0x00E4, [9])
after = snapshot()
before_data, after_data = bytes.fromhex(before["dataSegment"]), bytes.fromhex(after["dataSegment"])
assert native_return == 0 and n["status_calls"] == [[0, "You sense traps"]]
assert struct.unpack_from("<h", after_data, 0x4E06)[0] == struct.unpack_from("<h", before_data, 0x4E06)[0] - 3
assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 300
assert after_data[0x4FCA:0x4FCE] != before_data[0x4FCA:0x4FCE]
assert [after_data[0x0CF2 + (y * 64 + x) * 3 + 1] for x, y, _ in trap_cells] == [0x06, 0x02, 0x10, 0x02]

trace = dict(name="detect-traps-spell-level-two", setup=dict(spellIndex=9,
    manaCost=struct.unpack_from("<b", bytes.fromhex(before["dataSegment"]), 0x55C + 9 * 12)[0],
    castingTime=struct.unpack_from("<H", bytes.fromhex(before["dataSegment"]), 0x55E + 9 * 12)[0],
    trapCells=trap_cells, learningSlice=slice_info(spell_segment, 0, 225), castSlice=slice_info(spell_segment, 0x00E4, 251),
    effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
    trapScanSlice=slice_info(trap_segment, 0x1036, 218),
    animationSlice=slice_info(animation_segment, 0x2096, 1)),
    before=before, after=after, nativeReturn=native_return, statusCalls=n["status_calls"].copy())
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=trace["resultSha256"], traces=[trace], limits=[
    "Native1090:0000 learns spell index9 and1090:00e4 executes the cast.",
    "One seeded level-two map and its captured dormant actor roster are covered; the trap sweep animation is a presentation shim.",
    "Overdraw, active/waking actors, other maps and day-boundary effects remain outside this fixture."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=trace["resultSha256"], traces=1, output=str(OUTPUT)), indent=2))
