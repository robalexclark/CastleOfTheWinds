"""Execute the original C2 equipment-list activation and removal callbacks."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-equipment-callbacks-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

assert hashlib.sha256(native["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments = native["cpu"], native["heap"], native["segments"]
data_base = native["DATA_BASE"]
base_data = bytes(native["level_two_data"])
allocator = native["hook"].__globals__
cpu.mem_write(data_base, base_data)
heap.clear()
base_records = {}
for allocation in native["level_two_allocations"]:
    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer, length = native["level_two_heap"][handle]
    assert length == len(raw)
    heap[handle] = (pointer, length)
    base_records[handle] = raw
    cpu.mem_write(data_base + pointer, raw)
base_heap = heap.copy()

item_handle = max(heap) + 2
item = bytearray(62)
item[0], item[8], item[9], item[10] = 6, 3, 1, 5
struct.pack_into("<HHHHH", item, 12, 0x0C0D, 0x0004, 3, 1, 4)
struct.pack_into("<HHHHH", item, 22, 0x0C0E, 0x000C, 0x0048, 0x1234, 0xABCD)
struct.pack_into("<HHHHH", item, 32, 0x0C38, 0x0004, 5, 0, 0)
struct.pack_into("<HHHHH", item, 42, 0x0C01, 0x0004, 5, 0, 0)
struct.pack_into("<HHHHH", item, 52, 0x0C02, 0x0004, 7, 0, 0)
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(item) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(item))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(item))

def ret(pop_bytes, ax=0):
    sp = cpu.reg_read(UC_X86_REG_SP)
    ip, cs = struct.unpack("<HH", cpu.mem_read(data_base + sp, 4))
    cpu.reg_write(UC_X86_REG_AX, ax)
    cpu.reg_write(UC_X86_REG_SP, sp + 4 + pop_bytes)
    cpu.reg_write(UC_X86_REG_CS, cs)
    cpu.reg_write(UC_X86_REG_IP, ip)


def local_memory_hook(uc, address, size, user):
    cs, ip = uc.reg_read(UC_X86_REG_CS), uc.reg_read(UC_X86_REG_IP)
    if (cs, ip) == (0x32F0, 0x0014):
        sp = uc.reg_read(UC_X86_REG_SP)
        handle = struct.unpack("<H", uc.mem_read(data_base + sp + 4, 2))[0]
        assert handle in heap, ("LOCALLOCK unknown handle", hex(handle))
        ret(2, heap[handle][0])
    elif (cs, ip) == (0x32F0, 0x0018):
        ret(2, 1)


cpu.hook_add(UC_HOOK_CODE, local_memory_hook)


def call(offset, slot=2, stack=0xA000):
    cpu.mem_write(data_base + stack, struct.pack("<HHHH", 0xFFF0, 0xD000, slot, item_handle))
    for register, value in ((UC_X86_REG_CS, segments[10]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xB000), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[10]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) == (
        0xD000, 0xFFF0, stack + 8)


def call_segment(segment_index, offset, arguments, stack=0xA000):
    cpu.mem_write(data_base + stack, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment_index]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xB000), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) == (
        0xD000, 0xFFF0, stack + 4 + len(arguments) * 2)
    return cpu.reg_read(UC_X86_REG_AX)


def state(messages=()):
    return dict(attack=bytes(cpu.mem_read(data_base + 0x0090, 6)).hex(),
                trait=bytes(cpu.mem_read(data_base + 0x4E14, 2)).hex(),
                hitModifier=bytes(cpu.mem_read(data_base + 0x4E16, 2)).hex(),
                damageModifier=bytes(cpu.mem_read(data_base + 0x4E18, 2)).hex(),
                conditionalCount=bytes(cpu.mem_read(data_base + 0x4E2C, 2)).hex(),
                conditionalRows=bytes(cpu.mem_read(data_base + 0x4E76, 24)).hex(),
                resistances=bytes(cpu.mem_read(data_base + 0x4A1E, 6)).hex(),
                monsterSense=bytes(cpu.mem_read(data_base + 0x4A48, 2)).hex(),
                messages=[entry[1] for entry in messages],
                item=bytes(cpu.mem_read(data_base + item_pointer, len(item))).hex())


def reset_heap():
    cpu.mem_write(data_base, base_data)
    heap.clear()
    heap.update(base_heap)
    for handle, raw in base_records.items():
        pointer = base_heap[handle][0]
        cpu.mem_write(data_base + pointer, raw)


for offset, length in ((0x0090, 6), (0x4E14, 2), (0x4E16, 2), (0x4E18, 2), (0x4E2C, 2), (0x4E76, 24)):
    cpu.mem_write(data_base + offset, bytes(length))
before = state()
call(0x1362)
equipped = state()
call(0x1438)
unequipped = state()
synthetic_item_hex = bytes(item).hex()
synthetic_callbacks = dict(before=before, equipped=equipped, unequipped=unequipped)

factory_path = EVIDENCE / "episode-2-random-item-factories-oracle.json.gz"
with gzip.open(factory_path, "rt") as factory_file:
    factory_cases = json.load(factory_file)["cases"]
factory_rings = {case["subtype"]: case["record"] for case in factory_cases
                 if case["kind"] == 9 and case["subtype"] in (5, 6, 7, 8)}
assert set(factory_rings) == {5, 6, 7, 8}
ring_callbacks = {}
for subtype, raw_hex in factory_rings.items():
    reset_heap()
    item = bytearray.fromhex(raw_hex)
    item_handle = max(heap) + 2
    item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                        if all(candidate + len(item) <= pointer or pointer + length <= candidate
                               for pointer, length in heap.values()))
    heap[item_handle] = (item_pointer, len(item))
    cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
    cpu.mem_write(data_base + item_pointer, bytes(item))
    for offset, length in ((0x0090, 6), (0x4E14, 2), (0x4E16, 2), (0x4E18, 2), (0x4E2C, 2), (0x4E76, 24)):
        cpu.mem_write(data_base + offset, bytes(length))
    message_start = len(native["status_calls"])
    call(0x1362, slot=3)
    equipped = state(native["status_calls"][message_start:])
    message_start = len(native["status_calls"])
    call(0x1438, slot=3)
    ring_callbacks[str(subtype)] = dict(itemHex=bytes(item).hex(), equipped=equipped,
                                        unequipped=state(native["status_calls"][message_start:]))

reset_heap()
scheduled_item = bytearray(32)
scheduled_item[0], scheduled_item[8], scheduled_item[10] = 9, 3, 1
struct.pack_into("<HHHHH", scheduled_item, 12, 0x8C23, 400, 0xFFFF, 0, 0)
item_handle = max(heap) + 2
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(scheduled_item) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(scheduled_item))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(scheduled_item))
cpu.mem_write(data_base + 0x4F1E, bytes(10))
cpu.mem_write(data_base + 0x4DEC, bytes(2))
call(0x1362, slot=3)
scheduled_effect = dict(
    itemHex=bytes(scheduled_item).hex(),
    equippedCurrent=bytes(cpu.mem_read(data_base + 0x4F1E, 10)).hex(),
    pendingHandle=struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0])
cpu.mem_write(data_base + 0x4F1E, bytes(10))
call(0x1438, slot=3)
scheduled_effect["unequippedCurrent"] = bytes(cpu.mem_read(data_base + 0x4F1E, 10)).hex()

reset_heap()
allocator["next_handle"], allocator["next_pointer"] = (
    native["level_two_next_handle"], native["level_two_next_pointer"])
cpu.mem_write(data_base + 0x4F1E, struct.pack("<HHHHH", 400, 35, 0xFFFF, 0, 0))
struct.pack_into("<H", scheduled_item, 14, 600)
item_handle = allocator["next_handle"] + 2
allocator["next_handle"] = item_handle + 2
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(scheduled_item) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(scheduled_item))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(scheduled_item))
cpu.mem_write(data_base + 0x4DEC, bytes(2))
call(0x1362, slot=3)
pending_handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0]
pending_effect = dict(
    itemHex=bytes(scheduled_item).hex(),
    current=bytes(cpu.mem_read(data_base + 0x4F1E, 10)).hex(),
    handle=pending_handle,
    allocation=bytes(cpu.mem_read(data_base + heap[pending_handle][0], heap[pending_handle][1])).hex())
assert pending_handle in heap and pending_effect["current"] == "96002300ffff00000000"
assert pending_effect["allocation"] == "01000100fa002300ffff00000000"

reset_heap()
day_ring = bytearray(12)
day_ring[0], day_ring[8] = 9, 3
item_handle = max(heap) + 2
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(day_ring) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(day_ring))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(day_ring))
cpu.mem_write(data_base + 0x4D5B, bytes((5, 11, 0, 0)))
cpu.mem_write(data_base + 0x4F1E, struct.pack("<HHHHH", 1, 35, 0xFFFF, 0, 0))
cpu.mem_write(data_base + 0x4A1E, struct.pack("<H", 1))
cpu.mem_write(data_base + 0x4FD2, bytes(2))
call(0x1362, slot=3)
before_day_expiry = bytes(cpu.mem_read(data_base, 0x5000)).hex()
native["status_calls"].clear()
day_expiry_return = call_segment(8, 0x0BB6, [0, 100])
after_day_expiry = bytes(cpu.mem_read(data_base, 0x5000)).hex()
day_expiry = dict(itemHex=bytes(day_ring).hex(), elapsed=100, before=before_day_expiry,
                  after=after_day_expiry, nativeReturn=day_expiry_return,
                  statusCalls=native["status_calls"].copy())
assert cpu.mem_read(data_base + 0x4D5B, 1)[0] == 6
assert bytes(cpu.mem_read(data_base + 0x4F1E, 10)).hex() == "00002300ffff00000000"
assert struct.unpack("<H", cpu.mem_read(data_base + 0x4A1E, 2))[0] == 0
assert native["status_calls"] == [[1, "You feel less resistant to Fire!"]], native["status_calls"]

pending_day_expiries = []
for kind, parameter, counter_offset, counter in (*((kind, 0xFFFF, 0x4A1E + 2 * (kind - 35), 2)
                                                    for kind in range(35, 46)),
                                                  (3, 0xFFFA, 0x4E14, 12),
                                                  (62, 0xFFFF, 0x4A34, 2), (93, 0xFFFF, 0x4A48, 2)):
    for current_days, delay in ((2, 1), (1, 1), (1, 0)):
        reset_heap()
        allocator["next_handle"], allocator["next_pointer"] = (
            native["level_two_next_handle"], native["level_two_next_pointer"])
        item_handle = allocator["next_handle"] + 2
        allocator["next_handle"] = item_handle + 2
        queued_ring = bytearray(32)
        queued_ring[0], queued_ring[8], queued_ring[10] = 9, 3, 1
        struct.pack_into("<HHHHH", queued_ring, 12, 0x8C00 | kind, (current_days + delay) * 4, parameter, 0, 0)
        item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                            if all(candidate + len(queued_ring) <= pointer or pointer + length <= candidate
                                   for pointer, length in heap.values()))
        heap[item_handle] = (item_pointer, len(queued_ring))
        cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
        cpu.mem_write(data_base + item_pointer, bytes(queued_ring))
        cpu.mem_write(data_base + 0x4D5B, bytes((5, 11, 0, 0)))
        cpu.mem_write(data_base + 0x4F1E, struct.pack("<HHHHH", current_days, kind, parameter, 0, 0))
        cpu.mem_write(data_base + counter_offset, struct.pack("<H", counter))
        cpu.mem_write(data_base + 0x4FD2, bytes(2))
        cpu.mem_write(data_base + 0x4DEC, bytes(2))
        call(0x1362, slot=3)
        handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0]
        queued = bytes(cpu.mem_read(data_base + heap[handle][0], heap[handle][1])).hex()
        before = bytes(cpu.mem_read(data_base, 0x5000)).hex()
        native["status_calls"].clear()
        native_return = call_segment(8, 0x0BB6, [0, 100])
        after = bytes(cpu.mem_read(data_base, 0x5000)).hex()
        remaining_handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0]
        pending_day_expiries.append(dict(kind=kind, counterOffset=counter_offset, currentDays=current_days, delay=delay, elapsed=100, itemHex=bytes(queued_ring).hex(),
                                         before=before, after=after, queue=queued, handle=handle,
                                         remainingHandle=remaining_handle, nativeReturn=native_return,
                                         statusCalls=native["status_calls"].copy()))
        assert (remaining_handle != 0) == (current_days > 1)
        assert (handle in heap) == (remaining_handle != 0)
        expired = 0 if current_days > 1 else 1 + (delay == 0)
        assert struct.unpack("<H", cpu.mem_read(data_base + 0x4F1E, 2))[0] == (current_days - 1 if current_days > 1 else delay)
        assert struct.unpack("<H", cpu.mem_read(data_base + counter_offset, 2))[0] == counter - expired * (6 if kind == 3 else 1)
        expected_messages = {35: ["You feel less resistant to Fire!"] * expired,
                             36: ["You feel less resistant to Cold!"] * expired,
                             37: ["You feel less resistant to Lightning!"] * expired,
                             38: ["You feel less resistant to Acid!"] * expired,
                             39: ["You feel less resistant to Fear!"] * expired,
                             40: ["You feel less resistant to Drain Life!"] * expired,
                             41: ["You feel less resistant to Confusion!"] * expired,
                             42: [], 43: [], 44: [], 45: [],
                             3: ["You feel less protected!"] * expired,
                             62: ["You float gently to the ground"] if expired == 2 else [],
                             93: ["You can no longer sense monsters"] if expired == 2 else []}[kind]
        assert native["status_calls"] == [[1, message] for message in expected_messages], (kind, native["status_calls"])

# The species-zero Slow callback is type64/ffce. Verify expiry while a separately
# scheduled Fire resistance is promoted from the native pending list.
reset_heap()
allocator["next_handle"], allocator["next_pointer"] = native["level_two_next_handle"], native["level_two_next_pointer"]
queued_ring = bytearray(32)
queued_ring[0], queued_ring[8], queued_ring[10] = 9, 3, 1
struct.pack_into("<HHHHH", queued_ring, 12, 0x8C23, 8, 0xFFFF, 0, 0)
item_handle = allocator["next_handle"] + 2
allocator["next_handle"] = item_handle + 2
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(queued_ring) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(queued_ring))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(queued_ring))
cpu.mem_write(data_base + 0x4D5B, bytes((5, 11, 0, 0)))
cpu.mem_write(data_base + 0x4E1C, struct.pack("<H", 100))
cpu.mem_write(data_base + 0x4F1E, struct.pack("<HHHHH", 1, 64, 0xFFCE, 0, 0))
cpu.mem_write(data_base + 0x4FD2, bytes(2))
cpu.mem_write(data_base + 0x4DEC, bytes(2))
call(0x1362, slot=3)
handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0]
queued = bytes(cpu.mem_read(data_base + heap[handle][0], heap[handle][1])).hex()
before = bytes(cpu.mem_read(data_base, 0x5000)).hex()
native["status_calls"].clear()
native_return = call_segment(8, 0x0BB6, [0, 100])
after = bytes(cpu.mem_read(data_base, 0x5000)).hex()
remaining_handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0]
slow_pending_expiry = dict(kind=64, currentDays=1, delay=1, elapsed=100, itemHex=bytes(queued_ring).hex(),
                           before=before, after=after, queue=queued, handle=handle,
                           remainingHandle=remaining_handle, nativeReturn=native_return,
                           statusCalls=native["status_calls"].copy())
assert native_return == 1 and remaining_handle == 0 and handle not in heap
assert bytes(cpu.mem_read(data_base + 0x4F1E, 10)).hex() == "01002300ffff00000000"
assert struct.unpack("<H", cpu.mem_read(data_base + 0x4E1C, 2))[0] == 50
assert native["status_calls"] == [[1, "You feel faster"]]
pending_day_expiries.append(slow_pending_expiry)

# The captured C2 Rune expiry state is level two, where its destination selects
# the current floor. Add a queued Fire callback and observe native promotion.
rune_path = EVIDENCE / "episode-2-rune-of-return-spell-oracle.json.gz"
with gzip.open(rune_path, "rt") as rune_file:
    rune_fixture = json.load(rune_file)
rune_data = bytearray.fromhex(rune_fixture["expiry"]["before"]["dataSegment"])
rune_data[0x4FD2:0x4FD4] = bytes(2)
cpu.mem_write(data_base, bytes(rune_data))
heap.clear()
for allocation in rune_fixture["expiry"]["before"]["allocations"]:
    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", rune_data, handle)[0]
    heap[handle] = (pointer, len(raw))
    cpu.mem_write(data_base + pointer, raw)
allocator["next_handle"] = max(heap) + 2
queued_ring = bytearray(32)
queued_ring[0], queued_ring[8], queued_ring[10] = 9, 3, 1
struct.pack_into("<HHHHH", queued_ring, 12, 0x8C23, 8, 0xFFFF, 0, 0)
item_handle = allocator["next_handle"]
allocator["next_handle"] += 2
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(queued_ring) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(queued_ring))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(queued_ring))
allocator["next_pointer"] = next(candidate for candidate in range(0xC000, 0xF000, 16)
                                 if all(candidate + 16 <= pointer or pointer + length <= candidate
                                        for pointer, length in heap.values()))
item = queued_ring
call(0x1362, slot=3, stack=0xFFF0)
rune_queue_handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0]
rune_queued = bytes(cpu.mem_read(data_base + heap[rune_queue_handle][0], heap[rune_queue_handle][1])).hex()
rune_before = dict(dataSegment=bytes(cpu.mem_read(data_base, 0x10000)).hex(), allocations=[
    dict(handle=handle, hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
    for handle, (pointer, length) in sorted(heap.items())])
native["status_calls"].clear()
rune_return = call_segment(8, 0x0BB6, [0, 100], stack=0xFFF0)
rune_after_data = bytes(cpu.mem_read(data_base, 0x10000))
rune_after_allocations = [dict(handle=handle, hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                          for handle, (pointer, length) in sorted(heap.items())]
assert rune_return == 0 and rune_after_data[0x4F1E:0x4F28].hex() == "01002300ffff00000000"
assert rune_after_data[0x4DEC:0x4DEE] == bytes(2)
assert rune_after_data[0x0410:0x0412] == bytes(2) and rune_after_data[0x023E:0x0240] == bytes(2)
assert native["status_calls"] == [[1, "You feel yourself yanked in a direction you didn't know existed!"]]
rune_pending_expiry = dict(name="rune-current-fire-pending-expiry", kind=127, level=2, elapsed=100,
                           queue=rune_queued, before=rune_before,
                           after=dict(dataSegment=rune_after_data.hex(), allocations=rune_after_allocations),
                           nativeReturn=rune_return, statusCalls=native["status_calls"].copy())

reset_heap()
allocator["next_handle"], allocator["next_pointer"] = native["level_two_next_handle"], native["level_two_next_pointer"]
item_handle = allocator["next_handle"] + 2
allocator["next_handle"] = item_handle + 2
queued_ring = bytearray(32)
queued_ring[0], queued_ring[8], queued_ring[10] = 9, 3, 1
struct.pack_into("<HHHHH", queued_ring, 12, 0x8C5D, 4, 0xFFFF, 0, 0)
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(queued_ring) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(queued_ring))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(queued_ring))
cpu.mem_write(data_base + 0x4D5B, bytes((5, 11, 0, 0)))
cpu.mem_write(data_base + 0x4F1E, struct.pack("<HHHHH", 1, 3, 0xFFFA, 0, 0))
cpu.mem_write(data_base + 0x4E14, struct.pack("<H", 6))
cpu.mem_write(data_base + 0x4A48, struct.pack("<H", 1))
cpu.mem_write(data_base + 0x4FD2, bytes(2))
cpu.mem_write(data_base + 0x4DEC, bytes(2))
call(0x1362, slot=3)
handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0]
queued = bytes(cpu.mem_read(data_base + heap[handle][0], heap[handle][1])).hex()
before = bytes(cpu.mem_read(data_base, 0x5000)).hex()
native["status_calls"].clear()
native_return = call_segment(8, 0x0BB6, [0, 100])
after = bytes(cpu.mem_read(data_base, 0x5000)).hex()
remaining_handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0]
assert remaining_handle == 0 and handle not in heap
assert struct.unpack("<H", cpu.mem_read(data_base + 0x4E14, 2))[0] == 0
assert struct.unpack("<H", cpu.mem_read(data_base + 0x4A48, 2))[0] == 0
assert native["status_calls"] == [[1, "You feel less protected!"], [1, "You can no longer sense monsters"]]
pending_day_expiries.append(dict(kind=93, counterOffsets=[0x4E14, 0x4A48], currentDays=1, delay=0, elapsed=100,
                                 itemHex=bytes(queued_ring).hex(), before=before, after=after, queue=queued,
                                 handle=handle, remainingHandle=remaining_handle, nativeReturn=native_return,
                                 statusCalls=native["status_calls"].copy()))

actor_fixture_path = EVIDENCE / "episode-2-generated-level-generator-oracle.json.gz"
with gzip.open(actor_fixture_path, "rt") as actor_fixture_file:
    actor_world = json.load(actor_fixture_file)
cpu.mem_write(data_base, bytes.fromhex(actor_world["dataSegment"]))
heap.clear()
for allocation in actor_world["allocations"]:
    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", cpu.mem_read(data_base + handle, 2))[0]
    heap[handle] = (pointer, len(raw))
    cpu.mem_write(data_base + pointer, raw)
allocator["next_handle"] = actor_world["allocator"]["nextHandle"]
allocator["next_pointer"] = actor_world["allocator"]["nextPointer"]
queued_ring = bytearray(32)
queued_ring[0], queued_ring[8], queued_ring[10] = 9, 3, 1
struct.pack_into("<HHHHH", queued_ring, 12, 0x8C23, 8, 0xFFFF, 0, 0)
item_handle = allocator["next_handle"]
allocator["next_handle"] += 2
item_pointer = allocator["next_pointer"]
allocator["next_pointer"] += (len(queued_ring) + 15) & ~15
heap[item_handle] = (item_pointer, len(queued_ring))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(queued_ring))
cpu.mem_write(data_base + 0x4D5B, bytes((5, 11, 0, 0)))
cpu.mem_write(data_base + 0x4F1E, struct.pack("<HHHHH", 1, 35, 0xFFFF, 0, 0))
cpu.mem_write(data_base + 0x4A1E, struct.pack("<H", 1))
cpu.mem_write(data_base + 0x4DEC, bytes(2))
actor_dispatches = []
actor_expiry_order = []
def actor_trace(_cpu, address, _size, _user):
    if address == segments[15]["address"] + 0x0ED4:
        actor_dispatches.append(bytes(cpu.mem_read(data_base + 0x4FD2, 2)).hex())
        actor_expiry_order.append("actor")
    elif address == segments[13]["address"] + 0x0332:
        actor_expiry_order.append("expiry")
for address in (segments[15]["address"] + 0x0ED4, segments[13]["address"] + 0x0332):
    cpu.hook_add(UC_HOOK_CODE, actor_trace, begin=address, end=address)
call(0x1362, slot=3)
handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0]
queued = bytes(cpu.mem_read(data_base + heap[handle][0], heap[handle][1])).hex()
before = bytes(cpu.mem_read(data_base, 0x5000)).hex()
native["status_calls"].clear()
native_return = call_segment(8, 0x0BB6, [0, 100])
after = bytes(cpu.mem_read(data_base, 0x5000)).hex()
remaining_handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4DEC, 2))[0]
assert native_return == 1 and actor_dispatches, (native_return, actor_dispatches)
assert actor_expiry_order[-1] == "expiry" and actor_expiry_order.index("actor") < actor_expiry_order.index("expiry"), actor_expiry_order
actor_list_handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4FD2, 2))[0]
actor_list = bytes(cpu.mem_read(data_base + heap[actor_list_handle][0], heap[actor_list_handle][1]))
actor_count = struct.unpack_from("<H", actor_list)[0]
actor_handles = [struct.unpack_from("<H", actor_list, 4 + index * 2)[0] for index in range(actor_count)]
actor_expiry = dict(kind=35, counterOffset=0x4A1E, currentDays=1, delay=1, elapsed=100,
                    itemHex=bytes(queued_ring).hex(), before=before, after=after, queue=queued,
                    handle=handle, remainingHandle=remaining_handle, nativeReturn=native_return,
                    statusCalls=native["status_calls"].copy(), actors=True,
                    actorDispatches=len(actor_dispatches), order=actor_expiry_order.copy(),
                    actorRecords=[dict(handle=actor_handle,
                                       hex=bytes(cpu.mem_read(data_base + heap[actor_handle][0], heap[actor_handle][1])).hex())
                                  for actor_handle in actor_handles],
                    rng=bytes(cpu.mem_read(data_base + 0x4FCA, 4)).hex())

reset_heap()
burden_item = bytearray(22)
burden_item[0], burden_item[8], burden_item[9], burden_item[10] = 5, 3, 1, 1
struct.pack_into("<HHHHH", burden_item, 12, 0x0C39, 0x0004, 1, 0, 0)
item_handle = max(heap) + 2
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(burden_item) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(burden_item))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(burden_item))
item, slot = burden_item, 10
player_handle = struct.unpack("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
player_pointer, player_length = heap[player_handle]
burden_before = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                     player=bytes(cpu.mem_read(data_base + player_pointer, player_length)).hex())
native["status_calls"].clear()
call(0x1362, slot=slot)
burden_equipped = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                       player=bytes(cpu.mem_read(data_base + player_pointer, player_length)).hex(),
                       messages=[entry[1] for entry in native["status_calls"]])
native["status_calls"].clear()
call(0x1438, slot=slot)
burden_unequipped = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                         player=bytes(cpu.mem_read(data_base + player_pointer, player_length)).hex(),
                         messages=[entry[1] for entry in native["status_calls"]])
burden_effect = dict(itemHex=bytes(burden_item).hex(), before=burden_before,
                     equipped=burden_equipped, unequipped=burden_unequipped)

attribute_callbacks = []
for kind, parameters in {4: (-10, -5, 5, 15), 5: (-10, 15), 6: (-10, 5, 10), 7: (-10, -5, 5, 10, 15)}.items():
    for parameter in parameters:
        reset_heap()
        attribute_item = bytearray(22)
        attribute_item[0], attribute_item[8], attribute_item[10] = 5, 3, 1
        struct.pack_into("<HHHHH", attribute_item, 12, 0x0C00 | kind, 4,
                         parameter & 0xFFFF, 8, 0)
        item_handle = max(heap) + 2
        item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                            if all(candidate + len(attribute_item) <= pointer or pointer + length <= candidate
                                   for pointer, length in heap.values()))
        heap[item_handle] = (item_pointer, len(attribute_item))
        cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
        cpu.mem_write(data_base + item_pointer, bytes(attribute_item))
        before = bytes(cpu.mem_read(data_base, 0x5000)).hex()
        native["status_calls"].clear()
        call(0x1362, slot=10)
        equipped = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                        messages=[entry[1] for entry in native["status_calls"]])
        native["status_calls"].clear()
        call(0x1438, slot=10)
        unequipped = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                          messages=[entry[1] for entry in native["status_calls"]])
        attribute_callbacks.append(dict(kind=kind, parameter=parameter,
                                        itemHex=bytes(attribute_item).hex(), before=before,
                                        equipped=equipped, unequipped=unequipped))

mana_item = bytearray(22)
mana_item[0], mana_item[8], mana_item[10] = 5, 3, 1
struct.pack_into("<HHHHH", mana_item, 12, 0x0C0C, 4, 5, 1, 0)
reset_heap()
item_handle = max(heap) + 2
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(mana_item) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(mana_item))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(mana_item))
cpu.mem_write(data_base + 0x4E06, struct.pack("<H", 12))
cpu.mem_write(data_base + 0x4E08, struct.pack("<H", 20))
mana_before = bytes(cpu.mem_read(data_base, 0x5000)).hex()
native["status_calls"].clear()
call(0x1362, slot=10)
mana_equipped = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                     messages=[entry[1] for entry in native["status_calls"]])
native["status_calls"].clear()
call(0x1438, slot=10)
mana_unequipped = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                       messages=[entry[1] for entry in native["status_calls"]])
mana_effect = dict(itemHex=bytes(mana_item).hex(), before=mana_before,
                   equipped=mana_equipped, unequipped=mana_unequipped)

health_item = bytearray(22)
health_item[0], health_item[8], health_item[10] = 5, 3, 1
struct.pack_into("<HHHHH", health_item, 12, 0x0C0A, 4, 5, 5, 0)
reset_heap()
item_handle = max(heap) + 2
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(health_item) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(health_item))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(health_item))
cpu.mem_write(data_base + 0x4E02, struct.pack("<H", 12))
cpu.mem_write(data_base + 0x4E04, struct.pack("<H", 20))
cpu.mem_write(data_base + 0x4E30, struct.pack("<H", 7))
health_before = bytes(cpu.mem_read(data_base, 0x5000)).hex()
native["status_calls"].clear()
call(0x1362, slot=10)
health_equipped = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                       messages=[entry[1] for entry in native["status_calls"]])
native["status_calls"].clear()
call(0x1438, slot=10)
health_unequipped = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                         messages=[entry[1] for entry in native["status_calls"]])
health_effect = dict(itemHex=bytes(health_item).hex(), before=health_before,
                     equipped=health_equipped, unequipped=health_unequipped)

level_item = bytearray(22)
level_item[0], level_item[8], level_item[10] = 5, 3, 1
struct.pack_into("<HHHHH", level_item, 12, 0x0C0B, 4, 5, 0, 0)
reset_heap()
item_handle = max(heap) + 2
item_pointer = next(candidate for candidate in range(0xC000, 0xF000, 16)
                    if all(candidate + len(level_item) <= pointer or pointer + length <= candidate
                           for pointer, length in heap.values()))
heap[item_handle] = (item_pointer, len(level_item))
cpu.mem_write(data_base + item_handle, struct.pack("<H", item_pointer))
cpu.mem_write(data_base + item_pointer, bytes(level_item))
cpu.mem_write(data_base + 0x4E0A, struct.pack("<H", 12))
level_before = bytes(cpu.mem_read(data_base, 0x5000)).hex()
native["status_calls"].clear()
call(0x1362, slot=10)
level_equipped = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                      messages=[entry[1] for entry in native["status_calls"]])
native["status_calls"].clear()
call(0x1438, slot=10)
level_unequipped = dict(data=bytes(cpu.mem_read(data_base, 0x5000)).hex(),
                        messages=[entry[1] for entry in native["status_calls"]])
level_effect = dict(itemHex=bytes(level_item).hex(), before=level_before,
                    equipped=level_equipped, unequipped=level_unequipped)

slices = []
for offset, length in ((0x1362, 0xD6), (0x1438, 0xBC), (0x14F4, 0x40),
                       (0x070A, 0x8FC), (0x1006, 0x50), (0x1058, 0x3A)):
    segment = 10 if offset >= 0x1362 else 13
    raw = segments[segment]["original"][offset:offset + length]
    slices.append(dict(segmentIndex=segment, offset=offset, length=length,
                       sha256=hashlib.sha256(raw).hexdigest()))
raw = segments[13]["original"][:0x1A1]
slices.append(dict(segmentIndex=13, offset=0, length=len(raw), sha256=hashlib.sha256(raw).hexdigest()))
for segment, offset, length in ((8, 0x0BB6, 922), (13, 0x02E4, 78), (13, 0x0332, 173),
                                (13, 0x1372, 0x114), (15, 0x0ED4, 342)):
    raw = segments[segment]["original"][offset:offset + length]
    slices.append(dict(segmentIndex=segment, offset=offset, length=length, sha256=hashlib.sha256(raw).hexdigest()))
result = dict(sourceSha256=SOURCE_HASH, itemHex=synthetic_item_hex,
              callbacks=synthetic_callbacks,
              factoryRingCallbacks=ring_callbacks,
              scheduledEffect=scheduled_effect,
              pendingScheduledEffect=pending_effect,
              equipmentDayExpiry=day_expiry,
              pendingEquipmentDayExpiries=pending_day_expiries,
              runeQueuedExpiry=rune_pending_expiry,
              runeFixtureCompressedSha256=hashlib.sha256(rune_path.read_bytes()).hexdigest(),
              equipmentDayExpiryWithActors=actor_expiry,
              burdenEffect=burden_effect, manaEffect12=mana_effect, healthEffect10=health_effect, levelEffect11=level_effect,
              attributeModifier8Callbacks=attribute_callbacks,
              actorFixtureCompressedSha256=hashlib.sha256(actor_fixture_path.read_bytes()).hexdigest(),
              factoryFixtureCompressedSha256=hashlib.sha256(factory_path.read_bytes()).hexdigest(),
              instructionSlices=slices,
              limitations=["Executes native 1050:1362 and 1050:1438 on synthetic and factory records; the midnight trace calls the native 1040:0bb6 clock scheduler after the equip callback.",
                           "Win16 LocalLock and LocalUnlock are shims; heap contents and effect dispatcher execute natively.",
                           "Drag/drop selection, prompts, curse checks and the full equipment action dispatcher are not exercised.",
                           "The actor case uses the captured level-three generated-floor roster."])
with OUTPUT.open("wb") as raw:
    with gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=0) as output:
        output.write(json.dumps(result, separators=(",", ":")).encode())
print(json.dumps({"output": str(OUTPUT), "compressedSha256": hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                  "callbacks": 2}, indent=2))
