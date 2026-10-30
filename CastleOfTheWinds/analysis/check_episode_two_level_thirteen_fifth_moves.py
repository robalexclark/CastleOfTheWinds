"""Capture the fifth movement actions from each successful native fourth move."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-thirteen-fourth-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-fifth-moves-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "ae9ab7ad8122784f6a6b9cda44e70e0ac6ee3e2e3fbe85a804657daf720a52f6":
    raise AssertionError("Level-thirteen fourth-move fixture changed; review this probe before reuse.")
fixture = json.loads(gzip.decompress(source_bytes))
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
    globals_["next_handle"], globals_["next_pointer"] = saved["nextHandle"], saved["nextPointer"]
    globals_["next_global_handle"][0] = saved["nextGlobalHandle"]
    globals_["next_global_offset"][0] = saved["nextGlobalOffset"]
    globals_["next_global_segment"][0] = saved["nextGlobalSegment"]
    episode["reusable_local_blocks"].clear()

frontiers = []
for fourth in fixture["branches"]:
    if fourth["nativeReturn"] != 1:
        continue
    source = fourth["state"]
    branches = []
    for action in range(1, 9):
        restore(source)
        native["start_transition_trace"]()
        try:
            native["invoke_player_action"](action)
        finally:
            trace = native["stop_transition_trace"]()
        branches.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                             trace=trace, state=native["capture"]()))
    frontiers.append(dict(fourthAction=fourth["action"], source=source, branches=branches))

result = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
              nativeSourceSha256=native["native"]["SOURCE_HASH"], frontiers=frontiers,
              limits=["Captures fifth actions only after successful fourth actions from the 7/8/8 frontier.",
                      "Does not establish later actions or a route to the down stair."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), sha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      frontiers=[dict(fourthAction=f["fourthAction"],
                                      returns=[b["nativeReturn"] for b in f["branches"]],
                                      position=bytes.fromhex(f["source"]["dataSegment"])[0x4e22:0x4e24].hex())
                                 for f in frontiers]), indent=2))
