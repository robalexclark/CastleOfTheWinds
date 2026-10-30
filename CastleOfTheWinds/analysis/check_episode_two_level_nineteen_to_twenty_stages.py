"""Capture native constructor and population stage boundaries for the recorded level19-to-20 stair."""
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
ROUTE = ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_nineteen_down_stair_route.py"
with contextlib.redirect_stdout(io.StringIO()):
    route = runpy.run_path(str(ROUTE))
native = route["native"]
harness = route["harness"]
cpu, base, globals_ = native["cpu"], native["base"], native["globals_"]
segments = native["segments"]
stages = {}

def snapshot(name):
    data = bytes(cpu.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(globals_["heap"].items())]
    stages[name] = dict(dataSegment=data.hex(), allocations=allocations,
                        nextHandle=globals_["next_handle"], nextPointer=globals_["next_pointer"],
                        random=struct.unpack_from("<I", data, 0x4FCA)[0],
                        sha256=hashlib.sha256(data[:0x6000]).hexdigest())

def hook(name):
    def capture(_uc, _address, _size, _user): snapshot(name)
    return capture

offsets = {"constructor_input": 0x0C6C, "special_room": 0x21C4,
           "container_input": 0x1DA4, "container_output": 0x1033,
           "floor_items_input": 0x1036, "traps_input": 0x1F24,
           "trap_output": 0x103A, "constructor_output": 0x0A10}
handles = [cpu.hook_add(UC_HOOK_CODE, hook(name), begin=segments[7]["address"] + offset,
                        end=segments[7]["address"] + offset)
           for name, offset in offsets.items()]
source = native["capture"]()
native["start_transition_trace"]()
try:
    native["invoke_player_action"](10)
finally:
    trace = native["stop_transition_trace"]()
    for handle in handles:
        cpu.hook_del(handle)
result = native["capture"]()
if struct.unpack_from("<H", bytes.fromhex(result["dataSegment"]), 0x0096)[0] != 20:
    raise AssertionError("Native level-nineteen down stair did not reach level20.")
output = EVIDENCE / "episode-2-level-nineteen-to-twenty-stages-oracle.json.gz"
fixture = dict(action=10, source=source, stages=stages, result=result, trace=trace,
               reusedRouteFixtureSha256=hashlib.sha256((EVIDENCE / "episode-2-level-nineteen-down-stair-route-oracle.json.gz").read_bytes()).hexdigest(),
               limits=["One captured level-nineteen down-stair source and seed only.",
                       "Stage snapshots identify native constructor and population boundaries; they do not establish managed parity."])
output.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(output), compressedSha256=hashlib.sha256(output.read_bytes()).hexdigest(),
                      stages={name: {"random": hex(stage["random"]), "nextHandle": hex(stage["nextHandle"]),
                                     "allocations": len(stage["allocations"]), "dataSha256": stage["sha256"]}
                              for name, stage in stages.items()},
                      destinationLevel=struct.unpack_from("<H", bytes.fromhex(result["dataSegment"]), 0x0096)[0]), indent=2))
