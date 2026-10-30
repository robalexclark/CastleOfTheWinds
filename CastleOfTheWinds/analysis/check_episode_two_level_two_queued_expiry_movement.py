"""Trace level-two movement through actor dispatch and queued Rune expiry."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import (
    UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
    UC_X86_REG_SP, UC_X86_REG_SS,
)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-level-two-queued-expiry-movement-oracle.json.gz"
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
    for path in GENERATED:
        if path in saved:
            path.write_bytes(saved[path])
        else:
            path.unlink(missing_ok=True)

assert hashlib.sha256(native["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments, base = native["cpu"], native["heap"], native["segments"], native["DATA_BASE"]
cpu.mem_write(base, native["level_two_data"])
heap.clear()
heap.update(native["level_two_heap"])
for allocation in native["level_two_allocations"]:
    pointer, length = heap[allocation["handle"]]
    raw = bytes.fromhex(allocation["hex"])
    assert len(raw) == length
    cpu.mem_write(base + pointer, raw)
allocator = native["hook"].__globals__
allocator["next_handle"], allocator["next_pointer"] = (
    native["level_two_next_handle"], native["level_two_next_pointer"])

stop, selector = native["WORLD_STOP"], native["movement_selector"]
order, actor_positions, actor_clocks, expiry_clocks = [], [], [], []

def scheduler_trace(_cpu, address, _size, _user):
    if address == segments[15]["address"] + 0x0ED4:
        order.append("actor")
        actor_positions.append(list(cpu.mem_read(base + 0x4E23, 2)))
        actor_clocks.append(struct.unpack("<I", cpu.mem_read(base + 0x3D0A, 4))[0])
    elif address == segments[13]["address"] + 0x0332:
        order.append("expiry")
        expiry_clocks.append(struct.unpack("<I", cpu.mem_read(base + 0x3D0A, 4))[0])

for segment, offset in ((15, 0x0ED4), (13, 0x0332)):
    cpu.hook_add(UC_HOOK_CODE, scheduler_trace,
                 begin=segments[segment]["address"] + offset,
                 end=segments[segment]["address"] + offset)

def call(segment, offset, arguments, stack, bp=0xF800):
    cpu.mem_write(base + stack, struct.pack("<HH" + "H" * len(arguments), stop, selector, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, bp), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment]["address"] + offset, 0, count=3_000_000)
    return cpu.reg_read(UC_X86_REG_AX)

def snapshot():
    data = bytes(cpu.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length,
                        hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    return dict(dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest(),
                allocations=allocations)

# Reuse the native Ring-produced Fire callback behind Rune, then restore the
# captured active level-two actor roster that the callback-only oracle isolated.
callback_path = EVIDENCE / "episode-2-equipment-callbacks-oracle.json.gz"
assert hashlib.sha256(callback_path.read_bytes()).hexdigest() == "e1782116d1dde7b66f50af9ad7416d208c2c71e7197f40f4d97fcf8aa62bb89f"
with gzip.open(callback_path, "rt") as callback_file:
    callback_fixture = json.load(callback_file)
before = callback_fixture["runeQueuedExpiry"]["before"]
data = bytearray.fromhex(before["dataSegment"])
data[0x4FD2:0x4FD4] = native["level_two_data"][0x4FD2:0x4FD4]
cpu.mem_write(base, bytes(data))
heap.clear()
for allocation in before["allocations"]:
    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer = struct.unpack_from("<H", data, handle)[0]
    heap[handle] = (pointer, len(raw))
    cpu.mem_write(base + pointer, raw)
allocator["next_handle"] = max(heap) + 2
allocator["next_pointer"] = (max(pointer + length for pointer, length in heap.values()) + 15) & ~15
before = snapshot()
order.clear(); actor_positions.clear(); actor_clocks.clear(); expiry_clocks.clear()
native["status_calls"].clear(); native["user_calls"].clear()
move_return = call(5, 0, [1], 0xE000, bp=0xE800)
after = snapshot()
assert order and order[-1] == "expiry" and order.count("expiry") == 1
assert order.index("expiry") == len(order) - 1
assert actor_positions and len(actor_positions) == len(actor_clocks)
assert expiry_clocks == [struct.unpack_from("<I", bytes.fromhex(after["dataSegment"]), 0x3D0A)[0]]

instruction_slices = {
    "playerAction": (5, 0x0000, 990),
    "timeAndScheduler": (8, 0x0BB6, 922),
    "creatureDispatcher": (15, 0x0ED4, 342),
    "expiryDispatcher": (13, 0x0332, 173),
}
slices = {name: dict(segmentIndex=segment, offset=offset, length=length,
                     sha256=hashlib.sha256(segments[segment]["original"][offset:offset + length]).hexdigest())
          for name, (segment, offset, length) in instruction_slices.items()}
case = dict(name="level-two-archway-action-queued-rune-expiry", action=1,
            nativeReturn=move_return, before=before, afterQueueInsertion=before,
            after=after, order=order, actorPositions=actor_positions,
            actorClocks=actor_clocks, expiryClocks=expiry_clocks,
            statusCalls=native["status_calls"].copy(), userCalls=native["user_calls"].copy())
case["resultSha256"] = hashlib.sha256(
    json.dumps(case, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
fixture = dict(sourceSha256=SOURCE_HASH, callbackFixtureSha256=hashlib.sha256(callback_path.read_bytes()).hexdigest(),
               instructionSlices=slices, case=case,
               emulator="Unicorn x86 16-bit; native Win16 heap and UI imports retain the existing harness boundaries.",
               limitations=["The traced archway action does not move the player; it establishes actor/expiry order for this exact level-two route."])
fixture["resultSha256"] = case["resultSha256"]
OUTPUT.parent.mkdir(parents=True, exist_ok=True)
with OUTPUT.open("wb") as raw:
    with gzip.GzipFile(fileobj=raw, mode="wb", mtime=0) as zipped:
        zipped.write(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode())
print(f"{OUTPUT} {case['resultSha256']} {hashlib.sha256(OUTPUT.read_bytes()).hexdigest()}")
