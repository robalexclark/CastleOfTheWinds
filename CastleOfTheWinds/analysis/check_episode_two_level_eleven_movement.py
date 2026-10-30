"""Capture eight native first moves from the exact level-eleven stair landing."""
import contextlib
import gzip
import hashlib
import io
import json
import os
import runpy
import struct
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
TRANSITION = EVIDENCE / "episode-2-level-eleven-transition-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-eleven-movement-oracle.json.gz"

transition_bytes = TRANSITION.read_bytes()
transition = json.loads(gzip.decompress(transition_bytes))
old_output = os.environ.get("CASTLE_L6_OUTPUT")
try:
    with tempfile.TemporaryDirectory(prefix="cotw-level11-movement-") as temporary:
        os.environ["CASTLE_L6_OUTPUT"] = str(Path(temporary) / "unused-level-six-fixture.json.gz")
        with contextlib.redirect_stdout(io.StringIO()):
            harness = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_six_transition.py"))
finally:
    if old_output is None:
        os.environ.pop("CASTLE_L6_OUTPUT", None)
    else:
        os.environ["CASTLE_L6_OUTPUT"] = old_output

native = harness["native"]
runtime = native["globals_"]
calls = native["native"]
cpu, base = native["cpu"], native["base"]
source = transition["state"]
source_data = bytes.fromhex(source["dataSegment"])

def load_source():
    cpu.mem_write(base, source_data)
    runtime["heap"].clear()
    runtime["global_blocks"].clear()
    for allocation in source["allocations"]:
        handle = allocation["handle"]
        record = bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", source_data, handle)[0]
        runtime["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    for allocation in source["globalAllocations"]:
        handle = allocation["handle"]
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        runtime["global_blocks"][handle] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    runtime["next_handle"] = source["nextHandle"]
    runtime["next_pointer"] = source["nextPointer"]
    runtime["next_global_handle"][0] = source["nextGlobalHandle"]
    runtime["next_global_offset"][0] = source["nextGlobalOffset"]
    runtime["next_global_segment"][0] = source["nextGlobalSegment"]
    calls["user_calls"].clear()
    calls["status_calls"].clear()

traces = []
for action in range(1, 9):
    load_source()
    native["invoke_player_action"](action)
    traces.append(dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                       state=native["capture"](), userCalls=calls["user_calls"].copy(),
                       statusCalls=calls["status_calls"].copy()))

expected_positions = [(59, 31), (60, 31), (60, 32), (60, 33), (59, 33), (58, 33), (58, 32), (58, 31)]
assert [trace["action"] for trace in traces] == list(range(1, 9))
assert [trace["nativeReturn"] for trace in traces] == [1] * 8
for trace, position in zip(traces, expected_positions):
    state_data = bytes.fromhex(trace["state"]["dataSegment"])
    assert struct.unpack_from("<H", state_data, 0x0096)[0] == 11
    assert (state_data[0x4e23], state_data[0x4e22]) == position

result = dict(sourceSha256=transition["sourceSha256"],
              transitionFixtureSha256=hashlib.sha256(transition_bytes).hexdigest(),
              source=source, traces=traces,
              instructionSlices={"playerAction": dict(segmentIndex=5, offset=0, length=0x3e0,
                  sha256=hashlib.sha256(native["segments"][5]["original"][:0x3e0]).hexdigest())},
              emulator="Original CASTLE2 player actions 1 through 8 from the exact level-eleven stair output; each action starts from an independent native data, heap and global-allocation snapshot. No RNG values are forced.",
              limitations=["These are first moves from one captured landing and seed; later movement and due creature turns are not covered."])
payload = json.dumps(result, separators=(",", ":")).encode()
OUTPUT.write_bytes(gzip.compress(payload, compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      actions=len(traces), positions=[(bytes.fromhex(t["state"]["dataSegment"])[0x4e23],
                                                       bytes.fromhex(t["state"]["dataSegment"])[0x4e22])
                                                      for t in traces])))
