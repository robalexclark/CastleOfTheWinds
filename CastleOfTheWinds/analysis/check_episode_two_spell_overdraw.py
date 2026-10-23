"""Capture native C2 spell-overdraw cancellation, debit and Constitution loss."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_IP, UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-spell-overdraw-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

GENERATED = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
cpu, heap, segments, base = n["cpu"], n["heap"], n["segments"], n["DATA_BASE"]
spell_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x00E4:0x00E9]) == bytes.fromhex("1e58904555"))
effect_segment = next(i for i, segment in enumerate(segments)
                      if bytes(segment["original"][0x070A:0x070F]) == bytes.fromhex("1e58904555"))
clock_segment = next(i for i, segment in enumerate(segments)
                     if bytes(segment["original"][0x0C59:0x0C5E]) == bytes.fromhex("ff34b80100"))
cpu.mem_write(segments[spell_segment]["address"] + 0x1E5C, b"\xcb")
dialog_calls = []
stubs = n["stubs"]
dialog_address = next(address for address, value in stubs.items() if value == (3, 1))
del stubs[dialog_address]

def dialog_hook(machine, address, size, user):
    if address != dialog_address:
        return
    sp = machine.reg_read(UC_X86_REG_SP)
    args = list(struct.unpack("<4H", machine.mem_read(base + sp + 4, 8)))
    def read_text(offset):
        raw = bytearray()
        for index in range(256):
            value = machine.mem_read(base + offset + index, 1)[0]
            if value == 0:
                return raw.decode("latin-1")
            raw.append(value)
        raise AssertionError("C2 overdraw dialog text is not terminated.")
    response = current[0]
    dialog_calls.append(dict(arguments=args, text=read_text(args[1]), caption=read_text(args[3]), response=response))
    n["ret"](8, response)

current = [0]
cpu.hook_add(UC_HOOK_CODE, dialog_hook)

def call(offset, arguments):
    sp = 0xE000
    cpu.mem_write(base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    cpu.reg_write(UC_X86_REG_CS, segments[spell_segment]["address"] >> 4)
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.emu_start(segments[spell_segment]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def reset(seed, mana=0, *, health=None, maximum_health=None, constitution=None):
    cpu.mem_write(base, n["level_two_data"])
    heap.clear(); heap.update(n["level_two_heap"])
    for allocation in n["level_two_allocations"]:
        handle = allocation["handle"]
        pointer, length = heap[handle]
        raw = bytes.fromhex(allocation["hex"])
        assert len(raw) == length
        cpu.mem_write(base + pointer, raw)
    hook_globals = n["hook"].__globals__
    hook_globals["next_handle"], hook_globals["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    cpu.mem_write(base + 0x4E06, struct.pack("<h", mana))
    if health is not None:
        cpu.mem_write(base + 0x4E02, struct.pack("<h", health))
    if maximum_health is not None:
        cpu.mem_write(base + 0x4E04, struct.pack("<h", maximum_health))
    if constitution is not None:
        for offset in (0x4DEE + 2, 0x4DF2 + 2):
            cpu.mem_write(base + offset, bytes([constitution]))
    cpu.mem_write(base + 0x4FCA, struct.pack("<I", seed))
    n["status_calls"].clear(); dialog_calls.clear()

def snapshot():
    return dict(dataSegment=bytes(cpu.mem_read(base, 0x10000)).hex(), allocations=[
        dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
        for handle, (pointer, length) in sorted(heap.items())])

def slice_info(segment_index, offset, length):
    code = segments[segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

traces = []
def has_constitution_loss(seed):
    reset(seed)
    assert call(0, [0]) == 0
    before = cpu.mem_read(base + 0x4DEE, 20)
    current[0] = 6
    call(0x00E4, [0])
    return cpu.mem_read(base + 0x4DEE, 20) != before

no_loss_seed, loss_seed = 0x4000, 1
assert not has_constitution_loss(no_loss_seed) and has_constitution_loss(loss_seed)
for name, seed, response, health, maximum_health, constitution in (
    ("declined", no_loss_seed, 7, None, None, None),
    ("accepted-no-constitution-loss", no_loss_seed, 6, None, None, None),
    ("accepted-constitution-loss", loss_seed, 6, None, None, None),
    ("accepted-fatal-constitution-loss", loss_seed, 6, 1, 10, 20)):
    reset(seed, health=health, maximum_health=maximum_health, constitution=constitution)
    assert call(0, [0]) == 0
    assert cpu.mem_read(base + 0x55C, 1) == b"\x01"
    assert struct.unpack_from("<h", cpu.mem_read(base + 0x73A, 2))[0] == 0
    n["status_calls"].clear()
    before = snapshot()
    current[0] = response
    native_return = call(0x00E4, [0])
    after = snapshot()
    data_before, data_after = bytes.fromhex(before["dataSegment"]), bytes.fromhex(after["dataSegment"])
    assert dialog_calls and dialog_calls[-1]["response"] == response
    fatal = name == "accepted-fatal-constitution-loss"
    assert native_return == 7 if response == 7 else native_return == (0 if fatal else 1)
    trace = dict(name=name, setup=dict(spellIndex=0, manaCost=1, initialMana=0, rngSeed=seed,
        dialogResponse=response, initialHealth=health, initialMaximumHealth=maximum_health,
        initialConstitution=constitution, castSlice=slice_info(spell_segment, 0x00E4, 251),
        effectSlice=slice_info(effect_segment, 0x070A, 1984),
        timeSlice=slice_info(clock_segment, 0x0C59, 0x97)), before=before, after=after,
        nativeReturn=native_return, dialogCalls=dialog_calls.copy(), statusCalls=n["status_calls"].copy(),
        constitutionBefore=data_before[0x4DF2 + 2:0x4DF2 + 3].hex(),
        constitutionAfter=data_after[0x4DF2 + 2:0x4DF2 + 3].hex())
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    traces.append(trace)

declined_before = bytes.fromhex(traces[0]["before"]["dataSegment"])
declined_after = bytes.fromhex(traces[0]["after"]["dataSegment"])
assert declined_before[0x4E06:0x4E08] == declined_after[0x4E06:0x4E08]
assert declined_before[0x4FCA:0x4FCE] == declined_after[0x4FCA:0x4FCE]
assert declined_before[0x4DF2:0x4DF3] == declined_after[0x4DF2:0x4DF3]
assert declined_before[0x0CF2:0x3CF2] == declined_after[0x0CF2:0x3CF2]
assert traces[0]["before"]["allocations"] == traces[0]["after"]["allocations"]
assert struct.unpack_from("<h", bytes.fromhex(traces[1]["after"]["dataSegment"]), 0x4E06)[0] == -1
assert traces[1]["constitutionBefore"] == traces[1]["constitutionAfter"]
assert traces[2]["constitutionBefore"] != traces[2]["constitutionAfter"]
fatal_data = bytes.fromhex(traces[3]["after"]["dataSegment"])
assert fatal_data[0x4FCE] == 4
assert fatal_data[0x4E94:0x4E94 + len(b"Killed by a fatally low Constitution\0")] == b"Killed by a fatally low Constitution\0"
digest = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
result = dict(sourceSha256=SOURCE_HASH, resultSha256=digest, traces=traces, limits=[
    "Native1090:00e4 and1068:070a execute;32f0:015c is shimmed only to supply the recorded dialog answer.",
    "One learned index0 cast is captured at mana0 for decline, accepted no-loss and accepted Constitution-loss outcomes.",
    "The seed initializes original C2 RNG state; no random return value is forced."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(resultSha256=digest, traces=len(traces), output=str(OUTPUT)), indent=2))
