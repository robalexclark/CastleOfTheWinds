"""Capture original Episode I rest-for-health with no scheduled creatures or queued input."""
import contextlib, copy, gzip, hashlib, io, json, runpy, struct
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-1-health-rest-oracle.json.gz"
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
message_probes, messages, updates, scheduler_calls, scan_calls = [], [], 0, 0, 0

def rest_hook(cpu, address, size, user):
    global updates, scheduler_calls, scan_calls
    if address == segments[11]["address"] + 0x0BB0:
        scheduler_calls += 1
    if address == segments[7]["address"] + 0x1000:
        scan_calls += 1
    if address == segments[9]["address"] + 0x00CA:
        sp = cpu.reg_read(env["UC_X86_REG_SP"])
        mode, pointer = struct.unpack("<2H", cpu.mem_read(0xD0000 + sp + 4, 4))
        messages.append(bytes(cpu.mem_read(0xD0000 + pointer, 256)).split(b"\0")[0].decode("latin1"))
        ret(4)
        return
    if address in stubs:
        module, ordinal = stubs[address]
        name = user_names.get(ordinal) if module == 3 else None
        if name == "PEEKMESSAGE":
            sp = cpu.reg_read(env["UC_X86_REG_SP"])
            message_probes.append(bytes(cpu.mem_read(0xD0000 + sp + 4, 14)).hex())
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
for name, health, maximum in (("recover-zero-to-three", 0, 3), ("already-full", 3, 3), ("recover-two-to-three", 2, 3)):
    cpu.mem_write(0, base_memory)
    env["heap"].clear(); env["heap"].update(copy.deepcopy(base_heap)); env["next_handle"] = base_handle
    data = bytearray(cpu.mem_read(0xD0000, 0x10000))
    struct.pack_into("<H", data, 0x4CFC, health)
    struct.pack_into("<H", data, 0x4CFE, maximum)
    struct.pack_into("<H", data, 0x4D00, 0)
    struct.pack_into("<H", data, 0x4D02, 3)
    struct.pack_into("<I", data, 0x3CFA, 0)
    data[0x4C52:0x4C59] = bytes(7)
    cpu.mem_write(0xD0000, bytes(data))
    before = bytes(data)
    records_before = {str(handle): bytes(cpu.mem_read(0xD0000 + pointer, size)).hex() for handle, (pointer, size) in sorted(env["heap"].items())}
    start_messages, start_updates, start_steps, start_scans = len(message_probes), updates, scheduler_calls, scan_calls
    call(8, 0x0F62, [])
    after = bytes(cpu.mem_read(0xD0000, 0x10000))
    records = {str(handle): bytes(cpu.mem_read(0xD0000 + pointer, size)).hex() for handle, (pointer, size) in sorted(env["heap"].items())}
    traces.append(dict(name=name, before=before.hex(), after=after.hex(), recordsBefore=records_before, records=records,
                       nextHandle=env["next_handle"], messages=[], messageProbes=message_probes[start_messages:], updates=updates - start_updates,
                       schedulerCalls=scheduler_calls - start_steps, scanCalls=scan_calls - start_scans))

def recover_visible_case(name, actor_x, clear_visible_flag=False, opaque_between=False):
    global updates, scheduler_calls, scan_calls
    cpu.mem_write(0, base_memory)
    env["heap"].clear(); env["heap"].update(copy.deepcopy(base_heap)); env["next_handle"] = base_handle
    data = bytearray(cpu.mem_read(0xD0000, 0x10000))
    struct.pack_into("<H", data, 0x4CFC, 0)
    struct.pack_into("<H", data, 0x4CFE, 1)
    struct.pack_into("<H", data, 0x4D00, 0)
    struct.pack_into("<H", data, 0x4D02, 3)
    struct.pack_into("<I", data, 0x3CFA, 0)
    data[0x4C52:0x4C59] = bytes(7)
    player_x, player_y = data[0x4D1D], data[0x4D1C]
    actor_y = player_y
    if opaque_between:
        opaque = next(tile for tile in range(256) if segments[20]["original"][0x10E + tile * 4] & 0x40)
        data[0xCE2 + (actor_y * 64 + player_x + 1) * 3] = opaque
    cpu.mem_write(0xD0000, bytes(data))
    call(20, 0x0E20, [54, 0, 0])
    actor_handle = cpu.reg_read(env["UC_X86_REG_AX"])
    actor_pointer, actor_size = env["heap"][actor_handle]
    actor = bytearray(cpu.mem_read(0xD0000 + actor_pointer, actor_size))
    actor[10] = 0
    actor[22] = actor_y
    actor[23] = actor_x
    struct.pack_into("<I", actor, 14, 0x7FFFFFFF)
    cpu.mem_write(0xD0000 + actor_pointer, bytes(actor))
    # The native constructor allocates this actor without updating the Python shim's cursor.
    list_handle = actor_handle + 2
    env["next_handle"] = list_handle + 2
    list_pointer = 0x7000 + (list_handle - 0x6000) // 2 * 512
    listing = struct.pack("<3H", 1, 1, actor_handle)
    env["heap"][list_handle] = (list_pointer, len(listing))
    cpu.mem_write(0xD0000 + list_handle, struct.pack("<H", list_pointer))
    cpu.mem_write(0xD0000 + list_pointer, listing)
    cpu.mem_write(0xD0000 + 0x4EBA, struct.pack("<H", list_handle))
    actor_cell = 0xCE2 + (actor_y * 64 + actor_x) * 3
    cell = bytearray(cpu.mem_read(0xD0000 + actor_cell, 3))
    if clear_visible_flag: cell[1] &= 0xFB
    cpu.mem_write(0xD0000 + actor_cell, bytes(cell))
    before = bytes(cpu.mem_read(0xD0000, 0x10000))
    records_before = {str(handle): bytes(cpu.mem_read(0xD0000 + pointer, size)).hex()
                      for handle, (pointer, size) in sorted(env["heap"].items())}
    start_messages, start_probes = len(messages), len(message_probes)
    start_updates, start_steps, start_scans = updates, scheduler_calls, scan_calls
    call(8, 0x0F62, [])
    after = bytes(cpu.mem_read(0xD0000, 0x10000))
    records = {str(handle): bytes(cpu.mem_read(0xD0000 + pointer, size)).hex()
               for handle, (pointer, size) in sorted(env["heap"].items())}
    traces.append(dict(name=name, before=before.hex(), after=after.hex(), recordsBefore=records_before, records=records,
                       nextHandle=env["next_handle"], messages=messages[start_messages:], messageProbes=message_probes[start_probes:],
                       updates=updates - start_updates, schedulerCalls=scheduler_calls - start_steps,
                       scanCalls=scan_calls - start_scans))

recover_visible_case("visible-near-actor-interrupts", 14)
recover_visible_case("distant-actor-outside-display-range", 26, clear_visible_flag=True)
recover_visible_case("distant-actor-visible-cell-interrupts", 26)
recover_visible_case("opaque-tile-hides-near-actor", 15, opaque_between=True)

def slice_info(segment, offset, length):
    code = segments[segment]["original"]
    return dict(segment=segment + 1, offset=offset, length=length,
                sha256=hashlib.sha256(code[offset:offset + length]).hexdigest())

result = dict(sourceSha256=hashlib.sha256(source).hexdigest(), traces=traces,
              instructionSlices=[slice_info(7, 0x0F62, 0x9D), slice_info(7, 0x1000, 0xB2),
                                 slice_info(11, 0x0BB0, 0x3A1), slice_info(8, 0x057E, 0x31),
                                 slice_info(8, 0x0298, 0x26), slice_info(0, 0x1E46, 0x18)],
              limitations=["Calls original 1038:0f62, 1038:1000 and 1058:0bb0 from the native opening-world constructor state with the empty scheduled-creature list. USER UpdateWindow is presentation-shimmed; PeekMessage returns empty after the native six-word call site.",
                           "Captures health 0 to 3, already-full and 2 to 3, plus a native species54 roster for visible, hidden, out-of-range and opaque-line-of-sight cases. Queued user input and Windows drawing/input behavior are not covered."])
with OUTPUT.open("wb") as compressed:
    with gzip.GzipFile(fileobj=compressed, mode="wb", mtime=0) as output:
        output.write(json.dumps(result, separators=(",", ":")).encode())
print(json.dumps(dict(output=str(OUTPUT), traces=len(traces),
                      compressedSha256=hashlib.sha256(OUTPUT.read_bytes()).hexdigest(),
                      healthAfter=[struct.unpack_from("<H", bytes.fromhex(t["after"]), 0x4CFC)[0] for t in traces],
                      clocksAfter=[struct.unpack_from("<I", bytes.fromhex(t["after"]), 0x3CFA)[0] for t in traces],
                      schedulerCalls=[t["schedulerCalls"] for t in traces], scanCalls=[t["scanCalls"] for t in traces],
                      updateCounts=[t["updates"] for t in traces], peekCounts=[len(t["messageProbes"]) for t in traces],
                      messages=[t["messages"] for t in traces]), indent=2))
