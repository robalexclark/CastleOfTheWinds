"""Execute original base-name formatting for known non-equipment table kinds."""
import contextlib, hashlib, io, json, runpy, struct
from pathlib import Path

with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name("check_opening_world.py")))
globals().update({key: value for key, value in env.items() if not key.startswith("__")})

names = []
spell_table = bytes(cpu.mem_read(0xd063a, 36 * 12))
def add(kind, subtype, flags, selector=0, count_word=0, spell_index=None, spell_state=None):
    item = bytearray(22); item[0] = kind; item[1] = subtype; item[9] = flags; item[11] = selector
    struct.pack_into("<H", item, 14, count_word)
    if spell_index is not None: struct.pack_into("<H", item, 16, spell_index)
    cpu.mem_write(0xd9000, bytes(item)); cpu.mem_write(0xd8000, struct.pack("<H", 0x9000)); cpu.mem_write(0xd9400, bytes(256))
    if spell_index is not None:
        cpu.mem_write(0xd063a, spell_table)
        if spell_state is not None: cpu.mem_write(0xd063e + spell_index * 12, bytes((spell_state,)))
    call(16, 0x808, [0, 1, 0x9400, 0x8000])
    text = bytes(cpu.mem_read(0xd9400, 256)).split(b"\0")[0]
    assert text and len(text) < 255, (kind, subtype, flags, selector, text)
    row = dict(kind=kind, subtype=subtype, flags=flags, selector=selector, countWord=count_word, text=text.decode("latin1"))
    if spell_index is not None: row.update(spellIndex=spell_index, spellState=spell_state)
    names.append(row)

for kind, count in ((3, 20), (4, 17), (5, 11), (12, 18), (13, 7), (14, 10), (15, 6), (16, 14)):
    for subtype in range(count):
        for flags in (1, 3, 5, 7):
            for count_word in ((0, 4, 8, 12) if kind in (3, 4) else (0,)): add(kind, subtype, flags, count_word=count_word)
for subtype in (3, 4, 5, 6, 7, 12, 15):
    for selector in (0, 1, 2, 3, 4, 5, 7): add(12, subtype, 1, selector)
for kind in (3, 4, 5, 12, 13, 14, 15, 16): add(kind, 0, 0x81, count_word=4)
for kind, count in ((1, 43), (2, 39)):
    for subtype in range(count):
        for flags in (1, 3, 5, 7, 0x81):
            add(kind, subtype, flags, spell_index=0 if kind == 2 and subtype == 1 else None, spell_state=0xff if kind == 2 and subtype == 1 else None)
        for flags in (0, 2, 4, 6, 0x80, 0x82, 0x84, 0x86):
            add(kind, subtype, flags, spell_index=0 if kind == 2 and subtype == 1 else None, spell_state=0xff if kind == 2 and subtype == 1 else None)
for spell in range(36):
    add(2, 1, 1, spell_index=spell, spell_state=0xff)
    add(2, 1, 0, spell_index=spell, spell_state=0xff)
    add(2, 1, 0, spell_index=spell, spell_state=0)

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), cases=len(names), names=names,
              limitations=["Original 1078:0808, 1060:0000 and 1060:4d72 execute for table-named kinds1-5 and12-16, including known/unknown potion and scroll names, spell-book learned-state names, quality prefixes, charge/count fields and kind12 name-template selection.",
                            "Unknown/special descriptions outside these proved generic potion/scroll cases, kind12 fallback selector6, container pickup and item actions remain unrecovered."])
out = root / "CastleOfTheWinds/evidence/ghidra/non-equipment-table-names-episode-1.json"
out.write_text(json.dumps(result, indent=2) + "\n")
print(json.dumps({"cases": len(names), "kinds": [1, 2, 3, 4, 5, 12, 13, 14, 15, 16]}))
