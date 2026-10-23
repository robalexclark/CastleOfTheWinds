"""Capture C2 Rune of Return learning, casting and the level-two day expiry."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import (
    UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP,
    UC_X86_REG_SS,
)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-rune-of-return-spell-oracle.json.gz"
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
calendar_segment = 8
assert bytes(segments[calendar_segment]["original"][0x0BB6:0x0BBD]) == bytes.fromhex("1e589045558bec")
cpu.mem_write(segments[spell_segment]["address"] + 0x1E5C, b"\xcb")


def call(segment_index, offset, arguments):
    sp = 0xE000
    cpu.mem_write(base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment_index]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)


def reset():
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
    n["status_calls"].clear(); n["user_calls"].clear()


def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=[
        dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())])


def slice_info(segment_index, offset, length):
    code = segments[segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())


reset()
assert call(spell_segment, 0, [26]) == 0
assert cpu.mem_read(base + 0x558 + 26 * 12, 12) == bytes.fromhex("b60203030403320000000200")
assert n["status_calls"] == [[1, "You learn the spell of Rune of Return"]]
before = snapshot()
n["status_calls"].clear(); n["user_calls"].clear()
assert call(spell_segment, 0x00E4, [26]) == 1
after = snapshot()
assert n["status_calls"] == [[1, "You feel the air charge around you..."]]
data_before = bytes.fromhex(before["dataSegment"])
data_after = bytes.fromhex(after["dataSegment"])
assert data_after[0x410:0x412] == b"\x01\x00"
assert data_after[0x4F1E:0x4F28].hex() == "01007f00000000000000"
assert struct.unpack_from("<h", data_after, 0x4E06)[0] == 1
assert struct.unpack_from("<I", data_after, 0x3D0A)[0] == struct.unpack_from("<I", data_before, 0x3D0A)[0] + 50
assert struct.unpack_from("<I", data_after, 0x4FCA)[0] == 0x2EDA2FB0
cast = dict(name="rune-of-return-level-two", setup=dict(spellIndex=26, manaCost=4, castingTime=50,
    initialMana=5, initialRemaining=1, effectType=127,
    learningSlice=slice_info(spell_segment, 0, 225),
    castSlice=slice_info(spell_segment, 0x00E4, 251),
    effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
    runeEffectSlice=slice_info(effect_segment, 0x0CE8, 80),
    effectSlice=slice_info(effect_segment, 0x070A, 1984)),
    before=before, after=after, nativeReturn=1, statusCalls=n["status_calls"].copy(),
    userCalls=n["user_calls"].copy())
cast["resultSha256"] = hashlib.sha256(
    json.dumps(cast, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

expiry_data = bytearray(data_after)
expiry_data[0x4D5C:0x4D5F] = bytes((11, 4, 9))
expiry_data[0x4F1E:0x4F20] = struct.pack("<H", 1)
cpu.mem_write(base, bytes(expiry_data))
before_expiry = snapshot()
n["status_calls"].clear(); n["user_calls"].clear()
assert call(calendar_segment, 0x0BB6, [0, 1]) == 0
after_expiry = snapshot()
assert n["status_calls"] == [[1, "You feel yourself yanked in a direction you didn't know existed!"]]
expired = bytes.fromhex(after_expiry["dataSegment"])
assert expired[0x4F1E:0x4F28].hex() == "00007f00000000000000"
assert expired[0x410:0x412] == b"\x00\x00"
assert struct.unpack_from("<H", expired, 0x023E)[0] == 0
assert struct.unpack_from("<I", expired, 0x3D0A)[0] == struct.unpack_from("<I", bytes.fromhex(before_expiry["dataSegment"]), 0x3D0A)[0] + 1
assert expired[0x4D5C:0x4D5F] == bytes((0, 0, 0))
expiry = dict(name="rune-of-return-level-two-day-expiry", setup=dict(level=2, days=1,
    initialCalendar=[2, 11, 4, 9], initialRemaining=1, initialType=127,
    calendarSlice=slice_info(calendar_segment, 0x0BB6, 922),
    timerSlice=slice_info(effect_segment, 0x02E4, 78),
    dispatcherSlice=slice_info(effect_segment, 0x0332, 173),
    runeExpirySlice=slice_info(effect_segment, 0x0D38, 202),
    effectSlice=slice_info(effect_segment, 0x070A, 1984)),
    before=before_expiry, after=after_expiry, nativeReturn=0,
    statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
expiry["resultSha256"] = hashlib.sha256(
    json.dumps(expiry, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

digest = hashlib.sha256((cast["resultSha256"] + expiry["resultSha256"]).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=[cast], expiry=expiry, limits=[
    "Native1090:0000 learns spell index26; native1090:00e4 casts it at level two.",
    "Native1068:0ce8 installs effect0x7f with the C2 RNG-selected one-day duration.",
    "Native1040:0bb6 advances one day from a near-rollover calendar and runs native1068:02e4/0332/070a.",
    "The level-two expiry selects level two again, so the town-return loader transition is not executed.",
    "The carried-Helm guard, expiry on other levels, active actors and the transition path remain unverified."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=digest,
                      cast=cast["resultSha256"], expiry=expiry["resultSha256"],
                      output=str(OUTPUT)), indent=2))
