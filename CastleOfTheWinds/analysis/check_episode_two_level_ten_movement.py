"""Capture a native level-ten three-step movement tree and one fourth-step continuation."""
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
SOURCE = EVIDENCE / "episode-2-level-seven-transition-episode-2.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-ten-movement-oracle.json.gz"
GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path in GENERATED:
        if path in saved:
            path.write_bytes(saved[path])
        else:
            path.unlink(missing_ok=True)

transition = json.loads(gzip.decompress(SOURCE.read_bytes()))
state = transition["level10Descent"]["state"]
g, cpu, base = native, native["cpu"], native["DATA_BASE"]
source_data = bytes.fromhex(state["dataSegment"])
source_allocations = state["allocations"]

def restore(data, allocations, global_allocations, next_handle, next_pointer,
            next_global_handle, next_global_offset, next_global_segment):
    cpu.mem_write(base, data)
    g["heap"].clear()
    g["global_blocks"].clear()
    for allocation in allocations:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", data, handle)[0]
        g["heap"][handle] = pointer, len(raw)
        cpu.mem_write(base + pointer, raw)
    for allocation in global_allocations:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        g["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    g["next_handle"], g["next_pointer"] = next_handle, next_pointer
    g["next_global_handle"][0] = next_global_handle
    g["next_global_offset"][0] = next_global_offset
    g["next_global_segment"][0] = next_global_segment

def capture(action):
    g["user_calls"].clear()
    g["status_calls"].clear()
    g["invoke_transition_action"](action)
    result_data = bytes(cpu.mem_read(base, 0x10000))
    result_allocations = [dict(handle=handle, length=length,
                               hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                          for handle, (pointer, length) in sorted(g["heap"].items())]
    globals_after = [dict(handle=handle, **block,
        hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
        for handle, block in sorted(g["global_blocks"].items())]
    return dict(
        action=action,
        nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
        resultDataSegment=result_data.hex(),
        resultAllocations=result_allocations,
        resultGlobalAllocations=globals_after,
        nextHandle=g["next_handle"],
        nextPointer=g["next_pointer"],
        nextGlobalHandle=g["next_global_handle"][0],
        nextGlobalOffset=g["next_global_offset"][0],
        nextGlobalSegment=g["next_global_segment"][0],
        userCalls=g["user_calls"].copy(),
        statusCalls=g["status_calls"].copy(),
        resultSha256=hashlib.sha256(result_data[:0xD000] + b"".join(
            struct.pack("<HH", item["handle"], item["length"]) + bytes.fromhex(item["hex"])
            for item in result_allocations)).hexdigest())

traces = []
second_traces = []
for action in range(1, 9):
    restore(source_data, source_allocations, state["globalAllocations"], state["nextHandle"],
            state["nextPointer"], state["nextGlobalHandle"], state["nextGlobalOffset"], state["nextGlobalSegment"])
    trace = capture(action)
    traces.append(trace)
    result_state = dict(data=bytes.fromhex(trace["resultDataSegment"]), allocations=trace["resultAllocations"],
        globalAllocations=trace["resultGlobalAllocations"], nextHandle=trace["nextHandle"],
        nextPointer=trace["nextPointer"], nextGlobalHandle=trace["nextGlobalHandle"],
        nextGlobalOffset=trace["nextGlobalOffset"], nextGlobalSegment=trace["nextGlobalSegment"])
    for next_action in range(1, 9):
        restore(result_state["data"], result_state["allocations"], result_state["globalAllocations"],
            result_state["nextHandle"], result_state["nextPointer"], result_state["nextGlobalHandle"],
            result_state["nextGlobalOffset"], result_state["nextGlobalSegment"])
        second_traces.append(dict(firstAction=action, sourceDataSegment=result_state["data"].hex(),
            sourceAllocations=result_state["allocations"], sourceGlobalAllocations=result_state["globalAllocations"],
            sourceNextHandle=result_state["nextHandle"], sourceNextPointer=result_state["nextPointer"],
            sourceNextGlobalHandle=result_state["nextGlobalHandle"], sourceNextGlobalOffset=result_state["nextGlobalOffset"],
            sourceNextGlobalSegment=result_state["nextGlobalSegment"], **capture(next_action)))
third_traces = []
for second_trace in second_traces:
    result_state = dict(data=bytes.fromhex(second_trace["resultDataSegment"]),
        allocations=second_trace["resultAllocations"], globalAllocations=second_trace["resultGlobalAllocations"],
        nextHandle=second_trace["nextHandle"], nextPointer=second_trace["nextPointer"],
        nextGlobalHandle=second_trace["nextGlobalHandle"], nextGlobalOffset=second_trace["nextGlobalOffset"],
        nextGlobalSegment=second_trace["nextGlobalSegment"])
    for next_action in range(1, 9):
        restore(result_state["data"], result_state["allocations"], result_state["globalAllocations"],
            result_state["nextHandle"], result_state["nextPointer"], result_state["nextGlobalHandle"],
            result_state["nextGlobalOffset"], result_state["nextGlobalSegment"])
        third_traces.append(dict(firstAction=second_trace["firstAction"], secondAction=second_trace["action"],
            **capture(next_action)))
fourth_source = next(trace for trace in third_traces
    if trace["firstAction"] == 3 and trace["secondAction"] == 3 and trace["action"] == 3)
fourth_state = dict(data=bytes.fromhex(fourth_source["resultDataSegment"]),
    allocations=fourth_source["resultAllocations"], globalAllocations=fourth_source["resultGlobalAllocations"],
    nextHandle=fourth_source["nextHandle"], nextPointer=fourth_source["nextPointer"],
    nextGlobalHandle=fourth_source["nextGlobalHandle"], nextGlobalOffset=fourth_source["nextGlobalOffset"],
    nextGlobalSegment=fourth_source["nextGlobalSegment"])
restore(fourth_state["data"], fourth_state["allocations"], fourth_state["globalAllocations"],
    fourth_state["nextHandle"], fourth_state["nextPointer"], fourth_state["nextGlobalHandle"],
    fourth_state["nextGlobalOffset"], fourth_state["nextGlobalSegment"])
fourth_case = dict(firstAction=3, secondAction=3, thirdAction=3, **capture(3))
result = dict(
    sourceSha256=transition["sourceSha256"],
    levelTenConstructorResultSha256=state["sha256"],
    sourceDataSegment=source_data.hex(),
    sourceAllocations=source_allocations,
    sourceGlobalAllocations=state["globalAllocations"],
    sourceNextHandle=state["nextHandle"],
    sourceNextPointer=state["nextPointer"],
    traces=traces,
    secondTraces=second_traces,
    thirdTraces=third_traces,
    fourthCase=fourth_case,
    resultSha256=hashlib.sha256(b"".join(bytes.fromhex(trace["resultSha256"]) for trace in traces)).hexdigest(),
    secondResultSha256=hashlib.sha256(b"".join(bytes.fromhex(trace["resultSha256"]) for trace in second_traces)).hexdigest(),
    thirdResultSha256=hashlib.sha256(b"".join(bytes.fromhex(trace["resultSha256"]) for trace in third_traces)).hexdigest(),
    fourthResultSha256=fourth_case["resultSha256"],
    emulator="Unicorn UC_MODE_16; original CASTLE2 movement actions execute from the captured level-ten constructor output and each resulting state.",
    limitations=["Three movement actions for all direction triples and one fourth action from the exact 3/3/3 route; other seeds and unrelated floor turns are not established."])
OUTPUT.write_bytes(gzip.compress((json.dumps(result, separators=(",", ":")) + "\n").encode(), mtime=0))
print(json.dumps({"traces": [{"action": trace["action"],
                              "nativeReturn": trace["nativeReturn"],
                              "position": [bytes.fromhex(trace["resultDataSegment"])[0x4E23],
                                          bytes.fromhex(trace["resultDataSegment"])[0x4E22]],
                              "resultSha256": trace["resultSha256"]}
                             for trace in traces],
                  "resultSha256": result["resultSha256"], "secondResultSha256": result["secondResultSha256"],
                  "thirdResultSha256": result["thirdResultSha256"],
                  "fourthResultSha256": result["fourthResultSha256"],
                  "secondTraces": len(second_traces), "thirdTraces": len(third_traces),
                  "output": str(OUTPUT)}, indent=2))
