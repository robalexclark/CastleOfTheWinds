"""Execute CASTLE2's Part One-import optional collection-list reader."""
import hashlib
import json
import struct
import sys
from pathlib import Path

from unicorn import Uc, UC_ARCH_X86, UC_MODE_16, UC_HOOK_CODE
from unicorn.x86_const import (
    UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
    UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS,
)

sys.dont_write_bytecode = True

from check_episode_two_import_inventory import image_segment

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "castwind/castle2/CASTLE2.EXE"
SAVE = ROOT / "CastleOfTheWinds/evidence/ghidra/application-save-stream-episode-1.bin"
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-import-collections-oracle.json"
SOURCE_SHA256 = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
SAVE_SHA256 = "b7d8fc09ffac411c41bdefe92df37fafcb6f8b279bf63d1b64a20417d6b8c419"
START, STOP = 0x1440, 0x15BB
CODE_BASE, DATA_BASE, STACK_BASE, API_BASE = 0x10000, 0x40000, 0x40000, 0xF0000
FILE_HANDLE = 0x5500
INITIAL_DATA = bytes(range(256)) * 256


def install_patch(code, offset, expected, stub):
    assert code[offset] == bytes.fromhex(expected)[0] == 0x9A, (hex(offset), code[offset:offset + 5].hex())
    code[offset:offset + 5] = b"\x9a" + struct.pack("<HH", stub, 0xF000)


def delta(before, after):
    result, index = [], 0
    while index < len(before):
        if before[index] == after[index]:
            index += 1
            continue
        start = index
        while index < len(before) and before[index] != after[index]:
            index += 1
        result.append({"offset": start, "bytes": after[start:index].hex()})
    return result


def execute(code, save, section_offset, stream):
    code = code.copy()
    calls = {"seek": 0x100, "read": 0x108, "close": 0x110, "alloc": 0x118}
    sites = [
        (0x144E, "9a22051010", "seek"),
        (0x146C, "9afa011010", "read"), (0x1493, "9afa011010", "read"),
        (0x14F5, "9afa011010", "read"), (0x1517, "9afa011010", "read"),
        (0x153E, "9afa011010", "read"), (0x15A0, "9afa011010", "read"),
        (0x14C1, "9a561f4010", "alloc"), (0x156C, "9a561f4010", "alloc"),
        (0x15B3, "9abc001010", "close"),
    ]
    for offset, expected, name in sites:
        install_patch(code, offset, expected, calls[name])

    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x100000)
    cpu.mem_write(CODE_BASE, bytes(code))
    cpu.mem_write(DATA_BASE, INITIAL_DATA)
    cpu.reg_write(UC_X86_REG_CS, 0x1000)
    cpu.reg_write(UC_X86_REG_DS, 0x4000)
    cpu.reg_write(UC_X86_REG_SS, 0x4000)
    cpu.reg_write(UC_X86_REG_BP, 0x8000)
    cpu.reg_write(UC_X86_REG_SP, 0x7000)

    cpu.mem_write(STACK_BASE + 0x8000 - 0x0E, struct.pack("<H", FILE_HANDLE))
    cpu.mem_write(STACK_BASE + 0x8000 - 0x2E0, struct.pack("<I", section_offset))
    file_bytes = save[:section_offset] + stream
    position, events, stopped, allocations = 0, [], [], []
    services = {API_BASE + stub: name for name, stub in calls.items()}

    def finish(argument_bytes, result=0):
        sp = cpu.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(STACK_BASE + sp, 4))
        cpu.reg_write(UC_X86_REG_AX, result & 0xFFFF)
        cpu.reg_write(UC_X86_REG_SP, sp + 4 + argument_bytes)
        cpu.reg_write(UC_X86_REG_CS, return_cs)
        cpu.reg_write(UC_X86_REG_IP, return_ip)

    def hook(cpu, address, size, user_data):
        nonlocal position
        if address == CODE_BASE + STOP:
            stopped.append(cpu.reg_read(UC_X86_REG_IP))
            cpu.emu_stop()
            return
        operation = services.get(address)
        if operation is None:
            return
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = STACK_BASE + sp + 4
        if operation == "seek":
            handle, low, high, origin = struct.unpack("<4H", cpu.mem_read(args, 8))
            assert (handle, low, high, origin) == (FILE_HANDLE, section_offset & 0xFFFF, section_offset >> 16, 0), ((handle, low, high, origin), section_offset)
            position = (high << 16) | low
            events.append({"op": "seek", "offset": position, "origin": origin})
            finish(0, 0)
        elif operation == "read":
            buffer, item_size, count, handle = struct.unpack("<4H", cpu.mem_read(args, 8))
            assert handle == FILE_HANDLE and item_size != 0
            requested = item_size * count
            block = file_bytes[position:position + requested]
            if block:
                base = DATA_BASE if buffer < 0x6000 else STACK_BASE
                cpu.mem_write(base + buffer, block)
            before = position
            position += len(block)
            items = len(block) // item_size
            events.append({"op": "read", "offset": before, "buffer": buffer,
                           "itemSize": item_size, "count": count, "bytes": len(block), "items": items})
            finish(0, items)
        elif operation == "alloc":
            size, flags = struct.unpack("<2H", cpu.mem_read(args, 4))
            handle = 0x6000 + len(allocations) * 2
            pointer = 0x2000 + len(allocations) * 0x100
            cpu.mem_write(DATA_BASE + handle, struct.pack("<H", pointer))
            allocations.append({"size": size, "flags": flags, "handle": handle, "pointer": pointer})
            events.append({"op": "alloc", "size": size, "flags": flags, "handle": handle})
            finish(4, handle)
        elif operation == "close":
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            assert handle == FILE_HANDLE
            events.append({"op": "close", "handle": handle})
            finish(0, 0)
        else:
            raise AssertionError((operation, hex(address - CODE_BASE)))

    cpu.hook_add(UC_HOOK_CODE, hook)
    cpu.emu_start(CODE_BASE + START, 0, count=20000)
    assert stopped == [STOP] and cpu.reg_read(UC_X86_REG_IP) == STOP, (stopped, hex(cpu.reg_read(UC_X86_REG_CS)), hex(cpu.reg_read(UC_X86_REG_IP)), events, position)
    output = bytearray(cpu.mem_read(DATA_BASE, 65536))
    output[0x6F00:0x8000] = INITIAL_DATA[0x6F00:0x8000]
    blocks = []
    for allocation in allocations:
        pointer, size, handle = allocation["pointer"], allocation["size"], allocation["handle"]
        blocks.append({"handle": handle, "size": size, "bytes": bytes(cpu.mem_read(DATA_BASE + pointer, size)).hex()})
        output[handle:handle + 2] = INITIAL_DATA[handle:handle + 2]
        output[pointer:pointer + size] = INITIAL_DATA[pointer:pointer + size]
    return {"stopOffset": STOP, "events": events, "delta": delta(INITIAL_DATA, bytes(output)), "allocations": blocks}


def list_payload(count, marker):
    header = struct.pack("<H", count) + bytes((marker + index) & 0xFF for index in range(12))
    return header + bytes((marker + 12 + index) & 0xFF for index in range(max(0, count - 1) * 10))


def main():
    source, save = SOURCE.read_bytes(), SAVE.read_bytes()
    assert hashlib.sha256(source).hexdigest() == SOURCE_SHA256
    save_hash = hashlib.sha256(save).hexdigest()
    assert save_hash == SAVE_SHA256
    section_offset = struct.unpack_from("<I", save, 0x20)[0]
    captured = save[section_offset:section_offset + 4]
    assert section_offset == 4209 and captured == b"\0\0\0\0" and len(save) == section_offset + 4

    code = image_segment(source, 19)
    first_zero = b"\x01\0" + list_payload(0, 0x20) + b"\0\0"
    first_single = b"\x01\0" + list_payload(1, 0x30) + b"\0\0"
    second_multiple = b"\0\0\x01\0" + list_payload(3, 0x40)
    both_nonempty = b"\x01\0" + list_payload(2, 0x50) + b"\x01\0" + list_payload(1, 0x70)
    cases = [
        ("captured-empty-collections", captured),
        ("first-present-zero-records", first_zero),
        ("first-single-record", first_single),
        ("second-multiple-records", second_multiple),
        ("both-nonempty", both_nonempty),
    ]
    traces = []
    for name, stream in cases:
        traces.append({"case": name, "stream": stream.hex(), **execute(code, save, section_offset, stream)})

    encoded = bytearray()
    for trace in traces:
        encoded.extend(trace["case"].encode("ascii") + b"\0")
        encoded.extend(bytes.fromhex(trace["stream"]))
        encoded.extend(struct.pack("<H", trace["stopOffset"]))
        for item in trace["delta"]:
            raw = bytes.fromhex(item["bytes"])
            encoded.extend(struct.pack("<HH", item["offset"], len(raw)))
            encoded.extend(raw)
        for item in trace["allocations"]:
            raw = bytes.fromhex(item["bytes"])
            encoded.extend(struct.pack("<HH", item["handle"], item["size"]))
            encoded.extend(raw)
        encoded.extend(b"\xff\xff")

    result = {
        "sourceSha256": SOURCE_SHA256,
        "saveSha256": save_hash,
        "nativeEntry": "1098:1440",
        "collectionSection": {"headerOffset": 0x20, "saveOffset": section_offset,
                              "byteCount": 4, "capturedHex": captured.hex(),
                              "capturedSha256": hashlib.sha256(captured).hexdigest()},
        "instructionSlice": {"startOffset": START, "endOffsetExclusive": STOP,
                             "sha256": hashlib.sha256(code[START:STOP]).hexdigest()},
        "traces": traces,
        "nativeResultSha256": hashlib.sha256(encoded).hexdigest(),
        "limits": [
            "Executes original CASTLE2 instructions from 1098:1440 through 1098:15bb; file operations and successful LocalAlloc calls are boundary shims.",
            "The captured Episode I save contains two absent lists. Synthetic streams exercise count-zero, one-record and multiple-record list blocks, including both lists in sequence.",
            "Native movable-handle pointer cells are canonicalized; managed records retain the exact bytes copied/read into each allocated block.",
            "LocalAlloc failure UI/retry, malformed native heap states, the later Inventory window, character conversion, world creation, file/UI flow and Episode Two gameplay remain outside this fixture.",
        ],
        "emulator": "Unicorn UC_MODE_16; CASTLE2 Code20 executes without instruction patches; only file APIs and the successful Win16 LocalAlloc boundary are shimmed.",
    }
    OUTPUT.write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps({"sectionOffset": section_offset, "cases": len(traces),
                      "nativeResultSha256": result["nativeResultSha256"],
                      "traces": traces, "output": str(OUTPUT)}, indent=2))


if __name__ == "__main__":
    main()
