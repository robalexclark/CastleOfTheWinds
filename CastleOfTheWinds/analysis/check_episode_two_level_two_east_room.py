"""Capture the native level-two east-room route, west return and species-19 wake."""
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
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level2-east-room-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
ENTRY_HASH = "7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11"

with contextlib.redirect_stdout(io.StringIO()):
    n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
cpu, heap = n["cpu"], n["heap"]
assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
assert n["level_two_result"]["resultSha256"] == ENTRY_HASH
base = n["DATA_BASE"]
cpu.mem_write(base, n["level_two_data"])
heap.clear()
heap.update(n["level_two_heap"])
for allocation in n["level_two_allocations"]:
    pointer, length = heap[allocation["handle"]]
    cpu.mem_write(base + pointer, bytes.fromhex(allocation["hex"]))
n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
n["story_page_mode"] = False

def capture_allocations():
    return [dict(handle=handle, length=length,
                 hex=bytes(cpu.mem_read(base + pointer, length)).hex())
            for handle, (pointer, length) in sorted(heap.items())]

def capture_actors(allocations):
    data = bytes(cpu.mem_read(base, 0x10000))
    list_handle = struct.unpack_from("<H", data, 0x4FD2)[0]
    list_data = next(item for item in allocations if item["handle"] == list_handle)
    records = []
    raw = bytes.fromhex(list_data["hex"])
    for index in range(struct.unpack_from("<H", raw)[0]):
        handle = struct.unpack_from("<H", raw, 4 + index * 2)[0]
        allocation = next(item for item in allocations if item["handle"] == handle)
        records.append(dict(handle=handle, record=allocation["hex"]))
    return records

entries = {
    "creatureDispatcher": 0x0ED4, "defaultCreatureHandler": 0x1142,
    "followPlayer": 0x3724, "positionTowardTarget": 0x3794,
    "validateMove": 0x3CDA, "relocateCreature": 0x3ABE,
    "creatureAttackLoop": 0x4198, "creatureAttack": 0x4204, "creatureHitCheck": 0x4374,
    "creatureDamage": 0x440C, "applyPlayerDamage": 0x484A,
    "damageImmunity": 0x48D0, "damageRoute": 0x4924,
}
code_base = n["segments"][15]["address"]
calls, random_calls = [], []
current_step = -1

def trace_code(_cpu, address, _size, _user):
    offset = address - code_base
    for name, entry in entries.items():
        if offset == entry:
            calls[current_step].append(name)

random_entry = n["segments"][8]["address"] + 0x31A
random_return = n["segments"][8]["address"] + 0x35E

def trace_random(_cpu, address, _size, _user):
    if address == random_entry:
        sp = _cpu.reg_read(UC_X86_REG_SP)
        ss = _cpu.reg_read(UC_X86_REG_SS)
        stack = ((ss << 4) + sp + 4) & 0xFFFFF
        random_calls[current_step].append(dict(
            input=bytes(_cpu.mem_read(base + 0x4FCA, 4)).hex(),
            bound=struct.unpack("<H", _cpu.mem_read(stack, 2))[0], output=None, value=None))
    elif address == random_return:
        call = random_calls[current_step][-1]
        call["output"] = bytes(_cpu.mem_read(base + 0x4FCA, 4)).hex()
        call["value"] = _cpu.reg_read(UC_X86_REG_AX) & 0xFFFF

cpu.hook_add(UC_HOOK_CODE, trace_code)
cpu.hook_add(UC_HOOK_CODE, trace_random)
actions = [1] * 9 + [3] * 11 + [1, 1, 1, 1, 1, 1, 7, 7, 7, 7, 5, 5, 5, 3, 3, 3, 1, 1, 1, 1, 7, 7, 7, 5, 5, 5, 3, 3, 3, 3, 3, 5, 5, 5, 5]
actions += [7] * 20
expected_positions = ([(12, 23 - i) for i in range(9)] +
                      [(12 + i, 15) for i in range(1, 12)] +
                      [(23, 14), (23, 13), (23, 12), (23, 11), (23, 10), (23, 9),
                       (22, 9), (21, 9), (20, 9), (19, 9), (19, 10), (19, 11), (19, 12),
                       (20, 12), (21, 12), (22, 12), (22, 11), (22, 10), (22, 9), (22, 9), (21, 9), (20, 9), (19, 9), (19, 10), (19, 11), (19, 12), (20, 12), (21, 12), (22, 12), (23, 12), (23, 12)])
expected_positions += [(23, 13), (23, 14), (23, 15), (23, 15)]
expected_positions += [(x, 15) for x in range(22, 2, -1)]
steps = []
for current_step, (action, expected_position) in enumerate(zip(actions, expected_positions)):
    calls.append([])
    random_calls.append([])
    n["user_calls"].clear()
    n["status_calls"].clear()
    n["invoke_transition_action"](action)
    data = bytes(cpu.mem_read(base, 0x10000))
    position = [data[0x4E23], data[0x4E22]]
    assert tuple(position) == expected_position, (current_step, position, expected_position)
    allocations = capture_allocations()
    steps.append(dict(action=action, nativeReturn=cpu.reg_read(UC_X86_REG_AX), position=position,
                      clock=data[0x3D0A:0x3D0E].hex(), random=data[0x4FCA:0x4FCE].hex(),
                      mapSha256=hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
                      dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest(),
                      actors=capture_actors(allocations), allocations=allocations,
                      callEntries=calls[-1].copy(), rngCalls=random_calls[-1].copy(),
                      userCalls=n["user_calls"].copy(), statusCalls=n["status_calls"].copy(), sceneSupported=True))

edge, wake = steps[20:22]
after_wake = steps[22]
due = steps[23]
cooldown = steps[24]
next_step = steps[25]
west_wait = steps[26]
west_pursuit = steps[27]
west_wait_next, west_pursuit_next = steps[28:30]
south_wait, south_pursuit, south_cooldown = steps[30:33]
east_pursuit, east_wait, east_pursuit_next = steps[33:36]
north_wait, north_pursuit, north_due_pursuit, north_wall, west_after_wall, west_after_followup, west_after_second_followup = steps[36:43]
south_after_second_followup = steps[43]
south_after_third_followup = steps[44]
south_after_fourth_followup, east_after_first_followup, east_after_second_followup, east_after_third_followup = steps[45:49]
east_edge_move, east_wall = steps[49:51]
south_exit, south_exit_wait, south_exit_pursuit, south_wall = steps[51:55]
west_return = steps[55:]
assert len(west_return) == 20
assert [tuple(step["position"]) for step in west_return] == [(x, 15) for x in range(22, 2, -1)]
assert all(not step["statusCalls"] for step in west_return)
assert west_return[18]["rngCalls"] == [dict(input="543c6980", bound=2, output="4593a968", value=0)]
assert west_return[19]["rngCalls"] == [dict(input="4593a968", bound=2, output="426f8aff", value=1)]
west_wake_actor = bytes.fromhex(west_return[-1]["actors"][0]["record"])
assert west_wake_actor[1] == 19 and west_wake_actor[10] == 0x0F
assert (west_wake_actor[23], west_wake_actor[22], west_wake_actor[25], west_wake_actor[24]) == (2, 14, 3, 15)
assert struct.unpack_from("<I", west_wake_actor, 14)[0] == 0x0DDB
actor = bytes.fromhex(wake["actors"][2]["record"])
assert edge["position"] == [23, 14] and edge["random"] == "b02fda2e"
assert wake["position"] == [23, 13] and wake["nativeReturn"] == 0
assert actor[1] == 95 and actor[10] == 0x0F and (actor[23], actor[22]) == (22, 12)
assert (actor[25], actor[24]) == (23, 13) and wake["random"] == "f11fd4c8"
assert [call["value"] for step in (edge, wake) for call in step["rngCalls"]] == [0, 1]
due_actor = bytes.fromhex(due["actors"][2]["record"])
assert due["position"] == [23, 11] and due["random"] == "543c6980"
assert struct.unpack_from("<h", bytes.fromhex(due["dataSegment"]), 0x4E02)[0] == 4
assert bytes.fromhex(due["dataSegment"])[0x4E2E:0x4E30] == b"\xf6\0"
assert due_actor[1] == 95 and due_actor[10] == 0x0F and (due_actor[23], due_actor[22]) == (22, 12)
assert (due_actor[25], due_actor[24]) == (23, 11) and struct.unpack_from("<I", due_actor, 14)[0] == 0x8fd
assert due["statusCalls"] == [[1, "The Carrion Creeper attacks you 6 times and hits you 5 times!"]]
assert [call["bound"] for call in due["rngCalls"]] == [100, 2, 100, 2, 100, 100, 2, 100, 2, 100, 2]
assert [call["value"] for call in due["rngCalls"]] == [71, 0, 61, 0, 94, 43, 0, 18, 0, 90, 1]
assert due["callEntries"].count("creatureAttackLoop") == 1
assert due["callEntries"].count("creatureAttack") == 1
assert due["callEntries"].count("creatureHitCheck") == 6
assert due["callEntries"].count("creatureDamage") == 5
assert due["callEntries"].count("applyPlayerDamage") == 5
assert due["callEntries"].count("damageImmunity") == 5
assert due["callEntries"].count("damageRoute") == 6
cooldown_actor = bytes.fromhex(cooldown["actors"][2]["record"])
assert cooldown["position"] == [23, 10] and cooldown["clock"] == "fd080000"
assert cooldown["random"] == due["random"] and not cooldown["rngCalls"] and not cooldown["statusCalls"]
assert cooldown_actor[1] == 95 and cooldown_actor[10] == 0x0F and cooldown_actor[21] == 1
assert (cooldown_actor[25], cooldown_actor[24]) == (23, 10)
assert struct.unpack_from("<I", cooldown_actor, 14)[0] == 0x8fd
next_actor = bytes.fromhex(next_step["actors"][2]["record"])
assert next_step["position"] == [23, 9] and next_step["nativeReturn"] == 1
assert next_step["clock"] == "16090000" and next_step["random"] == "543c6980"
assert next_step["rngCalls"] == [] and next_step["statusCalls"] == []
assert next_step["callEntries"][-4:] == ["followPlayer", "positionTowardTarget", "validateMove", "relocateCreature"]
assert next_step["callEntries"].count("creatureDispatcher") == 3
assert next_actor[1] == 95 and next_actor[10] == 0x0F and next_actor[21] == 1
assert (next_actor[23], next_actor[22], next_actor[25], next_actor[24]) == (23, 11, 23, 9)
assert struct.unpack_from("<I", next_actor, 14)[0] == 0x92f
west_actor = bytes.fromhex(west_wait["actors"][2]["record"])
assert west_wait["position"] == [22, 9] and west_wait["nativeReturn"] == 1
assert west_wait["clock"] == "2f090000" and west_wait["random"] == next_step["random"]
assert west_wait["rngCalls"] == [] and west_wait["statusCalls"] == []
assert west_wait["callEntries"] == ["creatureDispatcher", "defaultCreatureHandler"] * 3
assert (west_actor[23], west_actor[22], west_actor[25], west_actor[24]) == (23, 11, 22, 9)
assert west_actor[10] == 0x0F and struct.unpack_from("<I", west_actor, 14)[0] == 0x92f
west_pursuit_actor = bytes.fromhex(west_pursuit["actors"][2]["record"])
assert west_pursuit["position"] == [21, 9] and west_pursuit["nativeReturn"] == 0
assert west_pursuit["clock"] == "48090000" and west_pursuit["random"] == west_wait["random"]
assert west_pursuit["rngCalls"] == [] and west_pursuit["statusCalls"] == []
assert west_pursuit["callEntries"][-4:] == ["followPlayer", "positionTowardTarget", "validateMove", "relocateCreature"]
assert (west_pursuit_actor[23], west_pursuit_actor[22], west_pursuit_actor[25], west_pursuit_actor[24]) == (22, 10, 21, 9)
assert west_pursuit_actor[10] == 0x0F and struct.unpack_from("<I", west_pursuit_actor, 14)[0] == 0x961
west_wait_next_actor = bytes.fromhex(west_wait_next["actors"][2]["record"])
assert west_wait_next["position"] == [20, 9] and west_wait_next["nativeReturn"] == 1
assert west_wait_next["clock"] == "61090000" and west_wait_next["random"] == west_pursuit["random"]
assert west_wait_next["rngCalls"] == [] and west_wait_next["statusCalls"] == []
assert west_wait_next_actor[:25] == west_pursuit_actor[:25] and west_wait_next_actor[26:] == west_pursuit_actor[26:]
assert west_wait_next_actor[25] == 20 and west_wait_next_actor[10] == 0x0F
assert struct.unpack_from("<I", west_wait_next_actor, 14)[0] == 0x961
assert west_wait_next["callEntries"] == ["creatureDispatcher", "defaultCreatureHandler"] * 3
wait_data = bytes.fromhex(west_wait_next["dataSegment"])
assert wait_data[0x0CF2 + (9 * 64 + 19) * 3:0x0CF2 + (9 * 64 + 19) * 3 + 3] == b"\x0a\x22\x00"
west_pursuit_next_actor = bytes.fromhex(west_pursuit_next["actors"][2]["record"])
assert west_pursuit_next["position"] == [19, 9] and west_pursuit_next["nativeReturn"] == 1
assert west_pursuit_next["clock"] == "7a090000" and west_pursuit_next["random"] == west_pursuit["random"]
assert west_pursuit_next["rngCalls"] == [] and west_pursuit_next["statusCalls"] == []
assert west_pursuit_next["callEntries"][-4:] == ["followPlayer", "positionTowardTarget", "validateMove", "relocateCreature"]
assert (west_pursuit_next_actor[23], west_pursuit_next_actor[22],
        west_pursuit_next_actor[25], west_pursuit_next_actor[24]) == (21, 9, 19, 9)
assert west_pursuit_next_actor[10] == 0x0F and struct.unpack_from("<I", west_pursuit_next_actor, 14)[0] == 0x993
assert west_pursuit_next["callEntries"][-4:] == ["followPlayer", "positionTowardTarget", "validateMove", "relocateCreature"]
next_data = bytes.fromhex(west_pursuit_next["dataSegment"])
assert next_data[0x0CF2 + (10 * 64 + 22) * 3:0x0CF2 + (10 * 64 + 22) * 3 + 3] == b"\x2e\x22\x00"
assert next_data[0x0CF2 + (9 * 64 + 21) * 3:0x0CF2 + (9 * 64 + 21) * 3 + 3] == b"\x0a\x22\x2c"
south_wait_actor = bytes.fromhex(south_wait["actors"][2]["record"])
assert south_wait["position"] == [19, 10] and south_wait["nativeReturn"] == 1
assert south_wait["clock"] == "93090000" and south_wait["random"] == west_pursuit_next["random"]
assert south_wait["rngCalls"] == [] and south_wait["statusCalls"] == []
assert south_wait["callEntries"] == ["creatureDispatcher", "defaultCreatureHandler"] * 3
assert (south_wait_actor[23], south_wait_actor[22], south_wait_actor[25], south_wait_actor[24]) == (21, 9, 19, 10)
assert south_wait_actor[21] == 7 and south_wait_actor[10] == 0x0F
assert struct.unpack_from("<I", south_wait_actor, 14)[0] == 0x993
south_pursuit_actor = bytes.fromhex(south_pursuit["actors"][2]["record"])
assert south_pursuit["position"] == [19, 11] and south_pursuit["nativeReturn"] == 0
assert south_pursuit["clock"] == "ac090000" and south_pursuit["random"] == south_wait["random"]
assert south_pursuit["rngCalls"] == [] and south_pursuit["statusCalls"] == []
assert south_pursuit["callEntries"][-4:] == ["followPlayer", "positionTowardTarget", "validateMove", "relocateCreature"]
assert (south_pursuit_actor[23], south_pursuit_actor[22], south_pursuit_actor[25], south_pursuit_actor[24]) == (20, 10, 19, 11)
assert south_pursuit_actor[21] == 5 and south_pursuit_actor[10] == 0x0F
assert struct.unpack_from("<I", south_pursuit_actor, 14)[0] == 0x9C5
south_pursuit_data = bytes.fromhex(south_pursuit["dataSegment"])
assert south_pursuit_data[0x0CF2 + (9 * 64 + 21) * 3:0x0CF2 + (9 * 64 + 21) * 3 + 3] == b"\x0a\x22\x00"
assert south_pursuit_data[0x0CF2 + (10 * 64 + 20) * 3:0x0CF2 + (10 * 64 + 20) * 3 + 3] == b"\x2e\x22\x2c"
south_cooldown_actor = bytes.fromhex(south_cooldown["actors"][2]["record"])
assert south_cooldown["position"] == [19, 12] and south_cooldown["nativeReturn"] == 1
assert south_cooldown["clock"] == "c5090000" and south_cooldown["random"] == south_pursuit["random"]
assert south_cooldown["rngCalls"] == [] and south_cooldown["statusCalls"] == []
assert south_cooldown["callEntries"] == ["creatureDispatcher", "defaultCreatureHandler"] * 3
assert (south_cooldown_actor[23], south_cooldown_actor[22], south_cooldown_actor[25], south_cooldown_actor[24]) == (20, 10, 19, 12)
assert south_cooldown_actor[21] == 5 and south_cooldown_actor[10] == 0x0F
assert struct.unpack_from("<I", south_cooldown_actor, 14)[0] == 0x9C5
east_pursuit_actor = bytes.fromhex(east_pursuit["actors"][2]["record"])
assert east_pursuit["position"] == [20, 12] and east_pursuit["nativeReturn"] == 0
assert east_pursuit["clock"] == "de090000" and east_pursuit["random"] == south_cooldown["random"]
assert east_pursuit["rngCalls"] == [] and east_pursuit["statusCalls"] == []
assert east_pursuit["callEntries"][-4:] == ["followPlayer", "positionTowardTarget", "validateMove", "relocateCreature"]
assert (east_pursuit_actor[23], east_pursuit_actor[22], east_pursuit_actor[25], east_pursuit_actor[24]) == (20, 11, 20, 12)
assert east_pursuit_actor[21] == 4 and east_pursuit_actor[10] == 0x0F
assert struct.unpack_from("<I", east_pursuit_actor, 14)[0] == 0x9F7
east_pursuit_data = bytes.fromhex(east_pursuit["dataSegment"])
assert east_pursuit_data[0x0CF2 + (10 * 64 + 20) * 3:0x0CF2 + (10 * 64 + 20) * 3 + 3] == b"\x2e\x22\x00"
assert east_pursuit_data[0x0CF2 + (11 * 64 + 20) * 3:0x0CF2 + (11 * 64 + 20) * 3 + 3] == b"\x2e\x22\x2c"
east_wait_actor = bytes.fromhex(east_wait["actors"][2]["record"])
assert east_wait["position"] == [21, 12] and east_wait["nativeReturn"] == 0
assert east_wait["clock"] == "f7090000" and east_wait["random"] == east_pursuit["random"]
assert east_wait["rngCalls"] == [] and east_wait["statusCalls"] == []
assert east_wait["callEntries"] == ["creatureDispatcher", "defaultCreatureHandler"] * 3
assert (east_wait_actor[23], east_wait_actor[22], east_wait_actor[25], east_wait_actor[24]) == (20, 11, 21, 12)
assert east_wait_actor[21] == 4 and east_wait_actor[10] == 0x0F
assert struct.unpack_from("<I", east_wait_actor, 14)[0] == 0x9F7
east_pursuit_next_actor = bytes.fromhex(east_pursuit_next["actors"][2]["record"])
assert east_pursuit_next["position"] == [22, 12] and east_pursuit_next["nativeReturn"] == 0
assert east_pursuit_next["clock"] == "100a0000" and east_pursuit_next["random"] == east_wait["random"]
assert east_pursuit_next["rngCalls"] == [] and east_pursuit_next["statusCalls"] == []
assert east_pursuit_next["callEntries"][-4:] == ["followPlayer", "positionTowardTarget", "validateMove", "relocateCreature"]
assert (east_pursuit_next_actor[23], east_pursuit_next_actor[22], east_pursuit_next_actor[25], east_pursuit_next_actor[24]) == (21, 12, 22, 12)
assert east_pursuit_next_actor[21] == 3 and east_pursuit_next_actor[10] == 0x0F
assert struct.unpack_from("<I", east_pursuit_next_actor, 14)[0] == 0xA29
east_pursuit_next_data = bytes.fromhex(east_pursuit_next["dataSegment"])
assert east_pursuit_next_data[0x0CF2 + (11 * 64 + 20) * 3:0x0CF2 + (11 * 64 + 20) * 3 + 3] == b"\x2e\x22\x00"
assert east_pursuit_next_data[0x0CF2 + (12 * 64 + 21) * 3:0x0CF2 + (12 * 64 + 21) * 3 + 3] == b"\x0a\x22\x2c"
north_wait_actor = bytes.fromhex(north_wait["actors"][2]["record"])
assert north_wait["position"] == [22, 11] and north_wait["nativeReturn"] == 0
assert north_wait["clock"] == "290a0000" and north_wait["random"] == east_pursuit_next["random"]
assert north_wait["rngCalls"] == [] and north_wait["statusCalls"] == []
assert north_wait["callEntries"] == ["creatureDispatcher", "defaultCreatureHandler"] * 3
assert (north_wait_actor[23], north_wait_actor[22], north_wait_actor[25], north_wait_actor[24]) == (21, 12, 22, 11)
assert north_wait_actor[21] == 3 and north_wait_actor[10] == 0x0F
assert struct.unpack_from("<I", north_wait_actor, 14)[0] == 0xA29
north_pursuit_actor = bytes.fromhex(north_pursuit["actors"][2]["record"])
assert north_pursuit["position"] == [22, 10] and north_pursuit["nativeReturn"] == 0
assert north_pursuit["clock"] == "420a0000" and north_pursuit["random"] == north_wait["random"]
assert north_pursuit["rngCalls"] == [] and north_pursuit["statusCalls"] == []
assert north_pursuit["callEntries"][-4:] == ["followPlayer", "positionTowardTarget", "validateMove", "relocateCreature"]
assert (north_pursuit_actor[23], north_pursuit_actor[22], north_pursuit_actor[25], north_pursuit_actor[24]) == (22, 11, 22, 10)
assert north_pursuit_actor[21] == 1 and north_pursuit_actor[10] == 0x0F
assert struct.unpack_from("<I", north_pursuit_actor, 14)[0] == 0xA5B
north_pursuit_data = bytes.fromhex(north_pursuit["dataSegment"])
assert north_pursuit_data[0x0CF2 + (12 * 64 + 21) * 3:0x0CF2 + (12 * 64 + 21) * 3 + 3] == b"\x0a\x22\x00"
assert north_pursuit_data[0x0CF2 + (11 * 64 + 22) * 3:0x0CF2 + (11 * 64 + 22) * 3 + 3] == b"\x2e\x22\x2c"
north_due_pursuit_actor = bytes.fromhex(north_due_pursuit["actors"][2]["record"])
assert north_due_pursuit["position"] == [22, 9] and north_due_pursuit["nativeReturn"] == 1
assert north_due_pursuit["clock"] == "5b0a0000" and north_due_pursuit["random"] == north_pursuit["random"]
assert north_due_pursuit["rngCalls"] == [] and north_due_pursuit["statusCalls"] == []
assert north_due_pursuit["callEntries"] == ["creatureDispatcher", "defaultCreatureHandler"] * 3
assert (north_due_pursuit_actor[23], north_due_pursuit_actor[22], north_due_pursuit_actor[25], north_due_pursuit_actor[24]) == (22, 11, 22, 9)
assert north_due_pursuit_actor[21] == 1 and north_due_pursuit_actor[10] == 0x0F
assert struct.unpack_from("<I", north_due_pursuit_actor, 14)[0] == 0xA5B
assert all(struct.unpack_from("<I", bytes.fromhex(item["record"]), 14)[0] == 0xA5B
           for item in north_due_pursuit["actors"][:2])
north_due_pursuit_data = bytes.fromhex(north_due_pursuit["dataSegment"])
assert north_due_pursuit_data[0x0CF2 + (9 * 64 + 22) * 3:0x0CF2 + (9 * 64 + 22) * 3 + 3] == b"\x0a\x22\x00"
assert north_due_pursuit_data[0x0CF2 + (11 * 64 + 22) * 3:0x0CF2 + (11 * 64 + 22) * 3 + 3] == b"\x2e\x22\x2c"
assert north_wall["position"] == [22, 9] and north_wall["nativeReturn"] == 0
assert west_after_wall["position"] == [21, 9]
assert west_after_followup["position"] == [20, 9]
assert west_after_second_followup["position"] == [19, 9]
assert south_after_second_followup["position"] == [19, 10]
assert south_after_third_followup["position"] == [19, 11]
assert south_after_fourth_followup["position"] == [19, 12]
assert east_after_first_followup["position"] == [20, 12]
assert east_after_second_followup["position"] == [21, 12]
assert east_after_third_followup["position"] == [22, 12]
assert east_edge_move["position"] == [23, 12] and east_wall["position"] == [23, 12] and east_wall["nativeReturn"] == 0
assert east_wall["clock"] == east_edge_move["clock"] and east_wall["random"] == east_edge_move["random"]
assert east_wall["mapSha256"] == east_edge_move["mapSha256"]
assert east_wall["actors"] == east_edge_move["actors"] and east_wall["allocations"] == east_edge_move["allocations"]
assert east_wall["callEntries"] == [] and east_wall["rngCalls"] == []
assert east_wall["userCalls"] == [] and east_wall["statusCalls"] == []
assert south_exit["position"] == [23, 13] and south_exit["clock"] == "6e0b0000"
assert south_exit["random"] == east_wall["random"] and south_exit["statusCalls"] == []
assert south_exit["callEntries"][-4:] == ["followPlayer", "positionTowardTarget", "validateMove", "relocateCreature"]
south_exit_actor = bytes.fromhex(south_exit["actors"][2]["record"])
assert (south_exit_actor[23], south_exit_actor[22], south_exit_actor[25], south_exit_actor[24]) == (22, 13, 23, 13)
assert struct.unpack_from("<I", south_exit_actor, 14)[0] == 0xb87
assert south_exit_wait["position"] == [23, 14] and south_exit_wait["clock"] == "870b0000"
assert south_exit_wait["callEntries"] == ["creatureDispatcher", "defaultCreatureHandler"] * 3
assert south_exit_wait["random"] == south_exit["random"] and south_exit_wait["statusCalls"] == []
assert south_exit_pursuit["position"] == [23, 15] and south_exit_pursuit["clock"] == "a00b0000"
assert south_exit_pursuit["callEntries"][-4:] == ["followPlayer", "positionTowardTarget", "validateMove", "relocateCreature"]
south_exit_actor = bytes.fromhex(south_exit_pursuit["actors"][2]["record"])
assert (south_exit_actor[23], south_exit_actor[22], south_exit_actor[25], south_exit_actor[24]) == (23, 14, 23, 15)
assert struct.unpack_from("<I", south_exit_actor, 14)[0] == 0xbb9
assert south_wall["position"] == [23, 15] and south_wall["nativeReturn"] == 0
assert south_wall["clock"] == south_exit_pursuit["clock"] and south_wall["random"] == south_exit_pursuit["random"]
assert south_wall["mapSha256"] == south_exit_pursuit["mapSha256"]
assert south_wall["actors"] == south_exit_pursuit["actors"] and south_wall["allocations"] == south_exit_pursuit["allocations"]
assert south_wall["callEntries"] == [] and south_wall["rngCalls"] == []
assert south_wall["userCalls"] == [] and south_wall["statusCalls"] == []
assert north_wall["clock"] == north_due_pursuit["clock"] and north_wall["random"] == north_due_pursuit["random"]
assert north_wall["mapSha256"] == north_due_pursuit["mapSha256"]
assert north_wall["actors"] == north_due_pursuit["actors"] and north_wall["allocations"] == north_due_pursuit["allocations"]
assert north_wall["callEntries"] == [] and north_wall["rngCalls"] == []
assert north_wall["userCalls"] == [] and north_wall["statusCalls"] == []

instruction_slices = {
    "playerMovement": (5, 0x0000, 990), "timeAndScheduler": (8, 0x0BB6, 922),
    "episodeTwoRandom": (8, 0x031A, 71), "creatureDispatcher": (15, 0x0ED4, 342),
    "defaultCreatureHandler": (15, 0x1142, 665), "followPlayer": (15, 0x3724, 43),
    "positionTowardTarget": (15, 0x3794, 493), "validateMove": (15, 0x3CDA, 303),
    "relocateCreature": (15, 0x3ABE, 538),
    "creatureAttackLoop": (15, 0x4198, 0x6C), "creatureAttack": (15, 0x4204, 0x170),
    "creatureHitCheck": (15, 0x4374, 0x98),
    "creatureDamage": (15, 0x440C, 0x43E), "applyPlayerDamage": (15, 0x484A, 0x86),
    "damageImmunity": (15, 0x48D0, 0x54), "damageRoute": (15, 0x4924, 0x78),
}
slices = {name: dict(segmentIndex=segment, offset=offset, length=length,
                     sha256=hashlib.sha256(n["segments"][segment]["original"][offset:offset + length]).hexdigest())
          for name, (segment, offset, length) in instruction_slices.items()}
digest = hashlib.sha256()
digest.update(bytes.fromhex(ENTRY_HASH))
for step in steps:
    digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    digest.update(bytes.fromhex(step["dataSegmentSha256"]))
    digest.update(json.dumps(step["callEntries"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["rngCalls"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
    digest.update(json.dumps(step["statusCalls"], separators=(",", ":")).encode())
    for item in step["actors"]:
        digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))
    digest.update(struct.pack("<B", step["sceneSupported"]))

result = dict(sourceSha256=SOURCE_HASH, levelTwoEntryResultSha256=ENTRY_HASH,
              actions=actions, steps=steps, instructionSlices=slices, resultSha256=digest.hexdigest(),
              emulator="Unicorn executes the original C2 level-two movement, scheduler, default creature handler, hit check, damage routine and movement helpers. USER calls and movable-memory backing are bounded shims; native RNG advances normally.",
              limitations=["Fresh mode0 route from the level-two archway through species95's wake, its captured pursuit and attack, the east-room wall stops and return to the south hallway, then 20 westward moves to (3,15) where species19 wakes and moves to (2,14), under the captured seed and player stats. Later creature turns, other eastern-room turns, attacks, alternate seeds, exits and Windows presentation remain unrecovered."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, indent=2)
    output.write("\n")
print(json.dumps(dict(steps=len(steps), finalPosition=west_return[-1]["position"], nativeReturn=west_return[-1]["nativeReturn"],
                      species95Wake=actor.hex(), dueTurn=dict(clock=due["clock"], random=due["random"],
                          actors=due["actors"], calls=due["callEntries"], rng=due["rngCalls"],
                          userCalls=due["userCalls"], statusCalls=due["statusCalls"]),
                      quietTurn=dict(clock=after_wake["clock"], random=after_wake["random"],
                          actors=after_wake["actors"], calls=after_wake["callEntries"],
                          rng=after_wake["rngCalls"], statusCalls=after_wake["statusCalls"]),
                      cooldownTurn=dict(clock=cooldown["clock"], random=cooldown["random"],
                          actors=cooldown["actors"], calls=cooldown["callEntries"],
                          rng=cooldown["rngCalls"], statusCalls=cooldown["statusCalls"]),
                      nextTurn=dict(clock=next_step["clock"], random=next_step["random"],
                          actors=next_step["actors"], calls=next_step["callEntries"],
                          rng=next_step["rngCalls"], statusCalls=next_step["statusCalls"]),
                      westwardTurn=dict(clock=west_wait["clock"], random=west_wait["random"],
                          actors=west_wait["actors"], calls=west_wait["callEntries"],
                          rng=west_wait["rngCalls"], statusCalls=west_wait["statusCalls"]),
                      westwardPursuit=dict(clock=west_pursuit["clock"], random=west_pursuit["random"],
                          actors=west_pursuit["actors"], calls=west_pursuit["callEntries"],
                          rng=west_pursuit["rngCalls"], statusCalls=west_pursuit["statusCalls"]),
                      nextWestwardWait=dict(clock=west_wait_next["clock"], random=west_wait_next["random"],
                          actors=west_wait_next["actors"], calls=west_wait_next["callEntries"],
                          rng=west_wait_next["rngCalls"], statusCalls=west_wait_next["statusCalls"]),
                      nextWestwardPursuit=dict(clock=west_pursuit_next["clock"], random=west_pursuit_next["random"],
                          actors=west_pursuit_next["actors"], calls=west_pursuit_next["callEntries"],
                          rng=west_pursuit_next["rngCalls"], statusCalls=west_pursuit_next["statusCalls"]),
                      southwardWait=dict(clock=south_wait["clock"], random=south_wait["random"],
                          actors=south_wait["actors"], calls=south_wait["callEntries"],
                          rng=south_wait["rngCalls"], statusCalls=south_wait["statusCalls"]),
                      southwardPursuit=dict(clock=south_pursuit["clock"], random=south_pursuit["random"],
                          actors=south_pursuit["actors"], calls=south_pursuit["callEntries"],
                          rng=south_pursuit["rngCalls"], statusCalls=south_pursuit["statusCalls"]),
                      southwardCooldown=dict(clock=south_cooldown["clock"], random=south_cooldown["random"],
                          actors=south_cooldown["actors"], calls=south_cooldown["callEntries"],
                          rng=south_cooldown["rngCalls"], statusCalls=south_cooldown["statusCalls"]),
                      eastwardPursuit=dict(clock=east_pursuit["clock"], random=east_pursuit["random"],
                          actors=east_pursuit["actors"], calls=east_pursuit["callEntries"],
                          rng=east_pursuit["rngCalls"], statusCalls=east_pursuit["statusCalls"]),
                      eastwardWait=dict(clock=east_wait["clock"], random=east_wait["random"],
                          actors=east_wait["actors"], calls=east_wait["callEntries"],
                          rng=east_wait["rngCalls"], statusCalls=east_wait["statusCalls"]),
                      eastwardPursuitNext=dict(clock=east_pursuit_next["clock"], random=east_pursuit_next["random"],
                          actors=east_pursuit_next["actors"], calls=east_pursuit_next["callEntries"],
                          rng=east_pursuit_next["rngCalls"], statusCalls=east_pursuit_next["statusCalls"]),
                      northwardWait=dict(clock=north_wait["clock"], random=north_wait["random"],
                          actors=north_wait["actors"], calls=north_wait["callEntries"],
                          rng=north_wait["rngCalls"], statusCalls=north_wait["statusCalls"]),
                      northwardPursuit=dict(clock=north_pursuit["clock"], random=north_pursuit["random"],
                          actors=north_pursuit["actors"], calls=north_pursuit["callEntries"],
                          rng=north_pursuit["rngCalls"], statusCalls=north_pursuit["statusCalls"]),
                      northwardDuePursuit=dict(clock=north_due_pursuit["clock"], random=north_due_pursuit["random"],
                          actors=north_due_pursuit["actors"], calls=north_due_pursuit["callEntries"],
                          rng=north_due_pursuit["rngCalls"], statusCalls=north_due_pursuit["statusCalls"]),
                      northWallStop=dict(position=north_wall["position"], clock=north_wall["clock"],
                          random=north_wall["random"], nativeReturn=north_wall["nativeReturn"],
                          calls=north_wall["callEntries"], rng=north_wall["rngCalls"],
                          statusCalls=north_wall["statusCalls"]),
                      westAfterWall=dict(clock=west_after_wall["clock"], random=west_after_wall["random"],
                          nativeReturn=west_after_wall["nativeReturn"], calls=west_after_wall["callEntries"],
                          rng=west_after_wall["rngCalls"], statusCalls=west_after_wall["statusCalls"],
                          actors=west_after_wall["actors"]),
                      westAfterFollowup=dict(clock=west_after_followup["clock"], random=west_after_followup["random"],
                          nativeReturn=west_after_followup["nativeReturn"], calls=west_after_followup["callEntries"],
                          rng=west_after_followup["rngCalls"], userCalls=west_after_followup["userCalls"],
                          statusCalls=west_after_followup["statusCalls"], actors=west_after_followup["actors"]),
                      westAfterSecondFollowup=dict(clock=west_after_second_followup["clock"], random=west_after_second_followup["random"],
                          nativeReturn=west_after_second_followup["nativeReturn"], calls=west_after_second_followup["callEntries"],
                          rng=west_after_second_followup["rngCalls"], userCalls=west_after_second_followup["userCalls"],
                          statusCalls=west_after_second_followup["statusCalls"], actors=west_after_second_followup["actors"]),
                      southAfterSecondFollowup=dict(clock=south_after_second_followup["clock"], random=south_after_second_followup["random"],
                          nativeReturn=south_after_second_followup["nativeReturn"], calls=south_after_second_followup["callEntries"],
                          rng=south_after_second_followup["rngCalls"], userCalls=south_after_second_followup["userCalls"],
                          statusCalls=south_after_second_followup["statusCalls"], actors=south_after_second_followup["actors"]),
                      southAfterThirdFollowup=dict(clock=south_after_third_followup["clock"], random=south_after_third_followup["random"],
                          nativeReturn=south_after_third_followup["nativeReturn"], calls=south_after_third_followup["callEntries"],
                          rng=south_after_third_followup["rngCalls"], userCalls=south_after_third_followup["userCalls"],
                          statusCalls=south_after_third_followup["statusCalls"], actors=south_after_third_followup["actors"]),
                      southAfterFourthFollowup=dict(clock=south_after_fourth_followup["clock"], random=south_after_fourth_followup["random"],
                          nativeReturn=south_after_fourth_followup["nativeReturn"], calls=south_after_fourth_followup["callEntries"],
                          rng=south_after_fourth_followup["rngCalls"], userCalls=south_after_fourth_followup["userCalls"],
                          statusCalls=south_after_fourth_followup["statusCalls"], actors=south_after_fourth_followup["actors"]),
                      eastAfterFirstFollowup=dict(clock=east_after_first_followup["clock"], random=east_after_first_followup["random"],
                          nativeReturn=east_after_first_followup["nativeReturn"], calls=east_after_first_followup["callEntries"],
                          rng=east_after_first_followup["rngCalls"], userCalls=east_after_first_followup["userCalls"],
                          statusCalls=east_after_first_followup["statusCalls"], actors=east_after_first_followup["actors"]),
                      eastAfterSecondFollowup=dict(clock=east_after_second_followup["clock"], random=east_after_second_followup["random"],
                          nativeReturn=east_after_second_followup["nativeReturn"], calls=east_after_second_followup["callEntries"],
                          rng=east_after_second_followup["rngCalls"], userCalls=east_after_second_followup["userCalls"],
                          statusCalls=east_after_second_followup["statusCalls"], actors=east_after_second_followup["actors"]),
                      eastAfterThirdFollowup=dict(clock=east_after_third_followup["clock"], random=east_after_third_followup["random"],
                          nativeReturn=east_after_third_followup["nativeReturn"], calls=east_after_third_followup["callEntries"],
                          rng=east_after_third_followup["rngCalls"], userCalls=east_after_third_followup["userCalls"],
                          statusCalls=east_after_third_followup["statusCalls"], actors=east_after_third_followup["actors"]),
                      eastEdgeMove=dict(position=east_edge_move["position"], clock=east_edge_move["clock"],
                          random=east_edge_move["random"], nativeReturn=east_edge_move["nativeReturn"],
                          calls=east_edge_move["callEntries"], statusCalls=east_edge_move["statusCalls"],
                          actors=east_edge_move["actors"]),
                      eastWall=dict(position=east_wall["position"], clock=east_wall["clock"],
                          random=east_wall["random"], nativeReturn=east_wall["nativeReturn"],
                          calls=east_wall["callEntries"], statusCalls=east_wall["statusCalls"],
                          actors=east_wall["actors"]),
                      westReturn=dict(first=west_return[0], beforeWake=west_return[18], wake=west_return[-1]),
                      wakeRngCalls=[edge["rngCalls"], wake["rngCalls"]],
                      resultSha256=result["resultSha256"], output=str(OUTPUT)), indent=2))

west_ogre_steps = []
for current_step, action in enumerate((7, 1), start=len(steps)):
    calls.append([])
    random_calls.append([])
    n["user_calls"].clear()
    n["status_calls"].clear()
    n["invoke_transition_action"](action)
    data = bytes(cpu.mem_read(base, 0x10000))
    allocations = capture_allocations()
    west_ogre_steps.append(dict(action=action, nativeReturn=cpu.reg_read(UC_X86_REG_AX),
        position=[data[0x4E23], data[0x4E22]], clock=data[0x3D0A:0x3D0E].hex(),
        random=data[0x4FCA:0x4FCE].hex(), mapSha256=hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
        dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest(),
        actors=capture_actors(allocations), allocations=allocations, callEntries=calls[-1].copy(),
        rngCalls=random_calls[-1].copy(), userCalls=n["user_calls"].copy(),
        statusCalls=n["status_calls"].copy(), sceneSupported=True))

west_ogre_digest = hashlib.sha256()
west_ogre_digest.update(bytes.fromhex(result["resultSha256"]))
for step in west_ogre_steps:
    west_ogre_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    west_ogre_digest.update(bytes.fromhex(step["dataSegmentSha256"]))
    for name in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
        west_ogre_digest.update(json.dumps(step[name], separators=(",", ":")).encode())
    for item in step["actors"]:
        west_ogre_digest.update(struct.pack("<H", item["handle"]) + bytes.fromhex(item["record"]))
    west_ogre_digest.update(b"\x01")
west_ogre = dict(sourceSha256=SOURCE_HASH, westReturnResultSha256=result["resultSha256"],
    sourceDataSegmentSha256=steps[-1]["dataSegmentSha256"], actions=[7, 1], steps=west_ogre_steps,
    instructionSlices=slices, resultSha256=west_ogre_digest.hexdigest(),
    emulator="Unicorn executes the original level-two movement, player melee, Huge Ogre attack, damage and death paths. RNG advances normally; USER calls and movable-memory backing are bounded shims.",
    limitations=["Only the seeded move from (3,15) to (2,15) and northward Huge Ogre bump from (2,15) are represented. The native exchange kills the player; alternate stats, seeds, survival and later routes remain unsupported."])
WEST_OGRE_OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-level2-west-ogre-oracle.json.gz"
with gzip.open(WEST_OGRE_OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(west_ogre, output, indent=2)
    output.write("\n")
print(json.dumps(dict(westOgreSteps=len(west_ogre_steps), westOgreResultSha256=west_ogre["resultSha256"],
    endpoint=west_ogre_steps[-1]["position"], health=struct.unpack_from("<h", bytes.fromhex(west_ogre_steps[-1]["dataSegment"]), 0x4e02)[0],
    output=str(WEST_OGRE_OUTPUT)), indent=2))

# Replay the captured eastern-room route through the adjacent state, then take
# the original westward bump into species95 and retain the complete exchange.
cpu.mem_write(base, n["level_two_data"])
heap.clear()
heap.update(n["level_two_heap"])
for allocation in n["level_two_allocations"]:
    pointer, length = heap[allocation["handle"]]
    cpu.mem_write(base + pointer, bytes.fromhex(allocation["hex"]))
n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
n["story_page_mode"] = False
for index, action in enumerate(actions[:23]):
    current_step = len(calls)
    calls.append([])
    random_calls.append([])
    n["user_calls"].clear()
    n["status_calls"].clear()
    n["invoke_transition_action"](action)
    replayed = bytes(cpu.mem_read(base, 0x10000))
    assert hashlib.sha256(replayed).hexdigest() == steps[index]["dataSegmentSha256"]

player_entries = {0x127E: "playerBumpAttack", 0x1396: "playerHitCheck"}
player_code_base = n["segments"][5]["address"]
def trace_player_entry(_cpu, address, _size, _user):
    for offset, name in player_entries.items():
        if address == player_code_base + offset:
            calls[current_step].append(name)
cpu.hook_add(UC_HOOK_CODE, trace_player_entry)

source_data = bytes(cpu.mem_read(base, 0x10000))
source_hash = hashlib.sha256(source_data).hexdigest()
assert source_hash == steps[22]["dataSegmentSha256"]
current_step = len(calls)
calls.append([])
random_calls.append([])
n["user_calls"].clear()
n["status_calls"].clear()
n["invoke_transition_action"](7)
data = bytes(cpu.mem_read(base, 0x10000))
allocations = capture_allocations()
creeper_player_melee_step = dict(
    action=7, nativeReturn=cpu.reg_read(UC_X86_REG_AX),
    position=[data[0x4E23], data[0x4E22]], clock=data[0x3D0A:0x3D0E].hex(),
    random=data[0x4FCA:0x4FCE].hex(), health=data[0x4E02:0x4E04].hex(),
    mapSha256=hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest(),
    actors=capture_actors(allocations), allocations=allocations,
    callEntries=calls[current_step].copy(), rngCalls=random_calls[current_step].copy(),
    userCalls=n["user_calls"].copy(), statusCalls=n["status_calls"].copy(), sceneSupported=True)
assert source_data[0x4E23] == 23 and source_data[0x4E22] == 12
assert struct.unpack_from("<I", source_data, 0x3D0A)[0] == 0x8CB
assert struct.unpack_from("<I", source_data, 0x4FCA)[0] == 0xC8D41FF1
assert creeper_player_melee_step["position"] == [23, 12]
assert creeper_player_melee_step["clock"] == "fd080000"
assert creeper_player_melee_step["random"] == "426f8aff"
assert creeper_player_melee_step["health"] == "0300"
assert creeper_player_melee_step["statusCalls"] == [
    [0, "You missed the Carrion Creeper!"],
    [1, "The Carrion Creeper attacks you 6 times and hits you 5 times!"]]
assert {"playerBumpAttack", "playerHitCheck"}.issubset(creeper_player_melee_step["callEntries"])
assert [(call["bound"], call["value"]) for call in creeper_player_melee_step["rngCalls"]] == [
    (100, 71), (2, 0), (100, 61), (2, 0), (100, 94), (100, 43), (2, 0),
    (100, 18), (2, 0), (100, 90), (2, 1), (100, 40), (2, 1)]

# Replay the same native pre-bump state with a controlled RNG seed. This captures
# the hit, ordinary unarmed damage, hit text and due Creeper counterattack.
entries.update({
    "playerDamageImmunity": 0x3E3A, "playerDamageMitigation": 0x3F04,
    "playerSpeciesMask": 0x50D6, "playerDamageNarrative": 0x561C,
    "playerCreatureName": 0x5578,
})
player_entries.update({0x1430: "playerDamage", 0x14C2: "damageApplication"})
formatter_calls = []
formatter_entry = n["segments"][9]["address"] + 0x4FD4

def trace_formatter(_cpu, address, _size, _user):
    if address == formatter_entry:
        sp = _cpu.reg_read(UC_X86_REG_SP)
        ss = _cpu.reg_read(UC_X86_REG_SS)
        stack = ((ss << 4) + sp + 4) & 0xFFFFF
        args = bytes(_cpu.mem_read(stack, 18))
        formatter_calls.append(dict(nameId=struct.unpack_from("<H", args, 8)[0],
                                    messageId=struct.unpack_from("<H", args, 10)[0]))

cpu.hook_add(UC_HOOK_CODE, trace_formatter)
cpu.mem_write(base, source_data)
cpu.mem_write(base + 0x4FCA, struct.pack("<I", 1))
creeper_player_hit_source = bytes(cpu.mem_read(base, 0x10000))
creeper_player_hit_source_hash = hashlib.sha256(creeper_player_hit_source).hexdigest()
current_step = len(calls)
calls.append([])
random_calls.append([])
n["user_calls"].clear()
n["status_calls"].clear()
n["invoke_transition_action"](7)
data = bytes(cpu.mem_read(base, 0x10000))
allocations = capture_allocations()
creeper_player_hit_step = dict(
    action=7, nativeReturn=cpu.reg_read(UC_X86_REG_AX),
    position=[data[0x4E23], data[0x4E22]], clock=data[0x3D0A:0x3D0E].hex(),
    random=data[0x4FCA:0x4FCE].hex(), health=data[0x4E02:0x4E04].hex(),
    mapSha256=hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    dataSegment=data.hex(), dataSegmentSha256=hashlib.sha256(data).hexdigest(),
    actors=capture_actors(allocations), allocations=allocations,
    callEntries=calls[current_step].copy(), rngCalls=random_calls[current_step].copy(),
    userCalls=n["user_calls"].copy(), statusCalls=n["status_calls"].copy(),
    formatterCalls=formatter_calls.copy(), sceneSupported=True)
assert struct.unpack_from("<I", creeper_player_hit_source, 0x4FCA)[0] == 1
assert creeper_player_hit_step["position"] == [23, 12]
assert creeper_player_hit_step["clock"] == "fd080000"
assert creeper_player_hit_step["random"] == "f11fd4c8"
assert creeper_player_hit_step["health"] == "0200"
assert creeper_player_hit_step["statusCalls"] == [
    [0, "You hit the Carrion Creeper in the head!"],
    [1, "The Carrion Creeper attacks you 6 times and hits you 6 times!"]]
assert creeper_player_hit_step["formatterCalls"] == [
    dict(nameId=503, messageId=0x77), dict(nameId=503, messageId=0xd3)]
assert {"playerBumpAttack", "playerHitCheck", "playerDamage", "damageApplication",
        "playerDamageImmunity", "playerDamageMitigation", "playerSpeciesMask",
        "playerDamageNarrative", "playerCreatureName", "creatureAttackLoop",
        "creatureAttack", "creatureHitCheck", "creatureDamage", "applyPlayerDamage",
        "damageImmunity", "damageRoute"}.issubset(creeper_player_hit_step["callEntries"])
assert [(call["bound"], call["value"]) for call in creeper_player_hit_step["rngCalls"]] == [
    (100, 0), (2, 0), (2, 1), (10, 1), (100, 90), (2, 1), (100, 38), (2, 0),
    (100, 88), (2, 0), (100, 63), (2, 0), (100, 24), (2, 0), (100, 18), (2, 1)]

setup_digest = hashlib.sha256(bytes.fromhex(ENTRY_HASH))
for step in steps[:23]:
    setup_digest.update(struct.pack("<HB", step["action"], step["nativeReturn"]))
    setup_digest.update(bytes.fromhex(step["dataSegmentSha256"]))
    for name in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
        setup_digest.update(json.dumps(step[name], separators=(",", ":")).encode())
    for actor in step["actors"]:
        setup_digest.update(struct.pack("<H", actor["handle"]) + bytes.fromhex(actor["record"]))
    setup_digest.update(bytes([step["sceneSupported"]]))

creeper_melee_digest = hashlib.sha256(bytes.fromhex(source_hash))
creeper_melee_digest.update(struct.pack("<HB", 7, creeper_player_melee_step["nativeReturn"]))
creeper_melee_digest.update(bytes.fromhex(creeper_player_melee_step["dataSegmentSha256"]))
for name in ("callEntries", "rngCalls", "userCalls", "statusCalls"):
    creeper_melee_digest.update(json.dumps(creeper_player_melee_step[name], separators=(",", ":")).encode())
for actor in creeper_player_melee_step["actors"]:
    creeper_melee_digest.update(struct.pack("<H", actor["handle"]) + bytes.fromhex(actor["record"]))
creeper_melee_digest.update(b"\x01")
creeper_melee_slices = dict(slices)
for name, segment, offset, length in (
    ("playerBumpAttack", 5, 0x127E, 0x118), ("playerHitCheck", 5, 0x1396, 0x9A)):
    creeper_melee_slices[name] = dict(segmentIndex=segment, offset=offset, length=length,
        sha256=hashlib.sha256(n["segments"][segment]["original"][offset:offset + length]).hexdigest())
result["creeperPlayerMeleeSetupResultSha256"] = setup_digest.hexdigest()
result["creeperPlayerMelee"] = dict(
    sourceDataSegmentSha256=source_hash, actions=[7], steps=[creeper_player_melee_step],
    instructionSlices=creeper_melee_slices, resultSha256=creeper_melee_digest.hexdigest(),
    emulator="Unicorn replays the original C2 east-room route to the adjacent Carrion Creeper and executes its native player bump, miss narrative, scheduler and six-descriptor attack. RNG advances normally.",
    limitations=["One captured unarmed miss and the following due Creeper attack are represented. Other player attack seeds, hit states, equipment, deaths and later Creeper turns remain unrecovered."])
creeper_player_hit_digest = hashlib.sha256(bytes.fromhex(creeper_player_hit_source_hash))
creeper_player_hit_digest.update(struct.pack("<HB", 7, creeper_player_hit_step["nativeReturn"]))
creeper_player_hit_digest.update(bytes.fromhex(creeper_player_hit_step["dataSegmentSha256"]))
for name in ("callEntries", "rngCalls", "userCalls", "statusCalls", "formatterCalls"):
    creeper_player_hit_digest.update(json.dumps(creeper_player_hit_step[name], separators=(",", ":")).encode())
for actor in creeper_player_hit_step["actors"]:
    creeper_player_hit_digest.update(struct.pack("<H", actor["handle"]) + bytes.fromhex(actor["record"]))
creeper_player_hit_digest.update(b"\x01")
creeper_player_hit_slices = dict(creeper_melee_slices)
for name, segment, offset, length in (
    ("playerDamage", 5, 0x1430, 145), ("damageApplication", 5, 0x14C2, 322),
    ("playerDamageImmunity", 15, 0x3E3A, 127), ("playerDamageMitigation", 15, 0x3F04, 208),
    ("playerSpeciesMask", 15, 0x50D6, 60), ("playerDamageNarrative", 15, 0x561C, 326),
    ("playerCreatureName", 15, 0x5578, 65), ("combatTextFormat", 9, 0x4FD4, 68)):
    creeper_player_hit_slices[name] = dict(segmentIndex=segment, offset=offset, length=length,
        sha256=hashlib.sha256(n["segments"][segment]["original"][offset:offset + length]).hexdigest())
result["creeperPlayerHitMeleeSetupResultSha256"] = setup_digest.hexdigest()
result["creeperPlayerHitMelee"] = dict(
    seed=1, sourceDataSegmentSha256=creeper_player_hit_source_hash, actions=[7], steps=[creeper_player_hit_step],
    instructionSlices=creeper_player_hit_slices, resultSha256=creeper_player_hit_digest.hexdigest(),
    emulator="Unicorn replays the same native east-room prefix, seeds DS:4fca before the action, and executes the original player hit, damage, narrative and due Creeper attack paths. All random draws advance normally.",
    limitations=["Only RNG seed1, one unarmed nonlethal hit and its six-hit counterattack are represented; other seeds, damage/equipment states, kills and later Creeper turns remain unrecovered."])
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, indent=2)
    output.write("\n")
print(json.dumps(dict(creeperPlayerMeleeSource=source_hash,
    creeperPlayerMeleeResult=result["creeperPlayerMelee"]["resultSha256"],
    calls=creeper_player_melee_step["callEntries"], rng=creeper_player_melee_step["rngCalls"],
    messages=creeper_player_melee_step["statusCalls"],
    creeperPlayerHitMeleeSource=creeper_player_hit_source_hash,
    creeperPlayerHitMeleeResult=result["creeperPlayerHitMelee"]["resultSha256"],
    hitCalls=creeper_player_hit_step["callEntries"], hitRng=creeper_player_hit_step["rngCalls"],
    hitMessages=creeper_player_hit_step["statusCalls"], output=str(OUTPUT)), indent=2))
