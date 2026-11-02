"""Capture eighth directions from moved seventh-action level-fourteen states."""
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
SOURCE = EVIDENCE / "episode-2-level-fourteen-seventh-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-fourteen-eighth-moves-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "39cae271b7bb7e70e7d7b0c1ace741e697fe3470a00f0e106a617b2d70885392":
    raise AssertionError("Level-fourteen seventh-move fixture changed; review this capture before reuse.")
seventh = json.loads(gzip.decompress(source_bytes))
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]


def restore(saved):
    data = bytes.fromhex(saved["dataSegment"])
    cpu.mem_write(base, data)
    globals_["heap"].clear()
    globals_["global_blocks"].clear()
    for allocation in saved["allocations"]:
        handle, record = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        globals_["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    for allocation in saved["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        globals_["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    globals_["next_handle"] = saved["nextHandle"]
    globals_["next_pointer"] = saved["nextPointer"]
    globals_["next_global_handle"][0] = saved["nextGlobalHandle"]
    globals_["next_global_offset"][0] = saved["nextGlobalOffset"]
    globals_["next_global_segment"][0] = saved["nextGlobalSegment"]
    episode["reusable_local_blocks"].clear()


branches = []
for parent in seventh["branches"]:
    parent_data = bytes.fromhex(parent["state"]["dataSegment"])
    source_data = bytes.fromhex(parent["source"]["dataSegment"])
    if (parent_data[0x4e22], parent_data[0x4e23]) == (source_data[0x4e22], source_data[0x4e23]): continue
    first_action, second_action, third_action, fourth_action, fifth_action, sixth_action, seventh_action = parent["firstAction"], parent["secondAction"], parent["thirdAction"], parent["fourthAction"], parent["fifthAction"], parent["sixthAction"], parent["action"]
    first_state = parent["state"]
    for action in range(1, 9):
        restore(first_state)
        globals_["status_calls"].clear()
        globals_["user_calls"].clear()
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            trace = native["stop_transition_trace"]()
        state = native["capture"]()
        state_data = bytes.fromhex(state["dataSegment"])
        source_data = bytes.fromhex(first_state["dataSegment"])
        native_moved = (state_data[0x4e22], state_data[0x4e23]) != (source_data[0x4e22], source_data[0x4e23])
        branches.append(dict(firstAction=first_action, secondAction=second_action, thirdAction=third_action, fourthAction=fourth_action, fifthAction=fifth_action, sixthAction=sixth_action, seventhAction=seventh_action, action=action, source=first_state, nativeMoved=native_moved,
                             nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace, state=state,
                             statusDelta=state["statusCalls"]))

fixture = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
               nativeSourceSha256=native["native"]["SOURCE_HASH"], branches=branches,
               limits=["Captures eighth actions from each moved exact seventh-move output.",
                       "Does not establish ninth or later movement actions."])
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      branches=len(branches), moved=sum(branch["nativeMoved"] for branch in branches),
                      blocked=sum(not branch["nativeMoved"] for branch in branches),
                      randomCalls=sorted({len(branch["trace"]["randomCalls"]) for branch in branches}),
                      handlerCalls=sorted({len(branch["trace"]["handlerCalls"]) for branch in branches})), indent=2))
