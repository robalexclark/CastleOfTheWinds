"""Capture native C2 Transmogrify Monster against the captured level-two Huge Ogre."""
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
OUTPUT = EVIDENCE / "episode-2-transmogrify-monster-spell-oracle.json.gz"

with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_magic_arrow_spell.py"))
call, reset = native["call"], native["reset"]
spell_segment, input_segment = native["spell_segment"], native["input_segment"]
data = native["n"]


def slice_info(segment, offset, length):
    code = native["segments"][segment]["original"]
    return dict(segmentIndex=segment, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())


setup = dict(spellIndex=31, manaCost=9, castingTime=50, target=[1, 13], player=[5, 13],
             learningSlice=slice_info(spell_segment, 0, 225),
             castSlice=slice_info(spell_segment, 0x00E4, 251),
             targetStartSlice=slice_info(spell_segment, 0x07B4, 78),
             dispatcherSlice=slice_info(spell_segment, 0x0332, 0x90),
             transmogrifySlice=slice_info(spell_segment, 0x3242, 0x14A),
             selectionSlice=slice_info(16, 0x184E, 0x2F),
             creationSlice=slice_info(16, 0x1880, 0x334),
             wakeSlice=slice_info(15, 0x55DC, 0x32),
             inputDispatcherSlice=slice_info(input_segment, 0x04A4, 0x10C))

traces = []
for seed in (0xC8D41FF1, 0x478B4167, 0x2E130A5D, 0x97B7DD2, 0x22DC176B, 0xE37E3706):
    reset((5, 13), (0, 0))
    assert call(spell_segment, 0, [31]) == 0
    cpu = native["cpu"]
    base = native["base"]
    cpu.mem_write(base + 0x4E02, struct.pack("<hh", 100, 100))
    cpu.mem_write(base + 0x4E06, struct.pack("<hh", 100, 100))
    cpu.mem_write(base + 0x4FCA, struct.pack("<I", seed))
    initial = native["snapshot"]()
    data["status_calls"].clear()
    assert call(spell_segment, 0x00E4, [31]) == 1
    before = native["snapshot"]()
    start_messages = data["status_calls"].copy()
    data["status_calls"].clear()
    data["user_calls"].clear()
    data["hook"].__globals__["cursor_position"][:] = [48, 432]
    native_return = call(input_segment, 0x04A4, [0x29])
    after = native["snapshot"]()
    trace = dict(setup={**setup, "randomSeed": seed}, initial=initial, before=before, after=after,
                 startMessages=start_messages, messages=data["status_calls"].copy(),
                 nativeReturn=native_return)
    initial_data = bytes.fromhex(initial["dataSegment"])
    pending_data = bytes.fromhex(before["dataSegment"])
    assert struct.unpack_from("<h", initial_data, 0x4E06)[0] - struct.unpack_from("<h", pending_data, 0x4E06)[0] == 9
    assert trace["startMessages"] == [[0, "Command Pending: Magic Spell..."]]
    assert trace["messages"] == [] and native_return == 1
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)

result = dict(sourceSha256=native["SOURCE_HASH"], traces=traces, limits=[
    "Native CASTLE2 learns spell31, casts it at the captured level-two Huge Ogre at (1,13), and selects a random replacement through1080:184e/1080:1880; the old map object is retargeted to the new actor.",
    "Only the captured level-two Huge Ogre, player at (5,13), six native RNG seeds, and the no-message target path are replayed; other targets, actor rosters and post-transformation combat remain guarded."])
result["resultSha256"] = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(resultSha256=result["resultSha256"], output=str(OUTPUT)), indent=2))
