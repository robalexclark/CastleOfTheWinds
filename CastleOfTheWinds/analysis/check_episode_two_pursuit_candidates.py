"""Capture native C2 pursuit candidates with controlled player-block cells."""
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
                               UC_X86_REG_IP, UC_X86_REG_SS, UC_X86_REG_SP)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-pursuit-candidates-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, heap, base = n["cpu"], n["heap"], n["DATA_BASE"]
code_base = n["segments"][15]["address"]
initial_data = n["level_two_data"]
initial_heap = n["level_two_heap"].copy()
initial_allocations = n["level_two_allocations"]
actor_handle = next(allocation["handle"] for allocation in initial_allocations
                    if allocation["length"] >= 24 and bytes.fromhex(allocation["hex"])[1] == 19)
actor_pointer = initial_heap[actor_handle][0]
actor_record = bytes.fromhex(next(a["hex"] for a in initial_allocations if a["handle"] == actor_handle))
origin = [actor_record[23], actor_record[22]]
cases = [
    ("diagonal-open", [origin[0] + 2, origin[1] + 2], [12, 24]),
    ("diagonal-blocked-by-player", [origin[0] + 2, origin[1] + 2], [origin[0] + 1, origin[1] + 1]),
    ("horizontal-blocked-by-player", [origin[0] + 2, origin[1]], [origin[0] + 1, origin[1]]),
    ("vertical-blocked-by-player", [origin[0], origin[1] + 2], [origin[0], origin[1] + 1]),
    ("west-edge", [0, origin[1]], [12, 24]),
]
results = []
current = None

def stack_word(bp, offset):
    ss = cpu.reg_read(UC_X86_REG_SS)
    address = ((ss << 4) + bp + offset) & 0xfffff
    return struct.unpack("<H", cpu.mem_read(address, 2))[0]

def trace(_cpu, address, _size, _user):
    global current
    offset = address - code_base
    if offset == 0x37A3:
        bp = _cpu.reg_read(UC_X86_REG_BP)
        ptr = stack_word(bp, 0x0c)
        current["origin"] = [_cpu.mem_read(base + ptr + 0x17, 1)[0],
                             _cpu.mem_read(base + ptr + 0x16, 1)[0]]
        current["target"] = [stack_word(bp, 8), stack_word(bp, 10)]
        current["mode"] = stack_word(bp, 6)
    elif offset == 0x3CE9 and current is not None:
        bp = _cpu.reg_read(UC_X86_REG_BP)
        current["checks"].append(dict(mode=stack_word(bp, 6),
                                      position=[stack_word(bp, 8), stack_word(bp, 10)], result=None))
    elif offset == 0x3E09 and current is not None and current["checks"][-1]["result"] is None:
        current["checks"][-1]["result"] = _cpu.reg_read(UC_X86_REG_AX) != 0

cpu.hook_add(UC_HOOK_CODE, trace)
for name, target, player in cases:
    cpu.mem_write(base, initial_data)
    heap.clear(); heap.update(initial_heap)
    for allocation in initial_allocations:
        pointer, _ = heap[allocation["handle"]]
        cpu.mem_write(base + pointer, bytes.fromhex(allocation["hex"]))
    n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    cpu.mem_write(base + 0x4e23, bytes([player[0]]))
    cpu.mem_write(base + 0x4e22, bytes([player[1]]))
    current = dict(name=name, target=target, player=player, checks=[])
    stack = 0xe000
    cpu.mem_write(base + stack, struct.pack("<HHHHHH", n["WORLD_STOP"], n["world_selector"],
                                            0, target[0], target[1], actor_pointer))
    for register, value in ((UC_X86_REG_CS, code_base >> 4), (UC_X86_REG_DS, 0xd000),
                            (UC_X86_REG_SS, 0xd000), (UC_X86_REG_BP, 0xe800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(code_base + 0x3794, 0, count=3_000_000)
    assert cpu.reg_read(UC_X86_REG_CS) == n["world_selector"] and cpu.reg_read(UC_X86_REG_IP) == n["WORLD_STOP"]
    current["finalPosition"] = [cpu.mem_read(base + actor_pointer + 23, 1)[0],
                                 cpu.mem_read(base + actor_pointer + 22, 1)[0]]
    results.append(current)
    current = None

expected = [
    ([[2, 14]], [True], [2, 14]),
    ([[2, 14], [1, 14]], [False, True], [1, 14]),
    ([[2, 13], [2, 14]], [False, True], [2, 14]),
    ([[1, 14], [2, 14]], [False, True], [2, 14]),
    ([[0, 13], [0, 14], [0, 12]], [False, False, False], [1, 13]),
]
for case, (positions, results_expected, final_position) in zip(results, expected, strict=True):
    assert [check["position"] for check in case["checks"]] == positions
    assert [check["result"] for check in case["checks"]] == results_expected
    assert case["finalPosition"] == final_position

slices = {}
for name, offset, length in (("positionTowardTarget", 0x3794, 493),
                              ("validateMove", 0x3CDA, 303),
                              ("relocateCreature", 0x3ABE, 538)):
    code = n["segments"][15]["original"][offset:offset + length]
    slices[name] = dict(segmentIndex=15, offset=offset, length=length,
                        sha256=hashlib.sha256(code).hexdigest())
result = dict(sourceSha256=SOURCE_HASH, cases=results, instructionSlices=slices,
              emulator="Unicorn executes original CASTLE2 1078:3794, 1078:3cda and 1078:3abe. The player coordinate blocks selected candidates in three cases; RNG is not forced.",
              limitations=["These five captures cover one actor origin, mode0 and the level-two map. They do not establish other actor origins, mode1 terrain rules, all object collisions or all fallback paths."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(cases=len(results), checks=[len(case["checks"]) for case in results],
                      finalPositions=[case["finalPosition"] for case in results],
                      resultSha256=result["resultSha256"], fixture=OUTPUT.name), indent=2))
