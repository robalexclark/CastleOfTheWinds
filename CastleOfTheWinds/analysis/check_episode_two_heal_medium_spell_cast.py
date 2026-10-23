"""Capture C2 Heal Medium Wounds learning and casting through native entries."""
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
OUTPUT = EVIDENCE / "episode-2-heal-medium-spell-cast-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_spell_cast.py"))["n"]

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]
spell_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x00E4:0x00E9]) == bytes.fromhex("1e58904555"))

def call(offset, arguments):
    sp = 0xE000
    cpu.mem_write(base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    cpu.reg_write(UC_X86_REG_CS, segments[spell_segment]["address"] >> 4)
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.emu_start(segments[spell_segment]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def reset():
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

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=[
        dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())])

def slice_info(offset, length):
    code = segments[spell_segment]["original"]
    return dict(segmentIndex=spell_segment, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

traces = []
for health in (1, 2, 5, 9, 10):
    reset()
    assert call(0, [14]) == 0
    assert bytes(cpu.mem_read(base + 0x558 + 14 * 12, 12)) == bytes.fromhex("8b0203030402320008000b00")
    assert struct.unpack_from("<H", cpu.mem_read(base + 0x73A, 2))[0] == 14
    cpu.mem_write(base + 0x4E02, struct.pack("<H", health))
    n["status_calls"].clear()
    before = snapshot()
    assert call(0x00E4, [14]) == 1
    after = snapshot()
    assert n["status_calls"] == [[1, "You feel healthier!"]]
    data_before = bytes.fromhex(before["dataSegment"])
    data_after = bytes.fromhex(after["dataSegment"])
    assert struct.unpack_from("<h", data_after, 0x4E02)[0] == 10
    assert struct.unpack_from("<h", data_after, 0x4E06)[0] == 1
    assert struct.unpack_from("<I", data_after, 0x3D0A)[0] == struct.unpack_from("<I", data_before, 0x3D0A)[0] + 50
    assert data_after[0x4FCA:0x4FCE] == data_before[0x4FCA:0x4FCE]
    trace = dict(name=f"heal-medium-health-{health}", setup=dict(spellIndex=14, manaCost=4,
        castingTime=50, inputHealth=health, learningSlice=slice_info(0, 225),
        castSlice=slice_info(0x00E4, 251), effectDispatcherSlice=slice_info(0x01E0, 256)),
        before=before, after=after, nativeReturn=1, statusCalls=n["status_calls"].copy())
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)

digest = hashlib.sha256()
for trace in traces:
    digest.update(bytes.fromhex(trace["resultSha256"]))
result = dict(sourceSha256=SOURCE_HASH, resultSha256=digest.hexdigest(), traces=traces, limits=[
    "Native1090:0000 learns spell index14 and1090:00e4 executes the cast.",
    "Spell-menu drawing is a presentation shim; native cast, effect, time, scheduler, and retained heap records execute.",
    "Five health values are covered at the captured maximum health10; overdraw and active/waking actors are not covered."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=result["resultSha256"], traces=len(traces), output=str(OUTPUT)), indent=2))
