"""Trace CASTLE2's native level-zero painter with bounded Win16 GDI shims."""
import gzip
import hashlib
import json
import re
import runpy
import struct
from pathlib import Path

from unicorn import UC_HOOK_CODE
from unicorn.x86_const import *

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
SOURCE = ROOT / "castwind/castle2/CASTLE2.EXE"
OUTPUT = EVIDENCE / "episode-2-scene-oracle.json.gz"
LEVEL_ONE_OUTPUT = EVIDENCE / "episode-2-level1-scene-oracle.json.gz"
RETURN_OUTPUT = EVIDENCE / "episode-2-level1-return-oracle.json.gz"
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
DATA_BASE = 0xD0000
PAINT_WIDTH = PAINT_HEIGHT = 48 * 32
STOP = 0x2F00
DC = 0x2222

# Reuse the fresh native world and its real 41 movable records.
n = runpy.run_path(str(ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"))
cpu, segments, heap = n["cpu"], n["segments"], n["heap"]
transition_data = n["transition_data_after"]
transition_heap = dict(heap)
transition_allocations = n["transition_allocations"]
transition_result = n["transition_result"]
assert hashlib.sha256(SOURCE.read_bytes()).hexdigest() == SOURCE_HASH
for hook in list(cpu._callbacks):
    cpu.hook_del(hook)
cpu.mem_write(DATA_BASE, n["movement_start_data"])
heap.clear()
heap.update(n["movement_start_heap"])

# Win16 GDI handles are symbolic; resource and color mappings come from native initialization.
brush_by_handle = {}
brush_info = {}
brush_specs = {}
bitmap_by_handle = {}
bitmap_dimensions = {}
font_handles = set()
icon_by_handle = {}
brush_origins = {}
next_handles = {"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200}


def new_handle(kind):
    handle = next_handles[kind]
    next_handles[kind] += 2
    return handle


def color_hex(color):
    return f"#{color & 0xff:02x}{(color >> 8) & 0xff:02x}{(color >> 16) & 0xff:02x}"


def register_brush(handle, kind, value, logical_id):
    brush_by_handle[handle] = logical_id
    brush_info[handle] = (kind, value)
    brush_specs[logical_id] = {"id": logical_id, "kind": kind, "value": value}


def describe_brush(handle, logical_id):
    kind, value = brush_info[handle]
    if kind == "stock":
        stock_colors = {0: 0xFFFFFF, 1: 0xC0C0C0, 2: 0x808080, 3: 0x404040, 4: 0, 5: None}
        kind, value = ("pen", 0) if value == 7 else ("color", stock_colors.get(value))
    return {"id": logical_id, "kind": kind, "value": value}

api_names = {}
segment_selectors = {}
for inventory in EVIDENCE.glob("episode-2-*/inventory.tsv"):
    for line in inventory.read_text().splitlines():
        fields = line.split("\t")
        if len(fields) > 2 and fields[0] == "FUNCTION" and fields[1].startswith("32f0:"):
            api_names[int(fields[1].split(":")[1], 16)] = fields[2]
        if len(fields) > 2 and fields[0] == "BLOCK" and fields[1].startswith("Code"):
            match = re.match(r"Code(\d+)", fields[1])
            if match:
                segment = int(fields[2].split(":")[0], 16)
                segment_selectors[segment] = segments[int(match.group(1)) - 1]["address"] >> 4

call_names = {}
for assembly in EVIDENCE.glob("episode-2-*/*.asm"):
    for line in assembly.read_text().splitlines():
        match = re.match(r"([0-9a-f]+):([0-9a-f]+)\t([0-9a-f]+)\tCALLF 0x32f0:([0-9a-f]+)$", line)
        if match:
            segment, site, raw, target = (int(value, 16) for value in match.groups())
            if target in api_names and segment in segment_selectors:
                call_names[(segment_selectors[segment], site + len(match.group(3)) // 2)] = api_names[target]

manifest = json.loads((ROOT / "CastleOfTheWinds/recovered/episode-2/manifest.json").read_text())
source = SOURCE.read_bytes()
bitmap_sizes = {}
for resource in manifest["Resources"]:
    if resource["Type"] == "bitmap":
        bitmap_sizes[int(resource["Name"])] = struct.unpack_from("<ii", source, resource["Offset"] + 4)

pop_bytes = {
    "BEGINPAINT": 6, "ENDPAINT": 6, "GETDC": 2, "RELEASEDC": 4,
    "SETRECT": 12, "FILLRECT": 8, "DRAWICON": 8, "LOADICON": 6, "GETSTOCKOBJECT": 2,
    "GETOBJECT": 8, "SELECTOBJECT": 4, "BITBLT": 20, "STRETCHBLT": 24,
    "MOVETO": 6, "LINETO": 6, "CREATECOMPATIBLEDC": 2,
    "CREATECOMPATIBLEBITMAP": 6, "DELETEOBJECT": 2, "DELETEDC": 2,
    "OFFSETRECT": 8, "UNREALIZEOBJECT": 2, "DPTOLP": 8, "LPTODP": 8,
    "CLIENTTOSCREEN": 6, "SETBRUSHORG": 6, "LOCALLOCK": 2, "LOCALUNLOCK": 2,
    "GETVERSION": 0, "LOADBITMAP": 6, "CREATEPATTERNBRUSH": 2, "CREATESOLIDBRUSH": 4,
    "LOADCURSOR": 6, "GETSYSTEMMETRICS": 2, "GETTEXTMETRICS": 6, "GETDEVICECAPS": 4,
    "CREATEPEN": 8, "LOADMENU": 6, "GETSYSCOLOR": 2, "LSTRCPY": 8, "CREATEFONTINDIRECT": 4,
    "SETMAPMODE": 4, "SETWINDOWEXT": 6, "SETVIEWPORTEXT": 6, "SETSTRETCHBLTMODE": 4,
}
selected = {}
current_points = {}
operations = []
unresolved_bitmap_calls = []
calls = []


def far_pointer(offset, segment):
    return segment * 16 + offset


def return_from_api(pop, ax=0):
    sp = cpu.reg_read(UC_X86_REG_SP)
    ip, cs = struct.unpack("<HH", cpu.mem_read(DATA_BASE + sp, 4))
    cpu.reg_write(UC_X86_REG_AX, ax)
    cpu.reg_write(UC_X86_REG_SP, sp + 4 + pop)
    cpu.reg_write(UC_X86_REG_CS, cs)
    cpu.reg_write(UC_X86_REG_IP, ip)


def api_hook(cpu, address, size, unused):
    if address == stop_address:
        cpu.emu_stop()
        return
    if address not in n["stubs"]:
        return
    sp = cpu.reg_read(UC_X86_REG_SP)
    return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(DATA_BASE + sp, 4))
    name = call_names.get((return_cs, return_ip))
    pop = pop_bytes.get(name)
    if pop is None:
        raise RuntimeError(("unhandled native scene import", name, n["stubs"][address], hex(return_cs), hex(return_ip)))
    args = struct.unpack("<" + "H" * (pop // 2), cpu.mem_read(DATA_BASE + sp + 4, pop))
    calls.append([name, *args])
    if name == "BEGINPAINT":
        offset, segment, _window = args
        cpu.mem_write(far_pointer(offset + 4, segment), struct.pack("<4H", 0, 0, PAINT_WIDTH, PAINT_HEIGHT))
        selected[DC] = 0xA007
        ax = DC
    elif name == "GETDC":
        selected[DC] = 0xA007
        ax = DC
    elif name == "CREATECOMPATIBLEDC":
        ax = new_handle("dc")
        selected[ax] = 0xA007
    elif name == "CREATECOMPATIBLEBITMAP":
        height, width, _dc = args
        ax = new_handle("bitmap")
        bitmap_dimensions[ax] = (width, height)
        selected[args[2]] = ax
    elif name == "GETSTOCKOBJECT":
        stock = args[0]
        ax = 0xA000 + stock
        if stock == 7:
            logical_id = 0x8007
        else:
            logical_id = 0x9000 + stock
        brush_by_handle[ax] = logical_id
        brush_info[ax] = ("stock", stock)
        brush_specs[logical_id] = describe_brush(ax, logical_id)
    elif name == "GETVERSION":
        ax = 0x0103
    elif name == "LOADBITMAP":
        resource = args[0]
        if resource not in bitmap_sizes:
            raise RuntimeError(("unknown native bitmap resource", resource, args))
        ax = new_handle("bitmap")
        bitmap_by_handle[ax] = resource
    elif name == "CREATEPATTERNBRUSH":
        bitmap = args[0]
        resource = bitmap_by_handle.get(bitmap)
        if resource is None:
            raise RuntimeError(("pattern brush source is not a loaded bitmap", bitmap, args))
        ax = new_handle("brush")
        register_brush(ax, "bitmap", resource, 0x9200 + (ax - 0x7000) // 2)
    elif name == "CREATESOLIDBRUSH":
        color = args[0] | (args[1] << 16)
        ax = new_handle("brush")
        register_brush(ax, "color", color, 0x9100 + (ax - 0x7000) // 2)
    elif name == "CREATEPEN":
        style, width, low, high = args[3], args[2], args[0], args[1]
        color = low | (high << 16)
        ax = new_handle("brush")
        register_brush(ax, "pen", color, 0x9300 + (ax - 0x7000) // 2)
    elif name == "LOADICON":
        resource = args[0]
        ax = new_handle("icon")
        icon_by_handle[ax] = resource
    elif name in ("LOADCURSOR", "LOADMENU"):
        ax = new_handle("other")
    elif name == "GETSYSTEMMETRICS":
        ax = (640, 480)[min(args[0], 1)]
    elif name == "GETDEVICECAPS":
        ax = 256 if args[0] == 0x18 else 1
    elif name == "GETSYSCOLOR":
        ax = 0xC0C0
        cpu.reg_write(UC_X86_REG_DX, 0)
    elif name == "GETTEXTMETRICS":
        offset, segment, _dc = args
        metrics = bytearray(24)
        struct.pack_into("<hhhhhh", metrics, 0, 16, 12, 12, 8, 8, 8)
        cpu.mem_write(far_pointer(offset, segment), bytes(metrics))
        ax = 1
    elif name == "LSTRCPY":
        source, source_segment, destination, destination_segment = args
        raw = bytearray()
        while len(raw) < 256:
            value = cpu.mem_read(far_pointer(source + len(raw), source_segment), 1)[0]
            raw.append(value)
            if value == 0:
                break
        else:
            raise RuntimeError("native font string is not terminated")
        cpu.mem_write(far_pointer(destination, destination_segment), bytes(raw))
        ax = destination
    elif name == "CREATEFONTINDIRECT":
        ax = new_handle("other")
        font_handles.add(ax)
    elif name in ("ENDPAINT", "RELEASEDC", "LOCALUNLOCK", "OFFSETRECT", "UNREALIZEOBJECT", "DELETEOBJECT", "DELETEDC",
                  "DPTOLP", "LPTODP", "CLIENTTOSCREEN", "SETMAPMODE", "SETWINDOWEXT", "SETVIEWPORTEXT",
                  "SETSTRETCHBLTMODE"):
        ax = 1
    elif name == "SETBRUSHORG":
        y, x, dc = args
        brush_origins[dc] = (x, y)
        ax = 1
    elif name == "LOCALLOCK":
        handle = args[0]
        ax = heap[handle][0] if handle in heap else 0
    elif name == "SETRECT":
        bottom, right, top, left, offset, segment = args
        cpu.mem_write(far_pointer(offset, segment), struct.pack("<4H", left, top, right, bottom))
        ax = 1
    elif name == "FILLRECT":
        brush, offset, segment, hdc = args
        left, top, right, bottom = struct.unpack("<4h", cpu.mem_read(far_pointer(offset, segment), 8))
        resource = brush_by_handle.get(brush, 0)
        kind, _value = brush_info.get(brush, ("", None))
        operation = [1, resource, left, top, right - left, bottom - top]
        if kind == "bitmap":
            operation.extend(brush_origins.get(hdc, (0, 0)))
        operations.append(operation)
        ax = 1
    elif name == "DRAWICON":
        icon, y, x, _hdc = args
        operations.append([2, icon_by_handle.get(icon, icon), x, y, 32, 32])
        ax = 1
    elif name == "GETOBJECT":
        offset, segment, _size, handle = args
        resource = bitmap_by_handle.get(handle)
        width, height = bitmap_dimensions.get(handle, bitmap_sizes.get(resource, (32, 32)))
        cpu.mem_write(far_pointer(offset, segment), struct.pack("<hhhhBBI", 0, width, height, width, 1, 4, 0))
        ax = 14
    elif name == "SELECTOBJECT":
        handle, dc = args
        if handle not in bitmap_by_handle and handle not in bitmap_dimensions and handle not in brush_by_handle and handle not in font_handles and handle != 0xA007:
            ax = 0
        else:
            ax = selected.get(dc, 0x7FFF)
            selected[dc] = handle
    elif name == "MOVETO":
        y, x, dc = args
        current_points[dc] = (x, y)
        ax = 1
    elif name == "LINETO":
        y, x, dc = args
        x0, y0 = current_points.get(dc, (x, y))
        operations.append([4, brush_by_handle.get(selected.get(dc, 0), 0), x0, y0, x - x0, y - y0])
        current_points[dc] = (x, y)
        ax = 1
    elif name == "BITBLT":
        rop_low, rop_high, _source_y, _source_x, source_dc, source_height, source_width, dest_y, dest_x, _dest_dc = args
        bitmap_handle = selected.get(source_dc, 0)
        resource = bitmap_by_handle.get(bitmap_handle)
        if resource is None:
            unresolved_bitmap_calls.append([name, bitmap_handle, *args])
        operations.append([3, resource or 0, dest_x, dest_y, source_width, source_height])
        ax = 1
    elif name == "STRETCHBLT":
        rop_low, rop_high, source_height, source_width, source_y, source_x, source_dc, dest_height, dest_width, dest_y, dest_x, _dest_dc = args
        bitmap_handle = selected.get(source_dc, 0)
        resource = bitmap_by_handle.get(bitmap_handle)
        if resource is None:
            unresolved_bitmap_calls.append([name, bitmap_handle, *args])
        operations.append([3, resource or 0, dest_x, dest_y, dest_width, dest_height,
                           source_x, source_y, source_width, source_height, rop_low, rop_high])
        ax = 1
    else:
        raise RuntimeError(("unhandled native scene API", name, args))
    return_from_api(pop, ax)


cpu.hook_add(UC_HOOK_CODE, api_hook)


def invoke(segment_index, offset, arguments=()):
    global stop_address
    selector = segments[segment_index]["address"] >> 4
    stop_address = segments[segment_index]["address"] + STOP
    stack = 0xE000
    cpu.mem_write(DATA_BASE + stack, struct.pack("<HH", STOP, selector) +
                  struct.pack("<" + "H" * len(arguments), *arguments))
    for register, value in ((UC_X86_REG_CS, selector), (UC_X86_REG_DS, 0xD000),
                            (UC_X86_REG_SS, 0xD000), (UC_X86_REG_BP, 0xE800), (UC_X86_REG_SP, stack)):
        cpu.reg_write(register, value)
    cpu.emu_start(segments[segment_index]["address"] + offset, 0, count=30_000_000)
    assert cpu.reg_read(UC_X86_REG_CS) == selector and cpu.reg_read(UC_X86_REG_IP) == STOP
    assert cpu.reg_read(UC_X86_REG_SP) == stack + 4 + len(arguments) * 2


invoke(1, 0x04CA)
assert cpu.reg_read(UC_X86_REG_AX) == 1
cpu.mem_write(DATA_BASE + 0x4EF4, bytes(26 * 2))
invoke(17, 0x21AA)
gender_flag = cpu.mem_read(DATA_BASE + 0x4E28, 1)[0]
player_icon_resource = 0x144 - int(gender_flag == 0)
player_icon_handle = new_handle("icon")
icon_by_handle[player_icon_handle] = player_icon_resource
cpu.mem_write(DATA_BASE + 0x4E2A, struct.pack("<H", player_icon_handle))
cpu.mem_write(DATA_BASE + 0x4A64, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x4E6E, struct.pack("<H", PAINT_HEIGHT // 32))
cpu.mem_write(DATA_BASE + 0x4EE4, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x3D06, struct.pack("<H", PAINT_HEIGHT // 32))
for index in range(1, 20):
    handle = struct.unpack("<H", cpu.mem_read(DATA_BASE + 0x3D0E + index * 2, 2))[0]
    assert handle in brush_info, ("unmapped native terrain brush", index, handle)
    brush_by_handle.setdefault(handle, index)
    brush_specs[index] = describe_brush(handle, index)

invoke(17, 0x03E0, (0, 1))
assert operations
missing_bitmaps = sorted({operation[1] for operation in operations if operation[0] == 3 and operation[1] not in bitmap_sizes})
assert not missing_bitmaps, missing_bitmaps
unknown_operations = [operation for operation in operations if operation[0] in (1, 3, 4) and operation[1] == 0]
assert not unknown_operations, unknown_operations
encoded = json.dumps(operations, separators=(",", ":")).encode("ascii")
native_data = n["movement_start_data"]
native_objects = []
for index in range(1, 256):
    handle = struct.unpack_from("<H", native_data, 0x4A66 + index * 2)[0]
    if handle in heap:
        pointer, length = heap[handle]
        native_objects.append({"index": index, "handle": handle,
                               "recordHex": bytes(cpu.mem_read(DATA_BASE + pointer, length)).hex()})
result = {
    "sourceSha256": SOURCE_HASH,
    "worldResultSha256": "ff171a658ab3a34e3de147276fd47f9cd868a1bca787019e52a82918f41fb99d",
    "mapSha256": hashlib.sha256(native_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "objects": native_objects,
    "paintRect": [0, 0, PAINT_WIDTH, PAINT_HEIGHT],
    "operations": operations,
    "operationCount": len(operations),
    "simpleOperationSha256": hashlib.sha256(encoded).hexdigest(),
    "brushes": [brush_specs[key] for key in sorted({operation[1] for operation in operations if operation[0] in (1, 4)})],
    "seededPresentation": {"genderFlag": gender_flag, "playerIconResource": player_icon_resource,
                           "rule": "1018:14e8 loads resource 0x144 - (DS:4e28 == 0); the fresh API session leaves DS:4e28 zero.",
                           "syntheticViewportBounds": [0, 0, PAINT_WIDTH // 32, PAINT_HEIGHT // 32],
                           "viewportRule": "Bounds are initialized to the full-map PAINTSTRUCT rectangle in 32-pixel tiles; original window-size setup is outside this trace."},
    "nativeCalls": calls,
    "instructionSlices": {
        name: {"segmentIndex": index, "offset": offset, "length": length,
               "sha256": hashlib.sha256(segments[index]["original"][offset:offset + length]).hexdigest()}
        for name, index, offset, length in (
            ("graphicsInit", 1, 0x04CA, 0x0624),
            ("anchorBitmapLoad", 17, 0x21AA, 0x007D),
            ("characterIconSelection", 3, 0x14E8, 0x06BF),
            ("paintEntry", 17, 0x03E0, 0x0379),
            ("tileRun", 17, 0x0756, 0x00F9),
            ("tilePainter", 17, 0x08FA, 0x0573),
            ("iconResolver", 17, 0x1320, 0x003B),
            ("playerOverlay", 17, 0x1656, 0x0040),
        )
    },
    "emulator": "Unicorn UC_MODE_16 executes CASTLE2 1008:04ca, 1088:21aa, and 1088:03e0 with native tile, object, icon, bitmap and player helpers. Win16 display, resource handles, PAINTSTRUCT, text metrics and GDI primitives are bounded host shims.",
    "hostShims": {"GetVersion": "0x0103", "GetSysColor(20)": "0x00c0c0", "GetDeviceCaps(24)": 256,
                  "GetSystemMetrics(0,1)": [640, 480], "textMetrics": [16, 12, 12, 8, 8, 8]},
    "limitations": ["Full level-zero map paint, zero scroll and normal-color path only.",
                     "The player icon handle is seeded from the original character-dialog resource formula; the dialog UI itself is outside this trace.",
                     "Viewport bounds use a synthetic full-map window; original display/window size and scrolling setup remain unrecovered.",
                     "No Windows GDI pixels or browser canvas equivalence; display-specific text metrics and system colors are shim values."],
}
with gzip.open(OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(result, stream, indent=2)
    stream.write("\n")
print(json.dumps({"operations": len(operations), "apiCounts": {name: sum(call[0] == name for call in calls) for name in sorted({call[0] for call in calls})},
                  "simpleOperationSha256": result["simpleOperationSha256"], "output": str(OUTPUT)}, indent=2))

# Replay the painter from the native mode0 connector result for the fixed 64x40 level1 area.
PAINT_WIDTH, PAINT_HEIGHT = 64 * 32, 40 * 32
def paint_level_one(transition_data, transition_heap, transition_allocations, transition_result):
    cpu.mem_write(DATA_BASE, transition_data)
    heap.clear()
    heap.update(transition_heap)
    for allocation in transition_allocations:
        pointer, length = heap[allocation["handle"]]
        record = bytes.fromhex(allocation["hex"])
        assert len(record) == length == allocation["length"]
        cpu.mem_write(DATA_BASE + pointer, record)
    for state in (brush_by_handle, brush_info, brush_specs, bitmap_by_handle, bitmap_dimensions,
                  icon_by_handle, brush_origins, selected, current_points):
        state.clear()
    operations.clear()
    calls.clear()
    next_handles.update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
    invoke(1, 0x04CA)
    assert cpu.reg_read(UC_X86_REG_AX) == 1
    cpu.mem_write(DATA_BASE + 0x4EF4, bytes(26 * 2))
    invoke(17, 0x21AA)
    gender_flag = cpu.mem_read(DATA_BASE + 0x4E28, 1)[0]
    player_icon_handle = new_handle("icon")
    icon_by_handle[player_icon_handle] = 0x144 - int(gender_flag == 0)
    cpu.mem_write(DATA_BASE + 0x4E2A, struct.pack("<H", player_icon_handle))
    cpu.mem_write(DATA_BASE + 0x4A64, struct.pack("<H", PAINT_WIDTH // 32))
    cpu.mem_write(DATA_BASE + 0x4E6E, struct.pack("<H", PAINT_HEIGHT // 32))
    cpu.mem_write(DATA_BASE + 0x4EE4, struct.pack("<H", PAINT_WIDTH // 32))
    cpu.mem_write(DATA_BASE + 0x3D06, struct.pack("<H", PAINT_HEIGHT // 32))
    for index in range(1, 20):
        handle = struct.unpack("<H", cpu.mem_read(DATA_BASE + 0x3D0E + index * 2, 2))[0]
        assert handle in brush_info, ("unmapped native level1 terrain brush", index, handle)
        brush_by_handle.setdefault(handle, index)
        brush_specs[index] = describe_brush(handle, index)
    invoke(17, 0x03E0, (0, 1))
    assert operations
    missing_bitmaps = sorted({operation[1] for operation in operations if operation[0] == 3 and operation[1] not in bitmap_sizes})
    assert not missing_bitmaps, missing_bitmaps
    unknown_operations = [operation for operation in operations if operation[0] in (1, 3, 4) and operation[1] == 0]
    assert not unknown_operations, unknown_operations
    encoded = json.dumps(operations, separators=(",", ":")).encode("ascii")
    native_data = transition_data
    native_objects = []
    allocation_records = {item["handle"]: item["hex"] for item in transition_allocations}
    for index in range(1, 256):
        handle = struct.unpack_from("<H", native_data, 0x4A66 + index * 2)[0]
        if handle in allocation_records:
            native_objects.append({"index": index, "handle": handle, "recordHex": allocation_records[handle]})
    return {
        "sourceSha256": SOURCE_HASH,
        "level": 1,
        "transitionResultSha256": transition_result["resultSha256"],
        "mapSha256": hashlib.sha256(native_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
        "objects": native_objects,
        "mapObjectCount": sum(native_data[0x0CF2 + (y * 64 + x) * 3 + 2] != 0 for y in range(40) for x in range(64)),
        "paintRect": [0, 0, PAINT_WIDTH, PAINT_HEIGHT],
        "operations": operations.copy(),
        "operationCount": len(operations),
        "simpleOperationSha256": hashlib.sha256(encoded).hexdigest(),
        "brushes": [brush_specs[key] for key in sorted({operation[1] for operation in operations if operation[0] in (1, 4)})],
        "seededPresentation": {"genderFlag": gender_flag, "playerIconResource": 0x144 - int(gender_flag == 0),
                               "syntheticViewportBounds": [0, 0, 64, 40]},
        "nativeCalls": calls.copy(),
        "instructionSlices": result["instructionSlices"],
        "emulator": "Unicorn UC_MODE_16 executes the original CASTLE2 level transition, graphics initialization, anchor bitmap load and 1088:03e0 painter. Win16 display, resource handles, PAINTSTRUCT, text metrics and GDI primitives are bounded host shims.",
        "limitations": ["Fixed level1 map at zero scroll and normal color only.",
                        "Viewport bounds use a synthetic full-map PAINTSTRUCT rectangle.",
                        "Original window sizing, scrolling, Windows GDI pixels and browser canvas equivalence are not established."],
    }


with gzip.open(EVIDENCE / "episode-2-part-one-native-page15-import-oracle.json.gz", "rt") as stream:
    imported = json.load(stream)["mode1Connector"]
imported_heap = {}
pointer = 0x8000
for allocation in imported["allocations"]:
    imported_heap[allocation["handle"]] = (pointer, allocation["length"])
    pointer += (allocation["length"] + 15) & ~15
assert pointer < 0xe000
imported_frame = paint_level_one(bytes.fromhex(imported["dataSegment"]), imported_heap, imported["allocations"], imported)
assert imported_frame["simpleOperationSha256"] == "0f2e806259e65ade28b5c0480e05c4a8facd5bab9e1c7ed81f01942424da32bb"
result = paint_level_one(transition_data, transition_heap, transition_allocations, transition_result)
result["importedLevelOne"] = imported_frame
with gzip.open(LEVEL_ONE_OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(result, stream, indent=2)
    stream.write("\n")
print(json.dumps({"level1Operations": len(operations), "mapObjectCount": result["mapObjectCount"],
                  "simpleOperationSha256": result["simpleOperationSha256"], "output": str(LEVEL_ONE_OUTPUT)}, indent=2))

# Paint the returned native level-zero map and resolve its records through local-memory handles.
with gzip.open(RETURN_OUTPUT, "rt", encoding="utf-8") as stream:
    returned = json.load(stream)
assert returned["sourceSha256"] == SOURCE_HASH
return_data = bytes.fromhex(returned["dataSegment"])
assert len(return_data) == 0x10000 and returned["resultSha256"] == "475ba2242f520364f15b136f47b6d7f7ae25455145d4708071e586db52b62ec5"
cpu.mem_write(DATA_BASE, return_data)
heap.clear()
pointer = 0x8000
for allocation in returned["allocations"]:
    record = bytes.fromhex(allocation["hex"])
    assert len(record) == allocation["length"]
    heap[allocation["handle"]] = (pointer, len(record))
    cpu.mem_write(DATA_BASE + pointer, record)
    pointer += (len(record) + 15) & ~15
assert pointer < 0xE000
for state in (brush_by_handle, brush_info, brush_specs, bitmap_by_handle, bitmap_dimensions,
              icon_by_handle, brush_origins, selected, current_points):
    state.clear()
operations.clear()
calls.clear()
next_handles.update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
PAINT_WIDTH = PAINT_HEIGHT = 48 * 32
invoke(1, 0x04CA)
assert cpu.reg_read(UC_X86_REG_AX) == 1
cpu.mem_write(DATA_BASE + 0x4EF4, bytes(26 * 2))
invoke(17, 0x21AA)
gender_flag = cpu.mem_read(DATA_BASE + 0x4E28, 1)[0]
player_icon_handle = new_handle("icon")
icon_by_handle[player_icon_handle] = 0x144 - int(gender_flag == 0)
cpu.mem_write(DATA_BASE + 0x4E2A, struct.pack("<H", player_icon_handle))
cpu.mem_write(DATA_BASE + 0x4A64, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x4E6E, struct.pack("<H", PAINT_HEIGHT // 32))
cpu.mem_write(DATA_BASE + 0x4EE4, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x3D06, struct.pack("<H", PAINT_HEIGHT // 32))
for index in range(1, 20):
    handle = struct.unpack("<H", cpu.mem_read(DATA_BASE + 0x3D0E + index * 2, 2))[0]
    assert handle in brush_info, ("unmapped returned level-zero terrain brush", index, handle)
    brush_by_handle.setdefault(handle, index)
    brush_specs[index] = describe_brush(handle, index)
invoke(17, 0x03E0, (0, 1))
assert operations
missing_bitmaps = sorted({operation[1] for operation in operations if operation[0] == 3 and operation[1] not in bitmap_sizes})
assert not missing_bitmaps, missing_bitmaps
unknown_operations = [operation for operation in operations if operation[0] in (1, 3, 4) and operation[1] == 0]
assert not unknown_operations, unknown_operations
encoded = json.dumps(operations, separators=(",", ":")).encode("ascii")
allocation_records = {item["handle"]: item["hex"] for item in returned["allocations"]}
native_objects = []
for index in range(1, 256):
    handle = struct.unpack_from("<H", return_data, 0x4A66 + index * 2)[0]
    if handle in allocation_records:
        native_objects.append({"index": index, "handle": handle, "recordHex": allocation_records[handle]})
map_object_count = sum(return_data[0x0CF2 + (y * 64 + x) * 3 + 2] != 0 for y in range(48) for x in range(48))
returned_frame = {
    "returnResultSha256": returned["resultSha256"],
    "mapSha256": hashlib.sha256(return_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "objects": native_objects,
    "mapObjectCount": map_object_count,
    "paintRect": [0, 0, PAINT_WIDTH, PAINT_HEIGHT],
    "operations": operations,
    "operationCount": len(operations),
    "simpleOperationSha256": hashlib.sha256(encoded).hexdigest(),
    "brushes": [brush_specs[key] for key in sorted({operation[1] for operation in operations if operation[0] in (1, 4)})],
    "nativeCalls": calls,
    "seededPresentation": {"genderFlag": gender_flag, "playerIconResource": 0x144 - int(gender_flag == 0),
                           "syntheticViewportBounds": [0, 0, 48, 48]},
    "emulator": "Unicorn UC_MODE_16 executes the captured native CASTLE2 return map through 1088:03e0. Win16 display, local-memory handles, PAINTSTRUCT and GDI primitives are bounded shims.",
    "limitations": ["Returned fixed level-zero map at zero scroll and normal color only.",
                    "Viewport bounds use a synthetic full-map PAINTSTRUCT rectangle.",
                    "Original window sizing, scrolling, Windows GDI pixels and browser canvas equivalence are not established."],
}
with gzip.open(OUTPUT, "rt", encoding="utf-8") as stream:
    scene_oracle = json.load(stream)
scene_oracle["returnedLevelZero"] = returned_frame
with gzip.open(OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(scene_oracle, stream, indent=2)
    stream.write("\n")
print(json.dumps({"returnedLevelZeroOperations": len(operations), "mapObjectCount": map_object_count,
                  "simpleOperationSha256": returned_frame["simpleOperationSha256"], "output": str(OUTPUT)}, indent=2))

# Paint the native level-one map produced by the captured repeat-entry cycle.
repeat = returned["repeatDescent"]
repeat_data = bytes.fromhex(repeat["dataSegment"])
assert repeat["resultSha256"] == "6cf5272a6223f70df7b54cb6bb1c06aac023413c857e42899d3426852f9057e1"
cpu.mem_write(DATA_BASE, repeat_data)
heap.clear()
pointer = 0x8000
for allocation in repeat["allocations"]:
    record = bytes.fromhex(allocation["hex"])
    assert len(record) == allocation["length"]
    heap[allocation["handle"]] = (pointer, len(record))
    cpu.mem_write(DATA_BASE + pointer, record)
    pointer += (len(record) + 15) & ~15
assert pointer < 0xE000
for state in (brush_by_handle, brush_info, brush_specs, bitmap_by_handle, bitmap_dimensions,
              icon_by_handle, brush_origins, selected, current_points):
    state.clear()
operations.clear()
calls.clear()
next_handles.update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
PAINT_WIDTH, PAINT_HEIGHT = 64 * 32, 40 * 32
invoke(1, 0x04CA)
assert cpu.reg_read(UC_X86_REG_AX) == 1
cpu.mem_write(DATA_BASE + 0x4EF4, bytes(26 * 2))
invoke(17, 0x21AA)
gender_flag = cpu.mem_read(DATA_BASE + 0x4E28, 1)[0]
player_icon_handle = new_handle("icon")
icon_by_handle[player_icon_handle] = 0x144 - int(gender_flag == 0)
cpu.mem_write(DATA_BASE + 0x4E2A, struct.pack("<H", player_icon_handle))
cpu.mem_write(DATA_BASE + 0x4A64, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x4E6E, struct.pack("<H", PAINT_HEIGHT // 32))
cpu.mem_write(DATA_BASE + 0x4EE4, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x3D06, struct.pack("<H", PAINT_HEIGHT // 32))
for index in range(1, 20):
    handle = struct.unpack("<H", cpu.mem_read(DATA_BASE + 0x3D0E + index * 2, 2))[0]
    assert handle in brush_info, ("unmapped repeated level-one terrain brush", index, handle)
    brush_by_handle.setdefault(handle, index)
    brush_specs[index] = describe_brush(handle, index)
invoke(17, 0x03E0, (0, 1))
assert operations
missing_bitmaps = sorted({operation[1] for operation in operations if operation[0] == 3 and operation[1] not in bitmap_sizes})
assert not missing_bitmaps, missing_bitmaps
unknown_operations = [operation for operation in operations if operation[0] in (1, 3, 4) and operation[1] == 0]
assert not unknown_operations, unknown_operations
encoded = json.dumps(operations, separators=(",", ":")).encode("ascii")
allocation_records = {item["handle"]: item["hex"] for item in repeat["allocations"]}
native_objects = []
for index in range(1, 256):
    handle = struct.unpack_from("<H", repeat_data, 0x4A66 + index * 2)[0]
    if handle in allocation_records:
        native_objects.append({"index": index, "handle": handle, "recordHex": allocation_records[handle]})
map_object_count = sum(repeat_data[0x0CF2 + (y * 64 + x) * 3 + 2] != 0 for y in range(40) for x in range(64))
reentered_frame = {
    "returnResultSha256": repeat["resultSha256"],
    "mapSha256": hashlib.sha256(repeat_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "objects": native_objects,
    "mapObjectCount": map_object_count,
    "paintRect": [0, 0, PAINT_WIDTH, PAINT_HEIGHT],
    "operations": operations,
    "operationCount": len(operations),
    "simpleOperationSha256": hashlib.sha256(encoded).hexdigest(),
    "brushes": [brush_specs[key] for key in sorted({operation[1] for operation in operations if operation[0] in (1, 4)})],
    "nativeCalls": calls,
    "seededPresentation": {"genderFlag": gender_flag, "playerIconResource": 0x144 - int(gender_flag == 0),
                           "syntheticViewportBounds": [0, 0, 64, 40]},
    "emulator": "Unicorn UC_MODE_16 executes the captured repeated-entry CASTLE2 level-one map through 1088:03e0. Win16 display, local-memory handles, PAINTSTRUCT and GDI primitives are bounded shims.",
    "limitations": ["Repeated-entry level-one map at zero scroll and normal color only.",
                    "Viewport bounds use a synthetic full-map PAINTSTRUCT rectangle.",
                    "Original window sizing, scrolling, Windows GDI pixels and browser canvas equivalence are not established."],
}
with gzip.open(LEVEL_ONE_OUTPUT, "rt", encoding="utf-8") as stream:
    level_one_oracle = json.load(stream)
level_one_oracle["reenteredLevelOne"] = reentered_frame
with gzip.open(LEVEL_ONE_OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(level_one_oracle, stream, indent=2)
    stream.write("\n")
print(json.dumps({"reenteredLevelOneOperations": len(operations), "mapObjectCount": map_object_count,
                  "simpleOperationSha256": reentered_frame["simpleOperationSha256"],
                  "output": str(LEVEL_ONE_OUTPUT)}, indent=2))

# Paint the level-one map produced by the third captured stair descent.
third_descent = returned["thirdDescent"]
third_descent_data = bytes.fromhex(third_descent["dataSegment"])
assert third_descent["resultSha256"] == "050f691cb1aa059e9d1e7c599a6fdb164bc2aa50167fd0363465274b91194017"
cpu.mem_write(DATA_BASE, third_descent_data)
heap.clear()
pointer = 0x8000
for allocation in third_descent["allocations"]:
    record = bytes.fromhex(allocation["hex"])
    assert len(record) == allocation["length"]
    heap[allocation["handle"]] = (pointer, len(record))
    cpu.mem_write(DATA_BASE + pointer, record)
    pointer += (len(record) + 15) & ~15
assert pointer < 0xE000
for state in (brush_by_handle, brush_info, brush_specs, bitmap_by_handle, bitmap_dimensions,
              icon_by_handle, brush_origins, selected, current_points):
    state.clear()
operations.clear()
calls.clear()
next_handles.update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
PAINT_WIDTH, PAINT_HEIGHT = 64 * 32, 40 * 32
invoke(1, 0x04CA)
assert cpu.reg_read(UC_X86_REG_AX) == 1
cpu.mem_write(DATA_BASE + 0x4EF4, bytes(26 * 2))
invoke(17, 0x21AA)
gender_flag = cpu.mem_read(DATA_BASE + 0x4E28, 1)[0]
player_icon_handle = new_handle("icon")
icon_by_handle[player_icon_handle] = 0x144 - int(gender_flag == 0)
cpu.mem_write(DATA_BASE + 0x4E2A, struct.pack("<H", player_icon_handle))
cpu.mem_write(DATA_BASE + 0x4A64, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x4E6E, struct.pack("<H", PAINT_HEIGHT // 32))
cpu.mem_write(DATA_BASE + 0x4EE4, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x3D06, struct.pack("<H", PAINT_HEIGHT // 32))
for index in range(1, 20):
    handle = struct.unpack("<H", cpu.mem_read(DATA_BASE + 0x3D0E + index * 2, 2))[0]
    assert handle in brush_info, ("unmapped third-descent level-one terrain brush", index, handle)
    brush_by_handle.setdefault(handle, index)
    brush_specs[index] = describe_brush(handle, index)
invoke(17, 0x03E0, (0, 1))
assert operations
missing_bitmaps = sorted({operation[1] for operation in operations if operation[0] == 3 and operation[1] not in bitmap_sizes})
assert not missing_bitmaps, missing_bitmaps
unknown_operations = [operation for operation in operations if operation[0] in (1, 3, 4) and operation[1] == 0]
assert not unknown_operations, unknown_operations
encoded = json.dumps(operations, separators=(",", ":")).encode("ascii")
allocation_records = {item["handle"]: item["hex"] for item in third_descent["allocations"]}
native_objects = []
for index in range(1, 256):
    handle = struct.unpack_from("<H", third_descent_data, 0x4A66 + index * 2)[0]
    if handle in allocation_records:
        native_objects.append({"index": index, "handle": handle, "recordHex": allocation_records[handle]})
map_object_count = sum(third_descent_data[0x0CF2 + (y * 64 + x) * 3 + 2] != 0 for y in range(40) for x in range(64))
third_descent_frame = {
    "returnResultSha256": third_descent["resultSha256"],
    "mapSha256": hashlib.sha256(third_descent_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "objects": native_objects,
    "mapObjectCount": map_object_count,
    "paintRect": [0, 0, PAINT_WIDTH, PAINT_HEIGHT],
    "operations": operations,
    "operationCount": len(operations),
    "simpleOperationSha256": hashlib.sha256(encoded).hexdigest(),
    "brushes": [brush_specs[key] for key in sorted({operation[1] for operation in operations if operation[0] in (1, 4)})],
    "nativeCalls": calls,
    "seededPresentation": {"genderFlag": gender_flag, "playerIconResource": 0x144 - int(gender_flag == 0),
                           "syntheticViewportBounds": [0, 0, 64, 40]},
    "emulator": "Unicorn UC_MODE_16 executes the captured third-descent CASTLE2 level-one map through 1088:03e0. Win16 display, local-memory handles, PAINTSTRUCT and GDI primitives are bounded shims.",
    "limitations": ["Third-descent level-one map at zero scroll and normal color only.",
                    "Viewport bounds use a synthetic full-map PAINTSTRUCT rectangle.",
                    "Original window sizing, scrolling, Windows GDI pixels and browser canvas equivalence are not established."],
}
with gzip.open(LEVEL_ONE_OUTPUT, "rt", encoding="utf-8") as stream:
    level_one_oracle = json.load(stream)
level_one_oracle["thirdDescentLevelOne"] = third_descent_frame
with gzip.open(LEVEL_ONE_OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(level_one_oracle, stream, indent=2)
    stream.write("\n")
print(json.dumps({"thirdDescentLevelOneOperations": len(operations), "mapObjectCount": map_object_count,
                  "simpleOperationSha256": third_descent_frame["simpleOperationSha256"],
                  "output": str(LEVEL_ONE_OUTPUT)}, indent=2))

# Paint the level-one map produced by the fourth captured stair descent.
fourth_descent = returned["fourthDescent"]
fourth_descent_data = bytes.fromhex(fourth_descent["dataSegment"])
assert fourth_descent["resultSha256"] == "0a45ad0532e1e129b41aaf10892d46731ba33e3a23dc2793b0bbcf49e2f78f06"
cpu.mem_write(DATA_BASE, fourth_descent_data)
heap.clear()
pointer = 0x8000
for allocation in fourth_descent["allocations"]:
    record = bytes.fromhex(allocation["hex"])
    assert len(record) == allocation["length"]
    heap[allocation["handle"]] = (pointer, len(record))
    cpu.mem_write(DATA_BASE + pointer, record)
    pointer += (len(record) + 15) & ~15
assert pointer < 0xE000
for state in (brush_by_handle, brush_info, brush_specs, bitmap_by_handle, bitmap_dimensions,
              icon_by_handle, brush_origins, selected, current_points):
    state.clear()
operations.clear()
calls.clear()
next_handles.update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
PAINT_WIDTH, PAINT_HEIGHT = 64 * 32, 40 * 32
invoke(1, 0x04CA)
assert cpu.reg_read(UC_X86_REG_AX) == 1
cpu.mem_write(DATA_BASE + 0x4EF4, bytes(26 * 2))
invoke(17, 0x21AA)
gender_flag = cpu.mem_read(DATA_BASE + 0x4E28, 1)[0]
player_icon_handle = new_handle("icon")
icon_by_handle[player_icon_handle] = 0x144 - int(gender_flag == 0)
cpu.mem_write(DATA_BASE + 0x4E2A, struct.pack("<H", player_icon_handle))
cpu.mem_write(DATA_BASE + 0x4A64, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x4E6E, struct.pack("<H", PAINT_HEIGHT // 32))
cpu.mem_write(DATA_BASE + 0x4EE4, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x3D06, struct.pack("<H", PAINT_HEIGHT // 32))
for index in range(1, 20):
    handle = struct.unpack("<H", cpu.mem_read(DATA_BASE + 0x3D0E + index * 2, 2))[0]
    assert handle in brush_info, ("unmapped fourth-descent level-one terrain brush", index, handle)
    brush_by_handle.setdefault(handle, index)
    brush_specs[index] = describe_brush(handle, index)
invoke(17, 0x03E0, (0, 1))
assert operations
missing_bitmaps = sorted({operation[1] for operation in operations if operation[0] == 3 and operation[1] not in bitmap_sizes})
assert not missing_bitmaps, missing_bitmaps
unknown_operations = [operation for operation in operations if operation[0] in (1, 3, 4) and operation[1] == 0]
assert not unknown_operations, unknown_operations
encoded = json.dumps(operations, separators=(",", ":")).encode("ascii")
allocation_records = {item["handle"]: item["hex"] for item in fourth_descent["allocations"]}
native_objects = []
for index in range(1, 256):
    handle = struct.unpack_from("<H", fourth_descent_data, 0x4A66 + index * 2)[0]
    if handle in allocation_records:
        native_objects.append({"index": index, "handle": handle, "recordHex": allocation_records[handle]})
map_object_count = sum(fourth_descent_data[0x0CF2 + (y * 64 + x) * 3 + 2] != 0 for y in range(40) for x in range(64))
fourth_descent_frame = {
    "returnResultSha256": fourth_descent["resultSha256"],
    "mapSha256": hashlib.sha256(fourth_descent_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "objects": native_objects,
    "mapObjectCount": map_object_count,
    "paintRect": [0, 0, PAINT_WIDTH, PAINT_HEIGHT],
    "operations": operations,
    "operationCount": len(operations),
    "simpleOperationSha256": hashlib.sha256(encoded).hexdigest(),
    "brushes": [brush_specs[key] for key in sorted({operation[1] for operation in operations if operation[0] in (1, 4)})],
    "nativeCalls": calls,
    "seededPresentation": {"genderFlag": gender_flag, "playerIconResource": 0x144 - int(gender_flag == 0),
                           "syntheticViewportBounds": [0, 0, 64, 40]},
    "emulator": "Unicorn UC_MODE_16 executes the captured fourth-descent CASTLE2 level-one map through 1088:03e0. Win16 display, local-memory handles, PAINTSTRUCT and GDI primitives are bounded shims.",
    "limitations": ["Fourth-descent level-one map at zero scroll and normal color only.",
                    "Viewport bounds use a synthetic full-map PAINTSTRUCT rectangle.",
                    "Original window sizing, scrolling, Windows GDI pixels and browser canvas equivalence are not established."],
}
with gzip.open(LEVEL_ONE_OUTPUT, "rt", encoding="utf-8") as stream:
    level_one_oracle = json.load(stream)
level_one_oracle["fourthDescentLevelOne"] = fourth_descent_frame
with gzip.open(LEVEL_ONE_OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(level_one_oracle, stream, indent=2)
    stream.write("\n")
print(json.dumps({"fourthDescentLevelOneOperations": len(operations), "mapObjectCount": map_object_count,
                  "simpleOperationSha256": fourth_descent_frame["simpleOperationSha256"],
                  "output": str(LEVEL_ONE_OUTPUT)}, indent=2))

# Paint the level-zero map produced by the captured return from reentered level1.
second_return = returned["secondReturn"]
second_return_data = bytes.fromhex(second_return["dataSegment"])
assert second_return["resultSha256"] == "d47413e18caa3d2e9717c82e630d86717e161b3955c9e62a764bd5ee3346fe13"
cpu.mem_write(DATA_BASE, second_return_data)
heap.clear()
pointer = 0x8000
for allocation in second_return["allocations"]:
    record = bytes.fromhex(allocation["hex"])
    assert len(record) == allocation["length"]
    heap[allocation["handle"]] = (pointer, len(record))
    cpu.mem_write(DATA_BASE + pointer, record)
    pointer += (len(record) + 15) & ~15
assert pointer < 0xE000
for state in (brush_by_handle, brush_info, brush_specs, bitmap_by_handle, bitmap_dimensions,
              icon_by_handle, brush_origins, selected, current_points):
    state.clear()
operations.clear()
calls.clear()
next_handles.update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
PAINT_WIDTH = PAINT_HEIGHT = 48 * 32
invoke(1, 0x04CA)
assert cpu.reg_read(UC_X86_REG_AX) == 1
cpu.mem_write(DATA_BASE + 0x4EF4, bytes(26 * 2))
invoke(17, 0x21AA)
gender_flag = cpu.mem_read(DATA_BASE + 0x4E28, 1)[0]
player_icon_handle = new_handle("icon")
icon_by_handle[player_icon_handle] = 0x144 - int(gender_flag == 0)
cpu.mem_write(DATA_BASE + 0x4E2A, struct.pack("<H", player_icon_handle))
cpu.mem_write(DATA_BASE + 0x4A64, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x4E6E, struct.pack("<H", PAINT_HEIGHT // 32))
cpu.mem_write(DATA_BASE + 0x4EE4, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x3D06, struct.pack("<H", PAINT_HEIGHT // 32))
for index in range(1, 20):
    handle = struct.unpack("<H", cpu.mem_read(DATA_BASE + 0x3D0E + index * 2, 2))[0]
    assert handle in brush_info, ("unmapped repeated-return level-zero terrain brush", index, handle)
    brush_by_handle.setdefault(handle, index)
    brush_specs[index] = describe_brush(handle, index)
invoke(17, 0x03E0, (0, 1))
assert operations
missing_bitmaps = sorted({operation[1] for operation in operations if operation[0] == 3 and operation[1] not in bitmap_sizes})
assert not missing_bitmaps, missing_bitmaps
unknown_operations = [operation for operation in operations if operation[0] in (1, 3, 4) and operation[1] == 0]
assert not unknown_operations, unknown_operations
encoded = json.dumps(operations, separators=(",", ":")).encode("ascii")
allocation_records = {item["handle"]: item["hex"] for item in second_return["allocations"]}
native_objects = []
for index in range(1, 256):
    handle = struct.unpack_from("<H", second_return_data, 0x4A66 + index * 2)[0]
    if handle in allocation_records:
        native_objects.append({"index": index, "handle": handle, "recordHex": allocation_records[handle]})
map_object_count = sum(second_return_data[0x0CF2 + (y * 64 + x) * 3 + 2] != 0 for y in range(48) for x in range(48))
repeated_return_frame = {
    "returnResultSha256": second_return["resultSha256"],
    "mapSha256": hashlib.sha256(second_return_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "objects": native_objects,
    "mapObjectCount": map_object_count,
    "paintRect": [0, 0, PAINT_WIDTH, PAINT_HEIGHT],
    "operations": operations,
    "operationCount": len(operations),
    "simpleOperationSha256": hashlib.sha256(encoded).hexdigest(),
    "brushes": [brush_specs[key] for key in sorted({operation[1] for operation in operations if operation[0] in (1, 4)})],
    "nativeCalls": calls,
    "seededPresentation": {"genderFlag": gender_flag, "playerIconResource": 0x144 - int(gender_flag == 0),
                           "syntheticViewportBounds": [0, 0, 48, 48]},
    "emulator": "Unicorn UC_MODE_16 executes the captured second-return CASTLE2 level-zero map through 1088:03e0. Win16 display, local-memory handles, PAINTSTRUCT and GDI primitives are bounded shims.",
    "limitations": ["Second returned level-zero map at zero scroll and normal color only.",
                    "Viewport bounds use a synthetic full-map PAINTSTRUCT rectangle.",
                    "Original window sizing, scrolling, Windows GDI pixels and browser canvas equivalence are not established."],
}
with gzip.open(OUTPUT, "rt", encoding="utf-8") as stream:
    scene_oracle = json.load(stream)
scene_oracle["repeatedReturnLevelZero"] = repeated_return_frame
with gzip.open(OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(scene_oracle, stream, indent=2)
    stream.write("\n")
print(json.dumps({"repeatedReturnLevelZeroOperations": len(operations), "mapObjectCount": map_object_count,
                  "simpleOperationSha256": repeated_return_frame["simpleOperationSha256"],
                  "output": str(OUTPUT)}, indent=2))

# Paint the level-zero map produced by the third captured level-one return.
third_return = returned["thirdReturn"]
third_return_data = bytes.fromhex(third_return["dataSegment"])
assert third_return["resultSha256"] == "17abb721282744bb969b30e98f29b449b235f79d5ab94a6334c2b507785b315e"
cpu.mem_write(DATA_BASE, third_return_data)
heap.clear()
pointer = 0x8000
for allocation in third_return["allocations"]:
    record = bytes.fromhex(allocation["hex"])
    assert len(record) == allocation["length"]
    heap[allocation["handle"]] = (pointer, len(record))
    cpu.mem_write(DATA_BASE + pointer, record)
    pointer += (len(record) + 15) & ~15
assert pointer < 0xE000
for state in (brush_by_handle, brush_info, brush_specs, bitmap_by_handle, bitmap_dimensions,
              icon_by_handle, brush_origins, selected, current_points):
    state.clear()
operations.clear()
calls.clear()
next_handles.update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
PAINT_WIDTH = PAINT_HEIGHT = 48 * 32
invoke(1, 0x04CA)
assert cpu.reg_read(UC_X86_REG_AX) == 1
cpu.mem_write(DATA_BASE + 0x4EF4, bytes(26 * 2))
invoke(17, 0x21AA)
gender_flag = cpu.mem_read(DATA_BASE + 0x4E28, 1)[0]
player_icon_handle = new_handle("icon")
icon_by_handle[player_icon_handle] = 0x144 - int(gender_flag == 0)
cpu.mem_write(DATA_BASE + 0x4E2A, struct.pack("<H", player_icon_handle))
cpu.mem_write(DATA_BASE + 0x4A64, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x4E6E, struct.pack("<H", PAINT_HEIGHT // 32))
cpu.mem_write(DATA_BASE + 0x4EE4, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x3D06, struct.pack("<H", PAINT_HEIGHT // 32))
for index in range(1, 20):
    handle = struct.unpack("<H", cpu.mem_read(DATA_BASE + 0x3D0E + index * 2, 2))[0]
    assert handle in brush_info, ("unmapped third-return level-zero terrain brush", index, handle)
    brush_by_handle.setdefault(handle, index)
    brush_specs[index] = describe_brush(handle, index)
invoke(17, 0x03E0, (0, 1))
assert operations
missing_bitmaps = sorted({operation[1] for operation in operations if operation[0] == 3 and operation[1] not in bitmap_sizes})
assert not missing_bitmaps, missing_bitmaps
unknown_operations = [operation for operation in operations if operation[0] in (1, 3, 4) and operation[1] == 0]
assert not unknown_operations, unknown_operations
encoded = json.dumps(operations, separators=(",", ":")).encode("ascii")
allocation_records = {item["handle"]: item["hex"] for item in third_return["allocations"]}
native_objects = []
for index in range(1, 256):
    handle = struct.unpack_from("<H", third_return_data, 0x4A66 + index * 2)[0]
    if handle in allocation_records:
        native_objects.append({"index": index, "handle": handle, "recordHex": allocation_records[handle]})
map_object_count = sum(third_return_data[0x0CF2 + (y * 64 + x) * 3 + 2] != 0 for y in range(48) for x in range(48))
third_return_frame = {
    "returnResultSha256": third_return["resultSha256"],
    "mapSha256": hashlib.sha256(third_return_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "objects": native_objects,
    "mapObjectCount": map_object_count,
    "paintRect": [0, 0, PAINT_WIDTH, PAINT_HEIGHT],
    "operations": operations,
    "operationCount": len(operations),
    "simpleOperationSha256": hashlib.sha256(encoded).hexdigest(),
    "brushes": [brush_specs[key] for key in sorted({operation[1] for operation in operations if operation[0] in (1, 4)})],
    "nativeCalls": calls,
    "seededPresentation": {"genderFlag": gender_flag, "playerIconResource": 0x144 - int(gender_flag == 0),
                           "syntheticViewportBounds": [0, 0, 48, 48]},
    "emulator": "Unicorn UC_MODE_16 executes the captured third-return CASTLE2 level-zero map through 1088:03e0. Win16 display, local-memory handles, PAINTSTRUCT and GDI primitives are bounded shims.",
    "limitations": ["Third returned level-zero map at zero scroll and normal color only.",
                    "Viewport bounds use a synthetic full-map PAINTSTRUCT rectangle.",
                    "Original window sizing, scrolling, Windows GDI pixels and browser canvas equivalence are not established."],
}
with gzip.open(OUTPUT, "rt", encoding="utf-8") as stream:
    scene_oracle = json.load(stream)
scene_oracle["thirdReturnedLevelZero"] = third_return_frame
with gzip.open(OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(scene_oracle, stream, indent=2)
    stream.write("\n")
print(json.dumps({"thirdReturnedLevelZeroOperations": len(operations), "mapObjectCount": map_object_count,
                  "simpleOperationSha256": third_return_frame["simpleOperationSha256"],
                  "output": str(OUTPUT)}, indent=2))

# Paint the level-zero map produced by the fourth captured level-one return.
fourth_return = returned["fourthReturn"]
fourth_return_data = bytes.fromhex(fourth_return["dataSegment"])
assert fourth_return["resultSha256"] == "e607d2bdec5cb2caa6b91e64e4663b4b848a3eb1acba564e949fe2276d5860df"
cpu.mem_write(DATA_BASE, fourth_return_data)
heap.clear()
pointer = 0x8000
for allocation in fourth_return["allocations"]:
    record = bytes.fromhex(allocation["hex"])
    assert len(record) == allocation["length"]
    heap[allocation["handle"]] = (pointer, len(record))
    cpu.mem_write(DATA_BASE + pointer, record)
    pointer += (len(record) + 15) & ~15
assert pointer < 0xE000
for state in (brush_by_handle, brush_info, brush_specs, bitmap_by_handle, bitmap_dimensions,
              icon_by_handle, brush_origins, selected, current_points):
    state.clear()
operations.clear()
calls.clear()
next_handles.update({"bitmap": 0x5000, "brush": 0x7000, "dc": 0x3100, "icon": 0x4100, "other": 0x4200})
PAINT_WIDTH = PAINT_HEIGHT = 48 * 32
invoke(1, 0x04CA)
assert cpu.reg_read(UC_X86_REG_AX) == 1
cpu.mem_write(DATA_BASE + 0x4EF4, bytes(26 * 2))
invoke(17, 0x21AA)
gender_flag = cpu.mem_read(DATA_BASE + 0x4E28, 1)[0]
player_icon_handle = new_handle("icon")
icon_by_handle[player_icon_handle] = 0x144 - int(gender_flag == 0)
cpu.mem_write(DATA_BASE + 0x4E2A, struct.pack("<H", player_icon_handle))
cpu.mem_write(DATA_BASE + 0x4A64, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x4E6E, struct.pack("<H", PAINT_HEIGHT // 32))
cpu.mem_write(DATA_BASE + 0x4EE4, struct.pack("<H", PAINT_WIDTH // 32))
cpu.mem_write(DATA_BASE + 0x3D06, struct.pack("<H", PAINT_HEIGHT // 32))
for index in range(1, 20):
    handle = struct.unpack("<H", cpu.mem_read(DATA_BASE + 0x3D0E + index * 2, 2))[0]
    assert handle in brush_info, ("unmapped fourth-return level-zero terrain brush", index, handle)
    brush_by_handle.setdefault(handle, index)
    brush_specs[index] = describe_brush(handle, index)
invoke(17, 0x03E0, (0, 1))
assert operations
missing_bitmaps = sorted({operation[1] for operation in operations if operation[0] == 3 and operation[1] not in bitmap_sizes})
assert not missing_bitmaps, missing_bitmaps
unknown_operations = [operation for operation in operations if operation[0] in (1, 3, 4) and operation[1] == 0]
assert not unknown_operations, unknown_operations
encoded = json.dumps(operations, separators=(",", ":")).encode("ascii")
allocation_records = {item["handle"]: item["hex"] for item in fourth_return["allocations"]}
native_objects = []
for index in range(1, 256):
    handle = struct.unpack_from("<H", fourth_return_data, 0x4A66 + index * 2)[0]
    if handle in allocation_records:
        native_objects.append({"index": index, "handle": handle, "recordHex": allocation_records[handle]})
map_object_count = sum(fourth_return_data[0x0CF2 + (y * 64 + x) * 3 + 2] != 0 for y in range(48) for x in range(48))
fourth_return_frame = {
    "returnResultSha256": fourth_return["resultSha256"],
    "mapSha256": hashlib.sha256(fourth_return_data[0x0CF2:0x0CF2 + 0x3000]).hexdigest(),
    "objects": native_objects,
    "mapObjectCount": map_object_count,
    "paintRect": [0, 0, PAINT_WIDTH, PAINT_HEIGHT],
    "operations": operations,
    "operationCount": len(operations),
    "simpleOperationSha256": hashlib.sha256(encoded).hexdigest(),
    "brushes": [brush_specs[key] for key in sorted({operation[1] for operation in operations if operation[0] in (1, 4)})],
    "nativeCalls": calls,
    "seededPresentation": {"genderFlag": gender_flag, "playerIconResource": 0x144 - int(gender_flag == 0),
                           "syntheticViewportBounds": [0, 0, 48, 48]},
    "emulator": "Unicorn UC_MODE_16 executes the captured fourth-return CASTLE2 level-zero map through 1088:03e0. Win16 display, local-memory handles, PAINTSTRUCT and GDI primitives are bounded shims.",
    "limitations": ["Fourth returned level-zero map at zero scroll and normal color only.",
                    "Viewport bounds use a synthetic full-map PAINTSTRUCT rectangle.",
                    "Original window sizing, scrolling, Windows GDI pixels and browser canvas equivalence are not established."],
}
with gzip.open(OUTPUT, "rt", encoding="utf-8") as stream:
    scene_oracle = json.load(stream)
scene_oracle["fourthReturnedLevelZero"] = fourth_return_frame
with gzip.open(OUTPUT, "wt", encoding="utf-8") as stream:
    json.dump(scene_oracle, stream, indent=2)
    stream.write("\n")
print(json.dumps({"fourthReturnedLevelZeroOperations": len(operations), "mapObjectCount": map_object_count,
                  "simpleOperationSha256": fourth_return_frame["simpleOperationSha256"],
                  "output": str(OUTPUT)}, indent=2))
