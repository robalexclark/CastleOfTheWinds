"""Capture native CASTLE2 Resist Fire, Cold and Lightning spell casts."""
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
OUTPUT = EVIDENCE / "episode-2-resistance-spell-cast-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_spell_cast.py"))["n"]

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]
allocator = n["hook"].__globals__
spell_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x00E4:0x00E9]) == bytes.fromhex("1e58904555"))
names = {18: "Resist Fire", 19: "Resist Cold", 20: "Resist Lightning", 21: "Resist Acid", 22: "Resist Fear"}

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

traces = []
for index, name in names.items():
    cpu.mem_write(base, n["level_two_data"])
    heap.clear(); heap.update(n["level_two_heap"])
    for allocation in n["level_two_allocations"]:
        handle = allocation["handle"]
        pointer, length = heap[handle]
        raw = bytes.fromhex(allocation["hex"])
        assert len(raw) == length
        cpu.mem_write(base + pointer, raw)
    allocator["next_handle"], allocator["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    cpu.mem_write(base + 0x4E06, struct.pack("<h", 20))
    n["status_calls"].clear()
    assert call(0, [index]) == 0
    assert n["status_calls"] == [[1, f"You learn the spell of {name}"]] or \
           n["status_calls"] == [[1, "You already know the spell"]]
    before = snapshot()
    n["status_calls"].clear(); n["user_calls"].clear()
    native_return = call(0x00E4, [index])
    after = snapshot()
    before_data, after_data = bytes.fromhex(before["dataSegment"]), bytes.fromhex(after["dataSegment"])
    assert native_return == 1 and n["status_calls"] == [[0, f"You feel more resistant to {name[7:]}!"]]
    mana_cost = struct.unpack_from("<b", before_data, 0x55C + index * 12)[0]
    assert struct.unpack_from("<h", after_data, 0x4E06)[0] == struct.unpack_from("<h", before_data, 0x4E06)[0] - mana_cost
    assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 50
    assert struct.unpack_from("<H", after_data, 0x4A1E + (index - 18) * 2)[0] == 1
    assert struct.unpack_from("<HHHHH", after_data, 0x4F1E) == (11, 35 + index - 18, 0xFFFF, 0, 0)
    trace = dict(name=f"resist-{name[7:].lower()}-level-two", setup=dict(
        spellIndex=index, manaCost=mana_cost, castingTime=50, duration=11,
        learningSlice=slice_info(spell_segment, 0, 225), castSlice=slice_info(spell_segment, 0x00E4, 251),
        effectDispatcherSlice=slice_info(spell_segment, 0x01E0, 256),
        resistanceEffectSlice=slice_info(spell_segment, 0x13A4, 0x5E),
        resistanceCounterSlice=slice_info(13, 0x1372, 0x114),
        timedEffectSlice=slice_info(13, 0x0000, 0x1737)),
        before=before, after=after, nativeReturn=native_return,
        statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    expiry_data = bytearray(after_data)
    expiry_data[0x4D5C:0x4D5F] = bytes((11, 4, 9))
    struct.pack_into("<H", expiry_data, 0x4FD2, 0)
    struct.pack_into("<H", expiry_data, 0x4F1E, 1)
    cpu.mem_write(base, bytes(expiry_data))
    n["status_calls"].clear(); n["user_calls"].clear()
    expiry_return = call_segment(8, 0x0BB6, [0, 1])
    expired_data = bytes(cpu.mem_read(base, 0x10000))
    expiry_status = n["status_calls"].copy()
    trace["expiry"] = dict(before=dict(dataSegment=bytes(expiry_data).hex()),
        after=dict(dataSegment=expired_data.hex()), nativeReturn=expiry_return,
        statusCalls=expiry_status, userCalls=n["user_calls"].copy(),
        setup=dict(days=1, remaining=1, effectType=35 + index - 18,
            parameter=0xFFFF, counterOffset=0x4A1E + (index - 18) * 2,
            calendarSlice=slice_info(8, 0x0BB6, 922), timerSlice=slice_info(13, 0x02E4, 78),
            dispatcherSlice=slice_info(13, 0x0332, 173), effectSlice=slice_info(13, 0x070A, 1984),
            resistanceCounterSlice=slice_info(13, 0x1372, 0x114)))
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)

result_hash = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=result_hash, traces=traces, limits=[
    "Only the first level-two cast for each resistance spell is captured.",
    "Existing current or pending effects and other resistance states remain separate recovery work."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=SOURCE_HASH, resultSha256=result_hash, traces=len(traces), output=str(OUTPUT)), indent=2))
