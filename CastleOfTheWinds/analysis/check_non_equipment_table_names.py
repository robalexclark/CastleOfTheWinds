"""Execute original base-name formatting for known non-equipment table kinds."""
import contextlib, hashlib, io, json, runpy, struct
from pathlib import Path

with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name("check_opening_world.py")))
globals().update({key: value for key, value in env.items() if not key.startswith("__")})

names = []
def add(kind, subtype, flags, selector=0, count_word=0):
    item = bytearray(22); item[0] = kind; item[1] = subtype; item[9] = flags; item[11] = selector
    struct.pack_into("<H", item, 14, count_word)
    cpu.mem_write(0xd9000, bytes(item)); cpu.mem_write(0xd8000, struct.pack("<H", 0x9000)); cpu.mem_write(0xd9400, bytes(256))
    call(16, 0x808, [0, 1, 0x9400, 0x8000])
    text = bytes(cpu.mem_read(0xd9400, 256)).split(b"\0")[0]
    assert text and len(text) < 255, (kind, subtype, flags, selector, text)
    names.append(dict(kind=kind, subtype=subtype, flags=flags, selector=selector, countWord=count_word, text=text.decode("latin1")))

for kind, count in ((3, 20), (4, 17), (5, 11), (12, 18), (13, 7), (14, 10), (15, 6), (16, 14)):
    for subtype in range(count):
        for flags in (1, 3, 5, 7):
            for count_word in ((0, 4, 8, 12) if kind in (3, 4) else (0,)): add(kind, subtype, flags, count_word=count_word)
for subtype in (3, 4, 5, 6, 7, 12, 15):
    for selector in (0, 1, 2, 3, 4, 5, 7): add(12, subtype, 1, selector)
for kind in (3, 4, 5, 12, 13, 14, 15, 16): add(kind, 0, 0x81, count_word=4)

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), cases=len(names), names=names,
              limitations=["Original 1078:0808, 1060:0000 and 1060:4d72 execute for known kinds12-16 and native table subtypes, including quality prefixes and kind12 name-template selection.",
                            "Unknown/special item descriptions, kind12 fallback selector6, kinds1-2, item actions and container pickup remain unrecovered."])
out = root / "CastleOfTheWinds/evidence/ghidra/non-equipment-table-names-episode-1.json"
out.write_text(json.dumps(result, indent=2) + "\n")
print(json.dumps({"cases": len(names), "kinds": [3, 4, 5, 12, 13, 14, 15, 16]}))
