"""Capture C2's native immediate equipment-effect state writes."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-equipment-effects-oracle.json.gz"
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
cpu, segments, base = native["cpu"], native["segments"], native["DATA_BASE"]
code = segments[13]
selector, stack = code["address"] >> 4, 0xA000


def word(offset):
    return struct.unpack("<H", cpu.mem_read(base + offset, 2))[0]


def invoke_at(offset, arguments):
    cpu.mem_write(base + stack, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, selector), (UC_X86_REG_DS, 0xD000),
                            (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xB000),
                            (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(code["address"] + offset, 0xDFFF0, count=1_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    assert cpu.reg_read(UC_X86_REG_SP) == stack + 4 + 2 * len(arguments)


def invoke(arguments):
    invoke_at(0x070A, arguments)


def state(*ranges):
    return {f"{offset:04x}": bytes(cpu.mem_read(base + offset, length)).hex()
            for offset, length in ranges}


for offset in (0x0090, 0x0092, 0x0094, 0x4E14, 0x4E2C, 0x4E76):
    cpu.mem_write(base + offset, bytes(24 if offset == 0x4E76 else 2))

cases = {}
for kind, offset, label in ((1, 0x4E16, "hitModifier"), (2, 0x4E18, "damageModifier")):
    invoke([1, 0, 0, 0, 7, kind])
    cases[label + "On"] = state((offset, 2))
    invoke([1, 1, 0, 0, 7, kind])
    cases[label + "Off"] = state((offset, 2))
    cpu.mem_write(base + offset, struct.pack("<H", 0xFFFC))
    invoke([1, 0, 0, 0, 7, kind])
    cases[label + "WrapOn"] = state((offset, 2))
    invoke([1, 1, 0, 0, 7, kind])
    cases[label + "WrapOff"] = state((offset, 2))

for kind in (90, 97):
    cpu.mem_write(base, bytes(0x10000))
    before = bytes(cpu.mem_read(base, 0x6000))
    invoke([1, 0, 0, 0, 1, kind])
    after = bytes(cpu.mem_read(base, 0x6000))
    assert before == after, (kind, "native default branch changed gameplay data")
    cases[f"noOp{kind}"] = dict(beforeSha256=hashlib.sha256(before).hexdigest(),
                                afterSha256=hashlib.sha256(after).hexdigest())

invoke([1, 0, 1, 4, 3, 13])
cases["attackOn"] = state((0x0090, 6))
invoke([1, 1, 1, 4, 3, 13])
cases["attackOff"] = state((0x0090, 6))

invoke([1, 0, 0x1234, 0xABCD, 0x0048, 14])
cases["conditionalOn"] = state((0x4E2C, 2), (0x4E76, 24))
invoke([1, 1, 0x1234, 0xABCD, 0x0048, 14])
cases["conditionalOff"] = state((0x4E2C, 2), (0x4E76, 24))

rows = bytes.fromhex("080001000b00480002001600800003002100a00004002c00")
cpu.mem_write(base + 0x4E2C, struct.pack("<H", 3))
cpu.mem_write(base + 0x4E76, rows)
invoke([1, 1, 0x1234, 0xABCD, 0x0048, 14])
cases["conditionalCompaction"] = state((0x4E2C, 2), (0x4E76, 24))

# Native effect12 adjusts current mana and, with argument bit0, maximum mana too.
mana_effects = []
for current, maximum, parameter, reverse in ((12, 20, 5, 0), (17, 25, 5, 1), (7, 11, 0, 0)):
    cpu.mem_write(base, native["level_two_data"])
    cpu.mem_write(base + 0x4E06, struct.pack("<H", current))
    cpu.mem_write(base + 0x4E08, struct.pack("<H", maximum))
    before = bytes(cpu.mem_read(base, 0x5000)).hex()
    message_start = len(native["status_calls"])
    invoke([1, reverse, 1, 0, parameter, 12])
    mana_effects.append(dict(before=before, after=bytes(cpu.mem_read(base, 0x5000)).hex(),
                             messages=[entry[1] for entry in native["status_calls"][message_start:]],
                             reverse=bool(reverse), parameter=parameter))
cases["manaEffect12"] = mana_effects

cpu.mem_write(base + 0x4E14, b"\0\0")
invoke([1, 0, 0, 0, 5, 56])
cases["traitOn"] = state((0x4E14, 2))
invoke([1, 1, 0, 0, 5, 56])
cases["traitOff"] = state((0x4E14, 2))

shield_transitions = []
for current, parameter, reverse in ((0, 6, 0), (12, 6, 1), (6, 6, 1), (0, 0, 0), (32767, 2, 0)):
    cpu.mem_write(base + 0x4E14, struct.pack("<h", current))
    message_start = len(native["status_calls"])
    invoke([1, reverse, 0, 0, parameter, 3])
    shield_transitions.append(dict(current=current, parameter=parameter, reverse=bool(reverse),
                                   state=state((0x4E14, 2)),
                                   messages=[entry[1] for entry in native["status_calls"][message_start:]]))
cases["shieldTransitions"] = shield_transitions

for kind, index, name in ((*((kind, kind - 35, {35: "fire", 36: "cold", 37: "lightning", 38: "acid",
                            39: "fear", 40: "drainLife", 41: "confusion"}.get(kind, f"resistance{kind}"))
                           for kind in range(35, 46)),
                           (62, 11, "levitation"), (93, 21, "monsterSense"))):
    offset = 0x4A1E + index * 2
    cpu.mem_write(base + offset, b"\0\0")
    message_start = len(native["status_calls"])
    invoke([1, 0, 0, 0, 1, kind])
    cases[name + "On"] = dict(state=state((offset, 2)),
                              messages=[entry[1] for entry in native["status_calls"][message_start:]])
    message_start = len(native["status_calls"])
    invoke([1, 1, 0, 0, 1, kind])
    cases[name + "Off"] = dict(state=state((offset, 2)),
                               messages=[entry[1] for entry in native["status_calls"][message_start:]])
    if kind != 93:
        transitions = []
        for current, parameter, reverse in ((2, 1, 0), (2, 1, 1), (-2, 1, 0), (-2, 1, 1),
                                             (0, 1, 1), (0, 0, 0), (32767, 2, 0)):
            cpu.mem_write(base + offset, struct.pack("<h", current))
            message_start = len(native["status_calls"])
            invoke([1, reverse, 0, 0, parameter, kind])
            transitions.append(dict(current=current, parameter=parameter, reverse=bool(reverse),
                                    state=state((offset, 2)),
                                    messages=[entry[1] for entry in native["status_calls"][message_start:]]))
        cases[name + "Transitions"] = transitions

# Native effect10 adjusts current health; argument bits0 and2 also adjust maximum health and word4e30.
health_effects = []
for current, maximum, auxiliary, parameter, flags, reverse in (
        (12, 20, 7, 5, 5, 0), (17, 25, 12, 5, 5, 1),
        (12, 20, 7, 5, 0, 0), (12, 20, 7, 5, 4, 0),
        (7, 11, 3, 0, 5, 0), (0xFFFC, 0xFFFE, 0xFFFD, 7, 5, 0)):
    cpu.mem_write(base, native["level_two_data"])
    cpu.mem_write(base + 0x4E02, struct.pack("<H", current))
    cpu.mem_write(base + 0x4E04, struct.pack("<H", maximum))
    cpu.mem_write(base + 0x4E30, struct.pack("<H", auxiliary))
    before = bytes(cpu.mem_read(base, 0x5000)).hex()
    invoke([1, reverse, flags, 0, parameter, 10])
    health_effects.append(dict(before=before, after=bytes(cpu.mem_read(base, 0x5000)).hex(),
                               messages=[], reverse=bool(reverse), parameter=parameter, flags=flags))
cases["healthEffect10"] = health_effects

# Native effect11 adjusts the raw DS:4e0a word by the signed parameter.
level_effects = []
for current, parameter, reverse in ((12, 5, 0), (17, 5, 1), (0xFFFC, 7, 0)):
    cpu.mem_write(base, native["level_two_data"])
    cpu.mem_write(base + 0x4E0A, struct.pack("<H", current))
    before = bytes(cpu.mem_read(base, 0x5000)).hex()
    invoke([1, reverse, 0, 0, parameter, 11])
    level_effects.append(dict(before=before, after=bytes(cpu.mem_read(base, 0x5000)).hex(),
                              messages=[], reverse=bool(reverse), parameter=parameter))
cases["levelEffect11"] = level_effects

# Captured C2 item records use only the Modifier8 mask for attribute kinds 4-7.
attribute_parameters = {4: (-10, -5, 5, 15), 5: (-10, 15), 6: (-10, 5, 10), 7: (-10, -5, 5, 10, 15)}
attribute_cases = []
for kind, parameters in attribute_parameters.items():
    for parameter in parameters:
        cpu.mem_write(base, native["level_two_data"])
        before = bytes(cpu.mem_read(base, 0x5000)).hex()
        native["status_calls"].clear()
        invoke([1, 0, 8, 0, parameter & 0xFFFF, kind])
        attribute_cases.append(dict(kind=kind, parameter=parameter,
                                    before=before,
                                    after=bytes(cpu.mem_read(base, 0x5000)).hex(),
                                    messages=[entry[1] for entry in native["status_calls"]]))
cases["attributeModifier8"] = attribute_cases

cpu.mem_write(base, native["level_two_data"])
invoke_at(0x14A6, [0xFFFF, 0])
cpu.mem_write(base + 0x4DFE, bytes(((-20) & 0xFF,)))
cpu.mem_write(base + 0x4DF2, bytes((25,)))
invoke_at(0x14A6, [1, 0])
critical_before = bytes(cpu.mem_read(base, 0x5000)).hex()
native["status_calls"].clear()
invoke([1, 0, 8, 0, (-10) & 0xFFFF, 4])
cases["attributeCritical"] = dict(before=critical_before,
                                   after=bytes(cpu.mem_read(base, 0x5000)).hex(),
                                   messages=[entry[1] for entry in native["status_calls"]])

callback = native["segments"][11]["original"]
result = dict(sourceSha256=SOURCE_HASH, nativeEntry="1068:070a", cases=cases,
              instructionSlices=[
                  dict(segmentIndex=13, offset=start, length=end - start,
                       sha256=hashlib.sha256(code["original"][start:end]).hexdigest())
                  for start, end in ((0x070A, 0x1006), (0x1006, 0x1056), (0x1058, 0x1092), (0x1094, 0x135F), (0x1372, 0x1486))] +
              [dict(segmentIndex=11, offset=start, length=end - start,
                    sha256=hashlib.sha256(callback[start:end]).hexdigest())
               for start, end in ((0x1362, 0x1438), (0x1438, 0x14F4))],
              limitations=["Runs the original relocated C2 effect dispatcher with controlled effect arguments.",
                           "This does not recover inventory selection, equip/unequip UI actions, action cost, curses, or other effect kinds."])
with OUTPUT.open("wb") as raw:
    with gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=0) as output:
        output.write(json.dumps(result, separators=(",", ":")).encode())
print(json.dumps({"cases": len(cases), "output": str(OUTPUT),
                  "resultSha256": hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()}, indent=2))
