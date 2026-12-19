"""Execute CASTLE2 fresh-player construction and its level-zero world initializer."""
import gzip
import hashlib
import json
import struct
from pathlib import Path

from unicorn import Uc, UC_ARCH_X86, UC_MODE_16, UC_HOOK_CODE, UC_HOOK_INTR
from unicorn.x86_const import *

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "castwind/castle2/CASTLE2.EXE"
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-new-player-oracle.json.gz"
WORLD_OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-new-game-world-oracle.json.gz"
MOVEMENT_OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-player-movement-oracle.json.gz"
TRANSITION_OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-transition-oracle.json.gz"
LEVEL_TWO_ENTRY_OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level-two-entry-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
DATA_BASE = 0xD0000
RANGES = {
    "attributes": (0x4DEE, 8),
    "derived": (0x4E02, 0x4D),
    "screen": (0x4D58, 0x14),
    "statusCounters": (0x4A1E, 0x40),
    "position": (0x3D08, 8),
    "attack": (0x0090, 6),
}
WORLD_RANGES = {
    "attributes": (0x4DEE, 8),
    "derived": (0x4E02, 0x4D),
    "map": (0x0CF2, 0x3000),
    "level": (0x0096, 2),
    "levelDimensions": (0x0388, 4),
    "levelTable": (0x3D96, 0x3F0),
    "mapFocus": (0x4E22, 2),
    "mapFocusHistory": (0x4E24, 2),
    "viewCursor": (0x4D68, 4),
    "objectHandles": (0x4A66, 512),
    "playerHandle": (0x4EF0, 2),
    "clock": (0x4E0C, 8),
}
MOVEMENT_RANGES = {
    "eventCursor": (0x023A, 2),
    "focusAndHistory": (0x4E22, 4),
    "storyHistory": (0x4E34, 8),
    "clock": (0x3D0A, 4),
    "calendar": (0x4D58, 8),
    "viewX": (0x3D92, 2),
    "viewY": (0x4CEE, 2),
    "viewRight": (0x4EE4, 2),
    "viewBottom": (0x3D06, 2),
    "schedulerList": (0x4FD2, 2),
    "mode": (0x4FCE, 2),
    "random": (0x4EB2, 4),
    "objectHandles": (0x4A66, 512),
}

source = SOURCE.read_bytes()
assert hashlib.sha256(source).hexdigest() == SOURCE_HASH
ne = struct.unpack_from("<I", source, 60)[0]
table = ne + struct.unpack_from("<H", source, ne + 34)[0]
shift = struct.unpack_from("<H", source, ne + 50)[0]
segments = []
base = 0x10000
for index in range(28):
    sector, size, flags, minimum = struct.unpack_from("<4H", source, table + index * 8)
    data = source[sector << shift:(sector << shift) + size]
    address = DATA_BASE if index == 27 else base
    segments.append({"address": address, "original": data, "data": bytearray(data),
                     "flags": flags, "reloc": (sector << shift) + size})
    if index != 27:
        base = (base + max(size, minimum) + 15) & ~15
assert base < DATA_BASE

imports = {}
stub = 0
for segment in segments:
    if not segment["flags"] & 0x100:
        continue
    offset = segment["reloc"]
    count = struct.unpack_from("<H", source, offset)[0]
    for index in range(count):
        kind, flags, source_offset, target, value = struct.unpack_from("<BBHHH", source, offset + 2 + index * 8)
        assert (kind, flags) in ((2, 0), (3, 1), (5, 1))
        if flags == 0:
            replacement = segments[target - 1]["address"] >> 4
        else:
            key = (target, value)
            if key not in imports:
                imports[key] = stub * 8
                stub += 1
            replacement = imports[key]
        while source_offset != 0xFFFF:
            following = struct.unpack_from("<H", segment["original"], source_offset)[0]
            if kind == 2:
                struct.pack_into("<H", segment["data"], source_offset, replacement)
            elif kind == 3:
                struct.pack_into("<HH", segment["data"], source_offset, replacement, 0xF000)
            else:
                struct.pack_into("<H", segment["data"], source_offset, replacement)
            source_offset = following

cpu = Uc(UC_ARCH_X86, UC_MODE_16)
cpu.mem_map(0, 0x200000)
for segment in segments:
    cpu.mem_write(segment["address"], bytes(segment["data"]))
stubs = {0xF0000 + offset: key for key, offset in imports.items()}
heap = {}
next_handle = 0x6000
next_pointer = 0xF000
global_blocks = {}
next_global_handle = [0xA000]
next_global_offset = [0x1000]
next_global_segment = [0xE000]
status_calls = []
kernel_calls = []
common_dialog_calls = []
dos_calls = []
dos_file = {"data": None, "path": None, "position": 0, "opened": False}
user_calls = []
cursor_position = [0, 0]
story_page_mode = False
story_page_calls = []
story_handler_entry = {}
# Custom type 260 pages in the SHA-256 checked CASTLE2 image above.
story_page_data = {2: source[0xea080:0xea390], 3: source[0xea390:0xea820]}


def heap_end():
    return max((pointer + ((length + 15) & ~15) for handle, (pointer, length) in heap.items()
                if handle >= 0x6060), default=0xF000)

def ret(pop_bytes, ax=0):
    sp = cpu.reg_read(UC_X86_REG_SP)
    ip, cs = struct.unpack("<HH", cpu.mem_read(DATA_BASE + sp, 4))
    cpu.reg_write(UC_X86_REG_AX, ax)
    cpu.reg_write(UC_X86_REG_SP, sp + 4 + pop_bytes)
    cpu.reg_write(UC_X86_REG_CS, cs)
    cpu.reg_write(UC_X86_REG_IP, ip)


def hook(cpu, address, size, user):
    global next_handle, next_pointer
    if story_page_mode and address == segments[14]["address"] + 0x2914:
        story_handler_entry.clear()
        ds_base = cpu.reg_read(UC_X86_REG_DS) << 4
        story_handler_entry.update({f"{offset:04x}": bytes(cpu.mem_read(ds_base + offset, length)).hex()
                                    for offset, length in [(0x4000, 4), (0x3F28, 4), (0x4E36, 1),
                                                          (0x4E3A, 2), (0x4E41, 1), (0x4E43, 0x0B),
                                                          (0x4E4D, 1)]})
    if address == segments[6]["address"] + 0x00CA:
        sp = cpu.reg_read(UC_X86_REG_SP)
        window, text_pointer = struct.unpack("<HH", cpu.mem_read(DATA_BASE + sp + 4, 4))
        raw = bytearray()
        pointer = DATA_BASE + text_pointer
        while len(raw) < 512:
            value = cpu.mem_read(pointer, 1)[0]
            if value == 0:
                break
            raw.append(value)
            pointer += 1
        else:
            raise AssertionError("C2 status text is not terminated.")
        status_calls.append([window, raw.decode("latin-1")])
        ret(4)
        return
    if address not in stubs:
        return
    module, ordinal = stubs[address]
    sp = cpu.reg_read(UC_X86_REG_SP)
    args = DATA_BASE + sp + 4
    if module == 3:
        if ordinal == 1:
            flags, caption_offset, caption_segment, text_offset, text_segment, window = struct.unpack(
                "<6H", cpu.mem_read(args, 12))
            def read_far_string(segment, offset):
                raw = bytearray()
                for index in range(512):
                    value = cpu.mem_read((segment << 4) + offset + index, 1)[0]
                    if value == 0: break
                    raw.append(value)
                else: raise AssertionError("MessageBox string is unterminated")
                return raw.decode("latin-1")
            caption = read_far_string(caption_segment, caption_offset)
            message = read_far_string(text_segment, text_offset)
            user_calls.append({"name": "MESSAGEBOX", "arguments": [window, text_offset, text_segment,
                caption_offset, caption_segment, flags], "message": message, "caption": caption, "result": 1})
            ret(12, 1)
            return
        if story_page_mode and ordinal == 66:
            arguments = list(struct.unpack("<H", cpu.mem_read(args, 2)))
            story_page_calls.append(dict(name="GETDC", arguments=arguments, result=0))
            ret(2, 0)
            return
        if not story_page_mode and ordinal == 66:
            arguments = list(struct.unpack("<H", cpu.mem_read(args, 2)))
            user_calls.append(dict(name="GETDC", arguments=arguments, result=0))
            ret(2, 0)
            return
        if story_page_mode and ordinal == 41:
            arguments = list(struct.unpack("<15H", cpu.mem_read(args, 30)))
            story_page_calls.append(dict(name="CREATEWINDOW", arguments=arguments, result=0x7779))
            ret(30, 0x7779)
            return
        if story_page_mode and ordinal == 34:
            arguments = list(struct.unpack("<2H", cpu.mem_read(args, 4)))
            story_page_calls.append(dict(name="ENABLEWINDOW", arguments=arguments, result=1))
            ret(4, 1)
            return
        # Scripted traces inject no Win16 queue messages, so PEEKMESSAGE returns false.
        user_api = {109: ("PEEKMESSAGE", 12, 0), 18: ("SETCAPTURE", 2, 0), 19: ("RELEASECAPTURE", 0, 1),
                    22: ("SETFOCUS", 2, 0), 28: ("CLIENTTOSCREEN", 6, 1), 29: ("SCREENTOCLIENT", 6, 1),
                    34: ("ENABLEWINDOW", 4, 1), 69: ("SETCURSOR", 2, 0), 71: ("SHOWCURSOR", 2, 1),
                    104: ("MESSAGEBEEP", 2, 1), 124: ("UPDATEWINDOW", 2, 1), 155: ("ENABLEMENUITEM", 6, 1),
                    91: ("GETDLGITEM", 4, 0), 157: ("GETMENU", 2, 0),
                    158: ("SETMENU", 4, 1), 159: ("GETSUBMENU", 4, 0),
                    151: ("LOADCURSOR", 6, 0x1234), 152: ("LOADICON", 6, 0x1234),
                    160: ("DRAWMENUBAR", 2, 1), 174: ("LOADICON", 6, 0x1234),
                    175: ("LOADBITMAP", 6, 0x1234), 64: ("SETSCROLLRANGE", 10, 1),
                    61: ("SCROLLWINDOW", 14, 1), 62: ("SETSCROLLPOS", 8, 1),
                    72: ("SETRECT", 12, 1), 125: ("INVALIDATERECT", 8, 1),
                    410: ("MODIFYMENU", 12, 1), 414: ("INSERTMENU", 12, 1)}
        if ordinal == 17:
            pointer, segment = struct.unpack("<2H", cpu.mem_read(args, 4))
            cpu.mem_write((segment << 4) + pointer, struct.pack("<2h", *cursor_position))
            user_calls.append(dict(name="GETCURSORPOS", arguments=[pointer, segment], result=1, cursor=cursor_position.copy()))
            ret(4, 1)
            return
        if ordinal == 70:
            call_args = list(struct.unpack("<2H", cpu.mem_read(args, 4)))
            user_calls.append(dict(name="SETCURSORPOS", arguments=call_args, result=1))
            ret(0, 1)
            return
        if ordinal == 35:
            call_args = list(struct.unpack("<H", cpu.mem_read(args, 2)))
            assert call_args == [0], ("unmodeled IsWindowEnabled handle", call_args)
            user_calls.append(dict(name="ISWINDOWENABLED", arguments=call_args, result=0))
            ret(2, 0)
            return
        assert ordinal in user_api, ("unexpected USER import", ordinal,
                                     hex(cpu.reg_read(UC_X86_REG_CS)), hex(cpu.reg_read(UC_X86_REG_IP)))
        name, pop_bytes, result = user_api[ordinal]
        call_args = list(struct.unpack("<" + "H" * (pop_bytes // 2), cpu.mem_read(args, pop_bytes)))
        user_calls.append(dict(name=name, arguments=call_args, result=result))
        if ordinal == 72:
            bottom, right, top, left, offset, segment = call_args
            cpu.mem_write((segment << 4) + offset, struct.pack("<4H", left, top, right, bottom))
        ret(pop_bytes, result)
        return
    if module == 2 and ordinal == 69:
        ret(2, 1)
        return
    if module == 2 and ordinal == 128:
        number, numerator, denominator = struct.unpack("<3h", cpu.mem_read(args, 6))
        value = -1 if denominator == 0 else (number * numerator + (denominator // 2 if number * numerator >= 0 else -(denominator // 2))) // denominator
        user_calls.append(dict(name="MULDIV", arguments=[number, numerator, denominator], result=value))
        ret(6, value)
        return
    if module == 4 and ordinal == 1:
        (structure_offset, structure_segment) = struct.unpack("<2H", cpu.mem_read(args, 4))
        structure_address = (structure_segment << 4) + structure_offset
        structure = bytes(cpu.mem_read(structure_address, 0x48))
        assert struct.unpack_from("<H", structure)[0] == 0x48, structure.hex()
        file_offset, file_segment = struct.unpack_from("<2H", structure, 0x18)
        max_file = struct.unpack_from("<H", structure, 0x1C)[0]
        filename = b"C2SAVE.SAV\0"
        assert max_file >= len(filename), (max_file, structure.hex())
        cpu.mem_write((file_segment << 4) + file_offset, filename)
        common_dialog_calls.append({"ordinal": ordinal, "structure": [structure_segment, structure_offset],
            "structureBytes": structure.hex(), "fileBuffer": [file_segment, file_offset],
            "maxFile": max_file, "selectedPath": filename[:-1].decode("ascii")})
        ret(4, 1)
        return
    assert module == 1, ("unexpected imported module", module, ordinal,
                         hex(cpu.reg_read(UC_X86_REG_CS)), hex(cpu.reg_read(UC_X86_REG_IP)))
    if ordinal == 88:
        source_offset, source_segment, destination_offset, destination_segment = struct.unpack(
            "<4H", cpu.mem_read(args, 8))
        source_address = (source_segment << 4) + source_offset
        destination_address = (destination_segment << 4) + destination_offset
        raw = bytearray()
        for index in range(0x1000):
            value = cpu.mem_read(source_address + index, 1)[0]
            raw.append(value)
            if value == 0:
                break
        else:
            raise AssertionError("KERNEL LSTRCPY source is unterminated")
        cpu.mem_write(destination_address, bytes(raw))
        kernel_calls.append({"name": "LSTRCPY", "source": [source_segment, source_offset],
                             "destination": [destination_segment, destination_offset], "bytes": raw.hex()})
        ret(8, destination_offset)
        cpu.reg_write(UC_X86_REG_DX, destination_segment)
        return
    if story_page_mode and ordinal == 60:
        arguments = list(struct.unpack("<5H", cpu.mem_read(args, 10)))
        assert arguments in ([260, 0, page, 0, 0] for page in story_page_data), arguments
        story_page_calls.append(dict(name="FINDRESOURCE", arguments=arguments, result=0x7777))
        cpu.mem_write(0xE0000, story_page_data[arguments[2]] + b"\0")
        ret(10, 0x7777)
        return
    if story_page_mode and ordinal == 61:
        arguments = list(struct.unpack("<2H", cpu.mem_read(args, 4)))
        assert arguments == [0x7777, 0], arguments
        story_page_calls.append(dict(name="LOADRESOURCE", arguments=arguments, result=0x7778))
        ret(4, 0x7778)
        return
    if story_page_mode and ordinal == 62:
        arguments = list(struct.unpack("<4H", cpu.mem_read(args, 8)))
        assert arguments[0] == 0x7778, arguments
        story_page_calls.append(dict(name="LOCKRESOURCE", arguments=arguments, result=[0, 0xE000]))
        ret(2, 0)
        cpu.reg_write(UC_X86_REG_DX, 0xE000)
        return
    if story_page_mode and ordinal == 19:
        arguments = list(struct.unpack("<3H", cpu.mem_read(args, 6)))
        assert arguments[0] == 0x7778, arguments
        story_page_calls.append(dict(name="GLOBALUNLOCK", arguments=arguments, result=1))
        ret(2, 1)
        return
    if ordinal == 5:
        length, flags = struct.unpack("<HH", cpu.mem_read(args, 4))
        assert flags == 0x42 and length > 0 and (next_handle >= 0x6060 or length <= 512), (length, flags)
        handle = next_handle
        next_handle += 2
        if handle < 0x6060:
            pointer = 0x7000 + (handle - 0x6000) // 2 * 512
            assert pointer + length <= 0xD000, ("synthetic LocalAlloc would overlap the native stack", hex(pointer), length)
        else:
            pointer = next_pointer
            next_pointer += (length + 15) & ~15
            assert next_pointer <= 0x10000, ("synthetic LocalAlloc exhausted its stack-safe range", hex(pointer), length)
        overlaps = [(key, old_pointer, old_length) for key, (old_pointer, old_length) in heap.items()
                    if key != handle and pointer < old_pointer + old_length and old_pointer < pointer + length]
        assert not overlaps, (hex(handle), hex(pointer), length, overlaps)
        heap[handle] = (pointer, length)
        cpu.mem_write(DATA_BASE + handle, struct.pack("<H", pointer))
        cpu.mem_write(DATA_BASE + pointer, bytes(length))
        ret(4, handle)
    elif ordinal == 6:
        flags, length, handle = struct.unpack("<HHH", cpu.mem_read(args, 6))
        assert flags == 0x42 and length > 0 and (handle >= 0x6060 or length <= 512), (flags, length, handle)
        pointer, old_length = heap[handle]
        if length > old_length:
            if handle < 0x6060:
                cpu.mem_write(DATA_BASE + pointer + old_length, bytes(length - old_length))
            else:
                pointer = next_pointer
                next_pointer += (length + 15) & ~15
                assert next_pointer <= 0x10000, ("synthetic LocalReAlloc exhausted its stack-safe range", hex(pointer), length)
                cpu.mem_write(DATA_BASE + pointer, bytes(cpu.mem_read(DATA_BASE + heap[handle][0], old_length)) + bytes(length - old_length))
                cpu.mem_write(DATA_BASE + handle, struct.pack("<H", pointer))
        heap[handle] = (pointer, length)
        ret(6, handle)
    elif ordinal == 7:
        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]
        heap.pop(handle)
        ret(2)
    elif ordinal == 8:
        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]
        # Fixed local blocks use their DS pointer as the handle.
        ret(2, heap[handle][0] if handle in heap else handle)
    elif ordinal == 9:
        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]
        ret(2)
    elif ordinal == 132:
        # FUN_1000:0000 tests only WF_PMODE when capturing this Win16 startup path.
        assert segments[0]["original"][0x1B:0x1D] == bytes.fromhex("a801")
        ret(0, 1)
        cpu.reg_write(UC_X86_REG_DX, 0)
    elif ordinal == 15:
        low, high, flags = struct.unpack("<3H", cpu.mem_read(args, 6))
        length = low | high << 16
        assert flags == 0x42 and length > 0, (flags, length)
        if next_global_offset[0] + length > 0x10000:
            next_global_segment[0] += 0x1000
            next_global_offset[0] = 0x1000
        handle, pointer, segment = next_global_handle[0], next_global_offset[0], next_global_segment[0]
        next_global_handle[0] += 2
        next_global_offset[0] += (length + 15) & ~15
        assert next_global_offset[0] <= 0x10000 and segment <= 0xFFFF, ("synthetic GlobalAlloc exhausted far memory", length)
        start, end = segment * 16 + pointer, segment * 16 + pointer + length
        assert not any(start < item["address"] + len(item["data"]) and item["address"] < end for item in segments)
        assert not any(start < other["segment"] * 16 + other["offset"] + other["length"] and
                       other["segment"] * 16 + other["offset"] < end for other in global_blocks.values())
        global_blocks[handle] = {"offset": pointer, "length": length, "segment": segment}
        cpu.mem_write(segment * 16 + pointer, bytes(length))
        ret(6, handle)
    elif ordinal == 16:
        flags, low, high, handle = struct.unpack("<4H", cpu.mem_read(args, 8))
        length = low | high << 16
        assert flags == 0x42 and length > 0 and handle in global_blocks, (flags, length, handle)
        block = global_blocks[handle]
        previous = bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], min(block["length"], length)))
        if block["offset"] + length > 0x10000:
            # Keep synthetic far pointers inside a valid 16-bit selector.
            segment = 0x5000
            start, end = segment * 16, segment * 16 + length
            assert not any(start < item["address"] + len(item["data"]) and item["address"] < end for item in segments)
            assert not any(start < other["segment"] * 16 + other["offset"] + other["length"] and
                           other["segment"] * 16 + other["offset"] < end
                           for key, other in global_blocks.items() if key != handle)
            block["segment"], block["offset"] = segment, 0
            next_global_segment[0] = segment + 0x1000
            next_global_offset[0] = (length + 15) & ~15
            assert next_global_segment[0] <= 0xFFFF and next_global_offset[0] <= 0x10000
        cpu.mem_write(block["segment"] * 16 + block["offset"], previous + bytes(max(0, length - len(previous))))
        block["length"] = length
        ret(8, handle)
    elif ordinal == 17:
        (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
        assert handle in global_blocks, ("GlobalFree unknown handle", handle)
        global_blocks.pop(handle)
        ret(2, 0)
    elif ordinal == 18:
        (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
        assert handle in global_blocks, ("GlobalLock unknown handle", handle)
        ret(2, global_blocks[handle]["offset"])
        cpu.reg_write(UC_X86_REG_DX, global_blocks[handle]["segment"])
    elif ordinal == 19:
        (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
        assert handle in global_blocks, ("GlobalUnlock unknown handle", handle)
        ret(2, 1)
    elif ordinal == 20:
        (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
        assert handle in global_blocks, ("GlobalSize unknown handle", handle)
        ret(2, global_blocks[handle]["length"])
    else:
        raise AssertionError(("unexpected KERNEL import", ordinal))


cpu.hook_add(UC_HOOK_CODE, hook)

def dos_interrupt(cpu, interrupt, _user):
    if interrupt != 0x21:
        raise AssertionError(("unexpected DOS interrupt", interrupt, dos_file["path"]))
    ax = cpu.reg_read(UC_X86_REG_AX)
    ah, al = ax >> 8, ax & 0xff
    if dos_file["data"] is None and ah == 0x2A:
        cpu.reg_write(UC_X86_REG_AX, 0x2A05)
        cpu.reg_write(UC_X86_REG_CX, 2026)
        cpu.reg_write(UC_X86_REG_DX, 0x0A17)
        return
    if dos_file["data"] is None and ah == 0x2C:
        cpu.reg_write(UC_X86_REG_CX, 0x0A14)
        cpu.reg_write(UC_X86_REG_DX, 0x1E28)
        return
    if dos_file["data"] is None:
        raise AssertionError(("unexpected DOS file interrupt", interrupt, hex(ax), dos_file["path"]))
    dx = cpu.reg_read(UC_X86_REG_DX)
    bx = cpu.reg_read(UC_X86_REG_BX)
    ds = cpu.reg_read(UC_X86_REG_DS)
    def success(value=0):
        cpu.reg_write(UC_X86_REG_AX, value & 0xffff)
        cpu.reg_write(UC_X86_REG_EFLAGS, cpu.reg_read(UC_X86_REG_EFLAGS) & ~1)
    if ah == 0x3d:
        raw = bytearray()
        for index in range(260):
            value = cpu.mem_read((ds << 4) + dx + index, 1)[0]
            if value == 0: break
            raw.append(value)
        else: raise AssertionError("DOS open path is unterminated")
        path = raw.decode("ascii")
        assert path == "C2SAVE.SAV" and not dos_file["opened"], ("DOS open path", path,
            hex(cpu.reg_read(UC_X86_REG_CS)), hex(cpu.reg_read(UC_X86_REG_IP)),
            hex(ds), hex(dx), hex(cpu.reg_read(UC_X86_REG_BP)),
            bytes(cpu.mem_read((ds << 4) + dx, 32)).hex(), common_dialog_calls)
        dos_file.update(path=path, position=0, opened=True)
        dos_calls.append({"function": "open", "mode": al, "path": path, "handle": 5})
        success(5)
    elif ah == 0x44 and al == 0:
        assert bx == 5 and dos_file["opened"], (ah, al, bx, dos_file)
        cpu.reg_write(UC_X86_REG_DX, 0)
        dos_calls.append({"function": "ioctl-device-info", "handle": bx, "device": False})
        success()
    elif ah == 0x43 and al == 0:
        raw = bytearray()
        for index in range(260):
            value = cpu.mem_read((ds << 4) + dx + index, 1)[0]
            if value == 0: break
            raw.append(value)
        else: raise AssertionError("DOS attribute path is unterminated")
        assert raw.decode("ascii") == dos_file["path"], (raw, dos_file["path"])
        cpu.reg_write(UC_X86_REG_CX, 0)
        dos_calls.append({"function": "get-attributes", "path": dos_file["path"], "attributes": 0})
        success()
    elif ah == 0x3f:
        count = cpu.reg_read(UC_X86_REG_CX)
        assert bx == 5 and dos_file["opened"], (ah, bx, dos_file)
        start = dos_file["position"]
        data = dos_file["data"][start:start + count]
        cpu.mem_write((ds << 4) + dx, data)
        dos_file["position"] += len(data)
        dos_calls.append({"function": "read", "handle": bx, "offset": start,
                          "requested": count, "returned": len(data)})
        success(len(data))
    elif ah == 0x42:
        origin = al
        displacement = ((cpu.reg_read(UC_X86_REG_CX) << 16) | dx)
        if displacement & 0x80000000: displacement -= 0x100000000
        assert bx == 5 and dos_file["opened"] and origin in (0, 1, 2), (ah, bx, origin, dos_file)
        base = 0 if origin == 0 else dos_file["position"] if origin == 1 else len(dos_file["data"])
        position = base + displacement
        assert 0 <= position <= len(dos_file["data"]), (origin, displacement, position)
        dos_file["position"] = position
        dos_calls.append({"function": "seek", "handle": bx, "origin": origin, "position": position})
        cpu.reg_write(UC_X86_REG_DX, position >> 16)
        success(position)
    elif ah == 0x3e:
        assert bx == 5 and dos_file["opened"], (ah, bx, dos_file)
        dos_file["opened"] = False
        dos_calls.append({"function": "close", "handle": bx})
        success()
    else:
        raise AssertionError(("unsupported DOS file function", hex(ax), hex(bx), hex(dx), hex(ds)))

cpu.hook_add(UC_HOOK_INTR, dos_interrupt)
initial_data = bytes(segments[27]["data"])
seed = 0x12345678


def rand(bound):
    global seed
    seed = (1664525 * seed + 1013904223) & 0xFFFFFFFF
    return (seed >> 8) % bound


attributes = [[45] * 4]
for index in range(4):
    for value in (20, 72):
        values = [45] * 4
        values[index] = value
        attributes.append(values)
while len(attributes) < 73:
    values = [20 + rand(53) for _ in range(4)]
    if 130 <= sum(values) <= 230:
        attributes.append(values)

digest = hashlib.sha256()
cases = []
for values in attributes:
    heap.clear()
    next_handle = 0x6000
    next_pointer = 0xF000
    status_calls.clear()
    cpu.mem_write(DATA_BASE, bytes(0x10000))
    cpu.mem_write(DATA_BASE, initial_data)
    cpu.mem_write(DATA_BASE + 0x4DF2, bytes(values))
    for register, value in ((UC_X86_REG_CS, segments[1]["address"] >> 4),
                             (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                             (UC_X86_REG_BP, 0xF800), (UC_X86_REG_SP, 0xF000)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[1]["address"] + 0x3168, segments[1]["address"] + 0x32F7, count=100000)
    assert cpu.reg_read(UC_X86_REG_CS) == segments[1]["address"] >> 4
    assert cpu.reg_read(UC_X86_REG_IP) == 0x32F7 and cpu.reg_read(UC_X86_REG_SP) == 0xEFF2
    records = [dict(handle=handle, length=length,
                    hex=bytes(cpu.mem_read(DATA_BASE + pointer, length)).hex())
               for handle, (pointer, length) in sorted(heap.items())]
    player_handle = struct.unpack("<H", cpu.mem_read(DATA_BASE + 0x4EF0, 2))[0]
    assert player_handle == 0x6000 and len(records) == 8
    state = {name: bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
             for name, (offset, length) in RANGES.items()}
    assert status_calls == [[0, "You feel more resistant to Drain Life!"]]

    digest.update(bytes(values))
    digest.update(struct.pack("<H", len(records)))
    for record in records:
        raw = bytes.fromhex(record["hex"])
        digest.update(struct.pack("<HH", record["handle"], record["length"]) + raw)
    digest.update(struct.pack("<H", player_handle))
    for name in RANGES:
        digest.update(bytes.fromhex(state[name]))
    cases.append(dict(attributes=values, allocations=records, playerHandle=player_handle,
                      state=state, statusCalls=status_calls.copy()))

slice_ranges = [
    ("1008:3168", 1, 0x3168, 529), ("1030:00ca", 6, 0x00CA, 318),
    ("1030:0546", 6, 0x0546, 116), ("1040:1f56", 8, 0x1F56, 83),
    ("1040:1faa", 8, 0x1FAA, 31), ("1050:1362", 10, 0x1362, 212),
    ("1050:1a78", 10, 0x1A78, 151), ("1050:1b10", 10, 0x1B10, 126),
    ("1050:1cfc", 10, 0x1CFC, 143), ("1068:070a", 13, 0x070A, 1984),
    ("1068:1094", 13, 0x1094, 685), ("1068:1372", 13, 0x1372, 228),
    ("1068:14a6", 13, 0x14A6, 440), ("1068:1664", 13, 0x1664, 124),
]
instruction_slices = {}
for name, index, offset, length in slice_ranges:
    raw = segments[index]["original"][offset:offset + length]
    assert len(raw) == length
    instruction_slices[name] = dict(segmentIndex=index, offset=offset, length=length,
                                     sha256=hashlib.sha256(raw).hexdigest())

result = dict(
    sourceSha256=SOURCE_HASH,
    cases=cases,
    resultSha256=digest.hexdigest(),
    generator="Default45x4; each attribute20/72 with others45; then deterministic LCG candidates20+Rand53 accepted if sum130..230; Rand=(seed>>8)%n after1664525*seed+1013904223 mod32",
    encoding="Each case: attributes4; allocation count uint16; each sorted handle,length uint16 and raw record; player handle uint16; then state ranges in JSON order.",
    instructionSlices=instruction_slices,
    emulator="Unicorn UC_MODE_16; original CASTLE2 instructions 1008:3168..32f7 and their native item/effect calls execute; logical LocalAlloc/ReAlloc/Lock/Unlock and the 1030:00ca status-renderer boundary are shimmed; no host APIs or files are called.",
    limitations=[
        "Uses the supplied CASTLE2 executable and starts from its fresh data segment with four dialog attributes.",
        "Stops before 1008:32f7's first inventory-window creation call and does not build a world or session.",
        "1030:00ca display-buffer/desktop drawing side effects are not reconstructed; the call's window and exact text are captured.",
    ],
)
OUTPUT.parent.mkdir(parents=True, exist_ok=True)
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, indent=2)
    output.write("\n")
print(json.dumps({"cases": len(cases), "resultSha256": result["resultSha256"],
                  "firstStatusCalls": cases[0]["statusCalls"], "output": str(OUTPUT)}, indent=2))

# CREATECHARDLGPROC initializes the C2 level table and enters its fixed level-zero world after creation.
heap.clear()
next_handle = 0x6000
next_pointer = 0xF000
status_calls.clear()
user_calls.clear()
cpu.mem_write(DATA_BASE, bytes(0x10000))
cpu.mem_write(DATA_BASE, initial_data)
cpu.mem_write(DATA_BASE + 0x4DF2, bytes([45] * 4))
for register, value in ((UC_X86_REG_CS, segments[1]["address"] >> 4),
                        (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                        (UC_X86_REG_BP, 0xF800), (UC_X86_REG_SP, 0xF000)):
    cpu.reg_write(register, value)
cpu.emu_start(segments[1]["address"] + 0x3168, segments[1]["address"] + 0x32F7, count=100000)
assert cpu.reg_read(UC_X86_REG_CS) == segments[1]["address"] >> 4
assert cpu.reg_read(UC_X86_REG_IP) == 0x32F7 and cpu.reg_read(UC_X86_REG_SP) == 0xEFF2

WORLD_STOP = 0x2F00
world_selector = segments[7]["address"] >> 4
world_stop_address = segments[7]["address"] + WORLD_STOP

def stop_world(cpu, address, size, user):
    if address == world_stop_address:
        cpu.emu_stop()

cpu.hook_add(UC_HOOK_CODE, stop_world)

def invoke_world(offset, arguments=()):
    stack = 0xE000
    cpu.mem_write(DATA_BASE + stack, struct.pack("<HH", WORLD_STOP, world_selector) +
                  struct.pack("<" + "H" * len(arguments), *arguments))
    for register, value in ((UC_X86_REG_CS, world_selector), (UC_X86_REG_DS, 0xD000),
                            (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xE800),
                            (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[7]["address"] + offset, 0, count=3_000_000)
    assert cpu.reg_read(UC_X86_REG_CS) == world_selector and cpu.reg_read(UC_X86_REG_IP) == WORLD_STOP

invoke_world(0x0000)
invoke_world(0x07D4, (0, 0, 0))
assert len(heap) == 41, ("expected eight player and 33 level-zero records", len(heap))

world_allocations = [dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(DATA_BASE + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())]
world_state = {name: bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
               for name, (offset, length) in WORLD_RANGES.items()}
assert world_state["level"] == "0000" and world_state["mapFocus"] == "171c", (world_state["level"], world_state["mapFocus"], world_state["levelDimensions"])
assert len(user_calls) == 23, ("unexpected bounded C2 UI call count", len(user_calls))

world_slices = {
    "levelTableInitialization": (7, 0x0000, 0x002B),
    "levelWorldInitialization": (7, 0x07D4, 461),
    "fixedAreaDispatch": (7, 0x09D0, 0x51),
    "tileBitmapSelection": (17, 0x21AA, 125),
}
world_instruction_slices = {
    name: dict(segmentIndex=index, offset=offset, length=length,
               sha256=hashlib.sha256(segments[index]["original"][offset:offset + length]).hexdigest())
    for name, (index, offset, length) in world_slices.items()
}
world_digest = hashlib.sha256()
for name in WORLD_RANGES:
    world_digest.update(bytes.fromhex(world_state[name]))
for allocation in world_allocations:
    raw = bytes.fromhex(allocation["hex"])
    world_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
world_digest.update(json.dumps(user_calls, separators=(",", ":")).encode())
world_result = dict(
    sourceSha256=SOURCE_HASH,
    attributes=[45, 45, 45, 45],
    allocations=world_allocations,
    state=world_state,
    statusCalls=status_calls,
    userCalls=user_calls,
    instructionSlices=world_instruction_slices,
    resultSha256=world_digest.hexdigest(),
    emulator="Unicorn UC_MODE_16; original CASTLE2 1008:3168..32f7, 1038:0000 and 1038:07d4 execute with their native constructors, bookkeeping and map/object initialization. Successful local movable-memory calls, LOADBITMAP, SETSCROLLRANGE, INVALIDATERECT and the 1030:00ca status-text renderer are bounded shims.",
    limitations=[
        "Starts from the supplied CASTLE2 data segment with the four native dialog attributes set to45.",
        "The CREATECHARDLGPROC dialog itself, inventory-window creation after1008:32f7, post-start page, timer callback and later gameplay are not executed.",
        "Bitmap and window handles are presentation shims; no Windows drawing or actual window pixels are represented.",
    ],
)
with gzip.open(WORLD_OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(world_result, output, indent=2)
    output.write("\n")
print(json.dumps({"worldRecords": len(world_allocations), "worldUiCalls": len(user_calls),
                  "worldResultSha256": world_result["resultSha256"], "worldOutput": str(WORLD_OUTPUT)}, indent=2))

# The C2 player action handler and scheduler execute from the recovered fresh-world state.
movement_slices = {
    "playerAction": (5, 0x0000, 0x03E0),
    "mapFocusAndViewport": (5, 0x0464, 0x0128),
    "terrainEntry": (5, 0x0804, 0x0050),
    "directionOffsets": (8, 0x11AC, 0x00B8),
    "actionTime": (8, 0x10FA, 0x0043),
    "timeScaling": (8, 0x10B6, 0x0043),
    "timeAndScheduler": (8, 0x0BB6, 0x039C),
    "tileAppearance": (17, 0x224E, 0x003F),
    "tilePassability": (17, 0x230A, 0x0027),
    "areaInvalidation": (17, 0x122E, 0x0087),
    "keepStoryHandler": (14, 0x2914, 332),
    "textPageOpen": (14, 0x1BBE, 348),
    "textPageWindowProc": (14, 0x1D1A, 815),
    "textPageParser": (14, 0x20EA, 245),
    "keepStoryLocation": (5, 0x1162, 110),
}
movement_instruction_slices = {
    name: dict(segmentIndex=index, offset=offset, length=length,
               sha256=hashlib.sha256(segments[index]["original"][offset:offset + length]).hexdigest())
    for name, (index, offset, length) in movement_slices.items()
}
movement_start_data = bytes(cpu.mem_read(DATA_BASE, 0x10000))
movement_start_heap = dict(heap)
movement_selector = segments[7]["address"] >> 4
movement_actions = [1, 5, 2, 4, 5, 1, 3, 3, 3, 7, 7, 3, 7, 3, 7, 3, 7, 3, 7, 3, 7, 3, 7, 3]
movement_cases = []
for movement_step, action in enumerate(movement_actions):
    user_calls.clear()
    stack = 0xE000
    cpu.mem_write(DATA_BASE + stack, struct.pack("<HHH", WORLD_STOP, movement_selector, action))
    for register, value in ((UC_X86_REG_CS, segments[5]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[5]["address"], 0, count=3_000_000)
    assert cpu.reg_read(UC_X86_REG_CS) == movement_selector
    assert cpu.reg_read(UC_X86_REG_IP) == WORLD_STOP and cpu.reg_read(UC_X86_REG_SP) == stack + 6
    state = {name: bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
             for name, (offset, length) in MOVEMENT_RANGES.items()}
    calls = user_calls.copy()
    assert [call["name"] for call in calls] == ["SETRECT", "INVALIDATERECT"], (movement_step, action, calls)
    movement_cases.append(dict(action=action, state=state, userCalls=calls,
                               mapSha256=hashlib.sha256(bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000))).hexdigest()))

successful_map = bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000))
assert successful_map == bytes.fromhex(world_state["map"]), "C2 ordinary movement changed the native map."
successful_allocations = [dict(handle=handle, length=length,
                               hex=bytes(cpu.mem_read(DATA_BASE + pointer, length)).hex())
                         for handle, (pointer, length) in sorted(heap.items())]
assert successful_allocations == world_allocations, "C2 ordinary movement changed one of the 41 native heap records."

blocked_cases = []
for action in (6,):
    cpu.mem_write(DATA_BASE, movement_start_data)
    heap.clear()
    heap.update(movement_start_heap)
    next_pointer = heap_end()
    user_calls.clear()
    stack = 0xE000
    cpu.mem_write(DATA_BASE + stack, struct.pack("<HHH", WORLD_STOP, movement_selector, action))
    for register, value in ((UC_X86_REG_CS, segments[5]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[5]["address"], 0, count=3_000_000)
    assert cpu.reg_read(UC_X86_REG_CS) == movement_selector
    assert cpu.reg_read(UC_X86_REG_IP) == WORLD_STOP and cpu.reg_read(UC_X86_REG_SP) == stack + 6
    state = {name: bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
             for name, (offset, length) in MOVEMENT_RANGES.items()}
    assert state == {name: bytes(movement_start_data[offset:offset + length]).hex()
                     for name, (offset, length) in MOVEMENT_RANGES.items()}, (action, state)
    assert user_calls == [], (action, user_calls)
    assert bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000)) == successful_map
    blocked_allocations = [dict(handle=handle, length=length,
                                hex=bytes(cpu.mem_read(DATA_BASE + pointer, length)).hex())
                           for handle, (pointer, length) in sorted(heap.items())]
    assert blocked_allocations == world_allocations, (action, "blocked movement changed native allocations")
    blocked_cases.append(dict(action=action, state=state,
                              mapSha256=hashlib.sha256(bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000))).hexdigest()))

story_page_mode = True
gifts = {
    10: (0x3f28, "0b05581b0000000083033200010c00000a0000000000020c000002000000000000000000000000000000"),
    13: (0x4000, "090418790000000083033200380c00000f0000000000030c00000f000000000000000000000000000000"),
}
story_page_data.update({10: source[0xebbd0:0xebef0], 13: source[0xec220:0xec520], 7: source[0xeb450:0xeb880], 22: source[0xecf50:0xed1b0], 25: source[0xed700:0xeda00]})
thrones = (6, 15, 17, 19, 21, 24)
for action, seen, page in ((7, (), 10), (7, (), 13), (7, thrones, 25), (7, thrones + (25,), 22),
                           (7, thrones + (25, 22), 7), (7, thrones + (25, 22, 7), 0),
                           (7, (), 2), (8, (2,), 0), (8, (), 2)):
    story_page_calls.clear()
    user_calls.clear()
    cpu.mem_write(DATA_BASE, movement_start_data)
    if page in gifts:
        cpu.mem_write(DATA_BASE + gifts[page][0], bytes([1]))
        next_handle = 0x6000 + len(movement_start_heap) * 2
    for flag in seen:
        cpu.mem_write(DATA_BASE + 0x4e34 + flag, bytes([1]))
    if 6 in seen:
        cpu.mem_write(DATA_BASE + 0x4d68, struct.pack("<I", 60000))
    heap.clear()
    heap.update(movement_start_heap)
    next_pointer = heap_end()
    stack = 0xE000
    cpu.mem_write(DATA_BASE + stack, struct.pack("<HHH", WORLD_STOP, movement_selector, action))
    for register, value in ((UC_X86_REG_CS, segments[5]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[5]["address"], 0, count=3_000_000)
    assert cpu.reg_read(UC_X86_REG_CS) == movement_selector
    assert cpu.reg_read(UC_X86_REG_IP) == WORLD_STOP and cpu.reg_read(UC_X86_REG_SP) == stack + 6
    story_event_state = {name: bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
                         for name, (offset, length) in MOVEMENT_RANGES.items()}
    if page in gifts:
        assert cpu.mem_read(DATA_BASE + 0x4fca, 4) == struct.pack("<I", 1)
        assert cpu.mem_read(DATA_BASE + 0xcf4 + (23 * 64 + 28) * 3, 1) == bytes([34])
        assert cpu.mem_read(DATA_BASE + heap[0x6052][0], heap[0x6052][1]).hex() == gifts[page][1]
        assert cpu.mem_read(DATA_BASE + heap[0x6054][0], 8) == struct.pack("<4H", 0, 0x6056, 0, 0)
        assert cpu.mem_read(DATA_BASE + heap[0x6056][0] + 43, 2) == struct.pack("<H", 0x6052)
        continue
    if 6 in seen:
        assert cpu.mem_read(DATA_BASE + 0x4d68, 4) == struct.pack("<I", 70000 if page == 7 else 60000)
    if page:
        assert story_page_calls[0]["arguments"] == [260, 0, page, 0, 0]
        assert cpu.mem_read(DATA_BASE + 0x4e34 + page, 1) == bytes([1])
    if action == 7:
        assert story_event_state["focusAndHistory"] == "171b171c"
        assert story_event_state["eventCursor"] == "0300"
    if not page:
        assert not story_page_calls and user_calls[-1]["name"] == "MESSAGEBOX"
        assert user_calls[-1]["message"] == "The gate is closed"
        if action == 8: revisit_state = story_event_state
assert revisit_state == story_event_state
for page in (7, 10, 13, 22, 25): del story_page_data[page]
story_event_map = bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000))
story_event_allocations = [dict(handle=handle, length=length,
                                hex=bytes(cpu.mem_read(DATA_BASE + pointer, length)).hex())
                           for handle, (pointer, length) in sorted(heap.items())]
story_handler_offsets = [(0x4000, 4), (0x3F28, 4), (0x4E36, 1), (0x4E41, 1), (0x4E43, 0x0B),
                         (0x4E4D, 1), (0x4E3A, 2)]
story_handler_before = {f"{offset:04x}": movement_start_data[offset:offset + length].hex()
                        for offset, length in story_handler_offsets}
story_handler_after = {f"{offset:04x}": bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
                       for offset, length in story_handler_offsets}
assert story_event_map == successful_map, "C2 keep story event changed the native map."
assert story_event_allocations == world_allocations, "C2 keep story event changed native heap records."
assert [call["name"] for call in user_calls] == ["SETRECT", "INVALIDATERECT", "UPDATEWINDOW"], user_calls
assert [call["name"] for call in story_page_calls] == [
    "FINDRESOURCE", "LOADRESOURCE", "LOCKRESOURCE", "GETDC", "GLOBALUNLOCK", "CREATEWINDOW", "ENABLEWINDOW"
], story_page_calls
assert story_page_calls[0]["arguments"] == [260, 0, 2, 0, 0]
story_page_text = bytearray()
for offset in range(len(story_page_data[2]) + 1):
    value = cpu.mem_read(0xE0000 + offset, 1)[0]
    if value == 0:
        break
    story_page_text.append(value)
else:
    raise AssertionError("Native C2 keep page text is not terminated.")
story_event = dict(
    action=8,
    state=story_event_state,
    userCalls=user_calls.copy(),
    pageCalls=story_page_calls.copy(),
    pageText=story_page_text.decode("latin-1"),
    pageTextSha256=hashlib.sha256(story_page_text).hexdigest(),
    handlerDataBefore=story_handler_before,
    handlerDataAtEntry=story_handler_entry.copy(),
    handlerDataAfter=story_handler_after,
    mapSha256=hashlib.sha256(story_event_map).hexdigest(),
    allocations=story_event_allocations,
)
story_page_mode = False

movement_allocations = [dict(handle=handle, length=length,
                             hex=bytes(cpu.mem_read(DATA_BASE + pointer, length)).hex())
                        for handle, (pointer, length) in sorted(heap.items())]
assert movement_allocations == world_allocations, "C2 ordinary movement changed one of the 41 native heap records."
assert bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000)) == bytes.fromhex(world_state["map"])
movement_digest = hashlib.sha256()
for case in movement_cases:
    movement_digest.update(struct.pack("<H", case["action"]))
    for name in MOVEMENT_RANGES:
        movement_digest.update(bytes.fromhex(case["state"][name]))
    movement_digest.update(json.dumps(case["userCalls"], separators=(",", ":")).encode())
    movement_digest.update(bytes.fromhex(case["mapSha256"]))
for case in blocked_cases:
    movement_digest.update(struct.pack("<H", case["action"]))
    for name in MOVEMENT_RANGES:
        movement_digest.update(bytes.fromhex(case["state"][name]))
    movement_digest.update(bytes.fromhex(case["mapSha256"]))
for name in MOVEMENT_RANGES:
    movement_digest.update(bytes.fromhex(story_event["state"][name]))
movement_digest.update(json.dumps(story_event["handlerDataBefore"], separators=(",", ":")).encode())
movement_digest.update(json.dumps(story_event["handlerDataAtEntry"], separators=(",", ":")).encode())
movement_digest.update(json.dumps(story_event["handlerDataAfter"], separators=(",", ":")).encode())
movement_digest.update(json.dumps(story_event["userCalls"], separators=(",", ":")).encode())
movement_digest.update(json.dumps(story_event["pageCalls"], separators=(",", ":")).encode())
movement_digest.update(story_page_text)
movement_digest.update(bytes.fromhex(story_event["mapSha256"]))
for allocation in movement_allocations:
    raw = bytes.fromhex(allocation["hex"])
    movement_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
movement_result = dict(
    sourceSha256=SOURCE_HASH,
    attributes=[45, 45, 45, 45],
    movementActions=movement_cases,
    blockedActions=blocked_cases,
    storyEvent=story_event,
    mapSha256=hashlib.sha256(bytes.fromhex(world_state["map"])).hexdigest(),
    allocations=movement_allocations,
    instructionSlices=movement_instruction_slices,
    storyResources={str(page): dict(length=len(data), sha256=hashlib.sha256(data).hexdigest())
                    for page, data in story_page_data.items()},
    resultSha256=movement_digest.hexdigest(),
    emulator="Unicorn UC_MODE_16; CASTLE2 1028:0000 movement and its original direction, terrain, focus, action-cost and scheduler functions execute from the fresh level-zero world. USER SETRECT writes its native RECT; INVALIDATERECT and the other bounded USER calls are presentation shims. No random values are forced.",
    limitations=[
        "Ordinary object-free type-04 and type-06 terrain with flags 0x06 is covered; action6 is blocked by a type-6c cell with an empty object slot.",
        "Action8 executes the fresh-world keep event and opens native custom page2; the captured CreateWindow call does not execute the native text-window message pump or page3 transition.",
        "Twenty-four successful actions remain inside the original start-area viewport and include the first 12-hour day carry. Further calendar rollovers remain outside the managed rule.",
    ],
)
with gzip.open(MOVEMENT_OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(movement_result, output, indent=2)
    output.write("\n")
print(json.dumps({"movementCases": len(movement_cases), "blockedCases": len(blocked_cases),
                  "storyEventCalls": len(story_page_calls),
                  "movementResultSha256": movement_result["resultSha256"],
                  "movementOutput": str(MOVEMENT_OUTPUT)}, indent=2))

# The fresh mode0 player reaches the native connector from its ordinary start-area path.
transition_actions = [1, 1, 1, 1, 1, 1, 1, 8, 7, 7, 8, 8, 8, 8, 8, 1, 1, 1, 1, 1, 1, 1, 1, 1]
transition_slices = {
    "playerAction": (5, 0x0000, 0x03E0),
    "mapFocusAndViewport": (5, 0x0464, 0x0128),
    "viewportScroll": (5, 0x058C, 0x0213),
    "connectorHandler": (14, 0x0C64, 0x0D3B),
    "levelWorldInitialization": (7, 0x07D4, 461),
    "fixedAreaDispatch": (7, 0x09D0, 0x51),
}
transition_instruction_slices = {
    name: dict(segmentIndex=index, offset=offset, length=length,
               sha256=hashlib.sha256(segments[index]["original"][offset:offset + length]).hexdigest())
    for name, (index, offset, length) in transition_slices.items()
}
transition_ranges = {
    **MOVEMENT_RANGES,
    "level": (0x0096, 2),
    "levelDimensions": (0x0388, 4),
    "levelTable": (0x3D96, 0x3F0),
}

cpu.mem_write(DATA_BASE, movement_start_data)
heap.clear()
heap.update(movement_start_heap)
next_handle = 0x6000 + len(heap) * 2
next_pointer = heap_end()
story_page_mode = False
user_calls.clear()
transition_steps = []

def invoke_transition_action(action):
    stack = 0xE000
    cpu.mem_write(DATA_BASE + stack, struct.pack("<HHH", WORLD_STOP, movement_selector, action))
    for register, value in ((UC_X86_REG_CS, segments[5]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[5]["address"], 0, count=3_000_000)
    assert cpu.reg_read(UC_X86_REG_CS) == movement_selector
    assert cpu.reg_read(UC_X86_REG_IP) == WORLD_STOP and cpu.reg_read(UC_X86_REG_SP) == stack + 6

for action in transition_actions:
    user_calls.clear()
    invoke_transition_action(action)
    state = {name: bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
             for name, (offset, length) in MOVEMENT_RANGES.items()}
    transition_steps.append(dict(action=action, state=state, userCalls=user_calls.copy(),
                                 mapSha256=hashlib.sha256(bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000))).hexdigest()))

assert (cpu.mem_read(DATA_BASE + 0x4E23, 1)[0], cpu.mem_read(DATA_BASE + 0x4E22, 1)[0]) == (20, 1)
assert cpu.mem_read(DATA_BASE + 0x4FCE, 2) == b"\x00\x00"
assert cpu.mem_read(DATA_BASE + 0x0CF2 + 20 * 3 + 2, 1)[0] == 29
transition_data_before = bytes(cpu.mem_read(DATA_BASE, 0x10000))
user_calls.clear()
invoke_transition_action(1)
transition_data_after = bytes(cpu.mem_read(DATA_BASE, 0x10000))
transition_map = bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000))
transition_state = {name: bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
                    for name, (offset, length) in transition_ranges.items()}
transition_allocations = [dict(handle=handle, length=length,
                               hex=bytes(cpu.mem_read(DATA_BASE + pointer, length)).hex())
                          for handle, (pointer, length) in sorted(heap.items())]
assert transition_state["level"] == "0100" and transition_state["levelDimensions"] == "28004000", transition_state
assert transition_state["focusAndHistory"][:8] == "27330014", transition_state["focusAndHistory"]
assert len(transition_allocations) == 43, len(transition_allocations)
assert any(call["name"] == "SETSCROLLPOS" for step in transition_steps for call in step["userCalls"])
assert [call["name"] for call in user_calls].count("SETSCROLLRANGE") == 2, user_calls

transition_digest = hashlib.sha256()
for step in transition_steps:
    transition_digest.update(struct.pack("<H", step["action"]))
    for name in MOVEMENT_RANGES:
        transition_digest.update(bytes.fromhex(step["state"][name]))
    transition_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    transition_digest.update(bytes.fromhex(step["mapSha256"]))
for name in transition_ranges:
    transition_digest.update(bytes.fromhex(transition_state[name]))
transition_digest.update(transition_map)
transition_digest.update(json.dumps(user_calls, separators=(",", ":")).encode())
for allocation in transition_allocations:
    raw = bytes.fromhex(allocation["hex"])
    transition_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
transition_result = dict(
    sourceSha256=SOURCE_HASH,
    mode=0,
    approachActions=transition_steps,
    connectorAction=1,
    state=transition_state,
    map=transition_map.hex(),
    mapSha256=hashlib.sha256(transition_map).hexdigest(),
    allocations=transition_allocations,
    userCalls=user_calls.copy(),
    preTransitionData=transition_data_before.hex(),
    preTransitionDataSha256=hashlib.sha256(transition_data_before).hexdigest(),
    dataSegment=transition_data_after.hex(),
    dataSegmentSha256=hashlib.sha256(transition_data_after).hexdigest(),
    instructionSlices=transition_instruction_slices,
    resultSha256=transition_digest.hexdigest(),
    emulator="Unicorn UC_MODE_16; original CASTLE2 1028:0000, 1028:0464/058c, 1070:0c64 and 1038:07d4 execute from a fresh mode0 level-zero world. Win16 USER calls and movable-memory allocation are bounded presentation/heap shims; no RNG values are forced.",
    limitations=[
        "The captured path is one deterministic fresh-player route from the fixed start area to its native connector and level1 entry.",
        "This fixture does not establish imported mode1 level-cache save/restore, further level movement, scene rendering, or UI pixels.",
    ],
)
with gzip.open(TRANSITION_OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(transition_result, output, indent=2)
    output.write("\n")
print(json.dumps({"transitionApproachSteps": len(transition_steps),
                  "transitionResultSha256": transition_result["resultSha256"],
                  "transitionLevel": int.from_bytes(bytes.fromhex(transition_state["level"]), "little"),
                  "transitionFocus": transition_state["focusAndHistory"],
                  "transitionAllocations": len(transition_allocations),
                  "transitionCalls": [call["name"] for call in user_calls],
                  "transitionOutput": str(TRANSITION_OUTPUT)}, indent=2))

# Follow the native level1 corridor to object34, then capture its level2 connector result.
level_two_route = [8] * 15 + [7] + [8] * 23
level_two_approach = []
level_one_probe_data = bytes(cpu.mem_read(DATA_BASE, 0x10000))
level_one_probe_heap = heap.copy()
level_one_probe_records = {handle: bytes(cpu.mem_read(DATA_BASE + pointer, length))
                           for handle, (pointer, length) in heap.items()}
level_one_probe_next_handle, level_one_probe_next_pointer = next_handle, next_pointer
calendar_effect_ranges = {
    "healthAndMana": (0x4e02, 8), "hourListA": (0x040c, 2), "hourListB": (0x040e, 2),
    "dayListA": (0x4dec, 2), "dayListB": (0x4f1e, 2),
    "dayListC": (0x425a, 2), "dayListD": (0x4ee6, 2),
    "levelOneSpawnLimit": (0x3dbc, 2),
}
assert (cpu.mem_read(DATA_BASE + 0x4E22, 2), cpu.mem_read(DATA_BASE + 0x0096, 2)) == (b"\x27\x33", b"\x01\x00")
for action in level_two_route:
    user_calls.clear()
    invoke_transition_action(action)
    assert cpu.reg_read(UC_X86_REG_AX) == 1
    state = {name: bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
             for name, (offset, length) in MOVEMENT_RANGES.items()}
    calendar_effects = {name: bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
                        for name, (offset, length) in calendar_effect_ranges.items()}
    map_hash = hashlib.sha256(bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000))).hexdigest()
    level_two_approach.append(dict(action=action, state=state, calendarEffects=calendar_effects,
                                   userCalls=user_calls.copy(), mapSha256=map_hash))

assert (cpu.mem_read(DATA_BASE + 0x4E22, 2), cpu.mem_read(DATA_BASE + 0x0096, 2)) == (b"\x01\x0c", b"\x01\x00")
assert cpu.mem_read(DATA_BASE + 0x0CF2 + (0 * 64 + 12) * 3, 3) == b"\x8e\x07\x22"
user_calls.clear()
invoke_transition_action(1)
assert cpu.reg_read(UC_X86_REG_AX) == 1
level_two_data = bytes(cpu.mem_read(DATA_BASE, 0x10000))
level_two_map = bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000))
level_two_state = {name: bytes(cpu.mem_read(DATA_BASE + offset, length)).hex()
                   for name, (offset, length) in transition_ranges.items()}
level_two_user_calls = user_calls.copy()
level_two_allocations = [dict(handle=handle, length=length,
                              hex=bytes(cpu.mem_read(DATA_BASE + pointer, length)).hex())
                        for handle, (pointer, length) in sorted(heap.items())]
level_two_heap = heap.copy()
level_two_next_handle, level_two_next_pointer = next_handle, next_pointer
level_two_map_hash = hashlib.sha256(level_two_map).hexdigest()
assert level_two_state["level"] == "0200" and level_two_state["levelDimensions"] == "19001900", level_two_state
assert level_two_state["focusAndHistory"][:4] == "180c" and len(level_two_allocations) == 64, level_two_state
assert level_two_map_hash == "071499e51c5d52e0ac2b6305e09051883f15923257321d025dbc40b397d2313a", level_two_map_hash
assert next_handle == 0x6080 and next_pointer <= 0x10000

calendar_probe_cases = []
for name, health, mana, flags in (("day-rollover-health", 9, 4, 0), ("flag40-day-rollover", 9, 3, 0x40)):
    cpu.mem_write(DATA_BASE, level_one_probe_data)
    heap.clear()
    heap.update(level_one_probe_heap)
    for handle, (pointer, length) in heap.items():
        cpu.mem_write(DATA_BASE + pointer, level_one_probe_records[handle])
    next_handle, next_pointer = level_one_probe_next_handle, level_one_probe_next_pointer
    probe_input = bytearray(level_one_probe_data)
    probe_input[0x4D5B:0x4D5F] = bytes((1, 11, 2, 5))
    struct.pack_into("<h", probe_input, 0x4E02, health)
    struct.pack_into("<h", probe_input, 0x4E06, mana)
    probe_input[0x4FCF] = flags
    cpu.mem_write(DATA_BASE, bytes(probe_input))
    user_calls.clear()
    status_calls.clear()
    invoke_transition_action(8)
    assert cpu.reg_read(UC_X86_REG_AX) == 1
    probe_data = bytes(cpu.mem_read(DATA_BASE, 0x10000))
    probe_state = {
        "calendar": probe_data[0x4D58:0x4D60].hex(),
        "healthAndMana": probe_data[0x4E02:0x4E0A].hex(),
        "focusAndHistory": probe_data[0x4E22:0x4E26].hex(),
        "clock": probe_data[0x3D0A:0x3D0E].hex(),
        "random": probe_data[0x4EB2:0x4EB6].hex(),
        "effectLists": {field: probe_data[offset:offset + length].hex()
                        for field, (offset, length) in calendar_effect_ranges.items()},
        "mapSha256": hashlib.sha256(probe_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    }
    calendar_probe_cases.append(dict(name=name, input=dict(calendar=bytes(probe_input[0x4D58:0x4D60]).hex(),
                                                           healthAndMana=bytes(probe_input[0x4E02:0x4E0A]).hex(),
                                                           flags=flags),
                                     action=8, nativeReturn=1, state=probe_state,
                                     userCalls=user_calls.copy(), statusCalls=status_calls.copy()))
calendar_probe_digest = hashlib.sha256()
for case in calendar_probe_cases:
    calendar_probe_digest.update(json.dumps(case, separators=(",", ":")).encode())
calendar_probe_result = dict(cases=calendar_probe_cases, resultSha256=calendar_probe_digest.hexdigest())

level_two_slices = {
    "playerAction": (5, 0x0000, 0x03E0),
    "mapFocusAndViewport": (5, 0x0464, 0x0128),
    "viewportScroll": (5, 0x058C, 0x0213),
    "timeAndScheduler": (8, 0x0BB6, 924),
    "connectorHandler": (14, 0x0C64, 0x0D3B),
    "levelWorldInitialization": (7, 0x07D4, 461),
    "creatureTemplateCopy": (16, 0x0000, 0x0058),
    "creatureWithLootConstruction": (16, 0x1880, 795),
    "placedCreatureDispatch": (16, 0x1D06, 148),
    "itemListFactory": (10, 0x00A8, 71),
    "itemListLink": (10, 0x0162, 448),
    "lootItemFactory": (10, 0x07C0, 615),
}
level_two_instruction_slices = {
    name: dict(segmentIndex=index, offset=offset, length=length,
               sha256=hashlib.sha256(segments[index]["original"][offset:offset + length]).hexdigest())
    for name, (index, offset, length) in level_two_slices.items()
}
level_two_digest = hashlib.sha256()
for step in level_two_approach:
    level_two_digest.update(struct.pack("<H", step["action"]))
    for name in MOVEMENT_RANGES:
        level_two_digest.update(bytes.fromhex(step["state"][name]))
    for name in calendar_effect_ranges:
        level_two_digest.update(bytes.fromhex(step["calendarEffects"][name]))
    level_two_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    level_two_digest.update(bytes.fromhex(step["mapSha256"]))
level_two_digest.update(bytes.fromhex(calendar_probe_result["resultSha256"]))
for name in transition_ranges:
    level_two_digest.update(bytes.fromhex(level_two_state[name]))
level_two_digest.update(level_two_map)
level_two_digest.update(json.dumps(level_two_user_calls, separators=(",", ":")).encode())
for allocation in level_two_allocations:
    raw = bytes.fromhex(allocation["hex"])
    level_two_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
level_two_result = dict(
    sourceSha256=SOURCE_HASH,
    routeActions=level_two_route,
    approachActions=level_two_approach,
    connectorAction=1,
    state=level_two_state,
    map=level_two_map.hex(),
    mapSha256=level_two_map_hash,
    allocations=level_two_allocations,
    userCalls=level_two_user_calls,
    calendarProbe=calendar_probe_result,
    dataSegment=level_two_data.hex(),
    dataSegmentSha256=hashlib.sha256(level_two_data).hexdigest(),
    instructionSlices=level_two_instruction_slices,
    resultSha256=level_two_digest.hexdigest(),
    emulator="Unicorn UC_MODE_16; original CASTLE2 player movement, level1 connector dispatch, level2 construction, creature and loot instructions execute. LocalAlloc/ReAlloc backing blocks are synthetic and kept outside the active stack; USER window and scrolling calls are bounded shims.",
    limitations=[
        "One deterministic fresh-player route reaches level2 at (12,24); level2 movement and later level transitions are not covered.",
        "Synthetic movable-memory addresses preserve native handles and records but do not reproduce Windows heap placement or UI pixels.",
    ],
)
with gzip.open(LEVEL_TWO_ENTRY_OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(level_two_result, output, indent=2)
    output.write("\n")
print(json.dumps({"levelTwoRouteActions": len(level_two_route),
                  "levelTwoApproachActions": len(level_two_approach),
                  "levelTwo": int.from_bytes(bytes.fromhex(level_two_state["level"]), "little"),
                  "levelTwoPositionYX": level_two_state["focusAndHistory"][:4],
                  "levelTwoMapSha256": level_two_map_hash,
                  "levelTwoAllocations": len(level_two_allocations),
                  "levelTwoResultSha256": level_two_result["resultSha256"],
                  "levelTwoOutput": str(LEVEL_TWO_ENTRY_OUTPUT)}, indent=2))


def check_fixed_rest():
    # Dispatch the actual rest command with one point missing on each fixed map.
    for initial, healed, replenished in ((movement_start_data, 601, 36001), (transition_data_after, 1226, 36026)):
        for action, resource, expected in ((59, 0x4e02, healed), (80, 0x4e06, replenished)):
            cpu.mem_write(DATA_BASE, bytes(initial))
            cpu.mem_write(DATA_BASE + resource, bytes([initial[resource] - 1]))
            status_calls.clear()
            cpu.mem_write(DATA_BASE + 0xe000, struct.pack("<3H", 0xfff0, 0xd000, action))
            entry = segments[4]["address"]
            for register, value in ((UC_X86_REG_CS, entry >> 4), (UC_X86_REG_DS, 0xd000),
                                    (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xe800), (UC_X86_REG_SP, 0xe000)):
                cpu.reg_write(register, value)
            cpu.emu_start(entry + 0x4a4, DATA_BASE + 0xfff0, count=30_000_000)
            assert cpu.reg_read(UC_X86_REG_IP) == 0xfff0 and cpu.reg_read(UC_X86_REG_SP) == 0xe006
            after = bytes(cpu.mem_read(DATA_BASE, 65536))
            assert struct.unpack_from("<I", after, 0x3d0a)[0] == expected
            assert after[0x4e02:0x4e0a] == initial[0x4e02:0x4e0a] and not after[0x4fcf] & 0x40
            assert after[0xcf2:0x3cf2] == initial[0xcf2:0x3cf2] and not status_calls


if __name__ == "__main__":
    check_fixed_rest()
