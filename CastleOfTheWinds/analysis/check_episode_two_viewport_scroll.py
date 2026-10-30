"""Capture native C2 generated-floor camera movement through 1028:0464."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import (UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
TRANSITION = EVIDENCE / "episode-2-generated-level-transition-oracle.json.gz"
TELEPORT = EVIDENCE / "episode-2-generated-teleport-scroll-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-viewport-scroll-oracle.json.gz"
saved = {path: path.read_bytes() for path in (TRANSITION, TELEPORT) if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_transition.py"))
    level = native["level5"]
    data = bytes.fromhex(level["dataSegment"])
    records = {row["handle"]: bytes.fromhex(row["hex"]) for row in level["allocations"]}
    runtime = native["native"]["hook"].__globals__
    cpu, base = native["native"]["cpu"], native["native"]["DATA_BASE"]
    segments, heap = runtime["segments"], runtime["heap"]
    code = segments[5]
    original = code["original"][0x0464:0x0589]
    slice_info = dict(segmentIndex=5, offset=0x0464, length=len(original),
                      sha256=hashlib.sha256(original).hexdigest())

    cases = []
    for left, top, x, y in ((10, 8, 15, 12), (10, 8, 12, 12), (10, 8, 30, 12),
                            (10, 8, 60, 12), (10, 8, 0, 12), (10, 8, 15, 10),
                            (10, 8, 15, 27), (10, 8, 15, 63), (10, 8, 15, 0),
                            (0, 0, 3, 3), (32, 32, 35, 35), (32, 32, 61, 61)):
        current = bytearray(data)
        # Native SetScrollPos uses the configured viewport extent and edge margins.
        struct.pack_into("<HHHH", current, 0x0242, 3, 3, 8, 8)
        struct.pack_into("<H", current, 0x4A64, 22)
        struct.pack_into("<H", current, 0x4E6E, 20)
        # The scroll fields are separate globals: left, right, top and bottom.
        struct.pack_into("<H", current, 0x3D92, left)
        struct.pack_into("<H", current, 0x4CEE, top)
        struct.pack_into("<H", current, 0x4EE4, left + 22)
        struct.pack_into("<H", current, 0x3D06, top + 20)
        current[0x4E23], current[0x4E22] = data[0x4E23], data[0x4E22]
        current[0x00B4] = 0

        cpu.mem_write(base, bytes(current))
        heap.clear()
        heap.update({handle: (struct.unpack_from("<H", current, handle)[0], len(raw))
                     for handle, raw in records.items()})
        for handle, raw in records.items():
            cpu.mem_write(base + heap[handle][0], raw)
        runtime["next_handle"], runtime["next_pointer"] = level["nextHandle"], level["nextPointer"]
        runtime["user_calls"].clear()
        stack = 0xB000
        cpu.mem_write(base + stack, struct.pack("<HHHHH", 0xFFF0, 0xD000, 0, x, y))
        for register, value in ((UC_X86_REG_CS, code["address"] >> 4),
                                (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000),
                                (UC_X86_REG_BP, 0xA800), (UC_X86_REG_SP, stack)):
            cpu.reg_write(register, value)
        cpu.emu_start(code["address"] + 0x0464, base + 0xFFF0, count=100_000)
        assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP),
                cpu.reg_read(UC_X86_REG_SP)) == (0xD000, 0xFFF0, stack + 10)
        after = bytes(cpu.mem_read(base, 0x10000))
        cases.append(dict(name=f"left{left}-top{top}-x{x}-y{y}", position=[x, y], inputData=current.hex(),
                           outputData=after.hex(), userCalls=runtime["user_calls"].copy()))

    result = dict(sourceSha256=hashlib.sha256(native["native"]["source"]).hexdigest(),
                  inputLevelSha256=level["sha256"], instructionSlice=slice_info, cases=cases,
                  limits=["Direct native 1028:0464 calls use native configured viewport dimensions and margins.",
                          "Movement's 1028:058c special-terrain camera branch and Windows pixels are outside this fixture."])
    digest = hashlib.sha256()
    for case in cases:
        digest.update(hashlib.sha256(bytes.fromhex(case["inputData"])).digest())
        digest.update(hashlib.sha256(bytes.fromhex(case["outputData"])).digest())
    result["resultSha256"] = digest.hexdigest()
    OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
    print(json.dumps(dict(cases=len(cases), instruction=slice_info,
                          compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                          resultSha256=result["resultSha256"]), indent=2))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)
    for path in (TRANSITION, TELEPORT):
        if path not in saved:
            path.unlink(missing_ok=True)
