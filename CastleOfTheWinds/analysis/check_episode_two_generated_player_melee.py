"""Capture native generated-floor melee, including unarmed conditional-bonus rows."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
MOVEMENT = EVIDENCE / "episode-2-generated-level-movement-oracle.json.gz"
TRANSITION = EVIDENCE / "episode-2-generated-level-transition-oracle.json.gz"
OUTPUT = EVIDENCE / "episode-2-generated-player-melee-oracle.json.gz"
LEVEL_SEVEN_EIGHT = EVIDENCE / "episode-2-level-seven-transition-episode-2.json.gz"
LEVEL_SIX = EVIDENCE / "episode-2-level-six-transition-episode-2.json.gz"
LEVEL_THREE_ALT = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261027.json.gz"
LEVEL_THREE_MANTICORE = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261026.json.gz"
LEVEL_THREE_VIPER = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261024.json.gz"
LEVEL_THREE_ALT_20261103 = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261103.json.gz"
LEVEL_THREE_ALT_20261029 = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261029.json.gz"
LEVEL_THREE_ALT_20261030 = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261030.json.gz"
LEVEL_THREE_ALT_20261102 = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261102.json.gz"
LEVEL_THREE_ALT_CANDIDATE = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261103-melee-candidate.json.gz"
LEVEL_THREE_DRAGON_CANDIDATE = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261103-dragon-candidate.json.gz"
LEVEL_THREE_SPECIES53 = EVIDENCE / "episode-2-generated-level-generator-level3-alt-seed-20261103-species53.json.gz"
LEVEL_FOUR_ALT_20261106 = EVIDENCE / "episode-2-generated-level-generator-level4-alt-seed-20261106.json.gz"
LEVEL_FOUR_ALT_CLOCK = EVIDENCE / "episode-2-generated-level-generator-level4-alt-clock-oracle.json.gz"
LEVEL_FOUR_ALT_20261103 = EVIDENCE / "episode-2-generated-level-generator-level4-alt-seed-20261103.json.gz"
LEVEL_FOUR_ALT_20261031 = EVIDENCE / "episode-2-generated-level-generator-level4-alt-seed-20261031.json.gz"
LEVEL_FOUR_ALT_20261028 = EVIDENCE / "episode-2-generated-level-generator-level4-alt-seed-20261028.json.gz"
LEVEL_FOUR_ALT_20261024 = EVIDENCE / "episode-2-generated-level-generator-level4-alt-seed-20261024.json.gz"
LEVEL_FIVE_ALT_20261026 = EVIDENCE / "episode-2-generated-level-generator-level5-alt-seed-20261026.json.gz"
LEVEL_FIVE_ALT_20261028 = EVIDENCE / "episode-2-generated-level-generator-level5-alt-seed-20261028.json.gz"
LEVEL_FIVE_ALT_20261107 = EVIDENCE / "episode-2-generated-level-generator-level5-alt-seed-20261107.json.gz"
LEVEL_FIVE_ALT_CLOCK = EVIDENCE / "episode-2-generated-level-generator-level5-alt-clock-oracle.json.gz"
LEVEL_FIVE_ALT_20261101 = EVIDENCE / "episode-2-generated-level-generator-level5-alt-seed-20261101.json.gz"
LEVEL_FIVE_ALT_20261104 = EVIDENCE / "episode-2-generated-level-generator-level5-alt-seed-20261104.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"

movement_bytes = MOVEMENT.read_bytes()
movement = json.loads(gzip.decompress(movement_bytes))
transition_bytes = TRANSITION.read_bytes()
transition = json.loads(gzip.decompress(transition_bytes))
level_three_alt_bytes = LEVEL_THREE_ALT.read_bytes()
level_three_alt = json.loads(gzip.decompress(level_three_alt_bytes))
level_three_manticore_bytes = LEVEL_THREE_MANTICORE.read_bytes()
level_three_manticore = json.loads(gzip.decompress(level_three_manticore_bytes))
level_three_viper_bytes = LEVEL_THREE_VIPER.read_bytes()
level_three_viper = json.loads(gzip.decompress(level_three_viper_bytes))
level_three_alt_20261103_bytes = LEVEL_THREE_ALT_20261103.read_bytes()
level_three_alt_20261103 = json.loads(gzip.decompress(level_three_alt_20261103_bytes))
level_three_alt_20261029_bytes = LEVEL_THREE_ALT_20261029.read_bytes()
level_three_alt_20261029 = json.loads(gzip.decompress(level_three_alt_20261029_bytes))
level_three_alt_20261030_bytes = LEVEL_THREE_ALT_20261030.read_bytes()
level_three_alt_20261030 = json.loads(gzip.decompress(level_three_alt_20261030_bytes))
level_three_alt_20261102_bytes = LEVEL_THREE_ALT_20261102.read_bytes()
level_three_alt_20261102 = json.loads(gzip.decompress(level_three_alt_20261102_bytes))
level_three_alt_candidate_bytes = LEVEL_THREE_ALT_CANDIDATE.read_bytes()
level_three_alt_candidate = json.loads(gzip.decompress(level_three_alt_candidate_bytes))
level_three_dragon_candidate_bytes = LEVEL_THREE_DRAGON_CANDIDATE.read_bytes()
level_three_dragon_candidate = json.loads(gzip.decompress(level_three_dragon_candidate_bytes))
level_three_species53_bytes = LEVEL_THREE_SPECIES53.read_bytes()
level_three_species53 = json.loads(gzip.decompress(level_three_species53_bytes))
level_four_alt_20261106_bytes = LEVEL_FOUR_ALT_20261106.read_bytes()
level_four_alt_20261106 = json.loads(gzip.decompress(level_four_alt_20261106_bytes))
level_four_alt_clock_bytes = LEVEL_FOUR_ALT_CLOCK.read_bytes()
level_four_alt_clock = json.loads(gzip.decompress(level_four_alt_clock_bytes))
level_four_alt_20261103_bytes = LEVEL_FOUR_ALT_20261103.read_bytes()
level_four_alt_20261103 = json.loads(gzip.decompress(level_four_alt_20261103_bytes))
level_four_alt_20261031_bytes = LEVEL_FOUR_ALT_20261031.read_bytes()
level_four_alt_20261031 = json.loads(gzip.decompress(level_four_alt_20261031_bytes))
level_four_alt_20261028_bytes = LEVEL_FOUR_ALT_20261028.read_bytes()
level_four_alt_20261028 = json.loads(gzip.decompress(level_four_alt_20261028_bytes))
level_four_alt_20261024_bytes = LEVEL_FOUR_ALT_20261024.read_bytes()
level_four_alt_20261024 = json.loads(gzip.decompress(level_four_alt_20261024_bytes))
level_five_alt_20261026_bytes = LEVEL_FIVE_ALT_20261026.read_bytes()
level_five_alt_20261026 = json.loads(gzip.decompress(level_five_alt_20261026_bytes))
level_five_alt_20261028_bytes = LEVEL_FIVE_ALT_20261028.read_bytes()
level_five_alt_20261028 = json.loads(gzip.decompress(level_five_alt_20261028_bytes))
level_five_alt_20261107_bytes = LEVEL_FIVE_ALT_20261107.read_bytes()
level_five_alt_20261107 = json.loads(gzip.decompress(level_five_alt_20261107_bytes))
level_five_alt_clock_bytes = LEVEL_FIVE_ALT_CLOCK.read_bytes()
level_five_alt_clock = json.loads(gzip.decompress(level_five_alt_clock_bytes))
level_five_alt_20261101_bytes = LEVEL_FIVE_ALT_20261101.read_bytes()
level_five_alt_20261101 = json.loads(gzip.decompress(level_five_alt_20261101_bytes))
level_five_alt_20261104_bytes = LEVEL_FIVE_ALT_20261104.read_bytes()
level_five_alt_20261104 = json.loads(gzip.decompress(level_five_alt_20261104_bytes))
level_seven_eight = json.loads(gzip.decompress(LEVEL_SEVEN_EIGHT.read_bytes()))
level_six_bytes = LEVEL_SIX.read_bytes()
level_six_transition = json.loads(gzip.decompress(level_six_bytes))
transition["level6"] = level_six_transition["level6"]
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_movement.py"))
finally:
    MOVEMENT.write_bytes(movement_bytes)

cpu, base, heap = native["native"]["cpu"], native["native"]["DATA_BASE"], native["native"]["heap"]
runtime = native["native"]["hook"].__globals__
segments = runtime["segments"]
initial = movement["initial"]
source_data = bytearray.fromhex(initial["dataSegment"])
source_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in initial["allocations"]}
assert hashlib.sha256(movement_bytes).hexdigest() == "0bcfc541387075b39b541c0de70ffa8c49e608f34818d314b0d9e2ac64573f42"
assert struct.unpack_from("<H", source_data, 0x0096)[0] == 5
assert source_data[0x0CF2 + (29 * 64 + 31) * 3:0x0CF2 + (29 * 64 + 31) * 3 + 3] == bytes((1, 0x20, 0x11))

def snapshot():
    data = bytes(cpu.mem_read(base, 0x10000))
    allocations = [dict(handle=handle, length=length, hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                   for handle, (pointer, length) in sorted(heap.items())]
    return dict(dataSegment=data.hex(), allocations=allocations,
                nextHandle=runtime["next_handle"], nextPointer=runtime["next_pointer"])

def replay(seed, target_species, strength_bonus=0, damage_base=0,
           conditional_hit_bonus=0, conditional_damage_bonus=0,
           damage_sides=None, damage_dice=None, equipped_weapon=False):
    data = bytearray(source_data)
    records = dict(source_records)
    if target_species == 19:
        player_x, player_y, target_x, target_y = 30, 29, 31, 29
    elif target_species == 31:
        player_x, player_y, target_x, target_y = 41, 15, 42, 15
    elif target_species == 35:
        player_x, player_y, target_x, target_y = 52, 10, 53, 10
    elif target_species == 53:
        player_x, player_y, target_x, target_y = 44, 28, 45, 28
    elif target_species == 106:
        player_x, player_y, target_x, target_y = 28, 37, 29, 37
    elif target_species == 83:
        player_x, player_y, target_x, target_y = 20, 9, 20, 8
    elif target_species == 3:
        player_x, player_y, target_x, target_y = 20, 2, 20, 1
    elif target_species == 47:
        player_x, player_y, target_x, target_y = 45, 33, 45, 34
    elif target_species == 1:
        player_x, player_y, target_x, target_y = 30, 2, 31, 2
    elif target_species == 12:
        player_x, player_y, target_x, target_y = 18, 1, 19, 1
    else:
        raise ValueError(f"unhandled captured target species {target_species}")
    data[0x4E23], data[0x4E22] = player_x, player_y
    struct.pack_into("<h", data, 0x4E18, strength_bonus)
    struct.pack_into("<H", data, 0x0094, damage_base)
    if damage_sides is not None: struct.pack_into("<H", data, 0x0090, damage_sides)
    if damage_dice is not None: struct.pack_into("<H", data, 0x0092, damage_dice)
    if equipped_weapon:
        player_handle = struct.unpack_from("<H", data, 0x4EF0)[0]
        player_record = bytearray(records[player_handle]); weapon_handle = max(records) + 2
        weapon_pointer = initial["nextPointer"]
        struct.pack_into("<H", data, weapon_handle, weapon_pointer)
        struct.pack_into("<H", player_record, 43 + 2 * 5, weapon_handle)
        records[player_handle] = bytes(player_record)
        records[weapon_handle] = bytes((6, 0)) + bytes(20)
        cpu.mem_write(base + weapon_pointer, records[weapon_handle])
    bonus_mask = 0
    if conditional_hit_bonus or conditional_damage_bonus:
        traits = struct.unpack_from("<H", segments[15]["original"], 0x00CB + target_species * 0x12)[0]
        bonus_mask = traits & -traits
        if not bonus_mask:
            raise ValueError(f"species {target_species} has no conditional-bonus trait")
        struct.pack_into("<H", data, 0x4E2C, 1)
        struct.pack_into("<H", data, 0x4E76, bonus_mask)
        data[0x4E78] = conditional_hit_bonus
        data[0x4E79] = conditional_damage_bonus
    struct.pack_into("<I", data, 0x4FCA, seed)
    cpu.mem_write(base, bytes(data))
    heap.clear()
    runtime["next_handle"], runtime["next_pointer"] = initial["nextHandle"], initial["nextPointer"]
    for handle, record in records.items():
        pointer = struct.unpack_from("<H", data, handle)[0]
        heap[handle] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
    runtime["status_calls"].clear()
    runtime["user_calls"].clear()
    random_calls = []

    def capture_random(uc, _address, _size, _user):
        sp = uc.reg_read(native["native"]["UC_X86_REG_SP"])
        bound = struct.unpack_from("<H", uc.mem_read(base + sp + 4, 2))[0]
        state = struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]
        random_calls.append(dict(bound=bound, state=state))

    hook = cpu.hook_add(UC_HOOK_CODE, capture_random,
                        begin=segments[8]["address"] + 0x031A,
                        end=segments[8]["address"] + 0x031A)
    action = 1 if target_species in (3, 83) else 5 if target_species == 47 else 3
    native["invoke_with_handler_trace"](action)
    cpu.hook_del(hook)
    output = snapshot()
    output_data = bytes.fromhex(output["dataSegment"])
    map_index = output_data[0x0CF2 + (target_y * 64 + target_x) * 3 + 2]
    map_handle = struct.unpack_from("<H", output_data, 0x4A66 + map_index * 2)[0]
    map_record = bytes.fromhex(next(item["hex"] for item in output["allocations"]
                                    if item["handle"] == map_handle))
    actor_handle = struct.unpack_from("<H", map_record)[0]
    actor = bytes.fromhex(next(item["hex"] for item in output["allocations"]
                               if item["handle"] == actor_handle))
    output.update(nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
                  statusCalls=runtime["status_calls"].copy(), randomCalls=random_calls,
                  target=dict(objectIndex=map_index, mapHandle=map_handle,
                              actorHandle=actor_handle, species=actor[1],
                              health=struct.unpack_from("<H", actor, 2)[0],
                              flags=struct.unpack_from("<H", actor, 10)[0],
                              clock=struct.unpack_from("<I", actor, 14)[0]))
    return dict(seed=seed, targetSpecies=target_species, strengthBonus=strength_bonus, damageBase=damage_base,
        conditionalHitBonus=conditional_hit_bonus, conditionalDamageBonus=conditional_damage_bonus,
        conditionalBonusMask=bonus_mask, damageSides=struct.unpack_from("<H", data, 0x0090)[0],
        damageDice=struct.unpack_from("<H", data, 0x0092)[0], equippedWeapon=equipped_weapon,
        action=action, playerPosition=[player_x, player_y], targetPosition=[target_x, target_y], input=dict(dataSegment=bytes(data).hex(),
        allocations=[dict(handle=handle, length=len(record), hex=record.hex())
                     for handle, record in sorted(records.items())],
        nextHandle=initial["nextHandle"], nextPointer=initial["nextPointer"]), output=output)

def replay_level(level, target_species, seed, actor_health=None, occupied_floor=False,
                 thief_item_theft=False, thief_item_record=None, thief_coin_quantity=None,
                 thief_coin_denomination=1):
    state = transition[f"level{level}"]
    data = bytearray.fromhex(state["dataSegment"])
    records = {item["handle"]: bytes.fromhex(item["hex"]) for item in state["allocations"]}
    target = None
    for target_y in range(64):
        for target_x in range(64):
            object_index = data[0x0CF2 + (target_y * 64 + target_x) * 3 + 2]
            if object_index == 0:
                continue
            object_handle = struct.unpack_from("<H", data, 0x4A66 + object_index * 2)[0]
            object_record = records.get(object_handle, b"")
            if len(object_record) < 2:
                continue
            actor_handle = struct.unpack_from("<H", object_record)[0]
            actor_record = records.get(actor_handle, b"")
            if len(actor_record) in (38, 42, 50) and actor_record[1] == target_species:
                target = actor_record, actor_handle, target_y, target_x
                break
        if target is not None:
            break
    if target is None:
        raise ValueError(f"generated level {level} has no species {target_species} target")
    actor, target_handle, target_y, target_x = target
    if thief_item_theft:
        assert level == 4 and target_species == 1
        player_handle = struct.unpack_from("<H", data, 0x4EF0)[0]
        player_record = bytearray(records[player_handle])
        assert struct.unpack_from("<H", player_record, 43 + 4 * 5)[0] == 0
        amulet = struct.unpack_from("<H", player_record, 43 + 10 * 5)[0]
        assert amulet == 0x6004 and records[amulet][:2] == bytes((5, 10))
        struct.pack_into("<H", player_record, 43 + 4 * 5, amulet)
        struct.pack_into("<H", player_record, 43 + 10 * 5, 0)
        records[player_handle] = bytes(player_record)
        if thief_item_record is not None:
            assert len(records[amulet]) == 22 and len(thief_item_record) in (22, 42)
            records[amulet] = thief_item_record
    if thief_coin_quantity is not None:
        assert level == 4 and target_species == 1
        assert 1 <= thief_coin_denomination <= 4
        player_handle = struct.unpack_from("<H", data, 0x4EF0)[0]
        player_record = records[player_handle]
        purse = struct.unpack_from("<H", player_record, 43 + 14 * 5)[0]
        assert purse != 0 and records[purse][:2] == bytes((16, 13))
        for index in range(4):
            coin_handle = struct.unpack_from("<H", records[purse], 43 + index * 5)[0]
            assert records[coin_handle][:2] == bytes((18, index + 1))
            coin = bytearray(records[coin_handle])
            if index == thief_coin_denomination - 1:
                struct.pack_into("<I", coin, 18, thief_coin_quantity)
            records[coin_handle] = bytes(coin)
    if actor_health is not None:
        actor = bytearray(actor)
        struct.pack_into("<H", actor, 2, actor_health)
        records[target_handle] = bytes(actor)
        for handle, record in records.items():
            if handle != target_handle and len(record) in (38, 42, 50) and struct.unpack_from("<H", record, 28)[0] == handle:
                adjusted = bytearray(record)
                struct.pack_into("<I", adjusted, 14, 0xffffffff)
                records[handle] = bytes(adjusted)
        struct.pack_into("<H", data, 0x4e0a, 29)
    if occupied_floor:
        target_index = data[0x0cf2 + (target_y * 64 + target_x) * 3 + 2]
        target_map_handle = struct.unpack_from("<H", data, 0x4a66 + target_index * 2)[0]
        source_index = data[0x0cf2 + (1 * 64 + 19) * 3 + 2]
        source_map_handle = struct.unpack_from("<H", data, 0x4a66 + source_index * 2)[0]
        source_map = bytearray(records[source_map_handle])
        destination_map = bytearray(records[target_map_handle])
        floor_handle = struct.unpack_from("<H", source_map, 2)[0]
        assert floor_handle != 0 and struct.unpack_from("<H", destination_map, 2)[0] == 0
        struct.pack_into("<H", source_map, 2, 0)
        struct.pack_into("<H", destination_map, 2, floor_handle)
        records[source_map_handle] = bytes(source_map)
        records[target_map_handle] = bytes(destination_map)
    player_y, player_x, action = (target_y + 1, target_x + 1, 8) if level == 3 else (target_y, target_x - 1, 3)
    data[0x4E22], data[0x4E23] = player_y, player_x
    struct.pack_into("<I", data, 0x4FCA, seed)
    cpu.mem_write(base, bytes(data))
    heap.clear()
    runtime["next_handle"], runtime["next_pointer"] = state["nextHandle"], state["nextPointer"]
    runtime["global_blocks"].clear()
    for block in state["globalAllocations"]:
        runtime["global_blocks"][block["handle"]] = dict(offset=block["offset"],
            length=block["length"], segment=block["segment"])
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
    runtime["next_global_handle"][0] = state["nextGlobalHandle"]
    runtime["next_global_offset"][0] = state["nextGlobalOffset"]
    runtime["next_global_segment"][0] = state["nextGlobalSegment"]
    for handle, record in records.items():
        pointer = struct.unpack_from("<H", data, handle)[0]
        heap[handle] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
    runtime["status_calls"].clear()
    random_calls = []
    def capture_random(uc, _address, _size, _user):
        sp = uc.reg_read(native["native"]["UC_X86_REG_SP"])
        bound = struct.unpack_from("<H", uc.mem_read(base + sp + 4, 2))[0]
        random_calls.append(dict(bound=bound,
            state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))
    hook = cpu.hook_add(UC_HOOK_CODE, capture_random,
        begin=segments[8]["address"] + 0x031A, end=segments[8]["address"] + 0x031A)
    menu_address = segments[26]["address"] + 0x049E if thief_item_theft else None
    menu_byte = bytes(cpu.mem_read(menu_address, 1)) if menu_address is not None else b""
    if menu_address is not None:
        cpu.mem_write(menu_address, b"\xcb")
    try:
        handler_calls, _, _ = native["invoke_with_handler_trace"](action)
    finally:
        cpu.hook_del(hook)
        if menu_address is not None:
            cpu.mem_write(menu_address, menu_byte)
    output = snapshot()
    output["nativeReturn"] = cpu.reg_read(native["native"]["UC_X86_REG_AX"])
    output["statusCalls"] = runtime["status_calls"].copy()
    output["randomCalls"] = random_calls
    output["handlerCalls"] = handler_calls
    remaining_actor = next((bytes.fromhex(item["hex"]) for item in output["allocations"]
        if item["handle"] == target_handle), None)
    output["target"] = dict(actorHandle=target_handle, species=actor[1],
        health=struct.unpack_from("<H", remaining_actor, 2)[0] if remaining_actor else 0,
        removed=remaining_actor is None,
        objectIndex=data[0x0CF2 + (target_y * 64 + target_x) * 3 + 2])
    output["globalAllocations"] = [dict(handle=handle, **block,
        hex=bytes(cpu.mem_read(block["segment"] * 16 + block["offset"], block["length"])).hex())
        for handle, block in sorted(runtime["global_blocks"].items())]
    output["nextGlobalHandle"] = runtime["next_global_handle"][0]
    output["nextGlobalOffset"] = runtime["next_global_offset"][0]
    output["nextGlobalSegment"] = runtime["next_global_segment"][0]
    if thief_item_theft:
        output["presentationShims"] = [dict(segment="10d0", offset="049e", operation="RETF",
            reason="inventory menu refresh")]
    trace = dict(level=level, seed=seed, targetSpecies=target_species, strengthBonus=0,
        damageBase=struct.unpack_from("<H", data, 0x0094)[0], action=action,
        playerPosition=[player_x, player_y], targetPosition=[target_x, target_y],
        input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle,
            length=len(record), hex=record.hex()) for handle, record in sorted(records.items())],
            nextHandle=state["nextHandle"], nextPointer=state["nextPointer"],
            globalAllocations=state["globalAllocations"], nextGlobalHandle=state["nextGlobalHandle"],
            nextGlobalOffset=state["nextGlobalOffset"], nextGlobalSegment=state["nextGlobalSegment"]), output=output)
    if thief_item_theft:
        trace["routeKind"] = "level-four-thief-item-theft"
    if actor_health is not None:
        trace["routeKind"] = "lethal-carried-loot-merge" if occupied_floor else "lethal-carried-loot"
    return trace

def replay_level_three_creeper(seed):
    original = transition["level3"]
    state = dict(original)
    state.update(dataSegment=level_three_alt["dataSegment"], allocations=level_three_alt["allocations"],
        nextHandle=level_three_alt["allocator"]["nextHandle"], nextPointer=level_three_alt["allocator"]["nextPointer"])
    transition["level3"] = state
    try:
        return replay_level(3, 95, seed)
    finally:
        transition["level3"] = original

def replay_level_three_manticore(seed):
    original = transition["level3"]
    state = dict(original)
    state.update(dataSegment=level_three_manticore["dataSegment"], allocations=level_three_manticore["allocations"],
        nextHandle=level_three_manticore["allocator"]["nextHandle"], nextPointer=level_three_manticore["allocator"]["nextPointer"])
    transition["level3"] = state
    try:
        return replay_level(3, 97, seed)
    finally:
        transition["level3"] = original

def replay_level_three_viper(seed):
    original = transition["level3"]
    state = dict(original)
    state.update(dataSegment=level_three_viper["dataSegment"], allocations=level_three_viper["allocations"],
        nextHandle=level_three_viper["allocator"]["nextHandle"], nextPointer=level_three_viper["allocator"]["nextPointer"])
    transition["level3"] = state
    try:
        return replay_level(3, 30, seed)
    finally:
        transition["level3"] = original

def replay_level_three_sleeping_target(species, seed):
    original = transition["level3"]
    state = dict(original)
    state.update(dataSegment=level_three_viper["dataSegment"], allocations=level_three_viper["allocations"],
        nextHandle=level_three_viper["allocator"]["nextHandle"], nextPointer=level_three_viper["allocator"]["nextPointer"])
    transition["level3"] = state
    try:
        return replay_level(3, species, seed)
    finally:
        transition["level3"] = original

def replay_level_three_thief(seed):
    original = transition["level3"]
    state = dict(original)
    state.update(dataSegment=level_three_alt_20261103["dataSegment"],
        allocations=level_three_alt_20261103["allocations"],
        nextHandle=level_three_alt_20261103["allocator"]["nextHandle"],
        nextPointer=level_three_alt_20261103["allocator"]["nextPointer"])
    transition["level3"] = state
    try:
        return replay_level(3, 129, seed)
    finally:
        transition["level3"] = original

def replay_level_three_alt(fixture, species, seed):
    original = transition["level3"]
    state = dict(original)
    state.update(dataSegment=fixture["dataSegment"], allocations=fixture["allocations"],
        nextHandle=fixture["allocator"]["nextHandle"], nextPointer=fixture["allocator"]["nextPointer"])
    transition["level3"] = state
    try:
        return replay_level(3, species, seed)
    finally:
        transition["level3"] = original

def replay_level_four_alt(fixture, species, seed, thief_item_theft=False, thief_item_record=None,
                          thief_coin_quantity=None, thief_coin_denomination=1):
    original = transition["level4"]
    state = dict(original)
    state.update(dataSegment=fixture["dataSegment"], allocations=fixture["allocations"],
        nextHandle=fixture["allocator"]["nextHandle"], nextPointer=fixture["allocator"]["nextPointer"])
    transition["level4"] = state
    try:
        return replay_level(4, species, seed, thief_item_theft=thief_item_theft,
                            thief_item_record=thief_item_record, thief_coin_quantity=thief_coin_quantity,
                            thief_coin_denomination=thief_coin_denomination)
    finally:
        transition["level4"] = original

def replay_level_five_alt(fixture, species, seed):
    original = transition["level5"]
    state = dict(original)
    state.update(dataSegment=fixture["dataSegment"], allocations=fixture["allocations"],
        nextHandle=fixture["allocator"]["nextHandle"], nextPointer=fixture["allocator"]["nextPointer"])
    transition["level5"] = state
    try:
        return replay_level(5, species, seed)
    finally:
        transition["level5"] = original

def replay_level8_manticore_bump(seed=0):
    state = level_seven_eight["level8Descent"]["hiddenDoorAttempt"]["state"]
    data = bytearray.fromhex(state["dataSegment"])
    records = {item["handle"]: bytes.fromhex(item["hex"]) for item in state["allocations"]}
    target = next((record, actor_handle, y, x, index) for y in range(64) for x in range(64)
        if (index := data[0x0CF2 + (y * 64 + x) * 3 + 2]) != 0
        and (map_handle := struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]) in records
        and len(records[map_handle]) >= 2
        and (actor_handle := struct.unpack_from("<H", records[map_handle])[0]) in records
        and len(record := records[actor_handle]) == 42 and record[1] == 97)
    actor, target_handle, target_y, target_x, target_index = target
    data[0x4E22], data[0x4E23] = 50, 14
    struct.pack_into("<I", data, 0x4FCA, seed)
    cpu.mem_write(base, bytes(data))
    heap.clear()
    runtime["next_handle"] = state["nextHandle"]
    runtime["next_pointer"] = state.get("nextPointer", runtime["next_pointer"])
    for handle, record in records.items():
        pointer = struct.unpack_from("<H", data, handle)[0]
        heap[handle] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
    runtime["status_calls"].clear()
    random_calls = []
    def capture_random(uc, _address, _size, _user):
        sp = uc.reg_read(native["native"]["UC_X86_REG_SP"])
        bound = struct.unpack_from("<H", uc.mem_read(base + sp + 4, 2))[0]
        random_calls.append(dict(bound=bound,
            state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))
    hook = cpu.hook_add(UC_HOOK_CODE, capture_random,
        begin=segments[8]["address"] + 0x031A, end=segments[8]["address"] + 0x031A)
    handler_calls, _, _ = native["invoke_with_handler_trace"](6)
    cpu.hook_del(hook)
    output = snapshot()
    output.update(nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), randomCalls=random_calls,
        handlerCalls=handler_calls, target=dict(actorHandle=target_handle, objectIndex=target_index,
            species=actor[1], health=struct.unpack_from("<H", next(bytes.fromhex(item["hex"])
                for item in output["allocations"] if item["handle"] == target_handle), 2)[0]))
    return dict(level=8, seed=seed, targetSpecies=97, action=6,
        playerPosition=[14, 50], targetPosition=[target_x, target_y],
        input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=record.hex())
            for handle, record in sorted(records.items())], nextHandle=state["nextHandle"],
            nextPointer=state.get("nextPointer", 0)), output=output)

def replay_level8_creature_bump(seed=0, actor_health=None, character_level=None, current_experience=None):
    state = level_seven_eight["level8Descent"]["state"]
    data = bytearray.fromhex(state["dataSegment"])
    records = {item["handle"]: bytes.fromhex(item["hex"]) for item in state["allocations"]}
    target = next((record, actor_handle, y, x, index) for y in range(64) for x in range(64)
        if (index := data[0x0CF2 + (y * 64 + x) * 3 + 2]) != 0
        and (map_handle := struct.unpack_from("<H", data, 0x4A66 + index * 2)[0]) in records
        and len(records[map_handle]) >= 2
        and (actor_handle := struct.unpack_from("<H", records[map_handle])[0]) in records
        and len(record := records[actor_handle]) == 42 and record[1] == 100)
    actor, target_handle, target_y, target_x, target_index = target
    if actor_health is not None:
        actor = bytearray(actor)
        struct.pack_into("<H", actor, 2, actor_health)
        records[target_handle] = bytes(actor)
        for handle, record in records.items():
            if handle != target_handle and len(record) in (38, 42, 50) and struct.unpack_from("<H", record, 28)[0] == handle:
                adjusted = bytearray(record)
                struct.pack_into("<I", adjusted, 14, 0xffffffff)
                records[handle] = bytes(adjusted)
    data[0x4E22], data[0x4E23] = target_y - 1, target_x
    if character_level is not None:
        struct.pack_into("<H", data, 0x4E0A, character_level)
    if current_experience is not None:
        struct.pack_into("<I", data, 0x4E0C, current_experience)
        struct.pack_into("<I", data, 0x4E10, current_experience)
    struct.pack_into("<I", data, 0x4FCA, seed)
    cpu.mem_write(base, bytes(data))
    heap.clear()
    runtime["next_handle"] = state["nextHandle"]
    runtime["next_pointer"] = state.get("nextPointer", runtime["next_pointer"])
    for handle, record in records.items():
        pointer = struct.unpack_from("<H", data, handle)[0]
        heap[handle] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
    runtime["status_calls"].clear()
    random_calls = []
    def capture_random(uc, _address, _size, _user):
        sp = uc.reg_read(native["native"]["UC_X86_REG_SP"])
        bound = struct.unpack_from("<H", uc.mem_read(base + sp + 4, 2))[0]
        random_calls.append(dict(bound=bound,
            state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))
    hook = cpu.hook_add(UC_HOOK_CODE, capture_random,
        begin=segments[8]["address"] + 0x031A, end=segments[8]["address"] + 0x031A)
    progression_checkpoints = []
    if current_experience is not None:
        def capture_level_choice(uc, _address, _size, _user):
            progression_checkpoints.append(snapshot())
            uc.emu_stop()
        choice_hook = cpu.hook_add(UC_HOOK_CODE, capture_level_choice,
            begin=segments[8]["address"] + 0x14AA, end=segments[8]["address"] + 0x14AA)
        try:
            native["invoke_with_handler_trace"](5)
        except AssertionError:
            if not progression_checkpoints:
                raise
        finally:
            cpu.hook_del(choice_hook)
        if len(progression_checkpoints) != 1:
            raise AssertionError("Native level-up did not reach its spell-choice dialog exactly once.")
        handler_calls = []
    else:
        handler_calls, _, _ = native["invoke_with_handler_trace"](5)
    cpu.hook_del(hook)
    output = snapshot()
    remaining_actor = next((bytes.fromhex(item["hex"]) for item in output["allocations"]
        if item["handle"] == target_handle), None)
    output.update(nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=runtime["status_calls"].copy(), randomCalls=random_calls,
        handlerCalls=handler_calls, target=dict(actorHandle=target_handle, objectIndex=target_index,
            species=actor[1], health=struct.unpack_from("<H", remaining_actor, 2)[0] if remaining_actor else 0,
            removed=remaining_actor is None))
    trace = dict(level=8, seed=seed, targetSpecies=100, action=5,
        playerPosition=[target_x, target_y - 1], targetPosition=[target_x, target_y],
        input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=record.hex())
            for handle, record in sorted(records.items())], nextHandle=state["nextHandle"],
            nextPointer=state.get("nextPointer", 0)), output=output)
    if progression_checkpoints:
        trace["levelUpCheckpoint"] = progression_checkpoints[0]
        checkpoint_data = bytes.fromhex(progression_checkpoints[0]["dataSegment"])
        choice = next(index for index in range(32)
                      if checkpoint_data[0x558 + index * 12 + 2] <= 1 and
                      checkpoint_data[0x55C + index * 12] == 0xFF)
        harness = native["native"]
        registers = [harness[name] for name in (
            "UC_X86_REG_AX", "UC_X86_REG_BX", "UC_X86_REG_CX", "UC_X86_REG_DX",
            "UC_X86_REG_SI", "UC_X86_REG_DI", "UC_X86_REG_BP", "UC_X86_REG_SP",
            "UC_X86_REG_CS", "UC_X86_REG_IP", "UC_X86_REG_SS", "UC_X86_REG_DS",
            "UC_X86_REG_ES", "UC_X86_REG_EFLAGS")]
        saved_registers = [cpu.reg_read(register) for register in registers]
        stack = 0xB000
        world_selector = segments[7]["address"] >> 4
        cpu.mem_write(base + stack, struct.pack("<HHH", harness["WORLD_STOP"], world_selector, choice))
        for register, value in ((harness["UC_X86_REG_CS"], segments[18]["address"] >> 4),
                                (harness["UC_X86_REG_DS"], 0xD000),
                                (harness["UC_X86_REG_SS"], 0xD000),
                                (harness["UC_X86_REG_BP"], stack + 0x800),
                                (harness["UC_X86_REG_SP"], stack)):
            cpu.reg_write(register, value)
        status_start = len(runtime["status_calls"])
        user_start = len(runtime["user_calls"])
        cpu.emu_start(segments[18]["address"], 0, count=3_000_000)
        if (cpu.reg_read(harness["UC_X86_REG_CS"]) != world_selector or
                cpu.reg_read(harness["UC_X86_REG_IP"]) != harness["WORLD_STOP"] or
                cpu.reg_read(harness["UC_X86_REG_SP"]) != stack + 6):
            raise AssertionError("Native level-up spell selection did not return normally.")
        for register, value in zip(registers, saved_registers):
            cpu.reg_write(register, value)
        cpu.reg_write(harness["UC_X86_REG_CS"], segments[8]["address"] >> 4)
        cpu.reg_write(harness["UC_X86_REG_IP"], 0x14E7)
        cpu.emu_start(segments[8]["address"] + 0x14E7, 0, count=30_000_000)
        if (cpu.reg_read(harness["UC_X86_REG_CS"]) != world_selector or
                cpu.reg_read(harness["UC_X86_REG_IP"]) != harness["WORLD_STOP"]):
            raise AssertionError("Native level-up continuation did not return from the player action.")
        trace["levelUpSelection"] = dict(choice=choice,
            statusCalls=runtime["status_calls"][status_start:],
            userCalls=runtime["user_calls"][user_start:], output=snapshot())
    if actor_health is not None:
        trace["routeKind"] = "brown-bear-lethal"
    return trace

def replay_level8_brown_bear_approach(seed=0):
    state = level_seven_eight["level8Descent"]["state"]
    data = bytearray.fromhex(state["dataSegment"])
    records = {item["handle"]: bytes.fromhex(item["hex"]) for item in state["allocations"]}
    target_handle, actor = next((handle, record) for handle, record in records.items()
        if len(record) == 42 and record[1] == 100)
    data[0x4E22], data[0x4E23] = 35, 34
    struct.pack_into("<I", data, 0x4FCA, seed)
    cpu.mem_write(base, bytes(data))
    heap.clear()
    runtime["next_handle"] = state["nextHandle"]
    runtime["next_pointer"] = state.get("nextPointer", runtime["next_pointer"])
    for handle, record in records.items():
        pointer = struct.unpack_from("<H", data, handle)[0]
        heap[handle] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
    step_actions = [5, 5, 5, 5, 5]
    step_status_calls, step_random_calls, step_snapshots, step_moved = [], [], [], []
    all_status_calls, all_random_calls = [], []
    for action in step_actions:
        before = bytes(cpu.mem_read(base, 0x10000))
        runtime["status_calls"].clear()
        draws = []
        def capture_random(uc, _address, _size, _user):
            sp = uc.reg_read(native["native"]["UC_X86_REG_SP"])
            bound = struct.unpack_from("<H", uc.mem_read(base + sp + 4, 2))[0]
            draws.append(dict(bound=bound,
                state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))
        hook = cpu.hook_add(UC_HOOK_CODE, capture_random,
            begin=segments[8]["address"] + 0x031A, end=segments[8]["address"] + 0x031A)
        handler_calls, _, _ = native["invoke_with_handler_trace"](action)
        cpu.hook_del(hook)
        after = bytes(cpu.mem_read(base, 0x10000))
        step_status_calls.append(runtime["status_calls"].copy())
        step_random_calls.append(draws)
        step_snapshots.append(snapshot())
        step_moved.append((before[0x4E23], before[0x4E22]) != (after[0x4E23], after[0x4E22]))
        all_status_calls.extend(runtime["status_calls"])
        all_random_calls.extend(draws)
    output = snapshot()
    output.update(nativeReturn=cpu.reg_read(native["native"]["UC_X86_REG_AX"]),
        statusCalls=all_status_calls, randomCalls=all_random_calls,
        stepStatusCalls=step_status_calls, stepRandomCalls=step_random_calls,
        stepMoved=step_moved, stepHandlerCalls=handler_calls,
        target=dict(actorHandle=target_handle, species=actor[1],
            health=struct.unpack_from("<H", next(bytes.fromhex(item["hex"])
                for item in output["allocations"] if item["handle"] == target_handle), 2)[0]))
    return dict(level=8, seed=seed, targetSpecies=100, routeKind="brown-bear-approach",
        actions=step_actions, playerPosition=[34, 35], targetPosition=[34, 40],
        input=dict(dataSegment=bytes(data).hex(), allocations=[dict(handle=handle, length=len(record), hex=record.hex())
            for handle, record in sorted(records.items())], nextHandle=state["nextHandle"],
            nextPointer=state.get("nextPointer", 0)), output=output,
        stepSnapshots=step_snapshots)

def replay_level_four_goblin_route(seed=None):
    state = movement["levelFourSequence"][-1]
    allocator = transition["level4"]
    data = bytearray.fromhex(state["dataSegment"])
    records = {item["handle"]: bytes.fromhex(item["hex"]) for item in state["allocations"]}
    if seed is not None:
        struct.pack_into("<I", data, 0x4FCA, seed)
    target_handle, target = next((handle, record) for handle, record in records.items()
        if len(record) in (38, 50) and record[1] == 8)
    actions = [6, 6, 6, 6, 6, 7, 7]
    cpu.mem_write(base, bytes(data))
    heap.clear()
    runtime["next_handle"], runtime["next_pointer"] = allocator["nextHandle"], allocator["nextPointer"]
    for handle, record in records.items():
        pointer = struct.unpack_from("<H", data, handle)[0]
        heap[handle] = (pointer, len(record))
        cpu.mem_write(base + pointer, record)
    runtime["global_blocks"].clear()
    for block in allocator["globalAllocations"]:
        runtime["global_blocks"][block["handle"]] = dict(offset=block["offset"],
            length=block["length"], segment=block["segment"])
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
    runtime["next_global_handle"][0] = allocator["nextGlobalHandle"]
    runtime["next_global_offset"][0] = allocator["nextGlobalOffset"]
    runtime["next_global_segment"][0] = allocator["nextGlobalSegment"]
    all_status, all_random, step_status, step_random, step_snapshots = [], [], [], [], []
    for action in actions:
        runtime["status_calls"].clear()
        draws = []
        def capture_random(uc, _address, _size, _user):
            sp = uc.reg_read(native["native"]["UC_X86_REG_SP"])
            bound = struct.unpack_from("<H", uc.mem_read(base + sp + 4, 2))[0]
            draws.append(dict(bound=bound, state=struct.unpack_from("<I", uc.mem_read(base + 0x4FCA, 4))[0]))
        hook = cpu.hook_add(UC_HOOK_CODE, capture_random,
            begin=segments[8]["address"] + 0x031A, end=segments[8]["address"] + 0x031A)
        native["invoke_with_handler_trace"](action)
        cpu.hook_del(hook)
        step_status.append(runtime["status_calls"].copy())
        step_random.append(draws)
        step_snapshots.append(snapshot())
        all_status.extend(runtime["status_calls"])
        all_random.extend(draws)
    output = snapshot()
    output["nativeReturn"] = cpu.reg_read(native["native"]["UC_X86_REG_AX"])
    output["statusCalls"] = all_status
    output["randomCalls"] = all_random
    output["stepStatusCalls"] = step_status
    output["stepRandomCalls"] = step_random
    output_target = next(bytes.fromhex(item["hex"]) for item in output["allocations"]
        if item["handle"] == target_handle)
    output_data = bytes.fromhex(output["dataSegment"])
    output["target"] = dict(actorHandle=target_handle, species=output_target[1],
        health=struct.unpack_from("<H", output_target, 2)[0],
        objectIndex=output_data[0x0CF2 + (output_target[22] * 64 + output_target[23]) * 3 + 2])
    return dict(level=4, seed=struct.unpack_from("<I", data, 0x4FCA)[0], targetSpecies=8,
        routeKind="level-four-goblin",
        strengthBonus=0, damageBase=struct.unpack_from("<H", data, 0x0094)[0], action=7,
        actions=actions, stepSnapshots=step_snapshots, playerPosition=[data[0x4E23], data[0x4E22]],
        targetPosition=[target[23], target[22]],
        input=dict(dataSegment=bytes(data).hex(), allocations=state["allocations"],
            nextHandle=allocator["nextHandle"], nextPointer=allocator["nextPointer"],
            globalAllocations=allocator["globalAllocations"], nextGlobalHandle=allocator["nextGlobalHandle"],
            nextGlobalOffset=allocator["nextGlobalOffset"], nextGlobalSegment=allocator["nextGlobalSegment"]),
        output=output)

instruction_slices = {
    "movement": (5, 0x0000, 0x03DE),
    "playerBumpAttack": (5, 0x127E, 0x0118),
    "playerHitCheck": (5, 0x1396, 0x009A),
    "playerDamage": (5, 0x1430, 145),
    "damageApplication": (5, 0x14C2, 322),
    "lethalMapObjectDamage": (5, 0x14C2, 322),
    "lethalCleanup": (5, 0x1608, 160),
    "mergeCarriedLoot": (10, 0x0572, 0x0A2),
    "appendLootItem": (10, 0x0162, 0x1C4),
    "killExperienceAward": (15, 0x51D4, 59),
    "experienceProgress": (8, 0x131E, 119),
    "experienceThreshold": (8, 0x12A2, 62),
    "levelUpChoices": (8, 0x1396, 352),
    "learnLevelUpSpell": (18, 0x0000, 225),
    "populateLevelUpChoices": (18, 0x066C, 130),
    "refreshSpellMenu": (18, 0x1E5C, 310),
    "refreshLearnedSpellCosts": (18, 0x38C8, 90),
    "removeScheduledActor": (15, 0x0000, 115),
    "mapObjectRelease": (15, 0x4F30, 212),
    "mapObjectRefresh": (15, 0x0ED4, 342),
    "invalidateActorCell": (17, 0x135C, 88),
    "freeActor": (8, 0x1FAA, 31),
    "damageImmunity": (15, 0x3E3A, 127),
    "damageMitigation": (15, 0x3F04, 208),
    "damageNarrative": (15, 0x561C, 326),
}
slices = {name: dict(segmentIndex=index, offset=offset, length=length,
    sha256=hashlib.sha256(segments[index]["original"][offset:offset + length]).hexdigest())
    for name, (index, offset, length) in instruction_slices.items()}
result = dict(sourceSha256=SOURCE_HASH, sourceMovementFixtureSha256=hashlib.sha256(movement_bytes).hexdigest(),
    sourceTransitionFixtureSha256=hashlib.sha256(transition_bytes).hexdigest(),
    sourceLevelThreeCreeperFixtureSha256=hashlib.sha256(level_three_alt_bytes).hexdigest(),
    sourceLevelThreeManticoreFixtureSha256=hashlib.sha256(level_three_manticore_bytes).hexdigest(),
    sourceLevelThreeViperFixtureSha256=hashlib.sha256(level_three_viper_bytes).hexdigest(),
    sourceLevelThreeAlt20261103FixtureSha256=hashlib.sha256(level_three_alt_20261103_bytes).hexdigest(),
    sourceLevelThreeAlt20261029FixtureSha256=hashlib.sha256(level_three_alt_20261029_bytes).hexdigest(),
    sourceLevelThreeAlt20261030FixtureSha256=hashlib.sha256(level_three_alt_20261030_bytes).hexdigest(),
    sourceLevelThreeAlt20261102FixtureSha256=hashlib.sha256(level_three_alt_20261102_bytes).hexdigest(),
    sourceLevelThreeAltCandidateFixtureSha256=hashlib.sha256(level_three_alt_candidate_bytes).hexdigest(),
    sourceLevelThreeDragonCandidateFixtureSha256=hashlib.sha256(level_three_dragon_candidate_bytes).hexdigest(),
    sourceLevelThreeSpecies53FixtureSha256=hashlib.sha256(level_three_species53_bytes).hexdigest(),
    sourceLevelFourAlt20261106FixtureSha256=hashlib.sha256(level_four_alt_20261106_bytes).hexdigest(),
    sourceLevelFourAltClockFixtureSha256=hashlib.sha256(level_four_alt_clock_bytes).hexdigest(),
    sourceLevelFourAlt20261031FixtureSha256=hashlib.sha256(level_four_alt_20261031_bytes).hexdigest(),
    sourceLevelFourAlt20261028FixtureSha256=hashlib.sha256(level_four_alt_20261028_bytes).hexdigest(),
    sourceLevelFourAlt20261024FixtureSha256=hashlib.sha256(level_four_alt_20261024_bytes).hexdigest(),
    sourceLevelFourAlt20261103FixtureSha256=hashlib.sha256(level_four_alt_20261103_bytes).hexdigest(),
    sourceLevelFiveAlt20261026FixtureSha256=hashlib.sha256(level_five_alt_20261026_bytes).hexdigest(),
    sourceLevelFiveAlt20261028FixtureSha256=hashlib.sha256(level_five_alt_20261028_bytes).hexdigest(),
    sourceLevelFiveAlt20261107FixtureSha256=hashlib.sha256(level_five_alt_20261107_bytes).hexdigest(),
    sourceLevelFiveAltClockFixtureSha256=hashlib.sha256(level_five_alt_clock_bytes).hexdigest(),
    sourceLevelFiveAlt20261101FixtureSha256=hashlib.sha256(level_five_alt_20261101_bytes).hexdigest(),
    sourceLevelFiveAlt20261104FixtureSha256=hashlib.sha256(level_five_alt_20261104_bytes).hexdigest(),
    sourceLevelEightFixtureSha256=hashlib.sha256(LEVEL_SEVEN_EIGHT.read_bytes()).hexdigest(),
    sourceLevelSixFixtureSha256=hashlib.sha256(level_six_bytes).hexdigest(),
    inputPosition=[30, 29], targetPosition=[31, 29], targetSpecies=19,
    traces=[replay(0xA2ED986C, 19), replay(0x12345678, 19),
        replay(0xA2ED986C, 31), replay(0x12345678, 31),
        replay(0, 35), replay(0x5EEDF00D, 35),
        replay(0, 53), replay(0x5EEDF00D, 53),
        replay(0, 106), replay(0x12345678, 106),
        replay(0, 83), replay(0x12345678, 83),
        replay(0, 47), replay(0x12345678, 47),
        replay(0, 12), replay(0x12345678, 12),
        replay(0, 3), replay(0x12345678, 3),
        replay(0xA2ED986C, 19, 2), replay(0xA2ED986C, 19, -2),
        replay(0xA2ED986C, 19, 32763, 3),
        replay(0xA2ED986C, 19, 0, 3)],
    conditionalBonusTraces=[replay(0xA2ED986C, 19, conditional_damage_bonus=3),
        replay(0x12345678, 19, conditional_hit_bonus=80),
        replay(0xA2ED986C, 19, 0, 1, damage_sides=4, damage_dice=2, equipped_weapon=True)],
    levelEightManticoreBump=replay_level8_manticore_bump(),
    levelEightSpecies100Bump=replay_level8_creature_bump(),
    levelEightBrownBearLethalBump=replay_level8_creature_bump(actor_health=1, character_level=29),
    levelEightBrownBearLevelUpBump=replay_level8_creature_bump(actor_health=1, character_level=1, current_experience=3),
    levelEightBrownBearApproach=replay_level8_brown_bear_approach(),
    levelSixRosterBumps=[replay_level(6, species, seed) for species in (19, 31, 35, 47, 83, 97, 106)
        for seed in (0, 0x12345678)],
    additionalLevelTraces=[replay_level(4, 29, 0), replay_level(4, 29, 0x12345678),
        replay_level(4, 30, 0), replay_level(4, 30, 0x12345678),
        replay_level(4, 83, 0), replay_level(4, 83, 0x12345678),
        replay_level(4, 115, 0), replay_level(4, 115, 0x12345678),
        replay_level(4, 97, 0), replay_level(4, 97, 0x12345678),
        replay_level(5, 19, 0, actor_health=1),
        replay_level(5, 19, 0, actor_health=1, occupied_floor=True),
        replay_level(5, 53, 0, actor_health=1, occupied_floor=True),
        replay_level(3, 19, 0xA2ED986C),
        replay_level(3, 65, 0), replay_level(3, 65, 0x12345678),
        replay_level(3, 115, 0), replay_level(3, 115, 0x12345678),
        replay_level(3, 93, 0), replay_level(3, 93, 0x12345678),
        replay_level(3, 2, 0), replay_level(3, 2, 0x12345678),
        replay_level(3, 73, 0), replay_level(3, 73, 0x12345678),
        replay_level(3, 20, 0), replay_level(3, 20, 0x12345678),
        replay_level(3, 104, 0), replay_level(3, 104, 0x12345678),
        replay_level_three_creeper(0), replay_level_three_creeper(0x12345678),
        replay_level_three_manticore(0), replay_level_three_manticore(0x12345678),
        replay_level_three_thief(0), replay_level_three_thief(0x12345678),
        *[replay_level_three_alt(level_three_alt_20261029, species, seed)
          for species in (10, 41) for seed in (0, 0x12345678)],
        *[replay_level_three_alt(level_three_manticore, 29, seed) for seed in (0, 0x12345678)],
        *[replay_level_three_alt(level_three_manticore, species, seed)
          for species in (1, 31, 83) for seed in (0, 0x12345678)],
        *[replay_level_three_alt(level_three_alt_candidate, species, seed)
          for species in (3, 106) for seed in (0, 0x12345678)],
        *[replay_level_three_alt(level_three_dragon_candidate, species, seed)
          for species in (35, 47, 101) for seed in (0, 0x12345678)],
        *[replay_level_three_alt(level_three_species53, 53, seed) for seed in (0, 0x12345678)],
        *[replay_level_three_alt(level_three_alt, 8, seed) for seed in (0, 0x12345678)],
        *[replay_level_three_alt(level_three_alt_20261102, 14, seed) for seed in (0, 0x12345678)],
        *[replay_level_three_alt(level_three_alt_20261030, 100, seed) for seed in (0, 0x12345678)],
        *[replay_level_three_alt(level_three_alt_20261029, 96, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261106, species, seed)
          for species in (1, 73, 98, 104) for seed in (0, 0x12345678)],
        replay_level_four_alt(level_four_alt_20261106, 1, 1, thief_item_theft=True),
        *[replay_level_four_alt(level_four_alt_20261103, species, seed)
          for species in (12, 19) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_clock, species, seed)
          for species in (20, 100) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_clock, 105, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261031, 54, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261031, 96, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261031, 65, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261031, 10, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261031, 129, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261024, 47, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261031, 106, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261031, 95, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261028, 93, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261028, 31, seed) for seed in (0, 0x12345678)],
        *[replay_level_four_alt(level_four_alt_20261028, 72, seed) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_20261026, species, seed)
          for species in (2, 100) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_20261028, species, seed)
          for species in (8, 105, 115) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_20261107, species, seed)
          for species in (10, 126) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_clock, 66, seed) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_20261026, species, seed)
          for species in (4, 14, 74) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_20261028, 83, seed) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_20261028, 54, seed) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_20261104, 93, seed) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_clock, 15, seed) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_20261104, 29, seed) for seed in (0, 0x12345678)],
        *[replay_level_five_alt(level_five_alt_20261028, 101, seed) for seed in (0, 0x12345678)],
        replay_level_three_viper(0), replay_level_three_viper(0x12345678),
        replay_level_three_sleeping_target(66, 0), replay_level_three_sleeping_target(66, 0x12345678),
        replay_level_three_sleeping_target(12, 0), replay_level_three_sleeping_target(12, 0x12345678),
        replay_level_three_sleeping_target(94, 0), replay_level_three_sleeping_target(94, 0x12345678),
        replay_level_three_sleeping_target(98, 0), replay_level_three_sleeping_target(98, 0x12345678),
        replay_level_three_sleeping_target(105, 0), replay_level_three_sleeping_target(105, 0x12345678),
        replay_level_four_goblin_route(), replay_level_four_goblin_route(2),
        replay_level_four_goblin_route(4)],
    instructionSlices=slices,
    limitations=["The captured level-four state covers the seven-action Goblin route with three seeds, plus hit and miss for each other species in that generated roster: Large Snake, Viper, Shadow, Dust Elemental and Manticore.",
        "These level-four traces do not cover every actor clock, alert or presentation state, or establish behavior on other generated maps.",
        "Two seeds cover hit and miss against the generated level-five Huge Ogre; two seeds cover hit and miss against its naturally created Huge Lizard from adjacent floor cells.",
        "Two seeds cover hit and miss against the naturally created Young Red Dragon; its deadline equals the post-bump clock, so the strict due-before-now scheduler gate leaves it unprocessed.",
        "The level-eight direct Manticore and Brown Bear probes use detached native generated-floor states. A separate five-action Brown Bear approach begins at the captured level-eight entry and ends at the player's native death; it does not establish a stair route or general level-eight combat. The lethal Brown Bear cleanup probe sets target health to1 and character level to29, then sets every other actor deadline to0xffffffff to isolate native hit, experience, map-object and scheduler cleanup. It does not cover a natural lethal route, level-up choices, or due actor turns after the kill. Level-five Huge Ogre, Thief and Young Green Dragon probes cover transfer to an empty floor list and two occupied-list merges for denomination-two and denomination-three loot. Those synthetic lethal probes defer other actor turns and do not cover other loot combinations or a natural lethal route. The signed Strength modifier, nonzero damage-base and conditional-bonus rows are synthetic raw-state probes; they verify their native consumers, not the gameplay paths that produce those values. The equipped-weapon trace inserts a synthetic kind-six record in player slot2 and tests a 2d4+1 native attack; it does not recover C2 equip actions or gear-derived stat production. Other target species, loot, or actor turns after their deadlines become due remain outside these traces."])
result["resultSha256"] = hashlib.sha256(json.dumps(result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
healing_fixture_path = EVIDENCE / "episode-2-generated-floor-healing-level4-kind1-subtype10-oracle.json.gz"
healing_fixture = json.loads(gzip.decompress(healing_fixture_path.read_bytes()))
healing_trace = healing_fixture["trace"]
healing_handle = healing_trace["setup"]["itemHandle"]
healing_record = next(bytes.fromhex(item["hex"]) for item in healing_trace["before"]["allocations"]
                      if item["handle"] == healing_handle)
thief_potion = replay_level_four_alt(level_four_alt_20261106, 1, 1,
                                     thief_item_theft=True, thief_item_record=healing_record)
thief_potion["routeKind"] = "level-four-thief-healing-potion-theft"
thief_potion_result = dict(sourceSha256=SOURCE_HASH,
    sourcePlayerMeleeFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    sourceItemUseFixtureSha256=hashlib.sha256(healing_fixture_path.read_bytes()).hexdigest(),
    trace=thief_potion,
    limits=["The level-four player collision uses the native factory-produced kind1/subtype10 Healing potion in slot4.",
            "Only this potion record, the captured level-four Thief record and action source are covered."])
thief_potion_result["resultSha256"] = hashlib.sha256(
    json.dumps(thief_potion_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
thief_potion_path = EVIDENCE / "episode-2-level-four-thief-healing-potion-theft-oracle.json.gz"
thief_potion_bytes = gzip.compress(json.dumps(thief_potion_result, separators=(",", ":")).encode(), mtime=0)
thief_potion_path.write_bytes(thief_potion_bytes)
scroll_fixture_path = EVIDENCE / "episode-2-generated-floor-monsters-scroll-level4-oracle.json.gz"
scroll_fixture = json.loads(gzip.decompress(scroll_fixture_path.read_bytes()))
scroll_trace = scroll_fixture["trace"]
scroll_handle = scroll_trace["setup"]["itemHandle"]
scroll_record = next(bytes.fromhex(item["hex"]) for item in scroll_trace["before"]["allocations"]
                     if item["handle"] == scroll_handle)
thief_scroll = replay_level_four_alt(level_four_alt_20261106, 1, 1,
                                     thief_item_theft=True, thief_item_record=scroll_record)
thief_scroll["routeKind"] = "level-four-thief-scroll-theft"
thief_scroll_result = dict(sourceSha256=SOURCE_HASH,
    sourcePlayerMeleeFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    sourceGeneratedScrollFixtureSha256=hashlib.sha256(scroll_fixture_path.read_bytes()).hexdigest(),
    trace=thief_scroll,
    limits=["The level-four player collision uses the native factory-produced kind2/subtype8 scroll in slot4.",
            "Only this scroll record, the captured level-four Thief record and action source are covered."])
thief_scroll_result["resultSha256"] = hashlib.sha256(
    json.dumps(thief_scroll_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
thief_scroll_path = EVIDENCE / "episode-2-level-four-thief-scroll-theft-oracle.json.gz"
thief_scroll_bytes = gzip.compress(json.dumps(thief_scroll_result, separators=(",", ":")).encode(), mtime=0)
thief_scroll_path.write_bytes(thief_scroll_bytes)
trap_potion_fixture_path = EVIDENCE / "episode-2-generated-floor-trap-potion-level3-oracle.json.gz"
trap_potion_fixture = json.loads(gzip.decompress(trap_potion_fixture_path.read_bytes()))
trap_potion_trace = trap_potion_fixture["trace"]
trap_potion_handle = trap_potion_trace["setup"]["itemHandle"]
trap_potion_record = next(bytes.fromhex(item["hex"]) for item in trap_potion_trace["before"]["allocations"]
                          if item["handle"] == trap_potion_handle)
thief_trap_potion = replay_level_four_alt(level_four_alt_20261106, 1, 1,
                                          thief_item_theft=True, thief_item_record=trap_potion_record)
thief_trap_potion["routeKind"] = "level-four-thief-trap-potion-theft"
thief_trap_potion_result = dict(sourceSha256=SOURCE_HASH,
    sourcePlayerMeleeFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    sourceGeneratedTrapPotionFixtureSha256=hashlib.sha256(trap_potion_fixture_path.read_bytes()).hexdigest(),
    trace=thief_trap_potion,
    limits=["The level-four player collision uses the native factory-produced kind1/subtype8 Trap potion in slot4.",
            "Only this Trap potion record, the captured level-four Thief record and action source are covered."])
thief_trap_potion_result["resultSha256"] = hashlib.sha256(
    json.dumps(thief_trap_potion_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
thief_trap_potion_path = EVIDENCE / "episode-2-level-four-thief-trap-potion-theft-oracle.json.gz"
thief_trap_potion_bytes = gzip.compress(json.dumps(thief_trap_potion_result, separators=(",", ":")).encode(), mtime=0)
thief_trap_potion_path.write_bytes(thief_trap_potion_bytes)
blindness_fixture_path = EVIDENCE / "episode-2-generated-floor-blindness-potion-level4-oracle.json.gz"
blindness_fixture = json.loads(gzip.decompress(blindness_fixture_path.read_bytes()))
blindness_trace = blindness_fixture["trace"]
blindness_handle = blindness_trace["setup"]["itemHandle"]
blindness_record = next(bytes.fromhex(item["hex"]) for item in blindness_trace["before"]["allocations"]
                        if item["handle"] == blindness_handle)
thief_blindness = replay_level_four_alt(level_four_alt_20261106, 1, 1,
                                        thief_item_theft=True, thief_item_record=blindness_record)
thief_blindness["routeKind"] = "level-four-thief-blindness-potion-theft"
thief_blindness_result = dict(sourceSha256=SOURCE_HASH,
    sourcePlayerMeleeFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    sourceGeneratedBlindnessPotionFixtureSha256=hashlib.sha256(blindness_fixture_path.read_bytes()).hexdigest(),
    trace=thief_blindness,
    limits=["The level-four player collision uses the native factory-produced 42-byte kind1/subtype3 Blindness potion in slot4.",
            "Only this Blindness potion record, the captured level-four Thief record and action source are covered."])
thief_blindness_result["resultSha256"] = hashlib.sha256(
    json.dumps(thief_blindness_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
thief_blindness_path = EVIDENCE / "episode-2-level-four-thief-blindness-potion-theft-oracle.json.gz"
thief_blindness_bytes = gzip.compress(json.dumps(thief_blindness_result, separators=(",", ":")).encode(), mtime=0)
thief_blindness_path.write_bytes(thief_blindness_bytes)
thief_currency = replay_level_four_alt(level_four_alt_20261106, 1, 1)
thief_currency["routeKind"] = "level-four-thief-currency-failure"
thief_currency_result = dict(sourceSha256=SOURCE_HASH,
    sourcePlayerMeleeFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    sourceLevelFourFixtureSha256=hashlib.sha256(level_four_alt_20261106_bytes).hexdigest(),
    trace=thief_currency,
    limits=["The captured level-four player purse and Thief state are used without inventory substitutions.",
            "The purse has four zero-quantity coin records, so this trace covers the native no-theft result only."])
thief_currency_result["resultSha256"] = hashlib.sha256(
    json.dumps(thief_currency_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
thief_currency_path = EVIDENCE / "episode-2-level-four-thief-currency-failure-oracle.json.gz"
thief_currency_bytes = gzip.compress(json.dumps(thief_currency_result, separators=(",", ":")).encode(), mtime=0)
thief_currency_path.write_bytes(thief_currency_bytes)
thief_currency_success = replay_level_four_alt(level_four_alt_20261106, 1, 2,
    thief_coin_quantity=10000)
if not any(call[1] == "Your purse feels lighter..." for call in
        thief_currency_success["output"]["statusCalls"]):
    raise AssertionError("The captured native seed did not reach generated-floor Thief currency theft.")
thief_currency_success["routeKind"] = "level-four-thief-currency-success"
thief_currency_success["coinDenomination"] = 1
thief_currency_additional = []
for denomination in range(2, 5):
    trace = replay_level_four_alt(level_four_alt_20261106, 1, 2,
        thief_coin_quantity=10000, thief_coin_denomination=denomination)
    if not any(call[1] == "Your purse feels lighter..." for call in trace["output"]["statusCalls"]):
        raise AssertionError(f"Native denomination {denomination} did not reach generated-floor Thief currency theft.")
    trace["routeKind"] = "level-four-thief-currency-success"
    trace["coinDenomination"] = denomination
    thief_currency_additional.append(trace)
thief_currency_success_result = dict(sourceSha256=SOURCE_HASH,
    sourcePlayerMeleeFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    sourceLevelFourFixtureSha256=hashlib.sha256(level_four_alt_20261106_bytes).hexdigest(),
    trace=thief_currency_success,
    additionalTraces=thief_currency_additional,
    limits=["Each captured denomination is replayed separately with its native quantity controlled to10000; purse structure, remaining coin records, Thief and collision source are otherwise native.",
            "These traces cover successful currency transfer for this controlled purse balance and exact level-four collision source only."])
thief_currency_success_result["resultSha256"] = hashlib.sha256(
    json.dumps(thief_currency_success_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
thief_currency_success_path = EVIDENCE / "episode-2-level-four-thief-currency-success-oracle.json.gz"
thief_currency_success_bytes = gzip.compress(json.dumps(thief_currency_success_result, separators=(",", ":")).encode(), mtime=0)
thief_currency_success_path.write_bytes(thief_currency_success_bytes)
thief_kind7_source_path = EVIDENCE / "episode-2-generated-floor-item-use-level4-oracle.json.gz"
thief_kind7_source = json.loads(gzip.decompress(thief_kind7_source_path.read_bytes()))
thief_kind7_record = next(bytes.fromhex(item["hex"]) for item in
    thief_kind7_source["trace"]["before"]["allocations"]
    if item["hex"] == "0705983a0000000083001100380c00001e0000000000")
thief_kind7 = replay_level_four_alt(level_four_alt_20261106, 1, 1,
    thief_item_theft=True, thief_item_record=thief_kind7_record)
thief_kind7["routeKind"] = "level-four-thief-kind7-item-theft"
thief_kind7_result = dict(sourceSha256=SOURCE_HASH,
    sourcePlayerMeleeFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
    sourceLevelFourFixtureSha256=hashlib.sha256(level_four_alt_20261106_bytes).hexdigest(),
    sourceItemUseFixtureSha256=hashlib.sha256(thief_kind7_source_path.read_bytes()).hexdigest(),
    trace=thief_kind7,
    limits=["The captured level-four Thief collision uses the exact captured 22-byte kind7/subtype5 record in player slot4.",
            "Other kind7 records, item kinds and Thief source states remain guarded."])
thief_kind7_result["resultSha256"] = hashlib.sha256(
    json.dumps(thief_kind7_result, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
thief_kind7_path = EVIDENCE / "episode-2-level-four-thief-kind7-item-theft-oracle.json.gz"
thief_kind7_bytes = gzip.compress(json.dumps(thief_kind7_result, separators=(",", ":")).encode(), mtime=0)
thief_kind7_path.write_bytes(thief_kind7_bytes)
print(json.dumps(dict(resultSha256=result["resultSha256"], traces=[dict(seed=hex(trace["seed"]),
    targetSpecies=trace["targetSpecies"],
    nativeReturn=trace["output"]["nativeReturn"], target=trace["output"]["target"],
    statusCalls=trace["output"]["statusCalls"], randomCalls=trace["output"]["randomCalls"])
    for trace in result["traces"]], additionalLevelTraces=[dict(level=trace["level"],
    targetSpecies=trace["targetSpecies"], nativeReturn=trace["output"]["nativeReturn"],
    target=trace["output"]["target"], statusCalls=trace["output"]["statusCalls"],
    randomCalls=trace["output"]["randomCalls"]) for trace in result["additionalLevelTraces"]],
    levelEightManticoreBump=dict(target= result["levelEightManticoreBump"]["output"]["target"], statusCalls=result["levelEightManticoreBump"]["output"]["statusCalls"], randomCalls=result["levelEightManticoreBump"]["output"]["randomCalls"]),
    levelEightSpecies100Bump=dict(target=result["levelEightSpecies100Bump"]["output"]["target"], statusCalls=result["levelEightSpecies100Bump"]["output"]["statusCalls"], randomCalls=result["levelEightSpecies100Bump"]["output"]["randomCalls"]),
    levelEightBrownBearApproach=dict(target=result["levelEightBrownBearApproach"]["output"]["target"], statusCalls=result["levelEightBrownBearApproach"]["output"]["statusCalls"], randomCalls=result["levelEightBrownBearApproach"]["output"]["randomCalls"], stepMoved=result["levelEightBrownBearApproach"]["output"]["stepMoved"]), output=str(OUTPUT),
    thiefHealingPotion=dict(path=str(thief_potion_path), sha256=hashlib.sha256(thief_potion_bytes).hexdigest(),
                            statusCalls=thief_potion["output"]["statusCalls"],
                            randomCalls=thief_potion["output"]["randomCalls"]),
    thiefScroll=dict(path=str(thief_scroll_path), sha256=hashlib.sha256(thief_scroll_bytes).hexdigest(),
                     statusCalls=thief_scroll["output"]["statusCalls"],
                     randomCalls=thief_scroll["output"]["randomCalls"])), indent=2))
