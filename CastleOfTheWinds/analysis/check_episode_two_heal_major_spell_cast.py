"""Capture C2 Heal Major Wounds learning and casting through native entry points."""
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
OUTPUT = EVIDENCE / "episode-2-heal-major-spell-cast-oracle.json.gz"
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
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]
spell_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x00E4:0x00E9]) == bytes.fromhex("1e58904555"))
effect_segment = next(i for i, segment in enumerate(segments)
                      if bytes(segment["original"][0x070A:0x070F]) == bytes.fromhex("1e58904555"))
cpu.mem_write(segments[spell_segment]["address"] + 0x1E5C, b"\xcb")

def call(offset, arguments):
    sp = 0xE000
    cpu.mem_write(base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    cpu.reg_write(UC_X86_REG_CS, segments[spell_segment]["address"] >> 4)
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.emu_start(segments[spell_segment]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def reset(health):
    cpu.mem_write(base, n["level_two_data"])
    heap.clear(); heap.update(n["level_two_heap"])
    for allocation in n["level_two_allocations"]:
        handle = allocation["handle"]
        pointer, length = heap[handle]
        raw = bytes.fromhex(allocation["hex"])
        assert len(raw) == length
        cpu.mem_write(base + pointer, raw)
    hook_globals = n["hook"].__globals__
    hook_globals["next_handle"], hook_globals["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    cpu.mem_write(base + 0x4E02, struct.pack("<H", health))
    cpu.mem_write(base + 0x4E06, struct.pack("<h", 20))
    n["status_calls"].clear()

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=[
        dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())])

def slice_info(segment_index, offset, length):
    code = segments[segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

traces = []
for health in (1, 2, 5, 9, 10):
    reset(health)
    assert call(0, [27]) == 0
    assert cpu.mem_read(base + 0x558 + 27 * 12, 12) == bytes.fromhex("e00204050702320008000b00")
    before = snapshot()
    n["status_calls"].clear()
    assert call(0x00E4, [27]) == 1
    after = snapshot()
    assert n["status_calls"] == [[1, "You feel healthier!"]]
    data_before = bytes.fromhex(before["dataSegment"])
    data_after = bytes.fromhex(after["dataSegment"])
    assert struct.unpack_from("<h", data_after, 0x4E02)[0] == 10
    assert struct.unpack_from("<h", data_after, 0x4E06)[0] == 13
    assert struct.unpack_from("<I", data_after, 0x3D0A)[0] == struct.unpack_from("<I", data_before, 0x3D0A)[0] + 50
    assert data_after[0x4FCA:0x4FCE] == data_before[0x4FCA:0x4FCE]
    trace = dict(name=f"heal-major-health-{health}", setup=dict(spellIndex=27, manaCost=7,
        castingTime=50, inputHealth=health, learningSlice=slice_info(spell_segment, 0, 225),
        castSlice=slice_info(spell_segment, 0x00E4, 251),
        effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
        effectSlice=slice_info(effect_segment, 0x070A, 1984)), before=before, after=after,
        nativeReturn=1, statusCalls=n["status_calls"].copy())
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)

digest = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=traces, limits=[
    "Native1090:0000 learns spell index27 and1090:00e4 executes its cast.",
    "A sufficient mana balance is set; overdraw and active/waking actor states are not covered.",
    "Five current-health values are captured at maximum health10."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=len(traces), output=str(OUTPUT)), indent=2))
