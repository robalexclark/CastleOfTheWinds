"""Execute CASTLE2's Part One 64-byte state transfer on a captured native save block."""
import hashlib
import json
import struct
import sys
from pathlib import Path

from unicorn import Uc, UC_ARCH_X86, UC_MODE_16, UC_HOOK_CODE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS

sys.dont_write_bytecode = True

from check_episode_two_import_inventory import API, SAVE, SOURCE, SAVE_SHA256, SOURCE_SHA256, image_segment, install_patch, word

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-import-state-oracle.json"
START, STOP = 0x10bf, 0x1124
READ_START, AUX_STOP = 0x1141, 0x1209
FIXED_START, FIXED_STOP = 0x1013, 0x1084
CODE_BASE, DATA_BASE = 0x10000, 0x40000
INITIAL_DATA = bytes(range(256)) * 256
FIXED_READS = [
    (0x1022, 0x41f2, 3, 1),
    (0x103f, 0x3d8c, 5, 1),
    (0x1059, 0x3d91, 1, 1),
    (0x1076, 0x3d7c, 6, 1),
]


def execute(code, state, part_one=True):
    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x100000)
    cpu.mem_write(CODE_BASE, bytes(code))
    cpu.mem_write(DATA_BASE, INITIAL_DATA)
    cpu.reg_write(UC_X86_REG_CS, 0x1000)
    cpu.reg_write(UC_X86_REG_DS, 0x4000)
    cpu.reg_write(UC_X86_REG_SS, 0x3000 if part_one else 0x4000)
    cpu.reg_write(UC_X86_REG_BP, 0x8000)
    cpu.reg_write(UC_X86_REG_SP, 0x7000)
    stack_segment_base = 0x30000 if part_one else DATA_BASE
    stack_base = stack_segment_base + 0x8000 - 0x84
    part_one_flag = stack_segment_base + 0x8000 - 0x1a
    cpu.mem_write(stack_base, bytes(state))
    cpu.mem_write(part_one_flag, struct.pack("<H", int(part_one)))
    stopped = []

    def hook(cpu, address, size, user_data):
        if address == CODE_BASE + STOP:
            stopped.append(cpu.reg_read(UC_X86_REG_IP))
            cpu.emu_stop()

    cpu.hook_add(UC_HOOK_CODE, hook)
    cpu.emu_start(CODE_BASE + START, 0, count=64)
    assert stopped == [STOP] and cpu.reg_read(UC_X86_REG_IP) == STOP, (stopped, hex(cpu.reg_read(UC_X86_REG_IP)))
    output = bytes(cpu.mem_read(DATA_BASE, 65536))
    baseline = bytearray(INITIAL_DATA)
    if not part_one:
        baseline[0x8000 - 0x84:0x8000 - 0x84 + len(state)] = state
        baseline[0x8000 - 0x1a:0x8000 - 0x1a + 2] = b"\0\0"
        output = bytearray(output)
        output[0x6f00:0x8000] = baseline[0x6f00:0x8000]
        output = bytes(output)
    delta = []
    index = 0
    while index < len(baseline):
        if output[index] == baseline[index]:
            index += 1
            continue
        start = index
        while index < len(baseline) and output[index] != baseline[index]:
            index += 1
        delta.append({"offset": start, "bytes": output[start:index].hex()})
    return {"stopOffset": STOP, "delta": delta}


def execute_fixed_fields(code, stream):
    assert len(stream) == 15
    patched = bytearray(code)
    stub_offsets, next_stub = {}, [0x100]
    for site, _, _, _ in FIXED_READS:
        install_patch(patched, site, bytes.fromhex("9afa011010"), "read", stub_offsets, next_stub)

    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x100000)
    cpu.mem_write(CODE_BASE, bytes(patched))
    cpu.mem_write(DATA_BASE, INITIAL_DATA)
    cpu.reg_write(UC_X86_REG_CS, 0x1000)
    cpu.reg_write(UC_X86_REG_DS, 0x4000)
    cpu.reg_write(UC_X86_REG_SS, 0x3000)
    cpu.reg_write(UC_X86_REG_BP, 0x8000)
    cpu.reg_write(UC_X86_REG_SP, 0x7000)
    file_handle = 0x5500
    cpu.mem_write(0x30000 + 0x8000 - 0x0e, struct.pack("<H", file_handle))
    services = {API * 16 + offset: operation for operation, offset in stub_offsets.items()}
    events, position, stopped = [], 0, []

    def finish(result):
        sp = cpu.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(0x30000 + sp, 4))
        cpu.reg_write(UC_X86_REG_AX, result & 0xffff)
        cpu.reg_write(UC_X86_REG_SP, sp + 4)
        cpu.reg_write(UC_X86_REG_CS, return_cs)
        cpu.reg_write(UC_X86_REG_IP, return_ip)

    def hook(cpu, address, size, user_data):
        nonlocal position
        if address == CODE_BASE + FIXED_STOP:
            stopped.append(cpu.reg_read(UC_X86_REG_IP))
            cpu.emu_stop()
            return
        operation = services.get(address)
        if operation is None:
            return
        sp = cpu.reg_read(UC_X86_REG_SP)
        buffer, item_size, count, handle = struct.unpack("<4H", cpu.mem_read(0x30000 + sp + 4, 8))
        site, expected_buffer, expected_size, expected_count = FIXED_READS[len(events)]
        assert (buffer, item_size, count, handle) == (expected_buffer, expected_size, expected_count, file_handle), \
            (hex(site), (buffer, item_size, count, handle),
             (expected_buffer, expected_size, expected_count, file_handle))
        length = item_size * count
        block = stream[position:position + length]
        assert len(block) == length
        cpu.mem_write(DATA_BASE + buffer, block)
        events.append({"site": site, "fileOffset": position, "destination": buffer,
                       "itemSize": item_size, "count": count, "bytes": length, "data": block.hex()})
        position += length
        finish(count)

    cpu.hook_add(UC_HOOK_CODE, hook)
    cpu.emu_start(CODE_BASE + FIXED_START, 0, count=10000)
    assert stopped == [FIXED_STOP] and cpu.reg_read(UC_X86_REG_SP) == 0x7000 and position == len(stream), (events, position)
    output = bytes(cpu.mem_read(DATA_BASE, 65536))
    delta, index = [], 0
    while index < len(INITIAL_DATA):
        if output[index] == INITIAL_DATA[index]:
            index += 1
            continue
        start = index
        while index < len(INITIAL_DATA) and output[index] != INITIAL_DATA[index]:
            index += 1
        delta.append({"offset": start, "bytes": output[start:index].hex()})
    return {"stopOffset": FIXED_STOP, "events": events, "delta": delta,
            "dataSha256": hashlib.sha256(output).hexdigest()}


def execute_auxiliary_lists(code, stream):
    assert len(stream) >= 12
    code = bytearray(code)
    stub_offsets, next_stub = {}, [0x100]
    for offset in (0x1150, 0x116d, 0x1194, 0x11f6):
        install_patch(code, offset, bytes.fromhex("9afa011010"), "read", stub_offsets, next_stub)
    install_patch(code, 0x11c2, bytes.fromhex("9a561f4010"), "alloc", stub_offsets, next_stub)
    cpu = Uc(UC_ARCH_X86, UC_MODE_16)
    cpu.mem_map(0, 0x100000)
    cpu.mem_write(CODE_BASE, bytes(code))
    cpu.mem_write(DATA_BASE, INITIAL_DATA)
    cpu.reg_write(UC_X86_REG_CS, 0x1000)
    cpu.reg_write(UC_X86_REG_DS, 0x4000)
    cpu.reg_write(UC_X86_REG_SS, 0x4000)
    cpu.reg_write(UC_X86_REG_BP, 0x8000)
    cpu.reg_write(UC_X86_REG_SP, 0x7000)
    file_handle = 0x5500
    cpu.mem_write(DATA_BASE + 0x8000 - 0x0e, struct.pack("<H", file_handle))
    position, events, stopped, allocations = 0, [], [], []
    services = {API * 16 + offset: operation for operation, offset in stub_offsets.items()}

    def finish(argument_bytes, result):
        sp = cpu.reg_read(UC_X86_REG_SP)
        return_ip, return_cs = struct.unpack("<HH", cpu.mem_read(DATA_BASE + sp, 4))
        cpu.reg_write(UC_X86_REG_AX, result & 0xffff)
        cpu.reg_write(UC_X86_REG_SP, sp + 4 + argument_bytes)
        cpu.reg_write(UC_X86_REG_CS, return_cs)
        cpu.reg_write(UC_X86_REG_IP, return_ip)

    def hook(cpu, address, size, user_data):
        nonlocal position
        if address == CODE_BASE + AUX_STOP:
            stopped.append(cpu.reg_read(UC_X86_REG_IP))
            cpu.emu_stop()
            return
        operation = services.get(address)
        if operation is None:
            return
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = DATA_BASE + sp + 4
        if operation == "read":
            buffer, item_size, count, handle = struct.unpack("<4H", cpu.mem_read(args, 8))
            assert handle == file_handle and item_size in (2, 10, 14) and count > 0
            requested = item_size * count
            chunk = stream[position:position + requested]
            assert len(chunk) == requested
            cpu.mem_write(DATA_BASE + buffer, chunk)
            events.append({"op": "read", "buffer": buffer, "itemSize": item_size, "count": count,
                           "offset": position, "bytes": len(chunk), "items": count, "data": chunk.hex()})
            position += len(chunk)
            finish(0, count)
        elif operation == "alloc":
            size, flags = struct.unpack("<2H", cpu.mem_read(args, 4))
            handle, pointer = 0x6000 + len(allocations) * 2, 0x2000 + len(allocations) * 0x100
            cpu.mem_write(DATA_BASE + handle, struct.pack("<H", pointer))
            allocations.append({"size": size, "flags": flags, "handle": handle, "pointer": pointer})
            events.append({"op": "alloc", "size": size, "flags": flags, "handle": handle})
            finish(4, handle)
        else:
            raise AssertionError(operation)

    cpu.hook_add(UC_HOOK_CODE, hook)
    cpu.emu_start(CODE_BASE + READ_START, 0, count=10000)
    assert stopped == [AUX_STOP] and cpu.reg_read(UC_X86_REG_IP) == AUX_STOP, (stopped, hex(cpu.reg_read(UC_X86_REG_IP)), events, position)
    assert cpu.reg_read(UC_X86_REG_SP) == 0x7000 and position == len(stream)
    output = bytearray(cpu.mem_read(DATA_BASE, 65536))
    output[0x6f00:0x8000] = INITIAL_DATA[0x6f00:0x8000]
    blocks = []
    for allocation in allocations:
        pointer, size, handle = allocation["pointer"], allocation["size"], allocation["handle"]
        blocks.append({"handle": handle, "size": size, "bytes": bytes(cpu.mem_read(DATA_BASE + pointer, size)).hex()})
        output[handle:handle + 2] = INITIAL_DATA[handle:handle + 2]
        output[pointer:pointer + size] = INITIAL_DATA[pointer:pointer + size]
    delta = []
    index = 0
    while index < len(INITIAL_DATA):
        if output[index] == INITIAL_DATA[index]:
            index += 1
            continue
        start = index
        while index < len(INITIAL_DATA) and output[index] != INITIAL_DATA[index]:
            index += 1
        delta.append({"offset": start, "bytes": output[start:index].hex()})
    return {"stopOffset": AUX_STOP, "events": events, "allocations": blocks, "delta": delta}


def list_payload(count, marker):
    header = struct.pack("<H", count) + bytes((marker + index) & 0xff for index in range(12))
    return header + bytes((marker + 12 + index) & 0xff for index in range(max(0, count - 1) * 10))


def main():
    source, save = SOURCE.read_bytes(), SAVE.read_bytes()
    source_hash = hashlib.sha256(source).hexdigest()
    save_hash = hashlib.sha256(save).hexdigest()
    assert source_hash == SOURCE_SHA256 and save_hash == SAVE_SHA256
    state_offset = word(save, 12)
    fixed_offset = state_offset - 15
    captured_fixed = save[fixed_offset:state_offset]
    captured = save[state_offset:state_offset + 64]
    assert (fixed_offset, state_offset, len(captured_fixed), len(captured)) == (1340, 1355, 15, 64)
    auxiliary_offset = state_offset + len(captured)
    captured_auxiliary = save[auxiliary_offset:auxiliary_offset + 12]
    assert auxiliary_offset == 1419 and len(captured_auxiliary) == 12
    code = image_segment(source, 19)
    fixed_trace = execute_fixed_fields(code, captured_fixed)

    cases = [("captured-save-state", captured)]
    distinct = bytearray(captured)
    for offset, value in ((23, 0x1234), (25, 0x5678), (27, 0x9abc), (33, 0xdef0)):
        struct.pack_into("<H", distinct, offset, value)
    cases.append(("synthetic-distinct-words", bytes(distinct)))
    boundaries = bytearray(captured)
    for offset, value in ((23, 0), (25, 0xffff), (27, 0x0080), (33, 0x8000)):
        struct.pack_into("<H", boundaries, offset, value)
    cases.append(("synthetic-word-boundaries", bytes(boundaries)))

    traces = [{"case": name, "stateBlock": state.hex(), **execute(code, state)} for name, state in cases]
    encoded = bytearray()
    for trace in traces:
        encoded.extend(bytes.fromhex(trace["stateBlock"]))
        for delta in trace["delta"]:
            raw = bytes.fromhex(delta["bytes"])
            encoded.extend(struct.pack("<HH", delta["offset"], len(raw)))
            encoded.extend(raw)
        encoded.extend(b"\xff\xff")
    part_two_cases = [
        ("synthetic-episode-two-distinct-state", bytes((0x2d + index * 37) & 0xff for index in range(64))),
    ]
    part_two_boundaries = bytearray([0x5a] * 64)
    for offset, value in ((0, 0x0000), (4, 0xffff), (6, 0x8000), (8, 0x7fff), (10, 0x0100),
                          (11, 0x0001), (13, 0xfffe), (15, 0x0000), (17, 0xffff), (19, 0x8000),
                          (21, 0x7fff), (23, 0x1234), (25, 0xabcd), (27, 0x55aa), (29, 0x0102),
                          (31, 0xfedc), (33, 0x8081)):
        struct.pack_into("<H", part_two_boundaries, offset, value)
    part_two_cases.append(("synthetic-episode-two-boundary-words", bytes(part_two_boundaries)))
    part_two_traces = [{"case": name, "stateBlock": state.hex(), **execute(code, state, part_one=False)}
                       for name, state in part_two_cases]
    part_two_encoded = bytearray()
    for trace in part_two_traces:
        part_two_encoded.extend(bytes.fromhex(trace["stateBlock"]))
        for delta in trace["delta"]:
            raw = bytes.fromhex(delta["bytes"])
            part_two_encoded.extend(struct.pack("<HH", delta["offset"], len(raw)))
            part_two_encoded.extend(raw)
        part_two_encoded.extend(b"\xff\xff")
    auxiliary_cases = [
        ("captured-empty-auxiliary-list", captured_auxiliary),
        ("synthetic-distinct-empty-list", bytes(range(0xa0, 0xaa)) + b"\0\0"),
        ("synthetic-present-zero-record-list", bytes(range(0xb0, 0xba)) + b"\x01\0" + list_payload(0, 0x20)),
        ("synthetic-one-record-list", bytes(range(0xc0, 0xca)) + b"\x01\0" + list_payload(1, 0x30)),
        ("synthetic-multiple-record-list", bytes(range(0xd0, 0xda)) + b"\x01\0" + list_payload(3, 0x40)),
    ]
    auxiliary_traces = [{"case": name, "stream": block.hex(), **execute_auxiliary_lists(code, block)}
                        for name, block in auxiliary_cases]
    auxiliary_encoded = bytearray()
    for trace in auxiliary_traces:
        auxiliary_encoded.extend(trace["case"].encode("ascii") + b"\0")
        auxiliary_encoded.extend(bytes.fromhex(trace["stream"]))
        auxiliary_encoded.extend(struct.pack("<H", trace["stopOffset"]))
        for delta in trace["delta"]:
            raw = bytes.fromhex(delta["bytes"])
            auxiliary_encoded.extend(struct.pack("<HH", delta["offset"], len(raw)))
            auxiliary_encoded.extend(raw)
        for allocation in trace["allocations"]:
            raw = bytes.fromhex(allocation["bytes"])
            auxiliary_encoded.extend(struct.pack("<HH", allocation["handle"], allocation["size"]))
            auxiliary_encoded.extend(raw)
        auxiliary_encoded.extend(b"\xff\xff")

    result = {
        "sourceSha256": source_hash,
        "saveSha256": save_hash,
        "fixedFields": {"saveOffset": fixed_offset, "byteCount": len(captured_fixed),
                        "capturedSha256": hashlib.sha256(captured_fixed).hexdigest(), **fixed_trace},
        "fixedFieldsInstructionSlice": {"startOffset": FIXED_START, "endOffsetExclusive": FIXED_STOP,
                                         "sha256": hashlib.sha256(code[FIXED_START:FIXED_STOP]).hexdigest()},
        "fixedFieldTargets": {"bytes[0..2]": "DS:41f2", "bytes[3..7]": "DS:3d8c",
                              "byte[8]": "DS:3d91", "bytes[9..14]": "DS:3d7c"},
        "nativeEntry": "1098:10bf",
        "branch": "local Part One discriminator at SS:BP-0x1a is nonzero",
        "episodeTwoBranch": "local Part One discriminator at SS:BP-0x1a is zero",
        "stateBlock": {"saveOffset": state_offset, "byteCount": len(captured), "capturedSha256": hashlib.sha256(captured).hexdigest()},
        "auxiliaryBlock": {"saveOffset": auxiliary_offset, "byteCount": len(captured_auxiliary),
                           "capturedSha256": hashlib.sha256(captured_auxiliary).hexdigest()},
        "instructionSlice": {"startOffset": START, "endOffsetExclusive": STOP,
                             "sha256": hashlib.sha256(code[START:STOP]).hexdigest()},
        "auxiliaryInstructionSlice": {"startOffset": READ_START, "endOffsetExclusive": AUX_STOP,
                                      "sha256": hashlib.sha256(code[READ_START:AUX_STOP]).hexdigest()},
        "targets": {"state[0..1]": "DS:4fce", "state[4..10]": "DS:4d58..4d5e",
                    "state[11..12]": "DS:3d0a", "state[13..14]": "DS:3d0c", "state[15..16]": "DS:0096",
                    "state[17..18]": "DS:023a", "state[19..20]": "DS:0238", "state[21..22]": "DS:074e",
                    "state[29..30]": "DS:0388", "state[31..32]": "DS:038a",
                    "state[33..34]": "DS:4d66", "state[23..24]": "DS:00b2",
                    "state[25..26]": "DS:4d68", "state[27..28]": "DS:4d6a"},
        "initialDataPattern": "byte(offset & 0xff)",
        "traces": traces,
        "nativeResultSha256": hashlib.sha256(encoded).hexdigest(),
        "partTwoTraces": part_two_traces,
        "partTwoNativeResultSha256": hashlib.sha256(part_two_encoded).hexdigest(),
        "auxiliaryListTraces": auxiliary_traces,
        "auxiliaryNativeResultSha256": hashlib.sha256(auxiliary_encoded).hexdigest(),
        "limits": [
            "Executes the original 1098:1013..107f fixed-field reads and 1098:10bf..1124 Part One and Episode II state-transfer branches; later reads and new-world initialization are not executed.",
            "The auxiliary slice starts after native 1010:0522 has successfully sought to the following block; file reads and successful LocalAlloc are shimmed over captured/synthetic bytes.",
            "It executes 1098:1141..1209, including present zero/one/multiple-entry lists. Native pointer cells are canonicalized; exact list bytes and DS mutations are compared.",
            "LocalAlloc failure UI, malformed heap states, later character conversion, world initialization and Episode Two gameplay remain outside this fixture.",
            "The captured block is from a native Episode I save. Episode II branch inputs and distinct-word/boundary probes are synthetic state blocks; no captured Episode II save is available.",
            "This proves the intermediate writes at 1098:1124; the full loader later overwrites DS:4d66 with 1 at 1098:16cd and the managed Episode Two import route remains refused.",
        ],
        "emulator": "Unicorn UC_MODE_16; CASTLE2 Code20 executes without instruction patches; Part One uses separate DS/SS, while the optimized Episode II and auxiliary-list stack copies execute with DS=SS and canonicalize stack scratch bytes.",
    }
    OUTPUT.write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps({"fixedFieldOffset": fixed_offset, "fixedFieldBytes": len(captured_fixed),
                      "fixedFieldDeltas": fixed_trace["delta"], "stateOffset": state_offset, "partOneCases": len(traces),
                      "nativeDeltas": [trace["delta"] for trace in traces],
                      "partTwoCases": len(part_two_traces),
                      "partTwoNativeDeltas": [trace["delta"] for trace in part_two_traces],
                      "instructionSliceSha256": result["instructionSlice"]["sha256"],
                      "auxiliaryListCases": len(auxiliary_traces),
                      "auxiliaryListDeltas": [trace["delta"] for trace in auxiliary_traces],
                      "auxiliaryInstructionSliceSha256": result["auxiliaryInstructionSlice"]["sha256"],
                      "output": str(OUTPUT)}, indent=2))


if __name__ == "__main__":
    main()
