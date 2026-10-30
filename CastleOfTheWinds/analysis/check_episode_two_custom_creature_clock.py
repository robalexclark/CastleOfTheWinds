"""Capture the original species-one dispatcher clock-only branches."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import (UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP,
                               UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
movement = json.loads(gzip.decompress((EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz").read_bytes()))
source_files = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in source_files if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path in source_files:
        if path in saved:
            path.write_bytes(saved[path])
        else:
            path.unlink(missing_ok=True)

runtime = native["hook"].__globals__
cpu, base, segments = native["cpu"], native["DATA_BASE"], runtime["segments"]
creature, random_segment, terrain = segments[15], segments[8], segments[17]
handlers, random_calls, message_box_arguments = [], [], []
for offset in (0x200e, 0x2206, 0x34b2):
    cpu.hook_add(UC_HOOK_CODE, lambda uc, address, _size, _user:
        handlers.append(address - creature["address"]),
        begin=creature["address"] + offset, end=creature["address"] + offset)
def capture_random(uc, address, _size, _user):
    if address == random_segment["address"] + 0x031a:
        sp = uc.reg_read(UC_X86_REG_SP)
        random_calls.append(dict(bound=struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0],
                                 before=struct.unpack("<I", uc.mem_read(base + 0x4fca, 4))[0]))
cpu.hook_add(UC_HOOK_CODE, capture_random,
    begin=random_segment["address"] + 0x031a, end=random_segment["address"] + 0x031a)

def capture_message_box(uc, address, _size, _user):
    sp = uc.reg_read(UC_X86_REG_SP)
    return_ip, return_cs = struct.unpack("<HH", uc.mem_read(base + sp, 4))
    message_box_arguments.append(struct.unpack("<4H", uc.mem_read(base + sp + 4, 8)))
    uc.reg_write(UC_X86_REG_SP, sp + 12)  # Native1040:1d70 returns with RETF 8.
    uc.reg_write(UC_X86_REG_CS, return_cs)
    uc.reg_write(UC_X86_REG_IP, return_ip)
cpu.hook_add(UC_HOOK_CODE, capture_message_box,
    begin=random_segment["address"] + 0x1d70, end=random_segment["address"] + 0x1d70)

initial = movement["initial"]
data_source = bytes.fromhex(initial["dataSegment"])
records = [dict(handle=item["handle"], raw=bytearray.fromhex(item["hex"])) for item in initial["allocations"]]
actor = next(item for item in records if len(item["raw"]) >= 38 and
             struct.unpack_from("<H", item["raw"], 28)[0] == item["handle"] and
             item["raw"][1] == 19 and 2 <= item["raw"][23] < 53 and 2 <= item["raw"][22] < 53)
actor_handle = actor["handle"]
cases = []
for species, name, flags, player_delta, seed in (
    (1, "awake-not-due", 0x000f, None, 0x12345678),
    (1, "sleep-bit9-not-due", 0x020e, None, 0x9e3779b9),
    (1, "visible-wake-not-due", 0x000e, (1, 0), 0x01010101),
    (66, "awake-not-due", 0x000f, None, 0x12345678),
    (66, "sleep-bit9-visible-wake-not-due", 0x020e, (1, 0), 0x01010101),
    (66, "sleep-far-not-due", 0x000e, None, 0x9e3779b9),
    (136, "blocked-distance-two-clock-only", 0x000f, (2, 0), 0x12345678),
    (136, "visible-distance-two-one-time-message", 0x000f, (2, 0), 0x12345678),
):
    data = bytearray(data_source)
    struct.pack_into("<I", data, 0x3d0a, 1000)
    struct.pack_into("<I", data, 0x4fca, seed)
    if player_delta is None:
        data[0x4e23], data[0x4e22] = 3, 3
    else:
        data[0x4e23] = actor["raw"][23] + player_delta[0]
        data[0x4e22] = actor["raw"][22] + player_delta[1]
    if species == 136 and name == "blocked-distance-two-clock-only":
        opaque = next(tile for tile in range(256) if terrain["original"][0xf6 + tile * 4] & 0x40)
        opaque_cell = (actor["raw"][22] * 64 + actor["raw"][23] + 1)
        data[0x0cf2 + opaque_cell * 3] = opaque
    else:
        opaque_cell, opaque = None, None
    working = [dict(handle=item["handle"], raw=bytearray(item["raw"])) for item in records]
    current = next(item["raw"] for item in working if item["handle"] == actor_handle)
    current[1] = species
    struct.pack_into("<H", current, 10, flags)
    struct.pack_into("<I", current, 14, 2000)
    heap = runtime["heap"]
    heap.clear()
    cpu.mem_write(base, bytes(data))
    for item in working:
        raw, handle = item["raw"], item["handle"]
        pointer = struct.unpack_from("<H", data, handle)[0]
        heap[handle] = (pointer, len(raw))
        cpu.mem_write(base + pointer, bytes(raw))
    stack = 0xbff0
    cpu.mem_write(base + stack, struct.pack("<7H", 0xfff0, 0xd000, 0, 0, 0, 1, actor_handle))
    for register, value in ((UC_X86_REG_CS, creature["address"] >> 4),
                            (UC_X86_REG_DS, 0xd000), (UC_X86_REG_SS, 0xd000),
                            (UC_X86_REG_BP, 0xb800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    handlers.clear(); random_calls.clear(); message_box_arguments.clear()
    cpu.emu_start(creature["address"] + 0x0ed4, 0xdfff0, count=1_000_000)
    if (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) != (0xd000, 0xfff0):
        raise AssertionError(f"species-one native clock probe did not return: {name}")
    pointer, length = heap[actor_handle]
    output_actor = bytes(cpu.mem_read(base + pointer, length))
    output_data = bytes(cpu.mem_read(base, 0x10000))
    cases.append(dict(species=species, name=name, handle=actor_handle, inputActor=bytes(current).hex(), outputActor=output_actor.hex(),
                      inputRandom=seed, outputRandom=struct.unpack_from("<I", output_data, 0x4fca)[0],
                      randomCalls=random_calls.copy(), enteredHandler=handlers.copy(), opaqueCell=opaque_cell, opaqueTerrain=opaque,
                      messageBoxArguments=[list(args) for args in message_box_arguments],
                      playerX=data[0x4e23], playerY=data[0x4e22], worldClock=1000))

code_slices = {}
for name, segment, offset, length in (("speciesDispatcher", creature, 0x0ed4, 0x0173),
                                      ("speciesOneHandler", creature, 0x2206, 0x0302),
                                      ("species66Handler", creature, 0x200e, 0x0170),
                                      ("species136Handler", creature, 0x34b2, 0x013d),
                                      ("boundedRandom", random_segment, 0x031a, 0x0040),
                                      ("messageBoxHelper", random_segment, 0x1d70, 0x0045)):
    raw = segment["original"][offset:offset + length]
    code_slices[name] = dict(segmentIndex=segments.index(segment), offset=offset, length=length,
                             sha256=hashlib.sha256(raw).hexdigest())
result = dict(sourceSha256=native["SOURCE_HASH"], cases=cases, instructionSlices=code_slices,
              limitations=["Synthetic actors retain captured level-five heap record layouts.",
                            "Species1 and species66 cover mode1 non-due branches; species136 covers blocked and clear distance-two mode1 branches. Adjacent species136 interaction and modes0,2,3 remain open."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, separators=(",", ":")).encode()).hexdigest()
output = EVIDENCE / "episode-2-custom-species-clock-oracle.json.gz"
output.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(cases=[(item["species"], item["name"], item["randomCalls"], item["outputActor"][20:24]) for item in cases],
                      resultSha256=result["resultSha256"], output=str(output)), indent=2))
