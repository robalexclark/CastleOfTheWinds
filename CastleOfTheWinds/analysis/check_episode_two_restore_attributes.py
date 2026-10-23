"""Capture the four exact C2 single-attribute restoration potion paths."""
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
OUTPUT = EVIDENCE / "episode-2-restore-attributes-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    base = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_item_use.py"))
n = base["n"]
cpu, heap = n["cpu"], n["heap"]
data_base = 0xD0000

def capture(subtype, attribute, factory_record, name, base_value, modifier4, modifier2):
    handle = base["create_level_two_potion"](subtype, factory_record)
    # Build a coherent attribute state through the native recalculation helper.
    base["call"](13, 0x1094, [0, 1, (base_value - 45) & 0xFFFF, attribute + 4], False)
    if modifier4:
        base["call"](13, 0x1094, [0, 4, modifier4 & 0xFFFF, attribute + 4], False)
    if modifier2:
        base["call"](13, 0x1094, [0, 2, modifier2 & 0xFFFF, attribute + 4], False)
    data = bytearray(cpu.mem_read(data_base, 0x10000))

    player = struct.unpack_from("<H", data, 0x4EF0)[0]
    player_pointer, player_length = heap[player]
    player_record = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
    bag = struct.unpack_from("<H", player_record, 43 + 13 * 5)[0]
    bag_pointer, bag_length = heap[bag]
    bag_record = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
    assert struct.unpack_from("<HH", bag_record, 36) == (0, 1)
    struct.pack_into("<HH", bag_record, 36, 1, 1)
    struct.pack_into("<H", bag_record, 43, handle)
    struct.pack_into("<H", player_record, 0x3F, bag)
    cpu.mem_write(data_base + bag_pointer, bytes(bag_record))
    cpu.mem_write(data_base + player_pointer, bytes(player_record))

    actor_list = struct.unpack_from("<H", data, 0x4FD2)[0]
    actor_list_record = bytes(cpu.mem_read(data_base + heap[actor_list][0], heap[actor_list][1]))
    for index in range(struct.unpack_from("<H", actor_list_record, 0)[0]):
        actor = struct.unpack_from("<H", actor_list_record, 4 + index * 2)[0]
        pointer, length = heap[actor]
        record = bytearray(cpu.mem_read(data_base + pointer, length))
        struct.pack_into("<H", record, 10, 0x0202)
        cpu.mem_write(data_base + pointer, bytes(record))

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
    assert native_return == 1, (name, native_return, n["status_calls"])
    assert before_data[0x4DF6 + attribute] == (modifier4 & 0xFF) and after_data[0x4DF6 + attribute] == 0
    assert before_data[0x4DFA + attribute] == (modifier2 & 0xFF) and after_data[0x4DFA + attribute] == 0
    assert after_data[0x4DF2 + attribute] == base_value
    trace = dict(
        name=name,
        setup=dict(level=2, factoryMode=64, factorySubtype=subtype, factoryKind=1,
                   attribute=attribute, base=base_value, modifier4=modifier4, modifier2=modifier2,
                   itemHandle=handle, useSlot=15, activeContainerOffset=0x3F,
                   factorySlice=base["instruction_slice"](10, 0x07C0, 615),
                   useSlice=base["instruction_slice"](10, 0x1538, 590),
                   effectSlice=base["instruction_slice"](13, 0x070A, 1984),
                   attributeSlice=base["instruction_slice"](13, 0x1094, 552),
                   derivedSlice=base["instruction_slice"](13, 0x14A6, 279)),
        before=dict(dataSegment=before_data.hex(), allocations=before_allocations),
        after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
        nativeReturn=native_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
    trace["resultSha256"] = hashlib.sha256(
        json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    return trace

traces = []
base_values = (20, 31, 32, 45, 56, 57, 60, 61, 64, 65, 72)
modifier_states = ((0, 0), (-5, 0), (0, -5), (-3, -2))
for attribute, (subtype, record, name) in enumerate((
    (23, "0117a00f00000000540211006e100000010000000000", "strength"),
    (24, "0118a00f00000000540211006f100000010000000000", "intelligence"),
    (25, "0119a00f000000005402110070100000010000000000", "constitution"),
    (26, "011aa00f000000005402110071100000010000000000", "dexterity"),
)):
    for base_value in base_values:
        for modifier4, modifier2 in modifier_states:
            traces.append(capture(subtype, attribute, record,
                                  f"restore-{name}-base-{base_value}-modifiers-{modifier4}-{modifier2}",
                                  base_value, modifier4, modifier2))
root = dict(sourceSha256=base["SOURCE_HASH"], traces=traces)
root["resultSha256"] = hashlib.sha256(
    json.dumps(root, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(root, output, separators=(",", ":"))
print(json.dumps(dict(output=str(OUTPUT), resultSha256=root["resultSha256"],
                      messages=[trace["statusCalls"] for trace in traces])))
