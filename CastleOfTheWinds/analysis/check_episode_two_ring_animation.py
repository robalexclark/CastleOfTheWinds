"""Capture CASTLE2 1090:2096 GDI geometry, option gates and native waits."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path
from types import FunctionType

from unicorn.x86_const import *

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-ring-animation-oracle.json.gz"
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
cpu, segments, data_base = native["cpu"], native["segments"], native["DATA_BASE"]
imports, code, clock = native["stubs"], native["segments"][18]["address"], native["segments"][2]["address"]
original_hook = FunctionType(native["hook"].__code__, native["hook"].__globals__)
hook_globals = native["hook"].__globals__
waits, operations = [], []
clock_reads = [0]
clock_start, clock_step, get_dc = 0, 1, True


def ret(pop_bytes, ax=0):
    sp = cpu.reg_read(UC_X86_REG_SP)
    ip, cs = struct.unpack("<HH", cpu.mem_read(data_base + sp, 4))
    cpu.reg_write(UC_X86_REG_AX, ax)
    cpu.reg_write(UC_X86_REG_SP, sp + 4 + pop_bytes)
    cpu.reg_write(UC_X86_REG_CS, cs)
    cpu.reg_write(UC_X86_REG_IP, ip)


def animation_hook(uc, address, size, user):
    if address == clock + 0x0A38:
        sp = uc.reg_read(UC_X86_REG_SP)
        pointer = struct.unpack("<H", uc.mem_read(data_base + sp + 4, 2))[0]
        ticks = (clock_start + clock_reads[0] * clock_step) % 8_640_000
        clock_reads[0] += 1
        hour, ticks = divmod(ticks, 360_000)
        minute, ticks = divmod(ticks, 6_000)
        second, hundredth = divmod(ticks, 100)
        uc.mem_write(data_base + pointer, bytes((hour, minute, second, hundredth)))
        ret(0)
        return
    if address == code + 0x1CB4:
        sp = uc.reg_read(UC_X86_REG_SP)
        waits.append(struct.unpack("<H", uc.mem_read(data_base + sp + 4, 2))[0])
        return  # The original 1090:1cb4 busy-wait body continues natively.
    if address in imports:
        module, ordinal = imports[address]
        sp = uc.reg_read(UC_X86_REG_SP)
        args = data_base + sp + 4
        if module == 3 and ordinal == 66:  # USER GETDC
            ret(2, 0x7777 if get_dc else 0)
            return
        if module == 3 and ordinal == 68:  # USER RELEASEDC
            operations.append(["RELEASEDC", *struct.unpack("<2H", uc.mem_read(args, 4))])
            ret(4, 1)
            return
        if module == 2 and ordinal == 23:  # GDI ARC
            operations.append(["ARC", *struct.unpack("<9h", uc.mem_read(args, 18))])
            ret(18, 1)
            return
        if module == 2 and ordinal == 4:  # GDI SETROP2
            operations.append(["SETROP2", *struct.unpack("<2H", uc.mem_read(args, 4))])
            ret(4, 13)
            return
    original_hook(uc, address, size, user)


hook_globals.update({"cpu": cpu, "segments": segments, "data_base": data_base,
                     "stubs": imports, "imports": imports, "clock_start": clock_start, "clock_step": clock_step,
                     "clock_reads": clock_reads, "get_dc": get_dc, "waits": waits,
                     "operations": operations, "code": code, "clock": clock,
                     "original_hook": original_hook, "ret": ret})
native["hook"].__code__ = animation_hook.__code__
hook_globals.update({"animation_hook": animation_hook})
memory = bytes(cpu.mem_read(0, 0x100000))
traces = []
for case in range(36):
    cpu.mem_write(0, memory)
    clock_start = (0, 4_320_000, 8_639_950)[case % 3]
    clock_step = (1, 10, 14, 25)[case // 3 % 4]
    get_dc = case != 34
    display, phase = case != 32, 4 if case == 33 else 1
    cpu.mem_write(data_base + 0x00B6, struct.pack("<H", int(display)))
    cpu.mem_write(data_base + 0x4FCE, struct.pack("<H", phase))
    random_state = (0x9E3779B9 * (case + 1)) & 0xFFFFFFFF
    cpu.mem_write(data_base + 0x4EB2, struct.pack("<I", random_state))
    waits.clear()
    operations.clear()
    clock_reads[0] = 0
    hook_globals.update(clock_start=clock_start, clock_step=clock_step, get_dc=get_dc)
    stack = 0xA000
    cpu.mem_write(data_base + stack, struct.pack("<5H", 0xFFF0, 0xD000, 0x80, 300, 400))
    for register, value in ((UC_X86_REG_CS, code >> 4), (UC_X86_REG_DS, data_base >> 4),
                            (UC_X86_REG_SS, data_base >> 4), (UC_X86_REG_BP, 0xB000),
                            (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(code + 0x2096, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP),
            cpu.reg_read(UC_X86_REG_SP)) == (0xD000, 0xFFF0, stack + 10)
    expected_arcs = 16 if display and phase == 1 and get_dc else 0
    actual_arcs = sum(operation[0] == "ARC" for operation in operations)
    assert actual_arcs == expected_arcs, (case, actual_arcs, expected_arcs)
    random_after = struct.unpack("<I", cpu.mem_read(data_base + 0x4EB2, 4))[0]
    assert random_after == random_state, (case, hex(random_after), hex(random_state))
    traces.append(dict(start=clock_start, clockStep=clock_step, display=display,
                       phase=phase, getDC=get_dc, clockReads=clock_reads[0],
                       randomStart=random_state, randomEnd=random_after,
                       waits=waits.copy(), operations=operations.copy()))

instruction_slices = []
for offset, length in ((0x1CB4, 0xF5), (0x2096, 0x1F4)):
    raw = segments[18]["original"][offset:offset + length]
    assert len(raw) == length
    instruction_slices.append(dict(segmentIndex=18, offset=offset, length=length,
                                   sha256=hashlib.sha256(raw).hexdigest()))
result = dict(sourceSha256=SOURCE_HASH, instructionSlices=instruction_slices, traces=traces,
              limitations=["Original C2 1090:2096 and 1090:1cb4 execute; DOS clock and GDI calls are instrumented.",
                           "GDI calls are logged, not rasterized; deterministic clock steps replace host time.",
                           "The effect caller and browser canvas are outside this animation fixture."])
with OUTPUT.open("wb") as raw:
    with gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=0) as output:
        output.write(json.dumps(result, separators=(",", ":")).encode())
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      cases=len(traces), arcs=sum(sum(op[0] == "ARC" for op in trace["operations"])
                                                  for trace in traces),
                      waitCalls=sum(len(trace["waits"]) for trace in traces)), indent=2))
