from pathlib import Path
import sys
from unicorn import UC_HOOK_CODE, UC_HOOK_MEM_WRITE

root = Path(__file__).resolve().parents[2]
source_path = root / 'CastleOfTheWinds/analysis/check_episode_two_part_one_import.py'
source = source_path.read_text()
old_kernel_assert = '        assert old_kernel_end in source, "Episode Two kernel API dispatch changed."'
new_kernel_assert = '''        global_kernel_markers = (
            '    elif ordinal == 15:', '    elif ordinal == 16:', '    elif ordinal == 17:',
            '    elif ordinal == 18:', '    elif ordinal == 19:', '    elif ordinal == 20:',
        )
        assert all(marker in source for marker in global_kernel_markers), "Episode Two Global* kernel API dispatch changed."'''
assert source.count(old_kernel_assert) == 1
source = source.replace(old_kernel_assert, new_kernel_assert, 1)
# shortcut: the 4 KiB file buffer stays opaque because all native reads and writes are intercepted.
assert source.count('        source = HARNESS.read_text()\n') == 1
source = source.replace(
    '        source = HARNESS.read_text()\n',
    '        source = HARNESS.read_text()\n'
    '        source = source.replace(\'    if ordinal == 5:\\n        length, flags = struct.unpack("<HH", cpu.mem_read(args, 4))\\n        assert flags == 0x42 and 0 < length <= 512, (length, flags)\', '
    '                           \'    if ordinal == 5:\\n        length, flags = struct.unpack("<HH", cpu.mem_read(args, 4))\\n        if flags == 0x20 and length == 0x1000:\\n            ret(4, 0x7700)\\n            return\\n        assert flags == 0x42 and 0 < length <= 512, (length, flags)\', 1)\n'
    '        source = source.replace(\'    else:\\n        raise AssertionError(("unexpected KERNEL import", ordinal))\', '
    '                           \'    elif ordinal in (23, 24):\\n        (segment,) = struct.unpack("<H", cpu.mem_read(args, 2))\\n        assert segment == 0xffff, (ordinal, segment)\\n        ret(2, 0)\\n    else:\\n        raise AssertionError(("unexpected KERNEL import", ordinal))\', 1)\n',
    1)
assert source.count('NATIVE_PAGE15_PROBE = sys.argv[1:] == ["--native-page15-save"]') == 1
source = source.replace(
    'NATIVE_PAGE15_PROBE = sys.argv[1:] == ["--native-page15-save"]',
    'NATIVE_PAGE15_PROBE = sys.argv[1:] == ["--native-page15-save"]\nC2_WRITER_PROBE = True', 1)
anchor = '        def shim(cpu, address, size, user):\n'
writer_hook = '''        writer_active = [False]
        writer_output = bytearray()
        writer_position = [0]
        writer_calls = []
        writer_return_site = code19 + 0x0be0
        def c2_writer_hook(cpu, address, size, user):
            if address == writer_return_site:
                writer_calls.append(("return", cpu.reg_read(namespace["UC_X86_REG_AX"])) )
                cpu.emu_stop()
                return True
            if address == code2 + 0x097a:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                path, flags = struct.unpack("<2H", cpu.mem_read(data_base + sp + 4, 4))
                writer_calls.append(("path-check", path, flags))
                namespace["ret"](0, 2)
                return True
            if address == code2 + 0x2308:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                path, flags, mode, permissions = struct.unpack("<4H", cpu.mem_read(data_base + sp + 4, 8))
                raw = bytearray()
                for i in range(260):
                    byte = cpu.mem_read((cpu.reg_read(namespace["UC_X86_REG_DS"]) << 4) + path + i, 1)[0]
                    if byte == 0: break
                    raw.append(byte)
                else: raise AssertionError("C2 save path is unterminated")
                assert raw.decode("ascii") == "C2SAVE.SAV", (raw, flags, mode, permissions)
                writer_calls.append(("open", raw.decode("ascii"), flags, mode, permissions))
                cpu.reg_write(namespace["UC_X86_REG_EFLAGS"], cpu.reg_read(namespace["UC_X86_REG_EFLAGS"]) & ~(1 | 0x80 | 0x800))
                namespace["ret"](0, 3)
                return True
            if address == code2 + 0x02ea:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                pointer, unit, count, handle = struct.unpack("<4H", cpu.mem_read(data_base + sp + 4, 8))
                fd = cpu.mem_read(data_base + handle + 7, 1)[0]
                assert fd == 3, ("write file descriptor", hex(handle), fd)
                length = unit * count
                raw = bytes(cpu.mem_read((cpu.reg_read(namespace["UC_X86_REG_DS"]) << 4) + pointer, length))
                start = writer_position[0]
                end = start + len(raw)
                if end > len(writer_output): writer_output.extend(bytes(end - len(writer_output)))
                writer_output[start:end] = raw
                writer_position[0] = end
                writer_calls.append(("write", start, end, unit, count, pointer))
                namespace["ret"](0, count)
                return True
            if address == code2 + 0x05a4:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                (handle,) = struct.unpack("<H", cpu.mem_read(data_base + sp + 4, 2))
                assert cpu.mem_read(data_base + handle + 7, 1)[0] == 3, ("tell file descriptor", hex(handle))
                current = writer_position[0]
                writer_calls.append(("tell", current))
                namespace["ret"](0, current & 0xffff)
                cpu.reg_write(namespace["UC_X86_REG_DX"], current >> 16)
                return True
            if address == code2 + 0x0522:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                handle, low, high, origin = struct.unpack("<4H", cpu.mem_read(data_base + sp + 4, 8))
                assert cpu.mem_read(data_base + handle + 7, 1)[0] == 3, ("seek file descriptor", hex(handle))
                raw = low | high << 16
                signed = raw - 0x100000000 if raw & 0x80000000 else raw
                if origin == 0: target = signed
                elif origin == 1: target = writer_position[0] + signed
                elif origin == 2: target = len(writer_output) + signed
                else: raise AssertionError(("seek origin", origin))
                assert 0 <= target <= 0x100000, ("seek target", target, origin)
                writer_position[0] = target
                writer_calls.append(("seek", target, origin))
                namespace["ret"](0, 0)
                return True
            if address == code2 + 0x00bc:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                (handle,) = struct.unpack("<H", cpu.mem_read(data_base + sp + 4, 2))
                assert cpu.mem_read(data_base + handle + 7, 1)[0] == 3, ("close file descriptor", hex(handle))
                writer_calls.append(("close", handle))
                namespace["ret"](0, 0)
                return True
            if address == code2 + 0x09dc:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                (path,) = struct.unpack("<H", cpu.mem_read(data_base + sp + 4, 2))
                writer_calls.append(("delete", path))
                namespace["ret"](0, 2)
                return True
            if address == code2 + 0x09b0:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                args = struct.unpack("<2H", cpu.mem_read(data_base + sp + 4, 4))
                raise AssertionError(("unexpected save backup rename", args))
            if address == segments[4]["address"] + 0x0298:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                args = struct.unpack("<2H", cpu.mem_read(data_base + sp + 4, 4))
                assert args == (0, 0x042e), ("status", args)
                writer_calls.append(("success-status", args))
                namespace["ret"](4, 0)
                return True
            return False

'''
assert source.count(anchor) == 1
source = source.replace(anchor, writer_hook + anchor + '            if writer_active[0] and c2_writer_hook(cpu, address, size, user):\n                return\n', 1)
run_anchor = '        namespace["story_page_mode"] = False\n'
run_code = '''        if C2_WRITER_PROBE:
            pre_save_data = bytes(cpu.mem_read(data_base, 0x10000))
            pre_save_global_data = bytes(cpu.mem_read(0xE0000, 0x10000))
            pre_save_heap = heap.copy()
            pre_save_global_blocks = {handle: values.copy() for handle, values in namespace["global_blocks"].items()}
            pre_save_counters = (namespace["next_handle"], namespace["next_global_handle"][0], namespace["next_global_offset"][0])
            save_path = 0xe300
            cpu.mem_write(data_base + save_path, b"C2SAVE.SAV\\0")
            for handle, (pointer, length) in heap.items():
                assert save_path + 11 <= pointer or pointer + length <= save_path, ("save path overlaps heap", hex(handle), hex(pointer), length)
            current_sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
            call_sp = current_sp - 6
            cpu.mem_write(data_base + call_sp, struct.pack("<3H", 0x0be0, code19 >> 4, save_path))
            writer_active[0] = True
            for register, value in (
                (namespace["UC_X86_REG_CS"], code19 >> 4),
                (namespace["UC_X86_REG_DS"], data_selector),
                (namespace["UC_X86_REG_SS"], data_selector),
                (namespace["UC_X86_REG_ES"], data_selector),
                (namespace["UC_X86_REG_SP"], call_sp),
            ):
                cpu.reg_write(register, value)
            cpu.emu_start(code19 + 0x01fe, 0, count=100_000_000)
            if not any(call[0] == "return" for call in writer_calls):
                raise AssertionError(("Native C2 writer did not return", hex(cpu.reg_read(namespace["UC_X86_REG_CS"])), hex(cpu.reg_read(namespace["UC_X86_REG_IP"])), writer_calls[-20:]))
            stream = bytes(writer_output)
            assert stream[:6] == b"\\x77\\x77\\x01\\x01\\x00C", stream[:8]
            save_hash = hashlib.sha256(stream).hexdigest()
            assert save_hash == "55e52fd9e8888f91bce5b7bbe3d7cddd60b36d82649e3facc8539c77cdb4e7e5", save_hash
            save_status_calls = namespace["status_calls"].copy()
            assert save_status_calls == [[0, "Game Saved."]], save_status_calls

            cpu.mem_write(data_base, pre_save_data)
            cpu.mem_write(0xE0000, pre_save_global_data)
            heap.clear()
            heap.update(pre_save_heap)
            namespace["global_blocks"].clear()
            namespace["global_blocks"].update(pre_save_global_blocks)
            namespace["next_handle"], namespace["next_global_handle"][0], namespace["next_global_offset"][0] = pre_save_counters
            imported_save = bytearray(stream)
            file_position[0] = 128
            writer_active[0] = False
            namespace["user_calls"].clear()
            namespace["status_calls"].clear()
            reads.clear(); seeks.clear(); presentation_shims.clear(); stopped.clear()
            result.clear(); imported_story[:] = [{"kind": "C2 native save load"}]
            story_history_before.clear()
            namespace["story_page_mode"] = False
            cpu.mem_write(data_base + bp - 0x300, stream[:128])
            cpu.mem_write(data_base + bp - 0x0e, struct.pack("<H", 1))
            for register, value in (
                (namespace["UC_X86_REG_CS"], code19 >> 4),
                (namespace["UC_X86_REG_DS"], data_selector),
                (namespace["UC_X86_REG_SS"], data_selector),
                (namespace["UC_X86_REG_ES"], data_selector),
                (namespace["UC_X86_REG_BP"], bp),
                (namespace["UC_X86_REG_SP"], bp - 0x3CE),
            ):
                cpu.reg_write(register, value)
            map_writes = {}
            position_writes = []
            map_build_calls = []
            current_map_build = [None]
            def trace_map_write(cpu, _access, address, size, value, _user):
                for i in range(size):
                    offset = address + i - data_base
                    if not 0x0CF2 <= offset < 0x3CF2:
                        continue
                    old = cpu.mem_read(address + i, 1)[0]
                    new = (value >> (i * 8)) & 0xff
                    if old != new:
                        segment = cpu.reg_read(namespace["UC_X86_REG_CS"])
                        instruction = cpu.reg_read(namespace["UC_X86_REG_IP"])
                        segment_index = next(index for index, item in enumerate(segments) if item["address"] >> 4 == segment)
                        write = {
                            "before": old, "after": new,
                            "segment": segment, "segmentIndex": segment_index,
                            "instruction": instruction,
                            "instructionBytes": bytes(cpu.mem_read((segment << 4) + instruction, 8)).hex(),
                        }
                        if offset in (0x4e22, 0x4e23):
                            position_writes.append({"offset": offset, **write})
                        if 0x0CF2 <= offset < 0x3CF2:
                            map_writes[offset] = write
            cpu.hook_add(UC_HOOK_MEM_WRITE, trace_map_write)
            area_builder = segments[21]["address"]
            def trace_area_builder(cpu, address, _size, _user):
                bp0 = cpu.reg_read(namespace["UC_X86_REG_BP"])
                if address == area_builder + 0x35:
                    current_map_build[0] = {"iterations": [], "allocations": []}
                    map_build_calls.append(current_map_build[0])
                elif address == area_builder + 0x3a:
                    bx0, cs0 = struct.unpack("<2H", cpu.mem_read(data_base + bp0 - 8, 4))
                    iteration = struct.unpack("<H", cpu.mem_read(data_base + bp0 - 0x0c, 2))[0]
                    row = bytes(cpu.mem_read((cs0 << 4) + bx0, 13))
                    current_map_build[0]["iterations"].append({"number": iteration, "row": row.hex()})
                elif address == area_builder + 0x77:
                    map_cell = struct.unpack("<H", cpu.mem_read(data_base + bp0 - 0x0a, 2))[0]
                    row_offset, row_segment = struct.unpack("<2H", cpu.mem_read(data_base + bp0 - 8, 4))
                    row = bytes(cpu.mem_read((row_segment << 4) + row_offset, 13))
                    slot = cpu.reg_read(namespace["UC_X86_REG_AX"]) & 0xff
                    local_handle = struct.unpack("<H", cpu.mem_read(data_base + bp0 - 4, 2))[0]
                    iteration = struct.unpack("<H", cpu.mem_read(data_base + bp0 - 0x0c, 2))[0]
                    current_map_build[0]["allocations"].append({"iteration": iteration, "slot": slot,
                        "handle": local_handle, "mapCell": map_cell, "record": row[5:13].hex()})
                elif address == area_builder + 0xa7:
                    current_map_build[0]["loopCounter"] = struct.unpack("<H", cpu.mem_read(data_base + bp0 - 0x0c, 2))[0]
            cpu.hook_add(UC_HOOK_CODE, trace_area_builder)
            cpu.emu_start(code19 + 0x0e0c, 0, count=100_000_000)
            preloaded_map_build_calls = map_build_calls.copy()
            post_load_data = bytes(cpu.mem_read(data_base, 0x10000))
            comparable = {name: pre_save_data[offset:offset + length] == post_load_data[offset:offset + length]
                          for name, (offset, length) in namespace["MOVEMENT_RANGES"].items()}

            def object_records(data, allocation_map):
                found = {}
                for index in range(1, 256):
                    handle = struct.unpack_from("<H", data, 0x4a66 + index * 2)[0]
                    if handle:
                        pointer, length = allocation_map[handle]
                        found[index] = {"handle": handle, "record": bytes(data[pointer:pointer + length])}
                return found

            old_records = object_records(pre_save_data, pre_save_heap)
            new_records = object_records(post_load_data, heap)
            old_indexes, new_indexes = sorted(old_records), sorted(new_records)
            same_records = [index for index in sorted(old_records.keys() & new_records.keys())
                            if old_records[index]["record"] == new_records[index]["record"]]
            map_before, map_after = pre_save_data[0x0cf2:0x3cf2], post_load_data[0x0cf2:0x3cf2]
            map_differences = [[index + 0x0cf2, before, after]
                               for index, (before, after) in enumerate(zip(map_before, map_after)) if before != after]
            map_write_sites = [{"offset": offset, **map_writes[offset]} for offset, _, _ in map_differences]
            assert all(site["after"] == value for site, (_, _, value) in zip(map_write_sites, map_differences)), map_write_sites
            c2_path = ROOT / "castwind/castle2/CASTLE2.EXE"
            c1_path = ROOT / "castwind/castle1/CASTLE1.EXE"
            import_script = ROOT / "CastleOfTheWinds/analysis/check_episode_two_part_one_import.py"
            writer_asm = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-import-list-consumers/1098_01fe-FUN_1098_01fe.asm"
            loader_asm = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-import-route/1098_0ba6-FUN_1098_0ba6.asm"
            save_fixture = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-application-save-page15.bin"
            oracle_fixture = ROOT / "CastleOfTheWinds/evidence/ghidra/episode-2-application-save-page15-oracle.json"
            assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == 0 and cpu.reg_read(namespace["UC_X86_REG_IP"]) == 0
            assert file_position[0] == len(stream) and len(reads) == 42 and len(seeks) == 9
            assert not namespace["status_calls"]
            assert all(value for name, value in comparable.items() if name != "objectHandles")
            assert old_indexes == list(range(1, 34)) and new_indexes == list(range(1, 61))
            assert same_records == old_indexes
            assert len(map_differences) == 33
            pre_hash = hashlib.sha256(pre_save_data).hexdigest()
            post_hash = hashlib.sha256(post_load_data).hexdigest()
            pre_map_hash = hashlib.sha256(map_before).hexdigest()
            post_map_hash = hashlib.sha256(map_after).hexdigest()
            c1_hash = hashlib.sha256(c1_path.read_bytes()).hexdigest()
            c2_hash = hashlib.sha256(c2_path.read_bytes()).hexdigest()
            import_hash = hashlib.sha256(import_script.read_bytes()).hexdigest()
            part_one_save_hash = hashlib.sha256(SAVE_PATH.read_bytes()).hexdigest()
            writer_hash = hashlib.sha256(writer_asm.read_bytes()).hexdigest()
            loader_hash = hashlib.sha256(loader_asm.read_bytes()).hexdigest()
            assert c1_hash == "e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0"
            assert c2_hash == "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"
            assert import_hash == "5af43d2d8600d897e57ba362525bb5e25c0f3e300b1234366451dd225a3a7458"
            assert part_one_save_hash == "26a9230a3f53f958091ed996afb4b30ba7a438f1e8a366a553febbb1a1e72953"
            assert writer_hash == "d68e2821c3cb1a4b9fecc3ebdf1f777f33385b008e2f6386b73414a27631c020"
            assert loader_hash == "437df8d9c96b05b5138bdb259b98b0988be1a4d608742cdf994aad1970abf059"
            assert pre_hash == "33befa3542c22185a4f0592f758d08f4e4ac92a6f742a8a28cd3bef98b4c5ba3", pre_hash
            assert post_hash == "bbdd353f3376552c9101ef928be6fb6708cbe0fcb2d4c0ef78ff740d3a9693fb", post_hash
            assert pre_map_hash == "eade287c552871154e83cec29fa02d9f6b01a552e92857b12a9fd739446b3d10"
            assert post_map_hash == "ddd60b9804138761e60c667b0e987019c848915a3f6319c51a91f653db936bf9"
            record = {
                "episodeOneExecutableSha256": c1_hash,
                "episodeTwoExecutableSha256": c2_hash,
                "partOneImportHarnessSha256": import_hash,
                "partOneSaveSha256": part_one_save_hash,
                "writerInstructionSha256": writer_hash,
                "loaderInstructionSha256": loader_hash,
                "writer": "CASTLE2 1098:01fe; bounded in-memory file and Win16 memory shims",
                "preSaveDataSha256": pre_hash,
                "nativeSave": {"bytes": len(stream), "sha256": save_hash, "header": stream[:128].hex(),
                               "statusCalls": save_status_calls},
                "loader": {
                    "entry": "CASTLE2 1098:0e0c after the 128-byte native header read",
                    "return": "far return to 0000:0000",
                    "bytesConsumed": file_position[0], "readCalls": len(reads), "seekCalls": len(seeks),
                    "readRanges": reads, "seekTrace": seeks,
                    "statusCalls": namespace["status_calls"],
                    "preservedMovementRanges": sorted(name for name, value in comparable.items() if value),
                    "objectHandlesReallocated": not comparable["objectHandles"],
                    "floorObjectRecordsBefore": len(old_indexes), "objectRecordsAfterLoad": len(new_indexes),
                    "unchangedOriginalObjectRecords": len(same_records),
                    "floorObjectsBefore": [{"index": index, "handle": old_records[index]["handle"],
                                            "record": old_records[index]["record"].hex()} for index in old_indexes],
                    "map": {"beforeSha256": pre_map_hash, "afterSha256": post_map_hash,
                            "changedBytes": len(map_differences), "changes": map_differences,
                            "instructionWrites": map_write_sites},
                    "startAreaRebuilds": preloaded_map_build_calls,
                    "loadedDataSha256": post_hash,
                },
                "loadedData": post_load_data.hex(),
                "loadedObjects": [{"index": index, "handle": new_records[index]["handle"],
                                   "record": new_records[index]["record"].hex()} for index in new_indexes],
                "loadedAllocations": [
                    {"handle": handle, "pointer": pointer, "length": length,
                     "record": bytes(post_load_data[pointer:pointer + length]).hex()}
                    for handle, (pointer, length) in sorted(heap.items())
                ],
            }

            cold_baseline = bytes(namespace["initial_data"])
            cpu.mem_write(data_base, cold_baseline)
            cpu.mem_write(0xE0000, bytes(0x10000))
            heap.clear(); namespace["global_blocks"].clear()
            namespace["next_handle"], namespace["next_pointer"] = 0x6000, 0xF000
            namespace["next_global_handle"][0], namespace["next_global_offset"][0] = 0xA000, 0x1000
            writer_active[0] = False
            file_position[0] = 128
            reads.clear(); seeks.clear(); presentation_shims.clear(); stopped.clear(); result.clear()
            namespace["user_calls"].clear(); namespace["status_calls"].clear()
            namespace["story_page_calls"].clear(); namespace["story_page_mode"] = False
            imported_story[:] = [{"kind": "C2 application save from initial data segment"}]
            story_history_before.clear(); map_writes.clear(); position_writes.clear()
            map_build_calls.clear(); current_map_build[0] = None
            cpu.mem_write(data_base + bp - 0x300, stream[:128])
            cpu.mem_write(data_base + bp - 0x0e, struct.pack("<H", 1))
            for register, value in (
                (namespace["UC_X86_REG_CS"], code19 >> 4),
                (namespace["UC_X86_REG_DS"], data_selector),
                (namespace["UC_X86_REG_SS"], data_selector),
                (namespace["UC_X86_REG_ES"], data_selector),
                (namespace["UC_X86_REG_BP"], bp),
                (namespace["UC_X86_REG_SP"], bp - 0x3CE),
                (namespace["UC_X86_REG_EFLAGS"], 0x202),
            ):
                cpu.reg_write(register, value)
            cold_rng_writes = []
            cold_rng_calls = []
            rng_start, rng_end = data_base + 0x4FCA, data_base + 0x4FCE
            def trace_cold_rng_write(cpu, _access, address, size, value, _user):
                if address >= rng_end or address + size <= rng_start:
                    return
                cs = cpu.reg_read(namespace["UC_X86_REG_CS"])
                ip = cpu.reg_read(namespace["UC_X86_REG_IP"])
                segment_index = next(index for index, item in enumerate(segments) if item["address"] >> 4 == cs)
                old = bytes(cpu.mem_read(address, size))
                new = bytes((value >> (i * 8)) & 0xff for i in range(size))
                start, end = max(address, rng_start), min(address + size, rng_end)
                cold_rng_writes.append({"segmentIndex": segment_index, "offset": ip,
                    "instructionBytes": bytes(cpu.mem_read((cs << 4) + ip, 8)).hex(),
                    "addressOffset": start - data_base,
                    "before": old[start - address:end - address].hex(),
                    "after": new[start - address:end - address].hex()})
            random_entry = segments[8]["address"] + 0x031A
            def trace_cold_rng_call(cpu, address, _size, _user):
                if address != random_entry:
                    return
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                return_offset, return_segment = struct.unpack("<HH", cpu.mem_read(data_base + sp, 4))
                segment_index = next(index for index, item in enumerate(segments) if item["address"] >> 4 == return_segment)
                (bound,) = struct.unpack("<H", cpu.mem_read(data_base + sp + 4, 2))
                cold_rng_calls.append({"callerSegmentIndex": segment_index, "callerOffset": return_offset,
                    "bound": bound, "state": bytes(cpu.mem_read(data_base + 0x4FCA, 4)).hex()})
            cold_rng_hook = cpu.hook_add(UC_HOOK_MEM_WRITE, trace_cold_rng_write)
            cold_rng_call_hook = cpu.hook_add(UC_HOOK_CODE, trace_cold_rng_call)
            cpu.emu_start(code19 + 0x0e0c, 0, count=100_000_000)
            cpu.hook_del(cold_rng_hook)
            cpu.hook_del(cold_rng_call_hook)
            cold_map_build_calls = map_build_calls.copy()
            cold_data = bytes(cpu.mem_read(data_base, 0x10000))
            cold_objects = object_records(cold_data, heap)
            cold_indexes = sorted(cold_objects)
            cold_map = cold_data[0x0cf2:0x3cf2]
            cold_map_changes = [[index + 0x0cf2, before, after]
                                for index, (before, after) in enumerate(zip(cold_baseline[0x0cf2:0x3cf2], cold_map))
                                if before != after]
            cold_map_sites = [{"offset": offset, **map_writes[offset]} for offset, _, _ in cold_map_changes]
            cold_hash = hashlib.sha256(cold_data).hexdigest()
            cold_map_hash = hashlib.sha256(cold_map).hexdigest()
            assert stopped and file_position[0] == len(stream) and len(reads) == 42 and len(seeks) == 9
            assert not namespace["status_calls"] and cold_indexes == list(range(1, 67)) and len(heap) == 74
            assert cold_hash == "984eff7520071c30e525340775d84a25499207a5edc672ac6510d1302a3a7f67", cold_hash
            assert cold_map_hash == "e1ab12123e614abee4e4959755e692b40c12d6c93b4c2b19db4900582216487d", cold_map_hash
            record["coldLoad"] = {
                "entry": "CASTLE2 1098:0e0c after the 128-byte header read from the executable's initial data segment",
                "baselineDataSha256": hashlib.sha256(cold_baseline).hexdigest(),
                "loadedDataSha256": cold_hash,
                "readCalls": len(reads), "seekCalls": len(seeks), "bytesConsumed": file_position[0],
                "statusCalls": namespace["status_calls"],
                "map": {"beforeSha256": hashlib.sha256(cold_baseline[0x0cf2:0x3cf2]).hexdigest(),
                        "afterSha256": cold_map_hash, "changedBytes": len(cold_map_changes),
                        "changes": cold_map_changes, "instructionWrites": cold_map_sites},
                "position": {"before": [cold_baseline[0x4e23], cold_baseline[0x4e22]],
                             "after": [cold_data[0x4e23], cold_data[0x4e22]], "writes": position_writes},
                "startAreaRebuilds": cold_map_build_calls,
                "generationRng": cold_data[0x4FCA:0x4FCE].hex(),
                "generationRngWrites": cold_rng_writes,
                "generationRandomCalls": cold_rng_calls,
                "objectRecordsAfterLoad": len(cold_indexes),
                "loadedData": cold_data.hex(),
                "loadedObjects": [{"index": index, "handle": cold_objects[index]["handle"],
                                   "record": cold_objects[index]["record"].hex()} for index in cold_indexes],
                "loadedAllocations": [
                    {"handle": handle, "pointer": pointer, "length": length,
                     "record": bytes(cold_data[pointer:pointer + length]).hex()}
                    for handle, (pointer, length) in sorted(heap.items())
                ],
            }
            save_fixture.write_bytes(stream)
            oracle_fixture.write_text(json.dumps(record, indent=2) + "\\n")
            print(json.dumps({"nativeSaveBytes": len(stream), "nativeSaveSha256": save_hash,
                              "loadReadCalls": len(reads), "loadedDataSha256": post_hash,
                              "mapBytesRebuilt": len(map_differences),
                              "fixture": str(save_fixture.relative_to(ROOT)),
                              "oracle": str(oracle_fixture.relative_to(ROOT))}))
            raise SystemExit(0)

'''
assert source.count(run_anchor) == 1
source = source.replace(run_anchor, run_anchor + run_code, 1)
sys.argv[:] = [str(source_path), "--native-page15-save"]
exec(compile(source, str(source_path), "exec"), {
    "__file__": str(source_path), "__name__": "__main__", "UC_HOOK_MEM_WRITE": UC_HOOK_MEM_WRITE,
    "UC_HOOK_CODE": UC_HOOK_CODE,
})
