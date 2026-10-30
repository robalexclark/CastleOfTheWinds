"""Capture the first due creature pass after each captured level-eleven first move."""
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
SOURCE = Path(os.environ.get("CASTLE_L11_SOURCE", EVIDENCE / "episode-2-level-eleven-movement-oracle.json.gz"))
OUTPUT = Path(os.environ.get("CASTLE_L11_OUTPUT", EVIDENCE / "episode-2-level-eleven-due-turns-oracle.json.gz"))

source_bytes = SOURCE.read_bytes()
source = json.loads(gzip.decompress(source_bytes))
old_output = os.environ.get("CASTLE_L6_OUTPUT")
try:
    with tempfile.TemporaryDirectory(prefix="cotw-level11-due-turns-") as temporary:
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

def load_state(state):
    data = bytes.fromhex(state["dataSegment"])
    cpu.mem_write(base, data)
    runtime["heap"].clear()
    runtime["global_blocks"].clear()
    for allocation in state["allocations"]:
        handle = allocation["handle"]
        record = bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        runtime["heap"][handle] = pointer, len(record)
        cpu.mem_write(base + pointer, record)
    for allocation in state["globalAllocations"]:
        handle = allocation["handle"]
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        runtime["global_blocks"][handle] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    runtime["next_handle"] = state["nextHandle"]
    runtime["next_pointer"] = state["nextPointer"]
    runtime["next_global_handle"][0] = state["nextGlobalHandle"]
    runtime["next_global_offset"][0] = state["nextGlobalOffset"]
    runtime["next_global_segment"][0] = state["nextGlobalSegment"]
    calls["user_calls"].clear()
    calls["status_calls"].clear()

traces = []
for previous_move in source["traces"]:
    load_state(previous_move["state"])
    native["start_transition_trace"]()
    try:
        native["invoke_player_action"](1)
    finally:
        creature_trace = native["stop_transition_trace"]()
    traces.append(dict(firstAction=previous_move.get("firstAction", previous_move["action"]),
                       previousAction=previous_move["action"], action=1,
                       nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                       state=native["capture"](), creatureTrace=creature_trace,
                       userCalls=calls["user_calls"].copy(), statusCalls=calls["status_calls"].copy()))

result = dict(sourceSha256=source["sourceSha256"],
              sourceFixtureSha256=hashlib.sha256(source_bytes).hexdigest(),
              traces=traces,
              instructionSlices={"playerAction": dict(segmentIndex=5, offset=0, length=0x3e0,
                  sha256=hashlib.sha256(native["segments"][5]["original"][:0x3e0]).hexdigest())},
              emulator="Original CASTLE2 action1 from each of the eight captured level-eleven first-move states. Each trace starts from an independent full native snapshot; creature dispatcher, branch and RNG calls are captured without forcing RNG values.",
              limitations=["These are eight selected second-action branches from one landing and seed; other second actions and later turns are not covered."])
payload = json.dumps(result, separators=(",", ":")).encode()
OUTPUT.write_bytes(gzip.compress(payload, compresslevel=9, mtime=0))
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      branches=[dict(firstAction=t["firstAction"], previousAction=t["previousAction"], action=t["action"],
                          position=[bytes.fromhex(t["state"]["dataSegment"])[0x4e23],
                                    bytes.fromhex(t["state"]["dataSegment"])[0x4e22]],
                          handlers=t["creatureTrace"]["handlerCalls"],
                          randomCalls=len(t["creatureTrace"]["randomCalls"])) for t in traces])))
