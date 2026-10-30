"""Execute CASTLE2's native root-item slot validator for its player slot table."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-player-equipment-slots-oracle.json.gz"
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
cpu, data_base = native["cpu"], native["DATA_BASE"]
code = native["segments"][10]  # CASTLE2 1050
player_handle = struct.unpack_from("<H", native["level_two_data"], 0x4EF0)[0]
player_pointer, player_length = native["level_two_heap"][player_handle]
player = bytearray(next(bytes.fromhex(allocation["hex"]) for allocation in native["level_two_allocations"]
                        if allocation["handle"] == player_handle))
assert player_length == len(player) and player_length >= 0x28 + 13 * 5

# Preserve native slot type/subtype descriptors while clearing only occupancy handles.
for slot in range(13):
    player[0x28 + slot * 5 + 3:0x28 + slot * 5 + 5] = b"\0\0"
cpu.mem_write(data_base + player_pointer, bytes(player))
item_pointer = 0xF000
stack = 0xD000


def call(arguments):
    cpu.mem_write(data_base + stack, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, code["address"] >> 4), (UC_X86_REG_DS, 0xD000),
                            (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xE000),
                            (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(code["address"] + 0x0614, 0xDFFF0, count=20_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) == (
        0xD000, 0xFFF0, stack + 12)
    return cpu.reg_read(UC_X86_REG_AX)


slots = []
for slot in range(13):
    descriptor = bytes(player[0x28 + slot * 5:0x2D + slot * 5])
    accepted = []
    for kind in range(22):
        item = bytearray(42)
        item[0] = kind
        item[1] = descriptor[2]  # exact slot subtype when constrained
        cpu.mem_write(data_base + item_pointer, bytes(item))
        if call([1, slot, item_pointer, player_pointer]) != 0:
            accepted.append(kind)
    slots.append(dict(slot=slot, descriptor=descriptor.hex(), acceptedKinds=accepted))

raw_instructions = code["original"][0x0614:0x06D1]
assert len(raw_instructions) == 0xBD
payload = json.dumps(dict(sourceSha256=SOURCE_HASH, function="1050:0614",
                          input=dict(playerHandle=player_handle, playerRecord=bytes(player).hex(),
                                     slots=13, kindRange=[0, 21],
                                     occupiedHandlesCleared=True,
                                     candidateSubtype="native descriptor subtype byte"),
                          slots=slots,
                          instructionSlices=[dict(segmentIndex=10, offset=0x0614, length=len(raw_instructions),
                                                  sha256=hashlib.sha256(raw_instructions).hexdigest())],
                          limitations=["Uses the captured native level-two player root-slot descriptor table; clears only per-slot occupied handles.",
                                       "Does not execute the complete drag/drop UI or establish labels/effects for every accepted kind."]),
                   separators=(",", ":")).encode()
with OUTPUT.open("wb") as stream:
    with gzip.GzipFile(filename="", mode="wb", fileobj=stream, mtime=0) as output:
        output.write(payload)
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      slots=slots), indent=2))
