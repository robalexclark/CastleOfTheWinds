"""Capture the third movement frontier after the pinned level-twenty north route."""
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
SECOND_FIXTURE = EVIDENCE / "episode-2-level-twenty-second-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twenty-third-moves-oracle.json.gz"
SECOND_HASH = "491e4feffb462379794793981ac8f3c8b5c856659ec852f0fe91cf6022409488"
if hashlib.sha256(SECOND_FIXTURE.read_bytes()).hexdigest() != SECOND_HASH:
    raise AssertionError("The second-move fixture changed; review this probe before reuse.")

with contextlib.redirect_stdout(io.StringIO()):
    second = json.loads(gzip.decompress(SECOND_FIXTURE.read_bytes()))
    first = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_twenty_first_moves.py"))
native = first["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
source = first["source"]
prefix = next(case for case in second["actions"] if case["firstAction"] == 1 and case["action"] == 1)
prefix_keys = ("dataSegment", "allocations", "nextHandle", "nextPointer", "globalAllocations",
               "nextGlobalHandle", "nextGlobalOffset", "nextGlobalSegment", "userCalls", "statusCalls")
rng_entry = globals_["segments"][8]["address"] + 0x031A
cases = []

for action in range(1, 9):
    first["restore_source"]()
    native["invoke_player_action"](1)
    first_state = native["capture"]()
    if any(first_state[key] != prefix["firstState"][key] for key in prefix_keys):
        raise AssertionError("The first action no longer matches the pinned second-frontier input.")
    native["invoke_player_action"](1)
    second_state = native["capture"]()
    if any(second_state[key] != prefix["state"][key] for key in prefix_keys):
        raise AssertionError("The second action no longer matches the pinned third-frontier input.")

    minimum_sp = [0x10000]
    random_call_sites = []

    def track_stack(uc, _address, _size, _user):
        minimum_sp[0] = min(minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))

    def track_rng(uc, _address, _size, _user):
        sp = uc.reg_read(native["UC_X86_REG_SP"])
        return_ip, return_cs, bound = struct.unpack("<3H", uc.mem_read(base + sp, 6))
        active = native["start_transition_trace"].__globals__["transition_handler_calls"]
        random_call_sites.append(dict(callerCs=return_cs, callerIp=return_ip, bound=bound,
                                      state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0],
                                      activeHandler=active[-1] if active else None))

    stack_hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
    rng_hook = cpu.hook_add(UC_HOOK_CODE, track_rng, begin=rng_entry, end=rng_entry)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
        cpu.hook_del(stack_hook)
        cpu.hook_del(rng_hook)
    trace["randomCallSites"] = random_call_sites
    cases.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                      trace=trace, state=native["capture"](),
                      minimumStackPointer=minimum_sp[0]))
    print(f"native third frontier: action {action}, return {cases[-1]['nativeReturn']}, "
          f"handlers {len(trace['handlerCalls'])}, RNG {len(trace['randomCalls'])}, "
          f"minimum SP {minimum_sp[0]:#x}", flush=True)

fixture = dict(secondMoveFixtureSha256=SECOND_HASH, nativeSourceSha256=native["native"]["SOURCE_HASH"],
               source=source, reusableLocalBlocks=first["transition"]["reusableLocalBlocksAfter"],
               prefix=dict(firstAction=1, secondAction=1, state=prefix["state"]), actions=cases,
               limits=["Each action independently restores the pinned level-twenty transition and repeats the two captured north moves.",
                       "Only this level-twenty input, prefix and eight third actions are covered."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(),
                                 compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      cases=len(cases)), indent=2))
