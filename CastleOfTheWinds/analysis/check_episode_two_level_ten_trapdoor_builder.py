"""Capture native C2 level-ten constructor entry from the level-nine trapdoor route."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_BX,
                               UC_X86_REG_CX, UC_X86_REG_DI, UC_X86_REG_DX,
                               UC_X86_REG_SI, UC_X86_REG_SP)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
PARENT = EVIDENCE / "episode-2-level-seven-transition-episode-2.json.gz"
FOLLOWUP = EVIDENCE / "episode-2-level-nine-followup-movement-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level-ten-trapdoor-builder-entry-oracle.json.gz"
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
parent_bytes, followup_bytes = PARENT.read_bytes(), FOLLOWUP.read_bytes()
parent = json.loads(gzip.decompress(parent_bytes))
followup = json.loads(gzip.decompress(followup_bytes))
source = parent["level9Descent"]["state"]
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
    # Relocate movable blocks below Unicorn's live WNDPROC stack arena.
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

entry = []
builder_output = []
phases = {}
code_base = runtime["segments"][7]["address"]
registers = {"ax": UC_X86_REG_AX, "bx": UC_X86_REG_BX, "cx": UC_X86_REG_CX,
             "dx": UC_X86_REG_DX, "si": UC_X86_REG_SI, "di": UC_X86_REG_DI,
             "bp": UC_X86_REG_BP, "sp": UC_X86_REG_SP}

def snapshot(uc, instruction, address):
    data = bytearray(uc.mem_read(base, 0x10000))
    allocations = []
    for handle, (pointer, length) in sorted(runtime["heap"].items()):
        allocations.append(dict(handle=handle, length=length,
                                hex=bytes(uc.mem_read(base + pointer, length)).hex()))
        # Raw LocalAlloc placement is emulator-specific; retain original handle values.
        struct.pack_into("<H", data, handle, struct.unpack_from("<H", source_data, handle)[0])
    return dict(instruction=instruction,
                registers={name: uc.reg_read(reg) for name, reg in registers.items()},
                dataSegment=data.hex(), allocations=allocations,
                nextHandle=runtime["next_handle"], nextGlobalHandle=runtime["next_global_handle"][0],
                rng=struct.unpack_from("<I", data, 0x4fca)[0],
                seed=struct.unpack_from("<I", data, 0x4f70)[0])

def capture_entry(uc, address, size, user_data):
    if address == code_base + 0x0c6c:
        entry.append(snapshot(uc, "1038:0c6c", address))
    elif address == code_base + 0x0ca9:
        entry.append(snapshot(uc, "1038:0ca9", address))
    elif address == code_base + 0x1da4:
        phases["containerInput"] = snapshot(uc, "1038:1da4", address)
    elif address == code_base + 0x1edc:
        phases["floorItemInput"] = snapshot(uc, "1038:1edc", address)
    elif address == code_base + 0x1f24:
        phases["trapInput"] = snapshot(uc, "1038:1f24", address)
    elif address == code_base + 0x1048:
        builder_output.append(snapshot(uc, "1038:1048", address))

restore_source()
hook = cpu.hook_add(UC_HOOK_CODE, capture_entry)
runtime["invoke_transition_action"](4)
runtime["invoke_transition_action"](2)
cpu.hook_del(hook)
if [item["instruction"] for item in entry] != ["1038:0c6c", "1038:0ca9"] or len(builder_output) != 1 or \
        set(phases) != {"containerInput", "floorItemInput", "trapInput"}:
    raise RuntimeError(f"Unexpected constructor boundaries: entries={[x['instruction'] for x in entry]}, phases={list(phases)}, returns={len(builder_output)}")

expected = followup["secondAction4Traces"][1]
actual_data = bytearray(cpu.mem_read(base, 0x10000))
actual_allocations = []
for handle, (pointer, length) in sorted(runtime["heap"].items()):
    actual_allocations.append((handle, length, bytes(cpu.mem_read(base + pointer, length))))
    struct.pack_into("<H", actual_data, handle, struct.unpack_from("<H", source_data, handle)[0])
actual_result = hashlib.sha256(bytes(actual_data[:0xD000]) + b"".join(
    struct.pack("<HH", handle, length) + raw for handle, length, raw in actual_allocations)).hexdigest()
if actual_result != expected["resultSha256"]:
    raise RuntimeError("Native trapdoor replay no longer matches the pinned level-nine followup fixture")

result = dict(sourceSha256=parent["sourceSha256"], parentFixtureSha256=hashlib.sha256(parent_bytes).hexdigest(),
              followupFixtureSha256=hashlib.sha256(followup_bytes).hexdigest(),
              builderInput=entry[0], builderSeededState=entry[1], **phases, builderOutput=builder_output[0],
              resultSha256=actual_result,
              instructionSlices={name: dict(segmentOffset=offset,
                  bytes=runtime["segments"][7]["original"][offset:offset + length].hex(),
                  sha256=hashlib.sha256(runtime["segments"][7]["original"][offset:offset + length]).hexdigest())
                  for name, offset, length in (
                      ("1038_0c7b_seed_store", 0x0c7b, 0x2e),
                      ("1038_1da4_container_population", 0x1da4, 0x137),
                      ("1038_1edc_floor_item_population", 0x1edc, 0x47),
                      ("1038_1f24_trap_population", 0x1f24, 0xee))},
              limitations=["One native level-nine action4/action2 trapdoor continuation and its exact level-ten builder entry.",
                            "The fixture does not establish other seeds or source states."])
result["fixtureSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(fixtureSha256=result["fixtureSha256"],
                      compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      seed=f"0x{entry[1]['seed']:08x}", rng=f"0x{entry[1]['rng']:08x}",
                      nextHandle=f"0x{entry[0]['nextHandle']:04x}", allocations=len(entry[0]["allocations"]),
                      generatedAllocations=len(builder_output[0]["allocations"]),
                      resultSha256=actual_result), indent=2))
