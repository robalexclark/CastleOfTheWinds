"""Capture C2 native Get outcomes for bounded level-two items and coins."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-floor-pickup-oracle.json.gz"
POTION_AMULET_OUTPUT = EVIDENCE / "episode-2-floor-potion-amulet-get-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
ENTRY_HASH = "7ca6de5d4bd905380915318a15561f9f34e1fd9bdcf6ae5c6d2724e6d3e77b11"

generated = [EVIDENCE / name for name in (
    "episode-2-new-player-oracle.json.gz", "episode-2-new-game-world-oracle.json.gz",
    "episode-2-player-movement-oracle.json.gz", "episode-2-level-transition-oracle.json.gz",
    "episode-2-level-two-entry-oracle.json.gz")]
saved = {path: path.read_bytes() for path in generated if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

assert hashlib.sha256(n["source"]).hexdigest() == SOURCE_HASH
assert n["level_two_result"]["resultSha256"] == ENTRY_HASH
cpu, heap, segments = n["cpu"], n["heap"], n["segments"]
data_base = n["DATA_BASE"]
cpu.mem_write(segments[26]["address"] + 0x049E, b"\xcb")

def native_call(segment_index, offset, arguments):
    sp = 0xE000
    cpu.mem_write(data_base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment_index]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)

def capture(name, x, y, object_index, kind, subtype, status_text, expected_return=1, overrides=None, data_overrides=None, setup=None, status_mode=0):
    before_data = bytearray(n["level_two_data"])
    for offset, value in (data_overrides or {}).items():
        before_data[offset] = value
    cpu.mem_write(data_base, bytes(before_data))
    heap.clear()
    heap.update(n["level_two_heap"])
    before_records = {}
    for allocation in n["level_two_allocations"]:
        handle, raw = allocation["handle"], bytes.fromhex(allocation["hex"])
        raw = (overrides or {}).get(handle, raw)
        pointer, length = heap[handle]
        assert len(raw) == length
        cpu.mem_write(data_base + pointer, raw)
        before_records[handle] = raw
    n["next_handle"], n["next_pointer"] = n["level_two_next_handle"], n["level_two_next_pointer"]
    setup_details = setup(before_data, before_records) if setup is not None else {}
    cpu.mem_write(data_base + 0x4E22, bytes((y, x)))
    n["user_calls"].clear()
    n["status_calls"].clear()
    sp = 0xE000
    cpu.mem_write(data_base + sp, struct.pack("<HH", 0xFFF0, 0xD000))
    for register, value in ((UC_X86_REG_CS, segments[4]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[4]["address"] + 0x0AF6, 0xDFFF0, count=2_000_000)
    assert cpu.reg_read(UC_X86_REG_IP) == 0xFFF0 and cpu.reg_read(UC_X86_REG_AX) == expected_return
    expected_statuses = [] if status_text is None else status_text if isinstance(status_text, list) else [status_text]
    assert n["status_calls"] == [[status_mode, text] for text in expected_statuses], n["status_calls"]
    after_data = bytes(cpu.mem_read(data_base, 0x10000))
    after_records = [dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())]
    before_allocations = [dict(handle=handle, length=len(raw), hex=raw.hex())
                          for handle, raw in sorted(before_records.items())]
    cell = 0x0CF4 + (y * 64 + x) * 3
    trace = dict(
        name=name,
        setup=dict(level=2, x=x, y=y, positionYX=f"{y:02x}{x:02x}", cellOffset=cell, objectIndex=object_index,
                   itemKind=kind, itemSubtype=subtype, **setup_details,
                   instructionSlice=dict(segmentIndex=4, offset=0x0AF6, length=820,
                   sha256=hashlib.sha256(segments[4]["original"][0x0AF6:0x0AF6 + 820]).hexdigest())),
        nativeReturn=cpu.reg_read(UC_X86_REG_AX),
        before=dict(dataSegment=bytes(before_data).hex(), allocations=before_allocations),
        after=dict(dataSegment=after_data.hex(), allocations=after_records),
        statusCalls=n["status_calls"].copy(),
        userCalls=n["user_calls"].copy(),
    )
    trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    return trace

def two_item_pile(before_data, before_records):
    player_handle = struct.unpack_from("<H", before_data, 0x4EF0)[0]
    player = bytearray(before_records[player_handle])
    amulet = struct.unpack_from("<H", player, 43 + 10 * 5)[0]
    player[43 + 10 * 5:43 + 11 * 5] = bytes(5)
    before_records[player_handle] = bytes(player)
    pointer, _ = heap[player_handle]
    cpu.mem_write(data_base + pointer, bytes(player))

    map_handle = struct.unpack_from("<H", before_data, 0x4A66 + 41 * 2)[0]
    root_handle = struct.unpack_from("<H", before_records[map_handle], 2)[0]
    root = bytearray(before_records[root_handle] + bytes(5))
    struct.pack_into("<HHH", root, 36, 2, 2, struct.unpack_from("<H", root, 43)[0])
    struct.pack_into("<H", root, 48, amulet)
    before_records[root_handle] = bytes(root)
    pointer, _ = heap[root_handle]
    heap[root_handle] = (pointer, len(root))
    cpu.mem_write(data_base + pointer, bytes(root))
    floor_item = before_records[struct.unpack_from("<H", root, 43)[0]]
    return dict(floorContents=[
        dict(slot=0, kind=floor_item[0], subtype=floor_item[1], recordSha256=hashlib.sha256(floor_item).hexdigest()),
        dict(slot=1, kind=5, subtype=10, recordSha256=hashlib.sha256(before_records[amulet]).hexdigest()),
    ])

traces = [
    capture("two-item-pile", 17, 21, 41, None, None, ["Enchanted Amulet of Kings", "Wand"], setup=two_item_pile),
    capture("wand", 17, 21, 41, 3, 5, "Wand"),
    capture("chain-mail", 1, 14, 40, 7, 5, "Suit of Chain Mail"),
    capture("empty-floor", 12, 20, 0, 0, 0, "Floor is Empty!", expected_return=0),
]

def custom_cloak_setup(before_data, before_records):
    n["next_handle"] = max(heap) + 2
    n["next_pointer"] = max(pointer + ((length + 15) & ~15) for pointer, length in heap.values())
    allocator = n["hook"].__globals__
    allocator["next_handle"], allocator["next_pointer"] = n["next_handle"], n["next_pointer"]
    old_item = next(handle for handle, record in before_records.items() if record[0] == 3 and record[1] == 5)
    cloak_handle = native_call(10, 0x07C0, [0x40, 2, 12, 0])
    n["next_handle"], n["next_pointer"] = allocator["next_handle"], allocator["next_pointer"]
    pointer, length = heap[cloak_handle]
    cloak = bytearray(cpu.mem_read(data_base + pointer, length))
    assert cloak[0:2] == bytes((12, 2)) and length >= 22

    map_handle = struct.unpack_from("<H", before_data, 0x4A66 + 41 * 2)[0]
    map_record = before_records[map_handle]
    root_handle = struct.unpack_from("<H", map_record, 2)[0]
    root = bytearray(before_records[root_handle])
    assert struct.unpack_from("<H", root, 36)[0] == 1 and struct.unpack_from("<H", root, 43)[0] == old_item
    struct.pack_into("<H", root, 43, cloak_handle)
    before_records[root_handle] = bytes(root)
    cpu.mem_write(data_base + heap[root_handle][0], bytes(root))

    name = b"Oracle Custom Cloak\0"
    name_handle = n["next_handle"]
    name_pointer = n["next_pointer"]
    n["next_handle"] += 2
    n["next_pointer"] += (len(name) + 15) & ~15
    allocator["next_handle"], allocator["next_pointer"] = n["next_handle"], n["next_pointer"]
    assert n["next_pointer"] <= 0x10000 and name_handle not in heap
    heap[name_handle] = (name_pointer, len(name))
    cpu.mem_write(data_base + name_handle, struct.pack("<H", name_pointer))
    cpu.mem_write(data_base + name_pointer, name)
    struct.pack_into("<H", cloak, 6, name_handle)
    cpu.mem_write(data_base + pointer, bytes(cloak))

    before_data[:] = cpu.mem_read(data_base, 0x10000)
    before_records.clear()
    before_records.update({handle: bytes(cpu.mem_read(data_base + ptr, size)) for handle, (ptr, size) in heap.items()})
    return dict(factoryArguments=[0x40, 2, 12, 0], factoryHandle=cloak_handle,
                factoryInstructionSlice=dict(segmentIndex=10, offset=0x07C0, length=615,
                    sha256=hashlib.sha256(segments[10]["original"][0x07C0:0x07C0 + 615]).hexdigest()),
                customNameHandle=name_handle, customNameText=name[:-1].decode("latin1"))

traces.append(capture("custom-cloak-get", 17, 21, 41, 12, 2, "Oracle Custom Cloak", setup=custom_cloak_setup))

def bag_expansion_overrides(without_purse=False):
    allocations = {item["handle"]: bytes.fromhex(item["hex"]) for item in n["level_two_allocations"]}
    player_handle = struct.unpack_from("<H", n["level_two_data"], 0x4EF0)[0]
    player = bytearray(allocations[player_handle])
    item_handle = struct.unpack_from("<H", player, 43 + 10 * 5)[0]
    player[43 + 10 * 5:43 + 11 * 5] = bytes(5)
    bag_handle = struct.unpack_from("<H", player, 43 + 13 * 5)[0]
    bag = bytearray(allocations[bag_handle])
    struct.pack_into("<HH", bag, 36, 1, 1)
    struct.pack_into("<H", bag, 43, item_handle)
    if without_purse:
        struct.pack_into("<H", player, 43 + 14 * 5, 0)
    return {player_handle: bytes(player), bag_handle: bytes(bag)}

def full_bag_overrides(without_purse=False):
    overrides = bag_expansion_overrides(without_purse=without_purse)
    player_handle = struct.unpack_from("<H", n["level_two_data"], 0x4EF0)[0]
    bag_handle = struct.unpack_from("<H", overrides[player_handle], 43 + 13 * 5)[0]
    bag = bytearray(overrides[bag_handle])
    bag[9] |= 0x40
    overrides[bag_handle] = bytes(bag)
    return overrides

def potion_overrides(subtype, flags):
    allocations = {item["handle"]: bytes.fromhex(item["hex"]) for item in n["level_two_allocations"]}
    map_handle = struct.unpack_from("<H", n["level_two_data"], 0x4A66 + 41 * 2)[0]
    root_handle = struct.unpack_from("<H", allocations[map_handle], 2)[0]
    item_handle = struct.unpack_from("<H", allocations[root_handle], 43)[0]
    potion = bytearray(allocations[item_handle])
    potion[:10] = bytes(10)
    potion[0], potion[1], potion[9] = 1, subtype, flags
    return {item_handle: bytes(potion)}

def scroll_overrides(subtype, flags):
    allocations = {item["handle"]: bytes.fromhex(item["hex"]) for item in n["level_two_allocations"]}
    map_handle = struct.unpack_from("<H", n["level_two_data"], 0x4A66 + 41 * 2)[0]
    root_handle = struct.unpack_from("<H", allocations[map_handle], 2)[0]
    item_handle = struct.unpack_from("<H", allocations[root_handle], 43)[0]
    scroll = bytearray(allocations[item_handle])
    scroll[:] = bytes(len(scroll))
    scroll[0], scroll[1], scroll[9], scroll[10] = 2, subtype, flags, 0x10
    return {item_handle: bytes(scroll)}

def native_item_name(item, known_potion=False, known_kind=None, spell_known=None):
    data = bytearray(n["level_two_data"])
    if known_potion or known_kind is not None:
        table = {1: 0x3D7C, 2: 0x3D8C}[1 if known_potion else known_kind]
        offset, mask = table + (item[1] >> 3), 1 << (item[1] & 7)
        data[offset] |= mask
    else:
        offset = mask = None
    if spell_known is not None:
        spell_offset = 0x55C + struct.unpack_from("<H", item, 16)[0] * 12
        data[spell_offset] = 0 if spell_known else 0xFF
    cpu.mem_write(data_base, bytes(data))
    item_offset, item_pointer, output, sp = 0xF000, 0xEFF0, 0xF100, 0xE000
    cpu.mem_write(data_base + item_offset, item)
    cpu.mem_write(data_base + item_pointer, struct.pack("<H", item_offset))
    cpu.mem_write(data_base + sp, struct.pack("<HHHHHH", 0xFFF0, 0xD000, 0, 0, output, item_pointer))
    n["user_calls"].clear()
    n["status_calls"].clear()
    cpu.reg_write(UC_X86_REG_CS, segments[12]["address"] >> 4)
    cpu.reg_write(UC_X86_REG_DS, 0xD000)
    cpu.reg_write(UC_X86_REG_SS, 0xD000)
    cpu.reg_write(UC_X86_REG_SP, sp)
    cpu.emu_start(segments[12]["address"] + 0x0808, 0xDFFF0, count=1_000_000)
    assert cpu.reg_read(UC_X86_REG_IP) == 0xFFF0
    text = bytes(cpu.mem_read(data_base + output, 160)).split(b"\0", 1)[0].decode("latin1")
    function = segments[12]["original"][0x0808:0x0808 + 1535]
    result = dict(segmentIndex=12, offset=0x0808, length=len(function), sha256=hashlib.sha256(function).hexdigest(), text=text,
                  userCalls=n["user_calls"].copy())
    if known_potion:
        result.update(knowledgeByteOffset=offset, knowledgeMask=mask)
    elif known_kind is not None:
        result.update(knowledgeByteOffset=offset, knowledgeMask=mask)
    if spell_known is not None:
        result.update(spellKnowledgeByteOffset=spell_offset, spellKnowledgeValue=data[spell_offset])
    return result

def native_item_knowledge(mode, kind, subtype, flags, initial_byte):
    tables = {1: 0x3D7C, 2: 0x3D8C, 3: 0x41F2, 4: 0x3D91}
    data = bytearray(n["level_two_data"])
    offset = tables.get(kind, -1) + (subtype >> 3)
    if kind in tables:
        data[offset] = initial_byte
    cpu.mem_write(data_base, bytes(data))
    item = bytearray(22)
    item[0], item[1], item[9] = kind, subtype, flags
    cpu.mem_write(data_base + 0xF000, bytes(item))
    cpu.mem_write(data_base + 0xE000, struct.pack("<HHHH", 0xFFF0, 0xD000, mode, 0xF000))
    for register, value in ((UC_X86_REG_CS, segments[10]["address"] >> 4),
                            (UC_X86_REG_DS, 0xD000), (UC_X86_REG_SS, 0xD000), (UC_X86_REG_SP, 0xE000)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[10]["address"] + 0x196C, 0xDFFF0, count=100_000)
    assert cpu.reg_read(UC_X86_REG_IP) == 0xFFF0
    after = bytes(cpu.mem_read(data_base, 0x10000))
    after_item = bytes(cpu.mem_read(data_base + 0xF000, len(item)))
    return dict(kind=kind, subtype=subtype, mode=mode, flags=flags,
                dataByteOffset=offset if kind in tables else None, beforeByte=initial_byte,
                afterByte=after[offset] if kind in tables else None,
                returnValue=cpu.reg_read(UC_X86_REG_AX), afterFlags=after_item[9],
                scratchRange=[0xDF00, 0x10000],
                changedDataOffsets=[index for index, (before, value) in enumerate(zip(data, after)) if index < 0xDF00 and before != value],
                changedItemOffsets=[index for index, (before, value) in enumerate(zip(item, after_item)) if before != value])

bag_trace = capture("wand-bag-expand", 17, 21, 41, 3, 5, "Wand", overrides=bag_expansion_overrides())
traces.append(capture("wand-full-bag", 17, 21, 41, 3, 5, None, overrides=full_bag_overrides()))
bag_records = {item["handle"]: bytes.fromhex(item["hex"]) for item in bag_trace["before"]["allocations"]}
bag_player = bag_records[struct.unpack_from("<H", n["level_two_data"], 0x4EF0)[0]]
bag_handle = struct.unpack_from("<H", bag_player, 43 + 13 * 5)[0]
item_handle = struct.unpack_from("<H", bag_records[bag_handle], 43)[0]
item_name_cases = []
knowledge_function = segments[10]["original"][0x196C:0x19FD]
for kind, subtype_count, flag_values in ((1, 43, (0, 1, 3, 5, 7)), (5, 11, range(8)),
                                         (13, 7, range(8)), (14, 10, range(8)), (15, 6, range(8))):
    for subtype in range(subtype_count):
        for flags in flag_values:
            item = bytearray(22)
            item[0], item[1], item[9] = kind, subtype, flags
            probe = native_item_name(bytes(item))
            item_name_cases.append(dict(kind=kind, subtype=subtype, flags=flags, managedSupported=True,
                                         itemHex=bytes(item).hex(), **probe))
for subtype in range(43):
    item = bytearray(22)
    item[0], item[1] = 1, subtype
    probe = native_item_name(bytes(item), known_potion=True)
    item_name_cases.append(dict(kind=1, subtype=subtype, flags=0, managedSupported=True,
                                itemHex=bytes(item).hex(), **probe))
for subtype in (0, *range(2, 39)):
    for flags, known in ((1, False), (0, True), (0, False)):
        item = bytearray(22)
        item[0], item[1], item[9] = 2, subtype, flags
        probe = native_item_name(bytes(item), known_kind=2 if known else None)
        item_name_cases.append(dict(kind=2, subtype=subtype, flags=flags, managedSupported=flags != 0 or known,
                                    itemHex=bytes(item).hex(), **probe))
for spell in range(36):
    for flags, spell_known in ((1, None), (0, True), (0, False)):
        item = bytearray(22)
        item[0], item[1], item[9] = 2, 1, flags
        struct.pack_into("<H", item, 16, spell)
        probe = native_item_name(bytes(item), spell_known=spell_known)
        item_name_cases.append(dict(kind=2, subtype=1, flags=flags,
                                    managedSupported=bool(flags & 1) or spell_known is True,
                                    itemHex=bytes(item).hex(), **probe))
for spell in range(36, 40):
    item = bytearray(22)
    item[0], item[1], item[9] = 2, 1, 1
    struct.pack_into("<H", item, 16, spell)
    item_name_cases.append(dict(kind=2, subtype=1, flags=1, managedSupported=False,
                                itemHex=bytes(item).hex(), **native_item_name(bytes(item))))
for item_name_case in item_name_cases:
    if not item_name_case["managedSupported"]:
        item_name_case["nativeFallback"] = item_name_case["text"]
bag_trace["itemNameCases"] = item_name_cases
bag_trace["discoveryInstructionSlice"] = dict(segmentIndex=10, offset=0x196C, length=len(knowledge_function),
                                               sha256=hashlib.sha256(knowledge_function).hexdigest())
knowledge_cases = []
for kind in range(1, 5):
    for subtype in range(256):
        for mode in range(4):
            initial_byte = (subtype * 37 + kind * 19 + mode * 11) & 0xFF
            knowledge_cases.append(native_item_knowledge(mode, kind, subtype, (subtype + mode) & 0xFE, initial_byte))
for kind in (0, 5, 255):
    for subtype in (0, 255):
        for mode in range(4):
            knowledge_cases.append(native_item_knowledge(mode, kind, subtype, 0x82, 0))
bag_trace["knowledgeCases"] = knowledge_cases
bag_trace["resultSha256"] = hashlib.sha256(json.dumps(
    {key: value for key, value in bag_trace.items() if key != "resultSha256"},
    sort_keys=True, separators=(",", ":")).encode()).hexdigest()
traces.append(bag_trace)
traces.append(capture("potion-get", 17, 21, 41, 1, 2, "Elixir of Heal Minor Wounds",
                      overrides=potion_overrides(2, 1)))
traces.append(capture("potion-known-get", 17, 21, 41, 1, 2, "Elixir of Heal Minor Wounds",
                      overrides=potion_overrides(2, 0), data_overrides={0x3D7C: 1 << 2}))
traces.append(capture("potion-unknown-get", 17, 21, 41, 1, 2, "A Potion",
                      overrides=potion_overrides(2, 0)))
traces.append(capture("scroll-identified-get", 17, 21, 41, 2, 14, "Scroll of Cold Bolt",
                      overrides=scroll_overrides(14, 1)))
traces.append(capture("scroll-identified-get-bag-expand", 17, 21, 41, 2, 14, "Scroll of Cold Bolt",
                      overrides={**scroll_overrides(14, 1), **bag_expansion_overrides()}))
traces.append(capture("scroll-known-get", 17, 21, 41, 2, 14, "Scroll of Cold Bolt",
                      overrides=scroll_overrides(14, 0), data_overrides={0x3D8D: 1 << 6}))
traces.append(capture("scroll-unknown-get", 17, 21, 41, 2, 14, "A Scroll",
                      overrides=scroll_overrides(14, 0)))

def named_item_overrides(kind, subtype, flags):
    allocations = {item["handle"]: bytes.fromhex(item["hex"]) for item in n["level_two_allocations"]}
    map_handle = struct.unpack_from("<H", n["level_two_data"], 0x4A66 + 41 * 2)[0]
    root_handle = struct.unpack_from("<H", allocations[map_handle], 2)[0]
    item_handle = struct.unpack_from("<H", allocations[root_handle], 43)[0]
    item = bytearray(len(allocations[item_handle]))
    item[0], item[1], item[9] = kind, subtype, flags
    return {item_handle: bytes(item)}

for name, kind, subtype, flags, text in (
        ("wand", 3, 5, 0, "Wand"), ("staff", 4, 1, 0, "Staff"),
        ("amulet", 5, 10, 0, "An Amulet"), ("cloak", 12, 2, 0, "A Cloak"),
        ("ring", 13, 1, 0, "A Ring"), ("boots", 14, 1, 0, "Boots"),
        ("belt", 15, 1, 0, "2 Slot Belt")):
    traces.append(capture(f"named-{name}-get", 17, 21, 41, kind, subtype, text,
                          overrides=named_item_overrides(kind, subtype, flags)))
for subtype in range(7, 17):
    traces.append(capture(f"named-staff-{subtype}-get", 17, 21, 41, 4, subtype, "Staff",
                          overrides=named_item_overrides(4, subtype, 0)))
traces.append(capture("two-staff-amulet-pile", 17, 21, 41, None, None,
                      ["Enchanted Amulet of Kings", "Staff"],
                      overrides=named_item_overrides(4, 7, 0), setup=two_item_pile))

def currency_overrides(denomination, quantity, without_purse=False, without_bag=False):
    allocations = {item["handle"]: bytes.fromhex(item["hex"]) for item in n["level_two_allocations"]}
    map_handle = struct.unpack_from("<H", n["level_two_data"], 0x4A66 + 41 * 2)[0]
    root_handle = struct.unpack_from("<H", allocations[map_handle], 2)[0]
    coin_handle = struct.unpack_from("<H", allocations[root_handle], 43)[0]
    coin = bytearray(allocations[coin_handle])
    coin[:] = bytes(len(coin))
    coin[0], coin[1], coin[9], coin[10] = 18, denomination, 9, 0x10
    struct.pack_into("<I", coin, 18, quantity)
    overrides = {coin_handle: bytes(coin)}
    if without_purse or without_bag:
        player_handle = struct.unpack_from("<H", n["level_two_data"], 0x4EF0)[0]
        player = bytearray(allocations[player_handle])
        if without_purse:
            struct.pack_into("<H", player, 43 + 14 * 5, 0)
        if without_bag:
            struct.pack_into("<H", player, 43 + 13 * 5, 0)
        overrides[player_handle] = bytes(player)
    return overrides

def currency_name(denomination, quantity):
    names = {1: "Copper", 2: "Silver", 3: "Gold", 4: "Platinum"}
    return f"{quantity} piece{'s' if quantity != 1 else ''} of {names[denomination]}"

for denomination in range(1, 5):
    for quantity in (1, 7):
        name = currency_name(denomination, quantity)
        traces.append(capture(f"coin-{denomination}-{quantity}", 17, 21, 41, 18, denomination, name,
                              overrides=currency_overrides(denomination, quantity)))

traces.append(capture("coin-no-purse", 17, 21, 41, 18, 1,
                      ["You have no purse!", currency_name(1, 7)],
                      overrides=currency_overrides(1, 7, without_purse=True)))
traces.append(capture("coin-no-purse-bag-expand", 17, 21, 41, 18, 1,
                      ["You have no purse!", currency_name(1, 7)],
                      overrides={**currency_overrides(1, 7, without_purse=True),
                                 **bag_expansion_overrides(without_purse=True)}))
full_coin_overrides = full_bag_overrides(without_purse=True)
coin_overrides = currency_overrides(1, 7, without_purse=True)
player_handle = struct.unpack_from("<H", n["level_two_data"], 0x4EF0)[0]
full_coin_overrides.update({handle: raw for handle, raw in coin_overrides.items() if handle != player_handle})
traces.append(capture("coin-no-purse-full-bag", 17, 21, 41, 18, 1, ["You have no purse!"],
                      overrides=full_coin_overrides))
traces.append(capture("coin-player-capacity", 17, 21, 41, 18, 1, ["It's too heavy for you"],
                      overrides=currency_overrides(1, 100000), status_mode=1))
traces.append(capture("coin-purse-capacity", 17, 21, 41, 18, 1, ["It's too heavy for your Purse"],
                      overrides=currency_overrides(1, 0x7fffffff), status_mode=1))
traces.append(capture("coin-purse-no-bag", 17, 21, 41, 18, 1, currency_name(1, 7),
                      overrides=currency_overrides(1, 7, without_bag=True)))
traces.append(capture("coin-no-purse-no-bag", 17, 21, 41, 18, 1,
                      ["You have no purse!", "You have no pack!"],
                      overrides=currency_overrides(1, 7, without_purse=True, without_bag=True)))
# Hold the floor and inventory constant while varying only the dungeon level.
currency_cases = [trace for trace in traces if trace["name"].startswith("coin-")]
for quantity, text, mode in ((7, currency_name(1, 7), 0), (100000, "It's too heavy for you", 1),
                             (0x7fffffff, "It's too heavy for your Purse", 1)):
    for missing_bag in (True, False):
        coins = currency_overrides(1, quantity, without_bag=missing_bag)
        if not missing_bag:
            coins.update(full_bag_overrides())
        currency_cases.append(capture("purse", 17, 21, 41, 18, 1, text, overrides=coins, status_mode=mode))

for case in currency_cases:
    coins = {item["handle"]: bytes.fromhex(item["hex"]) for item in case["before"]["allocations"]}
    messages = [text for _, text in case["statusCalls"]]
    expected = bytearray.fromhex(case["after"]["dataSegment"])
    for level in range(6, 28):
        actual = capture(case["name"], 17, 21, 41, 18, case["setup"]["itemSubtype"], messages,
                         overrides=coins, status_mode=case["statusCalls"][0][0], data_overrides={0x96: level})["after"]
        expected[0x96] = level
        data = bytes.fromhex(actual["dataSegment"])
        assert data[:0xDDB2] == expected[:0xDDB2] and data[0xE004:] == expected[0xE004:]
        assert actual["allocations"] == case["after"]["allocations"]

digest = hashlib.sha256()
for trace in traces:
    digest.update(bytes.fromhex(trace["resultSha256"]))
result = dict(sourceSha256=SOURCE_HASH, entryResultSha256=ENTRY_HASH,
              presentationShims=[dict(segment="10d0", offset="049e", operation="RETF", reason="inventory menu refresh")],
              traces=traces, resultSha256=digest.hexdigest())
OUTPUT.write_bytes(gzip.compress((json.dumps(result, indent=2) + "\n").encode("utf-8"), mtime=0))
trace = capture("two-potion-amulet-pile", 17, 21, 41, None, None,
    ["Enchanted Amulet of Kings", "Elixir of Heal Minor Wounds"],
    overrides=potion_overrides(2, 1), setup=two_item_pile)
potion_amulet = dict(sourceSha256=SOURCE_HASH,
    baseFixtureSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(), trace=trace)
potion_amulet["resultSha256"] = hashlib.sha256(
    json.dumps(potion_amulet, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
POTION_AMULET_OUTPUT.write_bytes(gzip.compress(json.dumps(potion_amulet, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(resultSha256=result["resultSha256"], traces=[
    dict(name=trace["name"], texts=trace["statusCalls"], beforeRecords=len(trace["before"]["allocations"]),
         afterRecords=len(trace["after"]["allocations"]), resultSha256=trace["resultSha256"]) for trace in traces],
    output=str(OUTPUT), potionAmuletSha256=hashlib.sha256(POTION_AMULET_OUTPUT.read_bytes()).hexdigest(),
    potionAmuletOutput=str(POTION_AMULET_OUTPUT)), indent=2))
