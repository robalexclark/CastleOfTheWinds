"""Capture C2 Heal Minor Wounds learning and casting through native entry points."""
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
OUTPUT = EVIDENCE / "episode-2-spell-cast-oracle.json.gz"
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
assert bytes(segments[spell_segment]["original"][0x01E0:0x01E5]) == bytes.fromhex("1e58904555")
effect_segment = next(i for i, segment in enumerate(segments)
                      if bytes(segment["original"][0x070A:0x070F]) == bytes.fromhex("1e58904555"))
cpu.mem_write(segments[spell_segment]["address"] + 0x1E5C, b"\xcb")  # Native spell-menu rebuild is presentation only.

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
    heap.clear()
    heap.update(n["level_two_heap"])
    for allocation in n["level_two_allocations"]:
        handle = allocation["handle"]
        raw = bytes.fromhex(allocation["hex"])
        pointer, length = heap[handle]
        assert len(raw) == length
        cpu.mem_write(base + pointer, raw)
    n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    cpu.mem_write(base + 0x4E02, struct.pack("<H", health))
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
    assert call(0, [0]) == 0
    assert cpu.mem_read(base + 0x55C, 1) == b"\x01"
    assert struct.unpack_from("<h", cpu.mem_read(base + 0x73A, 2))[0] == 0
    before = snapshot()
    n["status_calls"].clear()
    assert call(0x00E4, [0]) == 1
    after = snapshot()
    assert n["status_calls"] == [[1, "You feel healthier!"]]
    data_before = bytes.fromhex(before["dataSegment"])
    data_after = bytes.fromhex(after["dataSegment"])
    assert struct.unpack_from("<h", data_after, 0x4E02)[0] == min(10, health + 8)
    assert struct.unpack_from("<h", data_after, 0x4E06)[0] == 4
    assert struct.unpack_from("<I", data_after, 0x3D0A)[0] == struct.unpack_from("<I", data_before, 0x3D0A)[0] + 50
    assert data_after[0x4FCA:0x4FCE] == data_before[0x4FCA:0x4FCE]
    traces.append(dict(name=f"heal-minor-health-{health}", setup=dict(spellIndex=0, manaCost=1,
        castingTime=50, inputHealth=health,
        learningSlice=slice_info(spell_segment, 0, 225),
        castSlice=slice_info(spell_segment, 0x00E4, 251),
        effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
        effectSlice=slice_info(effect_segment, 0x070A, 1984)),
        before=before, after=after,
        nativeReturn=1, statusCalls=n["status_calls"].copy()))
    traces[-1]["resultSha256"] = hashlib.sha256(json.dumps(traces[-1], sort_keys=True,
        separators=(",", ":")).encode()).hexdigest()

digest = hashlib.sha256()
for trace in traces:
    digest.update(bytes.fromhex(trace["resultSha256"]))
result = dict(sourceSha256=SOURCE_HASH, resultSha256=digest.hexdigest(), traces=traces,
    limits=["The native spell-learning entry is used to learn spell index0, and native1090:00e4 executes its cast.",
            "Spell-menu drawing is replaced by a RET at1090:1e5c; cast effect, mana debit, 50-unit scheduler call and C2 state remain native.",
            "Five current-health values are set in an otherwise native level-two entry state; overdraw, other spells, active/waking actors and target input are not covered."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=result["resultSha256"],
                      traces=len(traces), output=str(OUTPUT)), indent=2))
