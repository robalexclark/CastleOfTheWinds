"""Replay CASTLE2's seven fixed imports before its player-inventory block."""
import hashlib
import json
import struct
from pathlib import Path

from unicorn import Uc, UC_ARCH_X86, UC_MODE_16, UC_HOOK_CODE
from unicorn.x86_const import (
    UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
    UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS,
)

from check_episode_two_import_inventory import image_segment

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "castwind/castle2/CASTLE2.EXE"
SAVE = ROOT / "CastleOfTheWinds/evidence/ghidra/application-save-stream-episode-1.bin"
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-import-core-blocks-oracle.json"
SOURCE_SHA256 = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
SAVE_SHA256 = "b7d8fc09ffac411c41bdefe92df37fafcb6f8b279bf63d1b64a20417d6b8c419"
DATA_BASE, CODE_BASE, STACK_BASE, API_BASE = 0x40000, 0x10000, 0x50000, 0xF0000
START, STOP, FILE_HANDLE = 0x0F28, 0x0FFF, 0x5500
READS = [
    (0x0F37, 0x41A0, 1, 80),
    (0x0F56, 0x4A1E, 2, 32),
    (0x0F75, 0x0090, 6, 1),
    (0x0F92, 0x4E76, 6, 4),
    (0x0FB1, 0x0558, 12, 40),
    (0x0FD0, 0x073A, 2, 10),
    (0x0FEF, 0x4294, 1, 80),
]


def execute(save, code):
    patched = bytearray(code)
    stubs = {}
    for index, (site, _, _, _) in enumerate(READS):
        assert patched[site] == 0x9A and patched[site + 1:site + 3] == b"\xfa\x01", (hex(site), patched[site:site + 5].hex())
        stub = 0x100 + index * 8
        patched[site:site + 5] = b"\x9a" + struct.pack("<HH", stub, 0xF000)
        stubs[API_BASE + stub] = index

    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x100000)
    cpu.mem_write(CODE_BASE, bytes(patched))
    initial = bytes(range(256)) * 256
    cpu.mem_write(DATA_BASE, initial)
    cpu.reg_write(UC_X86_REG_CS, 0x1000)
    cpu.reg_write(UC_X86_REG_IP, START)
    cpu.reg_write(UC_X86_REG_SP, 0x7000)
    cpu.reg_write(UC_X86_REG_AX, 0)
    cpu.reg_write(UC_X86_REG_DS, 0x4000)
    cpu.reg_write(UC_X86_REG_SS, 0x5000)
    cpu.reg_write(UC_X86_REG_BP, 0x8000)
    cpu.mem_write(STACK_BASE + 0x8000 - 0x0E, struct.pack("<H", FILE_HANDLE))

    position = 256
    events, ranges, stopped = [], [], []

    def finish(argument_bytes, result):
        sp = cpu.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(STACK_BASE + sp, 4))
        cpu.reg_write(UC_X86_REG_AX, result)
        cpu.reg_write(UC_X86_REG_SP, sp + 4 + argument_bytes)
        cpu.reg_write(UC_X86_REG_CS, return_cs)
        cpu.reg_write(UC_X86_REG_IP, return_ip)

    def hook(cpu, address, size, user_data):
        nonlocal position
        if address == CODE_BASE + STOP:
            stopped.append(cpu.reg_read(UC_X86_REG_IP))
            cpu.emu_stop()
            return
        index = stubs.get(address)
        if index is None:
            return
        sp = cpu.reg_read(UC_X86_REG_SP)
        buffer, item_size, count, handle = struct.unpack("<4H", cpu.mem_read(STACK_BASE + sp + 4, 8))
        expected_site, expected_buffer, expected_size, expected_count = READS[index]
        assert (buffer, item_size, count, handle) == (expected_buffer, expected_size, expected_count, FILE_HANDLE)
        length = item_size * count
        block = save[position:position + length]
        assert len(block) == length
        cpu.mem_write(DATA_BASE + buffer, block)
        ranges.append({"fileOffset": position, "destination": buffer, "length": length, "bytes": block.hex()})
        events.append({"site": expected_site, "fileOffset": position, "destination": buffer,
                       "itemSize": item_size, "count": count, "bytes": length})
        position += length
        finish(0, count)

    cpu.hook_add(UC_HOOK_CODE, hook)
    cpu.emu_start(CODE_BASE + START, 0, count=10000)
    assert stopped == [STOP] and cpu.reg_read(UC_X86_REG_IP) == STOP, (stopped, hex(cpu.reg_read(UC_X86_REG_IP)), events)
    assert cpu.reg_read(UC_X86_REG_SP) == 0x7000 and position == 1010
    output = bytes(cpu.mem_read(DATA_BASE, 65536))
    expected = bytearray(initial)
    for block in ranges:
        raw = bytes.fromhex(block["bytes"])
        expected[block["destination"]:block["destination"] + len(raw)] = raw
    assert output == expected, "Native core transfer changed data outside the seven imported blocks."
    encoded = bytearray()
    for block in ranges:
        raw = bytes.fromhex(block["bytes"])
        encoded.extend(struct.pack("<HH", block["destination"], block["length"]))
        encoded.extend(raw)
    return events, ranges, hashlib.sha256(encoded).hexdigest(), hashlib.sha256(output).hexdigest()


def main():
    source, save = SOURCE.read_bytes(), SAVE.read_bytes()
    source_hash = hashlib.sha256(source).hexdigest()
    save_hash = hashlib.sha256(save).hexdigest()
    assert source_hash == SOURCE_SHA256 and save_hash == SAVE_SHA256
    core = save[256:1010]
    assert len(core) == 754
    code = image_segment(source, 19)
    events, ranges, result_hash, data_hash = execute(save, code)
    core_hash = hashlib.sha256(core).hexdigest()
    instruction_hash = hashlib.sha256(code[START:STOP]).hexdigest()
    result = {
        "sourceSha256": source_hash,
        "saveSha256": save_hash,
        "coreBlock": {"fileOffset": 256, "endOffsetExclusive": 1010, "byteCount": len(core), "sha256": core_hash},
        "instructionSlice": {"segment": 20, "startOffset": START, "endOffsetExclusive": STOP, "sha256": instruction_hash},
        "events": events,
        "ranges": ranges,
        "resultSha256": result_hash,
        "dataSha256": data_hash,
        "limits": [
            "Original CASTLE2 1098:0ba6 transfer instructions execute; only successful 1010:01fa file reads are shimmed.",
            "This copies seven blocks to fixed DS offsets and stops before the recursive inventory reader at file offset 1010.",
            "No field semantics, character conversion, window behavior or managed import session is claimed.",
        ],
    }
    OUTPUT.write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps({"ranges": len(ranges), "bytes": len(core), "resultSha256": result_hash,
                      "endFileOffset": 256 + len(core)}, indent=2))


if __name__ == "__main__":
    main()
