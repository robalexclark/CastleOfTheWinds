"""Capture C2 Shield learning and casting through native entries."""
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
OUTPUT = EVIDENCE / "episode-2-shield-spell-cast-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_spell_cast.py"))["n"]

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]
spell_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x00E4:0x00E9]) == bytes.fromhex("1e58904555"))
effect_segment = spell_segment

def call_segment(segment_index, offset, arguments):
    sp = 0xE000
    cpu.mem_write(base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    cpu.reg_write(UC_X86_REG_CS, segments[segment_index]["address"] >> 4)
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def call(offset, arguments):
    return call_segment(spell_segment, offset, arguments)

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=[
        dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())])

def slice_info(segment_index, offset, length):
    code = segments[segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

cpu.mem_write(base, n["level_two_data"])
heap.clear()
heap.update(n["level_two_heap"])
for allocation in n["level_two_allocations"]:
    handle = allocation["handle"]
    raw = bytes.fromhex(allocation["hex"])
    pointer, length = heap[handle]
    assert len(raw) == length
    cpu.mem_write(base + pointer, raw)
allocator = n["hook"].__globals__
allocator["next_handle"], allocator["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
cpu.mem_write(base + 0x4E06, struct.pack("<h", 20))
n["status_calls"].clear()
assert call(0, [5]) == 0
assert struct.unpack_from("<h", cpu.mem_read(base + 0x73A, 2))[0] == 5
n["status_calls"].clear()
before = snapshot()
native_return = call(0x00E4, [5])
after = snapshot()
before_data, after_data = bytes.fromhex(before["dataSegment"]), bytes.fromhex(after["dataSegment"])
mana_cost = struct.unpack_from("<h", before_data, 0x4E06)[0] - struct.unpack_from("<h", after_data, 0x4E06)[0]
assert native_return == 1 and mana_cost == 1 and n["status_calls"] == [[0, "You feel protected!"]]
assert struct.unpack_from("<H", after_data, 0x4E14)[0] == struct.unpack_from("<H", before_data, 0x4E14)[0] + 6
assert struct.unpack_from("<HHHHH", after_data, 0x4F1E) == (11, 3, 0xFFFA, 0, 0)
assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 50
assert after_data[0x4FCA:0x4FCE] == before_data[0x4FCA:0x4FCE]

trace = dict(name="shield-spell-level-two", setup=dict(spellIndex=5, manaCost=mana_cost, castingTime=50,
    duration=struct.unpack_from("<H", after_data, 0x4F1E)[0], learningSlice=slice_info(spell_segment, 0, 225),
    castSlice=slice_info(spell_segment, 0x00E4, 251),
    effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
    effectSlice=slice_info(effect_segment, 0x0E90, 214),
    animationSlice=slice_info(effect_segment, 0x228A, 486)),
    before=before, after=after, nativeReturn=native_return, statusCalls=n["status_calls"].copy())
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
traces = [trace]

n["status_calls"].clear()
before = after
native_return = call(0x00E4, [5])
after = snapshot()
before_data, after_data = bytes.fromhex(before["dataSegment"]), bytes.fromhex(after["dataSegment"])
assert native_return == 1 and n["status_calls"] == [[0, "You feel protected!"]]
assert struct.unpack_from("<H", after_data, 0x4E14)[0] == struct.unpack_from("<H", before_data, 0x4E14)[0] + 6
assert struct.unpack_from("<H", after_data, 0x4DEC)[0] != 0
stacked = dict(name="shield-spell-stacked", setup=dict(spellIndex=5, manaCost=1, castingTime=50, activeShields=1),
    before=before, after=after, nativeReturn=native_return, statusCalls=n["status_calls"].copy())
stacked["resultSha256"] = hashlib.sha256(json.dumps(stacked, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
traces.append(stacked)
for _ in range(3):
    n["status_calls"].clear()
    call(0x00E4, [5])
before_cap = snapshot()
before_cap_data = bytes.fromhex(before_cap["dataSegment"])
n["status_calls"].clear()
cap_return = call(0x00E4, [5])
cap_after = snapshot()
cap_after_data = bytes.fromhex(cap_after["dataSegment"])
assert cap_return == 1 and n["status_calls"] == [[1, "Nothing happens..."]]
assert struct.unpack_from("<H", cap_after_data, 0x4E14)[0] == struct.unpack_from("<H", before_cap_data, 0x4E14)[0]
assert struct.unpack_from("<H", cap_after_data, 0x4DEC)[0] == struct.unpack_from("<H", before_cap_data, 0x4DEC)[0]
assert struct.unpack_from("<I", cap_after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_cap_data, 0x3D0A)[0] + 50
assert struct.unpack_from("<h", cap_after_data, 0x4E06)[0] == struct.unpack_from("<h", before_cap_data, 0x4E06)[0] - 1
cap = dict(name="shield-spell-at-five-effects", setup=dict(spellIndex=5, manaCost=1, castingTime=50, activeShields=5),
    before=before_cap, after=cap_after, nativeReturn=cap_return, statusCalls=n["status_calls"].copy())
cap["resultSha256"] = hashlib.sha256(json.dumps(cap, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
traces.append(cap)
data = bytearray.fromhex(trace["after"]["dataSegment"])
data[0x4D5C:0x4D5F] = bytes((11, 4, 9))
struct.pack_into("<H", data, 0x4FD2, 0)
struct.pack_into("<H", data, 0x4F1E, 1)
heap.clear(); heap.update(n["level_two_heap"])
for allocation in trace["after"]["allocations"]:
    handle = allocation["handle"]
    pointer, length = heap[handle]
    raw = bytes.fromhex(allocation["hex"])
    assert len(raw) == length
    cpu.mem_write(base + pointer, raw)
cpu.mem_write(base, bytes(data))
allocator["next_handle"], allocator["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
before_expiry = snapshot()
n["status_calls"].clear(); n["user_calls"].clear()
expiry_return = call_segment(8, 0x0BB6, [0, 1])
after_expiry = snapshot()
assert expiry_return == 1 and struct.unpack_from("<H", bytes.fromhex(after_expiry["dataSegment"]), 0x4E14)[0] == 0
shield_expiry = dict(name="shield-spell-day-expiry", setup=dict(days=1, remaining=1, effectType=3,
    parameter=0xFFFA, currentDefense=6, actorSchedulerDisabled=True,
    calendarSlice=slice_info(8, 0x0BB6, 922), timerSlice=slice_info(13, 0x02E4, 78),
    dispatcherSlice=slice_info(13, 0x0332, 173), effectSlice=slice_info(13, 0x070A, 1984)),
    before=before_expiry, after=after_expiry, nativeReturn=expiry_return,
    statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
shield_expiry["resultSha256"] = hashlib.sha256(
    json.dumps(shield_expiry, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
result_hash = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=result_hash, traces=traces, limits=[
    "Native1090:0000 learns spell index5 and1090:00e4 executes the cast through1090:0e90.",
    "Mana is set to20 in the initial level-two state to cover five active Shield effects and the sixth cast.",
    "Initial, stacked, five-effect-cap, and one-day Shield expiry outcomes are covered; ordinary movement expiry remains separate recovery work."])
result["shieldExpiry"] = shield_expiry
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=result_hash, traces=len(traces), output=str(OUTPUT)), indent=2))
