"""Capture the west-room north/east route through the Carrion Creeper's lethal attack."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level2-west-north-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
ACTIONS = [1, 3, 4, 3, 3, 3, 3]

with contextlib.redirect_stdout(io.StringIO()):
    east = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_two_east_room.py"))

cpu, base, native = east["cpu"], east["base"], east["n"]
source = east["steps"][-1]
assert source["position"] == [3, 15]
assert source["clock"] == "ad0d0000" and source["random"] == "426f8aff"
cpu.mem_write(base, bytes.fromhex(source["dataSegment"]))
heap = east["heap"]
heap.clear()
heap.update(native["level_two_heap"])
for item in source["allocations"]:
    pointer, length = heap[item["handle"]]
    raw = bytes.fromhex(item["hex"])
    assert len(raw) == length == item["length"]
    cpu.mem_write(base + pointer, raw)
native["next_handle"] = native["level_two_next_handle"]
native["next_pointer"] = native["level_two_next_pointer"]
hook_globals = east["trace_code"].__globals__
hook_globals["calls"].clear()
hook_globals["random_calls"].clear()
calls, random_calls, steps = hook_globals["calls"], hook_globals["random_calls"], []
for index, action in enumerate(ACTIONS):
    hook_globals["current_step"] = index
    calls.append([])
    random_calls.append([])
    native["user_calls"].clear()
    native["status_calls"].clear()
    native["invoke_transition_action"](action)
    data = bytes(cpu.mem_read(base, 0x10000))
    allocations = east["capture_allocations"]()
    steps.append(dict(action=action, nativeReturn=cpu.reg_read(east["UC_X86_REG_AX"]),
        position=[data[0x4E23], data[0x4E22]], clock=data[0x3D0A:0x3D0E].hex(),
        random=data[0x4FCA:0x4FCE].hex(),
        mapSha256=hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
        dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest(),
        actors=east["capture_actors"](allocations), allocations=allocations,
        callEntries=calls[index].copy(), rngCalls=random_calls[index].copy(),
        userCalls=native["user_calls"].copy(), statusCalls=native["status_calls"].copy(), sceneSupported=True))

digest = hashlib.sha256()
digest.update(bytes.fromhex(east["result"]["resultSha256"]))
for item in steps:
    digest.update(struct.pack("<HB", item["action"], item["nativeReturn"]))
    digest.update(bytes.fromhex(item["dataSegmentSha256"]))
    for name in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
        digest.update(json.dumps(item[name], separators=(",", ":")).encode())
    for actor in item["actors"]:
        digest.update(struct.pack("<H", actor["handle"]) + bytes.fromhex(actor["record"]))
    digest.update(b"\x01")

result = dict(sourceSha256=SOURCE_HASH,
    eastRoomResultSha256=east["result"]["resultSha256"],
    sourceDataSegmentSha256=source["dataSegmentSha256"], actions=ACTIONS, steps=steps,
    instructionSlices=east["slices"], resultSha256=digest.hexdigest(),
    emulator="Unicorn executes the original CASTLE2 movement, scheduler, creature dispatcher and Huge Ogre and Carrion Creeper handlers from the captured route. RNG advances normally; USER calls and movable-memory backing are bounded shims.",
    limitations=["Only the captured actions 1,3,4,3,3,3,3 from (3,15) at clock 0x0dad and RNG 0xff8a6f42 are represented. Other west-room actions, seeds, player states and Windows presentation remain unsupported."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, indent=2)
    output.write("\n")
print(json.dumps(dict(steps=[dict(position=step["position"], clock=step["clock"], random=step["random"],
    health=struct.unpack_from("<h", bytes.fromhex(step["dataSegment"]), 0x4E02)[0], calls=step["callEntries"],
    rng=step["rngCalls"], messages=step["statusCalls"]) for step in steps],
    resultSha256=result["resultSha256"], output=str(OUTPUT)), indent=2))
