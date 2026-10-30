"""Capture seventh actions from every successful sixth action in the native 7/8/8 route."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = EVIDENCE / "episode-2-level-thirteen-sixth-moves-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-thirteen-seventh-moves-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    episode = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = episode["native"]
source_bytes = SOURCE.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "d6309f2d3359a77ca7acf5d8bbfdc4e2850e4e03bcd07cb5e7c81cdc82548c7d":
    raise AssertionError("Level-thirteen sixth-move fixture changed; review this probe before reuse.")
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
for frontier in fixture["frontiers"]:
    for sixth in frontier["branches"]:
        if sixth["nativeReturn"] != 1:
            continue
        source = sixth["state"]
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
        frontiers.append(dict(fourthAction=frontier["fourthAction"], fifthAction=frontier["fifthAction"],
                              sixthAction=sixth["action"],
                              source=source, branches=branches))

result = dict(sourceSha256=hashlib.sha256(source_bytes).hexdigest(),
              nativeSourceSha256=native["native"]["SOURCE_HASH"], frontiers=frontiers,
              limits=["Captures seventh actions only after successful sixth actions from the exact 7/8/8 route.",
                      "Does not establish later actions or a route to the down stair."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), sha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      frontierCount=len(frontiers), cases=sum(len(f["branches"]) for f in frontiers),
                      positions=[bytes.fromhex(f["source"]["dataSegment"])[0x4e22:0x4e24].hex()
                                 for f in frontiers]), indent=2))
