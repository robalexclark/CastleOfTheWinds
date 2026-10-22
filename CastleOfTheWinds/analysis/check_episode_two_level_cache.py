"""Run CASTLE2's native in-memory level-cache reader on a captured CASTLE1 cache."""
import hashlib
import json
import struct
from pathlib import Path

from unicorn import Uc, UC_ARCH_X86, UC_HOOK_CODE, UC_MODE_16
from unicorn.x86_const import (
    UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
    UC_X86_REG_DX, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS,
)

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "castwind/castle2/CASTLE2.EXE"
CACHE = ROOT / "CastleOfTheWinds/evidence/ghidra/level-storage-oracle-episode-1.bin"
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-cache-oracle.json"
SOURCE_SHA256 = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
CACHE_SHA256 = "db348e8b89e3306211a1d92e1812472d9ff100d504a0553ca3636a03b3861599"
DATA = 0xD0000
DATA_SELECTOR = 0xD000
CODE_1098, CODE_1040, CODE_1010 = 0x1000, 0x3000, 0x5000
API_SELECTOR, API_BASE = 0xF000, 0xF0000
STOP = 0x2F00
CACHE_HANDLE, CACHE_POINTER = 0x5000, 0x6000
SOURCE_HANDLE, DEST_SELECTOR, DEST_OFFSET = 0x5500, 0xA000, 0x1000
TEMP_FILE_HANDLE, TEMP_STREAM_HANDLE, TEMP_TOKEN = 0x5501, 0x6601, 0x0776


def word(data, offset):
    return struct.unpack_from("<H", data, offset)[0]


def image_segment(source, index):
    ne = struct.unpack_from("<I", source, 60)[0]
    table = ne + word(source, ne + 34)
    shift, count = word(source, ne + 50), word(source, ne + 28)
    assert index < count
    sector, length, _, _ = struct.unpack_from("<4H", source, table + index * 8)
    assert sector
    start = sector << shift
    return bytearray(source[start:start + (length or 0x10000)])


def redirect_call(segment, offset, target_offset, selector, expected_offset=None):
    assert segment[offset] == 0x9A, (hex(offset), segment[offset:offset + 5].hex())
    if expected_offset is not None:
        assert word(segment, offset + 1) == expected_offset
    struct.pack_into("<HH", segment, offset + 1, target_offset, selector)


def execute(source, cache):
    code1098 = image_segment(source, 19)
    code1040 = image_segment(source, 8)
    code1010 = image_segment(source, 2)
    for offset in (0x204F, 0x20AA, 0x2118, 0x2163, 0x21BF, 0x2437, 0x24EA):
        redirect_call(code1098, offset, 0x0C82, CODE_1010, 0x0C82)
    for offset in (0x2096, 0x2142, 0x21A2, 0x241E, 0x24CF):
        redirect_call(code1098, offset, 0x1F56, CODE_1040, 0x1F56)
    for offset, target in ((0x2023, 0x2C), (0x2150, 0x14), (0x21AC, 0x14),
                           (0x21EB, 0x18), (0x2215, 0x18), (0x2230, 0x30),
                           (0x2236, 0x28), (0x2427, 0x14), (0x24D8, 0x14),
                           (0x251C, 0x18), (0x252F, 0x18)):
        redirect_call(code1098, offset, target, 0x32F0)
    redirect_call(code1040, 0x1F93, 8, 0x32F0)

    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x110000)
    for selector, segment in ((CODE_1098, code1098), (CODE_1040, code1040), (CODE_1010, code1010)):
        cpu.mem_write(selector << 4, bytes(segment))
    cpu.mem_write(DATA + CACHE_POINTER, cache)
    cpu.mem_write(DATA + 0x96, b"\0\0")
    cpu.mem_write(DATA + 0x3D9C, struct.pack("<H", CACHE_HANDLE))
    cpu.mem_write(DATA + 0xE000, struct.pack("<HH", STOP, CODE_1098))

    allocations = {}
    next_handle, next_pointer = 0x6100, 0x8000
    events = []
    api = {
        (0x32F0 << 4) + 0x0008: "local-alloc",
        (0x32F0 << 4) + 0x0014: "local-lock",
        (0x32F0 << 4) + 0x0018: "local-unlock",
        (0x32F0 << 4) + 0x0028: "global-free",
        (0x32F0 << 4) + 0x002C: "global-lock",
        (0x32F0 << 4) + 0x0030: "global-unlock",
    }

    def finish(argument_bytes, ax=0, dx=0):
        sp = cpu.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(DATA + sp, 4))
        cpu.reg_write(UC_X86_REG_AX, ax & 0xFFFF)
        cpu.reg_write(UC_X86_REG_DX, dx & 0xFFFF)
        cpu.reg_write(UC_X86_REG_SP, sp + 4 + argument_bytes)
        cpu.reg_write(UC_X86_REG_CS, return_cs)
        cpu.reg_write(UC_X86_REG_IP, return_ip)

    def hook(cpu, address, size, user):
        nonlocal next_handle, next_pointer
        if address == (CODE_1098 << 4) + STOP:
            cpu.emu_stop()
            return
        operation = api.get(address)
        if operation is None:
            return
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = DATA + sp + 4
        if operation == "local-alloc":
            size, flags = struct.unpack("<2H", cpu.mem_read(args, 4))
            assert size > 0 and flags == 0x42
            handle, pointer = next_handle, next_pointer
            next_handle += 2
            next_pointer += (size + 15) & ~15
            assert next_pointer < 0xD000
            allocations[handle] = {"pointer": pointer, "size": size}
            cpu.mem_write(DATA + handle, struct.pack("<H", pointer))
            cpu.mem_write(DATA + pointer, bytes(size))
            events.append({"op": "alloc", "handle": handle, "size": size})
            finish(4, handle)
        elif operation == "local-lock":
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            assert handle in allocations, ("unknown LocalLock handle", hex(handle))
            finish(2, allocations[handle]["pointer"])
        elif operation == "local-unlock":
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            assert handle in allocations, ("unknown LocalUnlock handle", hex(handle))
            finish(2, 1)
        elif operation == "global-lock":
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            assert handle == CACHE_HANDLE
            finish(2, CACHE_POINTER, DATA_SELECTOR)
        elif operation in ("global-free", "global-unlock"):
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            assert handle == CACHE_HANDLE
            finish(2, 1)
        else:
            raise AssertionError(operation)

    cpu.hook_add(UC_HOOK_CODE, hook)
    for register, value in ((UC_X86_REG_CS, CODE_1098), (UC_X86_REG_DS, DATA_SELECTOR),
                            (UC_X86_REG_SS, DATA_SELECTOR), (UC_X86_REG_BP, 0xE800),
                            (UC_X86_REG_SP, 0xE000)):
        cpu.reg_write(register, value)
    cpu.emu_start((CODE_1098 << 4) + 0x1FFC, 0, count=2_000_000)
    assert cpu.reg_read(UC_X86_REG_IP) == STOP, (hex(cpu.reg_read(UC_X86_REG_CS)), hex(cpu.reg_read(UC_X86_REG_IP)), events)

    object_table = bytes(cpu.mem_read(DATA + 0x4A66, 512))
    records = []
    for handle, allocation in sorted(allocations.items()):
        pointer, size = allocation["pointer"], allocation["size"]
        records.append({"handle": handle, "size": size,
                        "hex": bytes(cpu.mem_read(DATA + pointer, size)).hex()})
    return {
        "clock": cpu.reg_read(UC_X86_REG_AX) | (cpu.reg_read(UC_X86_REG_DX) << 16),
        "localState": bytes(cpu.mem_read(DATA + 0x4EE6, 10)).hex(),
        "mapSha256": hashlib.sha256(bytes(cpu.mem_read(DATA + 0xCF2, 0x3000))).hexdigest(),
        "mapBytes": 0x3000,
        "objectTable": object_table.hex(),
        "records": records,
        "allocationEvents": events,
        "selectorRedirects": {"1010": 7, "1040": 5, "kernelCalls": 12},
    }


def execute_memory_cache_copy(source, payload, length):
    code1098 = image_segment(source, 19)
    code1010 = image_segment(source, 2)
    redirect_call(code1098, 0x1D50, 0x0100, API_SELECTOR, 0x01FA)
    redirect_call(code1098, 0x1D69, 0x0C82, CODE_1010, 0x0C82)
    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x110000)
    cpu.mem_write(CODE_1098 << 4, bytes(code1098))
    cpu.mem_write(CODE_1010 << 4, bytes(code1010))
    cpu.mem_write((DEST_SELECTOR << 4) + DEST_OFFSET, bytes([0xA5]) * length)
    cpu.mem_write(DATA + 0xE000, struct.pack("<6H", STOP, CODE_1098, SOURCE_HANDLE, length, DEST_OFFSET, DEST_SELECTOR))
    position, reads = 0, []

    def finish(argument_bytes=0, result=0):
        sp = cpu.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(DATA + sp, 4))
        cpu.reg_write(UC_X86_REG_AX, result & 0xFFFF)
        cpu.reg_write(UC_X86_REG_SP, sp + 4 + argument_bytes)
        cpu.reg_write(UC_X86_REG_CS, return_cs)
        cpu.reg_write(UC_X86_REG_IP, return_ip)

    def hook(cpu, address, size, user):
        nonlocal position
        if address == (CODE_1098 << 4) + STOP:
            cpu.emu_stop()
            return
        if address != API_BASE + 0x0100:
            return
        sp = cpu.reg_read(UC_X86_REG_SP)
        buffer, element_size, count, handle = struct.unpack("<4H", cpu.mem_read(DATA + sp + 4, 8))
        assert handle == SOURCE_HANDLE and element_size == 1
        wanted = element_size * count
        copied = min(wanted, len(payload) - position)
        if copied:
            cpu.mem_write(DATA + buffer, payload[position:position + copied])
        reads.append({"requested": wanted, "received": copied})
        position += copied
        finish(result=copied // element_size)

    cpu.hook_add(UC_HOOK_CODE, hook)
    for register, value in ((UC_X86_REG_CS, CODE_1098), (UC_X86_REG_DS, DATA_SELECTOR),
                            (UC_X86_REG_SS, DATA_SELECTOR), (UC_X86_REG_BP, 0xE800),
                            (UC_X86_REG_SP, 0xE000)):
        cpu.reg_write(register, value)
    cpu.emu_start((CODE_1098 << 4) + 0x1D1E, 0, count=300_000)
    assert cpu.reg_read(UC_X86_REG_IP) == STOP
    destination = bytes(cpu.mem_read((DEST_SELECTOR << 4) + DEST_OFFSET, length))
    return {"result": cpu.reg_read(UC_X86_REG_AX), "readRequests": reads,
            "destinationSha256": hashlib.sha256(destination).hexdigest(), "destinationBytes": len(destination)}


def execute_disk_cache_reader(source, payload, short_after=None):
    code1098 = image_segment(source, 19)
    sites = {
        0x0200: [0x28A9], 0x0208: [0x28BD], 0x0210: [0x28D1],
        0x0218: [0x28F0, 0x290D, 0x292A, 0x2951, 0x29B0,
                 0x29E9, 0x2A2E, 0x2A8E, 0x2AD6, 0x2B33,
                 0x1A3A, 0x1AA2, 0x1BA0, 0x1C4B, 0x1CBC, 0x1CF1],
        0x0220: [0x2BAE, 0x2C37], 0x0228: [0x2BBB, 0x2C44],
        0x0230: [0x297C, 0x2A64, 0x2AB1, 0x1A6A, 0x1C0B, 0x1CD7],
        0x0238: [0x2BE3, 0x2BF3, 0x2C1A, 0x2C29, 0x1B56, 0x1B66, 0x1C80, 0x1CFE],
        0x0240: [0x2A86, 0x2ACD, 0x2B27, 0x1A73, 0x1C18],
        0x0248: [0x2AFD, 0x2B64, 0x2B91, 0x2BDD, 0x2BEB, 0x1B5E, 0x1B6F, 0x1C78, 0x1C8B],
        0x0250: [0x2B0E], 0x0258: [0x2B6A],
        0x0260: [0x2C0C], 0x0268: [0x1BC3],
    }
    code1050 = image_segment(source, 10)
    assert code1050[0x66:0x6D] == bytes.fromhex("1e589045558bec")
    redirect_call(code1098, 0x1B3F, 0x0066, 0x7000)
    for offset in (0x0091, 0x0097, 0x0142, 0x0151):
        redirect_call(code1050, offset, 0x0238, API_SELECTOR)
    redirect_call(code1050, 0x0102, 0x0240, API_SELECTOR)
    redirect_call(code1050, 0x014B, 0x0248, API_SELECTOR)
    for operation, offsets in sites.items():
        for offset in offsets:
            redirect_call(code1098, offset, operation, API_SELECTOR)

    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x110000)
    cpu.mem_write(CODE_1098 << 4, bytes(code1098))
    cpu.mem_write(0x7000 << 4, bytes(code1050))
    cpu.mem_write(DATA + 0x96, b"\0\0")
    cpu.mem_write(DATA + 0x3D9E, struct.pack("<H", 0x0776))
    cpu.mem_write(DATA + 0xE000, struct.pack("<HH", STOP, CODE_1098))

    allocations, reads = {}, []
    next_handle, next_pointer, position = 0x6100, 0x8000, 0
    path = b"C:\\TEMP\\COTW000.TMP\0"
    opened = closed = deleted = 0

    def finish(argument_bytes, ax=0, dx=0):
        sp = cpu.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(DATA + sp, 4))
        assert return_cs in (CODE_1098, 0x7000), (hex(return_ip), hex(return_cs), hex(cpu.reg_read(UC_X86_REG_CS)), hex(cpu.reg_read(UC_X86_REG_IP)))
        cpu.reg_write(UC_X86_REG_AX, ax & 0xFFFF)
        cpu.reg_write(UC_X86_REG_DX, dx & 0xFFFF)
        cpu.reg_write(UC_X86_REG_SP, sp + 4 + argument_bytes)
        cpu.reg_write(UC_X86_REG_CS, return_cs)
        cpu.reg_write(UC_X86_REG_IP, return_ip)

    def local_allocate(size):
        nonlocal next_handle, next_pointer
        assert size > 0 and next_pointer + size < 0xE000
        handle, pointer = next_handle, next_pointer
        next_handle += 2
        next_pointer = (next_pointer + size + 15) & ~15
        allocations[handle] = {"pointer": pointer, "size": size}
        cpu.mem_write(DATA + handle, struct.pack("<H", pointer))
        cpu.mem_write(DATA + pointer, bytes(size))
        return handle

    def hook(cpu, address, size, user):
        nonlocal position, opened, closed, deleted
        if address == (CODE_1098 << 4) + STOP:
            cpu.emu_stop()
            return
        operation = next((offset for offset in sites if address == API_BASE + offset), None)
        if operation is None:
            code_base = CODE_1098 << 4
            alternate_base = 0x7000 << 4
            if not (code_base <= address < code_base + len(code1098) or
                    alternate_base <= address < alternate_base + len(code1050)):
                raise AssertionError(("unhandled far call", hex(address), hex(cpu.reg_read(UC_X86_REG_CS)),
                                      hex(cpu.reg_read(UC_X86_REG_IP))))
            return
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = DATA + sp + 4
        if operation == 0x0200:
            out_offset, out_segment, unique, prefix_offset, prefix_segment, instance = struct.unpack("<6H", cpu.mem_read(args, 12))
            assert unique == 0x0776 and prefix_offset == 0x076A and prefix_segment == DATA_SELECTOR and instance == 0
            cpu.mem_write((out_segment << 4) + out_offset, path)
            finish(12, 0x0776)
        elif operation == 0x0208:
            style, _, _, path_offset, path_segment = struct.unpack("<5H", cpu.mem_read(args, 10))
            assert style == 0 and path_segment == DATA_SELECTOR
            assert bytes(cpu.mem_read((path_segment << 4) + path_offset, 32)).split(b"\0", 1)[0] == path[:-1]
            opened += 1
            finish(10, 3)
        elif operation == 0x0210:
            file_handle, resource = struct.unpack("<2H", cpu.mem_read(args, 4))
            assert file_handle == 3 and resource == 0x076D
            finish(0, 0x0600)
        elif operation == 0x0218:
            buffer, element_size, count, stream = struct.unpack("<4H", cpu.mem_read(args, 8))
            assert stream == 0x0600, (hex(buffer), hex(element_size), hex(count), hex(stream))
            wanted = element_size * count
            available = len(payload) - position
            if short_after is not None:
                available = min(available, max(0, short_after - position))
            copied = min(wanted, available)
            if copied:
                cpu.mem_write(DATA + buffer, payload[position:position + copied])
            reads.append({"offset": position, "requested": wanted, "received": copied,
                          "itemSize": element_size, "count": count})
            position += copied
            finish(0, copied // element_size)
        elif operation == 0x0268:
            low, high, origin, stream = struct.unpack("<4H", cpu.mem_read(args, 8))
            assert stream == 0x0600 and origin == 1
            position = max(0, position + struct.unpack("<i", struct.pack("<HH", low, high))[0])
            finish(0)
        elif operation == 0x0220:
            (stream,) = struct.unpack("<H", cpu.mem_read(args, 2))
            assert stream == 0x0600
            closed += 1
            finish(0)
        elif operation == 0x0228:
            deleted += 1
            finish(0)
        elif operation == 0x0230:
            size, flags = struct.unpack("<2H", cpu.mem_read(args, 4))
            assert flags == 0x42
            finish(4, local_allocate(size))
        elif operation == 0x0238:
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            allocations.pop(handle, None)
            finish(2)
        elif operation == 0x0240:
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            assert handle in allocations
            finish(2, allocations[handle]["pointer"])
        elif operation == 0x0248:
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            assert handle in allocations
            finish(2, 1)
        elif operation == 0x0250:
            flags, new_size, handle = struct.unpack("<3H", cpu.mem_read(args, 6))
            assert flags == 0x42 and handle in allocations
            allocation = allocations[handle]
            old_pointer, old_size = allocation["pointer"], allocation["size"]
            assert next_pointer + new_size < 0xE000
            new_pointer = next_pointer
            next_pointer = (next_pointer + new_size + 15) & ~15
            cpu.mem_write(DATA + new_pointer, bytes(cpu.mem_read(DATA + old_pointer, min(old_size, new_size))))
            allocation.update(pointer=new_pointer, size=new_size)
            cpu.mem_write(DATA + handle, struct.pack("<H", new_pointer))
            finish(6, handle)
        elif operation in (0x0258, 0x0260):
            finish(2)
        else:
            raise AssertionError(hex(operation))

    cpu.hook_add(UC_HOOK_CODE, hook)
    for register, value in ((UC_X86_REG_CS, CODE_1098), (UC_X86_REG_DS, DATA_SELECTOR),
                            (UC_X86_REG_SS, DATA_SELECTOR), (UC_X86_REG_BP, 0xE800),
                            (UC_X86_REG_SP, 0xE000)):
        cpu.reg_write(register, value)
    cpu.emu_start((CODE_1098 << 4) + 0x2876, 0, count=2_000_000)
    assert cpu.reg_read(UC_X86_REG_IP) == STOP, (hex(cpu.reg_read(UC_X86_REG_CS)), hex(cpu.reg_read(UC_X86_REG_IP)), reads)

    result = cpu.reg_read(UC_X86_REG_AX) | (cpu.reg_read(UC_X86_REG_DX) << 16)
    object_table = bytes(cpu.mem_read(DATA + 0x4A66, 512))
    records = [{"handle": handle, "size": allocation["size"],
                "hex": bytes(cpu.mem_read(DATA + allocation["pointer"], allocation["size"])).hex()}
               for handle, allocation in sorted(allocations.items())]
    return {"result": result, "diskToken": struct.unpack("<H", cpu.mem_read(DATA + 0x3D9E, 2))[0],
            "localState": bytes(cpu.mem_read(DATA + 0x4EE6, 10)).hex(),
            "mapSha256": hashlib.sha256(bytes(cpu.mem_read(DATA + 0xCF2, 0x3000))).hexdigest(),
            "objectTable": object_table.hex(), "records": records, "readRequests": reads,
            "bytesConsumed": position, "opened": opened, "closed": closed, "deleted": deleted,
            "tempFilePath": path[:-1].decode("ascii"), "returnClock": result}


def execute_temp_cache_copy(source, payload, length):
    code1098 = image_segment(source, 19)
    for offset, target in ((0x2D47, 0x0100), (0x2D5F, 0x0108), (0x2D78, 0x0110),
                           (0x2DA2, 0x0118), (0x2DBB, 0x0120), (0x2DCD, 0x0128),
                           (0x2DDB, 0x0128)):
        selector = API_SELECTOR
        expected = {0x2D47: None, 0x2D5F: None, 0x2D78: 0x042E, 0x2DA2: 0x01FA,
                    0x2DBB: 0x02EA, 0x2DCD: 0x00BC, 0x2DDB: 0x00BC}[offset]
        redirect_call(code1098, offset, target, selector, expected)

    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x110000)
    cpu.mem_write(CODE_1098 << 4, bytes(code1098))
    cpu.mem_write(DATA + 0xE000, struct.pack("<4H", STOP, CODE_1098, length, SOURCE_HANDLE))
    position, reads, writes, temp_data = 0, [], [], bytearray()
    closed, open_flags, temp_name = 0, None, None
    services = {
        API_BASE + 0x0100: "get-temp",
        API_BASE + 0x0108: "open-file",
        API_BASE + 0x0110: "open-stream",
        API_BASE + 0x0118: "read",
        API_BASE + 0x0120: "write",
        API_BASE + 0x0128: "close-stream",
    }

    def finish(argument_bytes=0, result=0):
        sp = cpu.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(DATA + sp, 4))
        cpu.reg_write(UC_X86_REG_AX, result & 0xFFFF)
        cpu.reg_write(UC_X86_REG_SP, sp + 4 + argument_bytes)
        cpu.reg_write(UC_X86_REG_CS, return_cs)
        cpu.reg_write(UC_X86_REG_IP, return_ip)

    def hook(cpu, address, size, user):
        nonlocal position, closed, open_flags, temp_name
        if address == (CODE_1098 << 4) + STOP:
            cpu.emu_stop()
            return
        operation = services.get(address)
        if operation is None:
            return
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = DATA + sp + 4
        if operation == "get-temp":
            output, segment = struct.unpack("<2H", cpu.mem_read(args, 4))
            assert segment == DATA_SELECTOR
            cpu.mem_write(DATA + output, b"C:\\TEMP\\COTW000.TMP\0")
            finish(12, TEMP_TOKEN)
        elif operation == "open-file":
            values = struct.unpack("<5H", cpu.mem_read(args, 10))
            open_flags = values[0]
            assert open_flags == 0x1002 and values[2] == DATA_SELECTOR and values[4] == DATA_SELECTOR
            temp_name = bytes(cpu.mem_read(DATA + values[3], 64)).split(b"\0", 1)[0].decode("ascii")
            finish(10, TEMP_FILE_HANDLE)
        elif operation == "open-stream":
            handle, mode = struct.unpack("<2H", cpu.mem_read(args, 4))
            assert handle == TEMP_FILE_HANDLE and mode == 0x0779
            finish(result=TEMP_STREAM_HANDLE)
        elif operation == "read":
            buffer, element_size, count, handle = struct.unpack("<4H", cpu.mem_read(args, 8))
            assert handle == SOURCE_HANDLE and element_size == 1
            wanted = element_size * count
            copied = min(wanted, len(payload) - position)
            if copied:
                cpu.mem_write(DATA + buffer, payload[position:position + copied])
            reads.append({"requested": wanted, "received": copied})
            position += copied
            finish(result=copied // element_size)
        elif operation == "write":
            buffer, element_size, count, handle = struct.unpack("<4H", cpu.mem_read(args, 8))
            assert handle == TEMP_STREAM_HANDLE and element_size == 1
            written = element_size * count
            chunk = bytes(cpu.mem_read(DATA + buffer, written))
            temp_data.extend(chunk)
            writes.append({"requested": written, "written": len(chunk)})
            finish(result=len(chunk))
        elif operation == "close-stream":
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            assert handle == TEMP_STREAM_HANDLE
            closed += 1
            finish(result=0)
        else:
            raise AssertionError(operation)

    cpu.hook_add(UC_HOOK_CODE, hook)
    for register, value in ((UC_X86_REG_CS, CODE_1098), (UC_X86_REG_DS, DATA_SELECTOR),
                            (UC_X86_REG_SS, DATA_SELECTOR), (UC_X86_REG_BP, 0xE800),
                            (UC_X86_REG_SP, 0xE000)):
        cpu.reg_write(register, value)
    cpu.emu_start((CODE_1098 << 4) + 0x2D26, 0, count=500_000)
    assert cpu.reg_read(UC_X86_REG_IP) == STOP
    return {"result": cpu.reg_read(UC_X86_REG_AX), "tempName": temp_name, "openFlags": open_flags,
            "readRequests": reads, "writeRequests": writes, "tempBytes": len(temp_data),
            "tempDataSha256": hashlib.sha256(temp_data).hexdigest(), "closed": closed}


def main():
    source, cache = SOURCE.read_bytes(), CACHE.read_bytes()
    source_hash, cache_hash = hashlib.sha256(source).hexdigest(), hashlib.sha256(cache).hexdigest()
    assert source_hash == SOURCE_SHA256 and cache_hash == CACHE_SHA256
    native = execute(source, cache)
    assert native["clock"] == struct.unpack_from("<I", cache)[0]
    assert native["mapBytes"] == 0x3000 and len(native["records"]) == 37
    assert native["localState"] == cache[4:14].hex()
    assert word(bytes.fromhex(native["objectTable"]), 0) == 0
    memory_copy = execute_memory_cache_copy(source, cache, len(cache))
    memory_short = execute_memory_cache_copy(source, cache[:333], len(cache))
    temp_copy = execute_temp_cache_copy(source, cache, len(cache))
    temp_short = execute_temp_cache_copy(source, cache[:333], len(cache))
    disk_reader = execute_disk_cache_reader(source, cache)
    disk_short = execute_disk_cache_reader(source, cache, short_after=1)
    chunks = [min(0x100, len(cache) - offset) for offset in range(0, len(cache), 0x100)]
    assert memory_copy["result"] == 1 and memory_copy["destinationSha256"] == cache_hash
    assert [event["requested"] for event in memory_copy["readRequests"]] == chunks
    short_memory = cache[:0x100] + bytes([0xA5]) * (len(cache) - 0x100)
    assert memory_short["result"] == 0 and memory_short["destinationSha256"] == hashlib.sha256(short_memory).hexdigest()
    assert [event["received"] for event in memory_short["readRequests"]] == [0x100, 77]
    assert temp_copy["result"] == TEMP_TOKEN and temp_copy["openFlags"] == 0x1002 and temp_copy["closed"] == 1
    assert temp_copy["tempBytes"] == len(cache) and temp_copy["tempDataSha256"] == cache_hash
    assert [event["written"] for event in temp_copy["writeRequests"]] == chunks
    assert temp_short["result"] == 0 and temp_short["closed"] == 1 and temp_short["tempBytes"] == 0x100
    assert temp_short["tempDataSha256"] == hashlib.sha256(cache[:0x100]).hexdigest()
    assert disk_reader["result"] == struct.unpack_from("<I", cache)[0]
    assert disk_reader["diskToken"] == 0
    assert disk_reader["bytesConsumed"] == len(cache) and disk_reader["opened"] == 1
    assert disk_reader["closed"] == 1 and disk_reader["deleted"] == 1
    assert disk_reader["localState"] == native["localState"] and disk_reader["mapSha256"] == native["mapSha256"]
    assert disk_reader["objectTable"] == native["objectTable"] and disk_reader["records"] == native["records"]
    assert disk_short["result"] == 0 and disk_short["diskToken"] == 0 and disk_short["bytesConsumed"] == 1
    assert disk_short["opened"] == 1 and disk_short["closed"] == 1 and disk_short["deleted"] == 1
    assert disk_short["records"] == []
    result = {
        "sourceSha256": source_hash,
        "cacheSha256": cache_hash,
        "cacheBytes": len(cache),
        "nativeEntry": "1098:1ffc",
        "diskNativeEntry": "1098:2876",
        "nativeHelpers": ["1098:23e6", "1098:1a1c", "1098:1b82", "1098:1ca0",
                           "1098:2f04", "1098:2f8c", "1050:0066", "1050:00f0"],
        "diskReaderInstructionSlice": {
            "startOffset": 0x2876, "endOffsetExclusive": 0x2C68,
            "sha256": hashlib.sha256(image_segment(source, 19)[0x2876:0x2C68]).hexdigest(),
        },
        "codeSegments": {"selector1098": 20, "selector1040": 9, "selector1010": 3, "selector1050": 11},
        "cacheTransferEntries": ["1098:1d1e", "1098:2d26"],
        "emulator": "Unicorn UC_MODE_16; original CASTLE2 memory/disk cache readers and copy/fallback routines execute, including recursive inventory helpers and 1050:0066/00f0 cleanup. Win16 memory/file boundaries, actor registration and NE code-selector remapping are shimmed.",
        "nativeResult": native,
        "diskReader": disk_reader,
        "diskReaderShortRead": disk_short,
        "cacheTransfer": {"memory": memory_copy, "memoryShort": memory_short,
                          "tempFile": temp_copy, "tempFileShort": temp_short},
        "limits": [
            "Episode II 1098:1ffc restores a captured native Episode I town cache with no creatures or queued effects; the fixture covers 37 map-object and recursive inventory records.",
            "The cache bytes are native Episode I 10b0:1c8e output. This proves the Episode II in-memory cache reader accepts the shared byte stream, not that a full Episode II imported session or its gameplay is connected.",
            "1098:1d1e copies complete cache bytes in 256-byte chunks and refuses the incomplete second chunk; 1098:2d26 writes complete chunks to an in-memory temporary-file boundary and closes after a short read.",
            "1098:2876 restores the same unoccupied native Episode I town cache through deterministic temporary-name/open/read/close/delete and LocalAlloc shims. Its return clock, local state, map, table and all 37 record handles/bytes match 1098:1ffc and LevelStorage.DecodeUnoccupied. A first-header short read returns zero, closes/deletes the temporary file, clears its disk token and allocates no records.",
            "Creature/effect caches, failures after heap allocation, real Windows temporary-file behavior and Episode Two session ownership remain outside these fixtures.",
        ],
    }
    OUTPUT.write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps({"cacheBytes": len(cache), "clock": native["clock"],
                      "records": len(native["records"]), "mapSha256": native["mapSha256"],
                      "diskReaderBytes": disk_reader["bytesConsumed"], "diskReaderRecords": len(disk_reader["records"]),
                      "diskShortRead": disk_short["result"],
                      "memoryReadChunks": len(memory_copy["readRequests"]),
                      "tempWriteChunks": len(temp_copy["writeRequests"]),
                      "localState": native["localState"], "output": str(OUTPUT)}, indent=2))


if __name__ == "__main__":
    main()
