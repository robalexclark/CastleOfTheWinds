"""Capture native CASTLE2 Light spell targeting and cancellation."""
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
OUTPUT = EVIDENCE / "episode-2-light-spell-oracle.json.gz"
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
input_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x04A4:0x04A9]) == bytes.fromhex("1e58904555"))
effect_segment = next(i for i, segment in enumerate(segments)
                      if bytes(segment["original"][0x0CAA:0x0CAF]) == bytes.fromhex("1e58904555"))
target_segment = next(i for i, segment in enumerate(segments)
                      if bytes(segment["original"][0x0332:0x0337]) == bytes.fromhex("1e58904555"))
cpu.mem_write(segments[spell_segment]["address"] + 0x1E5C, b"\xcb")

def call(segment_index, offset, arguments):
    sp = 0xE000
    cpu.mem_write(base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    cpu.reg_write(UC_X86_REG_CS, segments[segment_index]["address"] >> 4)
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def reset():
    cpu.mem_write(base, n["level_two_data"])
    heap.clear(); heap.update(n["level_two_heap"])
    for allocation in n["level_two_allocations"]:
        pointer, length = heap[allocation["handle"]]
        raw = bytes.fromhex(allocation["hex"])
        assert len(raw) == length
        cpu.mem_write(base + pointer, raw)
    hook = n["hook"].__globals__
    hook["next_handle"], hook["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    hook["cursor_position"][:] = [0, 0]
    hook["user_calls"].clear(); n["status_calls"].clear()
    cpu.mem_write(base + 0x4232, struct.pack("<2H", 800, 800))
    assert call(spell_segment, 0, [2]) == 0
    assert cpu.mem_read(base + 0x55C + 2 * 12, 1) == b"\x01"
    n["status_calls"].clear(); hook["user_calls"].clear()

def start_target():
    result = call(spell_segment, 0x00E4, [2])
    assert result == 1 and cpu.mem_read(base + 0x0098, 2) == b"\x06\x00"
    assert cpu.mem_read(base + 0x074E, 2) == b"\x02\x00"

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=[
        dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())])

def slice_info(segment_index, offset, length):
    code = segments[segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

def target(x, y):
    hook = n["hook"].__globals__
    hook["cursor_position"][:] = [x * 32 + 16, y * 32 + 16]
    return call(input_segment, 0x04A4, [0x29])

traces = []
for name, point, cancel, include_invalid in (
    ("open-area-target", (10, 10), False, False),
    ("room-light-target", (5, 5), False, False),
    ("invalid-then-open-area-target", (10, 10), False, True),
    ("cancel", None, True, False)):
    reset()
    initial = snapshot()
    start_target()
    before = snapshot()
    start_messages = n["status_calls"].copy()
    invalid = None
    if include_invalid:
        hook = n["hook"].__globals__
        hook["cursor_position"][:] = [800, 16]
        n["user_calls"].clear()
        call(input_segment, 0x04A4, [0x29])
        invalid = dict(after=snapshot(), userCalls=n["user_calls"].copy())
        assert cpu.mem_read(base + 0x0098, 2) == b"\x06\x00"
    n["status_calls"].clear(); n["user_calls"].clear()
    if cancel:
        call(input_segment, 0x04A4, [0x15])
        destination = None
    else:
        target(*point)
        destination = point
    after = snapshot()
    trace = dict(name=name, setup=dict(spellIndex=2, manaCost=1, castingTime=50,
        clientSize=[800, 800], target=destination,
        learningSlice=slice_info(spell_segment, 0, 225),
        castSlice=slice_info(spell_segment, 0x00E4, 251),
        targetStartSlice=slice_info(spell_segment, 0x07B4, 78),
        dispatcherSlice=slice_info(target_segment, 0x0332, 0x90),
        inputDispatcherSlice=slice_info(input_segment, 0x04A4, 0x10C),
        lightEffectSlice=slice_info(effect_segment, 0x0CAA, 0x199)),
        initial=initial, before=before, after=after, startMessages=start_messages,
        messages=n["status_calls"].copy(), userCalls=n["user_calls"].copy(),
        invalid=invalid, nativeReturn=1, canceled=cancel)
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)

digest = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=traces, limits=[
    "Native1090:0000 learns index2;1090:00e4 starts Light targeting;1020:04a4 handles target click and Escape;1090:0332 dispatches to1090:0caa.",
    "Cursor/GetCursorPos and an 800x800 client extent are deterministic UI shims. C2 level-two map, actors and RNG are otherwise native; Windows appearance is not covered.",
    "Targets cover the clipped 3x3 open-area effect, a room-lit cell, one offscreen click followed by a valid click, and Escape cancellation."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(resultSha256=digest, traces=len(traces), output=str(OUTPUT)), indent=2))
