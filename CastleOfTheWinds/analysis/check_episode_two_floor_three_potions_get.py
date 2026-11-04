"""Capture a native C2 three-potion floor-list Get from a level-two source."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS,
                               UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP,
                               UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-floor-three-potions-get-oracle.json.gz"
BASE = EVIDENCE / "episode-2-floor-pickup-oracle.json.gz"
AMULET = EVIDENCE / "episode-2-floor-potion-amulet-get-oracle.json.gz"
REBUILT = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
preserve = [BASE, AMULET, *REBUILT]
saved = {path: path.read_bytes() for path in preserve if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        oracle = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_floor_pickup.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)
    for path in preserve:
        if path not in saved:
            path.unlink(missing_ok=True)

n = oracle["n"]
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]
allocator = n["hook"].__globals__
heap.clear(); heap.update(n["level_two_heap"])
records = {row["handle"]: bytes.fromhex(row["hex"]) for row in n["level_two_allocations"]}
cpu.mem_write(base, n["level_two_data"])
for handle, record in records.items():
    pointer, length = heap[handle]
    assert len(record) == length
    cpu.mem_write(base + pointer, record)
allocator["next_handle"] = n["level_two_next_handle"]
allocator["next_pointer"] = n["level_two_next_pointer"]

factory_calls = []
for subtype in (1, 2, 3):
    stack = 0xE000
    arguments = (0x40, subtype, 1, 0)
    cpu.mem_write(base + stack, struct.pack("<HHHHHH", 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[10]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[10]["address"] + 0x07C0, 0xDFFF0, count=2_000_000)
    assert cpu.reg_read(UC_X86_REG_IP) == 0xFFF0
    handle = cpu.reg_read(UC_X86_REG_AX)
    pointer, length = heap[handle]
    record = bytes(cpu.mem_read(base + pointer, length))
    records[handle] = record
    factory_calls.append(dict(arguments=list(arguments), handle=handle,
                              recordSha256=hashlib.sha256(record).hexdigest()))

data = bytearray(cpu.mem_read(base, 0x10000))
for subtype in (1, 2, 3):
    data[0x3D7C + (subtype >> 3)] |= 1 << (subtype & 7)
map_handle = struct.unpack_from("<H", data, 0x4A66 + 41 * 2)[0]
root_handle = struct.unpack_from("<H", records[map_handle], 2)[0]
item_handles = [call["handle"] for call in factory_calls]
root = bytearray(records[root_handle] + bytes(10))
struct.pack_into("<HHH", root, 36, 3, 3, item_handles[0])
for index, handle in enumerate(item_handles):
    struct.pack_into("<H", root, 43 + index * 5, handle)
records[root_handle] = bytes(root)
pointer, _ = heap[root_handle]
heap[root_handle] = (pointer, len(root))
cpu.mem_write(base, bytes(data))
for handle, record in records.items():
    pointer, _ = heap[handle]
    cpu.mem_write(base + pointer, record)
n["level_two_data"] = bytes(data)
n["level_two_heap"] = heap.copy()
n["level_two_allocations"] = [dict(handle=handle, length=len(record), hex=record.hex())
                               for handle, record in sorted(records.items())]
n["level_two_next_handle"], n["level_two_next_pointer"] = allocator["next_handle"], allocator["next_pointer"]

names = ["Potion of Levitation", "Elixir of Heal Minor Wounds", "Potion of Blindness"]
trace = oracle["capture"]("three-potion-pile", 17, 21, 41, None, None, names[::-1])
trace["setup"].update(floorContents=[dict(slot=index, kind=1, subtype=subtype, flags=records[item_handles[index]][9],
    recordSha256=factory_calls[index]["recordSha256"]) for index, subtype in enumerate((1, 2, 3))],
    factoryInstructionSlice=dict(segmentIndex=10, offset=0x07C0, length=615,
        sha256=hashlib.sha256(segments[10]["original"][0x07C0:0x07C0 + 615]).hexdigest()),
    factoryCalls=factory_calls)
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
fixture = dict(sourceSha256=hashlib.sha256(n["source"]).hexdigest(),
               baseFixtureSha256=hashlib.sha256(saved[BASE]).hexdigest(), trace=trace)
fixture["resultSha256"] = hashlib.sha256(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress((json.dumps(fixture, indent=2) + "\n").encode(), mtime=0))
print(json.dumps(dict(compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      resultSha256=fixture["resultSha256"], traceResultSha256=trace["resultSha256"],
                      messages=trace["statusCalls"]), indent=2))
