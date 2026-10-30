"""Capture native C2 Create Traps on type-two and captured type-three descriptors."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-create-traps-spell-oracle.json.gz"

with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_magic_arrow_spell.py"))
call, reset = native["call"], native["reset"]
spell_segment = native["spell_segment"]
cpu, base, state = native["cpu"], native["base"], native["n"]

def slice_info(segment, offset, length):
    code = native["segments"][segment]["original"]
    return dict(segmentIndex=segment, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

setup = dict(spellIndex=32, manaCost=9, castingTime=50,
             learningSlice=slice_info(spell_segment, 0, 225),
             castSlice=slice_info(spell_segment, 0x00e4, 251),
             dispatcherSlice=slice_info(spell_segment, 0x01e0, 256),
             trapHandlerSlice=slice_info(spell_segment, 0x364a, 0xd8),
             trapTypeSlice=slice_info(11, 0x29f8, 0x88),
             trapCreateSlice=slice_info(15, 0x0000, 0x180),
             neighborSlice=slice_info(8, 0x11ac, 0x50))

def capture(player, level, seed):
    reset(player, (0, 0))
    data = bytearray(cpu.mem_read(base, 0x10000))
    data[0x0096] = level
    cpu.mem_write(base, bytes(data))
    assert call(spell_segment, 0, [32]) == 0
    cpu.mem_write(base + 0x4e02, struct.pack("<hh", 100, 100))
    cpu.mem_write(base + 0x4e06, struct.pack("<hh", 100, 100))
    cpu.mem_write(base + 0x4fca, struct.pack("<I", seed))
    initial = native["snapshot"]()
    state["status_calls"].clear()
    native_return = call(spell_segment, 0x00e4, [32])
    after = native["snapshot"]()
    before_data = bytes.fromhex(initial["dataSegment"])
    after_data = bytes.fromhex(after["dataSegment"])
    traps = []
    for y in range(25):
        for x in range(25):
            cell = 0x0cf2 + (y * 64 + x) * 3
            if before_data[cell:cell + 3] == after_data[cell:cell + 3] or after_data[cell + 2] == 0:
                continue
            object_index = after_data[cell + 2]
            object_handle = struct.unpack_from("<H", after_data, 0x4a66 + object_index * 2)[0]
            record = next(item for item in after["allocations"] if item["handle"] == object_handle)
            trap_type = bytes.fromhex(record["hex"])[4] & 0x7f
            traps.append(dict(x=x, y=y, objectIndex=object_index, trapType=trap_type))
    trace = dict(setup={**setup, "randomSeed": seed, "levelIndex": level, "player": list(player)},
                 initial=initial, after=after, messages=state["status_calls"].copy(),
                 nativeReturn=native_return, traps=traps)
    assert struct.unpack_from("<h", before_data, 0x4e06)[0] - \
           struct.unpack_from("<h", after_data, 0x4e06)[0] == 9
    assert struct.unpack_from("<I", after_data, 0x3d0a)[0] == \
           struct.unpack_from("<I", before_data, 0x3d0a)[0] + 50
    assert len(traps) == (4 if level == 3 and player == (12, 15) else 1 if level == 3 else 0)
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    return trace

traces = [
    capture((12, 15), 3, 0x22dc176b),
    capture((12, 15), 3, 1),
    capture((12, 15), 3, 0x12345678),
    capture((6, 15), 3, 0xdeadbeef),
    capture((12, 1), 2, 0x22dc176b),
    capture((12, 15), 2, 0x12345678),
]
result = dict(sourceSha256=native["SOURCE_HASH"], traces=traces, limits=[
    "Native CASTLE2 learns spell32 and executes1090:01e0 to1090:364a, which examines the eight cells around the player, chooses trap types through1058:29f8, and creates map objects through1070:0000.",
    "The success traces select the native type-two level descriptor at index3 while retaining the captured level-two 25-by-25 map, player records and dormant-creature roster. This is an instruction-level handler capture, not a naturally reached level-three dungeon.",
    "The failure trace retains the captured type-three level index2. The managed port refuses the failure path, a successful cast with no adjacent floor cells, and non-type-two descriptors; other levels and actor schedules remain guarded."])
result["resultSha256"] = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(resultSha256=result["resultSha256"], traces=len(traces), output=str(OUTPUT)), indent=2))
