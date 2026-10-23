"""Capture C2 Remove Curse casting with the native item-selection dialog bounded."""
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
OUTPUT = EVIDENCE / "episode-2-remove-curse-spell-cast-oracle.json.gz"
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
selection_segment = next(i for i, segment in enumerate(segments)
                         if bytes(segment["original"][0x01B2:0x01B7]) == bytes.fromhex("1e58904555"))
menu_segment = next(i for i, segment in enumerate(segments)
                    if bytes(segment["original"][0x049E:0x04A3]) == bytes.fromhex("1e58904555"))
curse_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x136C:0x1371]) == bytes.fromhex("1e58904555"))
cpu.mem_write(segments[spell_segment]["address"] + 0x1E5C, b"\xcb")
cpu.mem_write(segments[menu_segment]["address"] + 0x049E, b"\xcb")

def call(offset, arguments):
    sp = 0xE000
    cpu.mem_write(base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    cpu.reg_write(UC_X86_REG_CS, segments[spell_segment]["address"] >> 4)
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.emu_start(segments[spell_segment]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def call_segment(segment_index, offset, arguments):
    sp = 0xE000
    cpu.mem_write(base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    cpu.reg_write(UC_X86_REG_CS, segments[segment_index]["address"] >> 4)
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=[
        dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())])

def slice_info(segment_index, offset, length):
    code = segments[segment_index]["original"]
    assert len(code[offset:offset + length]) == length
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

cpu.mem_write(base, n["level_two_data"])
heap.clear(); heap.update(n["level_two_heap"])
for allocation in n["level_two_allocations"]:
    handle = allocation["handle"]
    pointer, length = heap[handle]
    raw = bytes.fromhex(allocation["hex"])
    assert len(raw) == length
    cpu.mem_write(base + pointer, raw)
allocator = n["hook"].__globals__
allocator["next_handle"], allocator["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]

selected_handle = 0x6004  # Player equipment slot10: the captured Amulet of Kings.
selected_pointer, selected_length = heap[selected_handle]
selected_item = bytearray(cpu.mem_read(base + selected_pointer, selected_length))
assert selected_item[:2] == bytes((5, 10)) and selected_item[9] == 0x03
selected_item[9] = 0x05  # Native identified-cursed flag pattern accepted by selector mode0x19.
cpu.mem_write(base + selected_pointer, bytes(selected_item))
assert call_segment(selection_segment, 0x071E, [0x19, 0]) == selected_handle
selection_code = bytes.fromhex("b8") + struct.pack("<H", selected_handle) + bytes.fromhex("ca0200")
cpu.mem_write(segments[selection_segment]["address"] + 0x01B2, selection_code)
n["status_calls"].clear()
assert call(0, [17]) == 0
assert bytes(cpu.mem_read(base + 0x558 + 17 * 12, 12)) == bytes.fromhex("8c0203030405580200000000")
cpu.mem_write(base + 0x4E06, struct.pack("<h", 20))
n["status_calls"].clear(); n["user_calls"].clear()
before = snapshot()
native_return = call(0x00E4, [17])
after = snapshot()
before_data, after_data = bytes.fromhex(before["dataSegment"]), bytes.fromhex(after["dataSegment"])
after_records = {record["handle"]: bytes.fromhex(record["hex"]) for record in after["allocations"]}
assert native_return == 0 and n["status_calls"] == []
assert before_data[0x4FCA:0x4FCE] == after_data[0x4FCA:0x4FCE]
assert before_data[selected_pointer + 9] == 0x05 and after_records[selected_handle][9] == 0x07
assert struct.unpack_from("<h", before_data, 0x4E06)[0] == 20
assert struct.unpack_from("<h", after_data, 0x4E06)[0] == 16
assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 600

trace = dict(name="remove-curse-amulet-of-kings-level-two", setup=dict(spellIndex=17, manaCost=4,
    castingTime=600, selectedHandle=selected_handle, selectedSlot=10, selectorMode=0x19,
    nativeSelectorOrdinal=0, initialItemFlags=selected_item[9],
    learningSlice=slice_info(spell_segment, 0, 225), castSlice=slice_info(spell_segment, 0x00E4, 251),
    effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
    removeCurseEffectSlice=slice_info(curse_segment, 0x136C, 56),
    itemSelectorSlice=slice_info(selection_segment, 0x01B2, 116),
    selectorMappingSlice=slice_info(selection_segment, 0x071E, 810),
    menuRefreshSlice=slice_info(menu_segment, 0x049E, 455)), before=before, after=after,
    nativeReturn=native_return, statusCalls=n["status_calls"].copy())
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
digest = hashlib.sha256(bytes.fromhex(trace["resultSha256"])).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=[trace], limits=[
    "The selector return is bounded to the captured carried handle; curse flag mutation, mana, clock, calendar, actors and heap state execute in CASTLE2.",
    "The selected Amulet of Kings record is seeded with native identified-cursed flags in a player slot; other item kinds and dialog cancellation remain unverified.",
    "The selector dialog and Windows menu rebuilds are presentation shims."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=1, output=str(OUTPUT)), indent=2))
