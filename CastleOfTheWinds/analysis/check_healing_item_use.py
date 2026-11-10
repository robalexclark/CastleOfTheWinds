"""Run native1068:1522 against recovered consumable, parchment and amulet item-use paths."""
import contextlib, copy, gzip, io, json, runpy, struct
from pathlib import Path
from unicorn.x86_const import *

root = Path(__file__).resolve().parents[2]
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
globals().update({key: value for key, value in env.items() if not key.startswith('__')})
native = hook.__globals__
def word(offset): return struct.unpack('<H', cpu.mem_read(0xd0000 + offset, 2))[0]
def dword(offset): return struct.unpack('<I', cpu.mem_read(0xd0000 + offset, 4))[0]
def record(handle):
    pointer, size = native['heap'][handle]
    return bytes(cpu.mem_read(0xd0000 + pointer, size))
def word_at(raw, offset): return struct.unpack_from('<H', raw, offset)[0]
def timed_record(effects): return struct.pack('<HH', len(effects), max(1, len(effects))) + b''.join(struct.pack('<5H', *effect) for effect in effects)
def install_timed_list(offset, handle, pointer, effects):
    if not effects: return 0, None
    raw = timed_record(effects); native['heap'][handle] = (pointer, len(raw))
    cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer)); cpu.mem_write(0xd0000 + pointer, raw)
    cpu.mem_write(0xd0000 + offset, struct.pack('<H', handle))
    return handle, raw.hex()

memory = bytes(cpu.mem_read(0, 0x200000)); heap = copy.deepcopy(native['heap']); next_handle = native['next_handle']
refresh = native['refresh'][:]
registers = [UC_X86_REG_AX, UC_X86_REG_BX, UC_X86_REG_CX, UC_X86_REG_DX, UC_X86_REG_SI, UC_X86_REG_DI,
             UC_X86_REG_BP, UC_X86_REG_SP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_ES, UC_X86_REG_SS, UC_X86_REG_EFLAGS]
register_values = [cpu.reg_read(register) for register in registers]
old_hook = native['hook']; hook_addresses = native['stubs']
message_display = segments[9]['address'] + 0x00ca
menu_refresh = segments[5]['address'] + 0x04c4
spell_menu_refresh = segments[21]['address'] + 0x1e5c
story_segments = [segment for segment in segments if segment['original'][0x1aee:0x1af3] == b'\x1e\x58\x90\x45\x55']
assert len(story_segments) == 1
story_page = story_segments[0]['address'] + 0x1aee
freed = []; message_calls = []
story_calls = []
animation_calls = []
update_calls = []
animation_address = segments[21]['address'] + 0x2096
def native_hook(cpu, address, size, user):
    if address == animation_address:
        sp = cpu.reg_read(UC_X86_REG_SP)
        animation_calls.append(struct.unpack('<3H', cpu.mem_read(0xd0000 + sp + 4, 6)))
        old_hook(cpu, address, size, user); return
    if address == story_page:
        sp = cpu.reg_read(UC_X86_REG_SP); mode, page, parent = struct.unpack('<3H', cpu.mem_read(0xd0000 + sp + 4, 6))
        assert 0 < page < 16
        story_calls.append(dict(mode=mode, page=page, parent=parent))
        cpu.mem_write(0xd0000 + 0x4d2e + page, b'\x01')
        ret(6); return
    if address == message_display:
        sp = cpu.reg_read(UC_X86_REG_SP); mode, pointer = struct.unpack('<HH', cpu.mem_read(0xd0000 + sp + 4, 4))
        text = bytes(cpu.mem_read(0xd0000 + pointer, 256)).split(b'\0', 1)[0].decode('cp1252')
        message_calls.append(dict(mode=mode, text=text))
        ret(4); return
    if address == menu_refresh:
        ret(0); return
    if address == spell_menu_refresh:
        ret(0); return
    if address in hook_addresses and hook_addresses[address] == (3, 157):  # GETMENU: presentation-only page-15 menu refresh
        ret(2, 0x2cf0); return
    if address in hook_addresses and hook_addresses[address] == (3, 155):  # ENABLEMENUITEM: presentation-only page-15 menu refresh
        ret(6, 1); return
    if address in hook_addresses and hook_addresses[address] == (3, 34):  # ENABLEWINDOW: presentation-only page-15 refresh
        ret(4, 1); return
    if address in hook_addresses and hook_addresses[address] == (3, 160):  # DRAWMENUBAR: presentation-only page-15 refresh
        ret(2, 1); return
    if address in hook_addresses and hook_addresses[address] == (3, 158):  # SETMENU: presentation-only page-15 menu swap
        ret(4, 1); return
    if address in hook_addresses and hook_addresses[address] == (3, 22):  # SETFOCUS: presentation-only page-15 focus update
        ret(2, 0); return
    if address in hook_addresses and hook_addresses[address] == (3, 124):  # UPDATEWINDOW: presentation-only scroll effect refresh
        sp = cpu.reg_read(UC_X86_REG_SP)
        update_calls.append(struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0])
        ret(2, 1); return
    if address in hook_addresses and hook_addresses[address] == (1, 7):
        sp = cpu.reg_read(UC_X86_REG_SP); handle = struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0]
        native['heap'].pop(handle, None); freed.append(handle); ret(2, 0); return
    old_hook(cpu, address, size, user)
cpu.hook_del(hook_handle); hook_handle = cpu.hook_add(UC_HOOK_CODE, native_hook)

traces = []
cases = [(1, 0, 45, 45, None, None), (1, 2, 1, 100, None, None), (1, 10, 1, 100, None, None), (1, 16, 1, 100, None, None), (1, 27, 1, 100, None, None),
         (1, 2, 1, 20, None, None), (1, 10, 1, 20, None, None), (1, 16, 1, 20, None, None), (1, 27, 1, 20, None, None), (1, 2, 100, 100, None, None),
         (1, 7, 1, 100, None, None),
         (1, 1, 45, 45, None, None),
         (1, 3, 45, 45, None, None),
         (1, 4, 45, 45, None, None),
         (2, 5, 1, 100, None, None), (2, 31, 1, 100, None, None), (2, 5, 1, 20, None, None), (2, 31, 1, 20, None, None), (2, 31, 100, 100, None, None),
         (1, 12, 45, 45, 5, 100), (1, 12, 45, 45, 0, 30), (1, 17, 45, 45, 90, 100),
         (1, 17, 45, 45, -1, 100), (1, 28, 45, 45, 0, 10), (1, 28, 45, 45, -1, -5)]
cases.append((1, 0, 45, 45, None, None, dict(knowledgeByte=2)))
cases.append((1, 4, 45, 45, None, None, dict(knowledgeByte=0)))
cases.append((1, 11, 45, 45, None, None, dict(knowledgeByte=0)))
cases.append((2, 15, 45, 45, None, None, dict(knowledgeByte=0)))
for subtype in (3, 9, 14, 15, 29):
    variant = dict(knowledgeByte=0)
    if subtype == 14: variant['heroismInitial'] = 0
    if subtype == 15: variant['speedInitial'] = 100
    if subtype == 29: variant['modifiers'] = [0, 0, 0, 0]
    cases.append((1, subtype, 45, 45, None, None, variant))
cases.append((1, 3, 45, 45, None, None, dict(itemValue=0x12345678)))
cases.append((1, 15, 45, 45, None, None, dict(speedInitial=100, itemValue=0x12345678)))
cases.append((1, 1, 45, 45, None, None, dict(itemValue=0x12345678)))
cases.extend([
    ((1, 11, 45, 45, None, None), [], []),
    ((1, 11, 45, 45, None, None), [(1, 32, 6, 7, 8), (2, 32, 9, 10, 11), (3, 32, 12, 13, 14)], [(1, 32, 15, 16, 17), (2, 32, 18, 19, 20)]),
    ((1, 11, 45, 45, None, None), [(1, 32, 21, 22, 23)], []),
    ((1, 11, 45, 45, None, None), [], [(2, 32, 27, 28, 29), (3, 32, 30, 31, 32)]),
    ((1, 11, 45, 45, None, None), [(1, 32, 30, 31, 32), (2, 32, 33, 34, 35)], [(3, 32, 36, 37, 38)])])
cases.append(((20, 1, 45, 45, None, None), [], []))
cases.extend([(1, 5, 45, 45, None, None), (2, 7, 45, 45, None, None)])
cases.append((2, 8, 45, 45, None, None))
cases.append((2, 8, 45, 45, None, None, dict(itemValue=0x12345678)))
cases.append((2, 1, 45, 45, None, None))
cases.append((2, 1, 45, 45, None, None, dict(spellFactorySeed=0x50f9)))
cases.append((2, 11, 45, 45, None, None))
cases.append((2, 11, 45, 45, None, None, dict(itemValue=0x12345678)))
cases.append((2, 6, 45, 45, None, None))
cases.append((2, 6, 45, 45, None, None, dict(itemValue=0x12345678)))
cases.append((2, 6, 45, 45, None, None, dict(knowledgeByte=0)))
for subtype in (4, 7, 8, 10, 11, 26):
    variant = dict(knowledgeByte=0)
    if subtype == 26: variant['resistance'] = -1
    cases.append((2, subtype, 45, 45, None, None, variant))
cases.append((2, 1, 45, 45, None, None, dict(knowledgeByte=0, spellFactorySeed=0x50f9)))
cases.append((1, 42, 45, 45, None, None, dict(knowledgeByte=0, gainLevel=True, seed=0x6a09e667)))
cases.append((2, 15, 45, 45, None, None))
cases.append(((2, 15, 45, 45, None, None), [(1, 32, 6, 7, 8), (2, 32, 9, 10, 11)], [(1, 32, 12, 13, 14)]))
cases.append((5, 10, 45, 45, None, None, dict(amulet=True)))
cases.append((5, 10, 45, 45, None, None,
              dict(amulet=True, itemValue=0x12345678, branchId='e1-hrungnir-amulet-noncanonical-value')))
trap_cases = [
    dict(width=48, height=48, playerX=24, playerY=24, seed=1244, traps=[(34,24,34,0x10),(35,24,61,0),(36,24,161,0xff)]),
    dict(width=48, height=48, playerX=24, playerY=24, seed=1867, traps=[(35,24,34,0x10)]),
    dict(width=48, height=48, playerX=19, playerY=24, seed=18656, traps=[(44,24,61,0x10)]),
    dict(width=48, height=48, playerX=19, playerY=24, seed=19278, traps=[(44,24,161,0x10)]),
    dict(width=64, height=64, playerX=13, playerY=13, seed=49748, traps=[(63,13,34,0x10)]),
    dict(width=64, height=64, playerX=13, playerY=13, seed=61563, traps=[(63,13,61,0x10)]),
    dict(width=64, height=64, playerX=1, playerY=1, seed=0, traps=[(62,1,161,0x10)]),
    dict(width=48, height=48, playerX=24, playerY=24, seed=0x12345678, traps=[])]
cases.extend((1, 8, 45, 45, None, None, trap_case) for trap_case in trap_cases)
cases.extend((2, 9, 45, 45, None, None, trap_case) for trap_case in trap_cases)
cases.append((2, 9, 45, 45, None, None, dict(trap_cases[0], knowledgeByte=0)))
cases.extend((1, subtype, 45, 45, None, None) for subtype in range(30, 34))
cases.extend([(2, 4, 45, 45, None, None, 0), (2, 4, 45, 45, None, None, 5)])
cases.append((2, 4, 45, 45, None, None, dict(itemValue=0x12345678)))
terrain = segments[20]['original']
class_two_terrain = next(tile for tile in range(256) if terrain[0x10d + tile * 4] & 0x7f == 2)
trap_terrain = next(tile for tile in range(256) if terrain[0x10f + tile * 4] == 11)
map_cases = [
    dict(kind=18, width=48, height=48, playerX=8, playerY=8),
    dict(kind=18, width=48, height=48, playerX=39, playerY=8),
    dict(kind=18, width=56, height=56, playerX=8, playerY=39),
    dict(kind=18, width=64, height=64, playerX=39, playerY=39),
    dict(kind=18, width=48, height=48, playerX=24, playerY=24),
    dict(kind=38, width=48, height=48, playerX=8, playerY=8),
    dict(kind=38, width=56, height=56, playerX=28, playerY=28),
    dict(kind=38, width=64, height=64, playerX=39, playerY=39),
]
cases.extend((2, map_case['kind'], 45, 45, None, None, map_case) for map_case in map_cases)
cases.append((2, map_cases[0]['kind'], 45, 45, None, None, dict(map_cases[0], itemValue=0x12345678)))
for map_case in (map_cases[0], map_cases[-1]):
    cases.append((2, map_case['kind'], 45, 45, None, None, dict(map_case, knowledgeByte=0)))
attribute_cases = [
    dict(modifiers=[0, 0, 0, 0]),
    dict(modifiers=[-20, 0, 0, 0]),
    dict(modifiers=[0, -30, 0, 0]),
    dict(modifiers=[0, 0, -20, 0]),
    dict(modifiers=[0, 0, 0, -20]),
    dict(modifiers=[-20, -30, -20, -20]),
]
cases.extend((1, 29, 10, 10, 5, 5, attribute_case) for attribute_case in attribute_cases)
cases.append((1, 29, 10, 10, 5, 5, dict(modifiers=[0, -30, 0, 0], itemValue=0x12345678)))
for subtype in range(34, 42):
    attribute = subtype - 34 if subtype < 38 else subtype - 38
    delta, flags = (-4, 4) if subtype < 38 else (4, 1)
    cases.append((1, subtype, 45, 45, 5, 5, dict(attributeIndex=attribute, attributeDelta=delta, attributeFlags=flags)))
for subtype in range(23, 27):
    attribute = subtype - 23
    for components in range(4):
        modifier4 = [-3 if index == attribute and components & 1 else 0 for index in range(4)]
        modifiers = [-5 if index == attribute and components & 2 else 0 for index in range(4)]
        cases.append((1, subtype, 45, 45, 5, 5,
                      dict(modifiers=modifiers, modifier4=modifier4, restoredAttribute=attribute)))
cases.extend((1, subtype, 45, 45, None, None, dict(resistance=initial))
             for subtype in range(18, 23) for initial in (-1, 0, 1))
cases.extend((2, subtype, 45, 45, None, None, dict(resistance=initial))
             for subtype in range(25, 30) for initial in (-1, 0, 1))
cases.append((1, 13, 45, 45, None, None))
cases.append((1, 9, 45, 45, None, None))
cases.append((1, 9, 45, 45, None, None, dict(itemValue=0x12345678)))
cases.extend((1, 14, 45, 45, None, None, dict(heroismInitial=initial)) for initial in (-1, 0, 1))
cases.append((1, 14, 45, 45, None, None, dict(heroismInitial=0, itemValue=0x12345678)))
cases.append((1, 15, 45, 45, None, None, dict(speedInitial=100)))
cases.append((1, 42, 45, 45, None, None, dict(gainLevel=True, seed=0x6a09e667)))
cases.append((1, 42, 45, 45, None, None, dict(gainLevel=True, seed=0x6a09e667, itemValue=0x12345678)))
for case in cases:
    if len(case) == 3:
        (kind, subtype, health, maximum, mana, maximum_mana), slow_effects, fast_effects = case
    else:
        kind, subtype, health, maximum, mana, maximum_mana = case[:6]; slow_effects = fast_effects = []
    extra = case[6] if len(case) > 6 else None
    trap_case = extra if isinstance(extra, dict) and 'traps' in extra else None
    map_case = extra if isinstance(extra, dict) and 'kind' in extra else None
    attribute_case = extra if isinstance(extra, dict) and ('modifiers' in extra or 'attributeIndex' in extra) else None
    resistance_case = extra if isinstance(extra, dict) and 'resistance' in extra else None
    heroism_case = extra if isinstance(extra, dict) and 'heroismInitial' in extra else None
    speed_case = extra if isinstance(extra, dict) and 'speedInitial' in extra else None
    gain_level_case = extra if isinstance(extra, dict) and extra.get('gainLevel') else None
    item_value_override = extra.get('itemValue') if isinstance(extra, dict) else None
    branch_id = extra.get('branchId') if isinstance(extra, dict) else None
    knowledge_byte = extra.get('knowledgeByte') if isinstance(extra, dict) else None
    amulet_case = isinstance(extra, dict) and extra.get('amulet')
    shield_layers = extra if isinstance(extra, int) else 0
    cpu.mem_write(0, memory); native['heap'].clear(); native['heap'].update(copy.deepcopy(heap)); native['next_handle'] = next_handle
    native['refresh'][:] = refresh; freed.clear(); message_calls.clear(); story_calls.clear(); animation_calls.clear(); update_calls.clear()
    for register, value in zip(registers, register_values): cpu.reg_write(register, value)
    player = word(0x4dea); player_pointer = native['heap'][player][0]; bag = word_at(record(player), 43 + 13 * 5)
    if isinstance(extra, dict) and 'spellFactorySeed' in extra:
        cpu.mem_write(0xd0000 + 0x4eb2, struct.pack('<I', extra['spellFactorySeed']))
    if gain_level_case is not None:
        cpu.mem_write(0xd0000 + 0x4eb2, struct.pack('<I', gain_level_case['seed']))
    factory_random_before = dword(0x4eb2)
    factory_mode = 6 if amulet_case else 32 if kind == 20 else 64
    factory_level = 8 if amulet_case else 6 if kind == 20 else 0
    call(14, 0x07c2, [factory_mode, subtype, kind, factory_level]); item = cpu.reg_read(UC_X86_REG_AX)
    if item_value_override is not None:
        cpu.mem_write(0xd0000 + native['heap'][item][0] + 2, struct.pack('<I', item_value_override))
    if knowledge_byte is not None: cpu.mem_write(0xd0000 + native['heap'][item][0] + 9, bytes((knowledge_byte,)))
    factory_random_after = dword(0x4eb2)
    call(14, 0x0162, [1, 0xffff, bag, item]); assert cpu.reg_read(UC_X86_REG_AX) == 1
    cpu.mem_write(0xd0000 + player_pointer + 0x3f, struct.pack('<H', bag))
    cpu.mem_write(0xd0000 + 0x4cfc, struct.pack('<HH', health, maximum))
    if mana is not None: cpu.mem_write(0xd0000 + 0x4d00, struct.pack('<HH', mana & 0xffff, maximum_mana & 0xffff))
    if gain_level_case is not None:
        cpu.mem_write(0xd0000 + 0x4d04, struct.pack('<H', 1))
        cpu.mem_write(0xd0000 + 0x4d06, bytes(8))
        cpu.mem_write(0xd0000 + 0x4c60, struct.pack('<H', 1))
        cpu.mem_write(0xd0000 + 0xae, struct.pack('<H', 0))
        for index in range(6): cpu.mem_write(0xd0000 + 0x63e + index * 12, b'\x01')
    if (kind, subtype) == (1, 7): cpu.mem_write(0xd0000 + 0x4934, struct.pack('<H', 7))
    if attribute_case is not None and 'modifiers' in attribute_case:
        for attribute, delta in enumerate(attribute_case.get('modifier4', [])):
            if delta: call(17, 0x118e, [0, 4, delta & 0xffff, attribute + 4])
        for attribute, delta in enumerate(attribute_case['modifiers']):
            if delta: call(17, 0x118e, [0, 2, delta & 0xffff, attribute + 4])
        message_calls.clear()
    if resistance_case is not None:
        resistance_index = subtype - (18 if kind == 1 else 25)
        cpu.mem_write(0xd0000 + 0x4918 + resistance_index * 2, struct.pack('<h', resistance_case['resistance']))
    if heroism_case is not None:
        cpu.mem_write(0xd0000 + 0x4938, struct.pack('<h', heroism_case['heroismInitial']))
    if speed_case is not None:
        cpu.mem_write(0xd0000 + 0x4d14, struct.pack('<H', speed_case['speedInitial']))
    if (kind, subtype) == (2, 4):
        # Suppress the presentation-only 10a8:228a window drawing; its RNG and points have a separate oracle.
        cpu.mem_write(0xd0000 + 0xb6, b'\0\0')
        if shield_layers:
            cpu.mem_write(0xd0000 + 0x4e1e, struct.pack('<5H', 1000, 3, 0xfffa, 0, 0))
            if shield_layers > 1:
                install_timed_list(0x4ce6, 0xb004, 0xa400, [(1000, 3, 0xfffa, 0, 0)] * (shield_layers - 1))
    slow_handle, slow_before_hex = install_timed_list(0x504, 0xb000, 0xa000, slow_effects)
    fast_handle, fast_before_hex = install_timed_list(0x506, 0xb002, 0xa200, fast_effects)
    item_hex = record(item).hex(); bag_before = record(bag); count_before = word_at(bag_before, 36)
    knowledge_offset = (0x3d6c if kind == 1 else 0x3d7c) + (subtype >> 3)
    knowledge_before = cpu.mem_read(0xd0000 + knowledge_offset, 1)[0]
    resistance_before = word(0x4934)
    defense_before = word(0x4d0e)
    levitation_before = word(0x492e)
    resistance_values_before = [word(0x4918 + i * 2) for i in range(22)]
    mana_before, maximum_mana_before = struct.unpack('<hh', cpu.mem_read(0xd0000 + 0x4d00, 4))
    clock_before, random_before = dword(0x3cfa), dword(0x4eb2)
    page_history_before = cpu.mem_read(0xd0000 + 0x4d30, 1)[0]
    flags4eb7_before = cpu.mem_read(0xd0000 + 0x4eb7, 1)[0]
    story_history_before = bytes(cpu.mem_read(0xd0000 + 0x4d2e, 16)).hex() if amulet_case else None
    detection_before = None
    detection_contents = None
    detection_width = detection_height = detection_player_x = detection_player_y = None
    if (kind, subtype) in ((1, 5), (2, 7)):
        valid_indices = [index for index in range(1, 256) if word(0x4960 + index * 2) != 0]
        assert len(valid_indices) >= 2
        first, second = valid_indices[:2]
        for index, content in ((first, 0x7777), (second, 0)):
            handle = word(0x4960 + index * 2); pointer = native['heap'][handle][0]
            cpu.mem_write(0xd0000 + pointer + 2, struct.pack('<H', content))
        detection_before = bytearray(cpu.mem_read(0xd0000 + 0xce2, 0x3000))
        detection_before[0:3] = bytes((0x13, 0x40, first))
        detection_before[3:6] = bytes((0x24, 0x80, second))
        cpu.mem_write(0xd0000 + 0xce2, bytes(detection_before))
        cpu.mem_write(0xd0000 + 0x480, struct.pack('<HH', 1, 2))
        cpu.mem_write(0xd0000 + 0xb6, b'\x00\x00')
        detection_contents = [0] * 256
        detection_contents[first] = 0x7777
        detection_width, detection_height = 2, 1
        detection_player_x = detection_player_y = 0
    elif (kind, subtype) in ((1, 4), (2, 8)):
        detection_height, detection_width = struct.unpack('<HH', cpu.mem_read(0xd0000 + 0x480, 4))
        detection_player_y, detection_player_x = cpu.mem_read(0xd0000 + 0x4d1c, 2)
    elif trap_case is not None:
        width, height = trap_case['width'], trap_case['height']
        cpu.mem_write(0xd0000 + 0x480, struct.pack('<HH', height, width))
        cpu.mem_write(0xd0000 + 0x4d1c, bytes((trap_case['playerY'], trap_case['playerX'])))
        cpu.mem_write(0xd0000 + 0x4eb2, struct.pack('<I', trap_case['seed']))
        random_before = trap_case['seed']
        detection_before = bytearray(0x3000)
        for x, y, terrain, flags in trap_case['traps']:
            cell = (y * 64 + x) * 3
            detection_before[cell:cell+3] = bytes((terrain, flags, 0))
        cpu.mem_write(0xd0000 + 0xce2, bytes(detection_before))
        cpu.mem_write(0xd0000 + 0xb6, b'\x00\x00')
        detection_width, detection_height = width, height
        detection_player_x, detection_player_y = trap_case['playerX'], trap_case['playerY']
    mapping_before = None
    if map_case is not None:
        width, height = map_case['width'], map_case['height']
        cpu.mem_write(0xd0000 + 0x480, struct.pack('<HH', height, width))
        cpu.mem_write(0xd0000 + 0x4d1c, bytes((map_case['playerY'], map_case['playerX'])))
        mapping_before = bytearray(0x3000)
        tiles = (1, 0x19, class_two_terrain, trap_terrain)
        flags = (0, 8, 0x10, 0x18, 0x80, 0xff)
        for y in range(64):
            for x in range(64):
                cell = (y * 64 + x) * 3
                mapping_before[cell:cell + 3] = bytes((tiles[(x + y) % len(tiles)], flags[(x + 2 * y) % len(flags)], (x * 7 + y * 13) & 0xff))
        cpu.mem_write(0xd0000 + 0xce2, bytes(mapping_before))
        mapping_before = bytes(mapping_before)
    attributes_before_hex = bytes(cpu.mem_read(0xd0000 + 0x4ce8, 0x34)).hex() if attribute_case is not None else None
    health_before_use, maximum_health_before_use = word(0x4cfc), word(0x4cfe)
    progression_item = (kind, subtype) in ((2, 1), (1, 42))
    spell_table_before_hex = bytes(cpu.mem_read(0xd0000 + 0x63a, 432)).hex() if progression_item else None
    learned_slots_before_hex = bytes(cpu.mem_read(0xd0000 + 0x81c, 20)).hex() if progression_item else None
    level_before_use, experience_before_use, best_experience_before_use = word(0x4d04), dword(0x4d06), dword(0x4d0a)
    progression_stats_before_hex = bytes(cpu.mem_read(0xd0000 + 0x4cec, 4)).hex() if gain_level_case is not None else None
    pricing_level, difficulty = word(0x4c60), word(0xae)
    player_record_before = record(player) if attribute_case is not None else None
    player_capacity_before = struct.unpack_from('<I', player_record_before, 20)[0] if player_record_before is not None else None
    water_data_before = bytes(cpu.mem_read(0xd0000, 0x6000)) if (kind, subtype) == (1, 0) else None
    phase_door_before = None
    phase_door_after = None
    if (kind, subtype) == (2, 6):
        phase_door_before = dict(data=bytes(cpu.mem_read(0xd0000, 0x6000)).hex(),
                                 records={str(handle): record(handle).hex() for handle in sorted(native['heap'])})
    call(14, 0x1522, [15])
    if phase_door_before is not None:
        phase_door_after = dict(data=bytes(cpu.mem_read(0xd0000, 0x6000)).hex(),
                                records={str(handle): record(handle).hex() for handle in sorted(native['heap'])})
    water_data_after = bytes(cpu.mem_read(0xd0000, 0x6000)) if water_data_before is not None else None
    water_data_changes = [[offset, water_data_before[offset], water_data_after[offset]] for offset in range(0x6000)
                          if water_data_before is not None and water_data_before[offset] != water_data_after[offset]]
    spell_table_after_hex = bytes(cpu.mem_read(0xd0000 + 0x63a, 432)).hex() if progression_item else None
    learned_slots_after_hex = bytes(cpu.mem_read(0xd0000 + 0x81c, 20)).hex() if progression_item else None
    if trap_case is not None:
        assert animation_calls == [(128, (trap_case['playerY'] * 32 + 16) & 0xffff, (trap_case['playerX'] * 32 + 16) & 0xffff)]
    monster_counter_after_use = word(0x4942)
    levitation_after_use = word(0x492e)
    resistance_values_after_use = [word(0x4918 + i * 2) for i in range(22)]
    monster_expiry = None
    levitation_expiry = None
    action_messages = message_calls[:]
    if (kind, subtype) in ((1, 4), (2, 8)):
        message_count = len(message_calls)
        current_after_use = bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex()
        queue_handle_after_use = word(0x4ce6)
        call(17, 0x02e4, [30 if (kind, subtype) == (1, 4) else 15, 0x4ce6, 0x4e1e])
        action_messages = message_calls[:message_count]
        monster_expiry = dict(counterBefore=monster_counter_after_use, counterAfter=word(0x4942), currentBefore=current_after_use,
                              currentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(), queueHandleBefore=queue_handle_after_use,
                              queueHandleAfter=word(0x4ce6), messages=message_calls[message_count:])
    if (kind, subtype) in ((1, 1), (2, 11)):
        message_count = len(message_calls)
        current_after_use = bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex()
        queue_handle_after_use = word(0x4ce6)
        call(17, 0x02e4, [30 if (kind, subtype) == (1, 1) else 15, 0x4ce6, 0x4e1e])
        levitation_expiry = dict(counterBefore=levitation_after_use, counterAfter=word(0x492e), currentBefore=current_after_use,
                                 currentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(), queueHandleBefore=queue_handle_after_use,
                                 queueHandleAfter=word(0x4ce6), valuesAfter=[word(0x4918 + i * 2) for i in range(22)],
                                 messages=message_calls[message_count:])
    resistance_expiry = None
    if resistance_case is not None:
        message_count = len(message_calls)
        current_before_expiry = bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex()
        queue_handle_before_expiry = word(0x4ce6)
        call(17, 0x02e4, [30, 0x4ce6, 0x4e1e])
        resistance_expiry = dict(currentBefore=current_before_expiry, currentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(),
                                 queueHandleBefore=queue_handle_before_expiry, queueHandleAfter=word(0x4ce6),
                                 valuesAfter=[word(0x4918 + i * 2) for i in range(22)], messages=message_calls[message_count:])
    invisibility_expiry = None
    if (kind, subtype) == (1, 13):
        message_count = len(message_calls)
        current_before_expiry = bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex()
        queue_handle_before_expiry = word(0x4ce6)
        call(17, 0x02e4, [30, 0x4ce6, 0x4e1e])
        invisibility_expiry = dict(currentBefore=current_before_expiry, currentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(),
                                   queueHandleBefore=queue_handle_before_expiry, queueHandleAfter=word(0x4ce6),
                                   valuesAfter=[word(0x4918 + i * 2) for i in range(22)], messages=message_calls[message_count:])
    true_sight_expiry = None
    if (kind, subtype) == (1, 9):
        message_count = len(message_calls)
        current_before_expiry = bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex()
        queue_handle_before_expiry = word(0x4ce6)
        call(17, 0x02e4, [30, 0x4ce6, 0x4e1e])
        true_sight_expiry = dict(currentBefore=current_before_expiry, currentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(),
                                 queueHandleBefore=queue_handle_before_expiry, queueHandleAfter=word(0x4ce6),
                                 valuesAfter=[word(0x4918 + i * 2) for i in range(22)], messages=message_calls[message_count:])
    type102_expiry = None
    if (kind, subtype) == (1, 3):
        current_before_expiry = bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10))
        remaining = word(0x4e1e)
        queue_handle_before_expiry = word(0x4ce6)
        assert remaining != 0 and word(0x4e20) == 0x66
        data_before_expiry = bytes(cpu.mem_read(0xd0000, 0x10000))
        heap_before_expiry = copy.deepcopy(native['heap'])
        message_count = len(message_calls)
        call(17, 0x02e4, [remaining, 0x4ce6, 0x4e1e])
        data_after_expiry = bytes(cpu.mem_read(0xd0000, 0x10000))
        type102_expiry = dict(currentBefore=current_before_expiry.hex(),
                              currentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(),
                              queueHandleBefore=queue_handle_before_expiry, queueHandleAfter=word(0x4ce6),
                              changedData=[[i, before, after] for i, (before, after) in enumerate(zip(data_before_expiry, data_after_expiry)) if before != after],
                              freedHandles=sorted(set(heap_before_expiry) - set(native['heap'])),
                              messages=message_calls[message_count:])
    heroism_expiry = None
    if heroism_case is not None:
        message_count = len(message_calls)
        current_before_expiry = bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex()
        queue_handle_before_expiry = word(0x4ce6)
        call(17, 0x02e4, [30, 0x4ce6, 0x4e1e])
        heroism_expiry = dict(currentBefore=current_before_expiry, currentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(),
                              queueHandleBefore=queue_handle_before_expiry, queueHandleAfter=word(0x4ce6),
                              valueAfter=word(0x4938), messages=message_calls[message_count:])
    speed_expiry = None
    if speed_case is not None:
        message_count = len(message_calls)
        current_before_expiry = bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex()
        queue_handle_before_expiry = word(0x4ce6)
        divisor_before_expiry = word(0x4d14)
        call(17, 0x02e4, [30, 0x4ce6, 0x4e1e])
        speed_expiry = dict(currentBefore=current_before_expiry, currentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(),
                            queueHandleBefore=queue_handle_before_expiry, queueHandleAfter=word(0x4ce6),
                            divisorBefore=divisor_before_expiry, divisorAfter=word(0x4d14), messages=message_calls[message_count:])
    resistance_mixture_expiry = None
    if kind == 1 and subtype in (30, 31, 32, 33):
        message_count = len(message_calls)
        current_before_expiry = bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex()
        queue_handle_before_expiry = word(0x4ce6)
        queue_before_expiry = record(queue_handle_before_expiry).hex() if queue_handle_before_expiry else None
        call(17, 0x02e4, [30, 0x4ce6, 0x4e1e])
        resistance_mixture_expiry = dict(currentBefore=current_before_expiry,
            currentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(),
            queueHandleBefore=queue_handle_before_expiry, queueHandleAfter=word(0x4ce6),
            queueBeforeHex=queue_before_expiry,
            resistanceValuesAfter=[word(0x4918 + i * 2) for i in range(22)],
            messages=message_calls[message_count:])
    bag_after = record(bag); clock_after, random_after = dword(0x3cfa), dword(0x4eb2)
    attributes_after_hex = bytes(cpu.mem_read(0xd0000 + 0x4ce8, 0x34)).hex() if attribute_case is not None else None
    player_record_after = record(player) if attribute_case is not None else None
    player_capacity_after = struct.unpack_from('<I', player_record_after, 20)[0] if player_record_after is not None else None
    slow_after_handle, fast_after_handle = word(0x504), word(0x506)
    slow_after_hex = record(slow_after_handle).hex() if slow_after_handle else None
    fast_after_hex = record(fast_after_handle).hex() if fast_after_handle else None
    traces.append(dict(kind=kind, subtype=subtype, knowledgeByte=knowledge_byte, factoryRandomBefore=factory_random_before, factoryRandomAfter=factory_random_after,
                       playerLevelBefore=level_before_use, playerLevelAfter=word(0x4d04),
                       experienceBefore=experience_before_use, experienceAfter=dword(0x4d06),
                       bestExperienceBefore=best_experience_before_use, bestExperienceAfter=dword(0x4d0a),
                       progressionStatsBeforeHex=progression_stats_before_hex,
                       pricingLevel=pricing_level, difficulty=difficulty,
                       spellTableBeforeHex=spell_table_before_hex, spellTableAfterHex=spell_table_after_hex,
                       learnedSlotsBeforeHex=learned_slots_before_hex, learnedSlotsAfterHex=learned_slots_after_hex,
                       healthBefore=health_before_use,
                       maximumHealth=maximum_health_before_use,
                       maximumHealthAfter=word(0x4cfe),
                       manaBefore=mana_before, maximumMana=maximum_mana_before, itemHex=item_hex,
                       itemValueOverride=item_value_override,
                       healthAfter=word(0x4cfc), bagCountBefore=count_before, bagCountAfter=word_at(bag_after, 36),
                       manaAfter=struct.unpack('<h', cpu.mem_read(0xd0000 + 0x4d00, 2))[0],
                       maximumManaAfter=struct.unpack('<h', cpu.mem_read(0xd0000 + 0x4d02, 2))[0],
                       itemFreed=item not in native['heap'] and item in freed, clockBefore=clock_before, clockAfter=clock_after,
                       randomBefore=random_before, randomAfter=random_after, bagAfterHex=bag_after.hex(),
                       knowledgeOffset=knowledge_offset, knowledgeBefore=knowledge_before,
                       knowledgeAfter=cpu.mem_read(0xd0000 + knowledge_offset, 1)[0],
                       resistanceBefore=resistance_before, resistanceAfter=word(0x4934), messageCount=len(action_messages), messages=action_messages,
                       defenseBefore=defense_before, defenseAfter=word(0x4d0e), shieldLayersBefore=shield_layers,
                       shieldCurrentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(),
                       shieldQueueAfter=word(0x4ce6),
                       shieldQueueHexAfter=record(word(0x4ce6)).hex() if word(0x4ce6) else None,
                       levitationCounterBefore=levitation_before, levitationCounterAfter=levitation_after_use,
                       resistanceValuesBefore=resistance_values_before, resistanceValuesAfter=resistance_values_after_use,
                       levitationExpiry=levitation_expiry,
                       resistanceInitial=None if resistance_case is None else resistance_case['resistance'],
                       heroismInitial=None if heroism_case is None else heroism_case['heroismInitial'], heroismExpiry=heroism_expiry,
                       speedInitial=None if speed_case is None else speed_case['speedInitial'], speedExpiry=speed_expiry,
                       resistanceMixtureExpiry=resistance_mixture_expiry,
                       resistanceExpiry=resistance_expiry, invisibilityExpiry=invisibility_expiry,
                       trueSightExpiry=true_sight_expiry,
                       type102Expiry=type102_expiry,
                       detectMonstersCounterBefore=struct.unpack('<H', memory[0xd0000 + 0x4942:0xd0000 + 0x4944])[0],
                       detectMonstersCounterAfter=monster_counter_after_use, monsterExpiry=monster_expiry,
                       expiryCurrentBefore=bytes(memory[0xd0000 + 0x4e1e:0xd0000 + 0x4e28]).hex(),
                       expiryCurrentAfter=bytes(cpu.mem_read(0xd0000 + 0x4e1e, 10)).hex(), expiryQueueHandleBefore=struct.unpack('<H', memory[0xd0000 + 0x4ce6:0xd0000 + 0x4ce8])[0],
                       expiryQueueHandleAfter=word(0x4ce6),
                       storyCalls=story_calls[:], pageHistoryBefore=page_history_before,
                       pageHistoryAfter=cpu.mem_read(0xd0000 + 0x4d30, 1)[0],
                       storyHistoryBeforeHex=story_history_before,
                       storyHistoryAfterHex=bytes(cpu.mem_read(0xd0000 + 0x4d2e, 16)).hex() if amulet_case else None,
                       itemAfterHex=record(item).hex() if amulet_case and item in native['heap'] else None,
                       flags4eb7Before=flags4eb7_before, flags4eb7After=cpu.mem_read(0xd0000 + 0x4eb7, 1)[0],
                       slowBeforeHex=slow_before_hex, slowAfterHex=slow_after_hex, slowHandleBefore=slow_handle,
                       slowHandleAfter=slow_after_handle, slowFreed=slow_handle != 0 and slow_handle not in native['heap'] and slow_after_handle == 0 and slow_handle in freed,
                       fastBeforeHex=fast_before_hex, fastAfterHex=fast_after_hex, fastHandleBefore=fast_handle,
                       fastHandleAfter=fast_after_handle, fastFreed=fast_handle != 0 and fast_handle not in native['heap'] and fast_after_handle == 0 and fast_handle in freed,
                       detectionBeforeHex=None if detection_before is None else bytes(detection_before).hex(),
                       detectionAfterHex=None if detection_before is None else bytes(cpu.mem_read(0xd0000 + 0xce2, 0x3000)).hex(),
                       detectionContents=detection_contents, detectionWidth=detection_width, detectionHeight=detection_height,
                       detectionPlayerX=detection_player_x, detectionPlayerY=detection_player_y,
                       mappingBeforeHex=None if mapping_before is None else mapping_before.hex(),
                       mappingAfterHex=None if mapping_before is None else bytes(cpu.mem_read(0xd0000 + 0xce2, 0x3000)).hex(),
                       mappingWidth=None if map_case is None else map_case['width'], mappingHeight=None if map_case is None else map_case['height'],
                       mappingPlayerX=None if map_case is None else map_case['playerX'], mappingPlayerY=None if map_case is None else map_case['playerY'],
                       attributesBeforeHex=attributes_before_hex, attributesAfterHex=attributes_after_hex,
                       modifiers=None if attribute_case is None else attribute_case.get('modifiers'),
                       modifier4=None if attribute_case is None else attribute_case.get('modifier4'),
                       restoredAttribute=None if attribute_case is None else attribute_case.get('restoredAttribute'),
                       attributeIndex=None if attribute_case is None else attribute_case.get('attributeIndex'),
                       attributeDelta=None if attribute_case is None else attribute_case.get('attributeDelta'),
                       attributeFlags=None if attribute_case is None else attribute_case.get('attributeFlags'),
                       playerCapacityBefore=player_capacity_before, playerCapacityAfter=player_capacity_after,
                       waterDataChanges=water_data_changes if water_data_before is not None else None,
                       animationCalls=[list(call) for call in animation_calls], updateCalls=update_calls[:],
                       phaseDoor=None if phase_door_before is None else dict(before=phase_door_before, after=phase_door_after)))
    if branch_id is not None: traces[-1]['branchId'] = branch_id
    if amulet_case:
        story_calls.clear(); message_calls.clear()
        second_clock_before, second_random_before = dword(0x3cfa), dword(0x4eb2)
        second_history_before = bytes(cpu.mem_read(0xd0000 + 0x4d2e, 16)).hex()
        second_item_before = record(item).hex(); second_bag_before = word_at(record(bag), 36)
        call(14, 0x1522, [15])
        traces[-1]['secondActivation'] = dict(itemBeforeHex=second_item_before,
            itemAfterHex=record(item).hex() if item in native['heap'] else None,
            bagCountBefore=second_bag_before, bagCountAfter=word_at(record(bag), 36),
            itemFreed=item not in native['heap'] and item in freed,
            clockBefore=second_clock_before, clockAfter=dword(0x3cfa), randomBefore=second_random_before, randomAfter=dword(0x4eb2),
            storyCalls=story_calls[:], storyHistoryBeforeHex=second_history_before,
            storyHistoryAfterHex=bytes(cpu.mem_read(0xd0000 + 0x4d2e, 16)).hex(),
            messages=message_calls[:])

result = dict(sourceSha256=__import__('hashlib').sha256(source).hexdigest(), traces=traces,
              limits=['Actual native 1068:07c2 item creation, 1068:0162 pack insertion and 1068:1522 effect/consumption/time path, including kind2/subtype4 Shield scroll at zero and five existing layers. Fifteen exact kind1/subtype18..22 resistance-potion traces cover the +1 type35..39 state change, 30-unit reverse expiry and original messages from initial resistance -1/0/1. The exact type71 Distillation of Invisibility record adds DS:493c for30 units, expires through1080:02e4 without a message, identifies/consumes and advances100 units. The exact kind1/subtype9 type73 True Sight potion increments DS:4940, queues type73/parameterffff for30 units and expires through1080:02e4 without text or a remaining heap entry. Six exact type115 Potion of Restore Attributes cases cover no negative modifier, each of the four negative DS:4cf4..4cf7 modifiers independently and a combined case through 1080:070a case0x73/1080:118e, including derived stats, strength capacity, messages, item identification, consumption and time. Sixteen exact kind1/subtype23..26 Restore-potion cases exercise 1080:070a cases0x6e..0x71 and1080:118e, clearing selected negative Modifier4 then Modifier2 with no-op, component-alone and combined states. Eight exact kind1/subtypes34..41 attribute potions exercise effects4..7 through1080:118e with -4 Modifier4 changes or permanent +4 base-attribute changes, derived stats, Strength capacity, messages, item identification, consumption and time. Its DS:00b6=0 branch skips 10a8:228a drawing; visible-window Shield animation/RNG is independently covered by spell-animations-episode-1. Kind2/subtype1 executes effect104 and10a8:0000 for factory-selected spell indexes0 and2, comparing the full spell table and shortcut list before and after; its10a8:1e5c menu rebuild is shimmed. Other cases cover Levitation potion and scroll (type62 expiry:30 and15 units), Detect Monsters potion and scroll (type93 expiry:30 and15 units), Detect Objects, effect95 Potion of Detect Traps and effect105/parameter9 Detect Traps scroll through10a8:1036, the type120 Neutralize Poison potion/scroll with type32 slow/fast-list removal, and documented healing, mana and parchment routes. Eight seeded trap maps are replayed for each exact trap potion/scroll record, covering terrain classes34/61/161 and distances10/11/12/25/50/61; Detect Objects uses two synthetic cells with nonempty/empty map-object floor words; Levitation, Detect Monsters, resistance, Invisibility and True Sight expiry callbacks run through1080:02e4.',
                      '1048:00ca message drawing and 1028:04c4 dynamic-menu rebuilding are skipped; 10a8:1e5c spell-menu rebuilding and the page-15 USER GETMENU, ENABLEMENUITEM, ENABLEWINDOW, DRAWMENUBAR, SETMENU and SETFOCUS calls are shimmed as presentation; message strings are captured, timed-effect lists are installed at the effect-call boundary, and LOCALFREE is modeled in the logical heap. 1088:1aee is stopped after its mode/page/parent call and native history-byte write; resource drawing and window creation remain shims. No WNDPROC/menu selection, unrecovered item effects or enemy turn loop is claimed.',
                      'For kind1/subtype0, the native fixture records the complete changed-byte set: 1068:1522 reports “Nothing happens...”, sets knowledge, charges100 time units and changes no other player data or gameplay RNG. The exact kind1/subtype3 record installs timed type102/parameterffff for30 units; native1080:070a has no0x66 case, so use and expiry have no message or other gameplay effect. This item path is connected; other unrecovered item effects remain guarded.'])
result['limits'].append('Three exact kind1/subtype14 Heroism traces execute effect61 against DS:4938 values -1/0/1, then compare the 30-unit type61/parameterffff expiry, final status word and empty message list.')
result['limits'].append('One exact kind1/subtype15 Speed trace captures effect60 time-divisor changes, messages, item action time and the type60/parameterffce expiry from DS:4d14=100.')
result['limits'].append('Fifteen exact kind2/subtype25..29 resistance-scroll traces execute 10a8:01e0/13a4 for effects35..39 at initial resistance -1/0/1; the native timer is player-level-plus-10, and scroll use messages are mode0.')
result['limits'].append('Held-out e1-hrungnir-amulet-noncanonical-value changes only the factory item value before native1068:1522; the amulet branch follows the stored effect descriptors, opens page12, preserves the changed value, advances50 units and draws no gameplay RNG.')
with gzip.open(root / 'CastleOfTheWinds/evidence/ghidra/healing-item-use-episode-1.json.gz', 'wt') as output:
    json.dump(result, output, separators=(',', ':'))
print(json.dumps(result, indent=2))
