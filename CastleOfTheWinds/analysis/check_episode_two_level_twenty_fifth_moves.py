"""Capture fifth actions after each successful level-twenty fourth action."""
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
FOURTH_FIXTURE = EVIDENCE / "episode-2-level-twenty-fourth-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-twenty-fifth-moves-oracle.json.gz"
FOURTH_HASH = "c4102515b67fa85889ebf672d6f8c9b38b4f23187b2ec4957718b577d1452046"
if hashlib.sha256(FOURTH_FIXTURE.read_bytes()).hexdigest() != FOURTH_HASH:
    raise AssertionError("The fourth-move fixture changed; review this capture before reuse.")

with contextlib.redirect_stdout(io.StringIO()):
    fourth = json.loads(gzip.decompress(FOURTH_FIXTURE.read_bytes()))
    first = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_twenty_first_moves.py"))
native = first["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
source = first["source"]
prefix_keys = ("dataSegment", "allocations", "nextHandle", "nextPointer", "globalAllocations",
               "nextGlobalHandle", "nextGlobalOffset", "nextGlobalSegment", "userCalls", "statusCalls")
rng_entry = globals_["segments"][8]["address"] + 0x031A
frontiers = []

for fourth_action in (1, 5):
    native_fourth = next(case for case in fourth["actions"] if case["action"] == fourth_action)
    fourth_data = bytes.fromhex(native_fourth["state"]["dataSegment"])
    prefix_data = bytes.fromhex(fourth["prefix"]["state"]["dataSegment"])
    if fourth_data[0x4e23:0x4e24] == prefix_data[0x4e23:0x4e24] and fourth_data[0x4e22:0x4e23] == prefix_data[0x4e22:0x4e23]:
        raise AssertionError(f"Expected fourth action {fourth_action} to move.")
    actions = []
    for action in range(1, 9):
        first["restore_source"]()
        for prefix_action in (1, 1, 1, fourth_action):
            native["invoke_player_action"](prefix_action)
        fourth_state = native["capture"]()
        if any(fourth_state[key] != native_fourth["state"][key] for key in prefix_keys):
            raise AssertionError(f"Native prefix through fourth action {fourth_action} changed.")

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
        actions.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                            trace=trace, state=native["capture"](), minimumStackPointer=minimum_sp[0]))
        print(f"native fifth frontier after {fourth_action}: action {action}, "
              f"return {actions[-1]['nativeReturn']}, handlers {len(trace['handlerCalls'])}, "
              f"RNG {len(trace['randomCalls'])}, minimum SP {minimum_sp[0]:#x}", flush=True)
    frontiers.append(dict(fourthAction=fourth_action, state=native_fourth["state"], actions=actions))

fixture = dict(fourthMoveFixtureSha256=FOURTH_HASH, nativeSourceSha256=native["native"]["SOURCE_HASH"],
               source=source, frontiers=frontiers,
               limits=["Each frontier replays the pinned level-twenty transition and four-action route.",
                       "Only the two successful fourth-action inputs and their fifth actions are covered."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(),
                                 compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      frontiers=len(frontiers), cases=sum(len(frontier["actions"]) for frontier in frontiers)), indent=2))
