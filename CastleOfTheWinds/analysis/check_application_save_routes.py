"""Execute the original File-menu commands through WNDPROC and 1038:04a4."""
import contextlib, copy, hashlib, io, json, runpy, struct, xml.etree.ElementTree as ET
from pathlib import Path
from unicorn import UC_HOOK_CODE
from unicorn.x86_const import *

root = Path(__file__).resolve().parents[2]
with contextlib.redirect_stdout(io.StringIO()):
    env = runpy.run_path(str(Path(__file__).with_name('check_opening_world.py')))
cpu, segments, stubs = env['cpu'], env['segments'], env['stubs']
call, ret, original_hook = env['call'], env['ret'], env['hook']
native = original_hook.__globals__
memory = bytes(cpu.mem_read(0, 0x100000))
heap, next_handle = copy.deepcopy(native['heap']), native['next_handle']
registers = [UC_X86_REG_AX, UC_X86_REG_BX, UC_X86_REG_CX, UC_X86_REG_DX,
             UC_X86_REG_SI, UC_X86_REG_DI, UC_X86_REG_BP, UC_X86_REG_SP,
             UC_X86_REG_IP, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_ES,
             UC_X86_REG_FS, UC_X86_REG_GS, UC_X86_REG_SS]
saved_registers = {reg: cpu.reg_read(reg) for reg in registers}
application = segments[22]['address']
handlers = {application: 'save-as', application + 0x01fe: 'save', application + 0x0ba6: 'load'}
route = []
exports = {}
for library in ('kernel', 'user', 'gdi', 'commdlg'):
    path = Path('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16') / f'{library}.exports'
    if path.exists():
        exports[library] = ET.parse(path).getroot()

def native_hook(cpu, address, size, user):
    if address in handlers:
        route.append(handlers[address])
        if address == application + 0x01fe:
            filename = struct.unpack('<H', cpu.mem_read(0xd0000 + cpu.reg_read(UC_X86_REG_SP) + 4, 2))[0]
            route.append({'filenameOffset': filename})
            ret(2, 1)
        else:
            ret(0, 0)
        return
    if address not in stubs:
        return
    module, ordinal = stubs[address]
    if module == 1 and ordinal in (5, 6, 8, 9):
        original_hook(cpu, address, size, user)
        return
    library = {1: 'kernel', 2: 'gdi', 3: 'user', 4: 'commdlg'}.get(module)
    if library not in exports:
        raise AssertionError(('unexpected Win16 import', module, ordinal))
    entry = next((item for item in exports[library] if int(item.attrib['ORDINAL']) == ordinal), None)
    if entry is None:
        raise AssertionError(('unknown Win16 ordinal', library, ordinal))
    if entry.attrib['NAME'] == 'GETWINDOWRECT':
        sp = cpu.reg_read(UC_X86_REG_SP)
        offset, selector = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
        cpu.mem_write((selector << 4) + offset, bytes(8))
    ret(int(entry.attrib['PURGE']), 1)

cpu.hook_del(env['hook_handle'])
cpu.hook_add(UC_HOOK_CODE, native_hook)

cases = []
for label, command, filename, expected in (
    ('save-without-current-file', 205, b'', ['save-as']),
    ('save-as', 101, b'', ['save-as']),
    ('load', 116, b'', ['load']),
    ('save-existing-file', 205, b'A.CHR\0', ['save', {'filenameOffset': 0x48c2}]),
):
    cpu.mem_write(0, memory)
    native['heap'].clear()
    native['heap'].update(copy.deepcopy(heap))
    native['next_handle'] = next_handle
    for reg, value in saved_registers.items():
        cpu.reg_write(reg, value)
    cpu.mem_write(0xd0000 + 0x48c2, filename or b'\0')
    route.clear()
    call(1, 0x019c, [0, 0, command, 0x0111, 0x1234])
    if route != expected:
        raise AssertionError((label, route, expected))
    cases.append({'case': label, 'command': command, 'route': list(route)})

result = {
    'sourceSha256': hashlib.sha256((root / 'castwind/castle1/CASTLE1.EXE').read_bytes()).hexdigest(),
    'menuCommands': {'load': 116, 'save': 205, 'saveAs': 101},
    'cases': cases,
    'limitations': [
        'Original WNDPROC and 1038:04a4 execute; save/load bodies are intercepted at entry.',
        'File dialogs, complete save bytes, host filesystem errors and restart persistence are not exercised.',
        'Win16 window, cursor and rectangle APIs are bounded presentation shims.'
    ]
}
out = root / 'CastleOfTheWinds/evidence/ghidra/application-save-routing-episode-1.json'
out.write_text(json.dumps(result, indent=2) + '\n')
print(json.dumps(result, indent=2))
