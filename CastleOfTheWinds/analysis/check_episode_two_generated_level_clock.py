"""Capture original C2 calendar and dormant-roster scheduler passes on generated floors."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-generated-level-clock-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz", OUTPUT.name)]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path in GENERATED:
        if path in saved:
            path.write_bytes(saved[path])
        elif path.exists():
            path.unlink()

assert hashlib.sha256(native["source"]).hexdigest() == SOURCE_HASH
cpu, base, segments, heap = native["cpu"], native["DATA_BASE"], native["segments"], native["heap"]
scheduler = segments[8]


def ret(pop_bytes, ax=0):
    sp = cpu.reg_read(UC_X86_REG_SP)
    ip, cs = struct.unpack("<HH", cpu.mem_read(base + sp, 4))
    cpu.reg_write(UC_X86_REG_AX, ax)
    cpu.reg_write(UC_X86_REG_SP, sp + 4 + pop_bytes)
    cpu.reg_write(UC_X86_REG_CS, cs)
    cpu.reg_write(UC_X86_REG_IP, ip)


def local_memory_hook(uc, _address, _size, _user):
    if (uc.reg_read(UC_X86_REG_CS), uc.reg_read(UC_X86_REG_IP)) == (0x32F0, 0x0014):
        sp = uc.reg_read(UC_X86_REG_SP)
        handle = struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0]
        assert handle in heap, ("LOCALLOCK unknown handle", hex(handle))
        ret(2, heap[handle][0])
    elif (uc.reg_read(UC_X86_REG_CS), uc.reg_read(UC_X86_REG_IP)) == (0x32F0, 0x0018):
        ret(2, 1)


cpu.hook_add(UC_HOOK_CODE, local_memory_hook)


def call(elapsed):
    stack = next((candidate for candidate in range(0xD000, 0xF000, 0x100)
                  if all(candidate + 0x100 <= pointer or pointer + length <= candidate
                         for pointer, length in heap.values())), None)
    assert stack is not None, "No free scratch stack in generated-level data segment."
    cpu.mem_write(base + stack, struct.pack("<HHHH", 0xFFF0, 0xD000, 0, elapsed))
    for register, value in ((UC_X86_REG_CS, scheduler["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                            (UC_X86_REG_BP, stack + 0x800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(scheduler["address"] + 0x0BB6, 0xDFFF0, count=5_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP),
            cpu.reg_read(UC_X86_REG_SP)) == (0xD000, 0xFFF0, stack + 8)
    return cpu.reg_read(UC_X86_REG_AX)


cases = []
for level, constructor_name in (
    (3, "episode-2-generated-level-generator-oracle.json.gz"),
    (4, "episode-2-generated-level-generator-level4-oracle.json.gz"),
    (5, "episode-2-generated-level-generator-level5-oracle.json.gz"),
):
    constructor_path = EVIDENCE / constructor_name
    constructor_raw = constructor_path.read_bytes()
    constructor = json.loads(gzip.decompress(constructor_raw))
    assert constructor["sourceSha256"] == SOURCE_HASH and constructor["setup"]["level"] == level
    original_data = bytes.fromhex(constructor["dataSegment"])
    original_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in constructor["allocations"]}
    for elapsed in (50, 100):
        heap.clear()
        cpu.mem_write(base, original_data)
        for handle, record in original_records.items():
            pointer = struct.unpack_from("<H", original_data, handle)[0]
            heap[handle] = (pointer, len(record))
            cpu.mem_write(base + pointer, record)
        native["status_calls"].clear()
        assert call(elapsed) == 1
        data = bytes(cpu.mem_read(base, 0x10000))
        records = [dict(handle=handle, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
        cases.append(dict(level=level, elapsed=elapsed,
                          constructorResultSha256=constructor["resultSha256"],
                          constructorFixtureSha256=hashlib.sha256(constructor_raw).hexdigest(),
                          inputDataSha256=hashlib.sha256(original_data).hexdigest(),
                          inputAllocations=len(original_records), dataSegment=data.hex(), allocations=records,
                          statusCalls=native["status_calls"].copy()))

instruction = scheduler["original"][0x0BB6:0x0F52]
assert len(instruction) == 0x39C
result = dict(sourceSha256=SOURCE_HASH,
              instructionSlice=dict(segmentIndex=segments.index(scheduler), offset=0x0BB6,
                                    length=len(instruction), sha256=hashlib.sha256(instruction).hexdigest()),
              cases=cases,
              limitations=["Executes original 1040:0bb6 for50 and100 ticks on one captured constructor state per generated floor level3,4,5.",
                           "Win16 LocalLock/LocalUnlock are shims; calendar and scheduled actor logic execute natively.",
                           "Other clocks, active effects, actors that become due, and day rollover are not covered."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, separators=(",", ":")).encode()).hexdigest()
with OUTPUT.open("wb") as raw:
    with gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=0) as output:
        output.write(json.dumps(result, separators=(",", ":")).encode())
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      cases=[(item["level"], item["elapsed"], len(item["allocations"])) for item in cases],
                      resultSha256=result["resultSha256"]), indent=2))
