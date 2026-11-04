"""Capture native C2 floor Get for records created by the original fixed-item factory."""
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
BASE = EVIDENCE / "episode-2-floor-pickup-oracle.json.gz"
AMULET = EVIDENCE / "episode-2-floor-potion-amulet-get-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-fixed-item-get-oracle.json.gz"
preserve = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz", BASE.name, AMULET.name)]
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
SOURCE_HASH = hashlib.sha256(n["source"]).hexdigest()
assert SOURCE_HASH == "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
base_bytes = BASE.read_bytes()
base_fixture_hash = hashlib.sha256(base_bytes).hexdigest()
base_data = bytes(n["level_two_data"])
base_heap = n["level_two_heap"].copy()
base_records = {row["handle"]: bytes.fromhex(row["hex"]) for row in n["level_two_allocations"]}
base_next_handle, base_next_pointer = n["level_two_next_handle"], n["level_two_next_pointer"]
factory_code = segments[10]["original"][0x07C0:0x07C0 + 615]
factory_slice = dict(segmentIndex=10, offset=0x07C0, length=615,
                     sha256=hashlib.sha256(factory_code).hexdigest())


def create_item(kind, subtype):
    cpu.mem_write(base, base_data)
    heap.clear()
    heap.update(base_heap)
    for handle, raw in base_records.items():
        pointer, length = heap[handle]
        assert len(raw) == length
        cpu.mem_write(base + pointer, raw)
    allocator["next_handle"], allocator["next_pointer"] = base_next_handle, base_next_pointer
    seed = 0x9E3779B9 * (kind + 1) & 0xFFFFFFFF
    cpu.mem_write(base + 0x4FCA, struct.pack("<I", seed))
    stack = 0xE000
    arguments = (0x40, subtype, kind, 0)
    cpu.mem_write(base + stack, struct.pack("<HHHHHH", 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[10]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[10]["address"] + 0x07C0, base + 0xFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    handle = cpu.reg_read(UC_X86_REG_AX)
    pointer, length = heap[handle]
    item = bytes(cpu.mem_read(base + pointer, length))
    assert item[:2] == bytes((kind, subtype)) and len(item) >= 22
    state = dict(data=bytes(cpu.mem_read(base, 0x10000)), heap=heap.copy(),
                 records={key: bytes(cpu.mem_read(base + ptr, size)) for key, (ptr, size) in heap.items()},
                 nextHandle=allocator["next_handle"], nextPointer=allocator["next_pointer"])
    return state, dict(arguments=list(arguments), handle=handle, recordSha256=hashlib.sha256(item).hexdigest(),
                       randomBefore=seed, randomAfter=struct.unpack("<I", cpu.mem_read(base + 0x4FCA, 4))[0])


def install_state(state):
    n["level_two_data"] = state["data"]
    n["level_two_heap"] = state["heap"].copy()
    n["level_two_allocations"] = [dict(handle=handle, length=len(raw), hex=raw.hex())
                                   for handle, raw in sorted(state["records"].items())]
    n["level_two_next_handle"], n["level_two_next_pointer"] = state["nextHandle"], state["nextPointer"]


def floor_setup(factory):
    handle = factory["handle"]

    def setup(data, records):
        map_index = data[0x0CF4 + (21 * 64 + 17) * 3]
        map_handle = struct.unpack_from("<H", data, 0x4A66 + map_index * 2)[0]
        root_handle = struct.unpack_from("<H", records[map_handle], 2)[0]
        root = bytearray(records[root_handle])
        assert struct.unpack_from("<H", root, 36)[0] == 1
        struct.pack_into("<H", root, 43, handle)
        records[root_handle] = bytes(root)
        pointer, _ = heap[root_handle]
        heap[root_handle] = (pointer, len(root))
        cpu.mem_write(base + pointer, bytes(root))
        item = records[handle]
        details = dict(floorContents=[dict(kind=item[0], subtype=item[1], recordSha256=factory["recordSha256"])])
        if "arguments" in factory:
            details.update(factoryInstructionSlice=factory_slice, factoryArguments=factory["arguments"],
                           factoryHandle=handle, factoryRecordSha256=factory["recordSha256"])
        else:
            details["syntheticRecord"] = dict(handle=handle, recordSha256=factory["recordSha256"],
                                               reason="C2 has no recovered kind20 item factory.")
        return details

    return setup


cases = []
for kind, subtype, text in ((17, 0, "Food"), (19, 0, "A magical device"),
                            (19, 1, "A magical device")):
    state, factory = create_item(kind, subtype)
    install_state(state)
    trace = oracle["capture"](f"kind-{kind}-fixed-get-{subtype}", 17, 21, 41, kind, subtype, text,
                              setup=floor_setup(factory))
    cases.append(trace)

cpu.mem_write(base, base_data)
heap.clear()
heap.update(base_heap)
for handle, raw in base_records.items():
    pointer, length = heap[handle]
    assert len(raw) == length
    cpu.mem_write(base + pointer, raw)
allocator["next_handle"], allocator["next_pointer"] = base_next_handle, base_next_pointer
item_handle, item_pointer = base_next_handle, base_next_pointer
item = bytearray(22)
item[0], item[1] = 20, 0
heap[item_handle] = (item_pointer, len(item))
cpu.mem_write(base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(base + item_pointer, bytes(item))
allocator["next_handle"], allocator["next_pointer"] = item_handle + 2, item_pointer + 32
state = dict(data=bytes(cpu.mem_read(base, 0x10000)), heap=heap.copy(),
             records={key: bytes(cpu.mem_read(base + ptr, size)) for key, (ptr, size) in heap.items()},
             nextHandle=allocator["next_handle"], nextPointer=allocator["next_pointer"])
install_state(state)
synthetic = dict(handle=item_handle, recordSha256=hashlib.sha256(item).hexdigest())
trace = oracle["capture"]("kind-20-fixed-get-0", 17, 21, 41, 20, 0, "A scrap of parchment",
                          setup=floor_setup(synthetic))
cases.append(trace)

result = dict(sourceSha256=SOURCE_HASH, baseFixtureSha256=base_fixture_hash, cases=cases,
              resultSha256=hashlib.sha256(json.dumps(cases, sort_keys=True, separators=(",", ":")).encode()).hexdigest(),
              limitations=["Native mode64 factory records and 1020:0af6 Get are captured for subtype0 of kinds17 and19.",
                           "Kind20/subtype0 Get is a synthetic 22-byte record probe; the C2 item constructor remains unrecovered.",
                           "The existing captured floor list receives the authentic factory record; the factory is run from the captured level-two heap.",
                           "The kind20 probe does not establish any other record layout or creation path."])
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(baseFixtureSha256=base_fixture_hash, resultSha256=result["resultSha256"],
                      cases=[dict(name=case["name"], statusCalls=case["statusCalls"],
                                  beforeRecords=len(case["before"]["allocations"]),
                                  afterRecords=len(case["after"]["allocations"])) for case in cases]), indent=2))
