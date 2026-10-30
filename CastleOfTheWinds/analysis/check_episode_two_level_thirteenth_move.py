"""Capture one thirteenth action from the first verified level-twenty twelfth-action frontier."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path
from unicorn import UC_HOOK_CODE

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
TWELFTH = EVIDENCE / "episode-2-level-twenty-twelfth-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twenty-thirteenth-action-oracle.json.gz"
TWELFTH_SHA256 = "459b436f5e30886615ec7d2efe38662d07239f561243798f5656c770ce0664b7"
if hashlib.sha256(TWELFTH.read_bytes()).hexdigest() != TWELFTH_SHA256:
    raise AssertionError("The twelfth-move fixture changed; review this capture before reuse.")

with contextlib.redirect_stdout(io.StringIO()):
    twelfth = json.loads(gzip.decompress(TWELFTH.read_bytes()))
    first = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_twenty_first_moves.py"))
native = first["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
frontier = twelfth["frontiers"][0]
prefix = (1, 1, 1, frontier["fourthAction"], frontier["fifthAction"],
          frontier["sixthAction"], frontier["seventhAction"], frontier["eighthAction"],
          frontier["ninthAction"], frontier["tenthAction"], frontier["eleventhAction"])
source_action = frontier["actions"][0]
if source_action["action"] != 1:
    raise AssertionError("The selected thirteenth-action source is not the captured action1 outcome.")

first["restore_source"]()
for action in (*prefix, source_action["action"]):
    native["invoke_player_action"](action)
source = native["capture"]()
expected_source = source_action["state"]
for key in ("dataSegment", "allocations", "nextHandle", "globalAllocations",
            "nextGlobalHandle", "nextGlobalOffset", "nextGlobalSegment", "statusCalls"):
    differs = source[key] != expected_source[key]
    if key == "dataSegment":
        current, expected = bytes.fromhex(source[key]), bytes.fromhex(expected_source[key])
        differs = current[:0x6000] != expected[:0x6000]
    if differs:
        raise AssertionError(f"The selected 12-action native source differs in {key}.")

minimum_sp = [0x10000]
def track_stack(uc, _address, _size, _user):
    minimum_sp[0] = min(minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))

hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
native["start_transition_trace"]()
try:
    native["invoke_player_action"](5)
finally:
    trace = native["stop_transition_trace"]()
    cpu.hook_del(hook)
result = native["capture"]()
fixture = dict(twelfthFixtureSha256=TWELFTH_SHA256, nativeSourceSha256=native["native"]["SOURCE_HASH"],
               prefixActions=list(prefix), sourceAction=source_action["action"], action=5,
               source=source, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
               trace=trace, minimumStackPointer=minimum_sp[0], result=result,
               limits=["Only the first captured thirteenth-action source and action1 are covered."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
source_data, result_data = bytes.fromhex(source["dataSegment"]), bytes.fromhex(result["dataSegment"])
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      prefix=list(prefix),
                      sourcePosition=(source_data[0x4E23], source_data[0x4E22]),
                      resultPosition=(result_data[0x4E23], result_data[0x4E22]),
                      handlers=len(trace["handlerCalls"]), branches=len(trace["branchCalls"]),
                      random=len(trace["randomCalls"]), minimumStackPointer=minimum_sp[0]), indent=2))
