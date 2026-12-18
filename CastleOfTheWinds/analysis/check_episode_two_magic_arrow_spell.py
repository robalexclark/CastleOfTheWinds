"""Capture native CASTLE2 Magic Arrow spell targeting and cancellation."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_IP, UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-magic-arrow-spell-oracle.json.gz"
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
# Native execution at CS:IP 1090:0808 and 1090:0332 confirms both entries share the cast segment.
effect_segment = spell_segment
target_segment = spell_segment
cpu.mem_write(segments[spell_segment]["address"] + 0x1E5C, b"\xcb")
damage_segment = next(i for i, segment in enumerate(segments)
                      if bytes(segment["original"][0x14C2:0x14C7]) == bytes.fromhex("1e58904555"))
damage_entry = segments[damage_segment]["address"] + 0x14C2
damage_calls = []

def capture_damage_call(uc, address, size, user_data):
    if address == damage_entry:
        sp = uc.reg_read(UC_X86_REG_SP)
        args = struct.unpack("<5H", bytes(uc.mem_read(base + sp + 4, 10)))
        damage_calls.append(list(args[:4]))

cpu.hook_add(UC_HOOK_CODE, capture_damage_call)


def call(segment_index, offset, arguments):
    sp = 0xE000
    cpu.mem_write(base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    cpu.reg_write(UC_X86_REG_CS, segments[segment_index]["address"] >> 4)
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def reset(player=(2, 13), view_offset=(0, 0)):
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
    cpu.mem_write(base + 0x4E23, bytes([player[0]]))
    cpu.mem_write(base + 0x4E22, bytes([player[1]]))
    cpu.mem_write(base + 0x3D92, struct.pack("<H", view_offset[0]))
    cpu.mem_write(base + 0x4CEE, struct.pack("<H", view_offset[1]))
    learning_result = call(spell_segment, 0, [3])
    assert learning_result == 0
    assert cpu.mem_read(base + 0x55C + 3 * 12, 1) == b"\x01"
    n["status_calls"].clear(); hook["user_calls"].clear()

def start_target():
    result = call(spell_segment, 0x00E4, [3])
    assert result == 1 and cpu.mem_read(base + 0x0098, 2) == b"\x06\x00"
    assert cpu.mem_read(base + 0x074E, 2) == b"\x03\x00"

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
for name, point, cancel, include_invalid, player, view_offset in (
    ("adjacent-huge-ogre", (1, 13), False, False, (2, 13), (0, 0)),
    ("wall-target-13-1", (13, 1), False, False, (2, 13), (0, 0)),
    ("invalid-then-wall-target-10-10", (10, 10), False, True, (2, 13), (0, 0)),
    ("offset-floor-probe", (10, 16), False, False, (12, 17), (2, 0)),
    ("offset-wall-probe", (11, 17), False, False, (12, 17), (2, 0)),
    ("offset-door-probe", (10, 18), False, False, (12, 17), (2, 0)),
    ("adjacent-rat-man", (18, 22), False, False, (18, 23), (0, 0)),
    ("cancel", None, True, False, (2, 13), (0, 0))):
    reset(player, view_offset)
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
        damage_calls.clear()
        target(*point)
        destination = point
    after = snapshot()
    trace = dict(name=name, setup=dict(spellIndex=3, manaCost=struct.unpack_from("<b", cpu.mem_read(base + 0x55C + 3 * 12, 1))[0], castingTime=struct.unpack_from("<H", cpu.mem_read(base + 0x558 + 3 * 12 + 6, 2))[0],
        clientSize=[800, 800], target=destination,
        mapTarget=None if destination is None else [view_offset[0] + destination[0], view_offset[1] + destination[1]],
        learningSlice=slice_info(spell_segment, 0, 225),
        castSlice=slice_info(spell_segment, 0x00E4, 251),
        targetStartSlice=slice_info(spell_segment, 0x07B4, 78),
        dispatcherSlice=slice_info(target_segment, 0x0332, 0x90),
        inputDispatcherSlice=slice_info(input_segment, 0x04A4, 0x10C),
        magicArrowEffectSlice=slice_info(effect_segment, 0x0808, 0x4A1)),
        initial=initial, before=before, after=after, startMessages=start_messages,
        messages=n["status_calls"].copy(), userCalls=n["user_calls"].copy(),
        damageCalls=damage_calls.copy(), invalid=invalid, nativeReturn=1, canceled=cancel)
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)

digest = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=traces, limits=[
    "Native1090:0000 learns index3;1090:00e4 starts Magic Arrow targeting;1020:04a4 handles target click and Escape;1090:0332 dispatches to1090:0808.",
    "Cursor/GetCursorPos and an 800x800 client extent are deterministic UI shims. C2 level-two map, actors and RNG are otherwise native; Windows appearance is not covered.",
    "The player is seeded beside a species19 Huge Ogre at (2,13), beside a species13 Rat-Man at (18,23), or at (12,17) for offset-coordinate probes. Native traces capture both creature hits and their turns, two wall hits, empty-floor click (10,16), wall click (11,17) and door click (10,18) with viewport offset (2,0), an invalid click and Escape. USER/GDI drawing and an 800x800 client are shimmed."])


def heap_bytes(state):
    return b"".join(struct.pack("<HH", a["handle"], a["length"]) + bytes.fromhex(a["hex"])
                    for a in state["allocations"])


def cast_and_retreat(index, hp, resistance, modifier, move, follow):
    reset()
    assert call(spell_segment, 0, [index]) == 0
    cpu.mem_write(base + 0x4E02, struct.pack("<4h", hp, 36, 21, 21))
    cpu.mem_write(base + 0x4A1E + 2 * resistance, struct.pack("<h", modifier))
    assert call(spell_segment, 0x00E4, [index]) == 1
    n["status_calls"].clear()
    assert target(1, 13) == 0
    if move:
        n["status_calls"].clear()
        assert call(5, 0, [move]) == 0
        if follow:
            assert call(5, 0, [follow]) == int(follow in (2, 3, 4))
        assert not n["status_calls"]

# A fatal Ogre counterattack stops the calendar and the following two actors.
splash = []
for index, damage, resistance in ((13, 8, 1), (28, 10, 0), (29, 9, 2)):
    cases = [(hp, 0) for hp in (1, damage, damage + 9, damage + 10, 36)]
    probes = [(h, m, 0, 0) for h, m in cases + [(36, 1), (36, -1)]]
    probes.extend((36, 0, a, b) for a in (2, 3, 4) for b in (0, 1, 2, 3, 4, 5, 6, 8))
    for hp, modifier, move, follow in probes:
        cast_and_retreat(index, hp, resistance, modifier, move, follow)
        after = snapshot()
        data = bytes.fromhex(after["dataSegment"])
        assert struct.unpack_from("<h", data, 0x4E02)[0] == hp - (damage >> 1 if modifier == 1 else damage << -modifier) - 9
        records = heap_bytes(after)
        splash.append(dict(index=index, move=move, follow=follow, hp=hp, resistance=resistance, modifier=modifier, messages=[text for _, text in n["status_calls"]],
                           data=hashlib.sha256(data[:0x5000]).hexdigest(), heap=hashlib.sha256(records).hexdigest()))
        if follow:
            # Re-run from the same native checkpoint for each empty room tile or wall.
            directions = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)]
            branches = {}
            for action, (dx, dy) in enumerate(directions, 1):
                cell = 0xcf2 + ((data[0x4e22] + dy) * 64 + data[0x4e23] + dx) * 3
                terrain = data[cell:cell+3]
                if terrain not in (bytes.fromhex("0a2200"), bytes.fromhex("000200")):
                    continue
                cast_and_retreat(index, hp, resistance, modifier, move, follow)
                n["status_calls"].clear()
                call(5, 0, [action])
                branch = snapshot()
                end = bytes.fromhex(branch["dataSegment"])
                assert not n["status_calls"] and int.from_bytes(end[0x3d0a:0x3d0e], "little") == (1751 if terrain[0] else 1726)
                branch_heap = heap_bytes(branch)
                branches[action] = [bool(terrain[0]), hashlib.sha256(end[:0x5000]).hexdigest(), hashlib.sha256(branch_heap).hexdigest()]
                if not terrain[0]:
                    continue
                digest4 = hashlib.sha256()
                tested = []
                for fourth, (fx, fy) in enumerate(directions, 1):
                    dest = 0xcf2 + ((end[0x4e22] + fy) * 64 + end[0x4e23] + fx) * 3
                    tile = end[dest:dest+3]
                    if tile not in (bytes.fromhex("0a2200"), bytes.fromhex("000200")):
                        continue
                    cast_and_retreat(index, hp, resistance, modifier, move, follow)
                    call(5, 0, [action])
                    n["status_calls"].clear()
                    call(5, 0, [fourth])
                    result4 = snapshot()
                    raw = bytes.fromhex(result4["dataSegment"])
                    assert int.from_bytes(raw[0x3d0a:0x3d0e], "little") == (1776 if tile[0] else 1751)
                    messages = [text for _, text in n["status_calls"]]
                    assert messages in ([], ["The Huge Ogre hits you!"])
                    tested.append(fourth)
                    digest4.update(raw[:0x5000])
                    digest4.update(hashlib.sha256(heap_bytes(result4)).digest())
                    digest4.update("".join(messages).encode())
                branches[action].extend([tested, digest4.hexdigest()])
            splash[-1]["branches"] = branches
assert sum(len(p.get("branches", {})) for p in splash) == 447
Path(__file__).with_name("fixtures").joinpath("ogre-splash.json").write_text(json.dumps(splash, indent=2) + "\n")

with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(resultSha256=digest, traces=len(traces), output=str(OUTPUT)), indent=2))
