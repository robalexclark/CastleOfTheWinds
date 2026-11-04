"""Capture C2 dispatcher command 0x3a, which moves the last floor item to player slot 7."""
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
OUTPUT = EVIDENCE / "episode-2-offhand-pickup-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-game-world-oracle.json.gz", "episode-2-player-movement-oracle.json.gz",
    "episode-2-level-transition-oracle.json.gz", "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)
assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH

cpu, heap, segments = n["cpu"], n["heap"], n["segments"]
data_base = n["DATA_BASE"]
cpu.mem_write(segments[26]["address"] + 0x049E, b"\xcb")

def native_call(segment_index, offset, arguments):
    sp = 0xE000
    cpu.mem_write(data_base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment_index]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def capture(name, x, y, slot_seven_occupied=False):
    data = bytearray(n["level_two_data"])
    player_handle = struct.unpack_from("<H", data, 0x4EF0)[0]
    cell = 0x0CF4 + (y * 64 + x) * 3
    if name == "wand-to-slot-seven-adjacent":
        source = 0x0CF4 + (21 * 64 + 17) * 3
        assert data[source] != 0 and data[cell] == 0
        data[cell], data[source] = data[source], 0
    if name == "empty-floor": data[cell] = 0
    data[0x4E22], data[0x4E23] = y, x
    cpu.mem_write(data_base, bytes(data))
    heap.clear()
    heap.update(n["level_two_heap"])
    records = {}
    for allocation in n["level_two_allocations"]:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        if slot_seven_occupied and handle == player_handle:
            raw = bytearray(raw)
            item = struct.unpack_from("<H", raw, 43 + 10 * 5)[0]
            struct.pack_into("<H", raw, 43 + 10 * 5, 0)
            struct.pack_into("<H", raw, 43 + 7 * 5, item)
            raw = bytes(raw)
        pointer, length = heap[handle]
        assert len(raw) == length
        cpu.mem_write(data_base + pointer, raw)
        records[handle] = raw
    n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    if name == "custom-cloak-to-slot-seven":
        n["next_handle"] = max(heap) + 2
        n["next_pointer"] = max(pointer + ((length + 15) & ~15) for pointer, length in heap.values())
        allocator = n["hook"].__globals__
        allocator["next_handle"], allocator["next_pointer"] = n["next_handle"], n["next_pointer"]
        cloak_handle = native_call(10, 0x07C0, [0x40, 2, 12, 0])
        n["next_handle"], n["next_pointer"] = allocator["next_handle"], allocator["next_pointer"]
        pointer, length = heap[cloak_handle]
        cloak = bytearray(cpu.mem_read(data_base + pointer, length))
        assert cloak[:2] == bytes((12, 2)) and length >= 22
        map_handle = struct.unpack_from("<H", data, 0x4A66 + 41 * 2)[0]
        root_handle = struct.unpack_from("<H", records[map_handle], 2)[0]
        root = bytearray(records[root_handle])
        assert struct.unpack_from("<HH", root, 36) == (1, 1)
        old_item = struct.unpack_from("<H", root, 43)[0]
        struct.pack_into("<H", root, 43, cloak_handle)
        records[root_handle] = bytes(root)
        cpu.mem_write(data_base + heap[root_handle][0], bytes(root))

        custom_name = b"Oracle Custom Cloak\0"
        name_handle, name_pointer = n["next_handle"], n["next_pointer"]
        n["next_handle"] += 2
        n["next_pointer"] += (len(custom_name) + 15) & ~15
        allocator["next_handle"], allocator["next_pointer"] = n["next_handle"], n["next_pointer"]
        assert n["next_pointer"] <= 0x10000 and name_handle not in heap
        heap[name_handle] = (name_pointer, len(custom_name))
        cpu.mem_write(data_base + name_handle, struct.pack("<H", name_pointer))
        cpu.mem_write(data_base + name_pointer, custom_name)
        struct.pack_into("<H", cloak, 6, name_handle)
        cpu.mem_write(data_base + pointer, bytes(cloak))
        records[cloak_handle] = bytes(cloak)
        records[name_handle] = custom_name
    n["user_calls"].clear()
    n["status_calls"].clear()
    sp = 0xE000
    cpu.mem_write(data_base + sp, struct.pack("<HH", 0xFFF0, 0xD000))
    for register, value in ((UC_X86_REG_CS, segments[4]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[4]["address"] + 0x0E2E, 0xDFFF0, count=1_000_000)
    assert cpu.reg_read(UC_X86_REG_IP) == 0xFFF0, name
    result = dict(
        name=name,
        input=dict(x=x, y=y, dataSegment=bytes(data).hex(), allocations=[
            dict(handle=handle, length=len(raw), hex=raw.hex()) for handle, raw in sorted(records.items())]),
        output=dict(dataSegment=bytes(cpu.mem_read(data_base, 0x10000)).hex(), allocations=[
            dict(handle=handle, length=length, hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]),
        statusCalls=n["status_calls"].copy(), userCalls=n["user_calls"].copy())
    result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    return result

cases = [capture("wand-to-slot-seven", 17, 21),
         capture("wand-to-slot-seven-adjacent", 17, 20),
         capture("custom-cloak-to-slot-seven", 17, 21),
         capture("slot-seven-occupied", 17, 21, True),
         capture("empty-floor", 20, 12),
         capture("empty-floor-slot-seven-occupied", 20, 12, True)]
code = segments[4]["original"][0x0E2E:0x0E2E + 306]
result = dict(sourceSha256=SOURCE_HASH, instructionSlice=dict(segmentIndex=4, offset=0x0E2E, length=len(code),
             sha256=hashlib.sha256(code).hexdigest()), cases=cases)
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress((json.dumps(result, indent=2) + "\n").encode(), mtime=0))
print(json.dumps(dict(resultSha256=result["resultSha256"], cases=[dict(name=case["name"], statusCalls=case["statusCalls"],
    beforeRecords=len(case["input"]["allocations"]), afterRecords=len(case["output"]["allocations"])) for case in cases],
    output=str(OUTPUT)), indent=2))
