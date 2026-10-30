"""Execute CASTLE2's native bag/root item transfer helpers and effect callbacks."""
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
OUTPUT = EVIDENCE / "episode-2-equipment-transfer-core-oracle.json.gz"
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
cpu.mem_write(data_base, native["level_two_data"])
heap.clear()
for allocation in native["level_two_allocations"]:
    handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
    pointer, length = native["level_two_heap"][handle]
    assert length == len(raw)
    heap[handle] = (pointer, length)
    cpu.mem_write(data_base + pointer, raw)

player = struct.unpack_from("<H", native["level_two_data"], 0x4EF0)[0]
player_pointer = heap[player][0]
bag = struct.unpack_from("<H", cpu.mem_read(data_base + player_pointer + 43 + 13 * 5, 2))[0]
bag_pointer = heap[bag][0]
bag_count = struct.unpack_from("<H", cpu.mem_read(data_base + bag_pointer + 36, 2))[0]
assert bag_count == 0

item_handle = max(heap) + 2
item = bytearray(42)
item[0], item[8], item[9], item[10] = 6, 3, 1, 3
struct.pack_into("<HHHHH", item, 12, 0x0C0D, 0x0004, 3, 1, 4)
struct.pack_into("<HHHHH", item, 22, 0x0C0E, 0x000C, 0x0048, 0x1234, 0xABCD)
struct.pack_into("<HHHHH", item, 32, 0x0C38, 0x0004, 5, 0, 0)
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
    if (uc.reg_read(UC_X86_REG_CS), uc.reg_read(UC_X86_REG_IP)) == (0x32F0, 0x0014):
        sp = uc.reg_read(UC_X86_REG_SP)
        handle = struct.unpack("<H", uc.mem_read(data_base + sp + 4, 2))[0]
        assert handle in heap, ("LOCALLOCK unknown handle", hex(handle))
        ret(2, heap[handle][0])
    elif (uc.reg_read(UC_X86_REG_CS), uc.reg_read(UC_X86_REG_IP)) == (0x32F0, 0x0018):
        ret(2, 1)


cpu.hook_add(UC_HOOK_CODE, local_memory_hook)


def call(offset, args):
    stack = 0xD000
    assert all(stack + 0x100 <= pointer or pointer + length <= stack
               for pointer, length in heap.values())
    cpu.mem_write(data_base + stack, struct.pack("<HH" + "H" * len(args), 0xFFF0, 0xD000, *args))
    for register, value in ((UC_X86_REG_CS, segments[10]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xD800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[10]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) == (
        0xD000, 0xFFF0, stack + 4 + len(args) * 2), (hex(offset), hex(cpu.reg_read(UC_X86_REG_IP)))
    return cpu.reg_read(UC_X86_REG_AX)


def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(data_base, 0x10000)).hex(),
                allocations=[dict(handle=handle, hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())])


stages = []
assert call(0x0162, [1, 0xFFFF, bag, item_handle]) == 1
stages.append(dict(name="bag-append", state=snapshot()))
call(0x06D2, [bag_count, bag, item_handle])
stages.append(dict(name="bag-remove", state=snapshot()))
assert call(0x0162, [1, 2, player, item_handle]) == 1
stages.append(dict(name="root-insert", state=snapshot()))
call(0x1362, [2, item_handle])
stages.append(dict(name="activated", state=snapshot()))
call(0x06D2, [2, player, item_handle])
assert call(0x0162, [1, 0xFFFF, bag, item_handle]) == 1
call(0x1438, [2, item_handle])
stages.append(dict(name="unequipped", state=snapshot()))

instruction_slices = []
for offset, length in ((0x0162, 448), (0x06D2, 236), (0x1362, 212), (0x1438, 186)):
    raw = segments[10]["original"][offset:offset + length]
    assert len(raw) == length
    instruction_slices.append(dict(segmentIndex=10, offset=offset, length=length,
                                   sha256=hashlib.sha256(raw).hexdigest()))
digest = hashlib.sha256()
for stage in stages:
    digest.update(stage["name"].encode())
    digest.update(bytes.fromhex(stage["state"]["dataSegment"]))
    for allocation in stage["state"]["allocations"]:
        raw = bytes.fromhex(allocation["hex"])
        digest.update(struct.pack("<HH", allocation["handle"], len(raw)))
        digest.update(raw)
result = dict(sourceSha256=SOURCE_HASH,
              input=dict(dataSegment=bytes(native["level_two_data"]).hex(),
                         allocations=native["level_two_allocations"], itemHandle=item_handle,
                         itemHex=bytes(item).hex(), bagHandle=bag, playerHandle=player),
              stages=stages, instructionSlices=instruction_slices, resultsSha256=digest.hexdigest(),
              limitations=["Executes native 1050:0162, 1050:06d2, 1050:1362 and 1050:1438 on a synthetic kind-six weapon with immediate effects13,14,56.",
                           "Win16 LocalLock/LocalUnlock are shims; item-list changes, slot compatibility and callbacks execute natively.",
                           "Does not execute 10c8:0ed2 drag/drop selection, confirmation UI, or 1040:0bb6 clock scheduler."])
with OUTPUT.open("wb") as raw:
    with gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=0) as output:
        output.write(json.dumps(result, separators=(",", ":")).encode())
print(json.dumps({"output": str(OUTPUT), "compressedSha256": hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                  "stages": [item["name"] for item in stages], "resultsSha256": digest.hexdigest()}, indent=2))
