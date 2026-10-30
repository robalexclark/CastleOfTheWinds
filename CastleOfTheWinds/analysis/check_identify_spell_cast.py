"""Capture one Episode I Identify cast; only item selection and menu refresh are shimmed."""
import contextlib, copy, gzip, hashlib, io, json, runpy, struct
from pathlib import Path

from unicorn.x86_const import UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "identify-spell-cast-episode-1.json.gz"
GENERATED = [EVIDENCE / name for name in (
    "opening-world-oracle-episode-1.json", "opening-world-map.bin",
    "second-area-constructor-state.json", "second-area-oracle-episode-1.json",
    "second-area-map.bin", "spell-animations-episode-1.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        native_env = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_spell_animations.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

cpu, native, segments = native_env["cpu"], native_env["native"], native_env["segments"]
base = 0xD0000
handle = 0x6004  # Player slot 2: the native Normal Dagger record.
pointer, length = native_env["heap"][handle]

def snapshot():
    return dict(data=bytes(cpu.mem_read(base, 0x10000)).hex(), records={
        str(h): bytes(cpu.mem_read(base + p, size)).hex()
        for h, (p, size) in sorted(native["heap"].items())})

def slice_info(segment, offset, length):
    code = segments[segment]["original"]
    return dict(segment=segment, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

# Restore the captured level-two constructor state before applying the synthetic unknown flag.
cpu.mem_write(0, native_env["memory"])
native["heap"].clear(); native["heap"].update(copy.deepcopy(native_env["heap"]))
native["next_handle"] = native_env["next_handle"]
item = bytearray(cpu.mem_read(base + pointer, length))
assert item[:2] == bytes((6, 2)) and item[9] & 1
item[9] &= 0xFE
cpu.mem_write(base + pointer, bytes(item))
cpu.mem_write(segments[6]["address"] + 0x019C,
              b"\xB8" + struct.pack("<H", handle) + b"\xCA\x02\x00")
cpu.mem_write(base + 0x63E + 10 * 12, b"\x03")
cpu.mem_write(base + 0x640 + 10 * 12, struct.pack("<H", 600))
cpu.mem_write(base + 0x4D00, struct.pack("<h", 20))
cpu.mem_write(base + 0x4EB6, b"\x01\x00")
cpu.mem_write(base + 0x4EB2, struct.pack("<I", 0x12345678))
cpu.mem_write(base + 0x05AE, b"\xFF\xFF")  # The native player spell panel is available outside a merchant.

texts = []
fallback = native_env["animation_hook"]
def identify_hook(cpu, address, size, user):
    if address == segments[9]["address"] + 0x00CA:
        sp = cpu.reg_read(UC_X86_REG_SP)
        mode, pointer = struct.unpack("<2H", cpu.mem_read(base + sp + 4, 4))
        text = bytes(cpu.mem_read(base + pointer, 256)).split(b"\0", 1)[0].decode("latin1")
        texts.append([mode, text]); native_env["ret"](4); return
    if address == segments[5]["address"] + 0x04C4:
        native_env["ret"](0); return
    fallback(cpu, address, size, user)

native_env["store_hook"].__globals__["hook"] = identify_hook
before = snapshot()
native_env["call"](22, 0x00E4, [10])
after = snapshot()
after_data = bytes.fromhex(after["data"])
assert bytes.fromhex(after["records"][str(handle)])[9] & 1
assert texts == [[1, "Normal Dagger"]]
assert struct.unpack_from("<h", after_data, 0x4D00)[0] == 17
assert struct.unpack_from("<I", after_data, 0x3CFA)[0] - struct.unpack_from("<I", bytes.fromhex(before["data"]), 0x3CFA)[0] == 600

trace = dict(name="identify-normal-dagger", setup=dict(spellIndex=10, manaCost=3,
    castingTime=600, selectedHandle=handle, selectedSlot=2, initialFlags=item[9],
    castSlice=slice_info(22, 0x00E4, 251), dispatcherSlice=slice_info(22, 0x01E0, 256),
    identifySlice=slice_info(22, 0x1308, 99), knowledgeSlice=slice_info(13, 0x1956, 141),
    nameSlice=slice_info(14, 0x0808, 1535), menuRefreshSlice=slice_info(5, 0x04C4, 455)),
    before=before, after=after, statusCalls=texts)
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
result = dict(sourceSha256=hashlib.sha256(native_env["source"]).hexdigest(), traces=[trace], limits=[
    "Original Episode I cast dispatcher, item-knowledge helper, item-name formatter, mana debit and 600-unit scheduler path execute.",
    "The selector is bounded to carried slot2 handle 0x6004; menu refresh is presentation-only. This fixture establishes only an unidentified kind6 item."])
result["resultSha256"] = hashlib.sha256(bytes.fromhex(trace["resultSha256"])).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(sourceSha256=result["sourceSha256"], resultSha256=trace["resultSha256"],
                      selected=handle, statusCalls=texts, output=str(OUTPUT)), indent=2))
