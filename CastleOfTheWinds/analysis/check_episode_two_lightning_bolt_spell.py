"""Capture the native C2 Lightning Bolt hit against the adjacent level-two Huge Ogre."""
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
OUTPUT = EVIDENCE / "episode-2-lightning-bolt-spell-oracle.json.gz"

# Reuse the original level-two setup and native-call helpers from the adjacent spell fixture.
with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_magic_arrow_spell.py"))
base, cpu = native["base"], native["cpu"]
call, reset = native["call"], native["reset"]
spell_segment, input_segment = native["spell_segment"], native["input_segment"]
data = native["n"]

reset((2, 13), (0, 0))
learn = call(spell_segment, 0, [16])
assert learn == 0
spell = bytes(cpu.mem_read(base + 0x55C + 16 * 12, 12))
assert struct.unpack_from("<h", spell, 0)[0] == 4
assert struct.unpack_from("<H", spell, 2)[0] == 50

initial = native["snapshot"]()
native["damage_calls"].clear()
data["status_calls"].clear()
assert call(spell_segment, 0x00E4, [16]) == 1
before = native["snapshot"]()
data["status_calls"].clear()
data["user_calls"].clear()
data["hook"].__globals__["cursor_position"][:] = [48, 432]
assert call(input_segment, 0x04A4, [0x29]) == 0
after = native["snapshot"]()
assert native["damage_calls"] == [[0, 1, 4, 10]]
assert data["status_calls"][0][1] == "The Lightning Bolt hit the Huge Ogre!"

def slice_info(segment_index, offset, length):
    code = native["segments"][segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

setup = dict(spellIndex=16, manaCost=4, castingTime=50, target=[1, 13],
             learningSlice=slice_info(spell_segment, 0, 225),
             castSlice=slice_info(spell_segment, 0x00E4, 251),
             targetStartSlice=slice_info(spell_segment, 0x07B4, 78),
             dispatcherSlice=slice_info(spell_segment, 0x0332, 0x90),
             inputDispatcherSlice=slice_info(input_segment, 0x04A4, 0x10C),
             projectileEffectSlice=slice_info(spell_segment, 0x0808, 0x4A1))
trace = dict(
    setup=setup,
    initial=initial,
    before=before,
    after=after,
    messages=data["status_calls"].copy(), damageCalls=native["damage_calls"].copy())
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
traces = [trace]

reset((2, 13), (0, 0))
assert call(spell_segment, 0, [16]) == 0
initial = native["snapshot"]()
assert call(spell_segment, 0x00E4, [16]) == 1
before = native["snapshot"]()
data["status_calls"].clear()
cancel_return = call(input_segment, 0x04A4, [0x15])
after = native["snapshot"]()
trace = dict(setup=setup, initial=initial, before=before, after=after,
             messages=data["status_calls"].copy(), damageCalls=[], canceled=True, nativeReturn=cancel_return)
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
traces.append(trace)

result = dict(sourceSha256=native["SOURCE_HASH"], traces=traces, limits=[
    "Native CASTLE2 learns spell16, enters the shared target mode, and dispatches index16 to1090:0808.",
    "Only the captured adjacent Huge Ogre state is covered; other Lightning Bolt targets and actor schedules remain guarded."])
result["resultSha256"] = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(resultSha256=result["resultSha256"], output=str(OUTPUT)), indent=2))
