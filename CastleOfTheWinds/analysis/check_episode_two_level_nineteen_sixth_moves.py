"""Capture sixth actions from each successful fifth action on the exact level-nineteen route."""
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
SOURCE = EVIDENCE / "episode-2-level-nineteen-first-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-nineteen-sixth-moves-oracle.json.gz"
source_bytes = SOURCE.read_bytes()
source_hash = "4658c5cda55c198f68bc6dacdd337a736a5e12d050147eecb8563e645066181e"
if hashlib.sha256(source_bytes).hexdigest() != source_hash:
    raise AssertionError("Level-nineteen fifth-move fixture changed; review this probe before reuse.")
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

frontiers = []
for fifth in fixture["fifthMoves"]:
    if fifth["nativeReturn"] != 1:
        continue
    source = fifth["state"]
    branches = []
    for action in range(1, 9):
        restore(source)
        minimum_sp = [0x10000]
        def track_stack(uc, _address, _size, _user):
            minimum_sp[0] = min(minimum_sp[0], uc.reg_read(native["UC_X86_REG_SP"]))
        before_status_count = len(native["capture"]()["statusCalls"])
        hook = cpu.hook_add(UC_HOOK_CODE, track_stack)
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            trace = native["stop_transition_trace"]()
            cpu.hook_del(hook)
        state = native["capture"]()
        branches.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                             trace=trace, state=state,
                             statusDelta=state["statusCalls"][before_status_count:],
                             minimumStackPointer=minimum_sp[0]))
    frontiers.append(dict(firstAction=fifth["firstAction"], secondAction=fifth["secondAction"],
                          thirdAction=fifth["thirdAction"], fourthAction=fifth["fourthAction"],
                          fifthAction=fifth["action"], source=source, branches=branches))

result = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
              nativeSourceSha256=native["native"]["SOURCE_HASH"], frontiers=frontiers,
              limits=["Captures sixth actions after successful fifth actions from the exact level-nineteen constructor state.",
                      "Other level-nineteen inputs and seventh actions are not established."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      frontierCount=len(frontiers), cases=sum(len(f["branches"]) for f in frontiers),
                      successful=sum(b["nativeReturn"] for f in frontiers for b in f["branches"])), indent=2))
