"""Capture the native generated-floor descent from a page15-imported save."""
import contextlib
import datetime
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE, UC_HOOK_INTR
from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_CX, UC_X86_REG_DX,
                               UC_X86_REG_IP, UC_X86_REG_SP)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SAVE_TRACE = EVIDENCE / "episode-2-application-save-page15-oracle.json"
OUTPUT = EVIDENCE / "episode-2-imported-level-two-descent-oracle.json.gz"
GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path in GENERATED:
        if path in saved:
            path.write_bytes(saved[path])
        else:
            path.unlink(missing_ok=True)

reload_trace = json.loads(SAVE_TRACE.read_text(encoding="utf-8"))
assert reload_trace["episodeTwoExecutableSha256"] == native["SOURCE_HASH"]
cold = reload_trace["coldLoad"]
cpu, base, heap = native["cpu"], native["DATA_BASE"], native["heap"]
data = bytes.fromhex(cold["loadedData"])
cpu.mem_write(base, data)
heap.clear()
for allocation in cold["loadedAllocations"]:
    record = bytes.fromhex(allocation["record"])
    handle, pointer = allocation["handle"], allocation["pointer"]
    assert len(record) == allocation["length"] and pointer + len(record) <= 0x10000
    heap[handle] = (pointer, len(record))
    cpu.mem_write(base + pointer, record)
native["global_blocks"].clear()
native["next_global_handle"][:] = [0xA000]
native["next_global_offset"][:] = [0x1000]
g = native["invoke_transition_action"].__globals__

def action(value):
    native["status_calls"].clear()
    native["user_calls"].clear()
    g["invoke_transition_action"](value)
    return bytes(cpu.mem_read(base, 0x10000))

action(1)
for value in [8] * 15 + [7] + [8] * 23:
    action(value)
action(1)
for value in [1] * 19 + [7] * 8:
    action(value)
g["story_page_mode"] = True
assert action(7)[0x4E37] == 1
g["story_page_mode"] = False
for value in [3] * 9 + [5] * 10 + [7] * 3 + [1]:
    source = action(value)
assert (source[0x4E23], source[0x4E22], source[0x4E37]) == (9, 14, 1)

dos_date = datetime.date(2026, 10, 25)
dos_time = datetime.time(10, 20, 30, 400000)
dos_calls = []

def dos_interrupt(uc, interrupt, _):
    function = uc.reg_read(UC_X86_REG_AX) >> 8
    assert interrupt == 0x21
    dos_calls.append(function)
    if function == 0x2A:
        uc.reg_write(UC_X86_REG_AX, 0x2A00 | ((dos_date.weekday() + 1) % 7))
        uc.reg_write(UC_X86_REG_CX, dos_date.year)
        uc.reg_write(UC_X86_REG_DX, dos_date.month << 8 | dos_date.day)
    elif function == 0x2C:
        uc.reg_write(UC_X86_REG_CX, dos_time.hour << 8 | dos_time.minute)
        uc.reg_write(UC_X86_REG_DX, dos_time.second << 8 | dos_time.microsecond // 10000)
    else:
        raise AssertionError(f"unrecovered DOS interrupt 21h function {function:02x}")

cpu.hook_add(UC_HOOK_INTR, dos_interrupt)
random_calls = []
random_entry = native["segments"][8]["address"] + 0x031A
generator_entries = []
world_segment = native["segments"][7]["address"] >> 4

def trace_random(uc, address, _size, _):
    if (uc.reg_read(UC_X86_REG_CS) == world_segment and
            uc.reg_read(UC_X86_REG_IP) == 0x0C6C and not generator_entries):
        entry_data = bytes(uc.mem_read(base, 0x10000))
        entry_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(uc.mem_read(base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
        generator_entries.append({"dataSegment": entry_data.hex(),
                                  "dataSegmentSha256": hashlib.sha256(entry_data).hexdigest(),
                                  "allocations": entry_allocations})
    if address == random_entry:
        sp = uc.reg_read(UC_X86_REG_SP)
        return_offset, return_segment = struct.unpack("<HH", uc.mem_read(base + sp, 4))
        bound = struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0]
        random_calls.append({"callerSegment": return_segment, "callerOffset": return_offset, "bound": bound,
                             "state": bytes(uc.mem_read(base + 0x4FCA, 4)).hex()})

cpu.hook_add(UC_HOOK_CODE, trace_random)
source_allocations = [dict(handle=handle, length=length,
                           hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                      for handle, (pointer, length) in sorted(heap.items())]
assert action(10)[0x0096:0x0098] == b"\x03\x00"
native_return = cpu.reg_read(UC_X86_REG_AX)
result = bytes(cpu.mem_read(base, 0x10000))
allocations = [dict(handle=handle, length=length,
                    hex=bytes(cpu.mem_read(base + pointer, length)).hex())
               for handle, (pointer, length) in sorted(heap.items())]
assert dos_calls == [0x2A, 0x2C, 0x2A]
payload = {
    "sourceSha256": native["SOURCE_HASH"],
    "applicationSaveSha256": reload_trace["partOneSaveSha256"],
    "routeActions": [1] + [8] * 15 + [7] + [8] * 23 + [1] + [1] * 19 + [7] * 8 + [7] +
                    [3] * 9 + [5] * 10 + [7] * 3 + [1],
    "source": {"dataSegment": source.hex(),
               "dataSegmentSha256": hashlib.sha256(source).hexdigest(),
               "allocations": source_allocations},
    "descent": {"action": 10, "dosDate": dos_date.isoformat(), "dosTime": "10:20:30.40",
                "dosCalls": dos_calls, "nativeReturn": native_return, "resultDataSegment": result.hex(),
                "resultDataSegmentSha256": hashlib.sha256(result).hexdigest(),
                "allocations": allocations, "randomCalls": random_calls,
                "generatorEntry": generator_entries},
    "instructionSlices": {
        "generatedLevelDispatch": {"segmentIndex": 7, "offset": 0x09D0, "length": 0x4F,
            "sha256": hashlib.sha256(native["segments"][7]["original"][0x09D0:0x0A1F]).hexdigest()},
        "generatedLevelClock": {"segmentIndex": 2, "offset": 0x0846, "length": 0x91,
            "sha256": hashlib.sha256(native["segments"][2]["original"][0x0846:0x08D7]).hexdigest()},
        "generatedLevelBuilder": {"segmentIndex": 7, "offset": 0x0C6C, "length": 0x3DD,
            "sha256": hashlib.sha256(native["segments"][7]["original"][0x0C6C:0x1049]).hexdigest()},
    },
}
encoded = json.dumps(payload, sort_keys=True, separators=(",", ":")).encode()
with OUTPUT.open("wb") as output:
    with gzip.GzipFile(fileobj=output, mode="wb", mtime=0, compresslevel=9) as compressed:
        compressed.write(encoded)
print(f"Wrote {OUTPUT.relative_to(ROOT)} ({len(encoded)} bytes); imported level-two descent reached level three with {len(allocations)} allocations")
