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


def insert_helm():
    handle = call(10, 0x07C0, [64, 8, 9, 0])
    pointer, length = heap[handle]
    raw = bytes(cpu.mem_read(base + pointer, length))
    assert raw[:2] == b"\x09\x08"
    player = struct.unpack("<H", cpu.mem_read(base + 0x4EF0, 2))[0]
    player_pointer, player_length = heap[player]
    player_record = bytearray(cpu.mem_read(base + player_pointer, player_length))
    bag = struct.unpack_from("<H", player_record, 43 + 13 * 5)[0]
    bag_pointer, bag_length = heap[bag]
    bag_record = bytearray(cpu.mem_read(base + bag_pointer, bag_length))
    count, capacity = struct.unpack_from("<HH", bag_record, 36)
    assert count == 0 and capacity >= 1
    struct.pack_into("<HH", bag_record, 36, 1, capacity)
    struct.pack_into("<H", bag_record, 43, handle)
    cpu.mem_write(base + bag_pointer, bytes(bag_record))
    struct.pack_into("<H", player_record, 0x3F, bag)
    cpu.mem_write(base + player_pointer, bytes(player_record))
    return handle, raw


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

reset(); assert call(spell_segment, 0, [26]) == 0
helm_handle, helm_raw = insert_helm()
before_helm_cast = snapshot()
n["status_calls"].clear(); n["user_calls"].clear()
assert call(spell_segment, 0x00E4, [26]) == 1
after_helm_cast = snapshot()
assert n["status_calls"] == [[1, "The charge is absorbed by the helm!"]]
helm_data_before = bytes.fromhex(before_helm_cast["dataSegment"])
helm_data_after = bytes.fromhex(after_helm_cast["dataSegment"])
assert helm_data_after[0x410:0x412] == b"\x00\x00"
assert helm_data_after[0x4F1E:0x4F28] == bytes(10)
assert struct.unpack_from("<h", helm_data_after, 0x4E06)[0] == 1
assert struct.unpack_from("<I", helm_data_after, 0x3D0A)[0] == struct.unpack_from("<I", helm_data_before, 0x3D0A)[0] + 50
assert struct.unpack_from("<I", helm_data_after, 0x4FCA)[0] == struct.unpack_from("<I", helm_data_before, 0x4FCA)[0]
helm_cast = dict(name="rune-of-return-level-two-helm-block", setup=dict(spellIndex=26, manaCost=4,
    castingTime=50, initialMana=5, helmHandle=helm_handle, helmRecord=helm_raw.hex(),
    learningSlice=slice_info(spell_segment, 0, 225),
    castSlice=slice_info(spell_segment, 0x00E4, 251),
    effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
    runeEffectSlice=slice_info(effect_segment, 0x0CE8, 80),
    effectSlice=slice_info(effect_segment, 0x070A, 1984),
    helmFactorySlice=slice_info(10, 0x07C0, 615)),
    before=before_helm_cast, after=after_helm_cast, nativeReturn=1,
    statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
helm_cast["resultSha256"] = hashlib.sha256(
    json.dumps(helm_cast, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

reset(); assert call(spell_segment, 0, [26]) == 0
assert call(spell_segment, 0x00E4, [26]) == 1
helm_expiry_data = bytearray(bytes(cpu.mem_read(base, 0x10000)))
helm_expiry_data[0x4D5C:0x4D5F] = bytes((11, 4, 9))
helm_expiry_data[0x4F1E:0x4F20] = struct.pack("<H", 1)
cpu.mem_write(base, bytes(helm_expiry_data))
helm_handle, helm_raw = insert_helm()
before_helm_expiry = snapshot()
n["status_calls"].clear(); n["user_calls"].clear()
assert call(calendar_segment, 0x0BB6, [0, 1]) == 0
after_helm_expiry = snapshot()
assert n["status_calls"] == [[1, "The charge is absorbed by the helm!"]]
helm_expired = bytes.fromhex(after_helm_expiry["dataSegment"])
assert helm_expired[0x4F1E:0x4F28].hex() == "00007f00000000000000"
assert helm_expired[0x410:0x412] == b"\x00\x00"
assert struct.unpack_from("<H", helm_expired, 0x023E)[0] == 0
assert struct.unpack_from("<I", helm_expired, 0x3D0A)[0] == struct.unpack_from("<I", bytes.fromhex(before_helm_expiry["dataSegment"]), 0x3D0A)[0] + 1
helm_expiry = dict(name="rune-of-return-level-two-helm-expiry", setup=dict(level=2, days=1,
    initialCalendar=[2, 11, 4, 9], initialRemaining=1, initialType=127, helmHandle=helm_handle,
    helmRecord=helm_raw.hex(), calendarSlice=slice_info(calendar_segment, 0x0BB6, 922),
    timerSlice=slice_info(effect_segment, 0x02E4, 78),
    dispatcherSlice=slice_info(effect_segment, 0x0332, 173),
    runeExpirySlice=slice_info(effect_segment, 0x0D38, 202),
    effectSlice=slice_info(effect_segment, 0x070A, 1984)),
    before=before_helm_expiry, after=after_helm_expiry, nativeReturn=0,
    statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
helm_expiry["resultSha256"] = hashlib.sha256(
    json.dumps(helm_expiry, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

def reset_captured(data, heap_values, records, next_handle, next_pointer):
    cpu.mem_write(base, data)
    heap.clear(); heap.update(heap_values)
    for handle, raw in records.items():
        pointer, length = heap[handle]
        assert len(raw) == length
        cpu.mem_write(base + pointer, raw)
    hook_globals = n["hook"].__globals__
    hook_globals["next_handle"], hook_globals["next_pointer"] = next_handle, next_pointer
    n["status_calls"].clear(); n["user_calls"].clear()

def start_level_case(name, data, heap_values, records, next_handle, next_pointer):
    reset_captured(data, heap_values, records, next_handle, next_pointer)
    assert call(spell_segment, 0, [26]) == 0
    learned = bytes(cpu.mem_read(base, 0x10000))
    assert learned[0x55C + 26 * 12 + 1] == 3
    n["status_calls"].clear(); n["user_calls"].clear()
    before_cast = snapshot()
    assert call(spell_segment, 0x00E4, [26]) == 1
    after_cast = snapshot()
    assert n["status_calls"] == [[1, "You feel the air charge around you..."]]
    cast_data = bytes.fromhex(after_cast["dataSegment"])
    before_data = bytes.fromhex(before_cast["dataSegment"])
    assert cast_data[0x410:0x412] == b"\x01\x00"
    assert cast_data[0x4F1E:0x4F28].hex() == "01007f00000000000000"
    assert struct.unpack_from("<h", cast_data, 0x4E06)[0] == struct.unpack_from("<h", before_data, 0x4E06)[0] - 4
    assert struct.unpack_from("<I", cast_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 50
    cast = dict(name=f"{name}-cast", setup=dict(spellIndex=26, manaCost=4, castingTime=50,
        initialMana=struct.unpack_from("<h", before_data, 0x4E06)[0], initialRemaining=0, effectType=127,
        learningSlice=slice_info(spell_segment, 0, 225),
        castSlice=slice_info(spell_segment, 0x00E4, 251),
        effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
        runeEffectSlice=slice_info(effect_segment, 0x0CE8, 80),
        effectSlice=slice_info(effect_segment, 0x070A, 1984)),
        before=before_cast, after=after_cast, nativeReturn=1,
        statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
    cast["resultSha256"] = hashlib.sha256(
        json.dumps(cast, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

    expiry_data = bytearray(cast_data)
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
    assert struct.unpack_from("<H", expired, 0x0096)[0] == struct.unpack_from("<H", expiry_data, 0x0096)[0]
    assert struct.unpack_from("<I", expired, 0x3D0A)[0] == struct.unpack_from("<I", expiry_data, 0x3D0A)[0] + 1
    expiry = dict(name=f"{name}-expiry", setup=dict(level=struct.unpack_from("<H", expiry_data, 0x96)[0], days=1,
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
    return dict(cast=cast, expiry=expiry)

level_zero_records = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                      for allocation in n["movement_allocations"]}
level_zero = start_level_case("rune-of-return-level-zero", n["movement_start_data"],
    n["movement_start_heap"], level_zero_records, n["next_handle"], n["next_pointer"])
level_one = start_level_case("rune-of-return-level-one", n["level_one_probe_data"],
    n["level_one_probe_heap"], n["level_one_probe_records"], n["level_one_probe_next_handle"],
    n["level_one_probe_next_pointer"])

digest = hashlib.sha256((cast["resultSha256"] + expiry["resultSha256"] +
                         helm_cast["resultSha256"] + helm_expiry["resultSha256"] +
                         level_zero["cast"]["resultSha256"] + level_zero["expiry"]["resultSha256"] +
                         level_one["cast"]["resultSha256"] + level_one["expiry"]["resultSha256"]).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=[cast], expiry=expiry,
    helm=dict(cast=helm_cast, expiry=helm_expiry), startLevels=dict(levelZero=level_zero, levelOne=level_one), limits=[
    "Native1090:0000 learns spell index26; native1090:00e4 casts it at level two.",
    "Native1068:0ce8 installs effect0x7f with the C2 RNG-selected one-day duration.",
    "Native1040:0bb6 advances one day from a near-rollover calendar and runs native1068:02e4/0332/070a.",
    "The level-two expiry selects level two again, so the town-return loader transition is not executed.",
    "Captured level-zero and level-one maps also cast and expire index26 without a transition; the destination remains the current level because no dungeon cache is present.",
    "A factory-created kind9/subtype8 Helm of Absorption blocks the cast and expiry with the native helm message.",
    "Dungeon-level expiry transition, active actors and cached-floor combinations remain unverified."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=digest,
                      cast=cast["resultSha256"], expiry=expiry["resultSha256"],
                      helmCast=helm_cast["resultSha256"], helmExpiry=helm_expiry["resultSha256"],
                      output=str(OUTPUT)), indent=2))
