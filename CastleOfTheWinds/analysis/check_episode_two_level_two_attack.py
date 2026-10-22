"""Capture the Huge Ogre encounter, pursuit, and seeded player melee cases in CASTLE2."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
WAKE_OUTPUT = EVIDENCE / "episode-2-level2-wake-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-level2-attack-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
WAKE_HASH = "94ce6e3e2262a95a23edb7af73f280c92111fd89b741f28ffd1f4e78cb5180d9"

with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_level_two_wake.py"))
with gzip.open(WAKE_OUTPUT, "rt", encoding="utf-8") as source:
    wake = json.load(source)
assert wake["sourceSha256"] == SOURCE_HASH and wake["resultSha256"] == WAKE_HASH
emulator = n["n"]
cpu, heap = emulator["cpu"], emulator["heap"]
base = n["base"]
assert bytes(cpu.mem_read(base, 0x10000)).hex() == wake["steps"][-1]["dataSegment"]

entries = {"defaultCreatureHandler": 0x1142, "positionTowardTarget": 0x3794,
           "validateMove": 0x3cda, "relocateCreature": 0x3abe,
           "adjacentActionLoop": 0x4198, "descriptorAction": 0x4204,
           "hitCheck": 0x4374, "ordinaryDamage": 0x440c}
code_base = emulator["segments"][15]["address"]
call_entries = []
random_entry = emulator["segments"][8]["address"] + 0x31a
random_return = emulator["segments"][8]["address"] + 0x35e
random_calls = []
current_step = -1

def trace_entry(_cpu, address, _size, _user):
    offset = address - code_base
    for name, entry in entries.items():
        if offset == entry:
            call_entries[current_step].append(name)

cpu.hook_add(UC_HOOK_CODE, trace_entry)

player_entries = {0x127e: "playerBumpAttack", 0x1396: "playerHitCheck"}
player_code_base = emulator["segments"][5]["address"]

def trace_player_entry(_cpu, address, _size, _user):
    for offset, name in player_entries.items():
        if address == player_code_base + offset:
            call_entries[current_step].append(name)

cpu.hook_add(UC_HOOK_CODE, trace_player_entry)

def trace_random(_cpu, address, _size, _user):
    if address == random_entry:
        sp = _cpu.reg_read(UC_X86_REG_SP)
        ss = _cpu.reg_read(UC_X86_REG_SS)
        stack = ((ss << 4) + sp + 4) & 0xfffff
        bound = struct.unpack("<H", _cpu.mem_read(stack, 2))[0]
        random_calls[current_step].append(dict(input=bytes(_cpu.mem_read(base + 0x4fca, 4)).hex(),
                                               bound=bound, output=None, value=None))
    elif address == random_return:
        call = random_calls[current_step][-1]
        call["output"] = bytes(_cpu.mem_read(base + 0x4fca, 4)).hex()
        call["value"] = _cpu.reg_read(UC_X86_REG_AX) & 0xffff

cpu.hook_add(UC_HOOK_CODE, trace_random)

def capture_allocations():
    return [dict(handle=handle, length=length,
                 hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]


def capture_player_melee_continuation_step(action):
    global current_step
    current_step = len(call_entries)
    call_entries.append([])
    random_calls.append([])
    emulator["user_calls"].clear()
    emulator["status_calls"].clear()
    emulator["invoke_transition_action"](action)
    data = bytes(cpu.mem_read(base, 0x10000))
    allocations = capture_allocations()
    list_handle = struct.unpack_from("<H", data, 0x4fd2)[0]
    list_bytes = bytes.fromhex(next(item["hex"] for item in allocations if item["handle"] == list_handle))
    actors = []
    for actor_index in range(struct.unpack_from("<H", list_bytes)[0]):
        handle = struct.unpack_from("<H", list_bytes, 4 + actor_index * 2)[0]
        record = next(item for item in allocations if item["handle"] == handle)
        actors.append(dict(handle=handle, record=record["hex"]))
    return dict(action=action, nativeReturn=cpu.reg_read(UC_X86_REG_AX),
                position=[data[0x4e23], data[0x4e22]], clock=data[0x3d0a:0x3d0e].hex(),
                random=data[0x4fca:0x4fce].hex(), health=data[0x4e02:0x4e04].hex(),
                mapSha256=hashlib.sha256(data[0x0cf2:0x0cf2 + 0x3000]).hexdigest(),
                dataSegmentSha256=hashlib.sha256(data).hexdigest(), dataSegment=data.hex(),
                actors=actors, allocations=allocations, callEntries=call_entries[current_step],
                rngCalls=random_calls[current_step], userCalls=emulator["user_calls"].copy(),
                statusCalls=emulator["status_calls"].copy())


steps = []
actions = [1] * 6 + [7, 5, 5] + [5] * 3 + [3] * 21 + [3] + [7] * 9 + [7]
positions = [[3, 14], [3, 13], [3, 12], [3, 11], [3, 10], [3, 10],
             [2, 10], [2, 11], [2, 12], [2, 13], [2, 14], [2, 15],
             [3, 15], [4, 15], [5, 15], [6, 15], [7, 15], [8, 15],
             [9, 15], [10, 15], [11, 15], [12, 15], [13, 15], [14, 15],
             [15, 15], [16, 15], [17, 15], [18, 15], [19, 15], [20, 15],
             [21, 15], [22, 15], [23, 15], [23, 15], [22, 15], [21, 15],
             [20, 15], [19, 15], [18, 15], [17, 15], [16, 15], [15, 15], [14, 15], [14, 15]]
for index, action in enumerate(actions):
    current_step = index
    call_entries.append([])
    random_calls.append([])
    emulator["user_calls"].clear()
    emulator["status_calls"].clear()
    emulator["invoke_transition_action"](action)
    data = bytes(cpu.mem_read(base, 0x10000))
    position = [data[0x4E23], data[0x4E22]]
    assert position == positions[index], (index, position)
    allocations = capture_allocations()
    list_handle = struct.unpack_from("<H", data, 0x4FD2)[0]
    list_record = next(item for item in allocations if item["handle"] == list_handle)
    list_bytes = bytes.fromhex(list_record["hex"])
    actors = []
    for actor_index in range(struct.unpack_from("<H", list_bytes)[0]):
        handle = struct.unpack_from("<H", list_bytes, 4 + actor_index * 2)[0]
        record = next(item for item in allocations if item["handle"] == handle)
        actors.append(dict(handle=handle, record=record["hex"]))
    steps.append(dict(action=action, nativeReturn=cpu.reg_read(UC_X86_REG_AX), position=position,
                      clock=data[0x3D0A:0x3D0E].hex(), random=data[0x4FCA:0x4FCE].hex(),
                      health=data[0x4E02:0x4E04].hex(),
                      mapSha256=hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
                      dataSegmentSha256=hashlib.sha256(data).hexdigest(), dataSegment=data.hex(),
                      actors=actors, allocations=allocations, callEntries=call_entries[index],
                      rngCalls=random_calls[index],
                      userCalls=emulator["user_calls"].copy(), statusCalls=emulator["status_calls"].copy()))

first, attack, retreat_one, retreat_two, chase, blocked, west, south, miss = steps[:9]
actor = bytes.fromhex(attack["actors"][0]["record"])
assert first["health"] == "0a00" and attack["health"] == "0300"
assert attack["clock"] == "80080000" and attack["random"] == "4d01dc64"
assert actor[1] == 19 and actor[10] == 0x0F and (actor[23], actor[22]) == (2, 14)
assert (actor[25], actor[24]) == (3, 13) and actor[14:18].hex() == "c3080000"
assert attack["statusCalls"] == [[1, "The Huge Ogre hits you!"]], attack["statusCalls"]
assert all(call["name"] == "PEEKMESSAGE" and call["result"] == 0
           for call in attack["userCalls"] if call["name"] == "PEEKMESSAGE")
assert [call["name"] for call in attack["userCalls"]].count("PEEKMESSAGE") == 2
assert {"defaultCreatureHandler", "adjacentActionLoop", "descriptorAction", "hitCheck", "ordinaryDamage"}.issubset(attack["callEntries"]), attack["callEntries"]
assert [step["clock"] for step in steps[2:6]] == ["99080000", "b2080000", "cb080000", "cb080000"]
assert [step["clock"] for step in steps[6:9]] == ["e4080000", "fd080000", "16090000"]
assert all(step["random"] == "4d01dc64" and step["health"] == "0300" for step in steps[2:8])
assert miss["random"] == "aaf38af1" and miss["health"] == "0300"
assert all(step["statusCalls"] == [] for step in steps[2:8])
assert miss["statusCalls"] == [[1, "The Huge Ogre missed you!"]]
assert not retreat_one["callEntries"] or set(retreat_one["callEntries"]) == {"defaultCreatureHandler"}
assert not retreat_two["callEntries"] or set(retreat_two["callEntries"]) == {"defaultCreatureHandler"}
chasing_actor = bytes.fromhex(chase["actors"][0]["record"])
assert (chasing_actor[23], chasing_actor[22]) == (3, 13)
assert chasing_actor[14:18].hex() == "0a090000" and (chasing_actor[25], chasing_actor[24]) == (3, 11)
assert {"positionTowardTarget", "validateMove", "relocateCreature"}.issubset(chase["callEntries"]), chase["callEntries"]
assert blocked["nativeReturn"] == 0 and blocked["position"] == [3, 10]
assert blocked["mapSha256"] == chase["mapSha256"] and blocked["actors"] == chase["actors"]
missed_actor = bytes.fromhex(miss["actors"][0]["record"])
miss_data = bytes.fromhex(miss["dataSegment"])
assert (missed_actor[23], missed_actor[22]) == (3, 13)
assert missed_actor[14:18].hex() == "51090000" and missed_actor[21] == 7
assert (missed_actor[25], missed_actor[24]) == (2, 12)
assert miss_data[0x4e2e:0x4e30].hex() == "f600"
assert random_calls[0] == []
assert random_calls[1] == [
    dict(input="f11fd4c8", bound=100, output="fed06db7", value=71),
    dict(input="fed06db7", bound=4, output="67418b47", value=1),
    dict(input="67418b47", bound=4, output="7c9a3c9e", value=2),
    dict(input="7c9a3c9e", bound=4, output="4d01dc64", value=1),
], random_calls[1]
assert random_calls[8] == [dict(input="4d01dc64", bound=100, output="aaf38af1", value=94)]
assert all(not calls for calls in random_calls[2:8])
assert {"adjacentActionLoop", "descriptorAction", "hitCheck"}.issubset(miss["callEntries"]), miss["callEntries"]
assert "ordinaryDamage" not in miss["callEntries"]

post_miss = steps[9:-1]
assert [step["clock"] for step in post_miss[:11]] == ["2f090000", "48090000", "61090000", "7a090000", "93090000",
                                                      "ac090000", "c5090000", "de090000", "f7090000", "100a0000", "290a0000"]
assert [step["clock"] for step in steps[20:33]] == ["420a0000", "5b0a0000", "740a0000", "8d0a0000", "a60a0000",
                                                    "bf0a0000", "d80a0000", "0a0b0000", "230b0000", "3c0b0000",
                                                    "550b0000", "6e0b0000", "870b0000"]
assert [step["clock"] for step in steps[34:43]] == ["a00b0000", "b90b0000", "d20b0000", "eb0b0000", "040c0000",
                                                    "1d0c0000", "360c0000", "4f0c0000", "680c0000"]
assert all(step["random"] == miss["random"] and not step["rngCalls"] and not step["statusCalls"]
           for step in post_miss)
assert post_miss[2]["health"] == "0400" and bytes.fromhex(post_miss[2]["dataSegment"])[0x4d5b:0x4d5f] == b"\x04\x00\x00\x00"
expected_pursuit = [
    (11, (2, 14, 5, "98090000", 2, 15)),
    (14, (3, 15, 3, "df090000", 5, 15)),
    (17, (4, 15, 2, "260a0000", 6, 15)),
    (19, (5, 15, 2, "6d0a0000", 6, 15)),
    (22, (6, 15, 2, "b40a0000", 6, 255)),
    (25, (7, 15, 2, "fb0a0000", 6, 255)),
    (27, (8, 15, 2, "420b0000", 6, 255)),
    (30, (9, 15, 2, "890b0000", 6, 255)),
    (34, (10, 15, 2, "d00b0000", 6, 255)),
    (36, (11, 15, 2, "170c0000", 6, 255)),
    (39, (12, 15, 2, "5e0c0000", 6, 255)),
    (42, (13, 15, 2, "a50c0000", 14, 15)),
]
for step_index, expected_actor in expected_pursuit:
    record = bytes.fromhex(steps[step_index]["actors"][0]["record"])
    actual_actor = (record[23], record[22], record[21], record[14:18].hex(), record[25], record[24])
    assert actual_actor == expected_actor, (step_index, actual_actor)
    expected_calls = {"validateMove", "relocateCreature"} | ({"positionTowardTarget"} if step_index <= 19 else set())
    assert expected_calls.issubset(steps[step_index]["callEntries"])
assert steps[16]["actors"][0] == steps[15]["actors"][0] and steps[16]["clock"] == "de090000"
assert steps[22]["callEntries"] == ["defaultCreatureHandler", "positionTowardTarget", "validateMove",
                                     "relocateCreature", "defaultCreatureHandler", "defaultCreatureHandler"]
assert all("positionTowardTarget" not in steps[index]["callEntries"] for index in (25, 27, 30))
wall = steps[33]
assert wall["nativeReturn"] == 0 and wall["position"] == [23, 15] and wall["clock"] == steps[32]["clock"]
assert wall["mapSha256"] == steps[32]["mapSha256"] and wall["actors"] == steps[32]["actors"]
assert wall["random"] == steps[32]["random"] and wall["callEntries"] == [] and wall["rngCalls"] == []
assert steps[35]["health"] == "0500" and bytes.fromhex(steps[35]["dataSegment"])[0x4d5b:0x4d5f] == b"\x05\x00\x00\x00"
adjacent_actor = bytes.fromhex(steps[41]["actors"][0]["record"])
assert (adjacent_actor[23], adjacent_actor[22], adjacent_actor[21], adjacent_actor[14:18].hex(),
        adjacent_actor[25], adjacent_actor[24]) == (12, 15, 2, "5e0c0000", 15, 15)
assert {"positionTowardTarget", "validateMove", "relocateCreature"}.issubset(steps[42]["callEntries"])

player_melee = steps[-1]
attacked_ogre = bytes.fromhex(player_melee["actors"][0]["record"])
melee_data = bytes.fromhex(player_melee["dataSegment"])
assert player_melee["nativeReturn"] == 0 and player_melee["position"] == [14, 15]
assert player_melee["clock"] == "9a0c0000" and player_melee["random"] == "08700216"
assert player_melee["health"] == "0500" and player_melee["mapSha256"] == steps[42]["mapSha256"]
assert attacked_ogre[10] == 0x87 and attacked_ogre[26] == 0xf6
assert [bytes.fromhex(actor["record"])[14:18].hex() for actor in player_melee["actors"][1:]] == ["9a0c0000", "9a0c0000"]
assert player_melee["rngCalls"] == [
    dict(input="aaf38af1", bound=100, output="23c14e6e", value=43),
    dict(input="23c14e6e", bound=2, output="08700216", value=0),
]
assert player_melee["statusCalls"] == [[0, "You missed the Huge Ogre!"]]
assert {"playerBumpAttack", "playerHitCheck"}.issubset(player_melee["callEntries"])
assert melee_data[0x4d5c] == 4

player_melee_continuation_steps = [capture_player_melee_continuation_step(3) for _ in range(10)]
expected_continuation = [
    ([15, 15], "b30c0000", 14, "ec0c0000", 15, 15),
    ([16, 15], "cc0c0000", 14, "ec0c0000", 16, 15),
    ([17, 15], "e50c0000", 14, "ec0c0000", 17, 15),
    ([18, 15], "fe0c0000", 15, "330d0000", 17, 15),
    ([19, 15], "170d0000", 15, "330d0000", 17, 15),
    ([20, 15], "300d0000", 15, "330d0000", 17, 15),
    ([21, 15], "490d0000", 16, "7a0d0000", 17, 15),
    ([22, 15], "620d0000", 16, "7a0d0000", 17, 15),
    ([23, 15], "7b0d0000", 17, "c10d0000", 17, 255),
    ([23, 15], "7b0d0000", 17, "c10d0000", 17, 255),
]
for step, (position, clock, ogre_x, ogre_clock, target_x, target_y), native_return in zip(
        player_melee_continuation_steps, expected_continuation, [0, *([1] * 8), 0], strict=True):
    ogre = bytes.fromhex(step["actors"][0]["record"])
    assert step["nativeReturn"] == native_return and step["position"] == position and step["clock"] == clock
    assert step["random"] == "08700216" and step["health"] == "0500"
    assert (ogre[23], ogre[22], ogre[21], ogre[14:18].hex(), ogre[25], ogre[24], ogre[26]) == (
        ogre_x, 15, 2, ogre_clock, target_x, target_y, 0)
    assert step["rngCalls"] == [] and step["statusCalls"] == []
assert {"defaultCreatureHandler", "positionTowardTarget", "validateMove", "relocateCreature"}.issubset(
    player_melee_continuation_steps[0]["callEntries"])
assert all(step["callEntries"] == ["defaultCreatureHandler"] * 3
           for step in (player_melee_continuation_steps[1], player_melee_continuation_steps[2],
                        player_melee_continuation_steps[4], player_melee_continuation_steps[5],
                        player_melee_continuation_steps[7]))
assert all(step["callEntries"] == ["defaultCreatureHandler", "positionTowardTarget", "validateMove",
                                    "relocateCreature", "defaultCreatureHandler", "defaultCreatureHandler"]
           for step in (player_melee_continuation_steps[3], player_melee_continuation_steps[6],
                        player_melee_continuation_steps[8]))
assert player_melee_continuation_steps[-1]["callEntries"] == []
wall_stop, before_wall = player_melee_continuation_steps[-1], player_melee_continuation_steps[-2]
assert wall_stop["nativeReturn"] == 0 and wall_stop["position"] == before_wall["position"]
assert wall_stop["clock"] == before_wall["clock"] and wall_stop["random"] == before_wall["random"]
assert wall_stop["health"] == before_wall["health"] and wall_stop["mapSha256"] == before_wall["mapSha256"]
assert wall_stop["actors"] == before_wall["actors"] and wall_stop["allocations"] == before_wall["allocations"]
assert wall_stop["rngCalls"] == wall_stop["userCalls"] == wall_stop["statusCalls"] == []

continuation_digest = hashlib.sha256(bytes.fromhex(player_melee["dataSegmentSha256"]))
for step in player_melee_continuation_steps:
    continuation_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    continuation_digest.update(bytes.fromhex(step["dataSegmentSha256"]))
    for key in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
        continuation_digest.update(json.dumps(step[key], separators=(",", ":")).encode())
    for item in step["actors"]:
        continuation_digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))
player_melee_continuation = dict(sourceDataSha256=player_melee["dataSegmentSha256"],
                                 steps=player_melee_continuation_steps,
                                 resultSha256=continuation_digest.hexdigest())

post_melee_westward_steps = [capture_player_melee_continuation_step(7) for _ in range(3)]
expected_westward = [
    ([22, 15], "940d0000", 17, "c10d0000", 17, 255),
    ([21, 15], "ad0d0000", 17, "c10d0000", 17, 255),
    ([20, 15], "c60d0000", 18, "080e0000", 20, 15),
]
for step, (position, clock, ogre_x, ogre_clock, target_x, target_y) in zip(
        post_melee_westward_steps, expected_westward, strict=True):
    ogre = bytes.fromhex(step["actors"][0]["record"])
    assert step["nativeReturn"] == 1 and step["position"] == position and step["clock"] == clock
    assert step["random"] == "08700216" and step["health"] == "0500"
    assert (ogre[23], ogre[22], ogre[21], ogre[14:18].hex(), ogre[25], ogre[24], ogre[26]) == (
        ogre_x, 15, 2, ogre_clock, target_x, target_y, 0)
    assert step["rngCalls"] == [] and step["statusCalls"] == []
assert all(step["callEntries"] == ["defaultCreatureHandler"] * 3 for step in post_melee_westward_steps[:2])
assert post_melee_westward_steps[2]["callEntries"] == ["defaultCreatureHandler", "positionTowardTarget",
                                                        "validateMove", "relocateCreature",
                                                        "defaultCreatureHandler", "defaultCreatureHandler"]
westward_digest = hashlib.sha256(bytes.fromhex(player_melee_continuation_steps[-1]["dataSegmentSha256"]))
for step in post_melee_westward_steps:
    westward_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    westward_digest.update(bytes.fromhex(step["dataSegmentSha256"]))
    for key in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
        westward_digest.update(json.dumps(step[key], separators=(",", ":")).encode())
    for item in step["actors"]:
        westward_digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))
post_melee_westward = dict(sourceDataSha256=player_melee_continuation_steps[-1]["dataSegmentSha256"],
                           steps=post_melee_westward_steps, resultSha256=westward_digest.hexdigest())

post_melee_westward_approach_step = capture_player_melee_continuation_step(7)
approach_ogre = bytes.fromhex(post_melee_westward_approach_step["actors"][0]["record"])
assert post_melee_westward_approach_step["nativeReturn"] == 0
assert post_melee_westward_approach_step["position"] == [19, 15]
assert post_melee_westward_approach_step["clock"] == "df0d0000"
assert post_melee_westward_approach_step["random"] == "08700216"
assert post_melee_westward_approach_step["health"] == "0500"
assert (approach_ogre[23], approach_ogre[22], approach_ogre[10], approach_ogre[14:18].hex(),
        approach_ogre[25], approach_ogre[24], approach_ogre[26]) == (18, 15, 0x87, "080e0000", 19, 15, 0)
assert post_melee_westward_approach_step["rngCalls"] == post_melee_westward_approach_step["statusCalls"] == []
assert post_melee_westward_approach_step["callEntries"] == ["defaultCreatureHandler"] * 3
approach_digest = hashlib.sha256(bytes.fromhex(post_melee_westward_steps[-1]["dataSegmentSha256"]))
approach_digest.update(struct.pack("<HB", post_melee_westward_approach_step["action"],
                                   post_melee_westward_approach_step["nativeReturn"]))
approach_digest.update(bytes.fromhex(post_melee_westward_approach_step["dataSegmentSha256"]))
for key in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
    approach_digest.update(json.dumps(post_melee_westward_approach_step[key], separators=(",", ":")).encode())
for item in post_melee_westward_approach_step["actors"]:
    approach_digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))
post_melee_westward_approach = dict(
    sourceDataSha256=post_melee_westward_steps[-1]["dataSegmentSha256"],
    steps=[post_melee_westward_approach_step], resultSha256=approach_digest.hexdigest())

combat_input = bytearray.fromhex(post_melee_westward_approach_step["dataSegment"])
struct.pack_into("<I", combat_input, 0x4fca, 1)
combat_source_hash = hashlib.sha256(combat_input).hexdigest()
cpu.mem_write(base, bytes(combat_input))
post_melee_westward_combat_step = capture_player_melee_continuation_step(7)
combat_ogre = bytes.fromhex(post_melee_westward_combat_step["actors"][0]["record"])
assert post_melee_westward_combat_step["nativeReturn"] == 0
assert post_melee_westward_combat_step["position"] == [19, 15]
assert post_melee_westward_combat_step["clock"] == "110e0000"
assert post_melee_westward_combat_step["random"] == "7a0523e7"
assert post_melee_westward_combat_step["health"] == "0600"
assert (combat_ogre[2], combat_ogre[10], combat_ogre[14:18].hex(), combat_ogre[22],
        combat_ogre[23], combat_ogre[25], combat_ogre[24], combat_ogre[26]) == (
            30, 0x87, "4f0e0000", 15, 18, 19, 15, 0)
assert [(draw["bound"], draw["value"]) for draw in post_melee_westward_combat_step["rngCalls"]] == [
    (100, 0), (2, 0), (2, 1), (10, 1), (100, 90)]
assert post_melee_westward_combat_step["statusCalls"] == [
    [0, "You hit the Huge Ogre in the arm!"], [1, "The Huge Ogre missed you!"]]
assert post_melee_westward_combat_step["callEntries"] == [
    "playerBumpAttack", "playerHitCheck", "defaultCreatureHandler", "adjacentActionLoop", "descriptorAction",
    "hitCheck", "defaultCreatureHandler", "defaultCreatureHandler"]
combat_digest = hashlib.sha256(bytes.fromhex(combat_source_hash))
combat_digest.update(struct.pack("<HB", post_melee_westward_combat_step["action"],
                                post_melee_westward_combat_step["nativeReturn"]))
combat_digest.update(bytes.fromhex(post_melee_westward_combat_step["dataSegmentSha256"]))
for key in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
    combat_digest.update(json.dumps(post_melee_westward_combat_step[key], separators=(",", ":")).encode())
for item in post_melee_westward_combat_step["actors"]:
    combat_digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))
post_melee_westward_combat = dict(
    sourceDataSha256=combat_source_hash, seed=1, steps=[post_melee_westward_combat_step],
    resultSha256=combat_digest.hexdigest())

post_melee_westward_repeat_step = capture_player_melee_continuation_step(7)
repeat_digest = hashlib.sha256(bytes.fromhex(post_melee_westward_combat_step["dataSegmentSha256"]))
repeat_digest.update(struct.pack("<HB", post_melee_westward_repeat_step["action"],
                                 post_melee_westward_repeat_step["nativeReturn"]))
repeat_digest.update(bytes.fromhex(post_melee_westward_repeat_step["dataSegmentSha256"]))
for key in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
    repeat_digest.update(json.dumps(post_melee_westward_repeat_step[key], separators=(",", ":")).encode())
for item in post_melee_westward_repeat_step["actors"]:
    repeat_digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))
post_melee_westward_repeat = dict(
    sourceDataSha256=post_melee_westward_combat_step["dataSegmentSha256"], steps=[post_melee_westward_repeat_step],
    resultSha256=repeat_digest.hexdigest())

post_melee_westward_due_step = capture_player_melee_continuation_step(7)
due_digest = hashlib.sha256(bytes.fromhex(post_melee_westward_repeat_step["dataSegmentSha256"]))
due_digest.update(struct.pack("<HB", post_melee_westward_due_step["action"],
                               post_melee_westward_due_step["nativeReturn"]))
due_digest.update(bytes.fromhex(post_melee_westward_due_step["dataSegmentSha256"]))
for key in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
    due_digest.update(json.dumps(post_melee_westward_due_step[key], separators=(",", ":")).encode())
for item in post_melee_westward_due_step["actors"]:
    due_digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))
post_melee_westward_due = dict(
    sourceDataSha256=post_melee_westward_repeat_step["dataSegmentSha256"], steps=[post_melee_westward_due_step],
    resultSha256=due_digest.hexdigest())

post_melee_westward_next_step = capture_player_melee_continuation_step(7)
next_data = bytes.fromhex(post_melee_westward_next_step["dataSegment"])
next_ogre = bytes.fromhex(post_melee_westward_next_step["actors"][0]["record"])
death_text = b"Killed by a Huge Ogre\0"
assert post_melee_westward_next_step["nativeReturn"] == 0
assert post_melee_westward_next_step["position"] == [19, 15]
assert post_melee_westward_next_step["clock"] == "a70e0000"
assert post_melee_westward_next_step["random"] == "23c14e6e"
assert post_melee_westward_next_step["health"] == "faff"
assert next_data[0x4FCE] == 4 and next_data[0x4E94:0x4E94 + len(death_text)] == death_text
assert not any(next_data[0x4E94 + len(death_text):0x4EE4])
assert (next_ogre[2], next_ogre[10], next_ogre[14:18].hex(), next_ogre[22], next_ogre[23]) == (
    28, 0x87, "dd0e0000", 15, 18)
assert [(call["bound"], call["value"]) for call in post_melee_westward_next_step["rngCalls"]] == [
    (100, 18), (2, 1), (2, 1), (10, 2), (100, 61), (4, 1), (4, 3), (4, 1)]
assert post_melee_westward_next_step["statusCalls"] == [
    [0, "You hit the Huge Ogre in the head!"], [1, "The Huge Ogre hits you!"]]
assert post_melee_westward_next_step["callEntries"] == [
    "playerBumpAttack", "playerHitCheck", "defaultCreatureHandler", "adjacentActionLoop",
    "descriptorAction", "hitCheck", "ordinaryDamage"]
next_digest = hashlib.sha256(bytes.fromhex(post_melee_westward_due_step["dataSegmentSha256"]))
next_digest.update(struct.pack("<HB", post_melee_westward_next_step["action"],
                               post_melee_westward_next_step["nativeReturn"]))
next_digest.update(bytes.fromhex(post_melee_westward_next_step["dataSegmentSha256"]))
for key in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
    next_digest.update(json.dumps(post_melee_westward_next_step[key], separators=(",", ":")).encode())
for item in post_melee_westward_next_step["actors"]:
    next_digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))
post_melee_westward_next = dict(
    sourceDataSha256=post_melee_westward_due_step["dataSegmentSha256"], steps=[post_melee_westward_next_step],
    resultSha256=next_digest.hexdigest())

# Restore the original route state and retained records before capturing its lethal counterattack.
cpu.mem_write(base, bytes.fromhex(post_melee_westward_approach_step["dataSegment"]))
for allocation in post_melee_westward_approach_step["allocations"]:
    pointer, length = heap[allocation["handle"]]
    raw = bytes.fromhex(allocation["hex"])
    assert len(raw) == length
    cpu.mem_write(base + pointer, raw)
lethal_input = bytes(cpu.mem_read(base, 0x10000))
assert struct.unpack_from("<I", lethal_input, 0x4fca)[0] == 0x16027008
post_melee_westward_lethal_step = capture_player_melee_continuation_step(7)
lethal_digest = hashlib.sha256(bytes.fromhex(post_melee_westward_approach_step["dataSegmentSha256"]))
lethal_digest.update(struct.pack("<HB", post_melee_westward_lethal_step["action"],
                                 post_melee_westward_lethal_step["nativeReturn"]))
lethal_digest.update(bytes.fromhex(post_melee_westward_lethal_step["dataSegmentSha256"]))
for key in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
    lethal_digest.update(json.dumps(post_melee_westward_lethal_step[key], separators=(",", ":")).encode())
for item in post_melee_westward_lethal_step["actors"]:
    lethal_digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))
post_melee_westward_lethal = dict(
    sourceDataSha256=post_melee_westward_approach_step["dataSegmentSha256"],
    steps=[post_melee_westward_lethal_step], resultSha256=lethal_digest.hexdigest())
lethal_data = bytes.fromhex(post_melee_westward_lethal_step["dataSegment"])
lethal_ogre = bytes.fromhex(post_melee_westward_lethal_step["actors"][0]["record"])
lethal_troll = bytes.fromhex(post_melee_westward_lethal_step["actors"][1]["record"])
lethal_bat = bytes.fromhex(post_melee_westward_lethal_step["actors"][2]["record"])
assert post_melee_westward_lethal_step["nativeReturn"] == 0
assert post_melee_westward_lethal_step["position"] == [19, 15]
assert post_melee_westward_lethal_step["clock"] == "110e0000"
assert post_melee_westward_lethal_step["health"] == "ffff"
assert post_melee_westward_lethal_step["random"] == "604b2533"
assert lethal_data[0x4D5B:0x4D5F] == bytes([5, 11, 0, 0])
assert lethal_data[0x4FCE] == 4 and lethal_data[0x4E94:0x4E94 + len(death_text)] == death_text
assert not any(lethal_data[0x4E94 + len(death_text):0x4EE4])
assert (lethal_ogre[2], lethal_ogre[10], lethal_ogre[14:18].hex()) == (30, 0x87, "4f0e0000")
assert lethal_troll[10] == 0x0e and lethal_troll[14:18].hex() == "df0d0000"
assert lethal_bat[10] == 0x0e and lethal_bat[14:18].hex() == "df0d0000"
assert [(call["bound"], call["value"]) for call in post_melee_westward_lethal_step["rngCalls"]] == [
    (100, 18), (2, 0), (2, 1), (10, 5), (100, 40), (4, 3), (4, 0), (4, 0)]
assert post_melee_westward_lethal_step["statusCalls"] == [
    [0, "You barely hit the Huge Ogre."], [1, "The Huge Ogre hits you!"]]
assert post_melee_westward_lethal_step["callEntries"] == [
    "playerBumpAttack", "playerHitCheck", "defaultCreatureHandler", "adjacentActionLoop",
    "descriptorAction", "hitCheck", "ordinaryDamage"]

# Resume at the same pre-attack snapshot with new RNG seeds. Each draw still runs
# through the native 1040:031a routine; this varies outcomes without forcing draws.
entries.update({
    "playerDamage": 0x1430, "damageApplication": 0x14c2,
    "damageImmunity": 0x3e3a, "damageMitigation": 0x3f04,
    "speciesMask": 0x50d6, "damageNarrative": 0x561c, "playerMissNarrative": 0x58de, "creatureName": 0x5578,
})
player_entries.update({0x1430: "playerDamage", 0x14c2: "damageApplication"})
formatter_calls = []
formatter_entry = emulator["segments"][9]["address"] + 0x4fd4

def trace_formatter(_cpu, address, _size, _user):
    if address == formatter_entry:
        sp = _cpu.reg_read(UC_X86_REG_SP)
        ss = _cpu.reg_read(UC_X86_REG_SS)
        stack = ((ss << 4) + sp + 4) & 0xfffff
        args = bytes(_cpu.mem_read(stack, 18))
        formatter_calls.append(dict(nameId=struct.unpack_from("<H", args, 8)[0],
                                    messageId=struct.unpack_from("<H", args, 10)[0]))

cpu.hook_add(UC_HOOK_CODE, trace_formatter)
pre_melee = steps[42]
player_melee_cases = []
for seed in (0, 1, 4, 5, 7, 9, 10, 12, 15, 18, 35, 41, 623):
    cpu.mem_write(base, bytes.fromhex(pre_melee["dataSegment"]))
    for allocation in pre_melee["allocations"]:
        pointer, length = heap[allocation["handle"]]
        assert length == allocation["length"]
        cpu.mem_write(base + pointer, bytes.fromhex(allocation["hex"]))
    seeded_data = bytearray.fromhex(pre_melee["dataSegment"])
    struct.pack_into("<I", seeded_data, 0x4fca, seed)
    cpu.mem_write(base, bytes(seeded_data))
    current_step = 43
    call_entries[current_step] = []
    random_calls[current_step] = []
    emulator["user_calls"].clear()
    emulator["status_calls"].clear()
    formatter_calls.clear()
    emulator["invoke_transition_action"](7)

    data = bytes(cpu.mem_read(base, 0x10000))
    allocations = capture_allocations()
    list_handle = struct.unpack_from("<H", data, 0x4fd2)[0]
    list_bytes = bytes.fromhex(next(item["hex"] for item in allocations if item["handle"] == list_handle))
    actors = []
    for actor_index in range(struct.unpack_from("<H", list_bytes)[0]):
        handle = struct.unpack_from("<H", list_bytes, 4 + actor_index * 2)[0]
        allocation = next(item for item in allocations if item["handle"] == handle)
        actors.append(dict(handle=handle, record=allocation["hex"]))
    assert len(formatter_calls) == 1 and emulator["status_calls"]
    player_melee_cases.append(dict(
        seed=seed, nativeReturn=cpu.reg_read(UC_X86_REG_AX), position=[data[0x4e23], data[0x4e22]],
        clock=data[0x3d0a:0x3d0e].hex(), random=data[0x4fca:0x4fce].hex(),
        health=data[0x4e02:0x4e04].hex(),
        mapSha256=hashlib.sha256(data[0x0cf2:0x0cf2 + 0x3000]).hexdigest(),
        dataSegmentSha256=hashlib.sha256(data).hexdigest(), dataSegment=data.hex(),
        actors=actors, allocations=allocations, callEntries=call_entries[current_step],
        rngCalls=random_calls[current_step], userCalls=emulator["user_calls"].copy(),
        statusCalls=emulator["status_calls"].copy(),
        nameId=formatter_calls[0]["nameId"], messageId=formatter_calls[0]["messageId"]))

assert [(case["seed"], case["actors"][0]["record"][4:12], case["messageId"]) for case in player_melee_cases] == [
    (0, "1e001f00", 30), (1, "1e001f00", 118), (4, "1e001f00", 123),
    (5, "1d001f00", 30), (7, "1d001f00", 167), (9, "1d001f00", 125),
    (10, "1e001f00", 206), (12, "1e001f00", 184), (15, "1d001f00", 117),
    (18, "1d001f00", 119), (35, "1d001f00", 120), (41, "1d001f00", 205),
    (623, "1d001f00", 123)]
attack_code = emulator["segments"][15]["original"]
assert struct.unpack_from("<H", attack_code, 0x00bf + 19 * 0x12)[0] == 5
ogre_traits = struct.unpack_from("<H", attack_code, 0x0cd + 19 * 0x12)[0]
eligible = []
for offset in range(0x5815, 0x5815 + 40 * 5, 5):
    message, = struct.unpack_from("<H", attack_code, offset)
    flags = attack_code[offset + 2]
    traits, = struct.unpack_from("<H", attack_code, offset + 3)
    if flags & 0x12 == 0x12 and traits & ogre_traits == traits:
        eligible.append(message)
assert eligible == [117, 118, 119, 120, 123, 125, 167, 184, 205, 206]
assert {case["messageId"] for case in player_melee_cases} == {0x1e, *eligible}
assert [case["statusCalls"][0][1] for case in player_melee_cases] == [
    "You hit the Huge Ogre!", "You hit the Huge Ogre in the arm!", "You deal the Huge Ogre a solid blow!",
    "You hit the Huge Ogre!", "The Huge Ogre flinches as you score a hit.", "You barely hit the Huge Ogre.",
    "You strike a ringing blow against the Huge Ogre, which stumbles under your assault.",
    "You merely bruise the Huge Ogre as it dodges to one side.", "You hit the Huge Ogre in the leg!",
    "You hit the Huge Ogre in the head!", "You hit the Huge Ogre in the chest!",
    "You smite the Huge Ogre, driving it back a step.", "You deal the Huge Ogre a solid blow!"]
player_melee_cases_digest = hashlib.sha256(bytes.fromhex(pre_melee["dataSegmentSha256"]))
for case in player_melee_cases:
    player_melee_cases_digest.update(struct.pack("<I", case["seed"]))
    player_melee_cases_digest.update(bytes.fromhex(case["dataSegmentSha256"]))
    player_melee_cases_digest.update(json.dumps(case["callEntries"], separators=(",", ":")).encode())
    player_melee_cases_digest.update(json.dumps(case["rngCalls"], separators=(",", ":")).encode())
    player_melee_cases_digest.update(json.dumps(case["userCalls"], separators=(",", ":")).encode())
    player_melee_cases_digest.update(json.dumps(case["statusCalls"], separators=(",", ":")).encode())
    player_melee_cases_digest.update(struct.pack("<HH", case["nameId"], case["messageId"]))
    for allocation in case["allocations"]:
        player_melee_cases_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]))
        player_melee_cases_digest.update(bytes.fromhex(allocation["hex"]))

player_melee_miss_cases = []
miss_seeds = (15546, 15570, 15567, 15587, 15558, 15578, 15552, 15549, 15569,
              15566, 15560, 15557, 15577, 15548, 15568, 15588, 15585, 15559, 15576, 15550)
for seed in miss_seeds:
    cpu.mem_write(base, bytes.fromhex(pre_melee["dataSegment"]))
    for allocation in pre_melee["allocations"]:
        pointer, length = heap[allocation["handle"]]
        assert length == allocation["length"]
        cpu.mem_write(base + pointer, bytes.fromhex(allocation["hex"]))
    seeded_data = bytearray.fromhex(pre_melee["dataSegment"])
    struct.pack_into("<I", seeded_data, 0x4fca, seed)
    cpu.mem_write(base, bytes(seeded_data))
    current_step = 43
    call_entries[current_step] = []
    random_calls[current_step] = []
    emulator["user_calls"].clear()
    emulator["status_calls"].clear()
    formatter_calls.clear()
    emulator["invoke_transition_action"](7)

    data = bytes(cpu.mem_read(base, 0x10000))
    allocations = capture_allocations()
    list_handle = struct.unpack_from("<H", data, 0x4fd2)[0]
    list_bytes = bytes.fromhex(next(item["hex"] for item in allocations if item["handle"] == list_handle))
    actors = []
    for actor_index in range(struct.unpack_from("<H", list_bytes)[0]):
        handle = struct.unpack_from("<H", list_bytes, 4 + actor_index * 2)[0]
        allocation = next(item for item in allocations if item["handle"] == handle)
        actors.append(dict(handle=handle, record=allocation["hex"]))
    assert len(formatter_calls) == 1 and emulator["status_calls"]
    player_melee_miss_cases.append(dict(
        seed=seed, nativeReturn=cpu.reg_read(UC_X86_REG_AX), position=[data[0x4e23], data[0x4e22]],
        clock=data[0x3d0a:0x3d0e].hex(), random=data[0x4fca:0x4fce].hex(),
        health=data[0x4e02:0x4e04].hex(),
        mapSha256=hashlib.sha256(data[0x0cf2:0x0cf2 + 0x3000]).hexdigest(),
        dataSegmentSha256=hashlib.sha256(data).hexdigest(), dataSegment=data.hex(),
        actors=actors, allocations=allocations, callEntries=call_entries[current_step],
        rngCalls=random_calls[current_step], userCalls=emulator["user_calls"].copy(),
        statusCalls=emulator["status_calls"].copy(),
        nameId=formatter_calls[0]["nameId"], messageId=formatter_calls[0]["messageId"]))

miss_flags = 2
eligible_misses = []
for offset in range(0x5766, 0x5766 + 35 * 5, 5):
    message, = struct.unpack_from("<H", attack_code, offset)
    flags = attack_code[offset + 2]
    traits, = struct.unpack_from("<H", attack_code, offset + 3)
    if flags & miss_flags == miss_flags and traits & ogre_traits == traits:
        eligible_misses.append(message)
assert eligible_misses == [127, 128, 132, 133, 134, 135, 136, 137, 138, 139, 140, 160, 161, 162, 163, 165, 174, 175, 192]
assert [case["messageId"] for case in player_melee_miss_cases] == [0x1f, *eligible_misses], [
    (case["seed"], case["messageId"], case["rngCalls"], case["statusCalls"]) for case in player_melee_miss_cases]
assert all(case["rngCalls"][0]["bound"] == 100 and case["rngCalls"][0]["value"] >= 25 for case in player_melee_miss_cases)
player_melee_miss_cases_digest = hashlib.sha256(bytes.fromhex(pre_melee["dataSegmentSha256"]))
for case in player_melee_miss_cases:
    player_melee_miss_cases_digest.update(struct.pack("<I", case["seed"]))
    player_melee_miss_cases_digest.update(bytes.fromhex(case["dataSegmentSha256"]))
    player_melee_miss_cases_digest.update(json.dumps(case["callEntries"], separators=(",", ":")).encode())
    player_melee_miss_cases_digest.update(json.dumps(case["rngCalls"], separators=(",", ":")).encode())
    player_melee_miss_cases_digest.update(json.dumps(case["userCalls"], separators=(",", ":")).encode())
    player_melee_miss_cases_digest.update(json.dumps(case["statusCalls"], separators=(",", ":")).encode())
    player_melee_miss_cases_digest.update(struct.pack("<HH", case["nameId"], case["messageId"]))
    for allocation in case["allocations"]:
        player_melee_miss_cases_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]))
        player_melee_miss_cases_digest.update(bytes.fromhex(allocation["hex"]))

instruction_slices = {
    "timeAdvance": (8, 0x0bb6, 922),
    "defaultCreatureHandler": (15, 0x1142, 665), "positionTowardTarget": (15, 0x3794, 493),
    "validateMove": (15, 0x3cda, 303), "relocateCreature": (15, 0x3abe, 538),
    "adjacentActionLoop": (15, 0x4198, 101),
    "descriptorAction": (15, 0x4204, 368), "hitCheck": (15, 0x4374, 152),
    "ordinaryDamage": (15, 0x440c, 1220),
    "deathDamageApplication": (15, 0x484a, 84), "deathModeTransition": (0, 0x1e7a, 1167),
    "playerBumpAttack": (5, 0x127e, 0x118), "playerHitCheck": (5, 0x1396, 0x9a),
    "playerDamage": (5, 0x1430, 145), "damageApplication": (5, 0x14c2, 322),
    "damageImmunity": (15, 0x3e3a, 127), "damageMitigation": (15, 0x3f04, 208),
    "speciesMask": (15, 0x50d6, 60), "damageNarrative": (15, 0x561c, 326),
    "creatureName": (15, 0x5578, 65), "combatTextFormat": (9, 0x4fd4, 68),
    "entityAlert": (15, 0x0ed4, 0x26e), "playerMissNarrative": (15, 0x58de, 0x11c),
    "random": (8, 0x031a, 0x44),
}
slices = {name: dict(segmentIndex=segment, offset=offset, length=length,
                     sha256=hashlib.sha256(emulator["segments"][segment]["original"][offset:offset + length]).hexdigest())
          for name, (segment, offset, length) in instruction_slices.items()}
digest = hashlib.sha256(bytes.fromhex(WAKE_HASH))
for step in steps:
    digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    digest.update(bytes.fromhex(step["dataSegmentSha256"]))
    digest.update(json.dumps(step["callEntries"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["rngCalls"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["statusCalls"], separators=(",", ":")).encode())
    for item in step["actors"]:
        digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))

result = dict(sourceSha256=SOURCE_HASH, wakeResultSha256=WAKE_HASH, actions=[step["action"] for step in steps],
              steps=steps, playerMeleeCases=player_melee_cases, playerMeleeMissCases=player_melee_miss_cases,
              playerMeleeContinuation=player_melee_continuation, postMeleeWestward=post_melee_westward,
              postMeleeWestwardApproach=post_melee_westward_approach,
              postMeleeWestwardCombat=post_melee_westward_combat,
              instructionSlices=slices,
              playerMeleeCasesSha256=player_melee_cases_digest.hexdigest(),
              playerMeleeMissCasesSha256=player_melee_miss_cases_digest.hexdigest(), resultSha256=digest.hexdigest(),
              postMeleeWestwardRepeat=post_melee_westward_repeat,
              postMeleeWestwardDue=post_melee_westward_due,
              postMeleeWestwardNext=post_melee_westward_next,
              postMeleeWestwardLethal=post_melee_westward_lethal,
              emulator="Unicorn continues the original C2 level-two scheduler and Huge Ogre action from the prior native wake fixture. Player-melee cases seed the pre-attack RNG state and advance through native RNG calls; no draw is forced.",
              limitations=["Captures the first due Huge Ogre hit, cooldown and chase, a blocked wall step, a second due miss, twelve later pursuit moves, thirteen seeded nonlethal player-initiated hits covering all eleven eligible hit-message IDs, seventeen player-initiated misses covering all seventeen eligible miss-message IDs, the post-melee route through x19, the original-route lethal counterattack, one seed1 counter-miss, two repeated west bumps, the due hit and its exact lethal follow-up. Other lethal seeds, resisted damage, alternate routes and later Ogre turns remain unrecovered."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, indent=2)
    output.write("\n")
print(json.dumps(dict(steps=len(steps), afterFirst=first["position"], afterAttack=attack["position"],
                      afterCooldown=retreat_two["position"], afterChase=chase["position"], blocked=blocked["nativeReturn"],
                      afterMiss=miss["position"], eastWallStop=wall["nativeReturn"],
                      playerAdjacent=steps[-1]["position"],
                      creature=[bytes.fromhex(steps[-1]["actors"][0]["record"])[23],
                                bytes.fromhex(steps[-1]["actors"][0]["record"])[22]],
                      afterPlayerMelee=player_melee_continuation_steps[-1]["position"],
                      afterWestward=post_melee_westward_steps[-1]["position"],
                      afterWestwardApproach=post_melee_westward_approach_step["position"],
                      afterWestwardCombat=post_melee_westward_combat_step["position"],
                      afterWestwardRepeat=post_melee_westward_repeat_step["position"],
                      repeatedMeleeRandom=post_melee_westward_repeat_step["random"],
                      repeatedMeleeMessages=post_melee_westward_repeat_step["statusCalls"],
                      afterWestwardDue=post_melee_westward_due_step["position"],
                      dueMeleeHealth=post_melee_westward_due_step["health"],
                      dueMeleeRandom=post_melee_westward_due_step["random"],
                      dueMeleeMessages=post_melee_westward_due_step["statusCalls"],
                      afterWestwardLethal=post_melee_westward_lethal_step["position"],
                      lethalHealth=post_melee_westward_lethal_step["health"],
                      lethalRandom=post_melee_westward_lethal_step["random"],
                      lethalMessages=post_melee_westward_lethal_step["statusCalls"],
                      afterWestwardNext=post_melee_westward_next_step["position"],
                      nextMeleeHealth=post_melee_westward_next_step["health"],
                      nextMeleeRandom=post_melee_westward_next_step["random"],
                      nextMeleeMessages=post_melee_westward_next_step["statusCalls"],
                      health=steps[-1]["health"],
                      random=miss["random"], statusCalls=miss["statusCalls"],
                      callEntries=miss["callEntries"], resultSha256=result["resultSha256"], output=str(OUTPUT)), indent=2))
