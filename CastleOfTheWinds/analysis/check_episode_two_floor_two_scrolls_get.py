"""Capture C2 native two-scroll Get and knowledge-order cases."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
BASE = EVIDENCE / "episode-2-floor-pickup-oracle.json.gz"
AMULET = EVIDENCE / "episode-2-floor-potion-amulet-get-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-floor-two-scrolls-get-oracle.json.gz"
MIXED_OUTPUT = EVIDENCE / "episode-2-floor-two-mixed-get-oracle"
original = {path: path.read_bytes() for path in (BASE, AMULET) if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        oracle = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_floor_pickup.py"))
finally:
    for path, raw in original.items():
        path.write_bytes(raw)
    for path in (BASE, AMULET):
        if path not in original:
            path.unlink(missing_ok=True)

n = oracle["n"]
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]
allocator = n["hook"].__globals__
base_data = bytes(n["level_two_data"])
base_heap = n["level_two_heap"].copy()
base_allocations = {row["handle"]: bytes.fromhex(row["hex"]) for row in n["level_two_allocations"]}
base_next_handle, base_next_pointer = n["level_two_next_handle"], n["level_two_next_pointer"]
factory_code = segments[10]["original"][0x07C0:0x07C0 + 615]
factory_slice = dict(segmentIndex=10, offset=0x07C0, length=615,
                     sha256=hashlib.sha256(factory_code).hexdigest())

def restore(seed):
    cpu.mem_write(base, base_data)
    heap.clear(); heap.update(base_heap)
    for handle, raw in base_allocations.items():
        pointer, length = heap[handle]
        assert len(raw) == length
        cpu.mem_write(base + pointer, raw)
    allocator["next_handle"], allocator["next_pointer"] = base_next_handle, base_next_pointer
    cpu.mem_write(base + 0x4FCA, struct.pack("<I", seed))

def factory_call(subtype, kind=2):
    stack = 0xE000
    cpu.mem_write(base + stack, struct.pack("<HHHHHH", 0xFFF0, 0xD000, 0x40, subtype, kind, 0))
    for register, value in ((UC_X86_REG_CS, segments[10]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[10]["address"] + 0x07C0, base + 0xFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    handle = cpu.reg_read(UC_X86_REG_AX)
    pointer, length = heap[handle]
    record = bytes(cpu.mem_read(base + pointer, length))
    assert record[0] == kind and record[1] == subtype, (kind, subtype, record.hex())
    return dict(arguments=[0x40, subtype, kind, 0], handle=handle, record=record,
                randomAfter=struct.unpack("<I", cpu.mem_read(base + 0x4FCA, 4))[0])

def capture_pair(first_subtype, second_subtype, known, first_kind=2, second_kind=2, prefix="two-scroll-pair"):
    seed = 0x9E3779B9 * (1 + first_subtype * 39 + second_subtype) & 0xFFFFFFFF
    restore(seed)
    created = [factory_call(first_subtype, first_kind), factory_call(second_subtype, second_kind)]
    data = bytearray(cpu.mem_read(base, 0x10000))
    for subtype, kind, is_known in zip((first_subtype, second_subtype), (first_kind, second_kind), known):
        offset, mask = (0x3D7C if kind == 1 else 0x3D8C) + (subtype >> 3), 1 << (subtype & 7)
        data[offset] = (data[offset] | mask) if is_known else (data[offset] & ~mask)
    cpu.mem_write(base, bytes(data))
    allocations = {handle: bytes(cpu.mem_read(base + pointer, length))
                   for handle, (pointer, length) in heap.items()}
    n["level_two_data"] = bytes(data)
    n["level_two_heap"] = heap.copy()
    n["level_two_allocations"] = [dict(handle=handle, length=len(raw), hex=raw.hex())
                                   for handle, raw in sorted(allocations.items())]
    n["level_two_next_handle"], n["level_two_next_pointer"] = allocator["next_handle"], allocator["next_pointer"]

    map_index = data[0x0CF4 + (21 * 64 + 17) * 3]
    map_handle = struct.unpack_from("<H", data, 0x4A66 + map_index * 2)[0]
    map_object = allocations[map_handle]
    root_handle = struct.unpack_from("<H", map_object, 2)[0]
    root = bytearray(allocations[root_handle] + bytes(5))
    struct.pack_into("<HH", root, 36, 2, 2)
    struct.pack_into("<H", root, 43, created[0]["handle"])
    struct.pack_into("<H", root, 48, created[1]["handle"])
    allocations[root_handle] = bytes(root)
    pointer, _ = heap[root_handle]
    heap[root_handle] = (pointer, len(root))
    n["level_two_allocations"] = [dict(handle=handle, length=len(raw), hex=raw.hex())
                                   for handle, raw in sorted(allocations.items())]
    n["level_two_heap"] = heap.copy()

    named = [oracle["native_item_name"](call["record"], known_kind=kind if is_known else None)["text"]
             for call, kind, is_known in zip(created, (first_kind, second_kind), known)]
    details = dict(factoryInstructionSlice=factory_slice,
        factoryCalls=[dict(arguments=call["arguments"], handle=call["handle"],
                           recordSha256=hashlib.sha256(call["record"]).hexdigest(),
                           randomAfter=call["randomAfter"]) for call in created],
        floorContents=[dict(slot=i, kind=call["record"][0], subtype=call["record"][1], flags=call["record"][9],
                            recordSha256=hashlib.sha256(call["record"]).hexdigest())
                       for i, call in enumerate(created)])
    return oracle["capture"](prefix + "-" + "-".join(map(str, (first_subtype, second_subtype, *known))),
        17, 21, 41, None, None, named[::-1], setup=lambda _data, _records: details)

base_fixture_sha = hashlib.sha256(BASE.read_bytes()).hexdigest()
scroll_subtypes = [0, *range(2, 39)]
cases = [capture_pair(first, second, (known, known))
         for known in (True, False)
         for first in scroll_subtypes
         for second in scroll_subtypes]
cases.append(capture_pair(2, 38, (True, False)))
fixture = dict(sourceSha256=hashlib.sha256(n["source"]).hexdigest(), baseFixtureSha256=base_fixture_sha, cases=cases)
digest = hashlib.sha256()
for case in cases:
    digest.update(bytes.fromhex(case["resultSha256"]))
fixture["resultSha256"] = digest.hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(cases=len(cases), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    resultSha256=fixture["resultSha256"], baseFixtureSha256=base_fixture_sha), indent=2))

potion_scroll_cases = [capture_pair(first, second, known, first_kind=first_kind, second_kind=second_kind,
                                    prefix="two-mixed-pair")
                      for first_kind, first_subtypes, second_kind, second_subtypes in
                      ((1, range(43), 2, [0, *range(2, 39)]), (2, [0, *range(2, 39)], 1, range(43)))
                      for first in first_subtypes for second in second_subtypes
                      for known in ((True, True), (False, False), (True, False), (False, True))]
matrix_digest = hashlib.sha256()
for case in potion_scroll_cases:
    matrix_digest.update(bytes.fromhex(case["resultSha256"]))
for old in MIXED_OUTPUT.parent.glob(f"{MIXED_OUTPUT.name}-*.json.gz"):
    old.unlink()
for chunk_index, start in enumerate(range(0, len(potion_scroll_cases), 1000)):
    output = MIXED_OUTPUT.with_name(f"{MIXED_OUTPUT.name}-{chunk_index + 1:02d}.json.gz")
    chunk = dict(sourceSha256=hashlib.sha256(n["source"]).hexdigest(),
                 baseFixtureSha256=base_fixture_sha, cases=potion_scroll_cases[start:start + 1000])
    chunk_digest = hashlib.sha256()
    for case in chunk["cases"]:
        chunk_digest.update(bytes.fromhex(case["resultSha256"]))
    chunk["resultSha256"] = chunk_digest.hexdigest()
    output.write_bytes(gzip.compress(json.dumps(chunk, sort_keys=True, separators=(",", ":")).encode(), mtime=0))
    print(json.dumps(dict(mixedOutput=str(output), mixedCases=len(chunk["cases"]),
        mixedCompressedSha256=hashlib.sha256(output.read_bytes()).hexdigest(),
        mixedResultSha256=chunk["resultSha256"]), indent=2))
print(json.dumps(dict(totalMixedCases=len(potion_scroll_cases), resultSha256=matrix_digest.hexdigest(),
    nativeReturns=sorted({case["nativeReturn"] for case in potion_scroll_cases})), indent=2))
