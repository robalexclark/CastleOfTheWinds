"""Capture CASTLE2 level-zero paint after its captured native application-save reload."""
import gzip
import hashlib
import json
import runpy
import struct
from pathlib import Path

from unicorn.x86_const import *

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
APP_SAVE = EVIDENCE / "episode-2-application-save-page15-oracle.json"
SCENE = EVIDENCE / "episode-2-scene-oracle.json.gz"

# Reuse the existing native painter's shims and API map, then paint the exact reloaded segment.
paint = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_scene.py"))
with APP_SAVE.open(encoding="utf-8") as stream:
    reload_trace = json.load(stream)
assert reload_trace["episodeTwoExecutableSha256"] == paint["SOURCE_HASH"]
data = bytes.fromhex(reload_trace["loadedData"])
assert len(data) == 0x10000
cpu, heap = paint["cpu"], paint["heap"]
cpu.mem_write(paint["DATA_BASE"], data)
heap.clear()
for allocation in reload_trace["loadedAllocations"]:
    handle, pointer, length = allocation["handle"], allocation["pointer"], allocation["length"]
    record = bytes.fromhex(allocation["record"])
    assert len(record) == length and pointer + length <= 0x10000
    heap[handle] = (pointer, length)
    cpu.mem_write(paint["DATA_BASE"] + pointer, record)

for state_name in ("brush_by_handle", "brush_info", "brush_specs", "bitmap_by_handle", "bitmap_dimensions",
                   "icon_by_handle", "brush_origins", "selected", "current_points"):
    paint[state_name].clear()
paint["operations"].clear()
paint["calls"].clear()
paint["next_handles"].update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
paint["PAINT_WIDTH"] = paint["PAINT_HEIGHT"] = 48 * 32
paint["invoke"](1, 0x04CA)
assert cpu.reg_read(UC_X86_REG_AX) == 1
cpu.mem_write(paint["DATA_BASE"] + 0x4EF4, bytes(26 * 2))
paint["invoke"](17, 0x21AA)
gender = cpu.mem_read(paint["DATA_BASE"] + 0x4E28, 1)[0]
icon_handle = paint["new_handle"]("icon")
paint["icon_by_handle"][icon_handle] = 0x144 - int(gender == 0)
cpu.mem_write(paint["DATA_BASE"] + 0x4E2A, struct.pack("<H", icon_handle))
for offset in (0x4A64, 0x4E6E, 0x4EE4, 0x3D06):
    cpu.mem_write(paint["DATA_BASE"] + offset, struct.pack("<H", 48))
for index in range(1, 20):
    handle = struct.unpack("<H", cpu.mem_read(paint["DATA_BASE"] + 0x3D0E + index * 2, 2))[0]
    assert handle in paint["brush_info"], ("unmapped native terrain brush", index, hex(handle))
    paint["brush_by_handle"].setdefault(handle, index)
    paint["brush_specs"][index] = paint["describe_brush"](handle, index)
paint["invoke"](17, 0x03E0, (0, 1))
operations = paint["operations"].copy()
assert operations
missing = sorted({operation[1] for operation in operations if operation[0] == 3 and operation[1] not in paint["bitmap_sizes"]})
unknown = [operation for operation in operations if operation[0] in (1, 3, 4) and operation[1] == 0]
assert not missing and not unknown, (missing, unknown[:4])

objects = []
for item in reload_trace["loadedObjects"]:
    handle = item["handle"]
    assert handle in heap
    objects.append({"index": item["index"], "handle": handle, "recordHex": item["record"]})
encoded = json.dumps(operations, separators=(",", ":")).encode("ascii")
frame = {
    "loadResultSha256": hashlib.sha256(data).hexdigest(),
    "mapSha256": hashlib.sha256(data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "objects": objects,
    "paintRect": [0, 0, 48 * 32, 48 * 32],
    "operations": operations,
    "operationCount": len(operations),
    "simpleOperationSha256": hashlib.sha256(encoded).hexdigest(),
    "brushes": [paint["brush_specs"][key] for key in sorted({operation[1] for operation in operations if operation[0] in (1, 4)})],
    "nativeCalls": paint["calls"].copy(),
    "emulator": "Unicorn UC_MODE_16 executes the native CASTLE2 application-save reload fixture's level-zero data and original 1088:03e0 painter. Win16 display, resource handles, PAINTSTRUCT, text metrics and GDI primitives use the existing bounded shims.",
    "limitations": ["Captured page15-imported variant1 save after native reload; zero scroll and normal color only.",
                    "The preloaded loader's 28th start-area row has no recorded allocation; its native control flow remains unexplained.",
                    "Viewport bounds use a synthetic full-map PAINTSTRUCT rectangle; original GDI pixels and browser equivalence remain unverified."],
}
with gzip.open(SCENE, "rt", encoding="utf-8") as stream:
    oracle = json.load(stream)
oracle["postApplicationSaveLevelZero"] = frame
# Capture the same native painter on a fresh-process load, whose loader rebuilds all 33 object slots.
cold = reload_trace["coldLoad"]
cold_data = bytes.fromhex(cold["loadedData"])
cpu.mem_write(paint["DATA_BASE"], cold_data)
heap.clear()
for allocation in cold["loadedAllocations"]:
    handle, pointer, length = allocation["handle"], allocation["pointer"], allocation["length"]
    record = bytes.fromhex(allocation["record"])
    assert len(record) == length and pointer + length <= 0x10000
    heap[handle] = (pointer, length)
    cpu.mem_write(paint["DATA_BASE"] + pointer, record)
for state_name in ("brush_by_handle", "brush_info", "brush_specs", "bitmap_by_handle", "bitmap_dimensions",
                   "icon_by_handle", "brush_origins", "selected", "current_points"):
    paint[state_name].clear()
paint["operations"].clear()
paint["calls"].clear()
paint["next_handles"].update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
paint["PAINT_WIDTH"] = paint["PAINT_HEIGHT"] = 48 * 32
paint["invoke"](1, 0x04CA)
assert cpu.reg_read(UC_X86_REG_AX) == 1
cpu.mem_write(paint["DATA_BASE"] + 0x4EF4, bytes(26 * 2))
paint["invoke"](17, 0x21AA)
gender = cpu.mem_read(paint["DATA_BASE"] + 0x4E28, 1)[0]
icon_handle = paint["new_handle"]("icon")
paint["icon_by_handle"][icon_handle] = 0x144 - int(gender == 0)
cpu.mem_write(paint["DATA_BASE"] + 0x4E2A, struct.pack("<H", icon_handle))
for offset in (0x4A64, 0x4E6E, 0x4EE4, 0x3D06):
    cpu.mem_write(paint["DATA_BASE"] + offset, struct.pack("<H", 48))
for index in range(1, 20):
    handle = struct.unpack("<H", cpu.mem_read(paint["DATA_BASE"] + 0x3D0E + index * 2, 2))[0]
    assert handle in paint["brush_info"], ("unmapped cold-load terrain brush", index, hex(handle))
    paint["brush_by_handle"].setdefault(handle, index)
    paint["brush_specs"][index] = paint["describe_brush"](handle, index)
paint["invoke"](17, 0x03E0, (0, 1))
cold_operations = paint["operations"]
assert cold_operations
missing = sorted({operation[1] for operation in cold_operations if operation[0] == 3 and operation[1] not in paint["bitmap_sizes"]})
unknown = [operation for operation in cold_operations if operation[0] in (1, 3, 4) and operation[1] == 0]
assert not missing and not unknown, (missing, unknown[:4])
cold_objects = [{"index": item["index"], "handle": item["handle"], "recordHex": item["record"]}
                for item in cold["loadedObjects"]]
cold_encoded = json.dumps(cold_operations, separators=(",", ":")).encode("ascii")
cold_frame = {
    "loadResultSha256": hashlib.sha256(cold_data).hexdigest(),
    "mapSha256": hashlib.sha256(cold_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "objects": cold_objects,
    "paintRect": [0, 0, 48 * 32, 48 * 32],
    "operations": cold_operations,
    "operationCount": len(cold_operations),
    "simpleOperationSha256": hashlib.sha256(cold_encoded).hexdigest(),
    "brushes": [paint["brush_specs"][key] for key in sorted({operation[1] for operation in cold_operations if operation[0] in (1, 4)})],
    "nativeCalls": paint["calls"],
    "emulator": "Unicorn UC_MODE_16 executes the original CASTLE2 initial-data application-save reload and level-zero painter. Win16 display, resource handles, PAINTSTRUCT, text metrics and GDI primitives use the existing bounded shims.",
    "limitations": ["Captured cold-start load of the page15-imported variant1 save; zero scroll and normal color only.",
                    "The native stream is one captured save; other cache layouts and modified start-area object states remain unverified.",
                    "The 48 by 48 viewport is synthetic; original Windows GDI pixels and browser equivalence remain unverified."],
}
oracle["postApplicationSaveColdStartLevelZero"] = cold_frame
with gzip.open(SCENE, "wt", encoding="utf-8") as stream:
    json.dump(oracle, stream, indent=2)
    stream.write("\n")
print(json.dumps({"mapSha256": frame["mapSha256"], "objects": len(objects), "operations": len(operations),
                  "operationsSha256": frame["simpleOperationSha256"],
                  "coldMapSha256": cold_frame["mapSha256"], "coldObjects": len(cold_objects),
                  "coldOperations": len(cold_operations), "coldOperationsSha256": cold_frame["simpleOperationSha256"],
                  "output": str(SCENE)}, indent=2))
