"""Capture C1 Remove Curse through the original cast and item-effect dispatchers."""
import contextlib, copy, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_SP

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "remove-curse-spell-cast-episode-1.json.gz"
GENERATED = [EVIDENCE / name for name in (
    "opening-world-oracle-episode-1.json", "opening-world-map.bin",
    "second-area-constructor-state.json", "second-area-oracle-episode-1.json",
    "second-area-map.bin", "spell-animations-episode-1.json.gz")]
saved = {path: path.read_bytes() for path in GENERATED if path.exists()}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        env = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_spell_animations.py"))
finally:
    for path, raw in saved.items():
        path.write_bytes(raw)

cpu, native, segments = env["cpu"], env["native"], env["segments"]
base = 0xD0000
handle = 0x6004
pointer, length = native["heap"][handle]
item = bytearray(cpu.mem_read(base + pointer, length))
assert item[0] == 6 and length >= 10
item[9] = (item[9] & ~7) | 5
cpu.mem_write(base + pointer, bytes(item))
cpu.mem_write(base + 0x63E + 17 * 12, b"\x04")
cpu.mem_write(base + 0x640 + 17 * 12, struct.pack("<H", 600))
cpu.mem_write(base + 0x4D00, struct.pack("<h", 20))
cpu.mem_write(base + 0x4EB6, b"\x01\x00")
cpu.mem_write(base + 0x4EB2, struct.pack("<I", 0x12345678))
cpu.mem_write(base + 0x05AE, b"\xFF\xFF")
cpu.mem_write(segments[6]["address"] + 0x019C,
              b"\xB8" + struct.pack("<H", handle) + b"\xCA\x02\x00")

selector_modes = []
def capture_selector(uc, _address, _size, _user):
    sp = uc.reg_read(UC_X86_REG_SP)
    selector_modes.append(struct.unpack("<H", uc.mem_read(base + sp + 4, 2))[0])

hook = cpu.hook_add(UC_HOOK_CODE, capture_selector,
                    begin=segments[6]["address"] + 0x019C,
                    end=segments[6]["address"] + 0x019C)
texts = []
fallback = env["animation_hook"]
def native_hook(uc, address, size, user):
    if address == segments[9]["address"] + 0x00CA:
        sp = uc.reg_read(UC_X86_REG_SP)
        mode, pointer = struct.unpack("<2H", uc.mem_read(base + sp + 4, 4))
        message = bytes(uc.mem_read(base + pointer, 256)).split(b"\0", 1)[0].decode("latin1")
        texts.append([mode, message]); env["ret"](4); return
    if address == segments[5]["address"] + 0x04C4:
        env["ret"](0); return
    fallback(uc, address, size, user)

env["store_hook"].__globals__["hook"] = native_hook
before_data = bytes(cpu.mem_read(base, 0x10000))
before_records = {str(h): bytes(cpu.mem_read(base + p, n)).hex()
                  for h, (p, n) in sorted(native["heap"].items())}
env["call"](22, 0x00E4, [17])
after_data = bytes(cpu.mem_read(base, 0x10000))
after_records = {str(h): bytes(cpu.mem_read(base + p, n)).hex()
                 for h, (p, n) in sorted(native["heap"].items())}
cpu.hook_del(hook)
assert selector_modes == [0x19], selector_modes
assert bytes.fromhex(after_records[str(handle)])[9] & 7 == 7
assert struct.unpack_from("<h", after_data, 0x4D00)[0] == 16
assert struct.unpack_from("<I", after_data, 0x3CFA)[0] - struct.unpack_from("<I", before_data, 0x3CFA)[0] == 600
assert texts == []

def slice_info(segment, offset, length):
    code = segments[segment]["original"]
    return dict(segment=segment, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

trace = dict(name="remove-curse-normal-dagger", setup=dict(spellIndex=17, manaCost=4,
    castingTime=600, selectedHandle=handle, initialFlags=item[9], selectorMode=0x19,
    castSlice=slice_info(22, 0x00E4, 251), dispatcherSlice=slice_info(22, 0x01E0, 256),
    effectSlice=slice_info(22, 0x136C, 58)),
    before=dict(data=before_data.hex(), records=before_records),
    after=dict(data=after_data.hex(), records=after_records), statusCalls=texts,
    selectorModes=selector_modes)
trace["resultSha256"] = hashlib.sha256(json.dumps(trace, sort_keys=True,
    separators=(",", ":")).encode()).hexdigest()
result = dict(sourceSha256=hashlib.sha256(env["source"]).hexdigest(), traces=[trace], limits=[
    "Original C1 cast, dispatcher, scheduler and 10a8:136c curse mutation execute.",
    "The selector result is bounded to carried slot2 handle 0x6004; dialog cancellation, other item records and Windows presentation remain outside this trace."])
result["resultSha256"] = hashlib.sha256(bytes.fromhex(trace["resultSha256"])).hexdigest()
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, separators=(",", ":"))
print(json.dumps(dict(output=str(OUTPUT), resultSha256=result["resultSha256"],
                      traceSha256=trace["resultSha256"], selectorModes=selector_modes,
                      statusCalls=texts), indent=2))
