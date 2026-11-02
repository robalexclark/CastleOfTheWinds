"""Capture the first native movement actions from the level-nine trapdoor arrival on level ten."""
import gzip
import hashlib
import json
import copy
import runpy
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
BUILDER = EVIDENCE / "episode-2-level-ten-trapdoor-builder-entry-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-ten-trapdoor-movement-oracle.json.gz"
EXPECTED_BUILDER_SHA256 = "e02d13de4949f552b51a489a029d2d5ca427fe7b38d766e54dfb26d775426132"

builder_bytes = BUILDER.read_bytes()
if hashlib.sha256(builder_bytes).hexdigest() != EXPECTED_BUILDER_SHA256:
    raise RuntimeError("The pinned native trapdoor constructor oracle changed")
native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_ten_trapdoor_builder.py"))
g, cpu, base = native["runtime"], native["cpu"], native["base"]

def capture_state():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(),
        allocations=[dict(handle=handle, length=length,
            hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(g["heap"].items())],
        globalAllocations=[dict(handle=handle, **block,
            hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
            for handle, block in sorted(g["global_blocks"].items())],
        nextHandle=g["next_handle"], nextPointer=g["next_pointer"],
        nextGlobalHandle=g["next_global_handle"][0], nextGlobalOffset=g["next_global_offset"][0],
        nextGlobalSegment=g["next_global_segment"][0])

def save_machine():
    regions = [(begin, bytes(cpu.mem_read(begin, end - begin + 1)))
               for begin, end, _permissions in cpu.mem_regions()]
    state = dict(heap=g["heap"].copy(), globalBlocks=copy.deepcopy(g["global_blocks"]),
        nextHandle=g["next_handle"], nextPointer=g["next_pointer"],
        nextGlobalHandle=g["next_global_handle"][0], nextGlobalOffset=g["next_global_offset"][0],
        nextGlobalSegment=g["next_global_segment"][0], userCalls=g["user_calls"].copy(),
        statusCalls=g["status_calls"].copy())
    return cpu.context_save(), regions, state

def restore_machine(snapshot):
    context, regions, state = snapshot
    for begin, memory in regions:
        cpu.mem_write(begin, memory)
    cpu.context_restore(context)
    g["heap"].clear(); g["heap"].update(state["heap"])
    g["global_blocks"].clear(); g["global_blocks"].update(state["globalBlocks"])
    g["next_handle"], g["next_pointer"] = state["nextHandle"], state["nextPointer"]
    g["next_global_handle"][0] = state["nextGlobalHandle"]
    g["next_global_offset"][0] = state["nextGlobalOffset"]
    g["next_global_segment"][0] = state["nextGlobalSegment"]
    g["user_calls"][:] = state["userCalls"]
    g["status_calls"][:] = state["statusCalls"]

def capture(action):
    g["user_calls"].clear()
    g["status_calls"].clear()
    g["invoke_transition_action"](action)
    state = capture_state()
    result_data = bytes.fromhex(state["dataSegment"])
    digest = hashlib.sha256(result_data[:0xD000] + b"".join(
        struct.pack("<HH", record["handle"], record["length"]) + bytes.fromhex(record["hex"])
        for record in state["allocations"])).hexdigest()
    return dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
        resultDataSegment=state["dataSegment"], resultAllocations=state["allocations"],
        resultGlobalAllocations=state["globalAllocations"], nextHandle=state["nextHandle"],
        nextPointer=state["nextPointer"], nextGlobalHandle=state["nextGlobalHandle"],
        nextGlobalOffset=state["nextGlobalOffset"], nextGlobalSegment=state["nextGlobalSegment"],
        userCalls=g["user_calls"].copy(), statusCalls=g["status_calls"].copy(), resultSha256=digest)

arrival = capture_state()
if int.from_bytes(bytes.fromhex(arrival["dataSegment"])[0x0096:0x0098], "little") != 10:
    raise RuntimeError("The captured source did not arrive on level ten")
traces = []
arrival_machine = save_machine()
for action in range(1, 9):
    restore_machine(arrival_machine)
    g["user_calls"].clear()
    g["status_calls"].clear()
    traces.append(capture(action))

result = dict(sourceSha256=native["parent"]["sourceSha256"],
    builderFixtureSha256=EXPECTED_BUILDER_SHA256, arrivalState=arrival, traces=traces,
    resultSha256=hashlib.sha256(b"".join(bytes.fromhex(trace["resultSha256"]) for trace in traces)).hexdigest(),
    emulator="Unicorn UC_MODE_16; native level-nine action4/action2 trapdoor route followed by one captured level-ten movement action.",
    limitations=["Eight first movement actions from this exact trapdoor-generated level-ten arrival only.",
                 "Other level-nine source states, clock-derived seeds and later level-ten actions are not covered."])
result["fixtureSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(fixtureSha256=result["fixtureSha256"],
    compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(), arrivalRecords=len(arrival["allocations"]),
    firstActions=[dict(action=trace["action"], resultSha256=trace["resultSha256"],
        nativeReturn=trace["nativeReturn"]) for trace in traces], resultSha256=result["resultSha256"]), indent=2))
