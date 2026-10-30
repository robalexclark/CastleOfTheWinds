"""Capture the ninth-action frontier after eight successful north moves on the exact level-nineteen route."""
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
OUTPUT = EVIDENCE / "episode-2-level-nineteen-ninth-route-oracle.json.gz"
source_hash = "6faef24ca5b58349253707463a587defd79a3a03abc0bbca399b9578f30cb5c6"
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != source_hash:
    raise AssertionError("Level-eighteen-to-nineteen source fixture changed; review this probe before reuse.")

def fixture(name):
    with gzip.open(EVIDENCE / name, "rt") as stream:
        return json.load(stream)

def fingerprint(state):
    heap_digest = hashlib.sha256()
    for allocation in state["allocations"]:
        heap_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]))
        heap_digest.update(bytes.fromhex(allocation["hex"]))
    return dict(dataSha256=hashlib.sha256(bytes.fromhex(state["dataSegment"])[:0x6000]).hexdigest(),
                heapSha256=heap_digest.hexdigest(), nextHandle=state["nextHandle"])

def run_fixture(name):
    return fixture(name)

def expected_prefix():
    first = run_fixture("episode-2-level-nineteen-first-moves-oracle.json.gz")
    sixth = run_fixture("episode-2-level-nineteen-sixth-moves-oracle.json.gz")
    seventh = run_fixture("episode-2-level-nineteen-seventh-moves-oracle.json.gz")
    eighth = run_fixture("episode-2-level-nineteen-eighth-moves-oracle.json.gz")
    return [
        first["actions"][0],
        next(x for x in first["continuations"] if x["firstAction"] == 1 and x["action"] == 1),
        next(x for x in first["thirdMoves"] if x["firstAction"] == 1 and x["secondAction"] == 1 and x["action"] == 1),
        next(x for x in first["fourthMoves"] if x["firstAction"] == 1 and x["secondAction"] == 1 and x["thirdAction"] == 1 and x["action"] == 1),
        next(x for x in first["fifthMoves"] if x["firstAction"] == 1 and x["secondAction"] == 1 and x["thirdAction"] == 1 and x["fourthAction"] == 1 and x["action"] == 1),
        next(x for x in next(f for f in sixth["frontiers"] if all(f[k] == 1 for k in ("firstAction", "secondAction", "thirdAction", "fourthAction", "fifthAction")))["branches"] if x["action"] == 1),
        next(x for x in next(f for f in seventh["frontiers"] if all(f[k] == 1 for k in ("firstAction", "secondAction", "thirdAction", "fourthAction", "fifthAction", "sixthAction")))["branches"] if x["action"] == 1),
        next(x for x in next(f for f in eighth["frontiers"] if all(f[k] == 1 for k in ("firstAction", "secondAction", "thirdAction", "fourthAction", "fifthAction", "sixthAction", "seventhAction")))["branches"] if x["action"] == 1),
    ]

expected = expected_prefix()
old_constructor_fixture = source_bytes
try:
    with contextlib.redirect_stdout(io.StringIO()):
        constructor = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_eighteen_to_nineteen.py"))
finally:
    SOURCE.write_bytes(old_constructor_fixture)
harness, native, state = constructor["harness"], constructor["harness"]["native"], constructor["result"]
reusable_local_blocks = harness["reusable_local_blocks"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]

def execute(action):
    before = native["capture"]()
    minimum_sp = [0x10000]
    def track_stack(uc, _address, _size, _user):
        minimum_sp[0] = min(minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))
    hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
        cpu.hook_del(hook)
    result = native["capture"]()
    return dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace,
                state=fingerprint(result), statusDelta=result["statusCalls"][len(before["statusCalls"]):],
                minimumStackPointer=minimum_sp[0]), result

prefix = []
for index, expected_action in enumerate(expected, 1):
    action, state = execute(1)
    expected_state = expected_action["state"]
    expected_fingerprint = fingerprint(expected_state) if "dataSegment" in expected_state else expected_state
    if action["nativeReturn"] != expected_action["nativeReturn"] or action["state"] != expected_fingerprint:
        raise AssertionError(f"Native level-nineteen prefix action {index} differs from its existing fixture.")
    if action["minimumStackPointer"] < 0x6000:
        raise AssertionError("Level-nineteen native stack overlaps gameplay state.")
    prefix.append(action)
    print(f"verified route prefix {index}/8", flush=True)

source_state = native["capture"]()
source_free_blocks = reusable_local_blocks.copy()
branches = []
for action_number in range(1, 9):
    native_state = bytes.fromhex(source_state["dataSegment"])
    cpu.mem_write(base, native_state)
    globals_["heap"].clear()
    globals_["global_blocks"].clear()
    for allocation in source_state["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", native_state, handle)[0]
        globals_["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    for allocation in source_state["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        globals_["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    globals_["next_handle"], globals_["next_pointer"] = source_state["nextHandle"], source_state["nextPointer"]
    globals_["next_global_handle"][0] = source_state["nextGlobalHandle"]
    globals_["next_global_offset"][0] = source_state["nextGlobalOffset"]
    globals_["next_global_segment"][0] = source_state["nextGlobalSegment"]
    reusable_local_blocks[:] = source_free_blocks
    result, _ = execute(action_number)
    branches.append(result)

result = dict(sourceSha256=source_hash, nativeSourceSha256=native["native"]["SOURCE_HASH"],
              prefix=prefix, source=fingerprint(source_state), sourceData=source_state["dataSegment"],
              sourceAllocations=source_state["allocations"], nextPointer=source_state["nextPointer"],
              sourceGlobalAllocations=source_state["globalAllocations"],
              nextGlobalHandle=source_state["nextGlobalHandle"], nextGlobalOffset=source_state["nextGlobalOffset"],
              nextGlobalSegment=source_state["nextGlobalSegment"], reusableLocalBlocks=source_free_blocks,
              branches=branches, limits=["Captures eight ninth actions after eight northward actions from this exact level-nineteen constructor output.",
                                         "Other level-nineteen routes, seeds and tenth actions are not established."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      prefixActions=len(prefix), ninthCases=len(branches),
                      moved=sum(branch["nativeReturn"] for branch in branches),
                      sourceFreeBlocks=source_free_blocks), indent=2))
