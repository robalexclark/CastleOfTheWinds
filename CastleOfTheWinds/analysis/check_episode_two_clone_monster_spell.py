"""Capture native C2 Clone Monster against the captured level-two Huge Ogre and Escape."""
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
OUTPUT = EVIDENCE / "episode-2-clone-monster-spell-oracle.json.gz"

with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_magic_arrow_spell.py"))
call, reset = native["call"], native["reset"]
spell_segment, input_segment = native["spell_segment"], native["input_segment"]
data = native["n"]

def slice_info(segment, offset, length):
    code = native["segments"][segment]["original"]
    return dict(segmentIndex=segment, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

setup = dict(spellIndex=35, manaCost=9, castingTime=50, target=[1, 13], player=[3, 14],
             learningSlice=slice_info(spell_segment, 0, 225),
             castSlice=slice_info(spell_segment, 0x00e4, 251),
             targetStartSlice=slice_info(spell_segment, 0x07b4, 78),
             dispatcherSlice=slice_info(spell_segment, 0x0332, 0x90),
             cloneSlice=slice_info(spell_segment, 0x34b8, 0x8c),
             creationSlice=slice_info(16, 0x1d06, 0x8d),
             candidateSlice=slice_info(8, 0x0630, 0x150),
             candidateOffsetSlice=slice_info(8, 0x11ac, 0xa6),
             wakeSlice=slice_info(15, 0x55dc, 0x32),
             inputDispatcherSlice=slice_info(input_segment, 0x04a4, 0x10c))

traces = []
for canceled, seed in [(False, value) for value in (0x22dc176b, 1, 0x12345678, 0x80000000)] + [(True, 0x22dc176b)]:
    reset((3, 14), (0, 0))
    assert call(spell_segment, 0, [35]) == 0
    cpu = native["cpu"]
    base = native["base"]
    cpu.mem_write(base + 0x4e02, struct.pack("<hh", 100, 100))
    cpu.mem_write(base + 0x4e06, struct.pack("<hh", 100, 100))
    cpu.mem_write(base + 0x4fca, struct.pack("<I", seed))
    initial = native["snapshot"]()
    data["status_calls"].clear()
    assert call(spell_segment, 0x00e4, [35]) == 1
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
    trace = dict(setup={**setup, "randomSeed": seed}, initial=initial, before=before, after=after,
                 startMessages=start_messages, messages=data["status_calls"].copy(),
                 damageCalls=[], canceled=canceled, nativeReturn=native_return)
    initial_data = bytes.fromhex(initial["dataSegment"])
    pending_data = bytes.fromhex(before["dataSegment"])
    assert struct.unpack_from("<h", initial_data, 0x4e06)[0] - struct.unpack_from("<h", pending_data, 0x4e06)[0] == 9
    assert (not canceled and trace["messages"] == []) or (canceled and trace["messages"] == [[0, "Command Aborted."]])
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)

result = dict(sourceSha256=native["SOURCE_HASH"], traces=traces, limits=[
    "Native CASTLE2 learns spell35 and dispatches the selected level-two Huge Ogre through1090:34b8; the handler wakes it, checks eight neighboring cells in fixed order, and creates a species19 copy through1080:1d06.",
    "Only the captured level-two Huge Ogre at (1,13), player at (3,14), four native RNG seeds, and Escape are replayed; other targets and actor rosters remain guarded."])
result["resultSha256"] = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(resultSha256=result["resultSha256"], output=str(OUTPUT)), indent=2))
