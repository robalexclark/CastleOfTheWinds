"""Capture native Get from complete generated C2 levels 3, 4 and 5."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP,
                               UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-generated-floor-pickup-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
FIXTURES = {
    3: "episode-2-generated-level-generator-oracle.json.gz",
    4: "episode-2-generated-level-generator-level4-oracle.json.gz",
    5: "episode-2-generated-level-generator-level5-oracle.json.gz",
}

with contextlib.redirect_stdout(io.StringIO()):
    native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
cpu, base, segments = native["cpu"], native["DATA_BASE"], native["segments"]
heap = native["heap"]
hooks = native["hook"].__globals__
assert hooks["heap"] is heap

def read_fixture(level):
    path = EVIDENCE / FIXTURES[level]
    with gzip.open(path, "rt", encoding="utf-8") as stream:
        fixture = json.load(stream)
    assert fixture["sourceSha256"] == SOURCE_HASH
    assert fixture["setup"]["level"] == level
    return path, fixture

def choose_floor_items(data, records, width, height):
    found = []
    for y in range(height):
        for x in range(width):
            cell = 0x0CF4 + (y * 64 + x) * 3
            index = data[cell]
            if index == 0:
                continue
            map_handle = struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]
            map_record = records.get(map_handle)
            if map_record is None or len(map_record) < 8:
                continue
            if (struct.unpack_from("<H", map_record, 0)[0] != 0 or (map_record[5] & 0xFC) != 0 or
                    (map_record[4] & 0x7F) != 0 or struct.unpack_from("<H", map_record, 6)[0] != 0):
                continue
            root = struct.unpack_from("<H", map_record, 2)[0]
            contents = records.get(root)
            if contents is None or len(contents) < 45 or struct.unpack_from("<H", contents, 36)[0] != 1:
                continue
            item_handle = struct.unpack_from("<H", contents, 43)[0]
            item = records.get(item_handle)
            if item is None or len(item) < 22 or struct.unpack_from("<H", item, 6)[0] != 0:
                continue
            if item[0] not in (1, 2, 3, 4, 5, 12, 13, 14, 15):
                continue
            if item[0] == 2 and item[1] == 1:
                continue
            found.append((y, x, index, item_handle, item))
    if not found:
        raise AssertionError(f"No captured single-item floor objects suitable for level {struct.unpack_from('<H', data, 0x96)[0]}.")
    return found

traces = []
for level, fixture_name in FIXTURES.items():
    fixture_path, fixture = read_fixture(level)
    data = bytearray.fromhex(fixture["dataSegment"])
    records = {allocation["handle"]: bytes.fromhex(allocation["hex"])
               for allocation in fixture["allocations"]}
    width, height = data[0x038A], data[0x0388]
    floor_items = choose_floor_items(data, records, width, height)
    bag = struct.unpack_from("<H", records[struct.unpack_from("<H", data, 0x4EF0)[0]], 43 + 13 * 5)[0]
    bag_record = records[bag]
    assert struct.unpack_from("<HH", bag_record, 36) == (0, 1)

    heap.clear()
    for allocation in fixture["allocations"]:
        handle = allocation["handle"]
        pointer = struct.unpack_from("<H", data, handle)[0]
        raw = records[handle]
        assert len(raw) == allocation["length"] and pointer != 0
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, raw)
    cpu.mem_write(base, bytes(data))
    hooks["next_handle"] = fixture["allocator"]["nextHandle"]
    hooks["next_pointer"] = fixture["allocator"]["nextPointer"]

    for y, x, index, item_handle, item in floor_items:
        case_data = bytearray(data)
        case_data[0x4E22], case_data[0x4E23] = y, x
        heap.clear()
        for allocation in fixture["allocations"]:
            handle = allocation["handle"]
            pointer = struct.unpack_from("<H", data, handle)[0]
            raw = bytes.fromhex(allocation["hex"])
            assert len(raw) == allocation["length"] and pointer != 0
            heap[handle] = (pointer, len(raw))
            cpu.mem_write(base + pointer, raw)
        hooks["next_handle"] = fixture["allocator"]["nextHandle"]
        hooks["next_pointer"] = fixture["allocator"]["nextPointer"]
        cpu.mem_write(base, bytes(case_data))
        hooks["status_calls"].clear()
        hooks["user_calls"].clear()
        stack = 0xE000
        cpu.mem_write(base + stack, struct.pack("<HH", 0xFFF0, 0xD000))
        for register, value in ((UC_X86_REG_CS, segments[4]["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_SP, stack)):
            cpu.reg_write(register, value)
        cpu.emu_start(segments[4]["address"] + 0x0AF6, 0xDFFF0, count=2_000_000)
        assert cpu.reg_read(UC_X86_REG_IP) == 0xFFF0

        after_data = bytes(cpu.mem_read(base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
        result = dict(name=f"level-{level}-object-{index}", level=level, constructorFixture=fixture_name,
                      constructorResultSha256=fixture["resultSha256"], y=y, x=x, objectIndex=index,
                      itemHandle=item_handle, itemKind=item[0], itemSubtype=item[1],
                      before=dict(dataSegment=bytes(case_data).hex(), allocations=[
                          dict(handle=allocation["handle"], length=allocation["length"], hex=allocation["hex"])
                          for allocation in fixture["allocations"]]),
                      after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
                      nativeReturn=cpu.reg_read(UC_X86_REG_AX), statusCalls=hooks["status_calls"].copy(),
                      userCalls=hooks["user_calls"].copy(),
                      instructionSlice=dict(segmentIndex=4, offset=0x0AF6, length=820,
                        sha256=hashlib.sha256(segments[4]["original"][0x0AF6:0x0AF6 + 820]).hexdigest()))
        result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
        traces.append(result)

fixture = dict(sourceSha256=SOURCE_HASH, traces=traces,
               emulator="Unicorn executes native CASTLE2 1020:0af6 over complete captured native generated-level states.",
               limitations=["Each player is positioned directly on a native generated-floor item; the walk/combat route to that cell is not part of this fixture.",
                            "The three input constructors use their captured native seeds and do not prove arbitrary-seed pickup coverage.",
                            "Only single-item floor lists with recovered item names and empty one-slot bags are included."])
fixture["resultSha256"] = hashlib.sha256(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8", newline="\n") as stream:
    json.dump(fixture, stream, separators=(",", ":"))
print(json.dumps(dict(output=str(OUTPUT), digest=fixture["resultSha256"],
                      traces=[(trace["name"], trace["y"], trace["x"], trace["itemKind"],
                               trace["itemSubtype"], trace["statusCalls"]) for trace in traces]), indent=2))
