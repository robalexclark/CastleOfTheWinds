"""Capture C2 Identify spell casting with the native item-selection dialog bounded."""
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
OUTPUT = EVIDENCE / "episode-2-identify-spell-cast-oracle.json.gz"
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
assert selected_item[:2] == bytes((5, 10)) and selected_item[9] & 1
selected_item[9] &= 0xFE  # Synthetic eligible input: native selector filters out identified items.
cpu.mem_write(base + selected_pointer, bytes(selected_item))
selection_code = bytes.fromhex("b8") + struct.pack("<H", selected_handle) + bytes.fromhex("ca0200")
cpu.mem_write(segments[selection_segment]["address"] + 0x01B2, selection_code)
n["status_calls"].clear()
assert call(0, [10]) == 0
assert bytes(cpu.mem_read(base + 0x558 + 10 * 12, 12)) == bytes.fromhex("4b0202020304580210000000")
cpu.mem_write(base + 0x4E06, struct.pack("<h", 20))
n["status_calls"].clear(); n["user_calls"].clear()
before = snapshot()
native_return = call(0x00E4, [10])
after = snapshot()
before_data, after_data = bytes.fromhex(before["dataSegment"]), bytes.fromhex(after["dataSegment"])
after_records = {record["handle"]: bytes.fromhex(record["hex"]) for record in after["allocations"]}
assert native_return == 0 and n["status_calls"] == [[1, "Enchanted Amulet of Kings"]]
assert after_records[selected_handle][9] & 1 and before_data[0x4FCA:0x4FCE] == after_data[0x4FCA:0x4FCE]
assert struct.unpack_from("<h", after_data, 0x4E06)[0] == 17
assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 600

trace = dict(name="identify-amulet-of-kings-level-two", setup=dict(spellIndex=10, manaCost=3,
    castingTime=600, selectedHandle=selected_handle, selectedSlot=10, initialItemFlags=selected_item[9],
    learningSlice=slice_info(spell_segment, 0, 225), castSlice=slice_info(spell_segment, 0x00E4, 251),
    effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
    identifyEffectSlice=slice_info(18, 0x1308, 99),
    itemSelectorSlice=slice_info(selection_segment, 0x01B2, 116),
    selectorMappingSlice=slice_info(selection_segment, 0x071E, 810),
    itemKnowledgeSlice=slice_info(10, 0x196C, 141), itemNameSlice=slice_info(11, 0x0808, 1535),
    menuRefreshSlice=slice_info(menu_segment, 0x049E, 455)), before=before, after=after,
    nativeReturn=native_return, statusCalls=n["status_calls"].copy())
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
digest = hashlib.sha256(bytes.fromhex(trace["resultSha256"])).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=[trace], limits=[
    "The selector return is bounded to the captured carried handle; item identification, naming, mana, clock, calendar, actors and heap state execute in CASTLE2.",
    "The selected Amulet of Kings record is seeded as unidentified from a native player slot; other inventory kinds and dialog cancellation remain unverified.",
    "Native menu rebuilds are presentation shims."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=1, output=str(OUTPUT)), indent=2))
