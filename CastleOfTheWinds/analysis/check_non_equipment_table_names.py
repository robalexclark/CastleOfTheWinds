"""Execute original base-name formatting for known non-equipment table kinds."""
import contextlib, hashlib, io, json, runpy, struct
from pathlib import Path

with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name("check_opening_world.py")))
globals().update({key: value for key, value in env.items() if not key.startswith("__")})

names = []
spell_table = bytes(cpu.mem_read(0xd063a, 36 * 12))
def add(kind, subtype, flags, selector=0, count_word=0, spell_index=None, spell_state=None, knowledge_known=False):
    item = bytearray(22); item[0] = kind; item[1] = subtype; item[9] = flags; item[11] = selector
    struct.pack_into("<H", item, 14, count_word)
    if kind in (1, 2):
        knowledge_offset = (0x3d6c if kind == 1 else 0x3d7c) + (subtype >> 3)
        cpu.mem_write(0xd0000 + knowledge_offset, bytes((1 << (subtype & 7),)) if knowledge_known else b"\0")
    if kind == 3:
        knowledge_offset = 0x4100 + (subtype >> 3)
        cpu.mem_write(0xd0000 + knowledge_offset, bytes((1 << (subtype & 7),)) if knowledge_known else b"\0")
    if spell_index is not None: struct.pack_into("<H", item, 16, spell_index)
    cpu.mem_write(0xd9000, bytes(item)); cpu.mem_write(0xd8000, struct.pack("<H", 0x9000)); cpu.mem_write(0xd9400, bytes(256))
    if spell_index is not None:
        cpu.mem_write(0xd063a, spell_table)
        if spell_state is not None: cpu.mem_write(0xd063e + spell_index * 12, bytes((spell_state,)))
    call(16, 0x808, [0, 1, 0x9400, 0x8000])
    text = bytes(cpu.mem_read(0xd9400, 256)).split(b"\0")[0]
    assert len(text) < 255, (kind, subtype, flags, selector, text)
    row = dict(kind=kind, subtype=subtype, flags=flags, selector=selector, countWord=count_word, text=text.decode("latin1"))
    if knowledge_known: row["knowledgeKnown"] = True
    if spell_index is not None: row.update(spellIndex=spell_index, spellState=spell_state)
    names.append(row)

for kind, count in ((3, 20), (4, 17), (5, 11), (12, 18), (13, 7), (14, 10), (15, 6), (16, 14)):
    for subtype in range(count):
        for flags in (1, 3, 5, 7):
            for count_word in ((0, 4, 8, 12) if kind in (3, 4) else (0,)): add(kind, subtype, flags, count_word=count_word)
for kind, count in ((4, 17), (5, 11), (12, 18), (14, 10), (15, 6), (16, 14)):
    selectors = range(8) if kind == 12 else (0,)
    for subtype in range(count):
        for flags in (0, 2, 4, 6):
            for count_word in ((0, 4, 8, 12) if kind == 4 else (0,)):
                for selector in selectors:
                    add(kind, subtype, flags, selector, count_word)
for subtype in range(20):
    for flags in (0, 2, 4, 6): add(3, subtype, flags, knowledge_known=False)
    for count_word in (0, 4, 8, 12):
        for flags in (0, 2, 4, 6): add(3, subtype, flags, count_word=count_word, knowledge_known=True)
for subtype in (3, 4, 5, 6, 7, 12, 15):
    for selector in (0, 1, 2, 3, 4, 5, 7): add(12, subtype, 1, selector)
for subtype in range(18):
    for flags in (1, 3, 5, 7): add(12, subtype, flags, 6)
for subtype in range(7):
    for flags in (0, 2, 4, 6, 0x80, 0x82, 0x84, 0x86): add(13, subtype, flags)
for kind in (3, 4, 5, 12, 13, 14, 15, 16): add(kind, 0, 0x81, count_word=4)
for kind, count in ((1, 43), (2, 39)):
    for subtype in range(count):
        for flags in (1, 3, 5, 7, 0x81):
            add(kind, subtype, flags, spell_index=0 if kind == 2 and subtype == 1 else None, spell_state=0xff if kind == 2 and subtype == 1 else None)
        for flags in (0, 2, 4, 6, 0x80, 0x82, 0x84, 0x86):
            add(kind, subtype, flags, spell_index=0 if kind == 2 and subtype == 1 else None, spell_state=0xff if kind == 2 and subtype == 1 else None)
        if subtype != 1 or kind != 2:
            for flags in (2, 4, 6): add(kind, subtype, flags, knowledge_known=True)
for spell in range(36):
    add(2, 1, 1, spell_index=spell, spell_state=0xff)
    add(2, 1, 0, spell_index=spell, spell_state=0xff)
    add(2, 1, 0, spell_index=spell, spell_state=0)
add(1, 2, 0, knowledge_known=True)
add(1, 7, 0, knowledge_known=True)
add(2, 31, 0, knowledge_known=True)

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), cases=len(names), names=names,
              limitations=["Original 1078:0808, 1060:0000 and 1060:4d72 execute for table-named kinds1-5 and12-16, including generic/known potion, scroll and wand names, unflagged generic staff/amulet/cloak/ring/boots fallbacks, table-named unflagged belts/packs, the 1068:1956 knowledge bits at DS:3d6c, DS:3d7c and DS:4100, spell-book learned-state names, identified quality prefixes, charge/count fields and kind12 selector6's DS string-pointer path (including empty strings).",
                            "This name-only fixture does not test container transfer; additional item-use actions remain unrecovered."])
out = root / "CastleOfTheWinds/evidence/ghidra/non-equipment-table-names-episode-1.json"
out.write_text(json.dumps(result, indent=2) + "\n")
print(json.dumps({"cases": len(names), "kinds": [1, 2, 3, 4, 5, 12, 13, 14, 15, 16]}))
