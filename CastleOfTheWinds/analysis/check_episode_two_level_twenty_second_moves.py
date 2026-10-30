"""Capture the next native movement frontier after each successful level-twenty first move."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_BP, UC_X86_REG_SI

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
FIRST_FIXTURE = EVIDENCE / "episode-2-level-twenty-first-moves-oracle.json.gz"
FIRST_HASH = "ead70be1dd36e9d658e4e8c75bdce9868f673bd690dbeb82a1e2d9c7c2ad12fc"
OUTPUT = EVIDENCE / "episode-2-level-twenty-second-moves-oracle.json.gz"
if hashlib.sha256(FIRST_FIXTURE.read_bytes()).hexdigest() != FIRST_HASH:
    raise AssertionError("The first-move fixture changed; review this probe before reuse.")

with contextlib.redirect_stdout(io.StringIO()):
    first = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_twenty_first_moves.py"))
native, harness = first["native"], first["harness"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
source = first["source"]
source_moves = first["actions"]
rng_entry = globals_["segments"][8]["address"] + 0x031A

def run_action(action):
    minimum_sp = [0x10000]
    rng_call_sites = []
    descriptor_calls = []
    def track_stack(uc, _address, _size, _user):
        minimum_sp[0] = min(minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))
    def track_rng_call_site(uc, address, _size, _user):
        sp = uc.reg_read(native["UC_X86_REG_SP"])
        return_ip, return_cs, bound = struct.unpack("<3H", uc.mem_read(base + sp, 6))
        handler_calls = native["start_transition_trace"].__globals__["transition_handler_calls"]
        rng_call_sites.append(dict(callerCs=return_cs, callerIp=return_ip, bound=bound,
                                   state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0],
                                   activeHandler=handler_calls[-1] if handler_calls else None))
    hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
    rng_hook = cpu.hook_add(UC_HOOK_CODE, track_rng_call_site, begin=rng_entry, end=rng_entry)
    def track_descriptor_call(uc, _address, _size, _user):
        bp = uc.reg_read(UC_X86_REG_BP)
        actor_pointer = struct.unpack("<H", uc.mem_read(base + bp + 10, 2))[0]
        actor = bytes(uc.mem_read(base + actor_pointer, 34))
        descriptor_pointer = uc.reg_read(UC_X86_REG_SI)
        descriptor_calls.append(dict(handle=struct.unpack_from("<H", actor, 28)[0], species=actor[1],
                                     descriptor=bytes(uc.mem_read(base + descriptor_pointer, 4)).hex(),
                                     random=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))
    descriptor_hook = cpu.hook_add(UC_HOOK_CODE, track_descriptor_call,
                                   begin=native["segments"][15]["address"] + 0x4421,
                                   end=native["segments"][15]["address"] + 0x4421)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
        cpu.hook_del(hook)
        cpu.hook_del(rng_hook)
        cpu.hook_del(descriptor_hook)
    trace["randomCallSites"] = rng_call_sites
    trace["descriptorCalls"] = descriptor_calls
    return cpu.reg_read(native["UC_X86_REG_AX"]), trace, native["capture"](), minimum_sp[0]

cases = []
for first_action in (1, 5):
    expected_first = next(item for item in source_moves if item["action"] == first_action)
    for action in range(1, 9):
        first["restore_source"]()
        first_return, first_trace, first_state, first_minimum_sp = run_action(first_action)
        for key in ("dataSegment", "allocations", "nextHandle", "nextPointer", "globalAllocations",
                    "nextGlobalHandle", "nextGlobalOffset", "nextGlobalSegment", "userCalls", "statusCalls"):
            if first_state[key] != expected_first["state"][key]:
                raise AssertionError(f"First action {first_action} no longer matches its captured state at {key}.")
        second_return, second_trace, second_state, second_minimum_sp = run_action(action)
        cases.append(dict(firstAction=first_action, action=action, firstReturn=first_return,
                          firstTrace=first_trace, firstState=first_state, firstMinimumStackPointer=first_minimum_sp,
                          nativeReturn=second_return, trace=second_trace, state=second_state,
                          minimumStackPointer=second_minimum_sp))
        print(f"native second frontier: first action {first_action}, action {action}, return {second_return}, "
              f"handlers {len(second_trace['handlerCalls'])}, RNG {len(second_trace['randomCalls'])}, "
              f"minimum SP {second_minimum_sp:#x}", flush=True)

fixture = dict(firstMoveFixtureSha256=FIRST_HASH, nativeSourceSha256=native["native"]["SOURCE_HASH"],
               source=source, reusableLocalBlocks=first["transition"]["reusableLocalBlocksAfter"], actions=cases,
               limits=["Each case independently restores the pinned level-twenty transition, repeats its captured first move, then runs one next action.",
                       "Only the two captured first-move frontiers are tested; other level-twenty sources remain unestablished."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      cases=len(cases)), indent=2))
