"""Capture the native level-thirteen kind-13 trap crossing after actions 6/6/6."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-thirteen-third-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-slow-trap-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "6f1c62033e0ca7040d2212183d589b7e245d1878b86370f16f479254e1c9d784":
    raise AssertionError("Level-thirteen third-move fixture changed; review this probe before reuse.")
fixture = json.loads(gzip.decompress(source_bytes))
branch = next(b for b in fixture["branches"] if (b["firstAction"], b["secondAction"], b["action"], b["nativeReturn"]) == (6, 6, 6, 1))
saved = branch["state"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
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
cell = 0x0cf2 + (36 * 64 + 56) * 3
object_index = data[cell + 2]
object_handle = struct.unpack_from("<H", data, 0x4a66 + object_index * 2)[0]
trap_before = next(a for a in saved["allocations"] if a["handle"] == object_handle)
if (data[cell], data[cell + 1], object_index) != (0x22, 0x33, 31) or bytes.fromhex(trap_before["hex"])[4] != 13:
    raise AssertionError("Captured action 6/6/6 no longer faces the expected level-thirteen kind-13 trap.")
native["start_transition_trace"]()
try:
    native["invoke_player_action"](5)
finally:
    trace = native["stop_transition_trace"]()
state = native["capture"]()
trap_after = next(a for a in state["allocations"] if a["handle"] == object_handle)
native["start_transition_trace"]()
try:
    native["invoke_player_action"](1)
finally:
    followup_trace = native["stop_transition_trace"]()
followup = native["capture"]()
result = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(), nativeSourceSha256=native["native"]["SOURCE_HASH"],
              parentActions=[6, 6, 6], source=saved, action=5, trace=trace, state=state,
              followup=dict(action=1, trace=followup_trace, state=followup),
              trap=dict(cell=[56, 36], tile=0x22, flags=0x33, objectIndex=object_index,
                        objectHandle=object_handle, before=trap_before, after=trap_after),
              limits=["Starts at the exact captured level-thirteen action-6/6/6 output.",
                      "Captures only this crossing; other trap kinds and routes remain outside this fixture."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), sha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]), beforeTrap=trap_before["hex"],
                      afterTrap=trap_after["hex"], randomCalls=trace["randomCalls"],
                      handlerCalls=trace["handlerCalls"]), indent=2))
