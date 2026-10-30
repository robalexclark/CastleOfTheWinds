"""Capture the original Episode I Clairvoyance cast, target and cancel paths."""
import contextlib, gzip, hashlib, io, json, runpy, struct, copy
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "clairvoyance-cast-episode-1.json.gz"
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name("check_spell_animations.py")))
globals().update({key: value for key, value in env.items() if not key.startswith("__")})

texts, captures, beeps = [], [], 0
cursor, proceed = (0, 0), True
fallback_animation = animation_hook

def slice_info(segment_index, offset, length):
    code = segments[segment_index]["original"]
    return dict(segmentIndex=segment_index, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

def casting_hook(cpu, address, size, user):
    global beeps
    sp = cpu.reg_read(UC_X86_REG_SP)
    args = 0xD0000 + sp + 4
    if address in stubs:
        module, ordinal = stubs[address]
        if module == 3:
            if ordinal == 17:
                pointer, segment = struct.unpack("<2H", cpu.mem_read(args, 4))
                cpu.mem_write((segment << 4) + pointer, struct.pack("<2h", *cursor))
                ret(4, 1); return
            if ordinal in (18, 19):
                captures.append("set" if ordinal == 18 else "release")
                ret(2 if ordinal == 18 else 0, 0 if ordinal == 18 else 1); return
            if ordinal == 104:
                beeps += 1; ret(2, 1); return
            if ordinal in (28, 29, 69, 158):
                ret(6 if ordinal in (28, 29) else 2 if ordinal == 69 else 4, 1); return
            if ordinal == 22:
                ret(2, 0); return
        if module == 2 and ordinal == 54:
            ret(8, 0); return
    if address == segments[11]["address"] + 0x1D72:
        assert struct.unpack("<3H", cpu.mem_read(args, 6)) == (4, 0x3F4, 0x3F5)
        ret(8, 6 if proceed else 7); return
    if address == segments[9]["address"] + 0xCA:
        _mode, pointer = struct.unpack("<2H", cpu.mem_read(args, 4))
        texts.append(bytes(cpu.mem_read(0xD0000 + pointer, 256)).split(b"\0")[0].decode("latin1"))
        ret(4); return
    presentation = {segments[20]["address"] + 0x1418: 6,
                    segments[9]["address"] + 0x57E: 2,
                    segments[0]["address"] + 0x1E2E: 2,
                    segments[0]["address"] + 0x1E46: 0,
                    segments[11]["address"] + 0x1628: 0}
    if address in presentation:
        ret(8 if address == segments[11]["address"] + 0x1628 else 0, presentation[address]); return
    fallback_animation(cpu, address, size, user)

store_hook.__globals__["hook"] = casting_hook
base_memory, base_heap, base_handle = bytes(cpu.mem_read(0, 0x100000)), copy.deepcopy(native["heap"]), native["next_handle"]
traces = []
for name, target, canceled in (("center-target", (10, 10), False),
                               ("edge-target", (5, 5), False),
                               ("cancel", None, True)):
    cpu.mem_write(0, base_memory); native["heap"].clear(); native["heap"].update(copy.deepcopy(base_heap)); native["next_handle"] = base_handle
    cpu.mem_write(0xD4CEA, b"-\0"); cpu.mem_write(0xD4CEE, b"-\0")
    cpu.mem_write(0xD4D00, struct.pack("<h", 20))
    cpu.mem_write(0xD0686, b"\x04"); cpu.mem_write(0xD0688, struct.pack("<h", 300))
    cpu.mem_write(0xD4EB6, b"\x01\0"); cpu.mem_write(0xD00B6, b"\x01\0")
    cpu.mem_write(0xD4EB2, struct.pack("<I", 0x12345678))
    for offset in (0x504, 0x506, 0x4154, 0x4DE0, 0x4CE6, 0x4E1E):
        cpu.mem_write(0xD0000 + offset, bytes(2))
    for object_index in range(1, 256):
        object_handle = struct.unpack("<H", cpu.mem_read(0xD4960 + object_index * 2, 2))[0]
        actor_handle = struct.unpack_from("<H", record(object_handle))[0] if object_handle else 0
        if actor_handle:
            pointer, _length = native["heap"][actor_handle]
            cpu.mem_write(0xD0000 + pointer + 10, b"\x0E\0")
    cpu.mem_write(0xD412C, struct.pack("<2H", 48 * 32, 40 * 32))
    cursor = (10 * 32 + 16, 10 * 32 + 16)
    texts.clear(); captures.clear(); beeps = 0
    before = dict(data=bytes(cpu.mem_read(0xD0000, 65536)).hex(), records={str(h): record(h).hex() for h in sorted(native["heap"])})
    call(22, 0xE4, [6])
    pending = dict(data=bytes(cpu.mem_read(0xD0000, 65536)).hex(), records={str(h): record(h).hex() for h in sorted(native["heap"])})
    start_texts = texts.copy()
    invalid = []
    for cursor in ((-1, 0), (1536, 10), (0, -1), (10, 1280)):
        texts.clear(); captures.clear(); beeps = 0
        call(22, 0x332, [])
        invalid.append(dict(cursor=cursor, data=bytes(cpu.mem_read(0xD0000, 65536)).hex(), beeps=beeps, captures=captures.copy()))
    if canceled:
        texts.clear(); captures.clear(); beeps = 0
        call(8, 0x4A4, [21])
        actual_target = None
    else:
        actual_target = target
        cursor = (target[0] * 32 + 16, target[1] * 32 + 16)
        texts.clear(); captures.clear(); beeps = 0
        call(22, 0x332, [])
    after = dict(data=bytes(cpu.mem_read(0xD0000, 65536)).hex(), records={str(h): record(h).hex() for h in sorted(native["heap"])})
    traces.append(dict(name=name, target=actual_target, canceled=canceled, before=before, pending=pending,
                       after=after, startTexts=start_texts, texts=texts.copy(), captures=captures.copy(),
                       beeps=beeps, invalid=invalid))

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), traces=traces,
              instructionSlices=[slice_info(segment, offset, length) for segment, offset, length in
                                 ((22, 0x00E4, 0xFB), (22, 0x01E0, 0x100), (22, 0x07B4, 0x52),
                                  (22, 0x0332, 0x11B), (22, 0x0E20, 0x6F), (22, 0x2F12, 0xE9),
                                  (11, 0x1D72, 0x12), (11, 0x0252, 0x18), (11, 0x0066, 0x30),
                                  (11, 0x10B8, 0x13), (11, 0x0BB0, 0x26))],
              limitations=["Executes original Episode I cast, target start, target input, reveal effect and scheduler instructions.",
                           "Cursor, USER/GDI, clock and actor presentation boundaries are shimmed; the captured map is the native 48 by 40 test world.",
                           "Mana and learned-spell records are synthetic. Active actor turns and Windows/browser presentation are not covered."])
with OUTPUT.open("wb") as compressed:
    with gzip.GzipFile(fileobj=compressed, mode="wb", mtime=0) as output:
        output.write(json.dumps(result, separators=(",", ":")).encode())
print(json.dumps({"output": str(OUTPUT), "traces": len(traces),
                  "compressedSha256": hashlib.sha256(OUTPUT.read_bytes()).hexdigest()}, indent=2))
