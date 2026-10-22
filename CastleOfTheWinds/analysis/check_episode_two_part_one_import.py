"""Execute the CASTLE2 Part One save-import route through level-zero initialization."""
import contextlib
import gzip
import hashlib
import io
import json
from pathlib import Path
import re
import struct
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
HARNESS = ROOT / "CastleOfTheWinds/analysis/check_episode_two_new_player.py"
NATIVE_PAGE15_PROBE = sys.argv[1:] == ["--native-page15-save"]
assert sys.argv[1:] in ([], ["--native-page15-save"]), sys.argv[1:]
SAVE_PATH = ROOT / "CastleOfTheWinds/evidence/ghidra" / (
    "application-save-page15-winner-episode-1.bin" if NATIVE_PAGE15_PROBE else "application-save-stream-episode-1.bin"
)
OUTPUT = ROOT / "CastleOfTheWinds/evidence/ghidra" / (
    "episode-2-part-one-native-page15-import-oracle.json.gz" if NATIVE_PAGE15_PROBE else "episode-2-part-one-import-oracle.json.gz"
)
SOURCE_HASH = "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e"


def execute_import(save):
    with tempfile.TemporaryDirectory(prefix="cotw-c2-import-") as temporary:
        source = HARNESS.read_text()
        for name, filename in (
            ("OUTPUT", "new-player.json.gz"),
            ("WORLD_OUTPUT", "new-world.json.gz"),
            ("MOVEMENT_OUTPUT", "movement.json.gz"),
        ):
            source, count = re.subn(rf"^{name} = .*?$", f'{name} = Path(r"{temporary}/{filename}")', source, count=1, flags=re.MULTILINE)
            assert count == 1, f"Could not redirect the Episode Two base harness output {name}."
        source = source.replace(
            "heap = {}\nnext_handle = 0x6000\nnext_pointer = 0xF000",
            "heap = {}\nglobal_blocks = {}\nnext_global_handle = [0xA000]\nnext_global_offset = [0x1000]\nnext_handle = 0x6000\nnext_pointer = 0xF000",
            1,
        )
        old_unmapped_call = "    if address not in stubs:\n        return\n"
        assert old_unmapped_call in source, "Episode Two imported API hook entry changed."
        global_api_hook = '''    global_call = address - (0x32F0 << 4)
    if 0 <= global_call <= 0x36:
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = DATA_BASE + sp + 4
        if global_call == 0x20:
            low, high, flags = struct.unpack("<3H", cpu.mem_read(args, 6))
            length = low | high << 16
            assert flags == 0x42 and length > 0, (flags, length)
            handle, pointer = next_global_handle[0], next_global_offset[0]
            next_global_handle[0] += 2
            next_global_offset[0] += (length + 15) & ~15
            global_blocks[handle] = {"offset": pointer, "length": length}
            cpu.mem_write(0xE0000 + pointer, bytes(length))
            ret(6, handle)
            return
        if global_call == 0x34:
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            ret(2, global_blocks[handle]["length"])
            return
        if global_call == 0x2C:
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            ret(2, global_blocks[handle]["offset"])
            cpu.reg_write(UC_X86_REG_DX, 0xE000)
            return
        if global_call == 0x30:
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            assert handle in global_blocks
            ret(2, 1)
            return
        if global_call == 0x28:
            (handle,) = struct.unpack("<H", cpu.mem_read(args, 2))
            global_blocks.pop(handle)
            ret(2, 0)
            return
        if global_call == 0x24:
            flags, low, high, handle = struct.unpack("<4H", cpu.mem_read(args, 8))
            length = low | high << 16
            assert flags == 0x42 and handle in global_blocks and length > 0, (handle, length, flags)
            block = global_blocks[handle]
            previous = bytes(cpu.mem_read(0xE0000 + block["offset"], min(block["length"], length)))
            cpu.mem_write(0xE0000 + block["offset"], previous + bytes(max(0, length - len(previous))))
            block["length"] = length
            ret(8, handle)
            return
        raise AssertionError(("unexpected direct Global* call", hex(global_call)))
    if address not in stubs:
        return
'''
        source = source.replace(old_unmapped_call, global_api_hook, 1)
        old_kernel_end = '''    elif ordinal == 9:
        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]
        assert handle in heap
        ret(2)
    else:
        raise AssertionError(("unexpected KERNEL import", ordinal))
'''
        assert old_kernel_end in source, "Episode Two kernel API dispatch changed."
        global_kernel_apis = '''    elif ordinal == 9:
        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]
        assert handle in heap
        ret(2)
    elif ordinal == 15:
        low, high, flags = struct.unpack("<3H", cpu.mem_read(args, 6))
        length = low | high << 16
        assert flags == 0x42 and length > 0, (flags, length)
        handle, pointer = next_global_handle[0], next_global_offset[0]
        next_global_handle[0] += 2
        next_global_offset[0] += (length + 15) & ~15
        global_blocks[handle] = {"offset": pointer, "length": length}
        cpu.mem_write(0xE0000 + pointer, bytes(length))
        ret(6, handle)
    elif ordinal == 16:
        flags, low, high, handle = struct.unpack("<4H", cpu.mem_read(args, 8))
        length = low | high << 16
        assert flags == 0x42 and handle in global_blocks and length > 0, (handle, length, flags)
        block = global_blocks[handle]
        previous = bytes(cpu.mem_read(0xE0000 + block["offset"], min(block["length"], length)))
        cpu.mem_write(0xE0000 + block["offset"], previous + bytes(max(0, length - len(previous))))
        block["length"] = length
        ret(8, handle)
    elif ordinal == 17:
        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]
        global_blocks.pop(handle)
        ret(2, 0)
    elif ordinal == 18:
        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]
        ret(2, global_blocks[handle]["offset"])
        cpu.reg_write(UC_X86_REG_DX, 0xE000)
    elif ordinal == 19:
        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]
        assert handle in global_blocks
        ret(2, 1)
    elif ordinal == 20:
        handle = struct.unpack("<H", cpu.mem_read(args, 2))[0]
        ret(2, global_blocks[handle]["length"])
    else:
        raise AssertionError(("unexpected KERNEL import", ordinal))
'''
        source = source.replace(old_kernel_end, global_kernel_apis, 1)
        old_module_check = '    assert module == 1, ("unexpected imported module", module, ordinal,'
        assert old_module_check in source, "Episode Two imported module dispatch changed."
        source = source.replace(old_module_check,
                                '    if module == 2 and ordinal == 69:\n        ret(2, 1)\n        return\n    assert module == 1, ("unexpected imported module", module, ordinal,', 1)
        old_user_map = 'user_api = {109: ("PEEKMESSAGE", 14, 0), 124: ("UPDATEWINDOW", 2, 1), 175:'
        assert old_user_map in source, "Episode Two user-call shim table changed."
        source = source.replace(old_user_map,
                                'user_api = {109: ("PEEKMESSAGE", 14, 0), 22: ("SETFOCUS", 2, 0), 34: ("ENABLEWINDOW", 4, 1), 62: ("SETSCROLLPOS", 8, 1), 69: ("SETCURSOR", 2, 0), 71: ("SHOWCURSOR", 2, 0), 124: ("UPDATEWINDOW", 2, 1), 155: ("ENABLEMENUITEM", 6, 1), 157: ("GETMENU", 2, 0), 158: ("SETMENU", 4, 1), 159: ("GETSUBMENU", 4, 0), 160: ("DRAWMENUBAR", 2, 1), 174: ("LOADICON", 6, 0x1234), 175:', 1)
        old_page_check = 'assert arguments in ([260, 0, 2, 0, 0], [260, 0, 3, 0, 0]), arguments'
        assert old_page_check in source, "Episode Two story resource shim changed."
        source = source.replace(old_page_check,
                                'assert arguments in ([260, 0, 1, 0, 0], [260, 0, 2, 0, 0], [260, 0, 3, 0, 0]), arguments', 1)
        namespace = {"__file__": str(HARNESS), "__name__": "<episode-two-import-oracle>"}
        with contextlib.redirect_stdout(io.StringIO()):
            exec(compile(source, str(HARNESS), "exec"), namespace)
        namespace["story_page_data"][1] = (ROOT / "CastleOfTheWinds/recovered/episode-2/resource-1062-custom-260.bin").read_bytes()

        cpu, segments, heap = namespace["cpu"], namespace["segments"], namespace["heap"]
        data_segment = segments[27]
        loader_changes = [
            {"offset": offset, "original": original, "loaded": loaded}
            for offset, (original, loaded) in enumerate(zip(data_segment["original"], data_segment["data"]))
            if original != loaded
        ]
        data_base = 0xD0000
        cpu.mem_write(data_base, bytes(0x10000))
        cpu.mem_write(data_base, namespace["initial_data"])
        heap.clear()
        namespace["next_handle"] = 0x6000
        namespace["user_calls"].clear()
        namespace["status_calls"].clear()

        imported_save = bytearray(save)
        if NATIVE_PAGE15_PROBE:
            assert imported_save[178] & 2, imported_save[178]
        else:
            imported_save[178] |= 2
        code19, code2, code1, code0 = (segments[index]["address"] for index in (19, 2, 1, 0))
        bp, data_selector = 0xF800, 0xD000
        cpu.mem_write(data_base + bp - 0x300, bytes(imported_save[:128]))
        cpu.mem_write(data_base + bp - 0x0E, struct.pack("<H", 1))
        for register, value in (
            (namespace["UC_X86_REG_CS"], code19 >> 4),
            (namespace["UC_X86_REG_DS"], data_selector),
            (namespace["UC_X86_REG_SS"], data_selector),
            (namespace["UC_X86_REG_ES"], data_selector),
            (namespace["UC_X86_REG_BP"], bp),
            (namespace["UC_X86_REG_SP"], bp - 0x3CE),
        ):
            cpu.reg_write(register, value)

        file_position = [128]
        reads, seeks, presentation_shims, stopped, result, imported_story, story_history_before = [], [], [], [], [], [], []
        mode_update_address = code0 + 0x1E7A
        story_entry_address = segments[14]["address"] + 0x1BBE
        menu_update_address = segments[26]["address"] + 0x049E
        control_menu_address = segments[18]["address"] + 0x1E5C
        story_return_address = code19 + 0x16FF
        import_return_address = code19 + 0x1819

        def shim(cpu, address, size, user):
            if address == menu_update_address:
                presentation_shims.append("10d0:049e native menu rebuild")
                namespace["ret"](0, 0)
                return
            if address == control_menu_address:
                presentation_shims.append("1090:1e5c native dynamic menu and dialog-control update")
                namespace["ret"](0, 0)
                return
            if address == mode_update_address:
                data = bytes(cpu.mem_read(data_base, 0x10000))
                allocations = [
                    {"handle": handle, "pointer": pointer, "length": length,
                     "hex": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
                    for handle, (pointer, length) in sorted(heap.items())
                ]
                result.append((data, allocations))
                return
            if address == story_entry_address:
                namespace["story_page_calls"].clear()
                namespace["story_page_mode"] = True
                data = bytes(cpu.mem_read(data_base, 0x10000))
                story_history_before.append(data[0x4E34:0x4E3C].hex())
                return
            if address == story_return_address:
                data = bytes(cpu.mem_read(data_base, 0x10000))
                raw = bytearray()
                for offset in range(len(namespace["story_page_data"][1]) + 1):
                    value = cpu.mem_read(0xE0000 + offset, 1)[0]
                    if value == 0:
                        break
                    raw.append(value)
                else:
                    raise AssertionError("Native C2 imported story text is not terminated.")
                imported_story.append({
                    "page": 1,
                    "historyBefore": story_history_before[0],
                    "historyAfter": data[0x4E34:0x4E3C].hex(),
                    "pageText": raw.decode("latin-1"),
                    "pageTextSha256": hashlib.sha256(raw).hexdigest(),
                    "pageCalls": namespace["story_page_calls"].copy(),
                    "resourceLength": len(namespace["story_page_data"][1]),
                    "resourceSha256": hashlib.sha256(namespace["story_page_data"][1]).hexdigest(),
                })
                return
            if address == import_return_address:
                data = bytes(cpu.mem_read(data_base, 0x10000))
                state = {
                    name: data[offset:offset + length].hex()
                    for name, (offset, length) in namespace["MOVEMENT_RANGES"].items()
                }
                imported_story[0]["startupState"] = state
                imported_story[0]["startupMapSha256"] = hashlib.sha256(data[0x0CF2:0x3CF2]).hexdigest()
                stopped.append(True)
                cpu.emu_stop()
                return
            if address == code2 + 0x01FA:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                destination, unit, count, handle = struct.unpack("<4H", cpu.mem_read(data_base + sp + 4, 8))
                start = file_position[0]
                length = unit * count
                chunk = imported_save[start:start + length]
                assert len(chunk) == length, ("Unexpected short native read", start, unit, count)
                cpu.mem_write((cpu.reg_read(namespace["UC_X86_REG_DS"]) << 4) + destination, bytes(chunk))
                file_position[0] += length
                reads.append({"offset": start, "destination": destination, "unit": unit, "count": count, "handle": handle})
                namespace["ret"](0, count)
            elif address == code2 + 0x0522:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                handle, low, high, mode = struct.unpack("<4H", cpu.mem_read(data_base + sp + 4, 8))
                raw_offset = low | high << 16
                signed_offset = raw_offset - 0x100000000 if raw_offset & 0x80000000 else raw_offset
                if mode == 0:
                    target = raw_offset
                elif mode == 1:
                    target = file_position[0] + signed_offset
                elif mode == 2:
                    target = len(imported_save) + signed_offset
                else:
                    raise AssertionError(f"Unknown native file seek mode {mode}.")
                assert 0 <= target <= len(imported_save), ("Native file seek outside input", mode, target)
                file_position[0] = target
                seeks.append({"offset": target, "mode": mode, "rawOffset": raw_offset, "handle": handle})
                namespace["ret"](0, 0)
            elif address == code2 + 0x00BC:
                namespace["ret"](0, 0)
            elif address == code1 + 0x351A:
                presentation_shims.append("1008:351a inventory metafile resource setup")
                namespace["ret"](0, 0)
            elif address == code1 + 0x0D4C:
                sp = cpu.reg_read(namespace["UC_X86_REG_SP"])
                layout = struct.unpack("<H", cpu.mem_read(data_base + sp + 4, 2))[0]
                presentation_shims.append({"entry": "1008:0d4c", "windowLayout": layout, "windowHandle": 0x7779})
                namespace["ret"](2, 0x7779)

        cpu.hook_add(namespace["UC_HOOK_CODE"], shim)
        cpu.emu_start(code19 + 0x0E0C, 0, count=25_000_000)
        assert stopped and result and len(result[0][1]) == 41 and imported_story and "startupState" in imported_story[0], "Native Part One import did not finish its startup tail."
        import_user_calls = namespace["user_calls"].copy()
        import_status_calls = namespace["status_calls"].copy()
        namespace["user_calls"].clear()
        namespace["story_page_mode"] = False
        stack = 0xE000
        movement_selector = namespace["movement_selector"]
        action = 1
        cpu.mem_write(data_base + stack, struct.pack("<HHH", namespace["WORLD_STOP"], movement_selector, action))
        for register, value in (
            (namespace["UC_X86_REG_CS"], segments[5]["address"] >> 4),
            (namespace["UC_X86_REG_DS"], data_selector),
            (namespace["UC_X86_REG_SS"], data_selector),
            (namespace["UC_X86_REG_BP"], 0xE800),
            (namespace["UC_X86_REG_SP"], stack),
        ):
            cpu.reg_write(register, value)
        cpu.emu_start(segments[5]["address"], 0, count=3_000_000)
        assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == movement_selector
        assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == namespace["WORLD_STOP"]
        assert cpu.reg_read(namespace["UC_X86_REG_SP"]) == stack + 6
        first_step_data = bytes(cpu.mem_read(data_base, 0x10000))
        imported_story[0]["firstStep"] = {
            "action": action,
            "state": {
                name: first_step_data[offset:offset + length].hex()
                for name, (offset, length) in namespace["MOVEMENT_RANGES"].items()
            },
            "userCalls": namespace["user_calls"].copy(),
            "mapSha256": hashlib.sha256(first_step_data[0x0CF2:0x3CF2]).hexdigest(),
        }
        first_step = imported_story[0]["firstStep"]
        assert first_step["state"]["focusAndHistory"] == "161c171c"
        assert first_step["state"]["clock"] == "19000000" and first_step["state"]["mode"] == "0100"
        assert first_step["mapSha256"] == imported_story[0]["startupMapSha256"]
        assert [call["name"] for call in first_step["userCalls"]] == ["SETRECT", "INVALIDATERECT"]
        assert first_step["userCalls"][0]["arguments"] == [768, 960, 672, 864, 57296, 53248]
        assert first_step["userCalls"][1]["arguments"] == [0, 57296, 53248, 0]

        # Walk the imported character along object-free native tiles to the connector.
        connector_approach_actions = [1] * 6 + [8, 7, 7] + [8] * 5 + [1] * 9
        connector_approach = []
        for approach_action in connector_approach_actions:
            namespace["user_calls"].clear()
            cpu.mem_write(data_base + stack, struct.pack("<HHH", namespace["WORLD_STOP"], movement_selector, approach_action))
            for register, value in (
                (namespace["UC_X86_REG_CS"], segments[5]["address"] >> 4),
                (namespace["UC_X86_REG_DS"], data_selector),
                (namespace["UC_X86_REG_SS"], data_selector),
                (namespace["UC_X86_REG_BP"], 0xE800),
                (namespace["UC_X86_REG_SP"], stack),
            ):
                cpu.reg_write(register, value)
            cpu.emu_start(segments[5]["address"], 0, count=3_000_000)
            assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == movement_selector
            assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == namespace["WORLD_STOP"]
            assert cpu.reg_read(namespace["UC_X86_REG_SP"]) == stack + 6
            approach_data = bytes(cpu.mem_read(data_base, 0x10000))
            connector_approach.append({
                "action": approach_action,
                "state": {
                    name: approach_data[offset:offset + length].hex()
                    for name, (offset, length) in namespace["MOVEMENT_RANGES"].items()
                },
                "focusAndHistory": approach_data[0x4E22:0x4E26].hex(),
                "clock": approach_data[0x3D0A:0x3D0E].hex(),
                "mode": approach_data[0x4FCE:0x4FD0].hex(),
                "userCalls": namespace["user_calls"].copy(),
                "mapSha256": hashlib.sha256(approach_data[0x0CF2:0x3CF2]).hexdigest(),
            })
        assert cpu.mem_read(data_base + 0x4E22, 2) == b"\x01\x14", ("Imported connector approach missed (20,1)", cpu.mem_read(data_base + 0x4E22, 2).hex(), [step["focusAndHistory"] for step in connector_approach])
        connector_before = bytes(cpu.mem_read(data_base, 0x10000))
        namespace["user_calls"].clear()
        cpu.mem_write(data_base + stack, struct.pack("<HHH", namespace["WORLD_STOP"], movement_selector, 1))
        for register, value in (
            (namespace["UC_X86_REG_CS"], segments[5]["address"] >> 4),
            (namespace["UC_X86_REG_DS"], data_selector),
            (namespace["UC_X86_REG_SS"], data_selector),
            (namespace["UC_X86_REG_BP"], 0xE800),
            (namespace["UC_X86_REG_SP"], stack),
        ):
            cpu.reg_write(register, value)
        cpu.emu_start(segments[5]["address"], 0, count=5_000_000)
        assert cpu.reg_read(namespace["UC_X86_REG_CS"]) == movement_selector
        assert cpu.reg_read(namespace["UC_X86_REG_IP"]) == namespace["WORLD_STOP"]
        assert cpu.reg_read(namespace["UC_X86_REG_SP"]) == stack + 6
        connector_after = bytes(cpu.mem_read(data_base, 0x10000))
        cache_handle = struct.unpack_from("<H", connector_after, 0x3D9C)[0]
        cache_block = namespace["global_blocks"][cache_handle]
        connector_allocations = [
            {"handle": handle, "length": length,
             "hex": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
            for handle, (pointer, length) in sorted(heap.items())
        ]
        cache_bytes = bytes(cpu.mem_read(0xE0000 + cache_block["offset"], cache_block["length"]))
        connector_heap = heap.copy()
        connector_next_handle, connector_next_pointer = namespace["next_handle"], namespace["next_pointer"]
        connector_global_blocks = {handle: block.copy() for handle, block in namespace["global_blocks"].items()}
        connector_global_contents = {
            handle: bytes(cpu.mem_read(0xE0000 + block["offset"], block["length"]))
            for handle, block in connector_global_blocks.items()
        }
        connector_next_global_handle = namespace["next_global_handle"][0]
        connector_next_global_offset = namespace["next_global_offset"][0]
        connector = {
            "approachActions": connector_approach_actions,
            "approach": connector_approach,
            "preTransitionData": connector_before.hex(),
            "preTransitionDataSha256": hashlib.sha256(connector_before).hexdigest(),
            "dataSegment": connector_after.hex(),
            "dataSegmentSha256": hashlib.sha256(connector_after).hexdigest(),
            "cacheHandle": cache_handle,
            "cacheBytes": cache_bytes.hex(),
            "cacheSha256": hashlib.sha256(cache_bytes).hexdigest(),
            "allocations": connector_allocations,
            "userCalls": namespace["user_calls"].copy(),
        }
        connector_digest = hashlib.sha256()
        connector_digest.update(connector_before)
        connector_digest.update(connector_after)
        connector_digest.update(cache_bytes)
        for allocation in connector_allocations:
            raw = bytes.fromhex(allocation["hex"])
            connector_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
        connector_digest.update(json.dumps(connector["userCalls"], separators=(",", ":")).encode())
        connector["resultSha256"] = connector_digest.hexdigest()
        connector["transitionInstructionSlices"] = namespace["transition_instruction_slices"]

        level_one_steps = []
        level_one_digest = hashlib.sha256()
        level_one_digest.update(bytes.fromhex(connector["resultSha256"]))
        movement_ranges = namespace["MOVEMENT_RANGES"]
        for _ in range(10):
            namespace["user_calls"].clear()
            namespace["invoke_transition_action"](1)
            movement_data = bytes(cpu.mem_read(data_base, 0x10000))
            native_return = cpu.reg_read(namespace["UC_X86_REG_AX"])
            step = {
                "action": 1,
                "nativeReturn": native_return,
                "state": {name: movement_data[offset:offset + length].hex()
                          for name, (offset, length) in movement_ranges.items()},
                "mapSha256": hashlib.sha256(movement_data[0x0CF2:0x3CF2]).hexdigest(),
                "userCalls": namespace["user_calls"].copy(),
            }
            level_one_steps.append(step)
            level_one_digest.update(struct.pack("<HB", step["action"], native_return))
            for name in movement_ranges:
                level_one_digest.update(bytes.fromhex(step["state"][name]))
            level_one_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
            level_one_digest.update(bytes.fromhex(step["mapSha256"]))
        assert [step["nativeReturn"] for step in level_one_steps] == [1] * 9 + [0]
        assert len(heap) == 10
        connector["levelOneSteps"] = level_one_steps
        connector["levelOneMovementResultSha256"] = level_one_digest.hexdigest()

        cpu.mem_write(data_base, connector_after)
        heap.clear()
        heap.update(connector_heap)
        namespace["next_handle"], namespace["next_pointer"] = connector_next_handle, connector_next_pointer
        namespace["global_blocks"].clear()
        namespace["global_blocks"].update(connector_global_blocks)
        for handle, content in connector_global_contents.items():
            block = namespace["global_blocks"][handle]
            cpu.mem_write(0xE0000 + block["offset"], content)
        namespace["next_global_handle"][0] = connector_next_global_handle
        namespace["next_global_offset"][0] = connector_next_global_offset
        namespace["user_calls"].clear()

        level_two_route = namespace["level_two_route"]
        level_two_approach = []
        calendar_effect_ranges = namespace["calendar_effect_ranges"]
        level_two_digest = hashlib.sha256()
        for route_action in level_two_route:
            namespace["user_calls"].clear()
            namespace["invoke_transition_action"](route_action)
            assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
            route_data = bytes(cpu.mem_read(data_base, 0x10000))
            step = {
                "action": route_action,
                "state": {name: route_data[offset:offset + length].hex()
                          for name, (offset, length) in movement_ranges.items()},
                "calendarEffects": {name: route_data[offset:offset + length].hex()
                                    for name, (offset, length) in calendar_effect_ranges.items()},
                "userCalls": namespace["user_calls"].copy(),
                "mapSha256": hashlib.sha256(route_data[0x0CF2:0x3CF2]).hexdigest(),
            }
            level_two_approach.append(step)
            level_two_digest.update(struct.pack("<H", route_action))
            for name in movement_ranges:
                level_two_digest.update(bytes.fromhex(step["state"][name]))
            for name in calendar_effect_ranges:
                level_two_digest.update(bytes.fromhex(step["calendarEffects"][name]))
            level_two_digest.update(json.dumps(step["userCalls"], separators=(",", ":")).encode())
            level_two_digest.update(bytes.fromhex(step["mapSha256"]))
        assert cpu.mem_read(data_base + 0x4E22, 2) == b"\x01\x0c"
        assert cpu.mem_read(data_base + 0x0096, 2) == b"\x01\x00"
        assert cpu.mem_read(data_base + 0x0CF2 + 12 * 3 + 2, 1)[0] == 1
        level_two_before = bytes(cpu.mem_read(data_base, 0x10000))
        namespace["user_calls"].clear()
        namespace["invoke_transition_action"](1)
        assert cpu.reg_read(namespace["UC_X86_REG_AX"]) == 1
        level_two_after = bytes(cpu.mem_read(data_base, 0x10000))
        level_two_map = level_two_after[0x0CF2:0x3CF2]
        level_two_state = {name: level_two_after[offset:offset + length].hex()
                           for name, (offset, length) in namespace["transition_ranges"].items()}
        level_one_cache_handle = struct.unpack_from("<H", level_two_after, 0x3DC0)[0]
        level_one_cache_block = namespace["global_blocks"][level_one_cache_handle]
        level_one_cache_bytes = bytes(cpu.mem_read(0xE0000 + level_one_cache_block["offset"],
                                                   level_one_cache_block["length"]))
        level_two_allocations = [
            {"handle": handle, "length": length,
             "hex": bytes(cpu.mem_read(data_base + pointer, length)).hex()}
            for handle, (pointer, length) in sorted(heap.items())
        ]
        assert level_two_state["level"] == "0200" and level_two_state["levelDimensions"] == "19001900"
        assert len(level_two_map) == 0x3000
        level_two_digest.update(level_two_before)
        level_two_digest.update(level_two_after)
        level_two_digest.update(level_one_cache_bytes)
        level_two_digest.update(json.dumps(namespace["user_calls"], separators=(",", ":")).encode())
        for allocation in level_two_allocations:
            raw = bytes.fromhex(allocation["hex"])
            level_two_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
        imported_level_two = {
            "routeActions": level_two_route,
            "approach": level_two_approach,
            "preTransitionData": level_two_before.hex(),
            "dataSegment": level_two_after.hex(),
            "dataSegmentSha256": hashlib.sha256(level_two_after).hexdigest(),
            "state": level_two_state,
            "map": level_two_map.hex(),
            "mapSha256": hashlib.sha256(level_two_map).hexdigest(),
            "cacheHandle": level_one_cache_handle,
            "cacheBytes": level_one_cache_bytes.hex(),
            "cacheSha256": hashlib.sha256(level_one_cache_bytes).hexdigest(),
            "allocations": level_two_allocations,
            "userCalls": namespace["user_calls"].copy(),
            "instructionSlices": namespace["level_two_instruction_slices"],
            "resultSha256": level_two_digest.hexdigest(),
        }

        movement_ranges = dict(namespace["MOVEMENT_RANGES"])
        movement_ranges.update({"movementPending": (0x023E, 2), "gameRandomState": (0x4FCA, 4)})
        calendar_ranges = {
            "healthAndMana": (0x4E02, 8), "hourListA": (0x040C, 2), "hourListB": (0x040E, 2),
            "dayListA": (0x4DEC, 2), "dayListB": (0x4F1E, 2), "dayListC": (0x425A, 2),
            "dayListD": (0x4EE6, 2), "levelTwoSpawnLimit": (0x3D98 + 2 * 0x24, 2),
        }
        movement_actions = [1] * 9 + [7] * 7 + [3] * 13 + [7] * 6 + [1] * 10 + [1]
        positions = (
            [(12, 23 - index) for index in range(9)] +
            [(12 - index, 15) for index in range(1, 8)] +
            [(5 + index, 15) for index in range(1, 14)] +
            [(18 - index, 15) for index in range(1, 7)] +
            [(12, 14 - index) for index in range(10)]
        )
        assert len(movement_actions) == len(positions) + 1 == 46
        movement_steps = []
        movement_digest = hashlib.sha256()
        movement_digest.update(bytes.fromhex(imported_level_two["resultSha256"]))
        previous = None
        for step_index, action in enumerate(movement_actions):
            namespace["user_calls"].clear()
            namespace["status_calls"].clear()
            namespace["invoke_transition_action"](action)
            native_return = namespace["cpu"].reg_read(namespace["UC_X86_REG_AX"])
            data = bytes(namespace["cpu"].mem_read(namespace["DATA_BASE"], 0x10000))
            expected_position = positions[step_index] if step_index < len(positions) else (12, 5)
            assert (data[0x4E23], data[0x4E22]) == expected_position
            assert native_return == (1 if step_index < len(positions) else 0)
            state = {name: data[offset:offset + length].hex()
                     for name, (offset, length) in movement_ranges.items()}
            calendar = {name: data[offset:offset + length].hex()
                        for name, (offset, length) in calendar_ranges.items()}
            game_map = data[0x0CF2:0x3CF2]
            allocations = [
                {"handle": handle, "length": length,
                 "hex": bytes(namespace["cpu"].mem_read(namespace["DATA_BASE"] + pointer, length)).hex()}
                for handle, (pointer, length) in sorted(namespace["heap"].items())
            ]
            step = {
                "action": action, "nativeReturn": native_return, "state": state,
                "calendarEffects": calendar, "map": game_map.hex(),
                "mapSha256": hashlib.sha256(game_map).hexdigest(),
                "allocations": allocations, "userCalls": namespace["user_calls"].copy(),
                "statusCalls": namespace["status_calls"].copy(),
            }
            if step_index == len(positions):
                assert previous is not None and state == previous["state"] and calendar == previous["calendarEffects"]
                assert game_map.hex() == previous["map"] and allocations == previous["allocations"]
                assert not step["userCalls"] and not step["statusCalls"]
            movement_steps.append(step)
            movement_digest.update(struct.pack("<HB", action, native_return))
            for name in movement_ranges:
                movement_digest.update(bytes.fromhex(state[name]))
            for name in calendar_ranges:
                movement_digest.update(bytes.fromhex(calendar[name]))
            movement_digest.update(bytes.fromhex(step["mapSha256"]))
            for allocation in allocations:
                raw = bytes.fromhex(allocation["hex"])
                movement_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
            previous = step
        imported_level_two["movementAfterEntry"] = {
            "actions": movement_actions, "steps": movement_steps,
            "resultSha256": movement_digest.hexdigest(),
            "stateRanges": {name: list(value) for name, value in movement_ranges.items()},
            "calendarRanges": {name: list(value) for name, value in calendar_ranges.items()},
            "limitations": ["The captured imported mode1 character walks the level-two north corridor and y15 hallway; the wall stop at (12,4) is a no-op.",
                            "The captured south-west Ogre route follows in encounterAfterCorridor; other creature turns, viewport presentation and later level transitions remain guarded or unverified."],
        }

        encounter_ranges = dict(movement_ranges)
        encounter_ranges["ogreAttackModifier"] = (0x4E2E, 2)
        encounter_ranges["deathReason"] = (0x4E94, 80)
        encounter_actions = [5] * 10 + [7] * 9 + [1] * 6 + [3] + [5] * 5 + [3] * 20 + [1] * 7 + [7]
        encounter_positions = ([(12, 5 + index) for index in range(1, 11)] +
                               [(12 - index, 15) for index in range(1, 10)] +
                               [(3, 14), (3, 13), (3, 12), (3, 11), (3, 10), (3, 10),
                                (4, 10), (4, 11), (4, 12), (4, 13)] +
                               [(4, 14), (4, 15), (5, 15)] + [(x, 15) for x in range(6, 24)] +
                               [(23, 15)] + [(23, y) for y in range(14, 8, -1)] + [(23, 9), (22, 9)])
        encounter_returns = [1] * 18 + [0, 0, 0, 1, 1, 1, 0, 1, 1, 0, 0] + [0, 0, 0] + [1] * 18 + [0] + [1] * 4 + [0, 0, 0, 0]
        encounter_moves = [True] * 24 + [False, True, True, True, True] + [True] * 21 + [False] + [True] * 6 + [False, True]
        assert len(encounter_actions) == len(encounter_positions) == len(encounter_returns) == len(encounter_moves) == 59
        encounter_rng_calls = [[] for _ in encounter_actions]
        current_encounter_step = [-1]
        rng_entry = segments[8]["address"] + 0x31a
        rng_return = segments[8]["address"] + 0x35e

        def trace_encounter_rng(_cpu, address, _size, _user):
            index = current_encounter_step[0]
            if index < 0: return
            if address == rng_entry:
                sp = _cpu.reg_read(namespace["UC_X86_REG_SP"])
                ss = _cpu.reg_read(namespace["UC_X86_REG_SS"])
                stack = ((ss << 4) + sp + 4) & 0xfffff
                bound = struct.unpack("<H", _cpu.mem_read(stack, 2))[0]
                encounter_rng_calls[index].append({
                    "input": bytes(_cpu.mem_read(data_base + 0x4FCA, 4)).hex(),
                    "bound": bound, "output": None, "value": None,
                })
            elif address == rng_return:
                call = encounter_rng_calls[index][-1]
                call["output"] = bytes(_cpu.mem_read(data_base + 0x4FCA, 4)).hex()
                call["value"] = _cpu.reg_read(namespace["UC_X86_REG_AX"]) & 0xffff

        namespace["cpu"].hook_add(namespace["UC_HOOK_CODE"], trace_encounter_rng)
        encounter_steps = []
        encounter_digest = hashlib.sha256()
        encounter_digest.update(bytes.fromhex(imported_level_two["movementAfterEntry"]["resultSha256"]))
        for step_index, action in enumerate(encounter_actions):
            current_encounter_step[0] = step_index
            namespace["user_calls"].clear()
            namespace["status_calls"].clear()
            before = bytes(namespace["cpu"].mem_read(namespace["DATA_BASE"], 0x10000))
            namespace["invoke_transition_action"](action)
            native_return = namespace["cpu"].reg_read(namespace["UC_X86_REG_AX"])
            data = bytes(namespace["cpu"].mem_read(namespace["DATA_BASE"], 0x10000))
            expected_position = encounter_positions[step_index]
            player_moved = (data[0x4E23], data[0x4E22]) != (before[0x4E23], before[0x4E22])
            assert (data[0x4E23], data[0x4E22]) == expected_position
            assert native_return == encounter_returns[step_index] and player_moved == encounter_moves[step_index], \
                (step_index, action, native_return, encounter_returns[step_index], player_moved, encounter_moves[step_index])
            state = {name: data[offset:offset + length].hex()
                     for name, (offset, length) in encounter_ranges.items()}
            calendar = {name: data[offset:offset + length].hex()
                        for name, (offset, length) in calendar_ranges.items()}
            game_map = data[0x0CF2:0x3CF2]
            allocations = [
                {"handle": handle, "length": length,
                 "hex": bytes(namespace["cpu"].mem_read(namespace["DATA_BASE"] + pointer, length)).hex()}
                for handle, (pointer, length) in sorted(namespace["heap"].items())
            ]
            step = {
                "action": action, "nativeReturn": native_return, "playerMoved": player_moved,
                "state": state, "calendarEffects": calendar, "map": game_map.hex(),
                "mapSha256": hashlib.sha256(game_map).hexdigest(), "allocations": allocations,
                "rngCalls": encounter_rng_calls[step_index],
                "userCalls": namespace["user_calls"].copy(), "statusCalls": namespace["status_calls"].copy(),
            }
            encounter_steps.append(step)
            encounter_digest.update(struct.pack("<HBB", action, native_return, int(player_moved)))
            for name in encounter_ranges:
                encounter_digest.update(bytes.fromhex(state[name]))
            for name in calendar_ranges:
                encounter_digest.update(bytes.fromhex(calendar[name]))
            encounter_digest.update(json.dumps(encounter_rng_calls[step_index], separators=(",", ":")).encode())
            encounter_digest.update(bytes.fromhex(step["mapSha256"]))
            for allocation in allocations:
                raw = bytes.fromhex(allocation["hex"])
                encounter_digest.update(struct.pack("<HH", allocation["handle"], allocation["length"]) + raw)
        imported_level_two["encounterAfterCorridor"] = {
            "actions": encounter_actions, "steps": encounter_steps,
            "resultSha256": encounter_digest.hexdigest(),
            "stateRanges": {name: list(value) for name, value in encounter_ranges.items()},
            "calendarRanges": {name: list(value) for name, value in calendar_ranges.items()},
            "limitations": ["The capture follows the imported mode1 corridor through the Huge Ogre chase and miss, exits into the south hallway, crosses to the east room, wakes the Carrion Creeper, stops at the north wall, then moves west once and dies to its attack.",
                            "Movement after the captured Carrion Creeper death and other level-two routes remain guarded."],
        }
        current_encounter_step[0] = -1

        data, allocations = result[0]

        code = segments[19]["original"]
        instruction = code[0x0BA6:0x1819]
        encoded = bytearray(data)
        comparable = bytearray(data)
        for change in loader_changes:
            comparable[change["offset"]] = change["original"]
        for ignored in (
            (0x4186, 0x1A), (0x4E2A, 2), (0x4EF4, 0x2C), (0xF000, 0x1000),
        ):
            comparable[ignored[0]:ignored[0] + ignored[1]] = bytes(ignored[1])
        for allocation in allocations:
            raw = bytes.fromhex(allocation["hex"])
            encoded.extend(struct.pack("<HH", allocation["handle"], allocation["length"]))
            encoded.extend(raw)
            comparable[allocation["handle"]:allocation["handle"] + 2] = bytes(2)
            comparable[allocation["pointer"]:allocation["pointer"] + allocation["length"]] = bytes(allocation["length"])
        comparable_encoded = bytearray(comparable)
        for allocation in allocations:
            raw = bytes.fromhex(allocation["hex"])
            comparable_encoded.extend(struct.pack("<HH", allocation["handle"], allocation["length"]))
            comparable_encoded.extend(raw)
        return {
            "sourceSha256": SOURCE_HASH,
            "sourceSaveSha256": hashlib.sha256(save).hexdigest(),
            "nativePage15InputSha256" if NATIVE_PAGE15_PROBE else "syntheticInputSha256": hashlib.sha256(imported_save).hexdigest(),
            "syntheticChange": None if NATIVE_PAGE15_PROBE else {
                "offset": 178, "mask": 2,
                "reason": "native Part One page15 completion callback sets C1 DS:4d1a bit1 before Save As; C2 imports this byte to DS:4e20",
            },
            "nativeEntry": "1098:0e0c after the file chooser, open call and first 128-byte header read",
            "stop": "1098:1819 after 1098:16ec -> 1000:1e7a(1) -> 1070:1bbe(page 1) and imported startup setup",
            "importedStory": imported_story[0],
            "mode1Connector": connector,
            "mode1LevelTwoConnector": imported_level_two,
            "storyInstructionSlices": [
                {"segmentIndex": 0, "startOffset": 0x1E7A, "endOffsetExclusive": 0x2309,
                 "sha256": hashlib.sha256(segments[0]["original"][0x1E7A:0x2309]).hexdigest()},
                {"segmentIndex": 14, "startOffset": 0x1BBE, "endOffsetExclusive": 0x1D1A,
                 "sha256": hashlib.sha256(segments[14]["original"][0x1BBE:0x1D1A]).hexdigest()},
                {"segmentIndex": 14, "startOffset": 0x20EA, "endOffsetExclusive": 0x21DF,
                 "sha256": hashlib.sha256(segments[14]["original"][0x20EA:0x21DF]).hexdigest()},
                {"segmentIndex": 14, "startOffset": 0x1D1A, "endOffsetExclusive": 0x2049,
                 "sha256": hashlib.sha256(segments[14]["original"][0x1D1A:0x2049]).hexdigest()},
            ],
            "reads": reads,
            "seeks": seeks,
            "presentationShims": presentation_shims,
            "userCalls": import_user_calls,
            "statusCalls": import_status_calls,
            "dataHex": data.hex(),
            "dataSha256": hashlib.sha256(data).hexdigest(),
            "allocations": allocations,
            "dataSegmentLoaderChanges": loader_changes,
            "comparableStateSha256": hashlib.sha256(comparable_encoded).hexdigest(),
            "nativeOnlyRanges": [
                {"offset": 0x4186, "length": 0x1A, "reason": "tile bitmap IDs written by 1088:21aa; LOADBITMAP is a presentation shim"},
                {"offset": 0x4E2A, "length": 2, "reason": "LOADICON result handle is shimmed"},
                {"offset": 0x4EF4, "length": 0x2C, "reason": "LOADBITMAP result handles are shimmed"},
                {"offset": 0xF000, "length": 0x1000, "reason": "SS aliases DS in the emulator, so importer stack scratch appears in the data-segment capture"},
            ],
            "resultSha256": hashlib.sha256(encoded).hexdigest(),
            "instructionSlice": {
                "segmentIndex": 19, "startOffset": 0x0BA6, "endOffsetExclusive": 0x1819,
                "sha256": hashlib.sha256(instruction).hexdigest(),
            },
            "emulator": "Unicorn UC_MODE_16; original CASTLE2 import, inventory conversion, startup fields, level table, level-zero world construction, imported mode1 movement to both connectors, cache transitions, fixed level1 and level2 construction, ten northbound level1 actions and the level1-to-level2 route execute. Successful Global* memory and USER presentation calls use deterministic shims; file calls, logical local-heap APIs and menu/control rebuilds are bounded.",
            "limitations": [
                ("The C1 save is the output of a separate native page15 callback and writer replay that starts from the recovered opening world in phase1 with GETWINDOWWORD returning15; it is not a naturally walked victory."
                 if NATIVE_PAGE15_PROBE else "The supplied C1 save is an opening save. The Part One completion bit alone is set from the recovered native callback to enter the route; this is a synthetic completion fixture, not a captured winning character."),
                "The first file header read, file chooser, low-level file operations, UI metafile resource setup and inventory-window CreateWindow boundary are shimmed. The GlobalAlloc handle recorded for the mode1 cache is a deterministic oracle token, not an observed game handle value.",
                "The imported mode1 route covers the captured level0-to-level1 connector, the level1 north corridor, one route to the level1-to-level2 connector and entry into level2. Other level1 paths, object events, ordinary level2 movement after entry and later transitions remain unrecovered. The Win16 text-window message pump is not replayed.",
            ],
        }


save = SAVE_PATH.read_bytes()
assert len(save) == 4213 and struct.unpack_from("<H", save)[0] == 0x7776
result = execute_import(save)
encoded = bytearray.fromhex(result["dataHex"])
for allocation in result["allocations"]:
    raw = bytes.fromhex(allocation["hex"])
    encoded.extend(struct.pack("<HH", allocation["handle"], allocation["length"]))
    encoded.extend(raw)
if NATIVE_PAGE15_PROBE:
    assert save[178] & 2 and result["nativePage15InputSha256"] == hashlib.sha256(save).hexdigest()
else:
    assert result["sourceSaveSha256"] == "b7d8fc09ffac411c41bdefe92df37fafcb6f8b279bf63d1b64a20417d6b8c419"
    assert result["dataSha256"] == "928cd6ff234b5463e8f6a712e808feaa90540efe03a979d100b4e48dcb3cb8bc"
assert result["resultSha256"] == hashlib.sha256(encoded).hexdigest()
OUTPUT.parent.mkdir(parents=True, exist_ok=True)
with gzip.open(OUTPUT, "wt", encoding="utf-8") as output:
    json.dump(result, output, indent=2)
    output.write("\n")
print(json.dumps({"readCount": len(result["reads"]), "allocationCount": len(result["allocations"]),
                  "dataSha256": result["dataSha256"], "resultSha256": result["resultSha256"],
                  "output": str(OUTPUT)}, indent=2))
