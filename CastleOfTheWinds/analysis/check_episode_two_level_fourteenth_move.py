"""Capture action5 from the native result of the pinned thirteenth level-twenty action."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
from pathlib import Path
from unicorn import UC_HOOK_CODE

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
THIRTEENTH = EVIDENCE / "episode-2-level-twenty-thirteenth-action-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twenty-fourteenth-action-oracle.json.gz"
THIRTEENTH_SHA256 = "b891f9767cd6b25c5d7d09663a213439e9d5219ed686ea81a4e1d69f3b4616e3"
if hashlib.sha256(THIRTEENTH.read_bytes()).hexdigest() != THIRTEENTH_SHA256:
    raise AssertionError("The thirteenth-action fixture changed; review this capture before reuse.")
predecessor = json.loads(gzip.decompress(THIRTEENTH.read_bytes()))

with contextlib.redirect_stdout(io.StringIO()):
    capture = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_thirteenth_move.py"))
native = capture["native"]
cpu = native["cpu"]
source = native["capture"]()
for key in ("dataSegment", "allocations", "nextHandle", "globalAllocations",
            "nextGlobalHandle", "nextGlobalOffset", "nextGlobalSegment", "statusCalls"):
    if source[key] != predecessor["result"][key]:
        raise AssertionError(f"The native replay of action13 differs from its fixture in {key}.")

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
fixture = dict(thirteenthFixtureSha256=THIRTEENTH_SHA256,
               nativeSourceSha256=native["native"]["SOURCE_HASH"], source=source,
               action=5, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace,
               minimumStackPointer=minimum_sp[0], result=result,
               limits=["Only action5 from the captured thirteenth-action result is covered."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
source_data, result_data = bytes.fromhex(source["dataSegment"]), bytes.fromhex(result["dataSegment"])
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      sourcePosition=(source_data[0x4E23], source_data[0x4E22]),
                      resultPosition=(result_data[0x4E23], result_data[0x4E22]),
                      statuses=result["statusCalls"][len(source["statusCalls"]):],
                      handlers=len(trace["handlerCalls"]), branches=len(trace["branchCalls"]),
                      random=len(trace["randomCalls"]), minimumStackPointer=minimum_sp[0]), indent=2))
