"""Capture all first movement actions from the native level-nine descent state."""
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
PARENT = EVIDENCE / "episode-2-level-seven-transition-episode-2.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-nine-followup-movement-oracle.json.gz"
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

runtime = native["invoke_transition_action"].__globals__
transition_bytes = PARENT.read_bytes()
transition = json.loads(gzip.decompress(transition_bytes))
source = transition["level9Descent"]["state"]
source_data = bytes.fromhex(source["dataSegment"])
cpu, base = runtime["cpu"], runtime["DATA_BASE"]


def restore_source():
    cpu.mem_write(base, source_data)
    runtime["heap"].clear()
    runtime["global_blocks"].clear()
    for allocation in source["allocations"]:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer = struct.unpack_from("<H", source_data, handle)[0]
        runtime["heap"][handle] = pointer, len(raw)
        cpu.mem_write(base + pointer, raw)
    for allocation in source["globalAllocations"]:
        block = {key: allocation[key] for key in ("offset", "length", "segment")}
        runtime["global_blocks"][allocation["handle"]] = block
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(allocation["hex"]))
    runtime["next_handle"], runtime["next_pointer"] = source["nextHandle"], source["nextPointer"]
    runtime["next_global_handle"][0] = source["nextGlobalHandle"]
    runtime["next_global_offset"][0] = source["nextGlobalOffset"]
    runtime["next_global_segment"][0] = source["nextGlobalSegment"]

    # Unicorn's original allocator cursor is inside the WNDPROC stack arena here.
    # Compact movable blocks for execution while preserving handles and bytes.
    pointer = 0x8000
    for handle, (old_pointer, length) in sorted(runtime["heap"].items()):
        if handle < 0x6060:
            continue
        raw = bytes(cpu.mem_read(base + old_pointer, length))
        pointer = (pointer + 15) & ~15
        cpu.mem_write(base + pointer, raw)
        cpu.mem_write(base + handle, struct.pack("<H", pointer))
        runtime["heap"][handle] = pointer, length
        pointer += length
    runtime["next_pointer"] = pointer


def capture(action):
    runtime["user_calls"].clear()
    runtime["status_calls"].clear()
    runtime["invoke_transition_action"](action)
    data = bytearray(cpu.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(runtime["heap"].items())]
    # Restore original movable-pointer values in the trace; pointer placement is
    # Unicorn setup, while the records and logical handles are native state.
    for allocation in allocations:
        handle = allocation["handle"]
        data[handle:handle + 2] = source_data[handle:handle + 2]
    global_allocations = [dict(handle=handle, **block,
                               hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
                          for handle, block in sorted(runtime["global_blocks"].items())]
    return dict(action=action, nativeReturn=cpu.reg_read(native["UC_X86_REG_AX"]),
                resultDataSegment=bytes(data).hex(), resultAllocations=allocations,
                resultGlobalAllocations=global_allocations,
                nextHandle=runtime["next_handle"],
                statusCalls=runtime["status_calls"].copy(), userCalls=runtime["user_calls"].copy(),
                resultSha256=hashlib.sha256(bytes(data[:0xD000]) + b"".join(
                    struct.pack("<HH", allocation["handle"], allocation["length"]) +
                    bytes.fromhex(allocation["hex"]) for allocation in allocations)).hexdigest())


traces = []
for action in range(1, 9):
    restore_source()
    capture_result = capture(action)
    traces.append(capture_result)

second_traces = []
for second_action in range(1, 9):
    restore_source()
    capture(4)
    trace = capture(second_action)
    trace["firstAction"] = 4
    second_traces.append(trace)

result = dict(sourceSha256=transition["sourceSha256"],
              parentFixtureSha256=hashlib.sha256(transition_bytes).hexdigest(),
              sourceDataSegment=source_data.hex(), sourceAllocations=source["allocations"],
              sourceGlobalAllocations=source["globalAllocations"], sourceNextHandle=source["nextHandle"],
              sourceNextPointer=source["nextPointer"], sourceNextGlobalHandle=source["nextGlobalHandle"],
              sourceNextGlobalOffset=source["nextGlobalOffset"], sourceNextGlobalSegment=source["nextGlobalSegment"],
              traces=traces, secondAction4Traces=second_traces,
              emulator="Unicorn UC_MODE_16; movable LocalAlloc records were compacted below the live stack arena with handle identities and bytes preserved.",
              limitations=["All eight first movement actions and all eight second actions after action four from this exact level-nine descent state; other continuations and level-nine states are not covered."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(resultSha256=result["resultSha256"],
                      compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      outcomes=[dict(action=t["action"], nativeReturn=t["nativeReturn"],
                                     position=[bytes.fromhex(t["resultDataSegment"])[0x4E23],
                                               bytes.fromhex(t["resultDataSegment"])[0x4E22]],
                                     allocations=len(t["resultAllocations"]), statusCalls=t["statusCalls"])
                                for t in traces]), indent=2))
