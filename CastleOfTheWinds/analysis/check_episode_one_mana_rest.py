"""Capture the original Episode I rest-for-mana handler with an empty message queue."""
import contextlib, copy, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-1-mana-rest-oracle.json.gz"
source = (ROOT / "castwind/castle1/CASTLE1.EXE").read_bytes()
assert hashlib.sha256(source).hexdigest() == "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0"

with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_opening_world.py"))
cpu, segments, stubs = env["cpu"], env["segments"], env["stubs"]
call, ret, original_hook = env["call"], env["ret"], env["hook"]
exports = ET.parse("/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16/user.exports").getroot()
user_names = {int(row.attrib["ORDINAL"]): row.attrib["NAME"] for row in exports}
user_purge = {int(row.attrib["ORDINAL"]): int(row.attrib.get("PURGE", 0)) for row in exports}
base_memory = bytes(cpu.mem_read(0, 0x100000))
base_heap, base_handle = copy.deepcopy(env["heap"]), env["next_handle"]
message_probes, updates = [], 0

def rest_hook(cpu, address, size, user):
    global updates
    if address in stubs:
        module, ordinal = stubs[address]
        name = user_names.get(ordinal) if module == 3 else None
        if name == "PEEKMESSAGE":
            sp = cpu.reg_read(env["UC_X86_REG_SP"])
            message_probes.append(bytes(cpu.mem_read(0xD0000 + sp + 4, 14)).hex())
            # Native caller pushes six words for this call; the export table's purge count is not its stack width.
            ret(12, 0)
            return
        if name == "UPDATEWINDOW":
            updates += 1
            ret(user_purge[ordinal], 1)
            return
    original_hook(cpu, address, size, user)

cpu.hook_del(env["hook_handle"])
cpu.hook_add(env["UC_HOOK_CODE"], rest_hook)
traces = []
for name, mana, maximum, flags in (("recover-to-five", 0, 5, 1), ("already-full", 5, 5, 1), ("recover-one", 4, 5, 0)):
    cpu.mem_write(0, base_memory)
    env["heap"].clear(); env["heap"].update(copy.deepcopy(base_heap)); env["next_handle"] = base_handle
    data = bytearray(cpu.mem_read(0xD0000, 0x10000))
    struct.pack_into("<H", data, 0x4D00, mana)
    struct.pack_into("<H", data, 0x4D02, maximum)
    data[0x4EB7] = flags & 0xBF
    struct.pack_into("<I", data, 0x3CFA, 0)
    data[0x4C52:0x4C59] = bytes(7)
    cpu.mem_write(0xD0000, bytes(data))
    before = bytes(data)
    records_before = {str(handle): bytes(cpu.mem_read(pointer, size)).hex() for handle, (pointer, size) in sorted(env["heap"].items())}
    start_messages, start_updates = len(message_probes), updates
    call(8, 0x10CE, [])
    after = bytes(cpu.mem_read(0xD0000, 0x10000))
    records = {str(handle): bytes(cpu.mem_read(pointer, size)).hex() for handle, (pointer, size) in sorted(env["heap"].items())}
    traces.append(dict(name=name, before=before.hex(), after=after.hex(), recordsBefore=records_before, records=records,
                       messageProbes=message_probes[start_messages:], updates=updates - start_updates))

def slice_info(segment, offset, length):
    code = segments[segment]["original"]
    return dict(segment=segment + 1, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), traces=traces,
              instructionSlices=[slice_info(7, 0x10CE, 0x94), slice_info(10, 0x0BB0, 0x3A1),
                                 slice_info(8, 0x057E, 0x31), slice_info(0, 0x1E46, 0x18)],
              limitations=["Calls original 1038:10ce and 1058:0bb0 from the native opening-world state. USER UpdateWindow is presentation-shimmed; PeekMessage returns empty after the native six-word call site.",
                           "Captures mana 0 to 5, already-full and one-to-five cases. Active user input, active creature interruption and other actor rosters are not covered."])
with OUTPUT.open("wb") as compressed:
    with gzip.GzipFile(fileobj=compressed, mode="wb", mtime=0) as output:
        output.write(json.dumps(result, separators=(",", ":")).encode())
print(json.dumps(dict(output=str(OUTPUT), traces=len(traces),
                      compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      manaAfter=[struct.unpack_from("<H", bytes.fromhex(t["after"]), 0x4D00)[0] for t in traces],
                      clocksAfter=[struct.unpack_from("<I", bytes.fromhex(t["after"]), 0x3CFA)[0] for t in traces],
                      updateCounts=[t["updates"] for t in traces],
                      peekCounts=[len(t["messageProbes"]) for t in traces]), indent=2))
