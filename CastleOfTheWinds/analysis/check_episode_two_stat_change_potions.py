"""Capture C2 stat-loss and stat-gain potion use through native 1050:1538."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-stat-change-potions-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    base = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_item_use.py"))
n = base["n"]
cpu, heap = n["cpu"], n["heap"]
data_base = 0xD0000

def capture(subtype, attribute, base_value, current_health=None):
    handle = base["create_level_two_potion"](subtype, None)
    base["call"](13, 0x1094, [0, 1, (base_value - 45) & 0xFFFF, attribute + 4], False)
    data = bytes(cpu.mem_read(data_base, 0x10000))

    player = struct.unpack_from("<H", data, 0x4EF0)[0]
    player_pointer, player_length = heap[player]
    player_record = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
    bag = struct.unpack_from("<H", player_record, 43 + 13 * 5)[0]
    bag_pointer, bag_length = heap[bag]
    bag_record = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
    assert struct.unpack_from("<HH", bag_record, 36) == (0, 1)
    struct.pack_into("<HH", bag_record, 36, 1, 1)
    struct.pack_into("<H", bag_record, 43, handle)
    cpu.mem_write(data_base + bag_pointer, bytes(bag_record))
    struct.pack_into("<H", player_record, 0x3F, bag)
    cpu.mem_write(data_base + player_pointer, bytes(player_record))

    actor_list = struct.unpack_from("<H", data, 0x4FD2)[0]
    actor_list_record = bytes(cpu.mem_read(data_base + heap[actor_list][0], heap[actor_list][1]))
    for index in range(struct.unpack_from("<H", actor_list_record, 0)[0]):
        actor = struct.unpack_from("<H", actor_list_record, 4 + index * 2)[0]
        pointer, length = heap[actor]
        record = bytearray(cpu.mem_read(data_base + pointer, length))
        struct.pack_into("<H", record, 10, 0x0202)
        cpu.mem_write(data_base + pointer, bytes(record))

    if current_health is not None:
        cpu.mem_write(data_base + 0x4E02, struct.pack("<h", current_health))

    before_data = bytes(cpu.mem_read(data_base, 0x10000))
    before_allocations = [dict(handle=key, length=length,
                               hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                          for key, (pointer, length) in sorted(heap.items())]
    n["status_calls"].clear()
    n["user_calls"].clear()
    native_return = base["call"](10, 0x1538, [15])
    after_data = bytes(cpu.mem_read(data_base, 0x10000))
    after_allocations = [dict(handle=key, length=length,
                              hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                         for key, (pointer, length) in sorted(heap.items())]
    assert native_return == (0 if current_health is not None else 1), (subtype, base_value, native_return, n["status_calls"])
    assert before_data[0x4DEE + attribute] == base_value
    assert after_data[0x4DEE + attribute] == (base_value + (4 if subtype >= 38 else 0))
    trace = dict(
        name=f"stat-change-subtype-{subtype}-base-{base_value}" +
             (f"-health-{current_health}" if current_health is not None else ""),
        setup=dict(level=2, factoryMode=64, factorySubtype=subtype, factoryKind=1,
                   attribute=attribute, base=base_value, itemHandle=handle, useSlot=15,
                   currentHealth=current_health, deathCase=current_health is not None,
                   factorySlice=base["instruction_slice"](10, 0x07C0, 615),
                   useSlice=base["instruction_slice"](10, 0x1538, 590),
                   effectSlice=base["instruction_slice"](13, 0x070A, 1984),
                   attributeSlice=base["instruction_slice"](13, 0x1094, 552),
                   derivedSlice=base["instruction_slice"](13, 0x14A6, 279),
                   strengthCapacitySlice=base["instruction_slice"](13, 0x1664, 124),
                   loadSlice=base["instruction_slice"](10, 0x1CFC, 143)),
        before=dict(dataSegment=before_data.hex(), allocations=before_allocations),
        after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
        nativeReturn=native_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
    trace["resultSha256"] = hashlib.sha256(
        json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    return trace

traces = []
for subtype in range(34, 42):
    attribute = (subtype - 34) % 4
    for base_value in (20, 31, 32, 45, 56, 57, 60, 61, 64, 65, 72):
        traces.append(capture(subtype, attribute, base_value))
traces.append(capture(36, 2, 20, current_health=1))
root = dict(sourceSha256=base["SOURCE_HASH"], traces=traces)
root["resultSha256"] = hashlib.sha256(
    json.dumps(root, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(root, output, separators=(",", ":"))
print(json.dumps(dict(output=str(OUTPUT), resultSha256=root["resultSha256"],
                      traces=len(traces), messages=[trace["statusCalls"] for trace in traces])))
