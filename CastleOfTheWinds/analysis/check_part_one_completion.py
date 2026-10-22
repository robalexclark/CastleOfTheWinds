"""Replay the native Part One ending callback after story page15 closes."""
import contextlib, copy, hashlib, io, json, runpy, struct, xml.etree.ElementTree as ET
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import *

here = Path(__file__).resolve().parent
project = here.parent
workspace = project.parent
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(here / 'check_opening_world.py'))
cpu, segments, stubs = env['cpu'], env['segments'], env['stubs']
call, ret = env['call'], env['ret']
native = env['hook'].__globals__
data = 0xd0000
save_as = segments[22]['address']
wndproc = segments[17]['address'] + 0x1c4a
message_box = segments[11]['address'] + 0x1d72
save_attempts = []
save_boundary_states = []
message_boxes = []
api_calls = []
current_page = 0
save_responses = []
message_responses = []
exports = {
    library: ET.parse(Path('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16') / f'{library}.exports').getroot()
    for library in ('kernel', 'user', 'gdi', 'commdlg')
}
library_by_module = {1: 'kernel', 2: 'gdi', 3: 'user', 4: 'commdlg'}

def native_hook(cpu, address, size, user):
    if address == save_as:
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = list(struct.unpack('<3H', cpu.mem_read(data + sp + 4, 6)))
        save_attempts.append(args)
        save_boundary_states.append({
            'mode': cpu.mem_read(data + 0x4eb6, 1)[0],
            'flags': cpu.mem_read(data + 0x4eb7, 1)[0],
            'endFlags': struct.unpack('<H', cpu.mem_read(data + 0x4d1a, 2))[0],
            'winnerText': bytes(cpu.mem_read(data + 0x4d8e, 80)).split(b'\0', 1)[0].decode('latin1')
        })
        ret(0, save_responses.pop(0))
        return
    if address == message_box:
        sp = cpu.reg_read(UC_X86_REG_SP)
        args = list(struct.unpack('<4H', cpu.mem_read(data + sp + 4, 8)))
        message_boxes.append(args)
        ret(8, message_responses.pop(0))
        return
    if address not in stubs:
        return
    module, ordinal = stubs[address]
    library = library_by_module.get(module)
    if library is None:
        raise AssertionError(('unexpected import module', module, ordinal))
    entry = next((item for item in exports[library] if int(item.attrib['ORDINAL']) == ordinal), None)
    if entry is None:
        raise AssertionError(('unknown Win16 import', library, ordinal))
    name = entry.attrib['NAME']
    sp = cpu.reg_read(UC_X86_REG_SP)
    args = data + sp + 4
    result = 1
    if name == 'GETWINDOWWORD':
        index, hwnd = struct.unpack('<2H', cpu.mem_read(args, 4))
        api_calls.append({'name': name, 'hwnd': hwnd, 'index': index})
        result = current_page if index == 0 else 1
    elif name == 'GETWINDOWLONG':
        result = 0
        cpu.reg_write(UC_X86_REG_DX, 0)
    else:
        api_calls.append({'name': name})
    ret(int(entry.attrib['PURGE']), result)

cpu.hook_del(env['hook_handle'])
cpu.hook_add(UC_HOOK_CODE, native_hook)
memory = bytes(cpu.mem_read(0, 0x100000))
heap = copy.deepcopy(native['heap'])
next_handle = native['next_handle']
registers = [UC_X86_REG_AX, UC_X86_REG_BX, UC_X86_REG_CX, UC_X86_REG_DX,
             UC_X86_REG_SI, UC_X86_REG_DI, UC_X86_REG_BP, UC_X86_REG_SP,
             UC_X86_REG_IP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_ES,
             UC_X86_REG_FS, UC_X86_REG_GS, UC_X86_REG_SS]
saved_registers = {reg: cpu.reg_read(reg) for reg in registers}

def run_case(name, page, completed, saves=(), responses=()):
    global current_page, save_responses, message_responses
    cpu.mem_write(0, memory)
    native['heap'].clear(); native['heap'].update(copy.deepcopy(heap))
    native['next_handle'] = next_handle
    for reg, value in saved_registers.items():
        cpu.reg_write(reg, value)
    cpu.mem_write(data + 0x4eb6, b'\x02\0')
    cpu.mem_write(data + 0x4eb7, bytes((1 if completed else 0,)))
    cpu.mem_write(data + 0x4d1a, b'\0\0')
    cpu.mem_write(data + 0x4d8e, bytes(80))
    cpu.mem_write(data + 0xf000, struct.pack('<H', 0x2cf0))
    current_page = page
    save_attempts.clear(); save_boundary_states.clear(); message_boxes.clear(); api_calls.clear()
    save_responses = list(saves); message_responses = list(responses)
    before = {
        'mode': cpu.mem_read(data + 0x4eb6, 1)[0],
        'flags': cpu.mem_read(data + 0x4eb7, 1)[0],
        'endFlags': struct.unpack('<H', cpu.mem_read(data + 0x4d1a, 2))[0],
        'winnerText': bytes(cpu.mem_read(data + 0x4d8e, 80)).split(b'\0', 1)[0].decode('latin1')
    }
    call(18, 0x1c4a, [0xf000, 0xd000, 0, 2, 0x1234])
    after = {
        'mode': cpu.mem_read(data + 0x4eb6, 1)[0],
        'flags': cpu.mem_read(data + 0x4eb7, 1)[0],
        'endFlags': struct.unpack('<H', cpu.mem_read(data + 0x4d1a, 2))[0],
        'winnerText': bytes(cpu.mem_read(data + 0x4d8e, 80)).split(b'\0', 1)[0].decode('latin1')
    }
    if page == 15 and not completed:
        assert len(save_attempts) == len(saves), (name, save_attempts, api_calls)
        assert len(message_boxes) == len(responses), (name, message_boxes, api_calls)
        assert after['flags'] & 1 and after['endFlags'] & 2 and after['mode'] == 4
        assert after['winnerText'] == 'A Total Winner', after
        assert before['winnerText'] == ''
        assert all(state['flags'] & 1 and state['endFlags'] & 2 and state['winnerText'] == '' for state in save_boundary_states), (name, save_boundary_states)
        if responses:
            assert all(args[:3] == [0x0104, 0x0157, 0x034a] for args in message_boxes), (name, message_boxes)
    else:
        assert not save_attempts and not message_boxes, (name, save_attempts, message_boxes)
        assert after == before, (name, before, after)
    return {'name': name, 'input': {'page': page, 'completed': completed, 'mode': 2},
            'saveAttempts': save_attempts.copy(), 'saveBoundaryStates': save_boundary_states.copy(), 'before': before, 'after': after,
            'saveResponses': list(saves), 'lastChanceMessageBoxes': message_boxes.copy(),
            'lastChanceResponses': list(responses),
            'windowWordReads': [item for item in api_calls if item['name'] == 'GETWINDOWWORD']}

traces = [run_case('page15 save succeeds', 15, False, [1]),
          run_case('page15 failed save retries then succeeds', 15, False, [0, 1], [7]),
          run_case('page15 failed save then continues', 15, False, [0], [6]),
          run_case('non-final page closes', 14, False),
          run_case('completion is not repeated', 15, True)]
source = (workspace / 'castwind/castle1/CASTLE1.EXE').read_bytes()
result = {
    'sourceSha256': hashlib.sha256(source).hexdigest(),
    'handler': '1088:1c4a',
    'saveHandler': '10b0:0000',
    'traces': traces,
    'limitations': [
        'TEXTFILEWNDPROC and 1000:1e96 execute natively; story-window word state and Win16 window/menu calls use bounded shims.',
        'The 10b0:0000 Save As boundary returns the recorded success/failure values; its dialog and writer use separate application-save fixtures.',
        '1058:1d72 is shimmed with exact native prompts and controlled return values; Windows dialog rendering/button labels and actual Part Two import remain untested.'
    ]
}
out = project / 'evidence/ghidra/part-one-completion-episode-1.json'
out.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps({'handler': result['handler'], 'traces': traces, 'limitations': result['limitations']}, indent=2))
