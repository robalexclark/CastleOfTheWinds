"""Capture native C2 random-item constructors used by generated containers."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-random-item-factories-oracle.json.gz"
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

cpu, heap, segments = native["cpu"], native["heap"], native["segments"]
base = 0xD0000
allocator = native["hook"].__globals__
base_data = bytes(cpu.mem_read(base, 0x10000))
base_heap = heap.copy()
base_records = {handle: bytes(cpu.mem_read(base + pointer, length))
                for handle, (pointer, length) in base_heap.items()}
next_handle, next_pointer = allocator["next_handle"], allocator["next_pointer"]

def instruction_slice(segment, offset, length):
    raw = segments[segment]["original"][offset:offset + length]
    assert len(raw) == length
    return dict(segmentIndex=segment, offset=offset, length=length,
                sha256=hashlib.sha256(raw).hexdigest())

def call_factory(arguments):
    stack = 0xE000
    cpu.mem_write(base + stack, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    selector = segments[10]["address"] >> 4
    for register, value in ((UC_X86_REG_CS, selector), (UC_X86_REG_DS, 0xD000),
                            (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xE800),
                            (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[10]["address"] + 0x07C0, base + 0xFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

cases = []
def capture(mode, subtype, kind, level, seed):
    cpu.mem_write(base, base_data)
    heap.clear()
    heap.update(base_heap)
    for handle, raw in base_records.items():
        pointer = base_heap[handle][0]
        cpu.mem_write(base + pointer, raw)
    allocator["next_handle"], allocator["next_pointer"] = next_handle, next_pointer
    cpu.mem_write(base + 0x4FCA, struct.pack("<I", seed))
    arguments = [mode, subtype, kind, level]
    handle = call_factory(arguments)
    assert handle in heap, (mode, subtype, level, handle)
    pointer, length = heap[handle]
    record = bytes(cpu.mem_read(base + pointer, length))
    allocations = []
    for new_handle, (new_pointer, new_length) in heap.items():
        if new_handle not in base_heap:
            allocations.append(dict(handle=new_handle,
                                    record=bytes(cpu.mem_read(base + new_pointer, new_length)).hex()))
    allocations.sort(key=lambda allocation: allocation["handle"])
    cases.append(dict(mode=arguments[0], subtype=subtype, kind=arguments[2], level=arguments[3],
                      randomBefore=seed, randomAfter=struct.unpack("<I", cpu.mem_read(base + 0x4FCA, 4))[0],
                      handle=handle, nextHandleAfter=allocator["next_handle"], record=record.hex(),
                      allocations=allocations))

for subtype in range(9):
    capture(0x40, subtype, 9, 8, (0x9E3779B9 * (subtype + 1)) & 0xffffffff)
for level in (3, 4, 5):
    capture(0x20, 0, 9, level, (0x7F4A7C15 * level) & 0xffffffff)
for level in (3, 4, 5):
    capture(0x20, 0, 12, level, (0x94D049BB * level) & 0xffffffff)
for subtype in range(6):
    capture(0x40, subtype, 15, 8, (0xD1B54A32 * (subtype + 1)) & 0xffffffff)
for level in (3, 4, 5):
    capture(0x20, 0, 15, level, (0x369DEA0F * level) & 0xffffffff)

kind_seventeen_cases = []
for subtype in (0, 1, 0xFF):
    capture(0x40, subtype, 17, 8, (0x9E3779B9 * (subtype + 1)) & 0xffffffff)
    trace = cases.pop()
    trace["nextHandleBefore"] = next_handle
    kind_seventeen_cases.append(trace)

kind_nineteen_cases = []
for subtype in (0, 1, 0xFF):
    capture(0x40, subtype, 19, 8, (0xD1B54A32 * (subtype + 1)) & 0xffffffff)
    trace = cases.pop()
    trace["nextHandleBefore"] = next_handle
    kind_nineteen_cases.append(trace)

def capture_kind_sixteen_nested(mode, subtype, level, seed):
    capture(mode, subtype, 16, level, seed)
    trace = cases.pop()
    trace["nextHandleBefore"] = next_handle
    trace["dataSegment"] = bytes(cpu.mem_read(base, 0x10000)).hex()
    return trace

def kind_sixteen_child_categories(trace):
    records = {allocation["handle"]: bytes.fromhex(allocation["record"])
               for allocation in trace["allocations"]}
    parent = records[trace["handle"]]
    categories = []
    for offset in (43, 48, 53):
        if offset + 2 > len(parent):
            continue
        handle = struct.unpack_from("<H", parent, offset)[0]
        if handle:
            categories.append(records[handle][0])
    return categories

# Exercise all recovered simple child constructors through 1058:0a58 and 1050:07c0.
kind_sixteen_nested_cases = [capture_kind_sixteen_nested(0x60, 11, 3, 0x8B84AAB2)]
found_child_categories = {category for category in kind_sixteen_child_categories(kind_sixteen_nested_cases[0])}
seed_index = 1
while not set(range(1, 15)).issubset(found_child_categories) and seed_index <= 10000:
    trace = capture_kind_sixteen_nested(0x60, 10, 8, (0x9E3779B9 * seed_index) & 0xffffffff)
    categories = kind_sixteen_child_categories(trace)
    if categories and all(1 <= category <= 14 for category in categories):
        new_categories = set(categories) - found_child_categories
        if new_categories:
            kind_sixteen_nested_cases.append(trace)
            found_child_categories.update(new_categories)
    seed_index += 1
if not set(range(1, 15)).issubset(found_child_categories):
    raise RuntimeError(f"Native seed search did not reach all recovered nested categories: {sorted(found_child_categories)}")
purse_case = capture_kind_sixteen_nested(0x60, 13, 8, 0x12345678)
kind_sixteen_nested_cases.append(purse_case)
found_heap_categories = set()
while not {15, 16}.issubset(found_heap_categories) and seed_index <= 20000:
    trace = capture_kind_sixteen_nested(0x60, 10, 8, (0x9E3779B9 * seed_index) & 0xffffffff)
    categories = kind_sixteen_child_categories(trace)
    if categories and all(1 <= category <= 16 for category in categories):
        new_categories = set(categories) & {15, 16} - found_heap_categories
        if new_categories:
            kind_sixteen_nested_cases.append(trace)
            found_heap_categories.update(new_categories)
    seed_index += 1
if not {15, 16}.issubset(found_heap_categories):
    raise RuntimeError(f"Native seed search did not reach heap-backed/currency categories: {sorted(found_heap_categories)}")
found_nested_modes = set()
nested_mode_seed = 1
while not {15, 16}.issubset(found_nested_modes) and nested_mode_seed <= 10000:
    trace = capture_kind_sixteen_nested(0x20, 11, 3, (0xD1B54A32 * nested_mode_seed) & 0xffffffff)
    categories = kind_sixteen_child_categories(trace)
    if categories and all(1 <= category <= 16 for category in categories):
        new_categories = set(categories) & {15, 16} - found_nested_modes
        if new_categories:
            kind_sixteen_nested_cases.append(trace)
            found_nested_modes.update(new_categories)
    nested_mode_seed += 1
if not {15, 16}.issubset(found_nested_modes):
    raise RuntimeError(f"Native mode-0x20 seeds did not reach nested categories15/16: {sorted(found_nested_modes)}")

result = dict(sourceSha256=hashlib.sha256(native["source"]).hexdigest(),
              cases=cases,
              kindSeventeenCases=kind_seventeen_cases,
              kindNineteenCases=kind_nineteen_cases,
              nativeFactoryTables={
                  "kindTwelveSelection": bytes(segments[11]["data"][0x171:0x179]).hex(),
                  "kindTwelveRows": bytes(segments[11]["data"][0xa27:0xa39]).hex(),
                  "kindFifteenSelection": bytes(segments[11]["data"][0x194:0x19a]).hex(),
                  "kindFifteenRows": bytes(segments[11]["data"][0x635:0x689]).hex(),
              },
              instructionSlices={
                  "randomItemDispatcher": instruction_slice(10, 0x07C0, 615),
                  "kindNineConstructor": instruction_slice(11, 0x10E4, 422),
                  "kindTwelveConstructor": instruction_slice(11, 0x0900, 294),
                  "kindFifteenConstructor": instruction_slice(11, 0x0470, 450),
                  "kindSeventeenConstructor": instruction_slice(11, 0x0e92, 0x45),
                  "kindNineteenConstructor": instruction_slice(11, 0x12d4, 0x7b),
                  "levelSelector": instruction_slice(11, 0x29F8, 118),
              },
              emulator="Unicorn executes CASTLE2 1050:07c0, 1058:10e4/0900, the native subtype selector, property append helper and RNG; only the existing player-world LocalAlloc/UI imports are shimmed.",
              limitations=["Kind9 mode64 covers explicit subtypes0..8 at level8; mode32 captures subtype selection at depths3,4,5. Kind12 mode32 captures subtype selection at depths3,4,5. Kind15 mode64 covers explicit subtypes0..5 at level8; mode32 captures subtype selection and nested-item behavior at depths3,4,5. Other mode flags and depths remain unverified."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, indent=2)
    output.write("\n")
kind_sixteen_result = dict(sourceSha256=result["sourceSha256"], cases=kind_sixteen_nested_cases,
                           purseCase=purse_case,
                           instructionSlices={
                               "kindSixteen": instruction_slice(11, 0x0A58, 539),
                               "randomItemDispatcher": instruction_slice(10, 0x07C0, 615),
                           })
kind_sixteen_result["resultSha256"] = hashlib.sha256(json.dumps(
    kind_sixteen_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
kind_sixteen_output = EVIDENCE / "episode-2-kind16-random-children-oracle.json.gz"
with gzip.open(kind_sixteen_output, "wt", encoding="utf-8") as output:
    json.dump(kind_sixteen_result, output, indent=2)
    output.write("\n")
print(json.dumps({"cases": len(cases), "resultSha256": result["resultSha256"], "output": str(OUTPUT),
                  "kindSixteenNested": str(kind_sixteen_output),
                  "kindSixteenNestedCases": len(kind_sixteen_nested_cases),
                  "kindSixteenChildCategories": sorted(found_child_categories),
                  "kindSixteenHeapCategories": sorted(found_heap_categories),
                  "kindSixteenNestedModes": sorted(found_nested_modes),
                  "kindSixteenResultSha256": kind_sixteen_result["resultSha256"]}, indent=2))
