"""Capture C2 Teleport learning and casting through native entry points."""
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
OUTPUT = EVIDENCE / "episode-2-teleport-spell-cast-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
SPELL_INDEX = 25
VIEWPORTS = [(25, 25, 0, 0), (12, 10, 5, 15), (10, 8, 8, 17)]
CANDIDATE_SEEDS = [(0x9E3779B9 * value) & 0xFFFFFFFF for value in range(1, 129)]

SPELL_FIXTURE = EVIDENCE / "episode-2-spell-cast-oracle.json.gz"
saved_spell_fixture = SPELL_FIXTURE.read_bytes() if SPELL_FIXTURE.exists() else None
try:
    with contextlib.redirect_stdout(io.StringIO()):
        n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_spell_cast.py"))["n"]
finally:
    if saved_spell_fixture is not None:
        SPELL_FIXTURE.write_bytes(saved_spell_fixture)

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]

def find_segment(offset, prefix):
    return next(i for i, segment in enumerate(segments)
                if bytes(segment["original"][offset:offset + len(prefix)]) == prefix)

spell_segment = find_segment(0x00E4, bytes.fromhex("1e58904555"))
effect_segment = find_segment(0x031A, bytes.fromhex("1e58904555"))
map_segment = find_segment(0x0464, bytes.fromhex("1e58904555"))
cpu.mem_write(segments[spell_segment]["address"] + 0x1E5C, b"\xcb")  # Native menu rebuilding is presentation only.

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

traces = []
room_event_traces = []
captured_room_event_seeds = []
for view_width, view_height, view_left, view_top in VIEWPORTS:
    accepted = 0
    skipped = []
    for seed in CANDIDATE_SEEDS:
        cpu.mem_write(base, n["level_two_data"])
        for offset, value in ((0x4A64, view_width), (0x4E6E, view_height),
                              (0x3D92, view_left), (0x4CEE, view_top),
                              (0x4EE4, view_left + view_width), (0x3D06, view_top + view_height)):
            cpu.mem_write(base + offset, struct.pack("<H", value))
        cpu.mem_write(base + 0x4E0A, struct.pack("<H", 1))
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
        assert call(0, [SPELL_INDEX]) == 0
        spell = 0x558 + SPELL_INDEX * 12
        assert cpu.mem_read(base + spell + 4, 1) == b"\x04"
        assert struct.unpack_from("<H", cpu.mem_read(base + spell + 6, 2))[0] == 50
        assert n["status_calls"] == [[1, "You learn the spell of Teleport"]]
        n["status_calls"].clear()
        before = snapshot()
        native_return = call(0x00E4, [SPELL_INDEX])
        assert native_return == 1 and n["status_calls"] == [], (seed, native_return, n["status_calls"])
        after = snapshot()
        before_data = bytes.fromhex(before["dataSegment"])
        after_data = bytes.fromhex(after["dataSegment"])
        destination_cell = 0x0CF2 + (after_data[0x4E22] * 64 + after_data[0x4E23]) * 3
        room_event = (before_data[destination_cell + 1] & 0x08) != 0
        assert after_data[destination_cell + 1] & 0x08 == 0, (seed, after_data[0x4E23], after_data[0x4E22])
        assert struct.unpack_from("<h", after_data, 0x4E06)[0] == struct.unpack_from("<h", before_data, 0x4E06)[0] - 4
        assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 50
        assert after_data[0x4FCA:0x4FCE] != before_data[0x4FCA:0x4FCE]
        setup = dict(spellIndex=SPELL_INDEX, playerLevel=1, manaCost=4, castingTime=50, randomSeed=seed, actorFlags=0x0202,
            viewportWidth=view_width, viewportHeight=view_height, viewportLeft=view_left, viewportTop=view_top,
            learningSlice=slice_info(spell_segment, 0, 225), castSlice=slice_info(spell_segment, 0x00E4, 251),
            effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256), teleportSlice=slice_info(spell_segment, 0x1F96, 111),
            destinationSearchSlice=slice_info(spell_segment, 0x2006, 142),
            openTileSearchSlice=slice_info(effect_segment, 0x072A, 333),
            distanceSlice=slice_info(effect_segment, 0x1176, 53),
            randomSlice=slice_info(effect_segment, 0x031A, 71),
            relocationSlice=slice_info(map_segment, 0x07A4, 96),
            playerPositionSlice=slice_info(map_segment, 0x0464, 295),
            viewportSlice=slice_info(map_segment, 0x058C, 531),
            visibilitySlice=slice_info(map_segment, 0x11D2, 171))
        if room_event:
            room_segment = find_segment(0x17AC, bytes.fromhex("1e58904555"))
            setup["roomRevealSlice"] = slice_info(room_segment, 0x17AC, 0x282)
            skipped.append(seed)
            trace = dict(name=f"teleport-room-event-{view_width}x{view_height}-seed-{seed:08x}",
                setup=setup, before=before, after=after, nativeReturn=native_return,
                statusCalls=n["status_calls"].copy())
            trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
            room_event_traces.append(trace)
            continue
        trace = dict(name=f"teleport-level-two-{view_width}x{view_height}-seed-{seed:08x}", setup=setup,
            before=before, after=after, nativeReturn=native_return, statusCalls=n["status_calls"].copy())
        trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
        traces.append(trace)
        accepted += 1
        if accepted == 16:
            break
    assert accepted == 16, (view_width, skipped)
    captured_room_event_seeds.append(dict(viewport=[view_width, view_height, view_left, view_top], seeds=skipped))

result_hash = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
room_event_result_hash = hashlib.sha256("".join(trace["resultSha256"] for trace in room_event_traces).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=result_hash, traces=traces,
    roomEventResultSha256=room_event_result_hash, roomEventTraces=room_event_traces,
    capturedRoomEventSeeds=captured_room_event_seeds, limits=[
    "Native1090:0000 learns spell index25 and1090:00e4 casts it with its native level-one cost and duration.",
    "Destination selection executes1090:2006 and1040:072a; native1028:07a4 relocation, viewport and visibility updates also execute. The spell-menu rebuild and Windows repaint calls are presentation shims.",
    "Forty-eight regular traces and twenty-four room-event traces cover the native level-two map, three coherent viewport sizes, the first sixteen deterministic seeds and three dormant actors. Other maps, active actor schedules and other learned costs remain outside this fixture."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=result_hash, traces=len(traces), output=str(OUTPUT)), indent=2))
