"""Capture the fourth movement actions from the native 7/8/8 frontier."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-thirteen-third-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-fourth-moves-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "6f1c62033e0ca7040d2212183d589b7e245d1878b86370f16f479254e1c9d784":
    raise AssertionError("Level-thirteen third-move fixture changed; review this probe before reuse.")
fixture = json.loads(gzip.decompress(source_bytes))
parent = next(branch for branch in fixture["branches"] if
              (branch["firstAction"], branch["secondAction"], branch["action"], branch["nativeReturn"]) == (7, 8, 8, 1))
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
saved = parent["state"]
def restore():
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
    globals_["next_handle"], globals_["next_pointer"] = saved["nextHandle"], saved["nextPointer"]
    globals_["next_global_handle"][0] = saved["nextGlobalHandle"]
    globals_["next_global_offset"][0] = saved["nextGlobalOffset"]
    globals_["next_global_segment"][0] = saved["nextGlobalSegment"]
    episode["reusable_local_blocks"].clear()

branches = []
for action in range(1, 9):
    restore()
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](action)
    finally:
        trace = native["stop_transition_trace"]()
    state = native["capture"]()
    branches.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), trace=trace, state=state))
result = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
              nativeSourceSha256=native["native"]["SOURCE_HASH"],
              parent=dict(firstAction=7, secondAction=8, thirdAction=8, state=saved), branches=branches,
              limits=["Captures all eight fourth actions from the exact native 7/8/8 output.",
                      "Does not establish a route to the down stair or later movement coverage."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), sha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      returns=[b["nativeReturn"] for b in branches],
                      positions=[(bytes.fromhex(b["state"]["dataSegment"])[0x4e23],
                                  bytes.fromhex(b["state"]["dataSegment"])[0x4e22]) for b in branches]), indent=2))
