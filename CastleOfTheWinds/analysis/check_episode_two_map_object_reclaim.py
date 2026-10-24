"""Capture native C2 1070:1afa map-object reclaim eligibility."""
import contextlib, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-map-object-reclaim-oracle.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
source_hash = hashlib.sha256(n["source"]).hexdigest()
cpu, base = n["cpu"], n["DATA_BASE"]
code = n["segments"][14]
source = code["original"]
instruction = source[0x1afa:0x1b43]
cases = [
    ("empty", bytes(8), 0),
    ("actor-present", struct.pack("<H", 0x1234) + bytes(6), 0),
    ("byte5-reserved-flags", bytes([0, 0, 0, 0, 0, 4, 0, 0]), 0),
    ("byte4-low-flags", bytes([0, 0, 0, 0, 1, 0, 0, 0]), 0),
    ("byte4-high-flag", bytes([0, 0, 0, 0, 0x80, 0, 0, 0]), 0),
    ("word6-present", bytes([0, 0, 0, 0, 0, 0, 1, 0]), 0),
    ("linked-list-empty", struct.pack("<HH", 0, 0x7100) + bytes(4), 0),
    ("linked-list-populated", struct.pack("<HH", 0, 0x7100) + bytes(4), 1),
]
results = []
for name, record, contents_count in cases:
    cpu.mem_write(base, bytes(0x10000))
    cpu.mem_write(base + 0x7000, record)
    if struct.unpack_from("<H", record, 2)[0] != 0:
        contents = bytearray(0x26)
        struct.pack_into("<H", contents, 0x24, contents_count)
        cpu.mem_write(base + 0x7100, struct.pack("<H", 0x7200))
        cpu.mem_write(base + 0x7200, bytes(contents))
    stack = 0xE000
    cpu.mem_write(base + stack, struct.pack("<HHH", n["WORLD_STOP"], n["world_selector"], 0x7000))
    for register, value in (
        (UC_X86_REG_CS, code["address"] >> 4), (UC_X86_REG_DS, 0xD000),
        (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack),
    ):
        cpu.reg_write(register, value)
    cpu.emu_start(code["address"] + 0x1AFA, 0, count=1000)
    assert cpu.reg_read(UC_X86_REG_CS) == n["world_selector"]
    assert cpu.reg_read(UC_X86_REG_IP) == n["WORLD_STOP"]
    results.append(dict(name=name, mapObject=record.hex(), contentsWord24=contents_count,
                        nativeReturn=cpu.reg_read(UC_X86_REG_AX)))
result = dict(
    sourceSha256=source_hash, cases=results,
    instructionSlice=dict(segmentIndex=14, offset=0x1AFA, length=len(instruction),
                          sha256=hashlib.sha256(instruction).hexdigest()),
    emulator="Unicorn directly executes CASTLE2 1070:1afa with isolated DS map-object and linked-list records.",
    limitations=["Covers reclaim eligibility only; freeing and allocating map-object handles remains separate."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(cases=len(results), nativeReturns=[(case["name"], case["nativeReturn"]) for case in results],
                      resultSha256=result["resultSha256"], output=str(OUTPUT)), indent=2))
