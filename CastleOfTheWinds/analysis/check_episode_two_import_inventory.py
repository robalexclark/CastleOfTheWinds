"""Execute Episode II's recursive inventory importer on the player block of a native Episode I save."""
import hashlib
import json
import struct
from pathlib import Path

from unicorn import Uc, UC_ARCH_X86, UC_MODE_16, UC_HOOK_CODE
from unicorn.x86_const import (
    UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
    UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS,
)

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "castwind/castle2/CASTLE2.EXE"
SAVE = ROOT / "CastleOfTheWinds/evidence/ghidra/application-save-stream-episode-1.bin"
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-import-inventory-oracle.json"
SOURCE_SHA256 = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
SAVE_SHA256 = "b7d8fc09ffac411c41bdefe92df37fafcb6f8b279bf63d1b64a20417d6b8c419"
DATA = 0xD0000
# Separate flat bases model NE selectors without real-mode selector overlap.
CODE_1098, CODE_1040, API = 0x1000, 0x2000, 0xF000
SENTINEL = 0x2F00
FILE_HANDLE = 0x5500


def word(data, offset):
    return struct.unpack_from("<H", data, offset)[0]


def image_segment(source, index):
    ne = struct.unpack_from("<I", source, 60)[0]
    table = ne + word(source, ne + 34)
    shift = word(source, ne + 50)
    count = word(source, ne + 28)
    assert index < count
    sector, length, _, _ = struct.unpack_from("<4H", source, table + index * 8)
    assert sector
    start = sector << shift
    return bytearray(source[start:start + (length or 0x10000)])


def install_patch(segment, offset, expected, operation, stub_offsets, next_stub):
    # NE relocation records rewrite both words of each far call in the executable.
    assert segment[offset] == expected[0] == 0x9A, (hex(offset), segment[offset:offset + 5].hex(), expected.hex())
    if operation not in stub_offsets:
        stub_offsets[operation] = next_stub[0]
        next_stub[0] += 8
    segment[offset:offset + 5] = b"\x9a" + struct.pack("<HH", stub_offsets[operation], API)


def install_native_call(segment, offset, expected, selector, target):
    assert segment[offset] == expected[0] == 0x9A
    segment[offset:offset + 5] = b"\x9a" + struct.pack("<HH", target, selector)


def execute(payload):
    payload = bytes(payload)
    source = SOURCE.read_bytes()
    code1098, code1040 = image_segment(source, 19), image_segment(source, 8)
    stub_offsets, next_stub = {}, [0x100]
    calls1098 = [
        (0x1A3A, "9afa011010", "read"), (0x1A6A, "9a561f4010", "alloc"),
        (0x1A73, "9a1400f032", "lock"), (0x1AA2, "9afa011010", "read"),
        (0x1B3F, "9a66005010", "destroy"), (0x1B56, "9aaa1f4010", "free"),
        (0x1B5E, "9a1800f032", "unlock"), (0x1B66, "9aaa1f4010", "free"),
        (0x1B6F, "9a1800f032", "unlock"), (0x1BA0, "9afa011010", "read"),
        (0x1BC3, "9a22051010", "seek"), (0x1C0B, "9a561f4010", "alloc"),
        (0x1C18, "9a1400f032", "lock"), (0x1C4B, "9afa011010", "read"),
        (0x1C78, "9a1800f032", "unlock"), (0x1C80, "9aaa1f4010", "free"),
        (0x1C8B, "9a1800f032", "unlock"), (0x1CBC, "9afa011010", "read"),
        (0x1CD7, "9a561f4010", "alloc"), (0x1CF1, "9afa011010", "read"),
        (0x1CFE, "9aaa1f4010", "free"),
    ]
    for offset, expected, operation in calls1098:
        if operation == "alloc":
            install_native_call(code1098, offset, bytes.fromhex(expected), CODE_1040, 0x1F56)
        else:
            install_patch(code1098, offset, bytes.fromhex(expected), operation, stub_offsets, next_stub)
    for offset, expected, operation in (
        (0x1F93, "9a0800f032", "alloc"),
        (0x1FBA, "9a1000f032", "free"),
    ):
        install_patch(code1040, offset, bytes.fromhex(expected), operation, stub_offsets, next_stub)

    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x110000)
    cpu.mem_write(CODE_1098 << 4, bytes(code1098))
    cpu.mem_write(CODE_1040 << 4, bytes(code1040))
    position = 0
    allocations = {}
    allocations_next = [0x6000, 0x8000]
    events = []
    services = {0xF0000 + offset: name for name, offset in stub_offsets.items()}

    def finish(argument_bytes, result=0):
        sp = cpu.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(DATA + sp, 4))
        cpu.reg_write(UC_X86_REG_AX, result & 0xFFFF)
        cpu.reg_write(UC_X86_REG_SP, sp + 4 + argument_bytes)
        cpu.reg_write(UC_X86_REG_CS, return_cs)
        cpu.reg_write(UC_X86_REG_IP, return_ip)

    def hook(cpu, address, size, user):
        nonlocal position
        if address == (CODE_1098 << 4) + SENTINEL:
            cpu.emu_stop()
            return
        operation = services.get(address)
        if operation is None:
            return
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = DATA + sp + 4

        def read_args(count):
            return struct.unpack("<" + "H" * count, cpu.mem_read(args, count * 2))

        if operation == "read":
            buffer, size, count, handle = read_args(4)
            assert handle == FILE_HANDLE and size > 0
            wanted = size * count
            copied = min(wanted, len(payload) - position)
            if copied:
                cpu.mem_write(DATA + buffer, payload[position:position + copied])
            before = position
            position += copied
            items = copied // size
            events.append({"op": "read", "offset": before, "size": size, "count": count,
                           "bytes": copied, "items": items})
            finish(0, items)
        elif operation == "seek":
            handle, low, high, origin = read_args(4)
            assert handle == FILE_HANDLE and origin == 1
            delta = (high << 16) | low
            if delta & 0x80000000:
                delta -= 0x100000000
            position += delta
            assert 0 <= position <= len(payload), (position, len(payload))
            events.append({"op": "seek", "delta": delta, "offset": position})
            finish(0, position)
        elif operation == "alloc":
            size, flags = read_args(2)
            assert flags == 0x42 and 0 < size <= 0x1000, (size, flags)
            handle = allocations_next[0]
            pointer = allocations_next[1]
            allocations_next[0] += 2
            allocations_next[1] += (size + 15) & ~15
            assert allocations_next[1] < 0xD000
            allocations[handle] = {"pointer": pointer, "size": size}
            cpu.mem_write(DATA + handle, struct.pack("<H", pointer))
            cpu.mem_write(DATA + pointer, bytes(size))
            events.append({"op": "alloc", "handle": handle, "size": size})
            finish(4, handle)
        elif operation == "lock":
            (handle,) = read_args(1)
            assert handle in allocations, ("unknown LocalLock handle", hex(handle))
            finish(2, allocations[handle]["pointer"])
        elif operation == "unlock":
            (handle,) = read_args(1)
            assert handle in allocations, ("unknown LocalUnlock handle", hex(handle))
            finish(2, 1)
        elif operation == "free":
            (handle,) = read_args(1)
            assert handle in allocations, ("unknown LocalFree handle", hex(handle))
            events.append({"op": "free", "handle": handle})
            allocations.pop(handle)
            finish(2, 1)
        elif operation == "destroy":
            (handle,) = read_args(1)
            events.append({"op": "destroy-child", "handle": handle})
            finish(2)
        else:
            raise AssertionError(operation)

    cpu.hook_add(UC_HOOK_CODE, hook)
    for register, value in (
        (UC_X86_REG_CS, CODE_1098), (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
        (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, 0xE000),
    ):
        cpu.reg_write(register, value)
    cpu.mem_write(DATA + 0xE000, struct.pack("<4H", SENTINEL, CODE_1098, 0, FILE_HANDLE))
    cpu.emu_start((CODE_1098 << 4) + 0x1A1C, 0, count=2_000_000)
    assert cpu.reg_read(UC_X86_REG_IP) == SENTINEL, (hex(cpu.reg_read(UC_X86_REG_CS)), hex(cpu.reg_read(UC_X86_REG_IP)), events)
    result_handle = cpu.reg_read(UC_X86_REG_AX)

    def snapshot(handle, parent=0, seen=None):
        if seen is None:
            seen = set()
        assert handle in allocations and handle not in seen, ("bad native inventory handle", hex(handle))
        seen.add(handle)
        allocation = allocations[handle]
        pointer, size = allocation["pointer"], allocation["size"]
        raw = bytearray(cpu.mem_read(DATA + pointer, size))
        container = bool(raw[9] & 0x80)
        name_handle = word(raw, 6)
        name = None
        if name_handle:
            name_block = allocations[name_handle]
            name_bytes = bytes(cpu.mem_read(DATA + name_block["pointer"], name_block["size"]))
            name = name_bytes.split(b"\0", 1)[0].hex()
        normalized = bytearray(raw)
        normalized[6:8] = b"\0\0"
        children = []
        if container:
            assert word(raw, 10) == parent, ("native parent handle differs", handle, parent, word(raw, 10))
            normalized[10:12] = b"\0\0"
            count = word(raw, 36)
            for slot in range(count):
                offset = 43 + slot * 5
                child = word(raw, offset)
                normalized[offset:offset + 2] = b"\0\0"
                if child:
                    children.append({"slot": slot, "item": snapshot(child, handle, seen)})
        else:
            normalized[10] = (raw[10] & 15) * 17
        return {"container": container, "record": normalized.hex(), "name": name, "contents": children}

    graph = None if result_handle == 0 else snapshot(result_handle)
    return {
        "return": result_handle,
        "position": position,
        "allocations": len(allocations),
        "events": events,
        "graph": graph,
    }


def main():
    source = SOURCE.read_bytes()
    save = SAVE.read_bytes()
    source_hash = hashlib.sha256(source).hexdigest()
    save_hash = hashlib.sha256(save).hexdigest()
    assert source_hash == SOURCE_SHA256 and save_hash == SAVE_SHA256
    state_offset = word(save, 12)
    inventory_start = 128 + sum((128, 80, 64, 6, 24, 480, 20, 80))
    inventory_end = state_offset - 15
    inventory = save[inventory_start:inventory_end]
    assert (inventory_start, inventory_end, len(inventory)) == (1010, 1340, 330)

    success = execute(inventory)
    assert success["return"] != 0 and success["position"] == len(inventory) and success["graph"]
    named_inventory = bytearray(inventory)
    root_record_end = (word(inventory, 36) + 8) * 5
    named_inventory[6:8] = b"\x01\x00"
    named_inventory[root_record_end:root_record_end] = b"\x01R"
    first_item = root_record_end + 2
    named_inventory[first_item + 6:first_item + 8] = b"\x01\x00"
    named_inventory[first_item + 22:first_item + 22] = b"\x01I"
    named = execute(named_inventory)
    assert named["return"] != 0 and named["position"] == len(named_inventory)
    assert named["allocations"] == 10 and named["graph"]["name"] == "52"
    assert named["graph"]["contents"][0]["item"]["name"] == "49"
    truncated = execute(inventory[:44])
    assert truncated["return"] == 0 and truncated["position"] == 44 and truncated["allocations"] == 0

    code1098, code1040 = image_segment(source, 19), image_segment(source, 8)
    slices = [
        ("1098:0ba6 root assignment", code1098, 0x1006, 0x100C),
        ("1098:1a1c", code1098, 0x1A1C, 0x1B82),
        ("1098:1b82", code1098, 0x1B82, 0x1CA0),
        ("1098:1ca0", code1098, 0x1CA0, 0x1D1E),
        ("1040:1f56", code1040, 0x1F56, 0x1FAA),
    ]
    result = {
        "sourceSha256": source_hash,
        "saveSha256": save_hash,
        "nativeEntry": "1098:1a1c",
        "codeSegments": {"selector1098": 20, "selector1040": 9},
        "emulatorSegmentMapping": {"native1098": "0x1000", "native1040": "0x2000"},
        "inventory": {
            "saveRange": [inventory_start, inventory_end],
            "byteCount": len(inventory),
            "sha256": hashlib.sha256(inventory).hexdigest(),
        },
        "instructionSlices": [
            {"entry": name, "startOffset": start, "endOffsetExclusive": end,
             "sha256": hashlib.sha256(segment[start:end]).hexdigest()}
            for name, segment, start, end in slices
        ],
        "success": success,
        "syntheticNameProbe": {
            "nameBytes": {"container": "52", "item": "49"},
            "inputByteCount": len(named_inventory),
            "inputSha256": hashlib.sha256(named_inventory).hexdigest(),
            **named,
        },
        "shortHeader": {key: truncated[key] for key in ("return", "position", "allocations", "events")},
        "emulator": "Unicorn 2.1.4 UC_MODE_16; original Episode II instructions; only in-memory file and Win16 local-memory boundaries are shimmed.",
        "limits": [
            "Runs the native recursive inventory reader on the player inventory block from one captured Episode I application save.",
            "The captured save has no custom names; the named probe adds two length-prefixed strings to real saved records to execute 1098:1ca0 from both its container and ordinary-item callers.",
            "Does not run the Episode II application importer, convert character state, create a new world or establish Episode II gameplay.",
            "The file adapter and LocalAlloc/Lock/Unlock/Free shims are successful in-memory boundaries, not Windows file or heap implementations.",
        ],
    }
    OUTPUT.write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps({"inventoryBytes": len(inventory), "allocations": success["allocations"],
                      "reads": sum(event["op"] == "read" for event in success["events"]),
                      "seeks": sum(event["op"] == "seek" for event in success["events"]),
                      "rootSlots": len(success["graph"]["contents"]),
                      "namedAllocations": named["allocations"],
                      "truncatedReturn": truncated["return"], "output": str(OUTPUT)}, indent=2))


if __name__ == "__main__":
    main()
