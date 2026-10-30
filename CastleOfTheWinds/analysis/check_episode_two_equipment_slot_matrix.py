"""Execute CASTLE2's native equipment slot/type compatibility helper."""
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
OUTPUT = EVIDENCE / "episode-2-equipment-slot-matrix-oracle.json.gz"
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
cpu, code, base = native["cpu"], native["segments"][14], native["DATA_BASE"]
selector, stack = code["address"] >> 4, 0xA000
matrix = []
for slot in range(11):
    cpu.mem_write(base + 0x04D2, struct.pack("<H", slot))
    accepted = []
    for kind in range(22):
        cpu.mem_write(base + stack, struct.pack("<HHHH", 0xFFF0, 0xD000, 0, kind))
        for register, value in ((UC_X86_REG_CS, selector), (UC_X86_REG_DS, 0xD000),
                                (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xB000),
                                (UC_X86_REG_SP, stack)):
            cpu.reg_write(register, value)
        cpu.emu_start(code["address"] + 0x0C22, 0xDFFF0, count=1000)
        assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP), cpu.reg_read(UC_X86_REG_SP)) == (
            0xD000, 0xFFF0, stack + 8), (slot, kind)
        if cpu.reg_read(UC_X86_REG_AX) != 0:
            accepted.append(kind)
    matrix.append(dict(slot=slot, acceptedKinds=accepted))

instructions = code["original"][0x0C22:0x0C61]
assert len(instructions) == 0x3F
raw = json.dumps(dict(sourceSha256=SOURCE_HASH, helper="1070:0c22", tableAddress="CS:00b2",
                       input=dict(activeSlotAddress="DS:04d2", slotRange=[0, 10], kindRange=[0, 21]),
                       matrix=matrix,
                       instructionSlices=[dict(segmentIndex=14, offset=0x0C22, length=len(instructions),
                                               sha256=hashlib.sha256(instructions).hexdigest())],
                       limitations=["Executes native helper instructions across the complete 22-column table for slots 0 through 10.",
                                    "Does not execute the 10c8:0ed2 transfer UI or establish slot labels/equipment effects."]),
                separators=(",", ":")).encode()
with OUTPUT.open("wb") as stream:
    with gzip.GzipFile(filename="", mode="wb", fileobj=stream, mtime=0) as output:
        output.write(raw)
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(), matrix=matrix), indent=2))
