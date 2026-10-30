"""Capture eighth actions from every successful seventh action on the exact level-nineteen route."""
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
SOURCE = EVIDENCE / "episode-2-level-nineteen-seventh-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-nineteen-eighth-moves-oracle.json.gz"
CODE_OUTPUT = ROOT / "CastleOfTheWinds/Runtime/EpisodeTwoLevelNineteenEighthInputs.cs"
source_bytes = SOURCE.read_bytes()
source_hash = "9e419e9eb4257ae8c8145101c594799ba4158fe2c445b735e595ebbd62459357"
if hashlib.sha256(source_bytes).hexdigest() != source_hash:
    raise AssertionError("Level-nineteen seventh-move fixture changed; review this probe before reuse.")
fixture = json.loads(gzip.decompress(source_bytes))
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


def fingerprint(state):
    heap_digest = hashlib.sha256()
    for allocation in state["allocations"]:
        heap_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]))
        heap_digest.update(bytes.fromhex(allocation["hex"]))
    return dict(dataSha256=hashlib.sha256(bytes.fromhex(state["dataSegment"])[:0x6000]).hexdigest(),
                heapSha256=heap_digest.hexdigest(), nextHandle=state["nextHandle"])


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
    state = native["capture"]()
    return dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                trace=trace, state=fingerprint(state), statusDelta=state["statusCalls"][len(before["statusCalls"]):],
                minimumStackPointer=minimum_sp[0])


frontiers = []
for frontier in fixture["frontiers"]:
    for seventh in frontier["branches"]:
        if seventh["nativeReturn"] != 1:
            continue
        restore(frontier["source"])
        replayed = execute(seventh["action"])
        if replayed["nativeReturn"] != 1 or replayed["state"] != seventh["state"]:
            raise AssertionError("Replayed seventh action no longer matches its captured native frontier.")
        state = native["capture"]()
        branches = []
        for action in range(1, 9):
            restore(state)
            branches.append(execute(action))
        frontiers.append(dict(firstAction=frontier["firstAction"], secondAction=frontier["secondAction"],
                              thirdAction=frontier["thirdAction"], fourthAction=frontier["fourthAction"],
                              fifthAction=frontier["fifthAction"], sixthAction=frontier["sixthAction"],
                              seventhAction=seventh["action"], source=fingerprint(state), branches=branches))

result = dict(sourceSha256=source_hash, nativeSourceSha256=native["native"]["SOURCE_HASH"], frontiers=frontiers,
              limits=["Captures eighth actions from each successful seventh action on the exact level-nineteen constructor route.",
                      "Other level-nineteen inputs and ninth actions are not established."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
inputs = sorted({f'{frontier["source"]["dataSha256"]}:{frontier["source"]["heapSha256"]}:{frontier["source"]["nextHandle"]:04x}'
                 for frontier in frontiers})
code = ["namespace CastleOfTheWinds.Runtime;", "",
        "// Exact data/heap/allocator fingerprints for successful native seventh actions.",
        "internal static class EpisodeTwoLevelNineteenEighthInputs", "{",
        "    internal static readonly HashSet<string> Values = new(StringComparer.Ordinal)", "    {"]
code.extend(f'        "{value}",' for value in inputs)
code.extend(["    };", "}"])
CODE_OUTPUT.write_text("\n".join(code) + "\n")
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      codeOutput=str(CODE_OUTPUT), exactInputCount=len(inputs),
                      frontierCount=len(frontiers), cases=sum(len(f["branches"]) for f in frontiers),
                      successful=sum(b["nativeReturn"] for f in frontiers for b in f["branches"])), indent=2))
