"""Capture one native C2 generated-floor consumable use on levels three through five."""
import contextlib
import argparse
import gzip
import hashlib
import io
import json
import runpy
import struct
import sys
from pathlib import Path

from unicorn.x86_const import (UC_X86_REG_AX, UC_X86_REG_CS, UC_X86_REG_DS,
                               UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS)

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
parser = argparse.ArgumentParser()
parser.add_argument("--level", type=int, choices=(3, 4, 5), default=3)
parser.add_argument("--item", choices=("water", "minor-healing", "healing", "mana", "neutralize-poison", "attribute-change", "restore-attribute", "map-quadrant", "map-level", "spell-learning-book", "object-potion", "object-scroll", "trap-potion", "trap-scroll", "monsters-potion", "monsters-scroll", "levitation-potion", "levitation-scroll", "shield-scroll", "blindness-potion", "true-sight-potion", "invisibility-potion", "speed-potion", "resist-fire-potion", "resistance-potion"), default="water")
parser.add_argument("--kind", type=int, choices=(1, 2))
parser.add_argument("--subtype", type=int)
parser.add_argument("--health", type=int, default=8)
parser.add_argument("--maximum-health", type=int, default=10)
parser.add_argument("--mana", type=int, default=0)
parser.add_argument("--maximum-mana", type=int, default=5)
parser.add_argument("--repeat-active", action="store_true",
                    help="use a second supported status potion while its native timed effect is active")
parser.add_argument("--repeat-active-twice", action="store_true",
                    help="capture a third use after the first two status potions")
parser.add_argument("--repeat-active-thrice", action="store_true",
                    help="capture a fourth Shield scroll use after the first three")
parser.add_argument("--repeat-active-four-times", action="store_true",
                    help="capture a fifth Shield scroll use after the first four")
parser.add_argument("--repeat-active-five-times", action="store_true",
                    help="capture a sixth Shield scroll use after the first five")
parser.add_argument("--calendar-hour", type=int, choices=range(10),
                    help="controlled C2 calendar hour for a Shield-scroll repeat trace")
parser.add_argument("--actorful", action="store_true",
                    help="use a captured level-three through level-five actorful source for a supported item")
parser.add_argument("--active-loss", action="store_true",
                    help="apply native Modifier4 -5 before an actorful Restore Attribute potion")
parser.add_argument("--modifier2-loss", action="store_true",
                    help="apply native Modifier2 -5 before an actorful Restore Attribute potion")
parser.add_argument("--combined-loss", action="store_true",
                    help="apply native Modifier4 -3 and Modifier2 -2 before an actorful Restore Attribute potion")
args = parser.parse_args()
if args.actorful and (args.level not in (3, 4, 5) or args.item not in ("healing", "mana", "neutralize-poison", "attribute-change", "restore-attribute", "map-quadrant", "map-level", "spell-learning-book", "levitation-potion", "levitation-scroll", "monsters-potion", "monsters-scroll", "object-potion", "object-scroll", "trap-potion", "trap-scroll", "shield-scroll", "resistance-potion", "invisibility-potion", "true-sight-potion", "blindness-potion", "speed-potion") or args.repeat_active and args.item not in ("levitation-potion", "shield-scroll", "resistance-potion", "invisibility-potion", "true-sight-potion", "blindness-potion", "speed-potion") or args.repeat_active_twice and args.item not in ("shield-scroll", "speed-potion") or args.repeat_active_thrice and args.item != "shield-scroll" or args.repeat_active_four_times and args.item != "shield-scroll" or args.repeat_active_five_times and args.item != "shield-scroll"):
    parser.error("--actorful requires a captured level-three through level-five healing, mana, poison-cure, attribute-change, Restore Attribute, map scroll, Shield scroll, Levitation, Blindness, True Sight, Invisibility, Speed, resistance, Detect Objects/Detect Traps potion or scroll, or Detect Monsters potion/scroll case")
loss_modes = sum((args.active_loss, args.modifier2_loss, args.combined_loss))
if loss_modes > 1 or loss_modes and (not args.actorful or args.item != "restore-attribute"):
    parser.error("attribute-loss preparation is supported once per actorful Restore Attribute potion")
if args.repeat_active_twice and (args.item not in ("resistance-potion", "speed-potion", "shield-scroll") or args.item == "resistance-potion" and not args.subtype):
    parser.error("--repeat-active-twice is captured only for resistance, Speed or Shield scrolls")
if (args.repeat_active_thrice or args.repeat_active_four_times or args.repeat_active_five_times) and args.item != "shield-scroll":
    parser.error("--repeat-active-thrice/four/five-times are captured only for Shield scrolls")
if args.repeat_active_five_times:
    args.repeat_active_four_times = True
if args.repeat_active_four_times:
    args.repeat_active_thrice = True
if args.repeat_active_thrice:
    args.repeat_active_twice = True
if args.repeat_active_twice:
    args.repeat_active = True
if args.calendar_hour is not None and not (args.item == "shield-scroll" and args.repeat_active):
    parser.error("--calendar-hour is supported only for repeated Shield scroll use")
if args.repeat_active and args.item not in ("levitation-potion", "blindness-potion", "invisibility-potion", "true-sight-potion", "resistance-potion", "shield-scroll", "speed-potion"):
    parser.error("--repeat-active is recovered only for Blindness, Invisibility, True Sight, resistance potions and Shield scrolls")
if args.item == "healing" and (args.kind, args.subtype) not in {
        (1, 2), (1, 10), (1, 16), (1, 27), (2, 5), (2, 31)}:
    parser.error("healing requires one recovered native kind/subtype pair")
if args.item == "mana" and args.subtype not in (12, 17, 28):
    parser.error("mana requires a recovered native subtype 12, 17 or 28")
if args.item == "neutralize-poison" and (args.kind, args.subtype) not in {(1, 11), (2, 15)}:
    parser.error("neutralize-poison requires potion (kind1/subtype11) or scroll (kind2/subtype15)")
if args.item == "attribute-change" and (args.kind, args.subtype) not in {(1, subtype) for subtype in range(34, 42)}:
    parser.error("attribute-change requires potion kind1 subtype34 through41")
if args.item == "restore-attribute" and (args.kind, args.subtype) not in {(1, subtype) for subtype in range(23, 27)}:
    parser.error("restore-attribute requires potion kind1 subtype23 through26")
if args.item == "map-quadrant" and (args.kind, args.subtype) != (2, 18):
    parser.error("map-quadrant requires scroll kind2 subtype18")
if args.item == "map-level" and (args.kind, args.subtype) != (2, 38):
    parser.error("map-level requires scroll kind2 subtype38")
if args.item == "spell-learning-book" and (args.kind, args.subtype) != (2, 1):
    parser.error("spell-learning-book requires book kind2 subtype1")
if args.item == "object-potion" and (args.kind, args.subtype) != (1, 5):
    parser.error("object-potion requires potion kind1 subtype5")
if args.item == "object-scroll" and (args.kind, args.subtype) != (2, 7):
    parser.error("object-scroll requires scroll kind2 subtype7")
if args.item == "trap-potion" and (args.kind, args.subtype) != (1, 8):
    parser.error("trap-potion requires potion kind1 subtype8")
if args.item == "trap-scroll" and (args.kind, args.subtype) != (2, 9):
    parser.error("trap-scroll requires scroll kind2 subtype9")
if args.item == "monsters-potion" and (args.kind, args.subtype) != (1, 4):
    parser.error("monsters-potion requires potion kind1 subtype4")
if args.item == "monsters-scroll" and (args.kind, args.subtype) != (2, 8):
    parser.error("monsters-scroll requires scroll kind2 subtype8")
if args.item == "levitation-potion" and (args.kind, args.subtype) != (1, 1):
    parser.error("levitation-potion requires potion kind1 subtype1")
if args.item == "levitation-scroll" and (args.kind, args.subtype) != (2, 11):
    parser.error("levitation-scroll requires scroll kind2 subtype11")
if args.item == "shield-scroll" and (args.kind, args.subtype) != (2, 4):
    parser.error("shield-scroll requires scroll kind2 subtype4")
if args.item == "blindness-potion" and (args.kind, args.subtype) != (1, 3):
    parser.error("blindness-potion requires potion kind1 subtype3")
if args.item == "true-sight-potion" and (args.kind, args.subtype) != (1, 9):
    parser.error("true-sight-potion requires potion kind1 subtype9")
if args.item == "invisibility-potion" and (args.kind, args.subtype) != (1, 13):
    parser.error("invisibility-potion requires potion kind1 subtype13")
if args.item == "speed-potion" and (args.kind, args.subtype) != (1, 15):
    parser.error("speed-potion requires potion kind1 subtype15")
if args.item == "resist-fire-potion" and (args.kind, args.subtype) != (1, 18):
    parser.error("resist-fire-potion requires potion kind1 subtype18")
if args.item == "resistance-potion" and (args.kind != 1 or args.subtype not in range(18, 23)):
    parser.error("resistance-potion requires potion kind1 subtype18 through22")
if args.item in ("water", "minor-healing") and (args.kind is not None or args.subtype is not None):
    parser.error("--kind/--subtype are used only with healing and mana")
if args.item != "healing" and (args.health != 8 or args.maximum_health != 10):
    parser.error("health arguments are only used with --item healing")
if args.item != "mana" and (args.mana != 0 or args.maximum_mana != 5):
    parser.error("mana arguments are only used with --item mana")
if not -32768 <= args.mana <= args.maximum_mana <= 32767:
    parser.error("mana must be a valid signed C2 pair")
if not 0 <= args.health <= args.maximum_health <= 32767:
    parser.error("healing health must be a valid nonnegative signed C2 health pair")
health_suffix = "" if (args.health, args.maximum_health) == (8, 10) else f"-health{args.health}-max{args.maximum_health}"
if args.actorful and args.item == "neutralize-poison":
    output_name = f"episode-2-generated-floor-actorful-neutralize-poison-poisoned-level{args.level}-kind{args.kind}-subtype{args.subtype}-oracle.json.gz"
elif args.actorful and args.item == "attribute-change":
    output_name = f"episode-2-generated-floor-actorful-attribute-change-level{args.level}-subtype{args.subtype}-oracle.json.gz"
elif args.actorful and args.item == "restore-attribute":
    suffix = "-active-loss" if args.active_loss else "-active-modifier2-loss" if args.modifier2_loss else "-active-combined-loss" if args.combined_loss else ""
    output_name = f"episode-2-generated-floor-actorful-restore-attribute{suffix}-level{args.level}-subtype{args.subtype}-oracle.json.gz"
elif args.actorful and args.item in ("map-quadrant", "map-level"):
    output_name = f"episode-2-generated-floor-actorful-{args.item}-level{args.level}-oracle.json.gz"
elif args.actorful and args.item == "spell-learning-book":
    output_name = f"episode-2-generated-floor-actorful-spell-learning-book-level{args.level}-oracle.json.gz"
elif args.actorful and args.item == "levitation-potion":
    suffix = "-repeat-active" if args.repeat_active else ""
    output_name = f"episode-2-generated-floor-actorful-levitation-potion-level{args.level}{suffix}-oracle.json.gz"
elif args.actorful and args.item == "levitation-scroll":
    output_name = f"episode-2-generated-floor-actorful-levitation-scroll-level{args.level}-oracle.json.gz"
elif args.actorful and args.item == "monsters-potion":
    output_name = f"episode-2-generated-floor-actorful-monsters-potion-level{args.level}-oracle.json.gz"
elif args.actorful and args.item == "monsters-scroll":
    output_name = f"episode-2-generated-floor-actorful-monsters-scroll-level{args.level}-oracle.json.gz"
elif args.actorful and args.item == "resistance-potion":
    suffix = "-repeat-active" if args.repeat_active else ""
    output_name = f"episode-2-generated-floor-actorful-resistance-potion-level{args.level}-subtype{args.subtype}{suffix}-oracle.json.gz"
elif args.actorful and args.item == "object-potion":
    output_name = f"episode-2-generated-floor-actorful-object-potion-level{args.level}-oracle.json.gz"
elif args.actorful and args.item == "object-scroll":
    output_name = f"episode-2-generated-floor-actorful-object-scroll-level{args.level}-oracle.json.gz"
elif args.actorful and args.item == "trap-potion":
    output_name = f"episode-2-generated-floor-actorful-trap-potion-level{args.level}-oracle.json.gz"
elif args.actorful and args.item == "trap-scroll":
    output_name = f"episode-2-generated-floor-actorful-trap-scroll-level{args.level}-oracle.json.gz"
elif args.actorful and args.item == "invisibility-potion":
    suffix = "-repeat-active" if args.repeat_active else ""
    output_name = f"episode-2-generated-floor-actorful-invisibility-potion-level{args.level}{suffix}-oracle.json.gz"
elif args.actorful and args.item == "true-sight-potion":
    suffix = "-repeat-active" if args.repeat_active else ""
    output_name = f"episode-2-generated-floor-actorful-true-sight-potion-level{args.level}{suffix}-oracle.json.gz"
elif args.actorful and args.item == "blindness-potion":
    suffix = "-repeat-active" if args.repeat_active else ""
    output_name = f"episode-2-generated-floor-actorful-blindness-potion-level{args.level}{suffix}-oracle.json.gz"
elif args.actorful and args.item == "speed-potion":
    suffix = "-repeat-active-twice" if args.repeat_active_twice else "-repeat-active" if args.repeat_active else ""
    output_name = f"episode-2-generated-floor-actorful-speed-potion-level{args.level}{suffix}-oracle.json.gz"
elif args.actorful and args.item == "shield-scroll":
    suffix = "-repeat-active-five-times" if args.repeat_active_five_times else "-repeat-active-four-times" if args.repeat_active_four_times else "-repeat-active-thrice" if args.repeat_active_thrice else "-repeat-active-twice" if args.repeat_active_twice else "-repeat-active" if args.repeat_active else ""
    output_name = f"episode-2-generated-floor-actorful-shield-scroll-level{args.level}{suffix}-oracle.json.gz"
elif args.actorful:
    output_name = (f"episode-2-generated-floor-actorful-healing-level{args.level}-oracle.json.gz"
                   if args.item == "healing" and (args.kind, args.subtype) == (1, 2) else
                   f"episode-2-generated-floor-actorful-{args.item}-level{args.level}-subtype{args.subtype}-oracle.json.gz"
                   if args.item == "mana" else
                   f"episode-2-generated-floor-actorful-healing-level{args.level}-kind{args.kind}-subtype{args.subtype}-oracle.json.gz")
elif args.item == "water":
    output_name = "episode-2-generated-floor-item-use-oracle.json.gz" if args.level == 3 else f"episode-2-generated-floor-item-use-level{args.level}-oracle.json.gz"
elif args.repeat_active_twice:
    output_name = f"episode-2-generated-floor-resistance-potion-level{args.level}-subtype{args.subtype}-repeat-active-twice-oracle.json.gz"
elif args.repeat_active and args.item == "resistance-potion":
    output_name = f"episode-2-generated-floor-resistance-potion-level{args.level}-subtype{args.subtype}-repeat-active-oracle.json.gz"
elif args.repeat_active and args.item == "shield-scroll" and args.calendar_hour is not None:
    output_name = f"episode-2-generated-floor-shield-scroll-level{args.level}-repeat-active-hour{args.calendar_hour}-oracle.json.gz"
if args.actorful:
    pass
elif args.repeat_active:
    output_name = f"episode-2-generated-floor-{args.item}-level{args.level}-repeat-active-oracle.json.gz"
elif args.item in ("map-quadrant", "map-level", "object-potion", "object-scroll", "trap-potion", "trap-scroll", "monsters-potion", "monsters-scroll", "levitation-potion", "levitation-scroll", "shield-scroll", "blindness-potion", "true-sight-potion", "invisibility-potion", "resist-fire-potion"):
    output_name = f"episode-2-generated-floor-{args.item}-level{args.level}-oracle.json.gz"
elif args.item == "resistance-potion":
    output_name = f"episode-2-generated-floor-resistance-potion-level{args.level}-subtype{args.subtype}-oracle.json.gz"
elif args.item == "healing":
    output_name = f"episode-2-generated-floor-healing-level{args.level}-kind{args.kind}-subtype{args.subtype}{health_suffix}-oracle.json.gz"
elif args.item == "restore-attribute":
    output_name = f"episode-2-generated-floor-restore-attribute-level{args.level}-subtype{args.subtype}-oracle.json.gz"
elif args.item == "attribute-change":
    output_name = f"episode-2-generated-floor-attribute-change-level{args.level}-subtype{args.subtype}-oracle.json.gz"
elif args.item == "neutralize-poison":
    output_name = f"episode-2-generated-floor-neutralize-poison-level{args.level}-kind{args.kind}-subtype{args.subtype}-oracle.json.gz"
elif args.item == "mana":
    output_name = f"episode-2-generated-floor-mana-level{args.level}-subtype{args.subtype}-mana{args.mana}-max{args.maximum_mana}-oracle.json.gz"
elif args.item == "spell-learning-book":
    output_name = f"episode-2-generated-floor-spell-learning-book-level{args.level}-oracle.json.gz"
else:
    output_name = f"episode-2-generated-floor-minor-healing-level{args.level}-oracle.json.gz"
OUTPUT = EVIDENCE / output_name
TEMP_GENERATOR = Path(f"/tmp/episode-2-generated-floor-{args.item}-level{args.level}.json.gz")

sys.argv = ["check_episode_two_generated_level_generator.py", "--level", str(args.level),
            "--output", str(TEMP_GENERATOR)]
try:
    with contextlib.redirect_stdout(io.StringIO()):
        generated = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_generator.py"))
finally:
    TEMP_GENERATOR.unlink(missing_ok=True)

cpu, heap, data_base, segments = (generated[key] for key in ("cpu", "heap", "base", "segments"))
native = generated["native"]
native_globals = generated["native_globals"]
actorful_source = None
actorful_source_trace = None
if args.actorful:
    if args.item == "neutralize-poison":
        actorful_path = EVIDENCE / "episode-2-generated-kind13-poison-gas-oracle.json.gz"
        actorful_key = {3: "actorfulTrace", 4: "actorfulLevel4Trace", 5: "actorfulLevel5Trace"}[args.level]
    elif args.level == 5:
        actorful_path = EVIDENCE / "episode-2-generated-kind12-trap-oracle.json.gz"
        actorful_key = "actorfulLevel5Trace"
    else:
        actorful_path = EVIDENCE / "episode-2-generated-time-effect-traps-oracle.json.gz"
    with gzip.open(actorful_path, "rt") as source:
        actorful_root = json.load(source)
    if args.item == "neutralize-poison":
        actorful_source = actorful_root[actorful_key]
        actorful_source_trace = f"{actorful_key}:after"
        source_data = actorful_source["dataSegment"]
        source_allocations = actorful_source["allocations"]
        source_global_allocations = actorful_source["globalAllocations"]
        next_handle, next_pointer = actorful_source["nextHandle"], actorful_source["nextPointer"]
        next_global_handle = actorful_source["nextGlobalHandle"]
        next_global_offset = actorful_source["nextGlobalOffset"]
        next_global_segment = actorful_source["nextGlobalSegment"]
    elif args.level == 5:
        actorful_source = actorful_root[actorful_key]
        actorful_source_trace = actorful_key
        source_data = actorful_source["sourceDataSegment"]
        source_allocations = actorful_source["sourceAllocations"]
        source_global_allocations = actorful_source["sourceGlobalAllocations"]
        next_handle, next_pointer = actorful_source["sourceNextHandle"], actorful_source["sourceNextPointer"]
        next_global_handle = actorful_source["sourceNextGlobalHandle"]
        next_global_offset = actorful_source["sourceNextGlobalOffset"]
        next_global_segment = actorful_source["sourceNextGlobalSegment"]
    else:
        actorful_traces = actorful_root["alternateActorfulTraces"]
        actorful_source_index = next(index for index, trace in enumerate(actorful_traces)
                                     if trace["level"] == args.level)
        actorful_source = actorful_traces[actorful_source_index]
        actorful_source_trace = f"alternateActorfulTraces[{actorful_source_index}]"
        source_data = actorful_source["sourceDataSegment"]
        source_allocations = actorful_source["sourceAllocations"]
        source_global_allocations = actorful_source["sourceGlobalAllocations"]
        next_handle, next_pointer = actorful_source["sourceNextHandle"], actorful_source["sourceNextPointer"]
        next_global_handle = actorful_source["sourceNextGlobalHandle"]
        next_global_offset = actorful_source["sourceNextGlobalOffset"]
        next_global_segment = actorful_source["sourceNextGlobalSegment"]
    raw = bytes.fromhex(source_data)
    cpu.mem_write(data_base, raw)
    heap.clear()
    for record in source_allocations:
        handle, length = record["handle"], record["length"]
        pointer = struct.unpack_from("<H", raw, handle)[0]
        heap[handle] = (pointer, length)
        cpu.mem_write(data_base + pointer, bytes.fromhex(record["hex"]))
    native_globals["global_blocks"].clear()
    for block in source_global_allocations:
        native_globals["global_blocks"][block["handle"]] = {
            "offset": block["offset"], "length": block["length"], "segment": block["segment"]}
        cpu.mem_write(block["segment"] * 16 + block["offset"], bytes.fromhex(block["hex"]))
    native_globals["next_handle"] = next_handle
    native_globals["next_pointer"] = next_pointer
    native_globals["next_global_handle"][0] = next_global_handle
    native_globals["next_global_offset"][0] = next_global_offset
    native_globals["next_global_segment"][0] = next_global_segment
# The generator's DOS-time shim leaves the next handle occupied by an 8-byte
# allocator record. Continue at free logical storage, as the other item-use oracle does.
native_globals["next_handle"] = max(heap) + 2
native_globals["next_pointer"] = max(pointer + ((length + 15) & ~15)
                                     for pointer, length in heap.values())


def call(segment, offset, arguments):
    sp = 0xE000
    cpu.mem_write(data_base + sp, struct.pack("<HH" + "H" * len(arguments), 0xFFF0, 0xD000, *arguments))
    for register, value in ((UC_X86_REG_CS, segments[segment]["address"] >> 4),
                            (UC_X86_REG_DS, data_base >> 4),
                            (UC_X86_REG_SS, data_base >> 4),
                            (UC_X86_REG_SP, sp)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment]["address"] + offset, 0xDFFF0, count=2_000_000)
    assert (cpu.reg_read(UC_X86_REG_CS), cpu.reg_read(UC_X86_REG_IP)) == (0xD000, 0xFFF0)
    return cpu.reg_read(UC_X86_REG_AX)


before_data = bytes(cpu.mem_read(data_base, 0x10000))
assert struct.unpack_from("<H", before_data, 0x0096)[0] == args.level
assert (before_data[0x0388], before_data[0x038A]) == (24 + args.level * 8,) * 2
if args.calendar_hour is not None:
    cpu.mem_write(data_base + 0x4D5C, bytes([args.calendar_hour]))
    before_data = bytes(cpu.mem_read(data_base, 0x10000))
before_handles = set(heap)
subtype = 0 if args.item == "water" else args.subtype if args.item in ("healing", "mana", "neutralize-poison", "attribute-change", "restore-attribute", "map-quadrant", "map-level", "spell-learning-book", "object-potion", "object-scroll", "trap-potion", "trap-scroll", "monsters-potion", "monsters-scroll", "levitation-potion", "levitation-scroll", "shield-scroll", "blindness-potion", "true-sight-potion", "invisibility-potion", "speed-potion", "resist-fire-potion", "resistance-potion") else 2
kind = args.kind if args.item in ("healing", "neutralize-poison", "attribute-change", "restore-attribute", "map-quadrant", "map-level", "spell-learning-book", "object-potion", "object-scroll", "trap-potion", "trap-scroll", "monsters-potion", "monsters-scroll", "levitation-potion", "levitation-scroll", "shield-scroll", "blindness-potion", "true-sight-potion", "invisibility-potion", "speed-potion", "resist-fire-potion", "resistance-potion") else 1
if args.active_loss:
    attribute = args.subtype - 23
    call(13, 0x1094, [0, 4, 0xFFFB, attribute + 4])
elif args.modifier2_loss:
    attribute = args.subtype - 23
    call(13, 0x1094, [0, 2, 0xFFFB, attribute + 4])
elif args.combined_loss:
    attribute = args.subtype - 23
    call(13, 0x1094, [0, 4, 0xFFFD, attribute + 4])
    call(13, 0x1094, [0, 2, 0xFFFE, attribute + 4])
item_handle = call(10, 0x07C0, [64, subtype, kind, 0])
assert item_handle not in before_handles

player_handle = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
player_pointer, player_length = heap[player_handle]
player = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
bag_handle = struct.unpack_from("<H", player, 43 + 13 * 5)[0]
bag_pointer, bag_length = heap[bag_handle]
bag = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
count, capacity = struct.unpack_from("<HH", bag, 36)
assert count == 0 and capacity == 1
struct.pack_into("<HH", bag, 36, 1, 1)
struct.pack_into("<H", bag, 43, item_handle)
struct.pack_into("<H", player, 0x3F, bag_handle)
cpu.mem_write(data_base + bag_pointer, bytes(bag))
cpu.mem_write(data_base + player_pointer, bytes(player))
if args.item in ("minor-healing", "healing"):
    cpu.mem_write(data_base + 0x4E02, struct.pack("<HH", args.health, args.maximum_health))
elif args.item == "mana":
    cpu.mem_write(data_base + 0x4E06, struct.pack("<hh", args.mana, args.maximum_mana))

before_data = bytes(cpu.mem_read(data_base, 0x10000))
before_allocations = [dict(handle=handle, length=length,
                           hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                      for handle, (pointer, length) in sorted(heap.items())]
native["status_calls"].clear()
native["user_calls"].clear()
native_return = call(10, 0x1538, [15])
after_data = bytes(cpu.mem_read(data_base, 0x10000))
after_allocations = [dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())]
if args.repeat_active:
    second_handle = call(10, 0x07C0, [64, subtype, kind, 0])
    player_handle = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
    player_pointer, player_length = heap[player_handle]
    player = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
    bag_handle = struct.unpack_from("<H", player, 43 + 13 * 5)[0]
    bag_pointer, bag_length = heap[bag_handle]
    bag = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
    assert struct.unpack_from("<HH", bag, 36) == (0, 1)
    struct.pack_into("<HH", bag, 36, 1, 1)
    struct.pack_into("<H", bag, 43, second_handle)
    struct.pack_into("<H", player, 0x3F, bag_handle)
    cpu.mem_write(data_base + bag_pointer, bytes(bag))
    cpu.mem_write(data_base + player_pointer, bytes(player))
    item_handle = second_handle
    before_data = bytes(cpu.mem_read(data_base, 0x10000))
    before_allocations = [dict(handle=handle, length=length,
                               hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                          for handle, (pointer, length) in sorted(heap.items())]
    native["status_calls"].clear()
    native["user_calls"].clear()
    native_return = call(10, 0x1538, [15])
    after_data = bytes(cpu.mem_read(data_base, 0x10000))
    after_allocations = [dict(handle=handle, length=length,
                              hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                         for handle, (pointer, length) in sorted(heap.items())]
    if args.repeat_active_twice:
        third_handle = call(10, 0x07C0, [64, subtype, kind, 0])
        player_handle = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
        player_pointer, player_length = heap[player_handle]
        player = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
        bag_handle = struct.unpack_from("<H", player, 43 + 13 * 5)[0]
        bag_pointer, bag_length = heap[bag_handle]
        bag = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
        assert struct.unpack_from("<HH", bag, 36) == (0, 1)
        struct.pack_into("<HH", bag, 36, 1, 1)
        struct.pack_into("<H", bag, 43, third_handle)
        struct.pack_into("<H", player, 0x3F, bag_handle)
        cpu.mem_write(data_base + bag_pointer, bytes(bag))
        cpu.mem_write(data_base + player_pointer, bytes(player))
        item_handle = third_handle
        before_data = bytes(cpu.mem_read(data_base, 0x10000))
        before_allocations = [dict(handle=handle, length=length,
                                   hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                              for handle, (pointer, length) in sorted(heap.items())]
        native["status_calls"].clear()
        native["user_calls"].clear()
        native_return = call(10, 0x1538, [15])
        after_data = bytes(cpu.mem_read(data_base, 0x10000))
        after_allocations = [dict(handle=handle, length=length,
                                  hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                             for handle, (pointer, length) in sorted(heap.items())]
        if args.repeat_active_thrice:
            fourth_handle = call(10, 0x07C0, [64, subtype, kind, 0])
            player_handle = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
            player_pointer, player_length = heap[player_handle]
            player = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
            bag_handle = struct.unpack_from("<H", player, 43 + 13 * 5)[0]
            bag_pointer, bag_length = heap[bag_handle]
            bag = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
            assert struct.unpack_from("<HH", bag, 36) == (0, 1)
            struct.pack_into("<HH", bag, 36, 1, 1)
            struct.pack_into("<H", bag, 43, fourth_handle)
            cpu.mem_write(data_base + bag_pointer, bytes(bag))
            cpu.mem_write(data_base + player_pointer, bytes(player))
            item_handle = fourth_handle
            before_data = bytes(cpu.mem_read(data_base, 0x10000))
            before_allocations = [dict(handle=handle, length=length,
                                       hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                  for handle, (pointer, length) in sorted(heap.items())]
            native["status_calls"].clear()
            native["user_calls"].clear()
            native_return = call(10, 0x1538, [15])
            after_data = bytes(cpu.mem_read(data_base, 0x10000))
            after_allocations = [dict(handle=handle, length=length,
                                      hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                 for handle, (pointer, length) in sorted(heap.items())]
            if args.repeat_active_four_times:
                fifth_handle = call(10, 0x07C0, [64, subtype, kind, 0])
                player_handle = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
                player_pointer, player_length = heap[player_handle]
                player = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
                bag_handle = struct.unpack_from("<H", player, 43 + 13 * 5)[0]
                bag_pointer, bag_length = heap[bag_handle]
                bag = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
                assert struct.unpack_from("<HH", bag, 36) == (0, 1)
                struct.pack_into("<HH", bag, 36, 1, 1)
                struct.pack_into("<H", bag, 43, fifth_handle)
                cpu.mem_write(data_base + bag_pointer, bytes(bag))
                cpu.mem_write(data_base + player_pointer, bytes(player))
                item_handle = fifth_handle
                before_data = bytes(cpu.mem_read(data_base, 0x10000))
                before_allocations = [dict(handle=handle, length=length,
                                           hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                      for handle, (pointer, length) in sorted(heap.items())]
                native["status_calls"].clear()
                native["user_calls"].clear()
                native_return = call(10, 0x1538, [15])
                after_data = bytes(cpu.mem_read(data_base, 0x10000))
                after_allocations = [dict(handle=handle, length=length,
                                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                     for handle, (pointer, length) in sorted(heap.items())]
                if args.repeat_active_five_times:
                    sixth_handle = call(10, 0x07C0, [64, subtype, kind, 0])
                    player_handle = struct.unpack_from("<H", cpu.mem_read(data_base + 0x4EF0, 2))[0]
                    player_pointer, player_length = heap[player_handle]
                    player = bytearray(cpu.mem_read(data_base + player_pointer, player_length))
                    bag_handle = struct.unpack_from("<H", player, 43 + 13 * 5)[0]
                    bag_pointer, bag_length = heap[bag_handle]
                    bag = bytearray(cpu.mem_read(data_base + bag_pointer, bag_length))
                    assert struct.unpack_from("<HH", bag, 36) == (0, 1)
                    struct.pack_into("<HH", bag, 36, 1, 1)
                    struct.pack_into("<H", bag, 43, sixth_handle)
                    cpu.mem_write(data_base + bag_pointer, bytes(bag))
                    cpu.mem_write(data_base + player_pointer, bytes(player))
                    item_handle = sixth_handle
                    before_data = bytes(cpu.mem_read(data_base, 0x10000))
                    before_allocations = [dict(handle=handle, length=length,
                                               hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                          for handle, (pointer, length) in sorted(heap.items())]
                    native["status_calls"].clear()
                    native["user_calls"].clear()
                    native_return = call(10, 0x1538, [15])
                    after_data = bytes(cpu.mem_read(data_base, 0x10000))
                    after_allocations = [dict(handle=handle, length=length,
                                              hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                         for handle, (pointer, length) in sorted(heap.items())]
true_sight_expiry = None
if args.item == "true-sight-potion" and not args.repeat_active:
    current_before = bytes(cpu.mem_read(data_base + 0x4F1E, 10)).hex()
    counter_before = struct.unpack_from("<H", after_data, 0x4A46)[0]
    message_count = len(native["status_calls"])
    expiry_return = call(13, 0x02E4, [30, 0x4DEC, 0x4F1E])
    expiry_data = bytes(cpu.mem_read(data_base, 0x10000))
    true_sight_expiry = dict(
        duration=30, nativeReturn=expiry_return, currentBefore=current_before,
        currentAfter=expiry_data[0x4F1E:0x4F28].hex(), queueHandleBefore=struct.unpack_from("<H", after_data, 0x4DEC)[0],
        queueHandleAfter=struct.unpack_from("<H", expiry_data, 0x4DEC)[0],
        counterBefore=counter_before, counterAfter=struct.unpack_from("<H", expiry_data, 0x4A46)[0],
        resistanceWordBefore=struct.unpack_from("<H", after_data, 0x4940)[0],
        resistanceWordAfter=struct.unpack_from("<H", expiry_data, 0x4940)[0],
        dataSegment=expiry_data.hex(),
        allocations=[dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())],
        statusCalls=native["status_calls"][message_count:])
    expected_expiry_data = bytearray(after_data)
    struct.pack_into("<H", expected_expiry_data, 0x4A46, (counter_before - 1) & 0xFFFF)
    struct.pack_into("<H", expected_expiry_data, 0x4F1E, 0)
    assert expiry_return == 1 and expiry_data[:0x6000] == expected_expiry_data[:0x6000] and \
        expiry_data[0x4F1E:0x4F28] == bytes.fromhex("00004900ffff00000000") and \
        struct.unpack_from("<H", expiry_data, 0x4A46)[0] == 0 and \
        struct.unpack_from("<H", expiry_data, 0x4940)[0] == struct.unpack_from("<H", after_data, 0x4940)[0] and \
        struct.unpack_from("<H", expiry_data, 0x4DEC)[0] == 0 and \
        native["status_calls"][message_count:] == [] and \
        [dict(handle=handle, length=length, hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
         for handle, (pointer, length) in sorted(heap.items())] == after_allocations
invisibility_expiry = None
if args.item == "invisibility-potion" and not args.repeat_active:
    current_before = bytes(cpu.mem_read(data_base + 0x4F1E, 10)).hex()
    counter_before = struct.unpack_from("<H", after_data, 0x4A42)[0]
    message_count = len(native["status_calls"])
    expiry_return = call(13, 0x02E4, [30, 0x4DEC, 0x4F1E])
    expiry_data = bytes(cpu.mem_read(data_base, 0x10000))
    invisibility_expiry = dict(
        duration=30, nativeReturn=expiry_return, currentBefore=current_before,
        currentAfter=expiry_data[0x4F1E:0x4F28].hex(), queueHandleBefore=struct.unpack_from("<H", after_data, 0x4DEC)[0],
        queueHandleAfter=struct.unpack_from("<H", expiry_data, 0x4DEC)[0],
        counterBefore=counter_before, counterAfter=struct.unpack_from("<H", expiry_data, 0x4A42)[0],
        statusWordBefore=struct.unpack_from("<H", after_data, 0x493C)[0],
        statusWordAfter=struct.unpack_from("<H", expiry_data, 0x493C)[0],
        dataSegment=expiry_data.hex(),
        allocations=[dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())],
        statusCalls=native["status_calls"][message_count:])
    expected_expiry_data = bytearray(after_data)
    struct.pack_into("<H", expected_expiry_data, 0x4A42, (counter_before - 1) & 0xFFFF)
    struct.pack_into("<H", expected_expiry_data, 0x4F1E, 0)
    assert expiry_return == 0xFFFF and expiry_data[:0x6000] == expected_expiry_data[:0x6000] and \
        expiry_data[0x4F1E:0x4F28] == bytes.fromhex("00004700ffff00000000") and \
        struct.unpack_from("<H", expiry_data, 0x4A42)[0] == 0 and \
        struct.unpack_from("<H", expiry_data, 0x493C)[0] == struct.unpack_from("<H", after_data, 0x493C)[0] and \
        struct.unpack_from("<H", expiry_data, 0x4DEC)[0] == 0 and \
        native["status_calls"][message_count:] == [] and \
        [dict(handle=handle, length=length, hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
         for handle, (pointer, length) in sorted(heap.items())] == after_allocations
blindness_expiry = None
if args.item == "blindness-potion" and args.repeat_active:
    current_before = bytes(cpu.mem_read(data_base + 0x4F1E, 10)).hex()
    queue_before = struct.unpack_from("<H", after_data, 0x4DEC)[0]
    message_count = len(native["status_calls"])
    expiry_return = call(13, 0x02E4, [29, 0x4DEC, 0x4F1E])
    expiry_data = bytes(cpu.mem_read(data_base, 0x10000))
    blindness_expiry = dict(
        duration=29, nativeReturn=expiry_return, currentBefore=current_before,
        currentAfter=expiry_data[0x4F1E:0x4F28].hex(), queueHandleBefore=queue_before,
        queueHandleAfter=struct.unpack_from("<H", expiry_data, 0x4DEC)[0],
        dataSegment=expiry_data.hex(),
        allocations=[dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())],
        statusCalls=native["status_calls"][message_count:])
    expected_expiry_data = bytearray(after_data)
    struct.pack_into("<H", expected_expiry_data, 0x4DEC, 0)
    struct.pack_into("<H", expected_expiry_data, 0x4F1E, 0)
    expected_expiry_return = {3: 0xFD30, 4: 0xFDF0, 5: 0xFE90}[args.level] if args.actorful else 0xFEC0
    assert expiry_return == expected_expiry_return and expiry_data[:0x6000] == expected_expiry_data[:0x6000] and \
        expiry_data[0x4F1E:0x4F28] == bytes.fromhex("00006600ffff00000000") and \
        struct.unpack_from("<H", expiry_data, 0x4DEC)[0] == 0 and \
        native["status_calls"][message_count:] == []
attribute_messages = {34: "You feel weaker!", 35: "You feel stupider!", 36: "You feel frailer!", 37: "You feel clumsier!",
                      38: "You feel stronger!", 39: "You feel smarter!", 40: "You feel hardier!", 41: "You feel nimbler!"}
restore_loss = args.active_loss or args.modifier2_loss or args.combined_loss
expected_message = {23: "You feel stronger!", 24: "You feel smarter!", 25: "You feel hardier!", 26: "You feel nimbler!"}[args.subtype] if args.item == "restore-attribute" and restore_loss else "" if args.item in ("restore-attribute", "blindness-potion", "true-sight-potion", "invisibility-potion") else "Nothing happens..." if args.item == "water" else "You feel full of mystic power!" if args.item == "mana" else "You feel faster" if args.item == "speed-potion" else "Your body feels purged of toxins" if args.item == "neutralize-poison" else {18: "You feel more resistant to Fire!", 19: "You feel more resistant to Cold!", 20: "You feel more resistant to Lightning!", 21: "You feel more resistant to Acid!", 22: "You feel more resistant to Fear!"}[args.subtype] if args.item in ("resist-fire-potion", "resistance-potion") else attribute_messages[args.subtype] if args.item == "attribute-change" else "You feel knowledgable!" if args.item in ("map-quadrant", "map-level") else "You sense objects" if args.item in ("object-potion", "object-scroll") else "You sense traps" if args.item in ("trap-potion", "trap-scroll") else "You sense monsters" if args.item in ("monsters-potion", "monsters-scroll") else "You float into the air!" if args.item in ("levitation-potion", "levitation-scroll") else "You feel protected!" if args.item == "shield-scroll" else "You feel healthier!"
restore_message_count = 2 if args.combined_loss else 1 if restore_loss else 0
expected_status_calls = [[1, expected_message]] * restore_message_count if args.item == "restore-attribute" else [] if args.item in ("blindness-potion", "true-sight-potion", "invisibility-potion") or args.item == "levitation-potion" and args.repeat_active else [[0 if args.item in ("object-potion", "object-scroll", "trap-potion", "trap-scroll", "levitation-scroll", "shield-scroll") else 1, expected_message]]
if args.item == "spell-learning-book":
    expected_message = native["status_calls"][0][1] if native["status_calls"] else ""
    assert native_return == 1 and len(native["status_calls"]) == 1 and native["status_calls"][0][0] == 1 and (
        expected_message.startswith("You learn the spell of ") or expected_message == "You already know the spell")
    expected_status_calls = native["status_calls"].copy()
if args.repeat_active_five_times:
    assert native_return in (0, 1) and native["status_calls"] and native["status_calls"][0] == [1, "Nothing happens..."] and \
        all(mode == 1 and message for mode, message in native["status_calls"][1:]), \
        f"native sixth Shield use returned {native_return}; status calls were {native['status_calls']!r}"
elif args.repeat_active_thrice:
    assert native_return in (0, 1) and native["status_calls"] and native["status_calls"][0] == [0, expected_message] and \
        all(mode == 1 and message for mode, message in native["status_calls"][1:]), \
        f"native fourth Shield use returned {native_return}; status calls were {native['status_calls']!r}"
else:
    assert native_return in ((0, 1) if args.item == "neutralize-poison" and args.actorful else (1,)) and native["status_calls"] == expected_status_calls, \
        f"native item-use returned {native_return}; status calls were {native['status_calls']!r}"
use_status_calls = native["status_calls"].copy()
expected_time_delta = (100 * struct.unpack_from("<H", after_data, 0x4E1C)[0]) // struct.unpack_from("<H", after_data, 0x4E1A)[0] if args.item == "speed-potion" else 100
assert struct.unpack_from("<I", after_data, 0x3D0A)[0] == struct.unpack_from("<I", before_data, 0x3D0A)[0] + expected_time_delta
speed_expiry = None
levitation_expiry = None
if args.item == "levitation-potion" and args.repeat_active:
    current_before = after_data[0x4F1E:0x4F28].hex()
    queue_handle = struct.unpack_from("<H", after_data, 0x4DEC)[0]
    message_count = len(native["status_calls"])
    expiry_return = call(13, 0x02E4, [29, 0x4DEC, 0x4F1E])
    expiry_data = bytes(cpu.mem_read(data_base, 0x10000))
    levitation_expiry = dict(
        duration=29, nativeReturn=expiry_return, currentBefore=current_before,
        currentAfter=expiry_data[0x4F1E:0x4F28].hex(), queueHandleBefore=queue_handle,
        queueHandleAfter=struct.unpack_from("<H", expiry_data, 0x4DEC)[0],
        dataSegment=expiry_data.hex(),
        allocations=[dict(handle=handle, length=length,
                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                     for handle, (pointer, length) in sorted(heap.items())],
        statusCalls=native["status_calls"][message_count:])
if args.item == "speed-potion" and args.actorful:
    current_before = after_data[0x4F1E:0x4F28].hex()
    divisor_before = struct.unpack_from("<H", after_data, 0x4E1A)[0]
    message_count = len(native["status_calls"])
    expiry_return = call(13, 0x02E4, [30, 0x4DEC, 0x4F1E])
    expiry_data = bytes(cpu.mem_read(data_base, 0x10000))
    speed_expiry = dict(duration=30, nativeReturn=expiry_return, currentBefore=current_before,
                        currentAfter=expiry_data[0x4F1E:0x4F28].hex(), divisorBefore=divisor_before,
                        divisorAfter=struct.unpack_from("<H", expiry_data, 0x4E1A)[0],
                        queueHandleBefore=struct.unpack_from("<H", after_data, 0x4DEC)[0],
                        queueHandleAfter=struct.unpack_from("<H", expiry_data, 0x4DEC)[0],
                        dataSegment=expiry_data.hex(),
                        allocations=[dict(handle=handle, length=length,
                                          hex=bytes(cpu.mem_read(data_base + pointer, length)).hex())
                                     for handle, (pointer, length) in sorted(heap.items())],
                        statusCalls=native["status_calls"][message_count:])
if args.item == "neutralize-poison" and args.actorful:
    assert struct.unpack_from("<H", before_data, 0x40C)[0] != 0 and \
        struct.unpack_from("<HH", after_data, 0x40C) == (0, 0)
if args.item == "blindness-potion":
    assert struct.unpack_from("<HHHHH", after_data, 0x4F1E) == ((29 if args.repeat_active else 30), 102, 0xFFFF, 0, 0)
knowledge_offset = 0x3D7C if kind == 1 else 0x3D8C
assert after_data[knowledge_offset + (subtype >> 3)] & (1 << (subtype & 7))
if args.item in ("minor-healing", "healing"):
    assert struct.unpack_from("<H", before_data, 0x4E02)[0] == args.health
    assert struct.unpack_from("<H", before_data, 0x4E04)[0] == args.maximum_health
    assert args.health <= struct.unpack_from("<H", after_data, 0x4E02)[0] <= args.maximum_health
elif args.item == "mana":
    assert struct.unpack_from("<h", before_data, 0x4E06)[0] == args.mana
    assert struct.unpack_from("<h", before_data, 0x4E08)[0] == args.maximum_mana
    assert args.mana <= struct.unpack_from("<h", after_data, 0x4E06)[0] <= args.maximum_mana
assert all(allocation["handle"] != item_handle for allocation in after_allocations)

instruction_slices = {
    name: dict(segmentIndex=segment, offset=offset, length=length,
               sha256=hashlib.sha256(segments[segment]["original"][offset:offset + length]).hexdigest())
    for name, segment, offset, length in (
        ("factory", 10, 0x07C0, 615), ("use", 10, 0x1538, 590),
        ("knowledge", 10, 0x196C, 141), ("calendar", 13, 0x0000, 1737),
        ("mapReveal", 18, 0x2E56, 184), ("objectScan", 18, 0x0F68, 0x3CE),
        ("trapScan", 18, 0x1036, 218), ("distance", 8, 0x1176, 53),
        ("category", 17, 0x2290, 37), ("dispatch", 18, 0x01E0, 256),
        ("effect", 13, 0x070A, 1984))}
trace = dict(
    setup=dict(level=args.level, dimensions=[24 + args.level * 8] * 2,
               generatedLevelResultSha256=actorful_source.get("generatedLevelSha256") if actorful_source else generated["result"]["resultSha256"],
               actorfulSourceFixtureSha256=hashlib.sha256(actorful_path.read_bytes()).hexdigest() if actorful_source else None,
               actorfulSourceTrace=actorful_source_trace,
               item=args.item, factoryMode=64, factorySubtype=subtype, factoryKind=kind, factoryLevel=0,
               preparedModifierLoss=dict(attribute=args.subtype - 23, modifier4=-5, call="1068:1094") if args.active_loss else
                   dict(attribute=args.subtype - 23, modifier2=-5, call="1068:1094") if args.modifier2_loss else
                   dict(attribute=args.subtype - 23, modifier4=-3, modifier2=-2, call="1068:1094") if args.combined_loss else None,
               calendarHour=args.calendar_hour,
               initialMana=struct.unpack_from("<h", before_data, 0x4E06)[0],
               expectedMana=struct.unpack_from("<h", after_data, 0x4E06)[0], maximumMana=struct.unpack_from("<h", before_data, 0x4E08)[0],
               factorySlice=instruction_slices["factory"], useSlice=instruction_slices["use"],
               knowledgeSlice=instruction_slices["knowledge"], calendarSlice=instruction_slices["calendar"],
               mapRevealSlice=instruction_slices["mapReveal"],
               objectScanSlice=instruction_slices["objectScan"],
               trapScanSlice=instruction_slices["trapScan"], distanceSlice=instruction_slices["distance"],
               categorySlice=instruction_slices["category"], dispatchSlice=instruction_slices["dispatch"],
               effectSlice=instruction_slices["effect"],
               itemHandle=item_handle, playerHandle=player_handle, bagHandle=bag_handle, useSlot=15,
               initialHealth=struct.unpack_from("<H", before_data, 0x4E02)[0],
               expectedHealth=struct.unpack_from("<H", after_data, 0x4E02)[0]),
    before=dict(dataSegment=before_data.hex(), allocations=before_allocations),
    after=dict(dataSegment=after_data.hex(), allocations=after_allocations),
    nativeReturn=native_return, statusCalls=use_status_calls, trueSightExpiry=true_sight_expiry,
    levitationExpiry=levitation_expiry,
    speedExpiry=speed_expiry,
    invisibilityExpiry=invisibility_expiry,
    userCalls=native["user_calls"].copy())
if args.repeat_active:
    trace["setup"]["repeatActive"] = True
    trace["setup"]["repeatCount"] = 5 if args.repeat_active_five_times else 4 if args.repeat_active_four_times else 3 if args.repeat_active_thrice else 2 if args.repeat_active_twice else 1
if blindness_expiry is not None:
    trace["blindnessExpiry"] = blindness_expiry
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
fixture = dict(sourceSha256=native["SOURCE_HASH"], trace=trace)
fixture["resultSha256"] = hashlib.sha256(json.dumps(fixture, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
encoded = gzip.compress(json.dumps(fixture, separators=(",", ":")).encode(), mtime=0)
OUTPUT.write_bytes(encoded)
print(json.dumps(dict(output=str(OUTPUT), compressedSha256=hashlib.sha256(encoded).hexdigest(),
                      resultSha256=fixture["resultSha256"], traceResultSha256=trace["resultSha256"],
                      itemHandle=item_handle, item=args.item, level=args.level, nativeReturn=native_return,
                      statusCalls=native["status_calls"]), sort_keys=True))
