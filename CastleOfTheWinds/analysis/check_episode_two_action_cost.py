"""Execute CASTLE2's 1040:10b6 raw action-cost scaler and arithmetic callees."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-action-cost-oracle.json.gz"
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
cpu, segments = native["cpu"], native["segments"]
data_base = native["DATA_BASE"]
scaler = segments[8]
assert scaler["original"][0x10B6:0x10C0] == bytes.fromhex("1e589045558bec1e8ed8")
instruction = scaler["original"][0x10B6:0x10F7]
assert instruction[:5] == bytes.fromhex("1e58904555")

cases = []
for cost in (50, 100):
    for factor in (0, 1, 50, 100, 150, 65535):
        for divisor in (1, 50, 100, 150, 65535):
            cpu.mem_write(data_base + 0x4E1A, struct.pack("<H", divisor))
            cpu.mem_write(data_base + 0x4E1C, struct.pack("<H", factor))
            stack = 0xA000
            cpu.mem_write(data_base + stack, struct.pack("<HHHH", 0xFFF0, 0xD000, cost, 0))
            for register, value in ((UC_X86_REG_CS, scaler["address"] >> 4),
                                    (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, stack),
                                    (UC_X86_REG_BP, 0xB000)):
                cpu.reg_write(register, value)
            cpu.emu_start(scaler["address"] + 0x10B6, 0xDFFF0, count=1000)
            assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP),
                    cpu.reg_read(UC_X86_REG_SP)) == (0xD000, 0xFFF0, stack + 8)
            actual = cpu.reg_read(UC_X86_REG_AX)
            quotient = cost * factor // divisor
            expected = 1 if quotient == 0 else quotient & 0xFFFF
            assert actual == expected, (cost, factor, divisor, actual, expected)
            cases.append(dict(cost=cost, factor=factor, divisor=divisor, result=actual))

digest = hashlib.sha256()
for case in cases:
    digest.update(struct.pack("<4H", case["cost"], case["factor"], case["divisor"], case["result"]))
result = dict(sourceSha256=SOURCE_HASH,
              instructionSlice=dict(segmentIndex=segments.index(scaler), offset=0x10B6,
                                    length=len(instruction), sha256=hashlib.sha256(instruction).hexdigest()),
              cases=cases, resultsSha256=digest.hexdigest(),
              limitations=["Executes native 1040:10b6 and its 1010 multiply/divide callees for the 50/100-unit input domain.",
                           "Does not execute 1040:0bb6 calendar, actor scheduler, or the full drop handler."])
with OUTPUT.open("wb") as raw:
    with gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=0) as output:
        output.write(json.dumps(result, separators=(",", ":")).encode())
print(json.dumps({"output": str(OUTPUT), "compressedSha256": hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                  "cases": len(cases), "resultsSha256": digest.hexdigest()}, indent=2))
