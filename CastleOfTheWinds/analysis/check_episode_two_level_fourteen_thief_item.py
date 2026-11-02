"""Capture native item theft on the recorded level-fourteen Thief frontier."""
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
struct.pack_into("<I", data, 0x4fca, 0xc4ca)
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
menu_segment = globals_["segments"][26]
cpu.mem_write(menu_segment["address"] + 0x049E, b"\xcb")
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
globals_["next_handle"] = saved["nextHandle"]
globals_["next_pointer"] = saved["nextPointer"]
globals_["next_global_handle"][0] = saved["nextGlobalHandle"]
globals_["next_global_offset"][0] = saved["nextGlobalOffset"]
globals_["next_global_segment"][0] = saved["nextGlobalSegment"]
harness["reusable_local_blocks"].clear()
player_pointer, player_length = globals_["heap"][0x6000]
player = bytearray(cpu.mem_read(base + player_pointer, player_length))
if struct.unpack_from("<H", player, 63)[0] != 0 or struct.unpack_from("<H", player, 93)[0] != 0x6004:
    raise AssertionError("The controlled item slot transfer no longer matches its captured source.")
struct.pack_into("<H", player, 63, 0x6004)
struct.pack_into("<H", player, 93, 0)
cpu.mem_write(base + player_pointer, bytes(player))
source = dict(saved)
source["dataSegment"] = bytes(data).hex()
source["allocations"] = [dict(handle=allocation["handle"], length=globals_["heap"][allocation["handle"]][1],
                               hex=bytes(cpu.mem_read(base + globals_["heap"][allocation["handle"]][0],
                                                       globals_["heap"][allocation["handle"]][1])).hex())
                         for allocation in saved["allocations"]]
globals_["status_calls"].clear()
globals_["user_calls"].clear()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](5)
finally:
    trace = native["stop_transition_trace"]()
state = native["capture"]()
if not any(call[1] == "Something seems missing..." for call in state["statusCalls"]):
    raise AssertionError(f"Native did not take the item-theft branch: {state['statusCalls']}")
result = dict(nativeSourceSha256=native["native"]["SOURCE_HASH"],
              sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(), source=source,
              action=5, trace=trace, state=state, statusDelta=state["statusCalls"],
              presentationShims=[dict(segment="10d0", offset="049e", operation="RETF", reason="inventory menu refresh")],
              limits=["Recorded fifth-frontier action5 with the existing carried Amulet moved to player slot4 and a seed selected through the native RNG.",
                      "Other stolen item kinds, item containers, currency theft and escape handling remain separate cases."])
output = evidence / "episode-2-level-fourteen-thief-item-oracle.json.gz"
encoded = gzip.compress(json.dumps(result, separators=(",", ":")).encode(), compresslevel=9, mtime=0)
output.write_bytes(encoded)
print(json.dumps(dict(output=str(output), compressedSha256=hashlib.sha256(encoded).hexdigest(),
                      sourceDataSha256=hashlib.sha256(bytes(data[:0x6000])).hexdigest(),
                      randomCalls=trace["randomCalls"], statusDelta=state["statusCalls"]), indent=2))
