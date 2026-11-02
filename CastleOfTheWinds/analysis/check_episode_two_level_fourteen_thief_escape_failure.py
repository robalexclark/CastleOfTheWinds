"""Capture a failed native level-fourteen Thief escape roll on its recorded frontier."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

root = Path(__file__).resolve().parents[2]
evidence = root / "CastleOfTheWinds/evidence/ghidra"
source_path = evidence / "episode-2-level-fourteen-fifth-moves-oracle.json.gz"
source_bytes = source_path.read_bytes()
if hashlib.sha256(source_bytes).hexdigest() != "8cbbfcb866dcd17d70d04ed6b8a53958211e66211167a8a4ca9bbdc42fc0b8bb":
    raise AssertionError("Recorded level-fourteen movement fixture changed.")
with contextlib.redirect_stdout(io.StringIO()):
    harness = runpy.run_path(str(root / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
native = harness["native"]
fixture = json.loads(gzip.decompress(source_bytes))
branch = next(case for case in fixture["branches"] if case["action"] == 5 and
              any(call[1] == "You feel a tug on your purse" for call in case["statusDelta"]))
saved = branch["source"]
data = bytearray.fromhex(saved["dataSegment"])
struct.pack_into("<I", data, 0x4fca, 2)
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
cpu.mem_write(base, bytes(data))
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
harness["reusable_local_blocks"].clear()
thief_handle = 0x684c
if thief_handle not in globals_["heap"]:
    raise AssertionError("Captured adjacent Thief handle changed.")
pointer, length = globals_["heap"][thief_handle]
thief = bytearray(cpu.mem_read(base + pointer, length))
if length != 38 or thief[1] != 1 or (thief[23], thief[22]) != (15, 47):
    raise AssertionError("The captured adjacent level-fourteen Thief changed.")
struct.pack_into("<H", thief, 30, 1)
cpu.mem_write(base + pointer, bytes(thief))

source = dict(saved)
source["dataSegment"] = bytes(data).hex()
source["allocations"] = [dict(handle=handle, length=size,
    hex=bytes(cpu.mem_read(base + pointer, size)).hex())
    for handle, (pointer, size) in sorted(globals_["heap"].items())]
globals_["status_calls"].clear()
globals_["user_calls"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](5)
finally:
    trace = native["stop_transition_trace"]()
state = native["capture"]()
if any(call[1] == "The Thief vanishes!" for call in state["statusCalls"]):
    raise AssertionError(f"Native unexpectedly escaped: status={state['statusCalls']}, draws={trace['randomCalls']}")
escaped = next(bytes.fromhex(allocation["hex"]) for allocation in state["allocations"]
               if allocation["handle"] == thief_handle)
if struct.unpack_from("<H", escaped, 30)[0] != 1 or struct.unpack_from("<H", escaped, 32)[0] != 0 or \
        [call["bound"] for call in trace["randomCalls"][:4]] != [100, 2, 2, 3] or \
        ((trace["randomCalls"][3]["state"] >> 16) * 3 >> 16) == 0:
    raise AssertionError(f"Native Thief failed-escape state or RNG sequence changed: {escaped.hex()}, {trace['randomCalls']}")
result = dict(nativeSourceSha256=native["native"]["SOURCE_HASH"],
    sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(), source=source,
    action=5, trace=trace, state=state, statusDelta=state["statusCalls"],
    limits=["Captured fifth-frontier action5 with the adjacent Thief state bit set and seed 2; native RNG(3) escape draw is nonzero.",
            "Other escape destinations, cooldown continuation and level-fourteen source states remain separate cases."])
output = evidence / "episode-2-level-fourteen-thief-escape-failure-oracle.json.gz"
encoded = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
output.write_bytes(encoded)
print(json.dumps(dict(output=str(output), compressedSha256=hashlib.sha256(encoded).hexdigest(),
    statusDelta=state["statusCalls"], randomCalls=trace["randomCalls"]), indent=2))
