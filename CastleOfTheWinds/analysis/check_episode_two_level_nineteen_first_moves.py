"""Capture the eight native first movement actions from the recorded level-nineteen constructor output."""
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
SOURCE = EVIDENCE / "episode-2-level-eighteen-to-nineteen-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-nineteen-first-moves-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
source_hash = "6faef24ca5b58349253707463a587defd79a3a03abc0bbca399b9578f30cb5c6"
if hashlib.sha256(source_bytes).hexdigest() != source_hash:
    raise AssertionError("Level-nineteen source fixture changed; review this probe before reuse.")
source = json.loads(gzip.decompress(source_bytes))["state"]
with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))["native"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]


def restore(state):
    data = bytes.fromhex(state["dataSegment"])
    cpu.mem_write(base, data)
    globals_["heap"].clear()
    globals_["global_blocks"].clear()
    for allocation in state["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        globals_["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    for allocation in state["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        globals_["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    globals_["next_handle"], globals_["next_pointer"] = state["nextHandle"], state["nextPointer"]
    globals_["next_global_handle"][0] = state["nextGlobalHandle"]
    globals_["next_global_offset"][0] = state["nextGlobalOffset"]
    globals_["next_global_segment"][0] = state["nextGlobalSegment"]


if struct.unpack_from("<H", bytes.fromhex(source["dataSegment"]), 0x0096)[0] != 19:
    raise AssertionError("The source fixture is not a level-nineteen constructor output.")
results = []
continuations = []
third_moves = []
fourth_moves = []
fifth_moves = []


def execute(action):
    before_status_count = len(native["capture"]()["statusCalls"])
    minimum_sp = [0x10000]
    def track_stack(uc, _address, _size, _user):
        minimum_sp[0] = min(minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))
    stack_hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
        cpu.hook_del(stack_hook)
    state = native["capture"]()
    return dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace,
                state=state, statusDelta=state["statusCalls"][before_status_count:],
                minimumStackPointer=minimum_sp[0])


for action in range(1, 9):
    restore(source)
    result = execute(action)
    results.append(result)
    if result["nativeReturn"]:
        for next_action in range(1, 9):
            restore(result["state"])
            continuations.append(dict(firstAction=action, **execute(next_action)))
for continuation in continuations:
    if continuation["nativeReturn"]:
        for third_action in range(1, 9):
            restore(continuation["state"])
            third_moves.append(dict(firstAction=continuation["firstAction"],
                                    secondAction=continuation["action"], **execute(third_action)))
for third in third_moves:
    if third["nativeReturn"]:
        for fourth_action in range(1, 9):
            restore(third["state"])
            fourth_moves.append(dict(firstAction=third["firstAction"], secondAction=third["secondAction"],
                                     thirdAction=third["action"], **execute(fourth_action)))
for fourth in fourth_moves:
    if fourth["nativeReturn"]:
        for fifth_action in range(1, 9):
            restore(fourth["state"])
            fifth_moves.append(dict(firstAction=fourth["firstAction"], secondAction=fourth["secondAction"],
                                    thirdAction=fourth["thirdAction"], fourthAction=fourth["action"],
                                    **execute(fifth_action)))

fixture = dict(sourceSha256=source_hash, nativeSourceSha256=native["native"]["SOURCE_HASH"],
               source=source, actions=results, continuations=continuations, thirdMoves=third_moves,
               fourthMoves=fourth_moves, fifthMoves=fifth_moves,
               limits=["Each direction starts independently from the exact level-nineteen constructor output.",
                       "Captured actions continue through fifth moves from successful fourth results; sixth actions and other level-nineteen states are not established."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      actions=len(results), returns=[r["nativeReturn"] for r in results],
                      positions=[(bytes.fromhex(r["state"]["dataSegment"])[0x4e23],
                                  bytes.fromhex(r["state"]["dataSegment"])[0x4e22]) for r in results],
                      minimumStackPointers=[r["minimumStackPointer"] for r in results],
                      continuations=len(continuations),
                      continuationReturns=[r["nativeReturn"] for r in continuations],
                      thirdMoves=len(third_moves),
                      thirdReturns=[r["nativeReturn"] for r in third_moves],
                      fourthMoves=len(fourth_moves),
                      fourthReturns=[r["nativeReturn"] for r in fourth_moves],
                      fifthMoves=len(fifth_moves),
                      fifthSuccessful=sum(r["nativeReturn"] for r in fifth_moves),
                      handlers=[len(r["trace"]["handlerCalls"]) for r in results],
                      randomCalls=[len(r["trace"]["randomCalls"]) for r in results]), indent=2))
