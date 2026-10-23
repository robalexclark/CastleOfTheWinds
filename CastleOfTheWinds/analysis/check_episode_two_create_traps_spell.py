"""Capture native C2 Create Traps against the captured level-two map and actors."""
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
             trapCreateSlice=slice_info(15, 0x0000, 0x180))

traces = []
for seed in (0x22dc176b, 1, 0x12345678, 0x80000000, 0x9e3779b9):
    reset((3, 14), (0, 0))
    assert call(spell_segment, 0, [32]) == 0
    cpu.mem_write(base + 0x4e02, struct.pack("<hh", 100, 100))
    cpu.mem_write(base + 0x4e06, struct.pack("<hh", 100, 100))
    cpu.mem_write(base + 0x4fca, struct.pack("<I", seed))
    initial = native["snapshot"]()
    state["status_calls"].clear()
    native_return = call(spell_segment, 0x00e4, [32])
    after = native["snapshot"]()
    trace = dict(setup={**setup, "randomSeed": seed}, initial=initial, after=after,
                 messages=state["status_calls"].copy(), nativeReturn=native_return)
    assert struct.unpack_from("<h", bytes.fromhex(initial["dataSegment"]), 0x4e06)[0] - \
           struct.unpack_from("<h", bytes.fromhex(after["dataSegment"]), 0x4e06)[0] == 9
    assert struct.unpack_from("<I", bytes.fromhex(after["dataSegment"]), 0x3d0a)[0] == \
           struct.unpack_from("<I", bytes.fromhex(initial["dataSegment"]), 0x3d0a)[0] + 50
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)

result = dict(sourceSha256=native["SOURCE_HASH"], traces=traces, limits=[
    "Native CASTLE2 learns spell32 and executes1090:01e0 to1090:364a, which examines the eight cells around the player, chooses trap types through1058:29f8, and creates map objects through1070:0000.",
    "Only the captured level-two player position/map, five native RNG seeds, and dormant-creature roster are replayed; other levels, existing traps and actor schedules remain guarded."])
result["resultSha256"] = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(resultSha256=result["resultSha256"], output=str(OUTPUT)), indent=2))
