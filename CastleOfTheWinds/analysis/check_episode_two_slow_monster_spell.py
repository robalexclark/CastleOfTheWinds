"""Capture native C2 Slow Monster against the level-two Huge Ogre and Escape."""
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
OUTPUT = EVIDENCE / "episode-2-slow-monster-spell-oracle.json.gz"

with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_magic_arrow_spell.py"))
cpu, base = native["cpu"], native["base"]
call, reset = native["call"], native["reset"]
spell_segment, input_segment = native["spell_segment"], native["input_segment"]
data = native["n"]

def slice_info(offset, length):
    code = native["segments"][spell_segment]["original"]
    return dict(segmentIndex=spell_segment, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

setup = dict(spellIndex=24, manaCost=6, castingTime=50, target=[1, 13], player=[3, 14],
             learningSlice=slice_info(0, 225), castSlice=slice_info(0x00e4, 251),
             targetStartSlice=slice_info(0x07b4, 78), dispatcherSlice=slice_info(0x0332, 0x90),
             slowEffectSlice=slice_info(0x311a, 0x127),
             inputDispatcherSlice=dict(segmentIndex=input_segment, offset=0x04a4, length=0x10c,
                 sha256=hashlib.sha256(native["segments"][input_segment]["original"][0x04a4:0x05b0]).hexdigest()))

traces = []
for canceled in (False, True):
    reset((3, 14), (0, 0))
    assert call(spell_segment, 0, [24]) == 0
    cpu.mem_write(base + 0x4e02, struct.pack("<hh", 100, 100))
    cpu.mem_write(base + 0x4e06, struct.pack("<hh", 100, 100))
    initial = native["snapshot"]()
    data["status_calls"].clear()
    assert call(spell_segment, 0x00e4, [24]) == 1
    before = native["snapshot"]()
    start_messages = data["status_calls"].copy()
    data["status_calls"].clear()
    data["user_calls"].clear()
    if canceled:
        native_return = call(input_segment, 0x04a4, [0x15])
    else:
        data["hook"].__globals__["cursor_position"][:] = [48, 432]
        native_return = call(input_segment, 0x04a4, [0x29])
    after = native["snapshot"]()
    trace = dict(setup=setup, initial=initial, before=before, after=after,
                 startMessages=start_messages, messages=data["status_calls"].copy(),
                 damageCalls=[], canceled=canceled, nativeReturn=native_return)
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)

result = dict(sourceSha256=native["SOURCE_HASH"], traces=traces, limits=[
    "Native CASTLE2 learns spell24, enters the shared target mode, dispatches index23 to1090:311a and creates its type0x8d slow-status effect.",
    "Only the captured level-two Huge Ogre at (1,13), player at (3,14), and the two observed effect-queue states are replayed; all other targets and actor rosters remain guarded."])
result["resultSha256"] = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(resultSha256=result["resultSha256"], output=str(OUTPUT)), indent=2))
