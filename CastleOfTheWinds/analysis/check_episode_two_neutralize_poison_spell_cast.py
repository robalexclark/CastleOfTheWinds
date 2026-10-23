"""Capture C2 Neutralize Poison learning and casting through native entries."""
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
OUTPUT = EVIDENCE / "episode-2-neutralize-poison-spell-cast-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_spell_cast.py"))["n"]

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]
spell_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x00E4:0x00E9]) == bytes.fromhex("1e58904555"))
effect_segment = next(i for i, segment in enumerate(segments)
                      if bytes(segment["original"][0x070A:0x070F]) == bytes.fromhex("1e58904555"))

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
assert call(0, [12]) == 0
assert bytes(cpu.mem_read(base + 0x55C + 12 * 12, 1)) == b"\x04"
assert struct.unpack_from("<H", cpu.mem_read(base + 0x73A, 2))[0] == 12

queue_handles = []
for pointer_offset in (0x40C, 0x40E):
    handle, pointer = n["next_handle"], n["next_pointer"]
    raw = struct.pack("<HHHHHHHHHHHH", 2, 2, 500, 32, 0, 0, 0, 900, 32, 0, 0, 0)
    assert pointer + len(raw) <= 0x10000
    n["next_handle"] += 2
    n["next_pointer"] += (len(raw) + 15) & ~15
    heap[handle] = (pointer, len(raw))
    cpu.mem_write(base + handle, struct.pack("<H", pointer))
    cpu.mem_write(base + pointer, raw)
    cpu.mem_write(base + pointer_offset, struct.pack("<H", handle))
    queue_handles.append(handle)

n["status_calls"].clear()
before = snapshot()
assert call(0x00E4, [12]) == 1
after = snapshot()
assert n["status_calls"] == [[1, "Your body feels purged of toxins"]]
data_before, data_after = bytes.fromhex(before["dataSegment"]), bytes.fromhex(after["dataSegment"])
assert struct.unpack_from("<h", data_after, 0x4E06)[0] == 1
assert struct.unpack_from("<I", data_after, 0x3D0A)[0] == struct.unpack_from("<I", data_before, 0x3D0A)[0] + 50
assert data_after[0x40C:0x410] == bytes(4) and data_after[0x4FCA:0x4FCE] == data_before[0x4FCA:0x4FCE]
assert all(handle not in heap for handle in queue_handles)

trace = dict(name="neutralize-poison-two-timed-lists", setup=dict(spellIndex=12, manaCost=4, castingTime=50,
    learningSlice=slice_info(spell_segment, 0, 225), castSlice=slice_info(spell_segment, 0x00E4, 251),
    effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
    effectSlice=slice_info(effect_segment, 0x070A, 1984), queueRemovalSlice=slice_info(effect_segment, 0x04EC, 232),
    queueHandles=queue_handles, queueEntryTypes=[32, 32, 32, 32]),
    before=before, after=after, nativeReturn=1, statusCalls=n["status_calls"].copy())
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=trace["resultSha256"], traces=[trace], limits=[
    "Native1090:0000 learns spell index12 and1090:00e4 executes the cast.",
    "Two synthetic native-layout timed lists each contain two type32 entries; native C2 effect and list-removal code run during the cast.",
    "One level-two state is covered with no overdraw; active/waking actors and day-boundary effects remain outside this fixture."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=trace["resultSha256"], traces=1, output=str(OUTPUT)), indent=2))
