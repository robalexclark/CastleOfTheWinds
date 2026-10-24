"""Capture native C2 item use, including the pending Scroll of Teleport target path."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-item-use-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz", "episode-2-floor-pickup-oracle.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        pickup_fixture = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_floor_pickup.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)
n = pickup_fixture["n"]

source = n["source"]
assert hashlib.sha256(source).hexdigest() == SOURCE_HASH
cpu, heap, segments, data_base = n["cpu"], n["heap"], n["segments"], 0xD0000
allocator = n["hook"].__globals__
data = bytes(n["level_two_data"])
heap.clear()
cpu.mem_write(data_base, data)
original_allocations = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                        for allocation in n["level_two_allocations"]}
for allocation in n["level_two_allocations"]:
    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer, length = n["level_two_heap"][handle]
    assert len(raw) == length
    heap[handle] = (pointer, length)
    cpu.mem_write(data_base + pointer, raw)
allocator["next_handle"], allocator["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]

def call(segment_index, offset, arguments, return_value=True):
    sp = 0xE000
    cpu.mem_write(data_base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment_index]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX) if return_value else None

cpu.mem_write(data_base + 0x4EB2, struct.pack("<I", 1))
generated = call(10, 0x07C0, [0, 0, 0, 2])
assert bytes(cpu.mem_read(data_base + heap[generated][0], heap[generated][1])).hex() == (
    "0104e80300000000540232005d907800ffff000000005d10000001000000000000000000000000000000")
if generated in original_allocations:
    # The allocator shim can reuse a handle retained by the saved level; keep the native item bytes but give it a free handle.
    item = bytes(cpu.mem_read(data_base + heap[generated][0], heap[generated][1]))
    old_pointer, old_length = n["level_two_heap"][generated]
    new_handle = max(heap) + 2
    new_pointer = max(pointer + ((length + 15) & ~15) for pointer, length in heap.values())
    heap[generated] = (old_pointer, old_length)
    cpu.mem_write(data_base + old_pointer, original_allocations[generated])
    heap[new_handle] = (new_pointer, len(item))
    cpu.mem_write(data_base + new_handle, struct.pack("<H", new_pointer))
    cpu.mem_write(data_base + new_pointer, item)
    generated = new_handle
    allocator["next_handle"], allocator["next_pointer"] = new_handle + 2, new_pointer + ((len(item) + 15) & ~15)

player = struct.unpack("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
player_pointer, player_length = heap[player]
player_record = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
bag = struct.unpack_from("<H", player_record, 43 + 13 * 5)[0]
bag_pointer, bag_length = heap[bag]
bag_record = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
count, capacity = struct.unpack_from("<HH", bag_record, 36)
assert count == 0 and capacity == 1
struct.pack_into("<HH", bag_record, 36, 1, capacity)
struct.pack_into("<H", bag_record, 43, generated)
cpu.mem_write(data_base + bag_pointer, bytes(bag_record))
struct.pack_into("<H", player_record, 0x3F, bag)
cpu.mem_write(data_base + player_pointer, bytes(player_record))

before_data = bytes(cpu.mem_read(data_base, 0x10000))
before_allocations = [dict(handle=handle, length=length,
                           hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                      for handle, (pointer, length) in sorted(heap.items())]
before_heap = heap.copy()
next_after_factory = (n["next_handle"], n["next_pointer"])
n["status_calls"].clear()
n["user_calls"].clear()
native_return = call(10, 0x1538, [15])
after_data = bytes(cpu.mem_read(data_base, 0x10000))
after_allocations = [dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())]
before_by_handle = {allocation["handle"]: bytes.fromhex(allocation["hex"]) for allocation in before_allocations}
after_by_handle = {allocation["handle"]: bytes.fromhex(allocation["hex"]) for allocation in after_allocations}
assert native_return in (0, 1), (native_return, n["status_calls"])
assert n["status_calls"] == [[1, "You sense monsters"]]
assert any(call["name"] == "INVALIDATERECT" for call in n["user_calls"])
assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 100
assert after_data[0x4FCA:0x4FCE] == before_data[0x4FCA:0x4FCE]
assert after_data[0x3D7C] & 0x10 and after_data[0x4A48] == 1
assert struct.unpack_from("<HHH", after_data, 0x4F1E) == (30, 93, 0xFFFF)
assert generated not in after_by_handle
assert struct.unpack_from("<H", after_by_handle[bag], 36)[0] == 0
actor_list = struct.unpack_from("<H", before_data, 0x4FD2)[0]
actor_list_record = before_by_handle[actor_list]
actor_count = struct.unpack_from("<H", actor_list_record, 0)[0]
assert actor_count == 3
for index in range(actor_count):
    actor = struct.unpack_from("<H", actor_list_record, 4 + index * 2)[0]
    before_actor, after_actor = before_by_handle[actor], after_by_handle[actor]
    assert before_actor[10] == 0x0E and before_actor[:14] + before_actor[18:] == after_actor[:14] + after_actor[18:]
    assert struct.unpack_from("<I", before_actor, 14)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0]
    assert struct.unpack_from("<I", after_actor, 14)[0] == struct.unpack_from("<I", after_data, 0x3D0A)[0]

def instruction_slice(segment_index, offset, length):
    raw = segments[segment_index]["original"][offset:offset + length]
    assert len(raw) == length
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(raw).hexdigest())

trace = dict(
    name="generated-detect-monsters-potion",
    setup=dict(level=2, seed=1, factorySelector=0, factoryLevel=2, itemHandle=generated,
               useSlot=15, activeContainerOffset=0x3F,
               factorySlice=instruction_slice(10, 0x07C0, 615),
               useSlice=instruction_slice(10, 0x1538, 590),
               effectSlice=instruction_slice(13, 0x070A, 1984),
               queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=before_data.hex(), allocations=before_allocations),
    after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
    nativeReturn=native_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Exercise the default C2 dispatcher branch where bit9 suppresses wake checks and flags direct clock sync.
no_wake_data = bytearray(before_data)
no_wake_allocations = {allocation["handle"]: bytearray.fromhex(allocation["hex"])
                       for allocation in before_allocations}
actor_list = struct.unpack_from("<H", no_wake_data, 0x4FD2)[0]
actor_list_record = no_wake_allocations[actor_list]
actor_count = struct.unpack_from("<H", actor_list_record, 0)[0]
assert actor_count == 3
for index in range(actor_count):
    actor = struct.unpack_from("<H", actor_list_record, 4 + index * 2)[0]
    struct.pack_into("<H", no_wake_allocations[actor], 10, 0x0202)
cpu.mem_write(data_base, bytes(no_wake_data))
heap.clear()
heap.update(before_heap)
for allocation in before_allocations:
    handle = allocation["handle"]
    cpu.mem_write(data_base + heap[handle][0], bytes(no_wake_allocations[handle]))
n["next_handle"], n["next_pointer"] = next_after_factory
n["status_calls"].clear()
n["user_calls"].clear()
no_wake_return = call(10, 0x1538, [15])
no_wake_after_data = bytes(cpu.mem_read(data_base, 0x10000))
no_wake_after_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
no_wake_after_by_handle = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                           for allocation in no_wake_after_allocations}
assert no_wake_return in (0, 1) and n["status_calls"] == [[1, "You sense monsters"]]
assert struct.unpack_from("<I", no_wake_after_data, 0x3D0A)[0] == struct.unpack_from("<I", no_wake_data, 0x3D0A)[0] + 100
assert no_wake_after_data[0x4FCA:0x4FCE] == no_wake_data[0x4FCA:0x4FCE]
assert struct.unpack_from("<HHH", no_wake_after_data, 0x4F1E) == (30, 93, 0xFFFF)
assert generated not in no_wake_after_by_handle
for index in range(actor_count):
    actor = struct.unpack_from("<H", actor_list_record, 4 + index * 2)[0]
    before_actor, after_actor = bytes(no_wake_allocations[actor]), no_wake_after_by_handle[actor]
    assert struct.unpack_from("<H", before_actor, 10)[0] == 0x0202
    assert before_actor[:14] + before_actor[18:] == after_actor[:14] + after_actor[18:]
    assert struct.unpack_from("<I", after_actor, 14)[0] == struct.unpack_from("<I", no_wake_after_data, 0x3D0A)[0]

no_wake_trace = dict(
    name="generated-detect-monsters-potion-with-no-wake-actors",
    setup=dict(level=2, seed=1, factorySelector=0, factoryLevel=2, itemHandle=generated,
               useSlot=15, activeContainerOffset=0x3F, actorFlags=0x0202,
               useSlice=instruction_slice(10, 0x1538, 590)),
    before=dict(dataSegment=bytes(no_wake_data).hex(), allocations=[
        dict(handle=allocation["handle"], length=allocation["length"],
             hex=bytes(no_wake_allocations[allocation["handle"]]).hex())
        for allocation in before_allocations]),
    after=dict(dataSegment=no_wake_after_data.hex(), allocations=no_wake_after_allocations),
    nativeReturn=no_wake_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
no_wake_trace["resultSha256"] = hashlib.sha256(json.dumps(no_wake_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Exercise a captured uncharged potion record whose native effect byte disables use.
potion_get = next(item for item in pickup_fixture["traces"] if item["name"] == "potion-get")
no_effect_data = bytearray.fromhex(potion_get["after"]["dataSegment"])
heap.clear()
for allocation in potion_get["after"]["allocations"]:
    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer, length = n["level_two_heap"][handle]
    assert len(raw) == length
    heap[handle] = (pointer, length)
    cpu.mem_write(data_base + pointer, raw)
cpu.mem_write(data_base, bytes(no_effect_data))
player = struct.unpack_from("<H", no_effect_data, 0x4EF0)[0]
player_pointer, player_length = heap[player]
player_record = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
bag = struct.unpack_from("<H", player_record, 43 + 13 * 5)[0]
struct.pack_into("<H", player_record, 0x3F, bag)
cpu.mem_write(data_base + player_pointer, bytes(player_record))
bag_record = bytes(cpu.mem_read(data_base + heap[bag][0], heap[bag][1]))
item_handle = struct.unpack_from("<H", bag_record, 43)[0]
actor_list = struct.unpack_from("<H", no_effect_data, 0x4FD2)[0]
actor_list_record = bytes(cpu.mem_read(data_base + heap[actor_list][0], heap[actor_list][1]))
actor_count = struct.unpack_from("<H", actor_list_record, 0)[0]
assert actor_count == 3
for index in range(actor_count):
    actor = struct.unpack_from("<H", actor_list_record, 4 + index * 2)[0]
    pointer, length = heap[actor]
    actor_record = bytearray(cpu.mem_read(data_base + pointer, length))
    struct.pack_into("<H", actor_record, 10, 0x0202)
    cpu.mem_write(data_base + pointer, bytes(actor_record))
no_effect_before_data = bytes(cpu.mem_read(data_base, 0x10000))
no_effect_before_allocations = [dict(handle=handle, length=length,
                                     hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
no_effect_return = call(10, 0x1538, [15])
no_effect_after_data = bytes(cpu.mem_read(data_base, 0x10000))
no_effect_after_allocations = [dict(handle=handle, length=length,
                                    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                               for handle, (pointer, length) in sorted(heap.items())]
assert no_effect_return == 0 and n["status_calls"] == [[1, "Nothing happens..."]]
assert struct.unpack_from("<I", no_effect_after_data, 0x3D0A)[0] == struct.unpack_from("<I", no_effect_before_data, 0x3D0A)[0] + 100
assert no_effect_after_data[0x4FCA:0x4FCE] == no_effect_before_data[0x4FCA:0x4FCE]
no_effect_trace = dict(
    name="heal-minor-potion-no-effect",
    setup=dict(level=2, source="potion-get", itemHandle=item_handle,
               useSlot=15, activeContainerOffset=0x3F, actorFlags=0x0202,
               useSlice=instruction_slice(10, 0x1538, 590),
               queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=no_effect_before_data.hex(), allocations=no_effect_before_allocations),
    after=dict(dataSegment=no_effect_after_data.hex(), allocations=no_effect_after_allocations),
    nativeReturn=no_effect_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
no_effect_trace["resultSha256"] = hashlib.sha256(json.dumps(no_effect_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Create the exact Distillation of Water record with C2's mode64 item factory, then use it from the active bag.
water_data = bytes(n["level_two_data"])
heap.clear()
cpu.mem_write(data_base, water_data)
for allocation in n["level_two_allocations"]:
    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer, length = n["level_two_heap"][handle]
    heap[handle] = (pointer, length)
    cpu.mem_write(data_base + pointer, raw)
n["next_handle"] = max(heap) + 2
n["next_pointer"] = max(pointer + ((length + 15) & ~15) for pointer, length in heap.values())
cpu.mem_write(data_base + 0x4EB2, struct.pack("<I", 1))
water_handle = call(10, 0x07C0, [64, 0, 1, 0])
water_item = bytes(cpu.mem_read(data_base + heap[water_handle][0], heap[water_handle][1]))
assert water_item.hex() == "01000000000000005000100000000000000000000000"
if water_handle in original_allocations:
    old_pointer, old_length = n["level_two_heap"][water_handle]
    new_handle = max(heap) + 2
    new_pointer = max(pointer + ((length + 15) & ~15) for pointer, length in heap.values())
    heap[water_handle] = (old_pointer, old_length)
    cpu.mem_write(data_base + old_pointer, original_allocations[water_handle])
    heap[new_handle] = (new_pointer, len(water_item))
    cpu.mem_write(data_base + new_handle, struct.pack("<H", new_pointer))
    cpu.mem_write(data_base + new_pointer, water_item)
    water_handle = new_handle
    n["next_handle"], n["next_pointer"] = new_handle + 2, new_pointer + ((len(water_item) + 15) & ~15)

water_player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
water_player_pointer, water_player_length = heap[water_player]
water_player_record = bytearray(cpu.mem_read(data_base + water_player_pointer, water_player_length))
water_bag = struct.unpack_from("<H", water_player_record, 43 + 13 * 5)[0]
water_bag_pointer, water_bag_length = heap[water_bag]
water_bag_record = bytearray(cpu.mem_read(data_base + water_bag_pointer, water_bag_length))
assert struct.unpack_from("<HH", water_bag_record, 36) == (0, 1)
struct.pack_into("<HH", water_bag_record, 36, 1, 1)
struct.pack_into("<H", water_bag_record, 43, water_handle)
struct.pack_into("<H", water_player_record, 0x3F, water_bag)
cpu.mem_write(data_base + water_bag_pointer, bytes(water_bag_record))
cpu.mem_write(data_base + water_player_pointer, bytes(water_player_record))
water_before_data = bytes(cpu.mem_read(data_base, 0x10000))
water_before_allocations = [dict(handle=handle, length=length,
                                 hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                            for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
water_return = call(10, 0x1538, [15])
water_after_data = bytes(cpu.mem_read(data_base, 0x10000))
water_after_allocations = [dict(handle=handle, length=length,
                                hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                           for handle, (pointer, length) in sorted(heap.items())]
water_after_by_handle = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                         for allocation in water_after_allocations}
assert water_return == 1 and n["status_calls"] == [[1, "Nothing happens..."]]
assert struct.unpack_from("<I", water_after_data, 0x3D0A)[0] == struct.unpack_from("<I", water_before_data, 0x3D0A)[0] + 100
assert water_after_data[0x3D7C] & 1 and water_handle not in water_after_by_handle
assert struct.unpack_from("<H", water_after_by_handle[water_bag], 36)[0] == 0
water_trace = dict(
    name="generated-distillation-of-water",
    setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
               factorySubtype=0, factoryKind=1, factoryLevel=0, itemHandle=water_handle,
               useSlot=15, activeContainerOffset=0x3F,
               useSlice=instruction_slice(10, 0x1538, 590),
               knowledgeSlice=instruction_slice(10, 0x196C, 141),
               queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=water_before_data.hex(), allocations=water_before_allocations),
    after=dict(dataSegment=water_after_data.hex(), allocations=water_after_allocations),
    nativeReturn=water_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
water_trace["resultSha256"] = hashlib.sha256(json.dumps(water_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Run the original object scan through the mode64 Detect Objects potion record.
object_data = bytes(n["level_two_data"])
heap.clear()
cpu.mem_write(data_base, object_data)
for allocation in n["level_two_allocations"]:
    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer, length = n["level_two_heap"][handle]
    heap[handle] = (pointer, length)
    cpu.mem_write(data_base + pointer, raw)
allocator["next_handle"], allocator["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
cpu.mem_write(data_base + 0x4EB2, struct.pack("<I", 1))
object_handle = call(10, 0x07C0, [64, 5, 1, 0])
object_item = bytes(cpu.mem_read(data_base + heap[object_handle][0], heap[object_handle][1]))
assert object_item.hex() == "0105e80300000000540211005c100000010000000000"
if object_handle in original_allocations:
    old_pointer, old_length = n["level_two_heap"][object_handle]
    new_handle = max(heap) + 2
    new_pointer = max(pointer + ((length + 15) & ~15) for pointer, length in heap.values())
    heap[object_handle] = (old_pointer, old_length)
    cpu.mem_write(data_base + old_pointer, original_allocations[object_handle])
    heap[new_handle] = (new_pointer, len(object_item))
    cpu.mem_write(data_base + new_handle, struct.pack("<H", new_pointer))
    cpu.mem_write(data_base + new_pointer, object_item)
    object_handle = new_handle
    allocator["next_handle"], allocator["next_pointer"] = new_handle + 2, new_pointer + ((len(object_item) + 15) & ~15)
object_player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
object_player_pointer, object_player_length = heap[object_player]
object_player_record = bytearray(cpu.mem_read(data_base + object_player_pointer, object_player_length))
object_bag = struct.unpack_from("<H", object_player_record, 43 + 13 * 5)[0]
object_bag_pointer, object_bag_length = heap[object_bag]
object_bag_record = bytearray(cpu.mem_read(data_base + object_bag_pointer, object_bag_length))
assert struct.unpack_from("<HH", object_bag_record, 36) == (0, 1)
struct.pack_into("<HH", object_bag_record, 36, 1, 1)
struct.pack_into("<H", object_bag_record, 43, object_handle)
struct.pack_into("<H", object_player_record, 0x3F, object_bag)
cpu.mem_write(data_base + object_bag_pointer, bytes(object_bag_record))
cpu.mem_write(data_base + object_player_pointer, bytes(object_player_record))
object_before_data = bytes(cpu.mem_read(data_base, 0x10000))
object_before_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
object_return = call(10, 0x1538, [15])
object_after_data = bytes(cpu.mem_read(data_base, 0x10000))
object_after_allocations = [dict(handle=handle, length=length,
                                 hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                            for handle, (pointer, length) in sorted(heap.items())]
object_after_by_handle = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                          for allocation in object_after_allocations}
object_cells = []
for y in range(25):
    for x in range(25):
        cell = 0x0CF2 + (y * 64 + x) * 3
        if (object_after_data[cell + 1] ^ object_before_data[cell + 1]) & 2:
            object_cells.append([x, y])
assert object_return == 1 and n["status_calls"] == [[0, "You sense objects"]], (object_return, n["status_calls"])
assert object_cells == [[1, 14], [17, 21]], object_cells
assert object_after_data[0x3D7C] & 0x20 and object_handle not in object_after_by_handle
assert struct.unpack_from("<I", object_after_data, 0x3D0A)[0] == struct.unpack_from("<I", object_before_data, 0x3D0A)[0] + 100
assert struct.unpack_from("<H", object_after_by_handle[object_bag], 36)[0] == 0
object_trace = dict(
    name="generated-detect-objects-potion",
    setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
               factorySubtype=5, factoryKind=1, factoryLevel=0, itemHandle=object_handle,
               useSlot=15, activeContainerOffset=0x3F,
               useSlice=instruction_slice(10, 0x1538, 590),
               effectSlice=instruction_slice(13, 0x070A, 1984),
               objectScanSlice=instruction_slice(18, 0x0F68, 0x3CE),
               knowledgeSlice=instruction_slice(10, 0x196C, 141),
               queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=object_before_data.hex(), allocations=object_before_allocations),
    after=dict(dataSegment=object_after_data.hex(), allocations=object_after_allocations),
    nativeReturn=object_return, revealedCells=object_cells,
    statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
object_trace["resultSha256"] = hashlib.sha256(json.dumps(object_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Recreate an exact mode64 potion and keep LocalAlloc outside the native stack.
def create_level_two_potion(subtype, expected_hex, kind=1):
    cpu.mem_write(data_base, bytes(n["level_two_data"]))
    heap.clear()
    for allocation in n["level_two_allocations"]:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer, length = n["level_two_heap"][handle]
        heap[handle] = (pointer, length)
        cpu.mem_write(data_base + pointer, raw)
    allocator["next_handle"], allocator["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    cpu.mem_write(data_base + 0x4EB2, struct.pack("<I", 1))
    handle = call(10, 0x07C0, [64, subtype, kind, 0])
    potion = bytes(cpu.mem_read(data_base + heap[handle][0], heap[handle][1]))
    if expected_hex is not None:
        assert potion.hex() == expected_hex
    if handle in original_allocations:
        old_pointer, old_length = n["level_two_heap"][handle]
        new_handle = max(heap) + 2
        new_pointer = max(pointer + ((length + 15) & ~15) for pointer, length in heap.values())
        heap[handle] = (old_pointer, old_length)
        cpu.mem_write(data_base + old_pointer, original_allocations[handle])
        heap[new_handle] = (new_pointer, len(potion))
        cpu.mem_write(data_base + new_handle, struct.pack("<H", new_pointer))
        cpu.mem_write(data_base + new_pointer, potion)
        handle = new_handle
        allocator["next_handle"], allocator["next_pointer"] = new_handle + 2, new_pointer + ((len(potion) + 15) & ~15)
    return handle

# Replay all three original C2 mana potions below and above their minimum amounts.
mana_traces = []
mana_potions = (
    (12, "010cd0070000000054021100721000001e000c000000", 30, 12),
    (12, "010cd0070000000054021100721000001e000c000000", 50, 15),
    (17, "0111b80b0000000054021100721000003c0019000000", 30, 25),
    (17, "0111b80b0000000054021100721000003c0019000000", 50, 30),
    (28, "011c8813000000005402110072100000640028000000", 30, 30),
    (28, "011c8813000000005402110072100000640028000000", 50, 50),
)
for subtype, potion_hex, maximum_mana, expected_mana in mana_potions:
    potion_handle = create_level_two_potion(subtype, potion_hex)
    mana_player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
    mana_player_pointer, mana_player_length = heap[mana_player]
    mana_player_record = bytearray(cpu.mem_read(data_base + mana_player_pointer, mana_player_length))
    mana_bag = struct.unpack_from("<H", mana_player_record, 43 + 13 * 5)[0]
    mana_bag_pointer, mana_bag_length = heap[mana_bag]
    mana_bag_record = bytearray(cpu.mem_read(data_base + mana_bag_pointer, mana_bag_length))
    assert struct.unpack_from("<HH", mana_bag_record, 36) == (0, 1)
    struct.pack_into("<HH", mana_bag_record, 36, 1, 1)
    struct.pack_into("<H", mana_bag_record, 43, potion_handle)
    struct.pack_into("<H", mana_player_record, 0x3F, mana_bag)
    cpu.mem_write(data_base + mana_bag_pointer, bytes(mana_bag_record))
    cpu.mem_write(data_base + mana_player_pointer, bytes(mana_player_record))
    cpu.mem_write(data_base + 0x4E06, struct.pack("<HH", 0, maximum_mana))
    mana_before_data = bytes(cpu.mem_read(data_base, 0x10000))
    mana_before_allocations = [dict(handle=handle, length=length,
                                    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                               for handle, (pointer, length) in sorted(heap.items())]
    n["status_calls"].clear()
    n["user_calls"].clear()
    mana_return = call(10, 0x1538, [15])
    mana_after_data = bytes(cpu.mem_read(data_base, 0x10000))
    mana_after_allocations = [dict(handle=handle, length=length,
                                   hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                              for handle, (pointer, length) in sorted(heap.items())]
    mana_after_by_handle = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                            for allocation in mana_after_allocations}
    subtype_bit = 1 << (subtype & 7)
    assert mana_return == 1 and n["status_calls"] == [[1, "You feel full of mystic power!"]]
    assert struct.unpack_from("<H", mana_after_data, 0x4E06)[0] == expected_mana
    assert struct.unpack_from("<I", mana_after_data, 0x3D0A)[0] == struct.unpack_from("<I", mana_before_data, 0x3D0A)[0] + 100
    assert mana_after_data[0x3D7C + (subtype >> 3)] & subtype_bit and potion_handle not in mana_after_by_handle
    assert struct.unpack_from("<H", mana_after_by_handle[mana_bag], 36)[0] == 0
    mana_trace = dict(
        name=f"generated-mana-potion-subtype-{subtype}-max-{maximum_mana}",
        setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
                   factorySubtype=subtype, factoryKind=1, factoryLevel=0, itemHandle=potion_handle,
                   useSlot=15, activeContainerOffset=0x3F, mana=0, maximumMana=maximum_mana,
                   expectedMana=expected_mana, useSlice=instruction_slice(10, 0x1538, 590),
                   effectSlice=instruction_slice(13, 0x070A, 1984),
                   knowledgeSlice=instruction_slice(10, 0x196C, 141),
                   queueSlice=instruction_slice(13, 0x0000, 1737)),
        before=dict(dataSegment=mana_before_data.hex(), allocations=mana_before_allocations),
        after=dict(dataSegment=mana_after_data.hex(), allocations=mana_after_allocations),
        nativeReturn=mana_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
    mana_trace["resultSha256"] = hashlib.sha256(json.dumps(mana_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    mana_traces.append(mana_trace)

# Use the exact generated minor and medium healing records at four health boundaries.
heal_traces = []
healing_items = (
    (1, 2, "heal-minor-wounds", "01029001000000005402110064100000140008000000", 10, ((0, 8), (2, 10), (9, 10), (10, 10))),
    (1, 10, "heal-medium-wounds", "010a2003000000005402110064100000280010000000", 10, ((0, 10), (2, 10), (9, 10), (10, 10))),
    (1, 16, "heal-major-wounds", "0110b0040000000054021100641000003c0018000000", 10, ((0, 10), (2, 10), (9, 10), (10, 10))),
    (1, 27, "healing", "011bd007000000005402110064100000640020000000", 10, ((0, 10), (2, 10), (9, 10), (10, 10))),
    (2, 5, "heal-minor-wounds", "02059001000000005402110064100000140008000000", 50, ((0, 10), (48, 50))),
    (2, 31, "heal-medium-wounds", "021fdc05000000005402110064100000280010000000", 50, ((0, 20), (48, 50))),
)
major_heal_traces = []
for kind, subtype, effect_name, heal_item_hex, maximum_health, health_cases in healing_items:
  for health, expected_health in health_cases:
    cpu.mem_write(data_base, bytes(n["level_two_data"]))
    heap.clear()
    for allocation in n["level_two_allocations"]:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        pointer, length = n["level_two_heap"][handle]
        heap[handle] = (pointer, length)
        cpu.mem_write(data_base + pointer, raw)
    allocator["next_handle"], allocator["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    cpu.mem_write(data_base + 0x4EB2, struct.pack("<I", 1))
    try:
      native_handle = call(10, 0x07C0, [64, subtype, kind, 0])
    except AssertionError as error:
      raise AssertionError(f"C2 factory allocation overlap for kind {kind}, subtype {subtype}, health {health}") from error
    native_item = bytes(cpu.mem_read(data_base + heap[native_handle][0], heap[native_handle][1]))
    assert native_item.hex() == heal_item_hex
    if native_handle in original_allocations:
        old_pointer, old_length = n["level_two_heap"][native_handle]
        item_handle = max(heap) + 2
        item_pointer = max(pointer + ((length + 15) & ~15) for pointer, length in heap.values())
        heap[native_handle] = (old_pointer, old_length)
        cpu.mem_write(data_base + old_pointer, original_allocations[native_handle])
        heap[item_handle] = (item_pointer, len(native_item))
        cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
        cpu.mem_write(data_base + item_pointer, native_item)
        allocator["next_handle"], allocator["next_pointer"] = item_handle + 2, item_pointer + ((len(native_item) + 15) & ~15)
    else:
        item_handle = native_handle

    player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
    player_pointer, player_length = heap[player]
    player_record = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
    bag = struct.unpack_from("<H", player_record, 43 + 13 * 5)[0]
    bag_pointer, bag_length = heap[bag]
    bag_record = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
    assert struct.unpack_from("<HH", bag_record, 36) == (0, 1)
    struct.pack_into("<HH", bag_record, 36, 1, 1)
    struct.pack_into("<H", bag_record, 43, item_handle)
    struct.pack_into("<H", player_record, 0x3F, bag)
    cpu.mem_write(data_base + bag_pointer, bytes(bag_record))
    cpu.mem_write(data_base + player_pointer, bytes(player_record))
    cpu.mem_write(data_base + 0x4E02, struct.pack("<HH", health, maximum_health))
    before_data = bytes(cpu.mem_read(data_base, 0x10000))
    before_allocations = [dict(handle=handle, length=length,
                               hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                         for handle, (pointer, length) in sorted(heap.items())]
    n["status_calls"].clear()
    n["user_calls"].clear()
    native_return = call(10, 0x1538, [15])
    after_data = bytes(cpu.mem_read(data_base, 0x10000))
    after_allocations = [dict(handle=handle, length=length,
                              hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                         for handle, (pointer, length) in sorted(heap.items())]
    after_by_handle = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                       for allocation in after_allocations}
    assert native_return == 1 and n["status_calls"] == [[1, "You feel healthier!"]]
    assert struct.unpack_from("<H", after_data, 0x4E02)[0] == expected_health
    assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 100
    subtype_bit = 1 << (subtype & 7)
    knowledge_offset = 0x3D7C if kind == 1 else 0x3D8C
    assert after_data[knowledge_offset + (subtype >> 3)] & subtype_bit and item_handle not in after_by_handle
    assert struct.unpack_from("<H", after_by_handle[bag], 36)[0] == 0
    heal_trace = dict(
        name=f"generated-{'potion' if kind == 1 else 'scroll'}-{effect_name}-health-{health}",
        setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
                   factorySubtype=subtype, factoryKind=kind, factoryLevel=0, itemHandle=item_handle,
                   health=health, maximumHealth=maximum_health, expectedHealth=expected_health,
                   useSlot=15, activeContainerOffset=0x3F,
                   useSlice=instruction_slice(10, 0x1538, 590),
                   knowledgeSlice=instruction_slice(10, 0x196C, 141),
                   queueSlice=instruction_slice(13, 0x0000, 1737)),
        before=dict(dataSegment=before_data.hex(), allocations=before_allocations),
        after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
        nativeReturn=native_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
    heal_trace["resultSha256"] = hashlib.sha256(json.dumps(heal_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    (major_heal_traces if subtype in (16, 27) else heal_traces).append(heal_trace)

# Use the exact generated C2 Scroll of Detect Monsters through the native item-use entry.
scroll_handle = create_level_two_potion(8, "0208e803000000005402110069100000080000000000", kind=2)
scroll_player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
scroll_player_pointer, scroll_player_length = heap[scroll_player]
scroll_player_record = bytearray(cpu.mem_read(data_base + scroll_player_pointer, scroll_player_length))
scroll_bag = struct.unpack_from("<H", scroll_player_record, 43 + 13 * 5)[0]
scroll_bag_pointer, scroll_bag_length = heap[scroll_bag]
scroll_bag_record = bytearray(cpu.mem_read(data_base + scroll_bag_pointer, scroll_bag_length))
assert struct.unpack_from("<HH", scroll_bag_record, 36) == (0, 1)
struct.pack_into("<HH", scroll_bag_record, 36, 1, 1)
struct.pack_into("<H", scroll_bag_record, 43, scroll_handle)
struct.pack_into("<H", scroll_player_record, 0x3F, scroll_bag)
cpu.mem_write(data_base + scroll_bag_pointer, bytes(scroll_bag_record))
cpu.mem_write(data_base + scroll_player_pointer, bytes(scroll_player_record))
scroll_before_data = bytes(cpu.mem_read(data_base, 0x10000))
scroll_before_allocations = [dict(handle=handle, length=length,
                                   hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
scroll_return = call(10, 0x1538, [15])
scroll_after_data = bytes(cpu.mem_read(data_base, 0x10000))
scroll_after_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                            for handle, (pointer, length) in sorted(heap.items())]
scroll_trace = dict(
    name="generated-detect-monsters-scroll",
    setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
               factorySubtype=8, factoryKind=2, factoryLevel=0, itemHandle=scroll_handle,
               useSlot=15, activeContainerOffset=0x3F,
               useSlice=instruction_slice(10, 0x1538, 590),
               effectSlice=instruction_slice(13, 0x070A, 1984),
               knowledgeSlice=instruction_slice(10, 0x196C, 141),
               queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=scroll_before_data.hex(), allocations=scroll_before_allocations),
    after=dict(dataSegment=scroll_after_data.hex(), allocations=scroll_after_allocations),
    nativeReturn=scroll_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
scroll_trace["resultSha256"] = hashlib.sha256(json.dumps(scroll_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Use the exact generated C2 Scroll of Detect Objects through the native item-use entry.
phase_door_handle = create_level_two_potion(6, "02065802000000005402110069100000040000000000", kind=2)
phase_door_player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
phase_door_player_pointer, phase_door_player_length = heap[phase_door_player]
phase_door_player_record = bytearray(cpu.mem_read(data_base + phase_door_player_pointer, phase_door_player_length))
phase_door_bag = struct.unpack_from("<H", phase_door_player_record, 43 + 13 * 5)[0]
phase_door_bag_pointer, phase_door_bag_length = heap[phase_door_bag]
phase_door_bag_record = bytearray(cpu.mem_read(data_base + phase_door_bag_pointer, phase_door_bag_length))
assert struct.unpack_from("<HH", phase_door_bag_record, 36) == (0, 1)
struct.pack_into("<HH", phase_door_bag_record, 36, 1, 1)
struct.pack_into("<H", phase_door_bag_record, 43, phase_door_handle)
struct.pack_into("<H", phase_door_player_record, 0x3F, phase_door_bag)
cpu.mem_write(data_base + phase_door_bag_pointer, bytes(phase_door_bag_record))
cpu.mem_write(data_base + phase_door_player_pointer, bytes(phase_door_player_record))
for offset, value in ((0x4A64, 12), (0x4E6E, 10), (0x3D92, 5), (0x4CEE, 15),
                      (0x4EE4, 17), (0x3D06, 25)):
    cpu.mem_write(data_base + offset, struct.pack("<H", value))
cpu.mem_write(data_base + 0x4FCA, struct.pack("<I", 1))
phase_door_actor_list = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4FD2, 2))[0]
phase_door_actor_pointer, phase_door_actor_length = heap[phase_door_actor_list]
phase_door_actor_record = bytes(cpu.mem_read(data_base + phase_door_actor_pointer, phase_door_actor_length))
phase_door_actor_count = struct.unpack_from("<H", phase_door_actor_record)[0]
assert phase_door_actor_count == 3
for actor_index in range(phase_door_actor_count):
    actor = struct.unpack_from("<H", phase_door_actor_record, 4 + actor_index * 2)[0]
    actor_pointer, actor_length = heap[actor]
    actor_record = bytearray(cpu.mem_read(data_base + actor_pointer, actor_length))
    struct.pack_into("<H", actor_record, 10, 0x0202)
    cpu.mem_write(data_base + actor_pointer, bytes(actor_record))
phase_door_before_data = bytes(cpu.mem_read(data_base, 0x10000))
phase_door_before_allocations = [dict(handle=handle, length=length,
                                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                    for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
phase_door_return = call(10, 0x1538, [15])
phase_door_after_data = bytes(cpu.mem_read(data_base, 0x10000))
phase_door_cells = []
for y in range(25):
    for x in range(25):
        cell = 0x0CF2 + (y * 64 + x) * 3
        if (phase_door_after_data[cell + 1] ^ phase_door_before_data[cell + 1]) & 2:
            phase_door_cells.append([x, y])
assert phase_door_return == 0 and n["status_calls"] == []
phase_door_after_allocations = [dict(handle=handle, length=length,
                                         hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                   for handle, (pointer, length) in sorted(heap.items())]
phase_door_trace = dict(
    name="generated-phase-door-scroll",
    setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
               factorySubtype=6, factoryKind=2, factoryLevel=0, itemHandle=phase_door_handle,
               useSlot=15, activeContainerOffset=0x3F, randomSeed=1,
               viewportWidth=12, viewportHeight=10, viewportLeft=5, viewportTop=15, actorFlags=0x0202,
               useSlice=instruction_slice(10, 0x1538, 590),
               dispatchSlice=instruction_slice(18, 0x01E0, 256),
               phaseDoorSlice=instruction_slice(18, 0x11BC, 111),
               destinationSlice=instruction_slice(18, 0x122C, 218),
               knowledgeSlice=instruction_slice(10, 0x196C, 141),
               queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=phase_door_before_data.hex(), allocations=phase_door_before_allocations),
    after=dict(dataSegment=phase_door_after_data.hex(), allocations=phase_door_after_allocations),
    nativeReturn=phase_door_return, revealedCells=phase_door_cells,
    statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
phase_door_trace["resultSha256"] = hashlib.sha256(json.dumps(phase_door_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Capture the generated C2 Scroll of Teleport through the native use dispatcher.
teleport_scroll_handle = create_level_two_potion(16, None, kind=2)
teleport_record = bytes(cpu.mem_read(data_base + heap[teleport_scroll_handle][0], heap[teleport_scroll_handle][1]))
teleport_player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
teleport_player_pointer, teleport_player_length = heap[teleport_player]
teleport_player_record = bytearray(cpu.mem_read(data_base + teleport_player_pointer, teleport_player_length))
teleport_bag = struct.unpack_from("<H", teleport_player_record, 43 + 13 * 5)[0]
teleport_bag_pointer, teleport_bag_length = heap[teleport_bag]
teleport_bag_record = bytearray(cpu.mem_read(data_base + teleport_bag_pointer, teleport_bag_length))
assert struct.unpack_from("<HH", teleport_bag_record, 36) == (0, 1)
struct.pack_into("<HH", teleport_bag_record, 36, 1, 1)
struct.pack_into("<H", teleport_bag_record, 43, teleport_scroll_handle)
struct.pack_into("<H", teleport_player_record, 0x3F, teleport_bag)
cpu.mem_write(data_base + teleport_bag_pointer, bytes(teleport_bag_record))
cpu.mem_write(data_base + teleport_player_pointer, bytes(teleport_player_record))
# The injected scroll weighs 32 in the native inventory totals; seed the matching load display.
cpu.mem_write(data_base + 0x4D18, struct.pack("<H", 32))
# Native 1040:0066 maps each 32-pixel viewport tile to a world coordinate.
cpu.mem_write(data_base + 0x4232, struct.pack("<HH", 12 * 32, 10 * 32))
cpu.mem_write(data_base + 0x4FCA, struct.pack("<I", 1))
teleport_actor_list = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4FD2, 2))[0]
teleport_actor_pointer, teleport_actor_length = heap[teleport_actor_list]
teleport_actor_records = bytes(cpu.mem_read(data_base + teleport_actor_pointer, teleport_actor_length))
for actor_index in range(struct.unpack_from("<H", teleport_actor_records)[0]):
    actor_handle = struct.unpack_from("<H", teleport_actor_records, 4 + actor_index * 2)[0]
    actor_pointer, actor_length = heap[actor_handle]
    actor_record = bytearray(cpu.mem_read(data_base + actor_pointer, actor_length))
    struct.pack_into("<H", actor_record, 10, 0x0202)
    cpu.mem_write(data_base + actor_pointer, bytes(actor_record))
teleport_before_data = bytes(cpu.mem_read(data_base, 0x10000))
teleport_before_allocations = [dict(handle=handle, length=length,
                                    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                               for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear(); n["user_calls"].clear()
teleport_return = call(10, 0x1538, [15])
teleport_after_data = bytes(cpu.mem_read(data_base, 0x10000))
teleport_after_allocations = [dict(handle=handle, length=length,
                                   hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                              for handle, (pointer, length) in sorted(heap.items())]
teleport_scroll_trace = dict(
    name="generated-teleport-scroll",
    setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
               factorySubtype=16, factoryKind=2, factoryLevel=0, itemHandle=teleport_scroll_handle,
               itemRecord=teleport_record.hex(), useSlot=15, activeContainerOffset=0x3F, randomSeed=1,
               actorFlags=0x0202, cursorPosition=[0, 0], useSlice=instruction_slice(10, 0x1538, 590),
               dispatchSlice=instruction_slice(18, 0x01E0, 256),
               teleportSlice=instruction_slice(18, 0x1F96, 302),
               destinationSlice=instruction_slice(18, 0x2006, 286),
               knowledgeSlice=instruction_slice(10, 0x196C, 141), queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=teleport_before_data.hex(), allocations=teleport_before_allocations),
    after=dict(dataSegment=teleport_after_data.hex(), allocations=teleport_after_allocations),
    nativeReturn=teleport_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
teleport_scroll_trace["resultSha256"] = hashlib.sha256(json.dumps(teleport_scroll_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Capture Escape cancellation through the native keyboard command dispatcher.
teleport_cancel_before_data = bytes(cpu.mem_read(data_base, 0x10000))
teleport_cancel_before_allocations = [dict(handle=handle, length=length,
                                            hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                       for handle, (pointer, length) in sorted(heap.items())]
teleport_cancel_pending_heap = heap.copy()
n["status_calls"].clear(); n["user_calls"].clear()
teleport_cancel_return = call(4, 0x04A4, [0x15])
teleport_cancel_after_data = bytes(cpu.mem_read(data_base, 0x10000))
teleport_cancel_after_allocations = [dict(handle=handle, length=length,
                                           hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                      for handle, (pointer, length) in sorted(heap.items())]
teleport_cancel_trace = dict(
    name="generated-teleport-scroll-cancel",
    setup=dict(level=2, cancelCommand=0x15, cancelSlice=instruction_slice(4, 0x04A4, 715)),
    before=dict(dataSegment=teleport_cancel_before_data.hex(), allocations=teleport_cancel_before_allocations),
    after=dict(dataSegment=teleport_cancel_after_data.hex(), allocations=teleport_cancel_after_allocations),
    nativeReturn=teleport_cancel_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
teleport_cancel_trace["resultSha256"] = hashlib.sha256(json.dumps(teleport_cancel_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# The cancel branch is independent; restore pending input before exercising the successful target.
cpu.mem_write(data_base, teleport_cancel_before_data)
heap.clear(); heap.update(teleport_cancel_pending_heap)
for allocation in teleport_cancel_before_allocations:
    handle = allocation["handle"]
    pointer, length = heap[handle]
    cpu.mem_write(data_base + pointer, bytes.fromhex(allocation["hex"]))

# Complete the captured pending target using one explicit screen cursor position.
allocator["cursor_position"][:] = [16, 16]
teleport_target_before_data = bytes(cpu.mem_read(data_base, 0x10000))
teleport_target_before_allocations = [dict(handle=handle, length=length,
                                           hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                      for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear(); n["user_calls"].clear()
teleport_target_return = call(18, 0x0332, [])
teleport_target_after_data = bytes(cpu.mem_read(data_base, 0x10000))
teleport_target_after_allocations = [dict(handle=handle, length=length,
                                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                     for handle, (pointer, length) in sorted(heap.items())]
teleport_target_trace = dict(
    name="generated-teleport-scroll-target",
    setup=dict(level=2, pendingSpell=6, cursorPosition=[16, 16], targetSlice=instruction_slice(18, 0x0332, 283),
               cursorConversionSlice=instruction_slice(8, 0x0066, 130), clairvoyanceSlice=instruction_slice(18, 0x0E20, 111),
               targetEffectSlice=instruction_slice(18, 0x2F12, 233)),
    before=dict(dataSegment=teleport_target_before_data.hex(), allocations=teleport_target_before_allocations),
    after=dict(dataSegment=teleport_target_after_data.hex(), allocations=teleport_target_after_allocations),
    nativeReturn=teleport_target_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
teleport_target_trace["resultSha256"] = hashlib.sha256(json.dumps(teleport_target_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Use the exact generated C2 Scroll of Detect Objects through the native item-use entry.
detect_objects_scroll_handle = create_level_two_potion(7, "0207e80300000000540211005c100000000000000000", kind=2)
detect_objects_scroll_player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
detect_objects_scroll_player_pointer, detect_objects_scroll_player_length = heap[detect_objects_scroll_player]
detect_objects_scroll_player_record = bytearray(cpu.mem_read(data_base + detect_objects_scroll_player_pointer, detect_objects_scroll_player_length))
detect_objects_scroll_bag = struct.unpack_from("<H", detect_objects_scroll_player_record, 43 + 13 * 5)[0]
detect_objects_scroll_bag_pointer, detect_objects_scroll_bag_length = heap[detect_objects_scroll_bag]
detect_objects_scroll_bag_record = bytearray(cpu.mem_read(data_base + detect_objects_scroll_bag_pointer, detect_objects_scroll_bag_length))
assert struct.unpack_from("<HH", detect_objects_scroll_bag_record, 36) == (0, 1)
struct.pack_into("<HH", detect_objects_scroll_bag_record, 36, 1, 1)
struct.pack_into("<H", detect_objects_scroll_bag_record, 43, detect_objects_scroll_handle)
struct.pack_into("<H", detect_objects_scroll_player_record, 0x3F, detect_objects_scroll_bag)
cpu.mem_write(data_base + detect_objects_scroll_bag_pointer, bytes(detect_objects_scroll_bag_record))
cpu.mem_write(data_base + detect_objects_scroll_player_pointer, bytes(detect_objects_scroll_player_record))
detect_objects_scroll_before_data = bytes(cpu.mem_read(data_base, 0x10000))
detect_objects_scroll_before_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex()) for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
detect_objects_scroll_return = call(10, 0x1538, [15])
detect_objects_scroll_after_data = bytes(cpu.mem_read(data_base, 0x10000))
detect_objects_scroll_cells = []
for y in range(25):
    for x in range(25):
        cell = 0x0CF2 + (y * 64 + x) * 3
        if (detect_objects_scroll_after_data[cell + 1] ^ detect_objects_scroll_before_data[cell + 1]) & 2:
            detect_objects_scroll_cells.append([x, y])
assert detect_objects_scroll_return == 1
detect_objects_scroll_after_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex()) for handle, (pointer, length) in sorted(heap.items())]
detect_objects_scroll_trace = dict(
    name="generated-detect-objects-scroll",
    setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
               factorySubtype=7, factoryKind=2, factoryLevel=0, itemHandle=detect_objects_scroll_handle,
               useSlot=15, activeContainerOffset=0x3F,
               useSlice=instruction_slice(10, 0x1538, 590),
               effectSlice=instruction_slice(13, 0x070A, 1984),
               objectScanSlice=instruction_slice(18, 0x0F68, 0x3CE),
               knowledgeSlice=instruction_slice(10, 0x196C, 141),
               queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=detect_objects_scroll_before_data.hex(), allocations=detect_objects_scroll_before_allocations),
    after=dict(dataSegment=detect_objects_scroll_after_data.hex(), allocations=detect_objects_scroll_after_allocations),
    nativeReturn=detect_objects_scroll_return, revealedCells=detect_objects_scroll_cells,
    statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
detect_objects_scroll_trace["resultSha256"] = hashlib.sha256(json.dumps(detect_objects_scroll_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Use the exact generated C2 Scroll of Detect Traps through the native item-use entry.
detect_traps_scroll_handle = create_level_two_potion(9, "0209e803000000005402110069100000090000000000", kind=2)
detect_traps_scroll_player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
detect_traps_scroll_player_pointer, detect_traps_scroll_player_length = heap[detect_traps_scroll_player]
detect_traps_scroll_player_record = bytearray(cpu.mem_read(data_base + detect_traps_scroll_player_pointer, detect_traps_scroll_player_length))
detect_traps_scroll_bag = struct.unpack_from("<H", detect_traps_scroll_player_record, 43 + 13 * 5)[0]
detect_traps_scroll_bag_pointer, detect_traps_scroll_bag_length = heap[detect_traps_scroll_bag]
detect_traps_scroll_bag_record = bytearray(cpu.mem_read(data_base + detect_traps_scroll_bag_pointer, detect_traps_scroll_bag_length))
assert struct.unpack_from("<HH", detect_traps_scroll_bag_record, 36) == (0, 1)
struct.pack_into("<HH", detect_traps_scroll_bag_record, 36, 1, 1)
struct.pack_into("<H", detect_traps_scroll_bag_record, 43, detect_traps_scroll_handle)
struct.pack_into("<H", detect_traps_scroll_player_record, 0x3F, detect_traps_scroll_bag)
cpu.mem_write(data_base + detect_traps_scroll_bag_pointer, bytes(detect_traps_scroll_bag_record))
cpu.mem_write(data_base + detect_traps_scroll_player_pointer, bytes(detect_traps_scroll_player_record))
detect_traps_scroll_before_data = bytes(cpu.mem_read(data_base, 0x10000))
detect_traps_scroll_before_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex()) for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
detect_traps_scroll_return = call(10, 0x1538, [15])
detect_traps_scroll_after_data = bytes(cpu.mem_read(data_base, 0x10000))
detect_traps_scroll_after_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex()) for handle, (pointer, length) in sorted(heap.items())]
detect_traps_scroll_trace = dict(
    name="generated-detect-traps-scroll",
    setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
               factorySubtype=9, factoryKind=2, factoryLevel=0, itemHandle=detect_traps_scroll_handle,
               useSlot=15, activeContainerOffset=0x3F,
               useSlice=instruction_slice(10, 0x1538, 590),
               effectSlice=instruction_slice(13, 0x070A, 1984),
               dispatchSlice=instruction_slice(18, 0x01E0, 256),
               trapScanSlice=instruction_slice(18, 0x1036, 218),
               distanceSlice=instruction_slice(8, 0x1176, 53),
               categorySlice=instruction_slice(17, 0x2290, 37),
               knowledgeSlice=instruction_slice(10, 0x196C, 141),
               queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=detect_traps_scroll_before_data.hex(), allocations=detect_traps_scroll_before_allocations),
    after=dict(dataSegment=detect_traps_scroll_after_data.hex(), allocations=detect_traps_scroll_after_allocations),
    nativeReturn=detect_traps_scroll_return, statusCalls=n["status_calls"].copy(),
    userCalls=n["user_calls"].copy())
detect_traps_scroll_trace["resultSha256"] = hashlib.sha256(json.dumps(detect_traps_scroll_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Exercise near and far C2 trap-category cells to capture native reveal probabilities and RNG.
trap_cells = [[11, 24, 34], [12, 13, 61], [0, 0, 161], [24, 0, 34]]
detect_traps_far_handle = create_level_two_potion(9, "0209e803000000005402110069100000090000000000", kind=2)
detect_traps_far_player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
detect_traps_far_player_pointer, detect_traps_far_player_length = heap[detect_traps_far_player]
detect_traps_far_player_record = bytearray(cpu.mem_read(data_base + detect_traps_far_player_pointer, detect_traps_far_player_length))
detect_traps_far_bag = struct.unpack_from("<H", detect_traps_far_player_record, 43 + 13 * 5)[0]
detect_traps_far_bag_pointer, detect_traps_far_bag_length = heap[detect_traps_far_bag]
detect_traps_far_bag_record = bytearray(cpu.mem_read(data_base + detect_traps_far_bag_pointer, detect_traps_far_bag_length))
assert struct.unpack_from("<HH", detect_traps_far_bag_record, 36) == (0, 1)
struct.pack_into("<HH", detect_traps_far_bag_record, 36, 1, 1)
struct.pack_into("<H", detect_traps_far_bag_record, 43, detect_traps_far_handle)
struct.pack_into("<H", detect_traps_far_player_record, 0x3F, detect_traps_far_bag)
cpu.mem_write(data_base + detect_traps_far_bag_pointer, bytes(detect_traps_far_bag_record))
cpu.mem_write(data_base + detect_traps_far_player_pointer, bytes(detect_traps_far_player_record))
for x, y, tile in trap_cells:
    cell = 0x0CF2 + (y * 64 + x) * 3
    cpu.mem_write(data_base + cell, bytes([tile, (cpu.mem_read(data_base + cell + 1, 1)[0] | 0x10), cpu.mem_read(data_base + cell + 2, 1)[0]]))
detect_traps_far_before_data = bytes(cpu.mem_read(data_base, 0x10000))
detect_traps_far_before_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex()) for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
detect_traps_far_return = call(10, 0x1538, [15])
detect_traps_far_after_data = bytes(cpu.mem_read(data_base, 0x10000))
detect_traps_far_after_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex()) for handle, (pointer, length) in sorted(heap.items())]
detect_traps_far_trace = dict(
    name="generated-detect-traps-scroll-near-and-far",
    setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
               factorySubtype=9, factoryKind=2, factoryLevel=0, itemHandle=detect_traps_far_handle,
               useSlot=15, activeContainerOffset=0x3F, trapCells=trap_cells,
               useSlice=instruction_slice(10, 0x1538, 590),
               effectSlice=instruction_slice(13, 0x070A, 1984),
               dispatchSlice=instruction_slice(18, 0x01E0, 256),
               trapScanSlice=instruction_slice(18, 0x1036, 218),
               distanceSlice=instruction_slice(8, 0x1176, 53),
               categorySlice=instruction_slice(17, 0x2290, 37),
               knowledgeSlice=instruction_slice(10, 0x196C, 141),
               queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=detect_traps_far_before_data.hex(), allocations=detect_traps_far_before_allocations),
    after=dict(dataSegment=detect_traps_far_after_data.hex(), allocations=detect_traps_far_after_allocations),
    nativeReturn=detect_traps_far_return, statusCalls=n["status_calls"].copy(),
    userCalls=n["user_calls"].copy())
detect_traps_far_trace["resultSha256"] = hashlib.sha256(json.dumps(detect_traps_far_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

# Exercise the generated C2 Detect Traps potion against the same near/far native trap set.
detect_traps_potion_handle = create_level_two_potion(8, "0108e80300000000540211005f100000010000000000", kind=1)
detect_traps_potion_player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
detect_traps_potion_player_pointer, detect_traps_potion_player_length = heap[detect_traps_potion_player]
detect_traps_potion_player_record = bytearray(cpu.mem_read(data_base + detect_traps_potion_player_pointer, detect_traps_potion_player_length))
detect_traps_potion_bag = struct.unpack_from("<H", detect_traps_potion_player_record, 43 + 13 * 5)[0]
detect_traps_potion_bag_pointer, detect_traps_potion_bag_length = heap[detect_traps_potion_bag]
detect_traps_potion_bag_record = bytearray(cpu.mem_read(data_base + detect_traps_potion_bag_pointer, detect_traps_potion_bag_length))
assert struct.unpack_from("<HH", detect_traps_potion_bag_record, 36) == (0, 1)
struct.pack_into("<HH", detect_traps_potion_bag_record, 36, 1, 1)
struct.pack_into("<H", detect_traps_potion_bag_record, 43, detect_traps_potion_handle)
struct.pack_into("<H", detect_traps_potion_player_record, 0x3F, detect_traps_potion_bag)
cpu.mem_write(data_base + detect_traps_potion_bag_pointer, bytes(detect_traps_potion_bag_record))
cpu.mem_write(data_base + detect_traps_potion_player_pointer, bytes(detect_traps_potion_player_record))
for x, y, tile in trap_cells:
    cell = 0x0CF2 + (y * 64 + x) * 3
    cpu.mem_write(data_base + cell, bytes([tile, cpu.mem_read(data_base + cell + 1, 1)[0] | 0x10, cpu.mem_read(data_base + cell + 2, 1)[0]]))
detect_traps_potion_before_data = bytes(cpu.mem_read(data_base, 0x10000))
detect_traps_potion_before_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex()) for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
detect_traps_potion_return = call(10, 0x1538, [15])
detect_traps_potion_after_data = bytes(cpu.mem_read(data_base, 0x10000))
detect_traps_potion_after_allocations = [dict(handle=handle, length=length,
    hex=bytes(cpu.mem_read(data_base + pointer, length)).hex()) for handle, (pointer, length) in sorted(heap.items())]
detect_traps_potion_trace = dict(
    name="generated-detect-traps-potion-near-and-far",
    setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
               factorySubtype=8, factoryKind=1, factoryLevel=0, itemHandle=detect_traps_potion_handle,
               useSlot=15, activeContainerOffset=0x3F, trapCells=trap_cells,
               useSlice=instruction_slice(10, 0x1538, 590),
               effectSlice=instruction_slice(13, 0x070A, 1984),
               trapScanSlice=instruction_slice(18, 0x1036, 218),
               distanceSlice=instruction_slice(8, 0x1176, 53),
               categorySlice=instruction_slice(17, 0x2290, 37),
               knowledgeSlice=instruction_slice(10, 0x196C, 141),
               queueSlice=instruction_slice(13, 0x0000, 1737)),
    before=dict(dataSegment=detect_traps_potion_before_data.hex(), allocations=detect_traps_potion_before_allocations),
    after=dict(dataSegment=detect_traps_potion_after_data.hex(), allocations=detect_traps_potion_after_allocations),
    nativeReturn=detect_traps_potion_return, statusCalls=n["status_calls"].copy(),
    userCalls=n["user_calls"].copy())
detect_traps_potion_trace["resultSha256"] = hashlib.sha256(json.dumps(detect_traps_potion_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

def capture_map_scroll(subtype, expected_hex, name, position=None):
    handle = create_level_two_potion(subtype, expected_hex, kind=2)
    player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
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
    if position is not None:
        x, y = position
        cpu.mem_write(data_base + 0x4E22, bytes((y, x)))
    before_data = bytes(cpu.mem_read(data_base, 0x10000))
    before_allocations = [dict(handle=h, length=length,
                               hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                         for h, (pointer, length) in sorted(heap.items())]
    n["status_calls"].clear(); n["user_calls"].clear()
    native_return = call(10, 0x1538, [15])
    after_data = bytes(cpu.mem_read(data_base, 0x10000))
    after_allocations = [dict(handle=h, length=length,
                              hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                         for h, (pointer, length) in sorted(heap.items())]
    assert native_return == 1 and len(n["status_calls"]) == 1, (native_return, n["status_calls"])
    assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 100
    assert after_data[0x4FCA:0x4FCE] == before_data[0x4FCA:0x4FCE]
    assert handle not in {entry["handle"] for entry in after_allocations}
    assert struct.unpack_from("<H", {entry["handle"]: bytes.fromhex(entry["hex"]) for entry in after_allocations}[bag], 36)[0] == 0
    result = dict(
        name=name,
        setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
                   factorySubtype=subtype, factoryKind=2, factoryLevel=0, itemHandle=handle,
                   playerPosition=list(position) if position is not None else None,
                   useSlot=15, activeContainerOffset=0x3F,
                   useSlice=instruction_slice(10, 0x1538, 590),
                   effectSlice=instruction_slice(13, 0x070A, 1984),
                   mapRevealSlice=instruction_slice(18, 0x2E56, 184),
                   knowledgeSlice=instruction_slice(10, 0x196C, 141),
                   queueSlice=instruction_slice(13, 0x0000, 1737)),
        before=dict(dataSegment=before_data.hex(), allocations=before_allocations),
        after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
        nativeReturn=native_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
    result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    return result

map_quadrant_traces = [
    capture_map_scroll(18, "0212080700000000540211003a100000010000000000",
                       f"generated-map-quadrant-scroll-{x}-{y}", (x, y))
    for x, y in ((11, 11), (12, 11), (11, 12), (12, 12))
]
map_level_trace = capture_map_scroll(38, "0226c40900000000540211003a100000020000000000", "generated-map-level-scroll")

def capture_spell_learning_book(already_known):
    handle = create_level_two_potion(1, "02019001000000005402110068100000010000000000", kind=2)
    if already_known:
        cpu.mem_write(data_base + 0x558 + 12 + 4, b"\x01")
        cpu.mem_write(data_base + 0x73A, struct.pack("<h", 1))
        cpu.mem_write(data_base + 0x738, struct.pack("<H", 1))
    player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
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
    before_data = bytes(cpu.mem_read(data_base, 0x10000))
    before_allocations = [dict(handle=h, length=length,
                               hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                         for h, (pointer, length) in sorted(heap.items())]
    n["status_calls"].clear(); n["user_calls"].clear()
    menu_refresh_address = segments[18]["address"] + 0x1E5C
    saved_menu_entry = bytes(cpu.mem_read(menu_refresh_address, 1))
    cpu.mem_write(menu_refresh_address, b"\xc3")
    try:
        native_return = call(10, 0x1538, [15])
    finally:
        cpu.mem_write(menu_refresh_address, saved_menu_entry)
    after_data = bytes(cpu.mem_read(data_base, 0x10000))
    after_allocations = [dict(handle=h, length=length,
                              hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                         for h, (pointer, length) in sorted(heap.items())]
    assert native_return == 1 and len(n["status_calls"]) == 1, (native_return, n["status_calls"])
    assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 100
    assert after_data[0x4FCA:0x4FCE] == before_data[0x4FCA:0x4FCE]
    assert handle not in {entry["handle"] for entry in after_allocations}
    trace = dict(
        name="generated-spell-learning-book-known" if already_known else "generated-spell-learning-book",
        setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
                   factorySubtype=1, factoryKind=2, factoryLevel=0, itemHandle=handle, spellIndex=1,
                   alreadyKnown=already_known, useSlot=15, activeContainerOffset=0x3F,
                   useSlice=instruction_slice(10, 0x1538, 590),
                   spellLearnSlice=instruction_slice(18, 0x0000, 225),
                   spellMenuSlice=instruction_slice(18, 0x1E5C, 310),
                   knowledgeSlice=instruction_slice(10, 0x196C, 141),
                   queueSlice=instruction_slice(13, 0x0000, 1737)),
        before=dict(dataSegment=before_data.hex(), allocations=before_allocations),
        after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
        nativeReturn=native_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy(),
        presentationShim="1090:1e5c native menu refresh replaced by near RET; learned slots and spell table remain native")
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    return trace

spell_learning_trace = capture_spell_learning_book(False)
spell_learning_known_trace = capture_spell_learning_book(True)

def capture_levitation_item(subtype, kind, expected_hex, name, duration, active=False):
    handle = create_level_two_potion(subtype, expected_hex, kind)
    player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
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
    if active:
        cpu.mem_write(data_base + 0x4A34, struct.pack("<H", 1))
        cpu.mem_write(data_base + 0x4F1E, struct.pack("<HHHHH", 7, 62, 0xFFFF, 0, 0))
    before_data = bytes(cpu.mem_read(data_base, 0x10000))
    before_allocations = [dict(handle=h, length=length,
                               hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                         for h, (pointer, length) in sorted(heap.items())]
    n["status_calls"].clear(); n["user_calls"].clear()
    native_return = call(10, 0x1538, [15])
    after_data = bytes(cpu.mem_read(data_base, 0x10000))
    after_allocations = [dict(handle=h, length=length,
                              hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                         for h, (pointer, length) in sorted(heap.items())]
    after_by_handle = {allocation["handle"]: bytes.fromhex(allocation["hex"])
                       for allocation in after_allocations}
    expected_status = [] if active else [[1 if kind == 1 else 0, "You float into the air!"]]
    assert native_return == 1 and n["status_calls"] == expected_status, (name, native_return, n["status_calls"])
    if active:
        assert struct.unpack_from("<H", after_data, 0x4A34)[0] == 2
        assert after_data[0x4F1E:0x4F28] == before_data[0x4F1E:0x4F28]
    assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 100
    assert after_data[0x4FCA:0x4FCE] == before_data[0x4FCA:0x4FCE]
    assert handle not in after_by_handle
    trace = dict(
        name=name,
        setup=dict(level=2, factorySlice=instruction_slice(10, 0x07C0, 615), factoryMode=64,
                   factorySubtype=subtype, factoryKind=kind, factoryLevel=0, itemHandle=handle,
                   duration=duration, activeEffect=active, useSlot=15, activeContainerOffset=0x3F,
                   useSlice=instruction_slice(10, 0x1538, 590),
                   effectSlice=instruction_slice(13, 0x070A, 1984),
                   knowledgeSlice=instruction_slice(10, 0x196C, 141),
                   queueSlice=instruction_slice(13, 0x0000, 1737)),
        before=dict(dataSegment=before_data.hex(), allocations=before_allocations),
        after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
        nativeReturn=native_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    return trace

levitation_traces = [
    capture_levitation_item(1, 1, "0101900100000000540232003e907800ffff000000003e10000001000000000000000000000000000000",
                            "generated-levitation-potion", 30),
    capture_levitation_item(11, 2, "020b90010000000054021100691000000b0000000000",
                            "generated-levitation-scroll", 15)]
active_levitation_trace = capture_levitation_item(
    1, 1, "0101900100000000540232003e907800ffff000000003e10000001000000000000000000000000000000",
    "generated-levitation-potion-active", 30, active=True)

poison_handle = create_level_two_potion(11, "010bdc05000000005402110078100000010000000000")
player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
player_pointer, player_length = heap[player]
player_record = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
bag = struct.unpack_from("<H", player_record, 43 + 13 * 5)[0]
bag_pointer, bag_length = heap[bag]
bag_record = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
count, capacity = struct.unpack_from("<HH", bag_record, 36)
assert (count, capacity) == (0, 1)
struct.pack_into("<HH", bag_record, 36, 1, 1)
struct.pack_into("<H", bag_record, 43, poison_handle)
struct.pack_into("<H", player_record, 0x3F, bag)
cpu.mem_write(data_base + bag_pointer, bytes(bag_record))
cpu.mem_write(data_base + player_pointer, bytes(player_record))
poison_queue_handles = []
for pointer_offset in (0x40C, 0x40E):
    queue_handle, queue_pointer = allocator["next_handle"], allocator["next_pointer"]
    queue_record = struct.pack("<HHHHHHHHHHHH", 2, 2, 500, 32, 0, 0, 0, 900, 32, 0, 0, 0)
    assert queue_pointer + len(queue_record) <= 0x10000
    allocator["next_handle"] += 2
    allocator["next_pointer"] += (len(queue_record) + 15) & ~15
    heap[queue_handle] = (queue_pointer, len(queue_record))
    cpu.mem_write(data_base + queue_handle, struct.pack("<H", queue_pointer))
    cpu.mem_write(data_base + queue_pointer, queue_record)
    cpu.mem_write(data_base + pointer_offset, struct.pack("<H", queue_handle))
    poison_queue_handles.append(queue_handle)
before_data = bytes(cpu.mem_read(data_base, 0x10000))
before_allocations = [dict(handle=handle, length=length,
                           hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                      for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
poison_return = call(10, 0x1538, [15])
after_data = bytes(cpu.mem_read(data_base, 0x10000))
after_allocations = [dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())]
after_by_handle = {allocation["handle"]: bytes.fromhex(allocation["hex"]) for allocation in after_allocations}
assert poison_return == 1 and n["status_calls"] == [[1, "Your body feels purged of toxins"]]
assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 100
assert poison_handle not in after_by_handle and struct.unpack_from("<H", after_by_handle[bag], 36)[0] == count
assert struct.unpack_from("<HH", after_data, 0x40C) == (0, 0)
assert all(handle not in after_by_handle for handle in poison_queue_handles)
poison_trace = dict(
    name="generated-neutralize-poison-potion",
    setup=dict(level=2, seed=1, factoryMode=64, factorySubtype=11, factoryKind=1,
               itemHandle=poison_handle, useSlot=15, activeContainerOffset=0x3F, poisonQueueHandles=poison_queue_handles,
               factorySlice=instruction_slice(10, 0x07C0, 615),
               useSlice=instruction_slice(10, 0x1538, 590),
               effectSlice=instruction_slice(13, 0x070A, 1984),
               queueSlice=instruction_slice(13, 0x04EC, 232)),
    before=dict(dataSegment=before_data.hex(), allocations=before_allocations),
    after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
    nativeReturn=poison_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
poison_trace["resultSha256"] = hashlib.sha256(json.dumps(poison_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

poison_scroll_handle = create_level_two_potion(15, "020fdc05000000005402110078100000000000000000", kind=2)
player = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
player_pointer, player_length = heap[player]
player_record = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
bag = struct.unpack_from("<H", player_record, 43 + 13 * 5)[0]
bag_pointer, bag_length = heap[bag]
bag_record = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
assert struct.unpack_from("<HH", bag_record, 36) == (0, 1)
struct.pack_into("<HH", bag_record, 36, 1, 1)
struct.pack_into("<H", bag_record, 43, poison_scroll_handle)
struct.pack_into("<H", player_record, 0x3F, bag)
cpu.mem_write(data_base + bag_pointer, bytes(bag_record))
cpu.mem_write(data_base + player_pointer, bytes(player_record))
before_data = bytes(cpu.mem_read(data_base, 0x10000))
before_allocations = [dict(handle=handle, length=length,
                           hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                      for handle, (pointer, length) in sorted(heap.items())]
n["status_calls"].clear()
n["user_calls"].clear()
poison_scroll_return = call(10, 0x1538, [15])
after_data = bytes(cpu.mem_read(data_base, 0x10000))
after_allocations = [dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())]
after_by_handle = {allocation["handle"]: bytes.fromhex(allocation["hex"]) for allocation in after_allocations}
assert poison_scroll_return == 1 and n["status_calls"] == [[1, "Your body feels purged of toxins"]]
assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + 100
assert poison_scroll_handle not in after_by_handle and struct.unpack_from("<H", after_by_handle[bag], 36)[0] == 0
poison_scroll_trace = dict(
    name="generated-neutralize-poison-scroll",
    setup=dict(level=2, seed=1, factoryMode=64, factorySubtype=15, factoryKind=2,
               itemHandle=poison_scroll_handle, useSlot=15, activeContainerOffset=0x3F,
               factorySlice=instruction_slice(10, 0x07C0, 615),
               useSlice=instruction_slice(10, 0x1538, 590),
               effectSlice=instruction_slice(13, 0x070A, 1984),
               queueSlice=instruction_slice(13, 0x04EC, 232)),
    before=dict(dataSegment=before_data.hex(), allocations=before_allocations),
    after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
    nativeReturn=poison_scroll_return, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
poison_scroll_trace["resultSha256"] = hashlib.sha256(json.dumps(poison_scroll_trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()

def capture_day_effect_expiry(source_trace, effect_type, counter_offset, end_message, name):
    data = bytearray.fromhex(source_trace["after"]["dataSegment"])
    struct.pack_into("<H", data, counter_offset, 1)
    struct.pack_into("<HHHHH", data, 0x4F1E, 1, effect_type, 0xFFFF, 0, 0)
    data[0x4D5C:0x4D5F] = bytes((11, 4, 9))
    struct.pack_into("<H", data, 0x4FD2, 0)
    cpu.mem_write(data_base, bytes(data))
    heap.clear()
    before = bytes(cpu.mem_read(data_base, 0x10000))
    n["status_calls"].clear(); n["user_calls"].clear()
    result = call(8, 0x0BB6, [0, 1])
    after = bytes(cpu.mem_read(data_base, 0x10000))
    assert result == 1 and n["status_calls"] == [[1, end_message]], (name, result, n["status_calls"])
    assert struct.unpack_from("<H", after, counter_offset)[0] == 0
    assert struct.unpack_from("<H", after, 0x4F1E)[0] == 0
    captured = dict(
        setup=dict(level=2, days=1, initialCalendar=[2, 11, 4, 9], initialRemaining=1,
                   initialType=effect_type, initialParameter=0xFFFF, actorSchedulerDisabled=True,
                   calendarSlice=instruction_slice(8, 0x0BB6, 922),
                   timerSlice=instruction_slice(13, 0x02E4, 78),
                   dispatcherSlice=instruction_slice(13, 0x0332, 173),
                   effectSlice=instruction_slice(13, 0x070A, 1984),
                   counterSlice=instruction_slice(13, 0x1372, 228)),
        before=dict(dataSegment=before.hex()), after=dict(dataSegment=after.hex()),
        nativeReturn=result, statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
    captured["resultSha256"] = hashlib.sha256(
        json.dumps(captured, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    return captured

levitation_expiry = capture_day_effect_expiry(
    levitation_traces[0], 62, 0x4A34, "You float gently to the ground", "levitation")
detect_monsters_expiry = capture_day_effect_expiry(
    trace, 93, 0x4A48, "You can no longer sense monsters", "detect-monsters")

root = dict(sourceSha256=SOURCE_HASH, traces=[trace, no_wake_trace, no_effect_trace, water_trace, object_trace, *mana_traces, *heal_traces, scroll_trace, phase_door_trace, detect_objects_scroll_trace, detect_traps_scroll_trace, detect_traps_far_trace, detect_traps_potion_trace, *major_heal_traces, *map_quadrant_traces, map_level_trace, spell_learning_trace, spell_learning_known_trace, *levitation_traces, poison_trace, poison_scroll_trace, teleport_scroll_trace, teleport_cancel_trace, teleport_target_trace, active_levitation_trace])
root["levitationExpiry"] = levitation_expiry
root["detectMonstersExpiry"] = detect_monsters_expiry
root["resultSha256"] = hashlib.sha256(json.dumps(root, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.parent.mkdir(parents=True, exist_ok=True)
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(root, output, separators=(",", ":"))
print(json.dumps(dict(output=str(OUTPUT), resultSha256=root["resultSha256"], statusCalls=trace["statusCalls"],
                      beforeRecords=len(before_allocations), afterRecords=len(after_allocations))))
