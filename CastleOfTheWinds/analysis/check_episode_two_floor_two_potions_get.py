"""Capture native C2 factory-created two-potion floor Get pairs without changing the base fixture."""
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
BASE = EVIDENCE / "episode-2-floor-pickup-oracle.json.gz"
AMULET = EVIDENCE / "episode-2-floor-potion-amulet-get-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-floor-two-potions-get-oracle.json.gz"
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
cpu, heap, segments = n["cpu"], n["heap"], n["segments"]
base = n["DATA_BASE"]
allocator = n["hook"].__globals__
base_data = bytes(n["level_two_data"])
base_heap = n["level_two_heap"].copy()
base_allocations = {row["handle"]: bytes.fromhex(row["hex"]) for row in n["level_two_allocations"]}
base_next_handle, base_next_pointer = n["level_two_next_handle"], n["level_two_next_pointer"]
base_records = {row["handle"]: bytes.fromhex(row["hex"]) for row in n["level_two_allocations"]}
factory_code = segments[10]["original"][0x07C0:0x07C0 + 615]
factory_slice = dict(segmentIndex=10, offset=0x07C0, length=615,
                     sha256=hashlib.sha256(factory_code).hexdigest())

def restore_base(seed):
    cpu.mem_write(base, base_data)
    heap.clear()
    heap.update(base_heap)
    for handle, raw in base_allocations.items():
        pointer, length = heap[handle]
        assert len(raw) == length
        cpu.mem_write(base + pointer, raw)
    allocator["next_handle"], allocator["next_pointer"] = base_next_handle, base_next_pointer
    cpu.mem_write(base + 0x4FCA, struct.pack("<I", seed))

def factory_call(subtype):
    stack = 0xE000
    arguments = (0x40, subtype, 1, 0)
    cpu.mem_write(base + stack, struct.pack("<HHHHHH", 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[10]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[10]["address"] + 0x07C0, base + 0xFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    handle = cpu.reg_read(UC_X86_REG_AX)
    pointer, length = heap[handle]
    return dict(arguments=arguments, handle=handle, pointer=pointer,
                record=bytes(cpu.mem_read(base + pointer, length)),
                randomAfter=struct.unpack("<I", cpu.mem_read(base + 0x4FCA, 4))[0])

def capture_factory_pair(first_subtype, second_subtype):
    seed = 0x9E3779B9 * (1 + first_subtype * 43 + second_subtype) & 0xFFFFFFFF
    restore_base(seed)
    random_before = seed
    created = [factory_call(first_subtype), factory_call(second_subtype)]
    data = bytearray(cpu.mem_read(base, 0x10000))
    for subtype in (first_subtype, second_subtype):
        offset = 0x3D7C + (subtype >> 3)
        data[offset] |= 1 << (subtype & 7)
    cpu.mem_write(base, bytes(data))
    records = {handle: bytes(cpu.mem_read(base + pointer, length))
               for handle, (pointer, length) in heap.items()}
    state = dict(data=bytes(data), heap=heap.copy(), records=records,
                 nextHandle=allocator["next_handle"], nextPointer=allocator["next_pointer"])
    return state, dict(factoryInstructionSlice=factory_slice, factoryRandomBefore=random_before,
                       factoryCalls=[dict(arguments=list(call["arguments"]), handle=call["handle"],
                                          recordSha256=hashlib.sha256(call["record"]).hexdigest(),
                                          randomAfter=call["randomAfter"]) for call in created])

def setup_factory_pile(first_handle, second_handle, factory_details):
    def setup(before_data, before_records):
        map_index = before_data[0x0CF4 + (21 * 64 + 17) * 3]
        map_handle = struct.unpack_from("<H", before_data, 0x4A66 + map_index * 2)[0]
        map_object = before_records[map_handle]
        root_handle = struct.unpack_from("<H", map_object, 2)[0]
        root = bytearray(before_records[root_handle] + bytes(5))
        struct.pack_into("<HH", root, 36, 2, 2)
        struct.pack_into("<H", root, 43, first_handle)
        struct.pack_into("<H", root, 48, second_handle)
        before_records[root_handle] = bytes(root)
        pointer, _ = heap[root_handle]
        heap[root_handle] = (pointer, len(root))
        cpu.mem_write(base + pointer, bytes(root))
        return dict(floorContents=[
            dict(slot=0, kind=before_records[first_handle][0], subtype=before_records[first_handle][1],
                 flags=before_records[first_handle][9], recordSha256=hashlib.sha256(before_records[first_handle]).hexdigest()),
            dict(slot=1, kind=before_records[second_handle][0], subtype=before_records[second_handle][1],
                 flags=before_records[second_handle][9], recordSha256=hashlib.sha256(before_records[second_handle]).hexdigest()),
        ], **factory_details)
    return setup

def install_native_state(state):
    n["level_two_data"] = state["data"]
    n["level_two_heap"] = state["heap"].copy()
    n["level_two_allocations"] = [dict(handle=handle, length=len(raw), hex=raw.hex())
                                   for handle, raw in sorted(state["records"].items())]
    n["level_two_next_handle"], n["level_two_next_pointer"] = state["nextHandle"], state["nextPointer"]

base_bytes = BASE.read_bytes()
base_fixture_sha = hashlib.sha256(base_bytes).hexdigest()
player_handle = struct.unpack_from("<H", base_data, 0x4EF0)[0]
amulet_handle = struct.unpack_from("<H", base_records[player_handle], 43 + 10 * 5)[0]
second = bytearray(base_records[amulet_handle]); second[:] = bytes(len(second))
second[0], second[1], second[9] = 1, 1, 1
trace_overrides = oracle["potion_overrides"](2, 1)
trace_overrides[amulet_handle] = bytes(second)
trace = oracle["capture"]("two-potion-pile", 17, 21, 41, None, None,
    ["Potion of Levitation", "Elixir of Heal Minor Wounds"], overrides=trace_overrides,
    setup=oracle["two_item_pile"])
pair_cases = []
for first_subtype in range(43):
    for second_subtype in range(43):
        state, details = capture_factory_pair(first_subtype, second_subtype)
        install_native_state(state)
        first_handle, second_handle = [call["handle"] for call in details["factoryCalls"]]
        first = state["records"][first_handle]
        second = state["records"][second_handle]
        first_name = oracle["native_item_name"](first, known_potion=True)["text"]
        second_name = oracle["native_item_name"](second, known_potion=True)["text"]
        pair_cases.append(oracle["capture"](
            f"two-potion-pair-{first_subtype}-{second_subtype}", 17, 21, 41, None, None,
            [second_name, first_name], setup=setup_factory_pile(first_handle, second_handle, details)))

for first_subtype, second_subtype in [(a, b) for a in range(43) for b in range(43)]:
    identified = (False, False)
    state, details = capture_factory_pair(first_subtype, second_subtype)
    state["data"] = bytearray(state["data"])
    for subtype, is_identified in zip((first_subtype, second_subtype), identified):
        offset = 0x3D7C + (subtype >> 3)
        mask = 1 << (subtype & 7)
        if is_identified:
            state["data"][offset] |= mask
        else:
            state["data"][offset] &= ~mask
        for call in details["factoryCalls"]:
            if call["arguments"][1] == subtype:
                item = bytearray(state["records"][call["handle"]])
                item[9] = (item[9] | 1) if is_identified else (item[9] & 0xFE)
                state["records"][call["handle"]] = bytes(item)
                call["recordSha256"] = hashlib.sha256(item).hexdigest()
    install_native_state(state)
    first_handle, second_handle = [call["handle"] for call in details["factoryCalls"]]
    names = [oracle["native_item_name"](state["records"][handle], known_potion=is_known)["text"]
             for handle, is_known in zip((first_handle, second_handle), identified)]
    pair_cases.append(oracle["capture"](
        f"two-potion-unknown-pair-{first_subtype}-{second_subtype}", 17, 21, 41, None, None,
        names[::-1], setup=setup_factory_pile(first_handle, second_handle, details)))

first_subtype, second_subtype = 2, 38
identified = (True, False)
state, details = capture_factory_pair(first_subtype, second_subtype)
state["data"] = bytearray(state["data"])
for subtype, is_identified in zip((first_subtype, second_subtype), identified):
    offset, mask = 0x3D7C + (subtype >> 3), 1 << (subtype & 7)
    state["data"][offset] = (state["data"][offset] | mask) if is_identified else (state["data"][offset] & ~mask)
    for call in details["factoryCalls"]:
        if call["arguments"][1] == subtype:
            item = bytearray(state["records"][call["handle"]])
            item[9] = (item[9] | 1) if is_identified else (item[9] & 0xFE)
            state["records"][call["handle"]] = bytes(item)
            call["recordSha256"] = hashlib.sha256(item).hexdigest()
install_native_state(state)
first_handle, second_handle = [call["handle"] for call in details["factoryCalls"]]
names = [oracle["native_item_name"](state["records"][handle], known_potion=is_known)["text"]
         for handle, is_known in zip((first_handle, second_handle), identified)]
pair_cases.append(oracle["capture"](
    "two-potion-mixed-knowledge-pair", 17, 21, 41, None, None, names[::-1],
    setup=setup_factory_pile(first_handle, second_handle, details)))

fixture = dict(sourceSha256=hashlib.sha256(n["source"]).hexdigest(), baseFixtureSha256=base_fixture_sha,
               trace=trace, cases=pair_cases)
digest = hashlib.sha256()
digest.update(bytes.fromhex(trace["resultSha256"]))
for case in pair_cases:
    digest.update(bytes.fromhex(case["resultSha256"]))
fixture["resultSha256"] = digest.hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(trace=trace["name"], cases=len(pair_cases),
    compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    resultSha256=fixture["resultSha256"], baseFixtureSha256=base_fixture_sha), indent=2))
