"""Capture C2 Phase Door learning and casting through native entries."""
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
OUTPUT = EVIDENCE / "episode-2-phase-door-spell-cast-oracle.json.gz"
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

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=[
        dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())])

def slice_info(offset, length):
    code = segments[spell_segment]["original"]
    return dict(segmentIndex=spell_segment, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

def native_slice(segment_index, offset, length):
    code = segments[segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

traces = []
viewports = [(25, 25, 0, 0), (12, 10, 5, 15), (10, 8, 8, 17)]
for view_width, view_height, view_left, view_top in viewports:
    for seed in range(1, 129):
        cpu.mem_write(base, n["level_two_data"])
        for offset, value in ((0x4A64, view_width), (0x4E6E, view_height),
                              (0x3D92, view_left), (0x4CEE, view_top),
                              (0x4EE4, view_left + view_width), (0x3D06, view_top + view_height)):
            cpu.mem_write(base + offset, struct.pack("<H", value))
        heap.clear()
        heap.update(n["level_two_heap"])
        allocations = {allocation["handle"]: bytearray.fromhex(allocation["hex"])
                       for allocation in n["level_two_allocations"]}
        actor_list = struct.unpack_from("<H", n["level_two_data"], 0x4FD2)[0]
        actor_list_record = allocations[actor_list]
        actor_count = struct.unpack_from("<H", actor_list_record)[0]
        assert actor_count == 3
        for index in range(actor_count):
            actor = struct.unpack_from("<H", actor_list_record, 4 + index * 2)[0]
            struct.pack_into("<H", allocations[actor], 10, 0x0202)
        for allocation in n["level_two_allocations"]:
            handle = allocation["handle"]
            raw = bytes(allocations[handle])
            pointer, length = heap[handle]
            assert len(raw) == length
            cpu.mem_write(base + pointer, raw)
        n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
        cpu.mem_write(base + 0x4FCA, struct.pack("<I", seed))
        n["status_calls"].clear()
        assert call(0, [4]) == 0
        assert bytes(cpu.mem_read(base + 0x55C + 4 * 12, 1)) == b"\x01"
        assert struct.unpack_from("<H", cpu.mem_read(base + 0x73A, 2))[0] == 4
        n["status_calls"].clear()
        before = snapshot()
        native_return = call(0x00E4, [4])
        assert native_return in (0, 1), (seed, native_return, n["status_calls"])
        after = snapshot()
        assert n["status_calls"] == []
        data_before, data_after = map(lambda value: bytes.fromhex(value["dataSegment"]), (before, after))
        assert struct.unpack_from("<h", data_after, 0x4E06)[0] == 4
        assert struct.unpack_from("<I", data_after, 0x3D0A)[0] == struct.unpack_from("<I", data_before, 0x3D0A)[0] + 50
        assert data_after[0x4FCA:0x4FCE] != data_before[0x4FCA:0x4FCE]
        trace = dict(name=f"phase-door-level-two-{view_width}x{view_height}-at-{view_left},{view_top}-seed-{seed}",
            setup=dict(spellIndex=4, manaCost=1, castingTime=50, randomSeed=seed, actorFlags=0x0202,
            viewportWidth=view_width, viewportHeight=view_height, viewportLeft=view_left, viewportTop=view_top,
            learningSlice=slice_info(0, 225), castSlice=slice_info(0x00E4, 251),
            effectDispatcherSlice=slice_info(0x01E0, 256), effectSlice=slice_info(0x11BC, 111),
            destinationSlice=slice_info(0x122C, 218), animationSlice=slice_info(0x3808, 192),
            positionRoutineSlice=native_slice(5, 0x0464, 295), roomViewportSlice=native_slice(5, 0x058C, 531),
            tileEventSlice=native_slice(5, 0x07A4, 96)),
            before=before, after=after, nativeReturn=native_return, statusCalls=n["status_calls"].copy())
        trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
        traces.append(trace)
result_hash = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=result_hash, traces=traces, limits=[
    "Native1090:0000 learns spell index4 and1090:00e4 executes the cast for seeds1 through128.",
    "1090:3808 executes natively; bounded Windows repaint hooks are harness shims, while destination selection, RNG, cast cost/time, map, and heaps execute.",
    "Native cases cover level two with three viewports (25x25 at 0,0; 12x10 at 5,15; 10x8 at 8,17), no-wake actors and seeds1 through128, including room-marked destinations. Other viewport geometries, other maps and active actor schedules remain outside the fixture."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=result_hash, traces=len(traces), output=str(OUTPUT)), indent=2))
