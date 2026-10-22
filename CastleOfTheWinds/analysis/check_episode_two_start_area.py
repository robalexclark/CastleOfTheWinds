"""Execute CASTLE2's fixed level0 and level1 constructors."""
import hashlib
import json
import struct
from pathlib import Path

from unicorn import Uc, UC_ARCH_X86, UC_HOOK_CODE, UC_MODE_16
from unicorn.x86_const import (
    UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
    UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS,
)

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "castwind/castle2/CASTLE2.EXE"
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-start-area-oracle.json"
SOURCE_SHA256 = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
DATA_BASE, DATA_SELECTOR = 0xD0000, 0xD000
API_SELECTOR, API_BASE = 0xF000, 0xF0000
STOP, STACK = 0x2F00, 0xE000
SELECTORS = {0x1010: 0x1000, 0x1038: 0x2000, 0x1040: 0x3000,
             0x1070: 0x4000, 0x1088: 0x5000, 0x1090: 0x6000,
             0x10A8: 0x7000, 0x10B0: 0x8000}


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


def redirect(segment, offset, target, selector, expected_target=None):
    assert segment[offset] == 0x9A, (hex(offset), segment[offset:offset + 5].hex())
    if expected_target is not None:
        assert word(segment, offset + 1) == expected_target, (hex(offset), hex(word(segment, offset + 1)))
    struct.pack_into("<HH", segment, offset + 1, target, selector)


def execute(source, level):
    code1010, code1038, code1040, code1070 = (image_segment(source, i) for i in (2, 7, 8, 14))
    code1088, code1090, code10a8 = (image_segment(source, i) for i in (17, 18, 21))
    code10b0 = image_segment(source, 22)
    original = {"1010": bytes(code1010), "1038": bytes(code1038), "1040": bytes(code1040),
                "1070": bytes(code1070), "1088": bytes(code1088), "1090": bytes(code1090),
                "10a8": bytes(code10a8), "10b0": bytes(code10b0)}

    redirect(code1038, 0x001B, 0x0C82, SELECTORS[0x1010])
    redirect(code1038, 0x09F8, 0x0000, SELECTORS[0x10A8])
    redirect(code1038, 0x0A04, 0x0000, SELECTORS[0x10B0])
    redirect(code1038, 0x2963, 0x2F12, SELECTORS[0x1090])
    for offset in (0x0066, 0x0092):
        redirect(code10a8, offset, 0x0C82, SELECTORS[0x1010])
    redirect(code10a8, 0x0072, 0x0000, SELECTORS[0x1070])
    for offset in (0x0066, 0x0092):
        redirect(code10b0, offset, 0x0C82, SELECTORS[0x1010])
    redirect(code10b0, 0x0072, 0x0000, SELECTORS[0x1070])
    redirect(code1070, 0x0036, 0x1F56, SELECTORS[0x1040])
    redirect(code1040, 0x1F93, 0x0100, API_SELECTOR, 0xFFFF)
    redirect(code1090, 0x2F76, 0x2290, SELECTORS[0x1088])
    redirect(code1090, 0x2FB7, 0x2228, SELECTORS[0x1088])
    redirect(code1090, 0x2FEC, 0x0200, API_SELECTOR)

    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x110000)
    segments = {0x1010: code1010, 0x1038: code1038, 0x1040: code1040,
                0x1070: code1070, 0x1088: code1088, 0x1090: code1090,
                0x10A8: code10a8, 0x10B0: code10b0}
    for native, segment in segments.items():
        cpu.mem_write(SELECTORS[native] << 4, bytes(segment))
    cpu.mem_write(DATA_BASE + 0x4A66, bytes(0x200))

    allocations = []
    api = {API_BASE + 0x0100: "local-alloc", API_BASE + 0x0200: "invalidate-rect"}

    def finish(argument_bytes, result=0):
        sp = cpu.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(DATA_BASE + sp, 4))
        cpu.reg_write(UC_X86_REG_AX, result & 0xFFFF)
        cpu.reg_write(UC_X86_REG_SP, sp + 4 + argument_bytes)
        cpu.reg_write(UC_X86_REG_CS, return_cs)
        cpu.reg_write(UC_X86_REG_IP, return_ip)

    def hook(cpu, address, size, user):
        if address == (SELECTORS[0x1038] << 4) + STOP:
            cpu.emu_stop()
            return
        operation = api.get(address)
        if operation is None:
            return
        sp = cpu.reg_read(UC_X86_REG_SP)
        if operation == "local-alloc":
            length, flags = struct.unpack("<2H", cpu.mem_read(DATA_BASE + sp + 4, 4))
            assert (length, flags) == (8, 0x42), (length, flags)
            handle = 0x6000 + len(allocations) * 8
            pointer = 0x8000 + len(allocations) * 8
            cpu.mem_write(DATA_BASE + handle, struct.pack("<H", pointer))
            cpu.mem_write(DATA_BASE + pointer, bytes(length))
            allocations.append({"handle": handle, "pointer": pointer, "size": length, "flags": flags})
            finish(4, handle)
        else:
            args = struct.unpack("<4H", cpu.mem_read(DATA_BASE + sp + 4, 8))
            assert args[1:] == (0, 0, 0), args
            finish(8)

    cpu.hook_add(UC_HOOK_CODE, hook)

    def invoke(offset, arguments=()):
        cpu.mem_write(DATA_BASE + STACK, struct.pack("<HH", STOP, SELECTORS[0x1038]) +
                      struct.pack("<" + "H" * len(arguments), *arguments))
        for register, value in ((UC_X86_REG_CS, SELECTORS[0x1038]), (UC_X86_REG_DS, DATA_SELECTOR),
                                (UC_X86_REG_SS, DATA_SELECTOR), (UC_X86_REG_BP, 0xE800),
                                (UC_X86_REG_SP, STACK)):
            cpu.reg_write(register, value)
        cpu.emu_start((SELECTORS[0x1038] << 4) + offset, 0, count=500_000)
        assert cpu.reg_read(UC_X86_REG_CS) == SELECTORS[0x1038] and cpu.reg_read(UC_X86_REG_IP) == STOP

    invoke(0x0000)
    metadata = bytes(cpu.mem_read(DATA_BASE + 0x3D96 + level * 0x24, 36))
    assert word(metadata, 0) == level, (level, metadata.hex())
    height, width = metadata[10], metadata[11]
    assert 0 < width <= 64 and 0 < height <= 64, (width, height)
    cpu.mem_write(DATA_BASE + 0x0388, bytes((height, 0)))
    cpu.mem_write(DATA_BASE + 0x038A, bytes((width, 0)))
    invoke(0x09D0, (level,))

    map_bytes = bytes(cpu.mem_read(DATA_BASE + 0x0CF2, 0x3000))
    objects = []
    area_source = image_segment(source, 21 if level == 0 else 22)
    object_count = 33 if level == 0 else 2
    assert len(allocations) == object_count, (level, len(allocations), object_count)
    for index, allocation in enumerate(allocations, 1):
        tile = index - 1
        entry = 0x00B1 + tile * 13
        handle, pointer = allocation["handle"], allocation["pointer"]
        # LocalAlloc returns a movable handle; the original constructor reads its first word.
        assert word(cpu.mem_read(DATA_BASE + handle, 2), 0) == pointer
        state = bytes(cpu.mem_read(DATA_BASE + pointer, 8))
        source_entry = area_source[entry:entry + 13]
        assert state == source_entry[5:13], (index, state.hex(), source_entry[5:13].hex())
        objects.append({"index": index, "x": source_entry[1], "y": source_entry[0], "state": state.hex()})

    encoded = bytearray(struct.pack("<4H", width, height, metadata[13], metadata[12]))
    encoded.extend(metadata)
    encoded.extend(map_bytes)
    for obj in objects:
        encoded.extend((obj["index"], obj["x"], obj["y"]))
        encoded.extend(bytes.fromhex(obj["state"]))

    slices = {
        "levelMetadataCopy": ("1038", 0x0000, 0x002B),
        "levelConstructorDispatch": ("1038", 0x09D0, 0x0A21 - 0x09D0),
        "levelZeroMapNormalization": ("1038", 0x2946, 0x2970 - 0x2946),
        "levelOneFixedAreaBuilder": ("10b0", 0x0000, 0x00B1),
        "nativeCopy": ("1010", 0x0C82, 0x0CE0 - 0x0C82),
        "objectAllocator": ("1070", 0x0000, 0x0064),
        "localAllocationWrapper": ("1040", 0x1F56, 0x1FA9 - 0x1F56),
        "tileNormalization": ("1090", 0x2F12, 0x2FFD - 0x2F12),
        "tileLookup11": ("1088", 0x2290, 0x22B5 - 0x2290),
        "tileLookup7f": ("1088", 0x2228, 0x224E - 0x2228),
        "fixedAreaBuilder": ("10a8", 0x0000, 0x00B1),
    }
    instruction_slices = {}
    for name, (segment_name, offset, length) in slices.items():
        instruction_slices[name] = {"segment": segment_name, "offset": offset, "length": length,
                                    "sha256": hashlib.sha256(original[segment_name][offset:offset + length]).hexdigest()}

    return {
        "level": level,
        "sourceSha256": SOURCE_SHA256,
        "instructionSlices": instruction_slices,
        "width": width,
        "height": height,
        "start": {"x": metadata[13], "y": metadata[12]},
        "metadataHex": metadata.hex(),
        "mapHex": map_bytes.hex(),
        "mapSha256": hashlib.sha256(map_bytes).hexdigest(),
        "objects": objects,
        "allocationCount": len(allocations),
        "resultSha256": hashlib.sha256(encoded).hexdigest(),
        "limits": [
            "The original 1038:0000, 1038:09d0, the level0 10a8:0000 builder, the level1 10b0:0000 builder, 1070:0000, and the copy helper execute.",
            "Only type-zero level0 executes 1038:2946, 1090:2f12, and the tile lookups; type-one level1 dispatches directly to its fixed-area builder.",
            "The caller's descriptor-to-window assignments are supplied from the executed level descriptor; UI, cache selection, player conversion, and import/session flow are outside this trace.",
            "Successful LocalAlloc returns distinct synthetic DS offsets; allocation failure and Win16 movable-heap behavior are not represented.",
            "Only level0 reaches INVALIDATERECT, which is skipped after its four original arguments are checked."
        ]
    }


def main():
    source = SOURCE.read_bytes()
    digest = hashlib.sha256(source).hexdigest()
    assert digest == SOURCE_SHA256, digest
    result = execute(source, 0)
    level_one = execute(source, 1)
    result["instructionSlices"].update(level_one["instructionSlices"])
    result["level1"] = {key: level_one[key] for key in (
        "level", "width", "height", "start", "metadataHex", "mapHex", "mapSha256",
        "objects", "allocationCount", "resultSha256")}
    OUTPUT.write_text(json.dumps(result, indent=2) + "\n")
    print(f"Wrote {OUTPUT.relative_to(ROOT)}: level0 {result['width']}x{result['height']}, "
          f"level1 {level_one['width']}x{level_one['height']}, result {level_one['resultSha256']}")


if __name__ == "__main__":
    main()
