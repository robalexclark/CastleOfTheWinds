"""Capture the original C2 random-item decoration in special-room template 12."""
import contextlib
import gzip
import hashlib
import io
import json
import runpy
import struct
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EVIDENCE = ROOT / "CastleOfTheWinds/evidence/ghidra"
OUTPUT = EVIDENCE / "episode-2-random-special-room-decoration-oracle.json.gz"
GENERATOR = ROOT / "CastleOfTheWinds/analysis/check_episode_two_generated_level_generator.py"

with tempfile.TemporaryDirectory() as temporary:
    generated = Path(temporary) / "level-four.json.gz"
    old_argv = sys.argv
    try:
        sys.argv = [str(GENERATOR), "--level", "4", "--output", str(generated)]
        with contextlib.redirect_stdout(io.StringIO()):
            native = runpy.run_path(str(GENERATOR), run_name="__main__")
    finally:
        sys.argv = old_argv

source = native["native"]["SOURCE_HASH"]
cpu, base, heap = native["cpu"], native["base"], native["heap"]
native_globals = native["native_globals"]
operation = next(item for item in native["special_room_operations"] if item["offset"] == 0x22EE)
catalog = native["special_room_segment"]["original"]
instruction_slices = []
for name, segment, offset, length in (
    ("specialRoomDecorator", 7, 0x22EE, 480), ("mapObjectAllocator", 14, 0, 97),
    ("tileCategory", 17, 0x2290, 37), ("boundedRandom", 8, 0x031A, 71),
    ("randomCore", 2, 0x0B0A, 50)):
    code = native["segments"][segment]["original"]
    instruction_slices.append(dict(name=name, segmentIndex=segment, offset=offset, length=length,
                                   sha256=hashlib.sha256(code[offset:offset + length]).hexdigest()))
traces = []
for template_index, seed in ((12, 0x12345678), (17, 0x9E3779B9)):
    data = bytearray.fromhex(operation["dataBefore"])
    cpu.mem_write(base, bytes(data))
    heap.clear()
    for allocation in operation["allocationsBefore"]:
        handle = allocation["handle"]
        pointer = struct.unpack_from("<H", data, handle)[0]
        heap[handle] = (pointer, allocation["length"])
        cpu.mem_write(base + pointer, bytes.fromhex(allocation["hex"]))
    native_globals["next_handle"] = operation["nextHandleBefore"]
    native_globals["next_pointer"] = operation["nextPointerBefore"]

    template_offset = 0x6E + template_index * 0x19
    template = catalog[template_offset:template_offset + 0x19]
    room_type = template[0]
    header_offset = struct.unpack_from("<H", catalog, 0x43 + room_type * 2)[0]
    room_offset = struct.unpack_from("<H", catalog, 0x6C5 + room_type * 2)[0]
    header = catalog[header_offset:header_offset + 12]
    room = catalog[room_offset:room_offset + header[0] * header[1]]
    assert template[4] == 0
    assert template[5:7] == b"\xff\0"
    assert template[1] != 0xff
    origin_x = origin_y = 11
    for y in range(origin_y, origin_y + header[0]):
        for x in range(origin_x, origin_x + header[1]):
            data[0x0CF2 + (y * 64 + x) * 3 + 2] = 0
    struct.pack_into("<I", data, 0x4FCA, seed)
    cpu.mem_write(base, bytes(data))
    room_pointer, template_pointer = 0x6500, 0x6600
    cpu.mem_write(base + room_pointer, header + room)
    cpu.mem_write(base + template_pointer, template)
    native["native"]["invoke_world"](0x22EE, (1, origin_x, origin_y, room_pointer, template_pointer))

    after = bytes(cpu.mem_read(base, 0x10000))
    allocations_after = [dict(handle=handle, length=length,
                              hex=bytes(cpu.mem_read(base + pointer, length)).hex())
                         for handle, (pointer, length) in sorted(heap.items())]
    setup = dict(level=4, templateIndex=template_index, origin=[origin_x, origin_y], light=1,
                 seed=seed, dataBefore=bytes(data).hex(), allocationsBefore=operation["allocationsBefore"],
                 nextHandleBefore=operation["nextHandleBefore"], template=template.hex(),
                 header=header.hex(), room=room.hex())
    descriptor_x, descriptor_y = origin_x + template[2], origin_y + template[1]
    cell = 0x0CF2 + (descriptor_y * 64 + descriptor_x) * 3
    object_index = after[cell + 2]
    object_handle = struct.unpack_from("<H", after, 0x4A66 + object_index * 2)[0]
    object_record = next(bytes.fromhex(allocation["hex"]) for allocation in allocations_after
                         if allocation["handle"] == object_handle)
    trace = dict(setup=setup, decorationValue=struct.unpack_from("<H", object_record, 4)[0],
                 dataAfter=after.hex(), allocationsAfter=allocations_after,
                 nextHandleAfter=native_globals["next_handle"],
                 randomAfter=struct.unpack_from("<I", after, 0x4FCA)[0])
    trace["resultSha256"] = hashlib.sha256(after[:0x6000] + b"".join(
        struct.pack("<HH", allocation["handle"], allocation["length"]) + bytes.fromhex(allocation["hex"])
        for allocation in allocations_after)).hexdigest()
    traces.append(trace)

digest = hashlib.sha256("".join(trace["resultSha256"] for trace in traces).encode()).hexdigest()
result = dict(sourceSha256=source, instructionSlices=instruction_slices, traces=traces, resultSha256=digest)
OUTPUT.write_bytes(gzip.compress(json.dumps(result, separators=(",", ":")).encode(), mtime=0))
print(json.dumps(dict(output=str(OUTPUT), resultSha256=digest,
                      cases=[dict(template=trace["setup"]["templateIndex"],
                                  randomAfter=trace["randomAfter"], allocationsAfter=len(trace["allocationsAfter"]))
                             for trace in traces]), indent=2))
