"""Native Episode I JSON-lines step driver. Reads states; writes results to stdout only.

Reuses the existing successful logical heap and presentation boundaries. Unknown
imports/routines fail explicitly. This is a development harness, not a runtime
engine or a claim that the inherited presentation shims are gameplay-independent.

Legacy operation "item-use" is a bag-item effect-dispatch COMPOSITION, not an
untouched original Use command. Its explicit oracleContract accompanies results;
the request name remains compatible with existing campaign/component callers.
"""
import contextlib
from datetime import datetime, timezone
import io
import json
import runpy
import struct
import sys
from pathlib import Path
from campaign_route_rules import MERCHANT_SALE_ADAPTER_LIMITATION, merchant_sale_context, item_drop_context, inventory_transfer_context, apply_inventory_transfer_context
from unicorn import UC_HOOK_CODE, UC_HOOK_INTR, UC_HOOK_MEM_WRITE
from unicorn.x86_const import UC_X86_REG_AX, UC_X86_REG_BP, UC_X86_REG_BX, UC_X86_REG_CS, UC_X86_REG_DS, UC_X86_REG_CX, UC_X86_REG_DX, UC_X86_REG_EFLAGS, UC_X86_REG_IP, UC_X86_REG_SP, UC_X86_REG_SS


ITEM_USE_ORACLE_CONTRACT = dict(
    name='bag-item-effect-dispatch-composition', wholeNativeCommand=False,
    nativeEntry='1068:1522',
    adapter='temporarily substitutes player slot4 with bag through dispatch and scheduler',
    originalSelection='player fixed slots0..14 or actual belt contents; not direct bag items')

# Explicit command/factory ownership, not a world-state admission. These callers
# can reach1040:0392 or10a0:1cdf directly or through their shared scheduler. The
# queue producer itself has no UI and carries an existing host through unchanged.
# Existing partial command oracle contracts below remain partial.
PAINT_CONTEXT_OPERATIONS = frozenset({
    'sort-pack-command','normal-paint','scene','terminal-cleanup','terminal-phase','terminal-complete','terminal-window','turn','player-run','queued-movement','trap-trigger','player-door','queued-door','player-disarm','player-examine','player-examine-host','cursor-command',
    'player-search','player-wait','player-rest','fountain-drink','floor-pickup','health-rest','mana-rest','free-hand','item-drop','container-open',
    'container-take','inventory-transfer','merchant-sale','merchant-buy','merchant-identify','merchant-close','bank-visit','church-visit',
    'item-use','item-use-selection','item-use-command','spell-phase-door','spell-immediate',
    'spell-magic-arrow','spell-sleep-monster','spell-slow-monster','spell-haste-monster','spell-fireball',
    'spell-ball-lightning','spell-cold-ball','spell-teleport-away','spell-clone-monster','spell-transmogrify',
    'level-enter','player-expiry','rune-begin','creature-effect-cleanup','queue-effect-insert',
})


class Win16PaintRegion:
    """Explicit host update regions; rectangles are inputs, never game outputs."""
    def __init__(self, context):
        if not isinstance(context, dict) or set(context) != {'clientRect', 'dirtyRects'} or not isinstance(context['dirtyRects'], list):
            raise ValueError('Paint context requires explicit clientRect and dirtyRects')
        self.client = self.rectangle(context['clientRect'])
        if self.client[0:2] != [0, 0] or self.client[2] <= 0 or self.client[3] <= 0:
            raise ValueError('Run paint requires a nonempty origin-based client rectangle')
        self.dirty = {}
        self.initial = [self.rectangle(r) for r in context['dirtyRects']]
        self.events = []

    @staticmethod
    def rectangle(value):
        if not isinstance(value, (list, tuple)) or len(value) != 4 or any(type(v) is not int or not -32768 <= v <= 32767 for v in value):
            raise ValueError('Invalid signed Win16 paint rectangle')
        return list(value)

    @staticmethod
    def intersect(a, b):
        result = [max(a[0], b[0]), max(a[1], b[1]), min(a[2], b[2]), min(a[3], b[3])]
        return result if result[0] < result[2] and result[1] < result[3] else None

    def regions(self, hwnd):
        return self.dirty.setdefault(hwnd, [r for source in self.initial if (r := self.intersect(source, self.client))])

    def invalidate(self, hwnd, rect):
        clipped = self.intersect(self.client, rect or self.client)
        if clipped:
            self.regions(hwnd).append(clipped)

    def scroll(self, hwnd, dx, dy):
        # Original1040:0347 passes NULL scroll/clip rectangles: the whole client.
        # ScrollWindow NULL-lpRect also offsets existing invalid areas; retain
        # their components until BeginPaint obtains the bounding rectangle.
        # https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-scrollwindow
        old = self.regions(hwnd)
        shifted = [[r[0]+dx, r[1]+dy, r[2]+dx, r[3]+dy] for r in old]
        self.dirty[hwnd] = [r for source in shifted if (r := self.intersect(source, self.client))]
        l, t, r, b = self.client
        if dx: self.invalidate(hwnd, [l, t, min(r, l+dx), b] if dx > 0 else [max(l, r+dx), t, r, b])
        if dy: self.invalidate(hwnd, [l, t, r, min(b, t+dy)] if dy > 0 else [l, max(t, b+dy), r, b])

    def bounds(self, hwnd):
        regions = self.regions(hwnd)
        return ([min(r[0] for r in regions), min(r[1] for r in regions),
                 max(r[2] for r in regions), max(r[3] for r in regions)] if regions else None)


def is_simple_icon_presentation_wait(return_cs, return_ip, projectile_cs):
    # Original10a0:1e02 calls10a8:1cb4 at1f80/2090. Both branches
    # overwrite AX before use; the whole wait1cb4..1da6 changes only stack/time.
    return return_cs == projectile_cs and return_ip in (0x1f85, 0x2095)


class Win16MenuRegistry:
    """Opt-in USER menu objects; original04c4/0692 own mapping and eligibility."""
    def __init__(self):
        self.next_handle = 0x2000
        self.menus = {}
        self.window_menus = {}
        self.main = self.create()
        self.menus[self.main] = [dict(id=0x71+i, popup=False, flags=0, text='') for i in range(6)]

    def create(self):
        handle = self.next_handle; self.next_handle += 1
        self.menus[handle] = []
        return handle

    def destroy(self, menu):
        if menu not in self.menus:return False
        for entry in list(self.menus[menu]):
            if entry['popup']:self.destroy(entry['id'])
        del self.menus[menu]
        return True

    def remove(self, found, destroy_popup):
        entry=self.menus[found[0]].pop(found[1])
        if destroy_popup and entry['popup']:self.destroy(entry['id'])

    def locate(self, menu, key, by_position):
        entries = self.menus.get(menu, [])
        if by_position:
            return (menu, key) if key < len(entries) else None
        for index, entry in enumerate(entries):
            if not entry['popup'] and entry['id'] == key:return menu, index
            if entry['popup']:
                found = self.locate(entry['id'], key, False)
                if found:return found
        return None

    def dispatch(self, name, read, text):
        if name == 'CREATEMENU':return 0, self.create()
        if name == 'GETMENU':
            window, = read(1)
            return 2, self.window_menus.get(window, self.main)
        if name == 'GETSUBMENU':
            index, menu = read(2); entries=self.menus.get(menu, [])
            return 4, entries[index]['id'] if index < len(entries) and entries[index]['popup'] else 0
        if name == 'SETMENU':
            menu, window = read(2);self.window_menus[window]=menu;return 4, 1
        if name == 'DESTROYMENU':
            menu,=read(1);return 2,int(self.destroy(menu))
        if name in ('ENABLEMENUITEM','CHECKMENUITEM'):
            flags,key,menu=read(3);found=self.locate(menu,key,bool(flags&0x400))
            if not found:return 6,0xffff
            entry=self.menus[found[0]][found[1]];old=entry['flags']
            mask=3 if name=='ENABLEMENUITEM' else 8
            entry['flags']=(old&~mask)|(flags&mask);return 6,old&mask
        if name in ('REMOVEMENU','DELETEMENU'):
            flags,key,menu=read(3);found=self.locate(menu,key,bool(flags&0x400))
            if found:self.remove(found,name=='DELETEMENU')
            return 6,int(found is not None)
        if name in ('CHANGEMENU','INSERTMENU','APPENDMENU','MODIFYMENU'):
            if name=='APPENDMENU':
                offset,selector,new_id,flags,menu=read(5);key=0;flags|=0x100;purge=10
            elif name in ('INSERTMENU','MODIFYMENU'):
                offset,selector,new_id,flags,key,menu=read(6);purge=12
            else:
                flags,new_id,offset,selector,key,menu=read(6);purge=12
            if menu not in self.menus:return purge,0
            entries=self.menus[menu];found=self.locate(menu,key,bool(flags&0x400))
            if flags&0x200 or flags&0x1000:
                if found:self.remove(found,bool(flags&0x200))
                return purge,int(found is not None)
            entry=dict(id=new_id,popup=bool(flags&0x10),flags=flags&~0x400,text=text(selector,offset))
            if flags&0x100:entries.append(entry)
            elif name=='MODIFYMENU' or flags&0x80:
                if not found:return purge,0
                self.menus[found[0]][found[1]]=entry
            else:
                owner=menu if flags&0x400 or not found else found[0]
                entries=self.menus[owner]
                index=key if flags&0x400 else found[1] if found else len(entries)
                entries.insert(min(index,len(entries)),entry)
            return purge,1
        return None


class Win16InventoryWindows:
    """Declared BEFORE presentation context; native procedures own all DS rows."""
    def __init__(self, data, context, creating=False):
        self.windows={}; self.events=[]; self.destroyed=[]
        self.creating=creating
        self.destroy_child_order=[spec['handle'] for spec in context['windows']]
        self.parent=struct.unpack_from('<H',data,0x4d88)[0]
        if creating:
            if self.parent or context['windows'] or struct.unpack_from('<H',data,0x4cbc)[0]:
                raise ValueError('Startup inventory host requires no existing native parent or rows')
            self.parent=context['parent']['handle']
        if not self.parent or context['parent']['handle']!=self.parent:
            raise ValueError('Inventory window context must bind the actual nonzero4d88 parent HWND')
        self.add(context['parent'],None)
        count=struct.unpack_from('<H',data,0x4cbc)[0]
        handles=[struct.unpack_from('<H',data,0x4b60+17*i)[0] for i in range(count)]
        if len(set(handles))!=count or 0 in handles or self.parent in handles:
            raise ValueError('Inventory rows require distinct actual nonzero child HWNDs')
        supplied={spec['handle']:spec for spec in context['windows']}
        if len(supplied)!=len(context['windows']) or set(supplied)!=set(handles):
            raise ValueError('Window context must describe exactly the BEFORE row HWNDs')
        for index,handle in enumerate(handles):
            for field in ('scrollTop','maxScroll','visibleRows'):
                value=supplied[handle].get(field,0)
                if type(value) is not int or not 0<=value<=65535:
                    raise ValueError('Declared inventory window extra words must be uint16')
            self.add(supplied[handle],self.parent)
            self.windows[handle]['words']={0:index,2:supplied[handle].get('scrollTop',0),
                4:supplied[handle].get('maxScroll',0),6:supplied[handle].get('visibleRows',0)}

    def add(self, spec, parent):
        handle=spec['handle'];client=list(spec['clientRect']);outer=list(spec['windowRect']);origin=list(spec['clientOrigin'])
        if (type(handle) is not int or not 0<handle<=65535 or len(client)!=4 or len(outer)!=4 or len(origin)!=2 or
                any(type(v) is not int or not -32768<=v<=32767 for v in client+outer+origin) or client[:2]!=[0,0] or
                client[2]<0 or client[3]<0 or outer[2]<outer[0] or outer[3]<outer[1]):
            raise ValueError('Invalid declared Win16 inventory rectangle/handle')
        insets=[origin[0]-outer[0],origin[1]-outer[1],outer[2]-origin[0]-client[2],outer[3]-origin[1]-client[3]]
        if min(insets)<0:raise ValueError('Declared client area must be inside its window rectangle')
        self.windows[handle]=dict(parent=parent,client=client,outer=outer,origin=origin,insets=insets,
            iconic=bool(spec.get('iconic',False)),visible=bool(spec.get('visible',True)),alive=True,words={},scroll={})

    def move(self, handle, x, y, width, height, flags=0):
        window=self.windows[handle];old=list(window['outer']);origin=[0,0] if window['parent'] is None else self.windows[window['parent']]['origin']
        left,top=(old[:2] if flags&2 else [origin[0]+x,origin[1]+y])
        width,height=(old[2]-old[0],old[3]-old[1]) if flags&1 else (width,height)
        window['outer']=[left,top,left+width,top+height]
        a,b,c,d=window['insets'];window['origin']=[left+a,top+b]
        window['client']=[0,0,max(0,width-a-c),max(0,height-b-d)]
        callbacks=[]
        if old[:2]!=[left,top]:callbacks.append((handle,3))
        if old[2]-old[0]!=width or old[3]-old[1]!=height:callbacks.append((handle,5))
        return callbacks

    def dispatch(self, name, read, read_rect, write_rect):
        def require_declared(handle):
            if handle and handle not in self.windows:
                raise NotImplementedError('Native inventory HWND API requires declared BEFORE window context for '+str(handle))
        if name=='DESTROYWINDOW':
            handle,=read(1);require_declared(handle);window=self.windows.get(handle)
            if window is None or not window['alive']:return 2,0
            if handle==self.parent:
                # Declared host boundary: WM_DESTROY is delivered to the parent
                # before children; real1018/1020 procedures own every DS change.
                children=[h for h in self.destroy_child_order if self.windows[h]['parent']==handle and self.windows[h]['alive']]
                return dict(purge=2,result=1,callbacks=[(handle,2)]+[(h,2) for h in children],destroyHandles=children+[handle])
            return dict(purge=2,result=1,callbacks=[(handle,2)],destroy=handle)
        if name=='GETWINDOWWORD':
            index,handle=read(2);require_declared(handle);return 4,self.windows.get(handle,{}).get('words',{}).get(index,0)
        if name=='SETWINDOWWORD':
            value,index,handle=read(3);require_declared(handle);window=self.windows.get(handle)
            if window is None:return 6,0
            old=window['words'].get(index,0);window['words'][index]=value;return 6,old
        if name in ('ISWINDOW','ISICONIC'):
            handle,=read(1);require_declared(handle);window=self.windows.get(handle)
            return 2,int(bool(window and window['alive'] and (name=='ISWINDOW' or window['iconic'])))
        if name=='SHOWWINDOW':
            command,handle=read(2);require_declared(handle);window=self.windows.get(handle)
            if window is None:return 4,0
            old=int(window['visible']);window['visible']=command!=0
            if command in (1,9):window['iconic']=False
            return 4,old
        if name in ('GETCLIENTRECT','GETWINDOWRECT','CLIENTTOSCREEN'):
            offset,selector,handle=read(3);window=self.windows.get(handle)
            if window is None:raise ValueError('Inventory geometry API names an undeclared HWND')
            if name=='CLIENTTOSCREEN':
                point=read_rect(selector,offset,2);point=[point[i]+window['origin'][i] for i in range(2)]
                write_rect(selector,offset,point)
            else:write_rect(selector,offset,window['client' if name=='GETCLIENTRECT' else 'outer'])
            return 6,1
        if name=='INTERSECTRECT':
            b,bs,a,ass,out,outs=read(6);first=read_rect(ass,a,4);second=read_rect(bs,b,4)
            rectangle=[max(first[0],second[0]),max(first[1],second[1]),min(first[2],second[2]),min(first[3],second[3])]
            nonempty=rectangle[0]<rectangle[2] and rectangle[1]<rectangle[3]
            write_rect(outs,out,rectangle if nonempty else [0]*4);return 12,int(nonempty)
        if name in ('MOVEWINDOW','SETWINDOWPOS'):
            if name=='MOVEWINDOW':
                repaint,height,width,y,x,handle=read(6);flags=0;purge=12
            else:flags,height,width,y,x,after,handle=read(7);purge=14
            if handle not in self.windows:raise ValueError('Inventory move API names an undeclared HWND')
            signed=lambda v:v if v<32768 else v-65536
            callbacks=self.move(handle,signed(x),signed(y),signed(width),signed(height),flags)
            if callbacks:return dict(purge=purge,result=1,callbacks=callbacks)
            return purge,1
        if name=='SETSCROLLRANGE':
            redraw,maximum,minimum,bar,handle=read(5)
            require_declared(handle)
            if handle in self.windows:self.windows[handle]['scroll'][bar]=(minimum,maximum)
            return 10,1
        if name=='SETSCROLLPOS':
            redraw,position,bar,handle=read(4);require_declared(handle);window=self.windows.get(handle)
            if window is None:return 8,0
            old=window.setdefault('positions',{}).get(bar,0);window['positions'][bar]=position;return 8,old
        if name=='DEFWINDOWPROC':return 10,0
        return None


def original_item_selection(state, selection):
    """Resolve original1028:04c4/1068:1522 selection without changing ownership."""
    if type(selection) is not int or not 0 <= selection <= 0xffff:
        raise ValueError('Original item selection requires a uint16 selectionIndex')
    records = state['records']
    def record(handle):
        if str(handle) not in records:
            raise ValueError('Original item selection names a missing native record')
        return bytes.fromhex(records[str(handle)])
    player = struct.unpack_from('<H', bytes.fromhex(state['data']), 0x4dea)[0]
    parent = player
    contents = record(player)
    slot = selection
    if selection >= 15:
        parent = struct.unpack_from('<H', contents, 0x3f)[0]
        contents = record(parent)
        slot = selection - 15
        if contents[0] != 15 or slot >= struct.unpack_from('<H', contents, 36)[0]:
            raise ValueError('Original item selection must name actual belt contents')
    offset = 43 + slot * 5
    if offset + 2 > len(contents):
        raise ValueError('Original item selection exceeds retained container slots')
    handle = struct.unpack_from('<H', contents, offset)[0]
    item = record(handle)
    if len(item) < 12 or not (item[8] & 4 or not item[9] & 1):
        raise ValueError('Original item selection is absent from the Use menu')
    return parent, handle


def construct_development_dungeon(request):
    """Run the native constructor from prepared setup, with reserved inputs validation-only."""
    inputs = request['input']
    seed, floor, difficulty = inputs['seed'], inputs['floor'], inputs['difficulty']
    attributes = inputs.get('attributes', [45, 45, 45, 45])
    purchases = inputs.get('purchases', 4)
    if (type(seed) is not int or not 0 <= seed <= 0xffffffff or
            type(floor) is not int or not 3 <= floor <= 20 or
            type(difficulty) is not int or not 0 <= difficulty <= 3 or
            not isinstance(attributes, list) or len(attributes) != 4 or
            any(type(value) is not int or not 20 <= value <= 72 for value in attributes) or
            not 130 <= sum(attributes) <= 230 or
            type(purchases) is not int or not 0 <= purchases <= 4):
        raise ValueError('Invalid dungeon seed, floor, difficulty, attributes or purchase count')
    folder = Path(__file__).parent
    reservation = json.loads((folder / 'recovery/episode-1-held-out-reservation.json').read_text())
    clock_reservation = json.loads((folder / 'recovery/episode-1-clock-rebase-held-out-reservation.json').read_text())
    calendar_reservation = json.loads((folder / 'recovery/episode-1-calendar-rollover-held-out-reservation.json').read_text())
    due_actor_reservation = json.loads((folder / 'recovery/episode-1-calendar-rollover-due-actor-reservation.json').read_text())
    mixed_calendar_reservation = json.loads((folder / 'recovery/episode-1-mixed-calendar-effects-held-out-reservation.json').read_text())
    multiple_due_reservation = json.loads((folder / 'recovery/episode-1-multiple-due-creatures-held-out-reservation.json').read_text())
    clean_turn_reservation = json.loads((folder / 'recovery/episode-1-clean-start-turns-held-out-reservation.json').read_text())
    purpose = inputs.get('purpose')
    if purpose not in (None, 'held-out-validation'):
        raise ValueError('Unknown dungeon-construction purpose')
    held_out = purpose == 'held-out-validation'
    prepared_builds = [build['attributes'] for build in reservation['builds']]
    reserved_builds = [build['attributes'] for source in (reservation, clock_reservation, calendar_reservation, due_actor_reservation, mixed_calendar_reservation, clean_turn_reservation) for build in source['builds']] + [case['attributes'] for case in multiple_due_reservation['cases']]
    reserved_seeds = (set(reservation['seeds']) | {case['seed'] for source in (clock_reservation, calendar_reservation, due_actor_reservation, multiple_due_reservation)
                                                     for case in source['cases']} | set(mixed_calendar_reservation['seeds']) |
                     {case['seed'] for case in clean_turn_reservation['cases']})
    if held_out:
        prepared_case = (seed in reservation['seeds'] and any(attributes == build for build in prepared_builds) and
                         floor in reservation['floors'] and difficulty in reservation['difficulties'])
        clock_case = any(case['seed'] == seed and case['floor'] == floor and case['difficulty'] == difficulty and
                         attributes == next(build['attributes'] for build in clock_reservation['builds']
                                            if build['name'] == case['build'])
                         for case in clock_reservation['cases'])
        calendar_case = any(case['seed'] == seed and case['floor'] == floor and case['difficulty'] == difficulty and
                            attributes == next(build['attributes'] for build in calendar_reservation['builds']
                                               if build['name'] == case['build'])
                            for case in calendar_reservation['cases'])
        due_actor_case = any(case['seed'] == seed and case['floor'] == floor and case['difficulty'] == difficulty and
                             attributes == next(build['attributes'] for build in due_actor_reservation['builds']
                                                if build['name'] == case['build'])
                             for case in due_actor_reservation['cases'])
        mixed_calendar_case = any(case['seed'] == seed and case['floor'] == floor and case['difficulty'] == difficulty and
                                  attributes == next(build['attributes'] for build in mixed_calendar_reservation['builds']
                                                     if build['name'] == case['build'])
                                  for case in mixed_calendar_reservation['cases'])
        multiple_due_case = any(case['seed'] == seed and case['floor'] == floor and case['difficulty'] == difficulty and
                                attributes == case['attributes'] for case in multiple_due_reservation['cases'])
        clean_turn_builds = {build['name']: build['attributes'] for build in clean_turn_reservation['builds']}
        clean_turn_case = any(case['seed'] == seed and case['floor'] == floor and case['difficulty'] == difficulty and
                              attributes == clean_turn_builds[case['build']] for case in clean_turn_reservation['cases'])
        if not (prepared_case or clock_case or calendar_case or due_actor_case or mixed_calendar_case or multiple_due_case or clean_turn_case):
            raise ValueError('Held-out validation requires an exact reserved seed, build, floor and difficulty')
    elif seed in reserved_seeds or any(attributes == build for build in reserved_builds):
        raise ValueError('Reserved seeds and builds are validation-only')
    script = folder / 'check_dungeon_item_population.py'
    scope = {'__file__': str(script), '__name__': 'dungeon_development_setup',
             'DEVELOPMENT_SETUP': {'attributes': attributes, 'purchases': purchases}}
    setup = script.read_text().split('memory=bytes', 1)[0]
    with contextlib.redirect_stdout(io.StringIO()):
        exec(compile(setup, str(script), 'exec'), scope)
    cpu, segments = scope['cpu'], scope['segments']
    metadata = bytes(cpu.mem_read(0xd3d86 + floor * 36, 36))
    if struct.unpack_from('<H', metadata)[0] != 2:
        raise ValueError('Floor does not use the native procedural constructor')
    height, width = metadata[10:12]
    cpu.mem_write(0xd0ce2, bytes(0x3000))
    cpu.mem_write(0xd4960, bytes(512))
    cpu.mem_write(0xd4eba, bytes(2))
    cpu.mem_write(0xd4c60, struct.pack('<H', difficulty))
    cpu.mem_write(0xd0096, struct.pack('<H', floor))
    cpu.mem_write(0xd0480, struct.pack('<HH', height, width))
    scope['seed'] = seed
    prior_hook = scope['dungeon_hook']

    def full_constructor_hook(cpu, address, size, user):
        if address in (segments[10]['address'] + 0x1dbc, segments[10]['address'] + 0x1e02):
            return
        prior_hook(cpu, address, size, user)

    scope['store_hook'].__globals__['hook'] = full_constructor_hook
    scope['call'](11, 0xa3a, [])
    snapshot = scope['snapshot']()
    data = bytes.fromhex(snapshot['data'])
    metadata = 0x3d86 + floor * 36
    graphics = bytes(cpu.mem_read(segments[20]['address'] + 0x10e, 1024))
    definitions = graphics[::4]
    start = (data[metadata + 13], data[metadata + 12])
    pending, visited = [start], {start}
    while pending:
        x, y = pending.pop(0)
        for action in range(1, 9):
            dx, dy = {1:(0,-1), 2:(1,-1), 3:(1,0), 4:(1,1), 5:(0,1), 6:(-1,1), 7:(-1,0), 8:(-1,-1)}[action]
            nx, ny = x + dx, y + dy
            if (nx, ny) == (x, y) or not 0 <= nx < struct.unpack_from('<H', data, 0x482)[0] or not 0 <= ny < struct.unpack_from('<H', data, 0x480)[0] or (nx, ny) in visited:
                continue
            cell = 0xce2 + (ny * 64 + nx) * 3
            tile, object_index = data[cell], data[cell + 2]
            flags = definitions[tile]
            appearance = flags & 0x3f
            if appearance == 0x30:
                appearance = data[0x4037 + tile]
            can_enter = ((appearance != 0 and 103 <= tile <= 118 and object_index != 0) or flags & 0x80)
            if tile != 0x10 and not can_enter:
                continue
            visited.add((nx, ny)); pending.append((nx, ny))
    down_stairs = []
    for connection in (2, 3):
        link = metadata + 12 + connection * 4
        point = (data[link + 1], data[link])
        down_stairs.append({'x': point[0], 'y': point[1], 'walkReachable': point in visited})
    return {'state': snapshot, 'provenance': 'reserved-held-out-prepared-setup' if held_out else 'prepared-development-setup',
            'stairConnectivity': {'diagnostic': 'DungeonTerrainSelfTest.Run pre-population stair BFS; same terrain rule',
                                  'downStairs': down_stairs, 'anyReachable': any(stair['walkReachable'] for stair in down_stairs)}}


def merchant_identification_context(state, inputs):
    """Original mouse-release envelope; fixed/bag/belt ownership stays unchanged."""
    if (set(inputs)-{'handle','proceed','quantityText','localDateTime'} or
            ('proceed' in inputs and type(inputs['proceed']) is not bool)):
        raise ValueError('Identification accepts an item handle and optional yes/no decision')
    data=bytes.fromhex(state['data'])
    if struct.unpack_from('<H',data,0x5ae)[0]!=2 or data[0x4eb6]!=2:
        raise ValueError('Identification requires the active identification merchant')
    context=inventory_transfer_context(state,dict(handle=inputs.get('handle'),destination='hand'))
    source_rows=2 if context['sourceKind']=='belt' else 1
    rows=bytearray(context['before'][0x4b60][:source_rows*17])+bytearray(17)
    target_window=source_rows+2;start=source_rows*17
    struct.pack_into('<H',rows,start,target_window);rows[start+10]=2;rows[start+11]=1
    struct.pack_into('<HH',rows,start+13,0xffff,struct.unpack_from('<H',data,0x54a)[0])
    before=dict(context['before']);before.update({0x4b60:bytes(rows),0x4cbc:struct.pack('<H',source_rows+1),0x98:struct.pack('<H',4)})
    after={offset:value for offset,value in before.items() if offset not in (0x1c6,0x1c8,0x4d8c,0x4ebc,0x98)}
    after.update({0x1c6:struct.pack('<H',0xffff),0x1c8:struct.pack('<H',0xffff),0x4d8c:bytes(2),0x4ebc:bytes(2),0x98:bytes(2)})
    return dict(context,before=before,after=after,targetWindow=target_window,targetRow=source_rows,
                sourceWindow=1 if context['sourceKind'] in ('hand','equipment') else 2 if context['sourceKind']=='bag' else 3)


def step(request):
    if 'nativeWindowCaller' in request and (request['nativeWindowCaller'] is not True or request.get('operation') != 'merchant-sale'):
        raise ValueError('Native window caller is supported only for a declared merchant sale')
    rest_input = request.get('input', {}).get('pendingRestInput')
    if rest_input is not None and (request.get('operation') not in ('health-rest', 'mana-rest', 'player-rest') or
            not isinstance(rest_input, dict) or set(rest_input) != {'kind', 'afterAdvances'} or
            rest_input['kind'] not in ('keyboard', 'mouse') or type(rest_input['afterAdvances']) is not int or
            rest_input['afterAdvances'] < 1):
        raise ValueError('Pending rest input requires keyboard/mouse and a positive advance count')
    rest_polls = [0]
    if 'paintContext' in request and request.get('operation','turn') not in PAINT_CONTEXT_OPERATIONS:
        raise ValueError('paintContext is supported only by declared Session/LevelWorld command operations')
    if request.get('operation') == 'construct-dungeon':
        return construct_development_dungeon(request)
    fixed_room_context = None
    if request.get('operation') == 'fixed-room-populate':
        inputs = request.get('input', {})
        descriptor, room = inputs.get('descriptor'), inputs.get('room')
        if (set(inputs) != {'descriptor', 'room'} or not isinstance(descriptor, str) or len(descriptor) != 54 or
                not isinstance(room, list) or len(room) != 4 or any(type(value) is not int for value in room) or
                not (0 <= room[0] < room[0] + room[2] <= 64 and 0 <= room[1] < room[1] + room[3] <= 64)):
            raise ValueError('Fixed room requires one27-byte descriptor and bounded left/top/width/height')
        descriptor = bytes.fromhex(descriptor)
        if any(descriptor[14:]):
            raise ValueError('Fixed-room component currently declares item-only descriptors')
        fixed_room_context = dict(descriptor=descriptor, room=room, placementCalls=[])
    identification_context = None
    if request.get('operation')=='merchant-identify':
        identification_context=merchant_identification_context(request['state'],request['input'])
        request=dict(request,state=apply_inventory_transfer_context(request['state'],identification_context['before']))
    transfer_context = None
    if request.get('operation') == 'inventory-transfer':
        # Resolve native window context ONCE from original ownership. This same
        # stdlib-only boundary is used by the public comparison projection.
        transfer_context = inventory_transfer_context(request['state'], request['input'])
        request = dict(request, state=apply_inventory_transfer_context(request['state'], transfer_context['before']))
    if request.get('operation')=='item-drop':
        drop_context=item_drop_context(request['state'],request['input'])
        request=dict(request,state=apply_inventory_transfer_context(request['state'],drop_context['before']))
    disarm_cursor = request.get("input", {}).get("cursor") if request.get("operation") in ("player-disarm","player-examine") else None
    # Native0bf2 leaves a valid current cursor in place without SETCURSORPOS.
    disarm_default = None if disarm_cursor is None else list(disarm_cursor)
    examine_beeps = []
    cursor_host_calls = []
    cursor_lifecycle_calls = []
    cursor_projection_entries = 0
    cursor_placement_entries = 0
    menu_cursor=request.get('input',{}).get('menuCursor')
    if menu_cursor is not None:
        if (request.get('operation')!='spell-immediate' or request['input'].get('wholeInput') is not True or
                request['input'].get('index') not in (2,3,6,7,13,15,16,23,24,28,29,31,33,34,35) or
                not isinstance(menu_cursor,dict) or set(menu_cursor)!={'screenPoint','clientOrigin'} or
                any(not isinstance(menu_cursor[key],list) or len(menu_cursor[key])!=2 or
                    any(type(value)is not int or not -32768<=value<=32767 for value in menu_cursor[key])
                    for key in ('screenPoint','clientOrigin'))):
            raise ValueError('Menu cursor requires whole target-spell input and signed16 screenPoint/clientOrigin pairs')
    cursor_screen_point = list(menu_cursor['screenPoint']) if menu_cursor is not None else list(request['input']['screenPoint']) if request.get('operation')=='cursor-command' else None
    cursor_client_origin = menu_cursor['clientOrigin'] if menu_cursor is not None else request.get('input',{}).get('clientOrigin')
    cursor_preparation_events=[]
    cursor_input_events=[dict(kind='menu-gesture',screenPoint=cursor_screen_point.copy())] if menu_cursor is not None else []
    cursor_projection = None
    magic_arrow_target = None
    magic_arrow_prompts = []
    whole_use_prompt_indices = []
    whole_use_window_text = []
    if request.get('operation') in ('spell-magic-arrow', 'spell-sleep-monster', 'spell-slow-monster', 'spell-haste-monster', 'spell-fireball', 'spell-ball-lightning', 'spell-cold-ball', 'spell-teleport-away', 'spell-clone-monster', 'spell-transmogrify'):
        inputs = request['input']
        target = inputs.get('target')
        if (not isinstance(target, list) or len(target) != 2 or
                any(type(value) is not int or not 0 <= value < 64 for value in target) or
                set(inputs) - {'target', 'animationClockCentiseconds', 'localDateTime', 'proceed', 'realTimeAnimation'}):
            raise ValueError('Magic Arrow requires an in-map target and optional pinned clock inputs')
        magic_arrow_target = target
    if request.get('operation') in ('item-use', 'item-use-selection', 'item-use-command') and 'target' in request['input']:
        magic_arrow_target = request['input']['target']
    if request.get('operation') == 'spell-immediate' and request['input'].get('targetStage') == 'resolve':
        target=request['input'].get('target')
        if not isinstance(target,list) or len(target)!=2 or any(type(value)is not int or not 0<=value<64 for value in target):
            raise ValueError('Spell target resolution requires an in-map target pair')
        magic_arrow_target=target
    env = runpy.run_path(str(Path(__file__).with_name('native_episode_one.py')))
    cpu, segments = env['cpu'], env['segments']
    machine = env['hook'].__globals__
    item_story_host=request.get('operation')=='item-use-command' and request['input'].get('storyWindowHost',False)
    movement_story_host=request.get('operation')=='queued-movement' and request['input'].get('storyWindowHost',False)
    caller_story_host=item_story_host or movement_story_host
    if 'storyActions' in request['input'] and (not movement_story_host or not isinstance(request['input']['storyActions'],list)):
        raise ValueError('storyActions requires queued-movement with storyWindowHost true and an actions array')
    if 'storyWindowHost' in request['input'] and (request.get('operation') not in ('item-use-command','queued-movement') or type(request['input']['storyWindowHost'])is not bool):
        raise ValueError('storyWindowHost is an explicit boolean for item-use-command or queued-movement only')
    review_resources={}
    if request.get('operation') in ('review-story-command','story-text-command') or caller_story_host:
        binary=env['source'];ne=struct.unpack_from('<I',binary,60)[0]
        table=ne+struct.unpack_from('<H',binary,ne+36)[0]
        stop=ne+struct.unpack_from('<H',binary,ne+38)[0]
        shift=struct.unpack_from('<H',binary,table)[0];cursor=table+2
        while cursor<stop:
            kind,count=struct.unpack_from('<2H',binary,cursor)
            if kind==0:break
            cursor+=8
            for _ in range(count):
                sector,blocks,flags,name,handle,usage=struct.unpack_from('<6H',binary,cursor);cursor+=12
                if kind==0x8104 and 0x8001<=name<=0x800f:
                    review_resources[name-0x8000]=binary[sector<<shift:(sector+blocks)<<shift]
        if set(review_resources)!=set(range(1,16)):
            raise RuntimeError('Original Episode I story resource table lacks a page')
    constructing_fixed=request.get('operation')=='construct-fixed-state'
    if constructing_fixed:
        inputs=request['input'];required={'attributes','difficulty','seed','area','entry','localDateTime'}
        attributes=inputs.get('attributes');difficulty=inputs.get('difficulty');seed=inputs.get('seed')
        if (set(inputs)-{'startupInventory','startingSpell','activateInput'}!=required or type(inputs.get('startupInventory',False))is not bool or not isinstance(attributes,list) or len(attributes)!=4 or
                any(type(value)is not int or not 20<=value<=72 for value in attributes) or not 130<=sum(attributes)<=230 or
                type(difficulty)is not int or not 0<=difficulty<=3 or type(seed)is not int or not 0<=seed<=0xffffffff or
                type(inputs.get('area'))is not int or inputs['area'] not in (0,1,2,7,8,9,21) or
                type(inputs.get('entry'))is not int or not 0<=inputs['entry']<=5 or type(inputs.get('localDateTime'))is not str):
            raise ValueError('Fixed construction requires valid explicit attributes, difficulty, seed, fixed area, entry and clock')
        if type(inputs.get('activateInput',False))is not bool or inputs.get('activateInput') and 'startingSpell' not in inputs:
            raise ValueError('Input activation requires an explicit original starting spell dialog')
        if 'startingSpell' in inputs and (not inputs.get('startupInventory') or type(inputs['startingSpell'])is not int or not 0<=inputs['startingSpell']<36):
            raise ValueError('Starting spell requires funded startup and a shipped spell index')
        if datetime.fromisoformat(inputs['localDateTime'].replace('Z','+00:00')).utcoffset() is None:
            raise ValueError('Fixed construction requires an explicit clock offset')
        initial=bytearray(65536);initial[:len(segments[31]['original'])]=segments[31]['original']
        initial[0x4cec:0x4cf0]=bytes(attributes);struct.pack_into('<H',initial,0x4dea,0)
        struct.pack_into('<H',initial,0x4c60,difficulty);struct.pack_into('<I',initial,0x4eb2,seed)
        request=dict(request,state=dict(data=initial.hex(),records={},nextHandle=0x6000))
    data = bytes.fromhex(request['state']['data'])
    if len(data) != 65536:
        raise ValueError('Expected a complete 64K data segment')
    cpu.mem_write(0xd0000, data)
    records = {int(h): bytes.fromhex(raw) for h, raw in request['state']['records'].items()}
    if len(records) != len(request['state']['records']):
        raise ValueError('Duplicate normalized record handles')
    next_handle = request['state']['nextHandle']
    if type(next_handle) is not int or not 0x6000 <= next_handle <= 0xfffe or next_handle & 1 or next_handle < max(records, default=0x5ffe) + 2:
        raise ValueError('Next handle must be aligned and above retained records')
    machine['next_handle'] = next_handle
    heap = machine['heap']
    global_segments = (0xe000, 0xc000, 0xb000, 0xa000, 0x9000)
    global_pointer_next = {segment: 0x1000 for segment in global_segments}
    level_caches = request['state'].get('levelCaches', {'memory': {}, 'disk': {}})
    global_handle_next = level_caches.get('nextCacheHandle', 0x4000)
    global_blocks = {}
    disk_files = {f'CW{int(token):04X}.TMP': bytes.fromhex(raw)
                  for token, raw in level_caches.get('disk', {}).items()}
    next_disk_cache=level_caches.get('nextDiskCacheToken',1)
    if type(next_disk_cache)is not int or not 1<=next_disk_cache<=65535:raise ValueError('Invalid temporary cache token cursor')
    disk_fds = {}
    disk_positions = {}
    cache_file_operations = []
    cache_write_limit = request.get('input', {}).get('cacheWriteFailureAfterBytes')
    if cache_write_limit is not None and (type(cache_write_limit) is not int or cache_write_limit < 0):
        raise ValueError('cacheWriteFailureAfterBytes must be a nonnegative integer')
    cache_write_bytes = 0
    fail_initial_cache_allocation = request.get('input', {}).get('failInitialCacheAllocation', False)
    if type(fail_initial_cache_allocation) is not bool:
        raise ValueError('failInitialCacheAllocation must be Boolean')

    def reserve_global(size):
        if size < 0:
            raise NotImplementedError('Win16 global-cache arena is exhausted')
        for segment in global_segments:
            pointer = global_pointer_next[segment]
            if pointer + size <= 0x10000:
                global_pointer_next[segment] = (pointer + size + 1) & ~1
                return segment, pointer
        raise NotImplementedError('Win16 global-cache arena is exhausted')

    def restore_global(handle, raw):
        segment, pointer = reserve_global(len(raw))
        global_blocks[handle] = [segment, pointer, len(raw), 0]
        cpu.mem_write((segment << 4) + pointer, raw)

    for kind, base in (('memory', 0x3d8c), ('disk', 0x3d8e)):
        for key, encoded in level_caches.get(kind, {}).items():
            if kind == 'memory':
                index = int(key)
                handle = struct.unpack('<H', data[base + index * 36:base + index * 36 + 2])[0]
            else:
                handle = int(key)
                index = next((level for level in range(22)
                              if struct.unpack('<H', data[base + level * 36:base + level * 36 + 2])[0] == handle), None)
            if not handle or index is None:
                raise ValueError(f'{kind} level-cache payload has no native handle/token reference: {key}')
            if kind == 'memory':
                restore_global(handle, bytes.fromhex(encoded))

    def reserve(size, handle=None):
        # Reclaim dead handle slots below this step's cursor; new handles cannot reach them.
        pointer = 0x6000
        occupied = [(entry, 2) for entry in records]
        occupied.extend((entry, 2) for entry in heap)
        occupied.extend(value for entry, value in heap.items() if entry != handle)
        if handle is not None:
            occupied.append((handle, 2))
        for start, length in sorted(occupied):
            if pointer + size <= start:
                break
            pointer = max(pointer, (start + length + 1) & ~1)
        if pointer + size <= min(next_handle, 0xdc00):
            return pointer
        # Keep local payloads ahead of current handles with room for same-step allocations.
        pointer = max(0x7000, machine['next_handle'] + 0x1000)
        for start, length in sorted(value for entry, value in heap.items() if entry != handle):
            if pointer + size <= start:
                break
            pointer = max(pointer, (start + length + 1) & ~1)
        if pointer + size > 0xdc00:
            raise NotImplementedError('Logical heap exceeds the harness local-memory arena')
        return pointer

    def write_handle_entry(handle, pointer):
        if any(start < handle + 2 and handle < start + length for start, length in heap.values()):
            raise NotImplementedError('Native local heap exhausted its handle-table separation')
        cpu.mem_write(0xd0000 + handle, struct.pack('<H', pointer))

    def allocate_handle():
        # Original Win16 local heaps reuse freed offsets. Keep the monotonic cursor for
        # evidence compatibility, then reuse the lowest free two-byte handle slot at the cap.
        cursor = machine['next_handle']
        if cursor + 2 <= 0xdc00:
            machine['next_handle'] = cursor + 2
            return cursor
        for handle in range(0x6000, 0xdc00, 2):
            if handle in heap:
                continue
            if any(start < handle + 2 and handle < start + length for start, length in heap.values()):
                continue
            return handle
        raise NotImplementedError('Logical heap exceeds the harness local-memory arena')

    for handle, raw in sorted(records.items()):
        if handle < 0x6000 or handle & 1:
            raise ValueError('Expected aligned logical local handles')
        pointer = reserve(len(raw), handle)
        heap[handle] = (pointer, len(raw))
        write_handle_entry(handle, pointer)
        if raw:
            cpu.mem_write(0xd0000 + pointer, raw)
    draws, messages, story_pages = [], [], []
    trace_level_entry_clock = request.get('traceLevelEntryClock', False)
    if type(trace_level_entry_clock) is not bool:
        raise ValueError('Level-entry clock tracing must be boolean')
    level_entry_stack_words = request.get('levelEntryStackWords')
    if level_entry_stack_words is not None and (request.get('operation') != 'level-enter' or
            not isinstance(level_entry_stack_words, list) or len(level_entry_stack_words) != 2 or
            any(type(word) is not int or not 0 <= word <= 0xffff for word in level_entry_stack_words)):
        raise ValueError('Level-entry stack words require two unsigned words on the direct level-enter oracle')
    if level_entry_stack_words is not None:
        initial = bytes.fromhex(request['state']['data'])
        destination = request['input'].get('level')
        if (type(destination) is not int or not 0 <= destination <= 21 or
                struct.unpack_from('<H', initial, 0x486)[0] == 0 or
                struct.unpack_from('<H', initial, 0x3d86 + destination * 36)[0] != 2):
            raise ValueError('Synthetic level-entry stack words apply only to procedural regeneration')
    level_entry_clocks = []
    level_entry_stack = []
    level_entry_stack_writes = []
    level_entry_stack_target = None
    special_modals = []
    observe_special_modal = request.get('observeSpecialModal', False)
    if type(observe_special_modal) is not bool or observe_special_modal and request.get('operation','turn') != 'queued-movement':
        raise ValueError('Special modal observation requires queued-movement and a boolean flag')
    posted_messages = []
    # Virtual object-list window words used only by original1020:0ed0 hit testing
    # and scroll/caption presentation. Gameplay container handles remain in DS.
    sale_window_words = {(2, 0): 0, (3, 0): 1}
    object_list_target_window = 3
    inventory_target_slot = None
    allocation_trace = [] if request.get('traceLocalAllocations') or request.get('operation') in ('terminal-cleanup','terminal-phase','terminal-complete','terminal-window') else None
    queue_allocation_outcomes=request.get('scheduledQueueAllocationOutcomes')
    if queue_allocation_outcomes is not None:
        if not isinstance(queue_allocation_outcomes,list) or any(type(x)is not bool for x in queue_allocation_outcomes):raise ValueError('Invalid scheduled queue allocation outcomes')
        queue_allocation_outcomes=list(queue_allocation_outcomes)
    queue_allocation_return=None

    scripted_spell_choices = request.get('input', {}).get('spellChoices', [])
    if not isinstance(scripted_spell_choices, list) or any(type(choice) is not int or not 0 <= choice < 36 for choice in scripted_spell_choices):
        raise ValueError('Scripted spell choices must be valid spell indices')
    observe_spell_choice=request.get('operation','turn') in ('player-rest','mana-rest','player-search','queued-movement','trap-trigger','player-wait','turn','level-enter','player-expiry','player-disarm','player-examine','player-run','item-use-command','fountain-drink','spell-immediate')
    native_spell_choices = []
    timed_selector_caller = request.get('operation', 'turn') in ('turn', 'player-wait', 'player-expiry', 'level-enter', 'queued-movement', 'player-run', 'player-rest', 'mana-rest', 'player-search', 'player-disarm')
    timed_selector_decision_indices = {15:0, 25:0}
    selector_dialog = None
    selector_questions=[]
    identify_selectors = []
    remove_curse_selectors = []
    pending_spell_choice = None
    starting_dialog=dict(entries=[],ended=False,handle=0x7600) if constructing_fixed and 'startingSpell' in request['input'] else None
    pending_entry_ack = None
    update_window_calls = 0
    visibility_calls = refresh_calls = invalidation_calls = status_calls = sound_calls = drawing_calls = 0
    pending_random = []
    trace_rng_call_sites = request.get('traceRngCallSites', False)
    animation_clock_calls = animation_pixel_calls = presentation_wait_skips = 0
    effect_dispatches = []
    clock_samples = request.get('input', {}).get('animationClockCentiseconds')
    if clock_samples is not None and (not clock_samples or any(type(value) is not int or not 0 <= value < 8640000 for value in clock_samples)):
        raise ValueError('Animation clock samples must be DOS centiseconds within one day')
    clock_index = 0
    original_hook = env['hook']
    ret = env['ret']
    if 'menuContext' in request and (not isinstance(request['menuContext'], dict) or request['menuContext']):
        raise ValueError('Menu context declares the existing successful USER menu host with an empty object')
    use_menus = Win16MenuRegistry() if 'menuContext' in request or request.get('operation') in ('item-use-command', 'free-hand', 'spell-menu-command') or constructing_fixed and request['input'].get('startupInventory',False) else None
    inventory_windows = (Win16InventoryWindows(data,request['inventoryWindowContext'],creating=constructing_fixed and request['input'].get('startupInventory',False))
        if 'inventoryWindowContext' in request else None)
    church_dialog = {'context':None,'enabled':{},'ended':False,'confirmationPending':False,
                     'confirmationIndex':0,'selector':None,'selectionIndex':0,'selectors':[]} if request.get('operation') in ('queued-movement','church-visit') else None
    purchase_dialog=dict(pending=False,answered=False,text=None,price=None,reachedUiTail=False,sourceCount=None) if request.get('operation')=='merchant-buy' else None
    identification_dialog=dict(pending=False,answered=False,text=None,fee=None) if request.get('operation')=='merchant-identify' else None
    quantity_dialog=dict(context=None,core=False,started=False,ended=False,result=None,removeOriginal=False,text='',defaultText=None,callback=False) if request.get('operation') in ('inventory-transfer','merchant-sale','merchant-buy','merchant-identify','item-drop','quantity-select') else None
    name_dialog=dict(context=None,started=False,ended=False,result=None,text='',defaultText=None,selectedHandle=0,callback=False) if request.get('operation')=='item-name-command' else None
    options_dialog=dict(controls={},initial={},ended=False,showCalls=[],activeCallback=False) if request.get('operation')=='gameplay-options-command' else None
    character_dialog=dict(context=None,started=False,callback=False,ended=False,result=None,texts={},bars={},ranges={},checks={0xe0:0},icons=[],iconRequests=[],attributesContext=None,attributes=None,attributesEnded=False) if request.get('operation')=='character-details-command' else None
    spell_menu_dialog=dict(context=None,callback=False,ended=False,lists={0x439:[],0x43a:[]},selection={0x439:-1,0x43a:-1}) if request.get('operation')=='spell-menu-command' else None
    if spell_menu_dialog is not None:
        # Declared before USER menus: original1e5c owns every replacement/insert/delete.
        roots={struct.unpack_from('<H',data,0x3d26)[0],struct.unpack_from('<H',data,0x4eb0)[0]}
        popup=use_menus.create()
        while popup in roots:popup=use_menus.create()
        use_menus.menus[popup]=[dict(id=0x95+i,popup=False,flags=0,text='') for i in range(struct.unpack_from('<H',data,0x81a)[0])]+[dict(id=0x6a,popup=False,flags=0,text='')]
        for root in roots:
            use_menus.menus[root]=[dict(id=0x71+i,popup=False,flags=0,text='') for i in range(6)]
            use_menus.menus[root][4]=dict(id=popup,popup=True,flags=0,text='')
        spell_menu_dialog['popup']=popup
    review_dialog=dict(entries=[],selection=-1,open=True,activeCallback=False,textWindows=[],mainEnabled=True,callerContext=None,
                       resourceLoads=[],resourceOutcomes=[],paintCalls=[],posted=[],actions=[],windowWords={},buttons={},pendingSaveAs=False,modalOwners=[]) if request.get('operation') in ('review-story-command','story-text-command') or caller_story_host else None
    def item_story_owner():
        return next((window['handle'] for window in reversed(review_dialog['textWindows']) if window['alive']),1) if caller_story_host else 1

    main_paint_context=None;main_region=None;main_painting=False;main_paints=[];main_formatters=[];formatter_return=None
    if request.get('operation')=='terminal-window':
        main_paint_context=request.get('mainPaintContext')
        fields={'clientRect','dirtyRects','beginPaintSuccess','paintDC','localDateTime'}
        if not isinstance(main_paint_context,dict) or set(main_paint_context)!=fields:raise ValueError('Terminal window requires explicit mainPaintContext')
        if type(main_paint_context['beginPaintSuccess']) is not bool or type(main_paint_context['paintDC']) is not int or not 0<=main_paint_context['paintDC']<=65535:raise ValueError('Invalid main paint resource context')
        stamp=datetime.fromisoformat(main_paint_context['localDateTime'].replace('Z','+00:00'))
        if stamp.utcoffset() is None:raise ValueError('Main paint DOS date requires explicit UTC offset')
        if not struct.unpack_from('<H',data,0x4eae)[0]:raise ValueError('Terminal window requires nonzero main HWND')
        if data[0x4eb6] not in (4,5,6):raise ValueError('Terminal WM_PAINT supports phases4,5,6')
        if main_paint_context['beginPaintSuccess'] and (not main_paint_context['paintDC'] or not struct.unpack_from('<H',data,0x413c)[0] or not struct.unpack_from('<H',data,0x413e)[0] or struct.unpack_from('<HH',data,0x4140)!=(0,0)):raise ValueError('Main paint requires initialized cached DCs and idle slots')
        main_region=Win16PaintRegion({k:main_paint_context[k] for k in ('clientRect','dirtyRects')})
        main_region.regions(struct.unpack_from('<H',data,0x4eae)[0])
    factory_attachment=None
    is_sort_operation=request.get("operation") in ("sort-pack","sort-pack-command")
    sort_invalidations=[] if is_sort_operation else None
    score_environment=None
    if request.get('operation') in ('score-update','terminal-complete','terminal-window'):
        inputs=request['input']
        allowed={'scoreFile','readOpenSuccess','writeOpenSuccess'}|({'highScoreCreateSuccess','highScoreActions'} if request.get('operation') in ('terminal-complete','terminal-window') else set())
        if set(inputs)-allowed or 'scoreFile' not in inputs or any(type(inputs.get(key,True)) is not bool for key in ('readOpenSuccess','writeOpenSuccess')):
            raise ValueError('Score update requires scoreFile null/hex and optional boolean readOpenSuccess/writeOpenSuccess')
        encoded=inputs['scoreFile']
        if encoded is not None and not isinstance(encoded,str):raise ValueError('scoreFile must be null or hex bytes')
        contents=None if encoded is None else bytes.fromhex(encoded)
        score_environment=dict(contents=contents,position=0,stream=None,operations=[],moduleFilename=r'C:\COTW\CASTLE1.EXE',readOpenSuccess=inputs.get('readOpenSuccess',True),writeOpenSuccess=inputs.get('writeOpenSuccess',True))
    score_window=None;score_context=None;score_button_procedures={};score_creating=False;score_callbacks=[];score_window_calls=[];score_callback_active=False
    score_posted=[];score_painting=False;score_paints=[];score_region=None;score_paint_context=None
    if request.get('operation') in ('terminal-complete','terminal-window'):
        if type(request['input'].get('highScoreCreateSuccess')) is not bool:raise ValueError('Terminal complete requires explicit highScoreCreateSuccess')
        score_context=request.get('highScoreWindowContext')
        if request['input']['highScoreCreateSuccess']:
            if struct.unpack_from('<H',data,0x4cc0)[0]==0:raise ValueError('Successful score creation requires declared nonzero owner HWND4cc0')
            fields={'handle','doneHandle','resetHandle','originalButtonProcedure','procedureInstance'}
            if not isinstance(score_context,dict) or set(score_context)!=fields:raise ValueError('Successful score creation requires declared highScoreWindowContext')
            if any(type(score_context[k]) is not int or not 0<score_context[k]<=65535 for k in ('handle','doneHandle','resetHandle')) or len({score_context[k] for k in ('handle','doneHandle','resetHandle')})!=3:
                raise ValueError('Score HWND identities must be distinct nonzero uint16 values')
            if any(type(score_context[k]) is not int or not 0<score_context[k]<=0xffffffff for k in ('originalButtonProcedure','procedureInstance')):raise ValueError('Score procedures require declared nonzero uint32 identities')
        actions=request['input'].get('highScoreActions',[])
        if not isinstance(actions,list) or any(type(action) is not str or action not in ('paint','reset','done','close','dispatch-posted') for action in actions):raise ValueError('Invalid highScoreActions')
        if 'paint' in actions:
            score_paint_context=request.get('highScorePaintContext')
            if not isinstance(score_paint_context,dict) or set(score_paint_context)!={'clientRect','dirtyRects','paintDC','beginPaintSuccess'}:raise ValueError('Paint action requires explicit highScorePaintContext')
            if type(score_paint_context['beginPaintSuccess']) is not bool or type(score_paint_context['paintDC']) is not int or not 0<=score_paint_context['paintDC']<=65535:raise ValueError('Invalid score paint resource context')
            if score_paint_context['beginPaintSuccess'] and (not score_paint_context['paintDC'] or not struct.unpack_from('<H',data,0x413c)[0] or not struct.unpack_from('<H',data,0x413e)[0] or struct.unpack_from('<HH',data,0x4140)!=(0,0)):raise ValueError('Score paint requires declared initialized cached DCs and idle slots')
            score_region=Win16PaintRegion({key:score_paint_context[key] for key in ('clientRect','dirtyRects')})
            if score_context is not None:score_region.regions(score_context['handle'])
        score_window=dict(attempted=False,open=False,owner=struct.unpack_from('<H',data,0x4cc0)[0],ownerEnabled=True,handle=0,buttons=[])
    terminal_host_calls=[];terminal_raw_host_calls=[];terminal_menu_owners={};terminal_menu_return=None
    terminal_host_apis={}
    if request.get('operation') in ('terminal-phase','terminal-complete','terminal-window'):
        import xml.etree.ElementTree as ET
        names={'GETMENU':('GetMenu',1),'ENABLEMENUITEM':('EnableMenuItemForWindow',3),
            'ENABLEWINDOW':('EnableWindow',2),'DRAWMENUBAR':('DrawMenuBar',1),
            'SETSCROLLRANGE':('SetScrollRange',5),'INVALIDATERECT':('InvalidateRect',4)}
        if machine['user_exports'] is None:
            machine['user_exports']={int(item.attrib['ORDINAL']):item.attrib['NAME'] for item in ET.parse('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16/user.exports').getroot()}
        for ordinal,name in machine['user_exports'].items():
            if name in names:terminal_host_apis[(3,ordinal)]=names[name]
    destroyed_icons=[]
    window_callback_frames=[]
    window_callback_results=[]
    cpu.hook_del(env['hook_handle'])

    def word(offset):
        return struct.unpack('<H', cpu.mem_read(0xd0000 + offset, 2))[0]

    paint = (Win16PaintRegion(request['paintContext'])
             if 'paintContext' in request else None)
    paint_frames = []
    paint_seen_sites = []
    if paint is not None and request.get('operation','turn') != 'normal-paint' and word(0x4eae) == 0:
        raise ValueError('Actual command paint requires a nonzero declared main window (DS4eae); UpdateWindow(NULL) cannot dispatch WM_PAINT')
    if paint is not None:
        paint.regions(word(0x4eae))  # Declared initial dirtiness exists even without any API call.

    def start_paint(hwnd):
        # Actual03aa(mode0,HWND), preserving the suspended USER124 far frame.
        # Reuse unique trampoline slots: never overwrite translated live code.
        used = env.setdefault('inventory_callback_slots', 0)
        offset = 0xc000 + used*256
        if offset >= 0xf000: raise NotImplementedError('Paint callback trampoline capacity exceeded')
        env['inventory_callback_slots'] = used+1
        code = bytearray(b'\x55\x8b\xec\x53\x51\x52\x56\x57\x1e\x06')
        code += b'\x68'+struct.pack('<H', hwnd)+b'\x6a\x00\x9a'+struct.pack('<HH', 0x3aa, segments[20]['address']>>4)
        finish = 0xf0000+offset+len(code)
        code += b'\x07\x1f\x5f\x5e\x5a\x59\x5b\x5d\xb8\x01\x00\xca\x02\x00'
        cpu.mem_write(0xf0000+offset, bytes(code))
        event = dict(hwnd=hwnd, dirtyRect=paint.bounds(hwnd), viewport=[word(0x3d84), word(0x4be8)], mode=0)
        paint.events.append(event)
        paint_frames.append(dict(finish=finish, event=event))
        cpu.reg_write(UC_X86_REG_CS, 0xf000); cpu.reg_write(UC_X86_REG_IP, offset)

    def start_window_callbacks(action):
        # Preserve the suspended USER far-return frame. env.call is intentionally
        # NOT used: it resetsSP/BP and would corrupt the original0f06 caller.
        # Do not rewrite an already executed code slot: Unicorn may retain its
        # translated block, which would replay an earlier HWND on later destroys.
        used=env.setdefault('inventory_callback_slots',0)
        offset=0xc000+used*256
        if offset>=0xf000:raise NotImplementedError('Inventory callback trampoline code capacity exceeded')
        env['inventory_callback_slots']=used+1
        code=bytearray(b'\x55\x8b\xec\x53\x51\x52\x56\x57\x1e\x06')
        for handle,message in action['callbacks']:
            code += b'\x68'+struct.pack('<H',handle)+b'\x68'+struct.pack('<H',message)+b'\x6a\x00'*3
            message_args=action.get('messageArgs',{}).get((handle,message),action.get('messageArgs',{}).get(handle))
            if message_args is not None:
                low,high,param=message_args
                code[-6:]=b''.join(b'\x68'+struct.pack('<H',value) for value in (param,high,low))
            target=action.get('procedureTargets',{}).get(handle)
            entry,segment=(target if target is not None else (0,3 if handle==inventory_windows.parent else 4))
            code += b'\x9a'+struct.pack('<HH',entry,segments[segment]['address']>>4)
        finish=0xf0000+offset+len(code)
        code += b'\x07\x1f\x5f\x5e\x5a\x59\x5b\x5d\xb8'+struct.pack('<H',action['result']&65535)+b'\xca'+struct.pack('<H',action['purge'])
        if len(code)>256:raise ValueError('Inventory callback trampoline exceeds its bounded code slot')
        cpu.mem_write(0xf0000+offset,bytes(code))
        window_callback_frames.append(dict(finish=finish,action=action))
        cpu.reg_write(UC_X86_REG_CS,0xf000);cpu.reg_write(UC_X86_REG_IP,offset)

    def item_selection_index(handle):
        player = word(0x4dea)
        player_pointer, _ = heap[player]
        bag = struct.unpack('<H', cpu.mem_read(0xd0000 + player_pointer + 43 + 13 * 5, 2))[0]
        bag_pointer, _ = heap[bag]
        count = struct.unpack('<H', cpu.mem_read(0xd0000 + bag_pointer + 36, 2))[0]
        for slot in range(count):
            item = struct.unpack('<H', cpu.mem_read(0xd0000 + bag_pointer + 43 + slot * 5, 2))[0]
            if item == handle:
                return player_pointer, bag, 15 + slot
        raise ValueError('Item-use handle must name a direct item in the player bag')

    def allocation_caller():
        ss = cpu.reg_read(UC_X86_REG_SS) << 4
        bp = cpu.reg_read(UC_X86_REG_BP)
        callers = []
        for _ in range(4):
            saved_bp, ip, cs = struct.unpack('<3H', cpu.mem_read(ss + bp, 6))
            callers.append(f'{cs:04x}:{ip:04x}')
            if saved_bp <= bp or saved_bp > 0xfff0: break
            bp = saved_bp
        return callers

    clock_text = main_paint_context['localDateTime'] if main_paint_context is not None else request.get('input', {}).get('localDateTime', '1993-08-07T14:22:09+00:00')
    local_now = datetime.fromisoformat(clock_text.replace('Z', '+00:00')).astimezone(timezone.utc)

    def set_clock_result(function):
        if function == 0x2a:
            cpu.reg_write(UC_X86_REG_CX, local_now.year)
            cpu.reg_write(UC_X86_REG_DX, (local_now.month << 8) | local_now.day)
            cpu.reg_write(UC_X86_REG_AX, (local_now.weekday() + 1) % 7)
        elif function == 0x2c:
            cpu.reg_write(UC_X86_REG_CX, (local_now.hour << 8) | local_now.minute)
            cpu.reg_write(UC_X86_REG_DX, (local_now.second << 8) | (local_now.microsecond // 10000))
        else:
            raise NotImplementedError(f'Unrecovered DOS clock function {function:#04x}')

    def interrupt(cpu, number, user):
        if number != 0x21:
            raise NotImplementedError(f'Unrecovered native interrupt {number:#04x} at runtime {cpu.reg_read(UC_X86_REG_CS):04x}:{cpu.reg_read(UC_X86_REG_IP):04x}')
        ax = cpu.reg_read(UC_X86_REG_AX)
        if ax >> 8 == 0x41:
            address = (cpu.reg_read(UC_X86_REG_DS) << 4) + cpu.reg_read(UC_X86_REG_DX)
            path = bytes(cpu.mem_read(address, 32)).split(b'\0')[0].decode('ascii').upper()
            if len(path) != 10 or not path.startswith('CW') or not path.endswith('.TMP') or any(c not in '0123456789ABCDEF' for c in path[2:6]):
                raise NotImplementedError('DOS delete outside the virtual level cache')
            flags = cpu.reg_read(UC_X86_REG_EFLAGS)
            if path in disk_files:
                cache_file_operations.append(dict(operation='delete', path=path, bytes=len(disk_files[path])))
                del disk_files[path]
                cpu.reg_write(UC_X86_REG_AX, 0); cpu.reg_write(UC_X86_REG_EFLAGS, flags & ~1)
            else:
                cache_file_operations.append(dict(operation='delete-missing', path=path))
                cpu.reg_write(UC_X86_REG_AX, 2); cpu.reg_write(UC_X86_REG_EFLAGS, flags | 1)
            return
        if ax >> 8 == 0x42:
            fd = cpu.reg_read(UC_X86_REG_BX)
            if fd not in disk_fds: raise NotImplementedError('DOS seek outside the virtual level cache')
            offset = (cpu.reg_read(UC_X86_REG_CX) << 16) | cpu.reg_read(UC_X86_REG_DX)
            if offset & 0x80000000: offset -= 0x100000000
            origin = ax & 0xff
            if origin not in (0, 1, 2): raise ValueError('Invalid DOS seek origin')
            base = 0 if origin == 0 else disk_positions.get(fd, 0) if origin == 1 else len(disk_files[disk_fds[fd]])
            target = base + offset
            flags = cpu.reg_read(UC_X86_REG_EFLAGS)
            if target < 0 or target > 0xffffffff:
                cpu.reg_write(UC_X86_REG_AX, 1); cpu.reg_write(UC_X86_REG_EFLAGS, flags | 1)
            else:
                disk_positions[fd] = target
                cpu.reg_write(UC_X86_REG_AX, target & 0xffff); cpu.reg_write(UC_X86_REG_DX, target >> 16)
                cpu.reg_write(UC_X86_REG_EFLAGS, flags & ~1)
            return
        set_clock_result(cpu.reg_read(UC_X86_REG_AX) >> 8)

    cpu.hook_add(UC_HOOK_INTR, interrupt)

    def random_state():
        return struct.unpack('<I', cpu.mem_read(0xd4eb2, 4))[0]

    def append_random_draw(before, bound, address):
        draw = dict(before=before, bound=bound, after=random_state(), value=cpu.reg_read(UC_X86_REG_AX))
        if trace_rng_call_sites:
            segment = next((index for index, item in enumerate(segments)
                            if item['address'] <= address < item['address'] + len(item['original'])), None)
            draw['site'] = (f'{segment:02x}:{address - segments[segment]["address"]:04x}'
                            if segment is not None else f'linear:{address:05x}')
        draws.append(draw)

    def snapshot_state():
        output_data = bytes(cpu.mem_read(0xd0000, 65536))
        cache_output = {'memory': {}, 'disk': {}}
        for index in range(22):
            memory_handle, disk_token = struct.unpack_from('<2H', output_data, 0x3d8c + index * 36)
            if memory_handle in global_blocks:
                segment, pointer, size, _locks = global_blocks[memory_handle]
                cache_output['memory'][str(index)] = bytes(cpu.mem_read((segment << 4) + pointer, size)).hex()
            path = f'CW{disk_token:04X}.TMP'
            if disk_token and path in disk_files:
                cache_output['disk'][str(disk_token)] = disk_files[path].hex()
        if cache_output['memory'] or cache_output['disk'] or global_handle_next != 0x4000 or next_disk_cache != 1:
            cache_output.update(nextCacheHandle=global_handle_next, nextDiskCacheToken=next_disk_cache)
        return dict(data=output_data.hex(),
                      records={str(h): bytes(cpu.mem_read(0xd0000+p, n)).hex() for h, (p, n) in sorted(heap.items())},
                      nextHandle=machine['next_handle'], levelCaches=cache_output)

    def hook(cpu, address, size, user):
        nonlocal level_entry_stack_target
        if trace_level_entry_clock and address in (segments[11]['address'] + 0x1dba, segments[10]['address'] + 0x0494):
            sp = cpu.reg_read(UC_X86_REG_SP)
            stack = cpu.reg_read(UC_X86_REG_SS) << 4
            local = (sp - 8) & 0xffff
            low, high = struct.unpack('<HH', cpu.mem_read(stack + local, 4))
            level_entry_stack.append({'routine': '1058:1dba' if address == segments[11]['address'] + 0x1dba else '1050:0494',
                                      'localOffset': local, 'low': low, 'high': high})
            level_entry_stack_target = stack + local if address == segments[11]['address'] + 0x1dba else None
        if trace_level_entry_clock and address == segments[11]['address'] + 0x1e86:
            stack = cpu.reg_read(UC_X86_REG_SS) << 4
            local = (cpu.reg_read(UC_X86_REG_BP) - 6) & 0xffff
            low, high = struct.unpack('<HH', cpu.mem_read(stack + local, 4))
            level_entry_stack.append({'routine': '1058:1dba-return', 'localOffset': local, 'low': low, 'high': high})
        if (trace_level_entry_clock or level_entry_stack_words is not None) and address == segments[10]['address'] + 0x0601:
            bp = cpu.reg_read(UC_X86_REG_BP)
            stack = cpu.reg_read(UC_X86_REG_SS) << 4
            if level_entry_stack_words is not None:
                cpu.mem_write(stack + ((bp - 6) & 0xffff), struct.pack('<HH', *level_entry_stack_words))
            low, high = struct.unpack('<HH', cpu.mem_read(stack + ((bp - 6) & 0xffff), 4))
            if trace_level_entry_clock:
                level_entry_clocks.append({'low': low, 'high': high})
        if fixed_room_context is not None and address == fixed_room_context.get('codeBase', -0x1f42) + 0x1f42:
            # Declared component boundary only: the already-tested placement
            # supplies geometry; every224c population instruction/callee runs.
            args = struct.unpack('<6H', cpu.mem_read(0xd0000 + cpu.reg_read(UC_X86_REG_SP) + 4, 12))
            left, top, width, height = fixed_room_context['room']
            for pointer, value in zip(args[1:5], (left + width, top + height, left, top)):
                cpu.mem_write(0xd0000 + pointer, struct.pack('<H', value))
            fixed_room_context['placementCalls'].append(dict(lit=args[0], definition=args[5]))
            ret(12, 1); return
        if purchase_dialog is not None:
            if address==segments[4]['address']+0x179f:purchase_dialog['reachedUiTail']=True
            if address==segments[4]['address']+0x1913:
                # Observe original source count before the scheduler can mutate it.
                pointer=struct.unpack('<H',cpu.mem_read(0xd0000+purchase_dialog['stockHandle'],2))[0]
                purchase_dialog['sourceCount']=struct.unpack('<H',cpu.mem_read(0xd0000+pointer+36,2))[0]
        nonlocal disarm_default, update_window_calls, cursor_projection_entries, cursor_placement_entries
        nonlocal pending_spell_choice, pending_entry_ack, selector_dialog
        nonlocal terminal_menu_return, score_creating, main_painting, formatter_return
        nonlocal visibility_calls, refresh_calls, invalidation_calls, status_calls, sound_calls, drawing_calls, clock_index, animation_clock_calls, animation_pixel_calls, presentation_wait_skips
        nonlocal global_handle_next, queue_allocation_return, next_disk_cache, fail_initial_cache_allocation, cache_write_bytes
        if env['stubs'].get(address)==(3,124):update_window_calls+=1
        if queue_allocation_outcomes is not None:
            if address==segments[16]['address']:
                sp=cpu.reg_read(UC_X86_REG_SP);ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4));queue_allocation_return=cs*16+ip
            elif address==queue_allocation_return:queue_allocation_return=None
        if window_callback_frames and address==window_callback_frames[-1]['finish']:
            action=window_callback_frames.pop()['action']
            if 'destroy' in action:
                handle=action['destroy'];inventory_windows.windows[handle]['alive']=False
                inventory_windows.destroyed.append(handle)
            for handle in action.get('destroyHandles',[]):
                inventory_windows.windows[handle]['alive']=False;inventory_windows.destroyed.append(handle)
            if action.get('scoreDestroy'):
                score_window['open']=False;score_window['handle']=0;score_window['buttons']=[]
            if action.get('scoreCreate'):
                score_creating=False;score_window['open']=True;score_window['handle']=score_context['handle']
            count=word(0x4cbc)
            window_callback_results.append(dict(callbacks=action['callbacks'],count=count,activeIndex=word(0x4914),
                rows=bytes(cpu.mem_read(0xd4b60,(count+1)*17)).hex()))
        imported=env['stubs'].get(address)
        if inventory_windows is not None and inventory_windows.creating and imported==(2,57):
            ret(4,0x7900);return  # Declared successful logical font; native owns LOGFONT construction.
        if starting_dialog is not None and imported is not None:
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
            if imported==(1,51) and caller==(0x3324,segments[1]['address']>>4):
                instance,offset,selector=struct.unpack('<3H',cpu.mem_read(args,6))
                if (offset,selector)!=(0x2308,segments[6]['address']>>4):raise ValueError('Unexpected starting dialog procedure')
                cpu.reg_write(UC_X86_REG_DX,selector);ret(6,offset);return
            if imported==(1,52) and caller==(0x334d,segments[1]['address']>>4):ret(4);return
            if imported==(3,87) and caller==(0x3346,segments[1]['address']>>4):
                procedure,selector,parent,resource,resource_segment,instance=struct.unpack('<6H',cpu.mem_read(args,12))
                if (procedure,selector,resource,resource_segment)!=(0x2308,segments[6]['address']>>4,0x133,0):
                    raise ValueError('Unexpected starting spell DialogBox')
                starting_dialog['parent']=parent
                start_window_callbacks(dict(purge=12,result=0,callbacks=[(starting_dialog['handle'],0x110),(starting_dialog['handle'],0x111)],
                    procedureTargets={starting_dialog['handle']:(0x2308,6)},
                    messageArgs={(starting_dialog['handle'],0x111):(0,0,1)}));return
            if imported==(3,101):
                low,high,param,message,control,window=struct.unpack('<6H',cpu.mem_read(args,12))
                if (window,control)!=(starting_dialog['handle'],0xae):raise ValueError('Unexpected starting spell list host')
                if message==0x401:
                    label=bytes(cpu.mem_read((high<<4)+low,1024)).split(b'\0',1)[0].decode('latin1')
                    starting_dialog['entries'].append(label);ret(12,len(starting_dialog['entries'])-1);return
                if message==0x407:ret(12,0);return
                if message==0x409:
                    eligible=[]
                    for index in range(32):
                        if cpu.mem_read(0xd063c+index*12,1)[0]>max(1,word(0x4d04)>>1):break
                        if cpu.mem_read(0xd063e+index*12,1)[0]==255:eligible.append(index)
                    choice=request['input']['startingSpell']
                    if len(eligible)!=len(starting_dialog['entries']) or choice not in eligible:raise ValueError('Starting spell is absent from original dialog list')
                    starting_dialog['selected']=eligible.index(choice);ret(12,starting_dialog['selected']);return
                raise NotImplementedError('Starting spell list message is not recovered')
            if imported==(3,88):
                result,window=struct.unpack('<2H',cpu.mem_read(args,4))
                if window!=starting_dialog['handle']:raise ValueError('Unexpected starting spell dialog completion')
                starting_dialog['ended']=True;ret(4,1);return
        if inventory_windows is not None and inventory_windows.creating and imported==(1,88):
            args=0xd0000+cpu.reg_read(UC_X86_REG_SP)+4
            src,ss,dst,ds=struct.unpack('<4H',cpu.mem_read(args,8))
            raw=bytes(cpu.mem_read(ss*16+src,2048)).split(b'\0',1)[0]+b'\0'
            cpu.mem_write(ds*16+dst,raw);cpu.reg_write(UC_X86_REG_DX,ds);ret(8,dst);return
        if cursor_screen_point is not None and imported is not None and imported[0]==3:
            args=0xd0000+cpu.reg_read(UC_X86_REG_SP)+4
            ordinal=imported[1]
            if ordinal==17:  # Declared mutable USER pointer; original0066 reads it on every call.
                point,selector=struct.unpack('<2H',cpu.mem_read(args,4))
                cpu.mem_write((selector<<4)+point,struct.pack('<2h',*cursor_screen_point))
                cursor_host_calls.append(dict(api='GetCursorPos',point=cursor_screen_point.copy()))
                ret(4,1);return
            if ordinal in (28,29):
                point,selector,window=struct.unpack('<3H',cpu.mem_read(args,6))
                if window!=word(0x4eae):raise ValueError('Cursor conversion requires its declared main HWND')
                before=struct.unpack('<2h',cpu.mem_read((selector<<4)+point,4));origin=cursor_client_origin
                after=[(before[index]+(origin[index] if ordinal==28 else -origin[index])+32768)%65536-32768 for index in range(2)]
                cpu.mem_write((selector<<4)+point,struct.pack('<2h',*after))
                cursor_host_calls.append(dict(api='ClientToScreen' if ordinal==28 else 'ScreenToClient',window=window,point=after))
                ret(6,1);return
            if ordinal==70:
                y,x=struct.unpack('<2h',cpu.mem_read(args,4));cursor_screen_point[:]=[x,y]
                cursor_host_calls.append(dict(api='SetCursorPos',point=cursor_screen_point.copy()))
                ret(4,1);return
            if ordinal in (18,69,71):
                value=struct.unpack('<H',cpu.mem_read(args,2))[0]
                cursor_lifecycle_calls.append(dict(api={18:'SetCapture',69:'SetCursor',71:'ShowCursor'}[ordinal],value=value))
                ret(2,0 if ordinal in (18,69) else 1);return  # Callers ignore successful host return identities/counts.
            if ordinal==19:
                cursor_lifecycle_calls.append(dict(api='ReleaseCapture'));ret(0,1);return
            if ordinal==104:
                examine_beeps.append(struct.unpack('<H',cpu.mem_read(args,2))[0]);ret(2,1);return
        if main_paint_context is not None:
            if address in (segments[1]['address']+0x18b8,segments[1]['address']+0x1b94):
                main_painting=True;main_paints.append(dict(nativeEntry='1008:'+('18b8' if address==segments[1]['address']+0x18b8 else '1b94'),beginWindow=0,beginSucceeded=False,endWindow=None,lines=[]))
            if address==segments[2]['address']+0x07e6 and main_painting:
                sp=cpu.reg_read(UC_X86_REG_SP);ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
                dest,fmt=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+4,4))
                formatter_return=(cs*16+ip,dest,cpu.reg_read(UC_X86_REG_DS),fmt)
            if formatter_return is not None and address==formatter_return[0]:
                _,dest,segment,fmt=formatter_return
                text=bytes(cpu.mem_read(segment*16+dest,256)).split(b'\0',1)[0].decode('latin1')
                main_formatters.append(dict(destination=dest,segment=segment,format=fmt,text=text,scratch=bytes(cpu.mem_read(0xd0ccc,8)).hex()))
                formatter_return=None
            if address==segments[1]['address']+0x35b8:main_painting=False
        if main_region is not None and imported==(3,125):
            sp=cpu.reg_read(UC_X86_REG_SP);erase,off,seg,hwnd=struct.unpack('<4H',cpu.mem_read(0xd0000+sp+4,8))
            if hwnd==word(0x4eae):
                rect=list(struct.unpack('<4h',cpu.mem_read(seg*16+off,8))) if off or seg else None
                main_region.invalidate(hwnd,rect)  # Actual finalizer invalidation remains pending after painter returns.
        if main_painting and imported is not None:
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            def main_args(n):return struct.unpack('<'+'H'*n,cpu.mem_read(args,n*2))
            if imported==(3,33):
                off,seg,hwnd=main_args(3)
                if hwnd!=word(0x4eae):raise ValueError('Unexpected main client HWND')
                cpu.mem_write(seg*16+off,struct.pack('<4h',*main_region.client));ret(6,1);return
            if imported==(3,39):
                off,seg,hwnd=main_args(3)
                if hwnd!=word(0x4eae):raise ValueError('Unexpected main BeginPaint HWND')
                success=main_paint_context['beginPaintSuccess'];main_paints[-1].update(beginWindow=hwnd,beginSucceeded=success)
                if success:
                    bounds=main_region.bounds(hwnd) or [0,0,0,0]
                    cpu.mem_write(seg*16+off,struct.pack('<HH4h',main_paint_context['paintDC'],0,*bounds)+bytes(20));main_region.dirty[hwnd]=[]
                ret(6,main_paint_context['paintDC'] if success else 0);return
            if imported==(3,40):
                off,seg,hwnd=main_args(3);main_paints[-1]['endWindow']=hwnd;main_painting=False;ret(6,1);return
            if imported==(3,85):
                flags,off,seg,count,textoff,textseg,dc=main_args(7)
                text=bytes(cpu.mem_read(textseg*16+textoff,count)).decode('latin1')
                if flags&0x400:
                    l,t,r,b=struct.unpack('<4h',cpu.mem_read(seg*16+off,8));cpu.mem_write(seg*16+off,struct.pack('<4h',l,t,r,t+16))
                else:main_paints[-1]['lines'].append(text)
                ret(14,16);return
            if imported==(2,91):
                count,off,seg,dc=main_args(4);cpu.reg_write(UC_X86_REG_DX,16);ret(8,count*8);return
            if imported==(2,33):
                count,off,seg,y,x,dc=main_args(6);main_paints[-1]['lines'].append(bytes(cpu.mem_read(seg*16+off,count)).decode('latin1'));ret(12,1);return
            if imported==(2,2):ret(4,1);return
            if imported==(1,88):
                src,ss,dst,ds=main_args(4);raw=bytes(cpu.mem_read(ss*16+src,256)).split(b'\0',1)[0]+b'\0';cpu.mem_write(ds*16+dst,raw);cpu.reg_write(UC_X86_REG_DX,ds);ret(8,dst);return
        if terminal_menu_return is not None and address==terminal_menu_return[0]:
            terminal_menu_owners[cpu.reg_read(UC_X86_REG_AX)]=terminal_menu_return[1];terminal_menu_return=None
        if imported in terminal_host_apis:
            sp=cpu.reg_read(UC_X86_REG_SP);ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
            api,count=terminal_host_apis[imported];raw=list(struct.unpack('<'+'H'*count,cpu.mem_read(0xd0000+sp+4,count*2)))
            terminal_raw_host_calls.append(dict(api=api,stackArguments=raw,returnSegment=cs,returnOffset=ip))
            if cs==segments[0]['address']>>4 and (0x1b7c<=ip<=0x1cb0 or 0x1e96<=ip<=0x2345):
                args=list(reversed(raw))
                if api=='GetMenu':terminal_menu_return=((cs<<4)+ip,raw[0])
                if api=='EnableMenuItemForWindow':
                    if args[0] not in terminal_menu_owners:raise ValueError('Unbound original GetMenu result for terminal menu event')
                    args[0]=terminal_menu_owners[args[0]]
                if api=='InvalidateRect':
                    if raw[1:3]!=[0,0]:raise NotImplementedError('Terminal phase host event expects original NULL rectangle')
                    args=[raw[3],raw[0]]
                terminal_host_calls.append(dict(api=api,args=args,phase=cpu.mem_read(0xd4eb6,1)[0]))
        if score_window is not None and imported is not None:
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            ip,cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
            def score_args(count):return struct.unpack('<'+'H'*count,cpu.mem_read(args,count*2))
            def score_text(offset,selector):return bytes(cpu.mem_read((selector<<4)+offset,256)).split(b'\0',1)[0].decode('latin1')
            if imported==(3,41) and (cs,ip)==(segments[1]['address']>>4,0x2a5b):
                values=score_args(15)
                if score_text(values[13],values[14])!='HighScore':raise ValueError('Unexpected original score window class')
                score_window['attempted']=True
                score_window_calls.append(dict(api='CreateWindow',className='HighScore',parent=values[4],stackArguments=list(values),result=score_context['handle'] if request['input']['highScoreCreateSuccess'] else 0))
                if not request['input']['highScoreCreateSuccess']:ret(30,0);return
                score_creating=True;score_callbacks.append(dict(handle=score_context['handle'],message=1,nativeEntry='1008:2a74'))
                start_window_callbacks(dict(purge=30,result=score_context['handle'],callbacks=[(score_context['handle'],1)],
                    procedureTargets={score_context['handle']:(0x2a74,1)},scoreCreate=True));return
            if score_creating or score_callback_active:
                if imported==(3,91):
                    command,parent=score_args(2)
                    if command not in (1,2) or parent!=score_context['handle']:raise ValueError('Unexpected score GetDlgItem')
                    ret(4,score_context['doneHandle' if command==1 else 'resetHandle']);return
                if imported==(1,52):
                    low,high=score_args(2);pointer=low|(high<<16)
                    if pointer!=score_context['procedureInstance']:raise ValueError('Unexpected score FreeProcInstance')
                    score_window_calls.append(dict(api='FreeProcInstance',pointer=pointer));ret(4,1);return
                if imported==(3,110) and (cs,ip)==(segments[1]['address']>>4,0x2fef):
                    low,high,command,message,window=score_args(5)
                    if (low,high,command,message,window)!=(0,0,0,16,score_context['handle']):raise ValueError('Unexpected score posted close')
                    score_posted.append(dict(window=window,message=message,command=command,parameter=0));ret(10,1);return
                if imported==(3,107):
                    low,high,command,message,window=score_args(5)
                    if (cs,ip)==(segments[1]['address']>>4,0x302c) and (message,window)==(16,score_context['handle']):
                        score_callbacks.append(dict(handle=window,message=2,nativeEntry='1008:2a74'))
                        start_window_callbacks(dict(purge=10,result=0,callbacks=[(window,2)],procedureTargets={window:(0x2a74,1)},scoreDestroy=True));return
                if imported==(1,51):
                    if (cs,ip)!=(segments[1]['address']>>4,0x2ad6) or score_args(3)!=(word(0x3d28),0x304c,segments[1]['address']>>4):raise ValueError('Unexpected original score subclass instance')
                    pointer=score_context['procedureInstance'];score_window_calls.append(dict(api='MakeProcInstance',targetOffset=0x304c,targetSegment=segments[1]['address']>>4,result=pointer));cpu.reg_write(UC_X86_REG_DX,pointer>>16);ret(6,pointer&65535);return
                if imported==(3,41):
                    values=score_args(15);command=values[3]
                    if (cs,ip) not in ((segments[1]['address']>>4,0x2b08),(segments[1]['address']>>4,0x2b5f)) or command not in (1,2) or values[4]!=score_context['handle'] or score_text(values[13],values[14]).casefold()!='button':raise ValueError('Unexpected original score child creation')
                    handle=score_context['doneHandle' if command==1 else 'resetHandle']
                    score_button_procedures[handle]=score_context['originalButtonProcedure']
                    score_window_calls.append(dict(api='CreateWindow',className='Button',parent=values[4],command=command,stackArguments=list(values),result=handle))
                    score_window['buttons'].append(dict(handle=handle,command=command,text=score_text(values[11],values[12]),defaultButton=bool(values[9]&1),procedure=score_context['originalButtonProcedure']))
                    ret(30,handle);return
                if imported==(3,135):
                    index,handle=score_args(2)
                    if index!=65532 or handle not in score_button_procedures:raise ValueError('Unexpected original score GetWindowLong')
                    pointer=score_button_procedures[handle];score_window_calls.append(dict(api='GetWindowLong',handle=handle,index=index,result=pointer));cpu.reg_write(UC_X86_REG_DX,pointer>>16);ret(4,pointer&65535);return
                if imported==(3,136):
                    low,high,index,handle=score_args(4)
                    if index!=65532 or handle not in score_button_procedures:raise ValueError('Unexpected original score SetWindowLong')
                    old=score_button_procedures[handle];pointer=low|(high<<16);score_button_procedures[handle]=pointer
                    score_window_calls.append(dict(api='SetWindowLong',handle=handle,index=index,value=pointer,result=old))
                    next(button for button in score_window['buttons'] if button['handle']==handle)['procedure']=pointer
                    cpu.reg_write(UC_X86_REG_DX,old>>16);ret(8,old&65535);return
            if imported==(3,34) and (cs,ip) in ((segments[1]['address']>>4,0x2a6b),(segments[1]['address']>>4,0x2fcf)):
                enabled,owner=score_args(2)
                if (enabled,owner)!=(int(ip==0x2fcf),score_window['owner']):raise ValueError('Unexpected original score owner disable')
                score_window_calls.append(dict(api='EnableWindow',handle=owner,enabled=bool(enabled)));score_window['ownerEnabled']=bool(enabled);ret(4,1);return
        if score_region is not None and imported==(3,125):
            sp=cpu.reg_read(UC_X86_REG_SP);erase,offset,selector,window=struct.unpack('<4H',cpu.mem_read(0xd0000+sp+4,8))
            if window==score_context['handle']:
                rect=list(struct.unpack('<4h',cpu.mem_read((selector<<4)+offset,8))) if offset or selector else None
                score_region.invalidate(window,rect);ret(8,1);return
        if score_painting and imported is not None:
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            if imported==(3,39):
                offset,selector,window=struct.unpack('<3H',cpu.mem_read(args,6))
                if window!=score_context['handle']:raise ValueError('Unexpected score BeginPaint window')
                success=score_paint_context['beginPaintSuccess'];score_paints[-1].update(beginWindow=window,beginSucceeded=success)
                if success:
                    bounds=score_region.bounds(window) or [0,0,0,0]
                    cpu.mem_write((selector<<4)+offset,struct.pack('<HH4h',score_paint_context['paintDC'],0,*bounds)+bytes(20));score_region.dirty[window]=[]
                ret(6,score_paint_context['paintDC'] if success else 0);return
            if imported==(3,40):
                offset,selector,window=struct.unpack('<3H',cpu.mem_read(args,6));score_paints[-1]['endWindow']=window
                ret(6,int(window==score_context['handle']));return  # Preserve original2fb2 MAIN HWND quirk.
            if imported==(2,33):
                count,offset,selector,y,x,dc=struct.unpack('<6H',cpu.mem_read(args,12))
                text=bytes(cpu.mem_read((selector<<4)+offset,count)).decode('latin1');score_paints[-1]['lines'].append(text);ret(12,1);return
            if imported==(1,88):
                source,source_segment,target,target_segment=struct.unpack('<4H',cpu.mem_read(args,8))
                raw=bytes(cpu.mem_read((source_segment<<4)+source,256)).split(b'\0',1)[0]+b'\0'
                cpu.mem_write((target_segment<<4)+target,raw);cpu.reg_write(UC_X86_REG_DX,target_segment);ret(8,target);return
        if is_sort_operation and imported==(3,125):
            sp=cpu.reg_read(UC_X86_REG_SP)
            erase,offset,selector,window=struct.unpack('<4H',cpu.mem_read(0xd0000+sp+4,8))
            if (erase,offset,selector)!=(1,0,0):raise ValueError('Unexpected Sort Pack invalidation ABI')
            sort_invalidations.append(window);ret(8,1);return
        if request.get('operation') in ('terminal-cleanup','terminal-phase','terminal-complete','terminal-window') and imported==(3,457):
            sp=cpu.reg_read(UC_X86_REG_SP)
            if struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))!=(0x34f6,segments[1]['address']>>4):
                raise NotImplementedError('DestroyIcon outside original terminal336c resource tail')
            handle=struct.unpack('<H',cpu.mem_read(0xd0000+sp+4,2))[0]
            result=int(handle!=0)  # Declared opaque icon namespace: NULL fails.
            destroyed_icons.append(dict(handle=handle,result=result));ret(2,result);return
        if paint_frames and address-segments[20]['address'] in (0xa04,0xddb,0x11ce):
            paint_seen_sites.append(f'10a0:{address-segments[20]["address"]:04x}')
        if paint_frames and address == paint_frames[-1]['finish']:
            paint_frames.pop()
        if (paint is not None or score_painting or main_painting) and imported is not None:
            sp = cpu.reg_read(UC_X86_REG_SP); args = 0xd0000+sp+4
            def paint_args(count): return struct.unpack('<'+'H'*count, cpu.mem_read(args, count*2))
            def far_rect(offset, selector):
                return list(struct.unpack('<4h', cpu.mem_read((selector<<4)+offset, 8))) if offset or selector else None
            if paint is not None and imported == (3,125):  # INVALIDATERECT(HWND,LPRECT,BOOL), actual8-byte ABI.
                erase, offset, selector, hwnd = paint_args(4)
                paint.invalidate(hwnd, far_rect(offset, selector)); ret(8,1); return
            if paint is not None and imported == (3,61):
                clip, clipseg, rect, rectseg, dy, dx, hwnd = paint_args(7)
                if clip or clipseg or rect or rectseg:
                    raise NotImplementedError('Run ScrollWindow non-NULL clip/scroll rectangle')
                signed = lambda value: value-65536 if value&0x8000 else value
                paint.scroll(hwnd, signed(dx), signed(dy)); ret(14,1); return
            if paint is not None and imported == (3,124):
                hwnd, = paint_args(1)
                # USER UpdateWindow(NULL) fails without dispatching WM_PAINT;
                # e.g. original1038:10ce may hold no status HWND in4bea.
                if hwnd == 0:
                    ret(2,0); return
                if hwnd != word(0x4eae):
                    raise NotImplementedError('Actual command UpdateWindow paint is bound only to its declared nonzero main window')
                if paint.bounds(hwnd):
                    phase=cpu.mem_read(0xd4eb6,1)[0]
                    if phase != 1:
                        raise NotImplementedError(f'Native1000:0d30 WM_PAINT phase{phase} requires a different window dispatcher; normal03aa is phase1 only')
                    start_paint(hwnd)
                else: ret(2,1)
                return
            if paint_frames or score_painting or main_painting:
                if imported == (3,39):  # BEGINPAINT actual six-byte ABI; PAINTSTRUCT rcPaint starts+4.
                    offset, selector, hwnd = paint_args(3)
                    bounds = paint.bounds(hwnd) or [0,0,0,0]
                    cpu.mem_write((selector<<4)+offset, struct.pack('<HH4h', 1, 0, *bounds)+bytes(20))
                    paint.dirty[hwnd] = []; ret(6,1); return
                if imported == (3,40): ret(6,1); return
                if imported == (3,66): ret(2,1); return
                if imported == (3,68): ret(4,1); return
                if imported == (3,81): ret(8,1); return
                if imported == (2,3):
                    mode, dc = paint_args(2)
                    if mode != 1: raise NotImplementedError('Normal paint GDI mapping requires MM_TEXT')
                    ret(4,1); return
                if imported == (2,99):
                    # Original23a6 uses the main normal-mode MM_TEXT DC: LPtoDP
                    # is identity and must preserve its pointed stack coordinates.
                    count, offset, selector, dc = paint_args(4)
                    if count != 1: raise NotImplementedError('Normal paint LPtoDP point count')
                    ret(8,1); return
                if imported == (2,82):
                    offset, selector, length, bitmap = paint_args(4)
                    if length != 14: raise NotImplementedError('Paint GetObject non-BITMAP output')
                    # Only original0e3e consumes this BITMAP, solely as BitBlt size.
                    cpu.mem_write((selector<<4)+offset, struct.pack('<5HI',0,32,32,4,1,0))
                    ret(8,14); return
                # These successful GDI calls have no game-memory outputs. Original
                #03aa/137e/1106/08c4 still execute ALL their DS/actor writes.
                gdi_purge = {1:6,4:4,9:6,19:6,20:6,29:14,34:20,35:24,45:4,51:6,52:2,68:2,69:2,87:2,148:6,150:2}
                if score_painting or main_painting:gdi_purge.update({57:4,66:4})  # Score-only font/solid-brush host contract.
                if imported[0] == 2 and imported[1] in gdi_purge:
                    ordinal = imported[1]
                    ret(gdi_purge[ordinal], 0x7777 if ordinal==52 else 0x7778 if ordinal==51 else 0x8000 if ordinal==87 else 1)
                    return
        if spell_menu_dialog is not None and imported is not None:
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
            def spell_menu_args(count):return struct.unpack('<'+'H'*count,cpu.mem_read(args,count*2))
            def spell_menu_text(offset,selector):return bytes(cpu.mem_read((selector<<4)+offset,1024)).split(b'\0',1)[0].decode('latin1')
            if imported==(1,51) and caller==(0xa6d,segments[0]['address']>>4):
                if spell_menu_args(3)!=(word(0x3d28),0x27ca,segments[6]['address']>>4):raise ValueError('Undeclared Spell Menu procedure instance')
                cpu.reg_write(UC_X86_REG_DX,segments[6]['address']>>4);ret(6,0x27ca);return
            if imported==(1,52) and caller==(0x767,segments[0]['address']>>4):
                if spell_menu_args(2)!=(0x27ca,segments[6]['address']>>4):raise ValueError('Undeclared Spell Menu procedure release')
                ret(4,1);return
            if imported==(3,87) and caller==(0x760,segments[0]['address']>>4):
                if spell_menu_args(6)!=(0x27ca,segments[6]['address']>>4,word(0x4eae),0x13b,0,word(0x3d28)):
                    raise ValueError('Undeclared original Spell Menu resource13b caller')
                spell_menu_dialog['context']=cpu.context_save()
                cpu.reg_write(UC_X86_REG_CS,segments[1]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0xf000);return
            if spell_menu_dialog['callback'] and imported==(3,101):
                low,high,param,message,control,window=spell_menu_args(6)
                if window!=0x7009 or control not in (0x439,0x43a):raise ValueError('Undeclared Spell Menu listbox owner')
                rows=spell_menu_dialog['lists'][control]
                if message in (0x401,0x402):
                    text=spell_menu_text(low,high)
                    index=len(rows) if message==0x401 else min(param,len(rows))
                    rows.insert(index,text);result=index
                    if spell_menu_dialog['selection'][control]>=index:spell_menu_dialog['selection'][control]+=1
                elif message==0x403 and (low,high)==(0,0):
                    result=-1
                    if param<len(rows):
                        rows.pop(param);result=len(rows)
                        selected=spell_menu_dialog['selection'][control]
                        if selected==param:spell_menu_dialog['selection'][control]=-1
                        elif selected>param:spell_menu_dialog['selection'][control]-=1
                elif message==0x407 and (low,high)==(0,0):
                    selection=param if param<len(rows) else -1
                    spell_menu_dialog['selection'][control]=selection;result=selection
                elif message==0x409 and (low,high,param)==(0,0,0):result=spell_menu_dialog['selection'][control]
                else:raise ValueError('Undeclared Spell Menu listbox message')
                cpu.reg_write(UC_X86_REG_DX,0);ret(12,result&65535);return
            if spell_menu_dialog['callback'] and imported==(3,88):
                if spell_menu_args(2)!=(0,0x7009):raise ValueError('Undeclared Spell Menu completion')
                spell_menu_dialog['ended']=True;ret(4,1);return
            if spell_menu_dialog['callback'] and imported==(3,91):
                control,window=spell_menu_args(2)
                if window!=word(0x4ea8) or control not in range(6,16):raise ValueError('Undeclared Spell Menu toolbar child')
                ret(4,0);return  # Declared toolbar has no child HWNDs; original lookup still executes.
        if character_dialog is not None and address==segments[6]['address']+0xe16:
            raise NotImplementedError('Character details changed custom icon path requires original1030:0e16 file/icon lifecycle')
        if character_dialog is not None and imported is not None:
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
            def character_args(count):return struct.unpack('<'+'H'*count,cpu.mem_read(args,count*2))
            def character_text(offset,selector):return bytes(cpu.mem_read((selector<<4)+offset,1024)).split(b'\0',1)[0].decode('latin1')
            if imported==(1,51) and caller in ((0x1bb0,segments[6]['address']>>4),(0x22af,segments[6]['address']>>4)):
                callback=0x1be6 if caller[0]==0x1bb0 else 0x2bf0
                if character_args(3)!=(word(0x3d28),callback,segments[6]['address']>>4):raise ValueError('Unexpected Character details procedure instance')
                cpu.reg_write(UC_X86_REG_DX,segments[6]['address']>>4);ret(6,callback);return
            if imported==(1,52) and caller in ((0x1bdc,segments[6]['address']>>4),(0x22d8,segments[6]['address']>>4)):
                callback=0x1be6 if caller[0]==0x1bdc else 0x2bf0
                if character_args(2)!=(callback,segments[6]['address']>>4):raise ValueError('Unexpected Character details procedure release')
                ret(4,1);return
            if imported==(3,87) and caller==(0x1bd5,segments[6]['address']>>4):
                if character_args(6)!=(0x1be6,segments[6]['address']>>4,1,0x135,0,word(0x3d28)):raise ValueError('Unexpected original Character details resource135 caller')
                character_dialog.update(context=cpu.context_save(),started=True)
                cpu.reg_write(UC_X86_REG_CS,segments[1]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0xf000);return
            if imported==(3,87) and caller==(0x22d1,segments[6]['address']>>4):
                if character_args(6)!=(0x2bf0,segments[6]['address']>>4,0x7007,0x140,0,word(0x3d28)):raise ValueError('Unexpected original Attributes resource140 caller')
                character_dialog.update(attributesContext=cpu.context_save(),attributes=[])
                cpu.reg_write(UC_X86_REG_CS,segments[1]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0xf000);return
            if character_dialog['callback'] and imported[0]==3:
                ordinal=imported[1]
                if ordinal==91:
                    control,window=character_args(2)
                    if window!=0x7007 or control not in (0x97,0xdd,0xe1,0x404):raise ValueError('Undeclared Character details child')
                    ret(4,0x8000+control);return
                if ordinal==37:
                    offset,selector,window=character_args(3);control=window-0x8000
                    if control not in (0x97,0xe1,0x404):raise ValueError('Undeclared Character details child text')
                    character_dialog['texts'][control]=character_text(offset,selector);ret(6,1);return
                if ordinal==36:
                    count,offset,selector,window=character_args(4);control=window-0x8000
                    if count!=80 or control not in (0x97,0xe1):raise ValueError('Undeclared Character details edit read')
                    raw=character_dialog['texts'].get(control,'').encode('latin1')[:count-1]
                    cpu.mem_write((selector<<4)+offset,raw+b'\0');ret(8,len(raw));return
                if ordinal==92:
                    offset,selector,control,window=character_args(4)
                    if window!=0x7007:raise ValueError('Undeclared Character details text owner')
                    if selector==0 and control==0xdd:character_dialog['icons'].append(dict(control=control,handle=offset))
                    else:character_dialog['texts'][control]=character_text(offset,selector)
                    ret(8,1);return
                if ordinal==97:
                    checked,control,window=character_args(3)
                    if (control,window)!=(0xe0,0x7007):raise ValueError('Undeclared Character details checkbox')
                    character_dialog['checks'][control]=checked;ret(6,1);return
                if ordinal==101:
                    low,high,param,message,control,window=character_args(6)
                    if window==0x7008 and (control,message,param)==(0x439,0x401,0):
                        character_dialog['attributes'].append(character_text(low,high))
                        cpu.reg_write(UC_X86_REG_DX,0);ret(12,len(character_dialog['attributes'])-1);return
                    if window!=0x7007:raise ValueError('Undeclared Character details message owner')
                    if control in (*range(0x9e,0xa2),*range(0x65,0x69)):
                        if message==0x400 and (low,high)==(0,0):character_dialog['bars'][control]=param
                        elif message==0x401 and (low,high)==(100,0):character_dialog['ranges'][control]=param
                        else:raise ValueError('Undeclared Character details statbar message')
                        ret(12,0);return
                    if (control,message,low,high,param)==(0xe0,0x400,0,0,0):ret(12,character_dialog['checks'][control]);return
                    if control in (0xdd,0x475) and message==0x400 and (low,high)==(0,0):
                        character_dialog['icons'].append(dict(control=control,handle=param));ret(12,0);return
                    raise ValueError('Undeclared Character details control message')
                if ordinal==174:
                    resource,selector,instance=character_args(3)
                    expected=0x143 if cpu.mem_read(0xd4d22,1)[0]<1 else 0x144
                    if selector!=0 or instance!=word(0x3d28) or resource not in (expected,*range(253,257)):
                        raise ValueError('Undeclared Character details original icon resource')
                    character_dialog['iconRequests'].append(resource)
                    ret(6,0x4000+resource);return  # Declared resource-HICON identity, never a gameplay substitute.
                if ordinal==88:
                    result,window=character_args(2)
                    if (result,window)==(0,0x7008):
                        character_dialog['attributesEnded']=True;ret(4,1);return
                    if (result,window)!=(0,0x7007):raise ValueError('Undeclared Character details completion')
                    character_dialog.update(ended=True,result=result);ret(4,1);return
        if name_dialog is not None and imported is not None:
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
            def name_args(count):return struct.unpack('<'+'H'*count,cpu.mem_read(args,count*2))
            if imported==(1,51) and caller==(0x14db,segments[5]['address']>>4):
                instance,offset,selector=name_args(3)
                if (instance,offset,selector)!=(word(0x3d28),0x1236,segments[6]['address']>>4):raise ValueError('Unexpected Name Object procedure instance')
                cpu.reg_write(UC_X86_REG_DX,selector);ret(6,offset);return
            if imported==(1,52) and caller==(0x150d,segments[5]['address']>>4):
                if name_args(2)!=(0x1236,segments[6]['address']>>4):raise ValueError('Unexpected Name Object procedure release')
                ret(4,1);return
            if imported==(3,87) and caller==(0x1502,segments[5]['address']>>4):
                offset,selector,parent,resource,resource_selector,instance=name_args(6)
                if (offset,selector,parent,resource,resource_selector,instance)!=(0x1236,segments[6]['address']>>4,word(0x4d88),0x132,0,word(0x3d28)):
                    raise ValueError('Unexpected original Name Object resource132 dialog')
                name_dialog.update(context=cpu.context_save(),started=True,selectedHandle=word(0x3d66))
                cpu.reg_write(UC_X86_REG_CS,segments[1]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0xf000);return
            if name_dialog['callback'] and imported[0]==3:
                if imported[1]==92:  # SETDLGITEMTEXT: original INIT supplies the edit default.
                    offset,selector,control,window=name_args(4)
                    if (control,window)!=(0xe2,0x7004):raise ValueError('Unexpected Name Object edit control')
                    raw=bytes(cpu.mem_read((selector<<4)+offset,256)).split(b'\0',1)[0]
                    name_dialog['defaultText']=raw.decode('latin1');name_dialog['text']=name_dialog['defaultText']
                    ret(8,1);return
                if imported[1]==93:  # GETDLGITEMTEXT: 256-byte buffer including its NUL.
                    count,offset,selector,control,window=name_args(5)
                    if (count,control,window)!=(256,0xe2,0x7004):raise ValueError('Unexpected Name Object edit read')
                    raw=name_dialog['text'].encode('latin1').split(b'\0',1)[0][:count-1]
                    cpu.mem_write((selector<<4)+offset,raw+b'\0');ret(10,len(raw));return
                if imported[1]==88:  # ENDDIALOG
                    result,window=name_args(2)
                    if window!=0x7004:raise ValueError('Unexpected Name Object dialog completion')
                    name_dialog.update(ended=True,result=result);ret(4,1);return
        if review_dialog is not None and request['input'].get('wholeCaller') is True and imported is not None:
            sp=cpu.reg_read(UC_X86_REG_SP); args=0xd0000+sp+4
            caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
            if imported==(1,51) and caller==(0x0a49,segments[0]['address']>>4):
                if struct.unpack('<3H',cpu.mem_read(args,6))!=(word(0x3d28),0x2930,segments[6]['address']>>4):raise ValueError('Unexpected Review Story procedure instance')
                cpu.reg_write(UC_X86_REG_DX,segments[6]['address']>>4);ret(6,0x2930);return
            if imported==(1,52) and caller==(0x0767,segments[0]['address']>>4):
                if struct.unpack('<2H',cpu.mem_read(args,4))!=(0x2930,segments[6]['address']>>4):raise ValueError('Unexpected Review Story procedure release')
                ret(4,1);return
            if imported==(3,87) and caller==(0x0760,segments[0]['address']>>4):
                if struct.unpack('<6H',cpu.mem_read(args,12))!=(0x2930,segments[6]['address']>>4,word(0x4eae),0x13d,0,word(0x3d28)):
                    raise ValueError('Unexpected Review Story resource13d caller')
                review_dialog['callerContext']=cpu.context_save()
                cpu.reg_write(UC_X86_REG_CS,segments[1]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0xf000);return
        if options_dialog is not None and options_dialog['activeCallback'] and imported is not None:
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            def option_args(count):return struct.unpack('<'+'H'*count,cpu.mem_read(args,count*2))
            if imported==(3,97):  # CHECKDLGBUTTON, including raw noncanonical initial words.
                checked,control,window=option_args(3)
                if window!=0x7005 or control not in range(0x3e9,0x3f0):raise ValueError('Undeclared Options checkbox')
                options_dialog['controls'][control]=checked;options_dialog['initial'][control]=checked
                ret(6,1);return
            if imported==(3,96):  # Five radio IDs are absent from resource13e.
                selected,last,first,window=option_args(4)
                if (window,first,last)!=(0x7005,0x461,0x465):raise ValueError('Undeclared Options radio range')
                options_dialog['radioSelection']=selected
                ret(8,1);return
            if imported==(3,101):
                low,high,param,message,control,window=option_args(6)
                if (low,high,param,message,window)!=(0,0,0,0x400,0x7005) or control not in range(0x3e9,0x3f0):
                    raise ValueError('Undeclared Options BM_GETCHECK')
                cpu.reg_write(UC_X86_REG_DX,0);ret(12,options_dialog['controls'][control]);return
            if imported==(3,42):  # Show Button Bar is a presentation window effect.
                command,window=option_args(2)
                if window!=word(0x4ea8) or command not in (0,5):raise ValueError('Undeclared Options ShowWindow target')
                options_dialog['showCalls'].append(dict(window=window,command=command))
                ret(4,1);return
            if imported==(3,56):  # Original1000:1ab8 still performs its DS viewport writes.
                repaint,height,width,y,x,window=option_args(6)
                if repaint!=1 or window not in (word(0x4eae),word(0x4bea),word(0x4958)):
                    raise ValueError('Undeclared Options MoveWindow target')
                options_dialog['showCalls'].append(dict(window=window,move=[x,y,width,height]))
                if window==word(0x4eae):
                    start_window_callbacks(dict(purge=12,result=1,callbacks=[(window,5)],
                        procedureTargets={window:(0xb72,0)},messageArgs={window:(width,height,0)}))
                    return
                if window!=0 and window==word(0x4bea):
                    start_window_callbacks(dict(purge=12,result=1,callbacks=[(window,5)],
                        procedureTargets={window:(0xfd0,0)},messageArgs={window:(width,height,0)}))
                    return
                if window!=0 and window==word(0x4958):
                    options_dialog['descriptionClient']=(width,height)
                    start_window_callbacks(dict(purge=12,result=1,callbacks=[(window,5)],
                        procedureTargets={window:(0x1788,0)},messageArgs={window:(width,height,0)}))
                    return
                ret(12,1);return
            if imported==(3,64): ret(10,1);return  # SetScrollRange
            if imported==(3,62): ret(8,0);return  # SetScrollPos
            if imported==(3,66): ret(2,0x7777);return  # Declared description-window DC
            if imported==(3,33):
                offset,selector,window=option_args(3)
                if window!=word(0x4958):raise ValueError('Undeclared description-window client rectangle')
                width,height=options_dialog['descriptionClient']
                cpu.mem_write((selector<<4)+offset,struct.pack('<4H',0,0,width,height));ret(6,1);return
            if imported==(3,68):
                dc,window=option_args(2)
                if (window,dc)!=(word(0x4958),0x7777):raise ValueError('Undeclared description-window ReleaseDC')
                ret(4,1);return
            if imported==(3,88):
                result,window=option_args(2)
                if (result,window)!=(0,0x7005):raise ValueError('Undeclared Options EndDialog')
                options_dialog['ended']=True;ret(4,1);return
        if (review_dialog is not None and imported is not None and
                (not request['input'].get('wholeCaller') or review_dialog['activeCallback']) and
                (not caller_story_host or struct.unpack('<2H',cpu.mem_read(0xd0000+cpu.reg_read(UC_X86_REG_SP),4))[1]==segments[17]['address']>>4)):
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            def review_args(count):return struct.unpack('<'+'H'*count,cpu.mem_read(args,count*2))
            caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
            if imported==(1,60):  # FINDRESOURCE for an original type260 story page.
                resource_type,high,name,zero,module=review_args(5)
                if (resource_type,high,zero,module)!=(0x104,0,0,word(0x3d28)):
                    raise ValueError('Undeclared Review Story resource lookup')
                found=name in review_resources
                review_dialog['resourceOutcomes'].append(dict(operation='find',page=name,success=found))
                ret(10,0x5100+name if found else 0);return
            if imported==(1,61):
                info,module=review_args(2);page=info-0x5100
                if module!=word(0x3d28) or page not in review_resources:raise ValueError('Undeclared Review Story resource load')
                handle=0x5200+page
                if handle not in global_blocks:
                    raw=review_resources[page];segment,pointer=reserve_global(len(raw))
                    global_blocks[handle]=[segment,pointer,len(raw),0]
                    cpu.mem_write((segment<<4)+pointer,raw)
                review_dialog['resourceLoads'].append(page)
                review_dialog['resourceOutcomes'].append(dict(operation='load',page=page,success=True))
                ret(4,handle);return
            if imported==(1,62):
                handle,=review_args(1)
                if handle not in global_blocks or not 0x5201<=handle<=0x520f:raise ValueError('Undeclared Review Story resource lock')
                segment,pointer,size,locks=global_blocks[handle];global_blocks[handle][3]+=1
                review_dialog['resourceOutcomes'].append(dict(operation='lock',page=handle-0x5200,success=True))
                cpu.reg_write(UC_X86_REG_DX,segment);ret(2,pointer);return
            if imported in ((1,19),(1,63)):
                handle,=review_args(1)
                if handle not in global_blocks or not 0x5201<=handle<=0x520f:
                    raise ValueError('Undeclared story resource unlock/free')
                review_dialog['resourceOutcomes'].append(dict(operation='unlock' if imported==(1,19) else 'free',page=handle-0x5200,success=True))
                if imported==(1,19):global_blocks[handle][3]=max(0,global_blocks[handle][3]-1)
                else:del global_blocks[handle]
                ret(2,0);return
            if imported==(1,88):  # LSTRCPY in original1088:203c page-text normalization.
                source_offset,source_segment,dest_offset,dest_segment=review_args(4)
                raw=bytes(cpu.mem_read((source_segment<<4)+source_offset,2048)).split(b'\0',1)[0]
                cpu.mem_write((dest_segment<<4)+dest_offset,raw+b'\0')
                cpu.reg_write(UC_X86_REG_DX,dest_segment);ret(8,dest_offset);return
            if imported==(3,66) and caller==(0x1b69,segments[17]['address']>>4):
                if review_args(1)!=(0,):raise ValueError('Unexpected Review Story screen DC')
                ret(2,0);return  # Explicit original GETDC failure uses its own font-height fallback.
            if imported==(3,41):
                values=review_args(15)  # Win16 CreateWindow has30 argument bytes, including its far lpParam.
                if caller==(0x1c2e,segments[17]['address']>>4):
                    page,count=values[:2]
                    if page not in review_resources or count>65535:raise ValueError('Undeclared story CreateWindow parameters')
                    hwnd=0x7300+len(review_dialog['textWindows'])
                    review_dialog['textWindows'].append(dict(handle=hwnd,alive=True,owner=story_pages[-1]['parent'],button=0,
                        dirty=True,lastPaintText=None,clientRect=[0,0,values[6],values[5]]))
                    review_dialog['windowWords'][hwnd]={}
                    struct_address=0xa0000+len(review_dialog['textWindows'])*0x100
                    cpu.mem_write(struct_address,struct.pack('<2H',page,count))
                    start_window_callbacks(dict(purge=30,result=hwnd,callbacks=[(hwnd,1)],
                        procedureTargets={hwnd:(0x1c4a,17)},
                        messageArgs={hwnd:(struct_address-0xa0000,0xa000,0)}))
                    return
                if caller==(0x1d14,segments[17]['address']>>4):
                    hwnd=0x7400+len(review_dialog['buttons']);owner=next((value for value in reversed(review_dialog['textWindows']) if value['alive']),None)
                    if owner is None:raise ValueError('Story button lacks owned text window')
                    owner['button']=hwnd;review_dialog['buttons'][hwnd]=owner['handle'];ret(30,hwnd);return
                raise NotImplementedError('Review Story CreateWindow caller not recovered')
            if imported==(3,34):
                enabled,window=review_args(2)
                if window!=word(0x4cc0):raise ValueError('Review Story EnableWindow target is not main owner')
                review_dialog['mainEnabled']=bool(enabled);ret(4,1);return
            if imported==(3,134):
                value,index,window=review_args(3)
                if window not in review_dialog['windowWords'] or index not in (0,2):raise ValueError('Undeclared story window word')
                previous=review_dialog['windowWords'][window].get(index,0);review_dialog['windowWords'][window][index]=value
                ret(6,previous);return
            if imported==(3,133):
                index,window=review_args(2)
                if window in review_dialog['buttons'] and index in (0xfff8,0xfff4):
                    ret(4,review_dialog['buttons'][window] if index==0xfff8 else 1);return
                if window not in review_dialog['windowWords'] or index not in (0,2):raise ValueError('Undeclared story window word read')
                ret(4,review_dialog['windowWords'][window].get(index,0));return
            if imported==(1,51) and caller==(0x1cd7,segments[17]['address']>>4):
                instance,offset,selector=review_args(3)
                if (instance,offset,selector)!=(word(0x3d28),0x1faa,segments[17]['address']>>4):raise ValueError('Unexpected story button instance')
                cpu.reg_write(UC_X86_REG_DX,selector);ret(6,offset);return
            if imported==(3,135):
                index,window=review_args(2)
                if index!=0xfffc or window not in review_dialog['buttons']:raise ValueError('Undeclared story button proc read')
                cpu.reg_write(UC_X86_REG_DX,0xf000);ret(4,0xe000);return
            if imported==(3,136):
                selector,offset,index,window=review_args(4)
                if index!=0xfffc or window not in review_dialog['buttons']:raise ValueError('Undeclared story button proc replacement')
                cpu.reg_write(UC_X86_REG_DX,0xf000);ret(8,0xe000);return
            if imported==(3,91):
                control,window=review_args(2)
                owner=next((value for value in review_dialog['textWindows'] if value['handle']==window and value['alive']),None)
                if control!=1 or owner is None:raise ValueError('Undeclared story button lookup')
                ret(4,owner['button']);return
            if imported==(1,52) and caller[1]==segments[17]['address']>>4:
                ret(4,1);return
            if imported==(3,110):
                high,low,param,message,window=review_args(5)
                if window not in review_dialog['windowWords'] or message not in (0x10,0x111):
                    raise ValueError(f'Undeclared story posted message {(high,low,param,message,window)}')
                review_dialog['posted'].append((window,message,param,low,high));ret(10,1);return
            if imported==(3,107):
                high,low,param,message,window=review_args(5)
                if window not in review_dialog['windowWords']:raise ValueError('Undeclared story default window')
                if message==0x10:review_dialog['posted'].append((window,2,0,0,0))
                ret(10,0);return
            if imported==(3,37):
                offset,selector,window=review_args(3)
                if window not in review_dialog['buttons']:raise ValueError('Undeclared story button text')
                review_dialog['buttonText']=bytes(cpu.mem_read((selector<<4)+offset,32)).split(b'\0',1)[0].decode('latin1')
                ret(6,1);return
            if imported==(3,125):
                erase,low,high,window=review_args(4)
                if window not in review_dialog['windowWords']:raise ValueError('Undeclared story invalidation')
                if (high,low)!=(0,0):raise ValueError('Story host declares only full text invalidation')
                index=next(i for i,entry in enumerate(review_dialog['textWindows']) if entry['handle']==window)
                review_dialog['textWindows'][index]['dirty']=True
                review_dialog['paintCalls'].append(dict(operation='invalidate',index=index,
                    page=review_dialog['windowWords'][window].get(0,0),erase=bool(erase)))
                ret(8,1);return
            if imported in ((3,33),(3,39),(3,40)):
                offset,selector,window=review_args(3)
                index=next((i for i,entry in enumerate(review_dialog['textWindows']) if entry['handle']==window),None)
                if index is None:raise ValueError('Undeclared story paint window')
                entry=review_dialog['textWindows'][index];page=review_dialog['windowWords'][window].get(0,0)
                if imported==(3,33):
                    cpu.mem_write((selector<<4)+offset,struct.pack('<4h',*entry['clientRect']))
                    ret(6,1);return
                if imported==(3,39):
                    review_dialog['paintCalls'].append(dict(operation='begin',index=index,page=page,dirtyBefore=entry['dirty']))
                    cpu.mem_write((selector<<4)+offset,struct.pack('<HH4h',1,0,*entry['clientRect'])+bytes(20))
                    entry['dirty']=False
                else:review_dialog['paintCalls'].append(dict(operation='end',index=index,page=page))
                ret(6,1);return
            if imported==(3,85):
                flags,offset,selector,count,text_offset,text_selector,dc=review_args(7)
                if caller!=(0x1ef0,segments[17]['address']>>4) or flags!=0x810 or dc!=1:
                    raise ValueError('Undeclared story text DrawText caller')
                raw=bytes(cpu.mem_read((text_selector<<4)+text_offset,65535 if count==65535 else count))
                text=(raw.split(b'\0',1)[0] if count==65535 else raw).decode('latin1')
                window=struct.unpack('<H',cpu.mem_read(0xd0000+cpu.reg_read(UC_X86_REG_BP)+14,2))[0]
                index=next(i for i,entry in enumerate(review_dialog['textWindows']) if entry['handle']==window)
                review_dialog['textWindows'][index]['lastPaintText']=text
                review_dialog['paintCalls'].append(dict(operation='draw',index=index,page=review_dialog['windowWords'][window].get(0,0),text=text))
                ret(14,1);return
            if imported==(3,122):
                high,low,param,message,window,offset,selector=review_args(7)
                if window not in review_dialog['buttons'] or (offset,selector)!=(0xe000,0xf000):
                    raise ValueError('Undeclared original button proc forwarding')
                ret(14,0);return
            if review_dialog['activeCallback'] and imported==(3,101):
                low,high,param,message,control,window=review_args(6)
                if window!=0x7006:raise ValueError('Undeclared Review Story dialog HWND')
                if (control,message)==(0x64,0x401):
                    label=bytes(cpu.mem_read((high<<4)+low,256)).split(b'\0',1)[0].decode('latin1')
                    review_dialog['entries'].append(label)
                    cpu.reg_write(UC_X86_REG_DX,0);ret(12,len(review_dialog['entries'])-1);return
                if (control,message)==(0x439,0x407):
                    # Original INIT targets an absent control, leaving selection -1.
                    if (low,high,param)!=(0,0,0):raise ValueError('Unexpected Review Story initial selection')
                    ret(12,0);return
                if (control,message)==(0x64,0x409):
                    cpu.reg_write(UC_X86_REG_DX,0);ret(12,review_dialog['selection']&65535);return
                raise ValueError('Undeclared Review Story list message')
            if review_dialog['activeCallback'] and imported==(3,88):
                result,window=review_args(2)
                if (result,window)!=(0,0x7006):raise ValueError('Undeclared Review Story EndDialog')
                review_dialog['open']=False;ret(4,1);return
        if quantity_dialog is not None and imported is not None:
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            def quantity_args(count):return struct.unpack('<'+'H'*count,cpu.mem_read(args,count*2))
            caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
            if imported==(1,51) and caller==(0x11d5,segments[4]['address']>>4):
                instance,offset,selector=quantity_args(3)
                if (instance,offset,selector)!=(word(0x3d28),0x23b0,segments[6]['address']>>4):raise ValueError('Unexpected quantity procedure instance')
                cpu.reg_write(UC_X86_REG_DX,selector);ret(6,offset);return
            if imported==(1,52) and caller==(0x1236,segments[4]['address']>>4):
                if quantity_args(2)!=(0x23b0,segments[6]['address']>>4):raise ValueError('Unexpected quantity procedure release')
                ret(4);return
            if imported[0]==3:
                if machine['user_exports'] is None:
                    import xml.etree.ElementTree as ET
                    machine['user_exports']={int(e.attrib['ORDINAL']):e.attrib['NAME'] for e in ET.parse('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16/user.exports').getroot()}
                name=machine['user_exports'][imported[1]]
                if name=='DIALOGBOX' and caller==(0x122c,segments[4]['address']>>4):
                    offset,selector,parent,resource,resource_selector,instance=quantity_args(6)
                    if (offset,selector,parent,resource,resource_selector,instance)!=(0x23b0,segments[6]['address']>>4,1,0x137,0,word(0x3d28)):
                        raise ValueError('Unexpected original quantity resource137 dialog')
                    quantity_dialog.update(context=cpu.context_save(),started=True)
                    cpu.reg_write(UC_X86_REG_CS,segments[1]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0xf000);return
                if quantity_dialog['callback']:
                    if name=='SETDLGITEMTEXT':
                        offset,selector,control,window=quantity_args(4)
                        if (control,window)!=(105,0x7003):raise ValueError('Undeclared number edit control')
                        text=bytes(cpu.mem_read((selector<<4)+offset,256)).split(b'\0',1)[0].decode('latin1')
                        quantity_dialog['text']=text
                        if quantity_dialog['defaultText'] is None:quantity_dialog['defaultText']=text
                        ret(8,1);return
                    if name=='GETDLGITEMTEXT':
                        count,offset,selector,control,window=quantity_args(5)
                        if (count,control,window)!=(256,105,0x7003):raise ValueError('Undeclared number edit read')
                        raw=quantity_dialog['text'].encode('latin1').split(b'\0',1)[0][:count-1]
                        cpu.mem_write((selector<<4)+offset,raw+b'\0');ret(10,len(raw));return
                    if name=='GETCURSORPOS':
                        offset,selector=quantity_args(2);cpu.mem_write((selector<<4)+offset,struct.pack('<2h',0,0));ret(4);return
                    if name=='GETCLIENTRECT':
                        offset,selector,window=quantity_args(3)
                        if window!=0x7003:raise ValueError('Undeclared number dialog rectangle')
                        cpu.mem_write((selector<<4)+offset,struct.pack('<4h',0,0,160,80));ret(6,1);return
                    if name=='SETWINDOWPOS':
                        flags,height,width,y,x,after,window=quantity_args(7)
                        if window!=0x7003 or flags!=5:raise ValueError('Undeclared number dialog placement')
                        ret(14,1);return
                    if name=='ENDDIALOG':
                        result,window=quantity_args(2)
                        if window!=0x7003:raise ValueError('Undeclared number dialog completion')
                        quantity_dialog.update(ended=True,result=result,removeOriginal=bool(result) and bool(word(0x3d68)));ret(4,1);return
        if use_menus is not None or inventory_windows is not None:
            imported=env['stubs'].get(address)
            if imported is not None and imported[0]==3:
                if machine['user_exports'] is None:
                    import xml.etree.ElementTree as ET
                    exports=ET.parse('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16/user.exports').getroot()
                    machine['user_exports']={int(e.attrib['ORDINAL']):e.attrib['NAME'] for e in exports}
                args=0xd0000+cpu.reg_read(UC_X86_REG_SP)+4
                def read(count):return struct.unpack('<'+'H'*count,cpu.mem_read(args,count*2))
                def menu_text(selector,offset):
                    if selector==offset==0:return ''
                    pointer=(selector<<4)+offset
                    return bytes(cpu.mem_read(pointer,512)).split(b'\0',1)[0].decode('latin1')
                name=machine['user_exports'][imported[1]]
                if name=='SETWINDOWTEXT':
                    offset,selector,window=read(3)
                    whole_use_window_text.append(dict(window=window,text=menu_text(selector,offset)))
                def read_rect(selector,offset,count):
                    return list(struct.unpack('<'+'h'*count,cpu.mem_read((selector<<4)+offset,count*2)))
                def write_rect(selector,offset,values):
                    cpu.mem_write((selector<<4)+offset,struct.pack('<'+'H'*len(values),*(value&65535 for value in values)))
                if (request.get('operation') in ('terminal-phase','terminal-complete','terminal-window') or constructing_fixed) and name in ('SETSCROLLRANGE','SETSCROLLPOS') and read(5 if name=='SETSCROLLRANGE' else 4)[-1]==word(0x4eae):
                    # This is the separately bound main dungeon window, not an
                    # inventory child. Its actual import was observed above.
                    ret(10 if name=='SETSCROLLRANGE' else 8,1 if name=='SETSCROLLRANGE' else 0);return
                if inventory_windows is not None and inventory_windows.creating and name=='CHANGEMENU':
                    if read(6)[-1]!=0:raise ValueError('Startup menu mutation requires the declared absent system menu')
                    ret(12,0);return
                if inventory_windows is not None and inventory_windows.creating and name=='GETSYSTEMMENU':
                    ret(4,0);return  # Declared host has no system menu.
                if inventory_windows is not None and inventory_windows.creating and name=='LOADCURSOR':
                    ret(6,0x7800);return
                if inventory_windows is not None and inventory_windows.creating and name=='CREATEWINDOW':
                    values=read(15);parent=values[4]
                    first=word(0x4d88)==0
                    if menu_text(values[14],values[13])!=('Inventory' if first else 'Objlist'):
                        raise NotImplementedError('Startup CreateWindow class requires another native window procedure')
                    if first and list(values[5:7])!=list(reversed(inventory_windows.windows[inventory_windows.parent]['client'][2:])):
                        raise ValueError('Startup parent geometry differs from the declared host')
                    if not first and parent!=inventory_windows.parent:raise ValueError('Unexpected startup inventory child parent')
                    hwnd=inventory_windows.parent if first else max(inventory_windows.windows)+1
                    if not first:
                        signed=lambda value:value if value<32768 else value-65536
                        height,width,y,x=map(signed,values[5:9])
                        inventory_windows.add(dict(handle=hwnd,clientRect=[0,0,max(0,width),max(0,height)],
                            windowRect=[x,y,x+max(0,width),y+max(0,height)],clientOrigin=[x,y]),parent)
                        inventory_windows.windows[hwnd]['words']={}
                        inventory_windows.destroy_child_order.append(hwnd)
                    address=0xa8000+len(inventory_windows.windows)*64
                    cpu.mem_write(address,struct.pack('<15H',*values))
                    start_window_callbacks(dict(purge=30,result=hwnd,callbacks=[(hwnd,1)]+([] if first else [(hwnd,5)]),
                        procedureTargets={hwnd:(0,3 if first else 4)},
                        messageArgs={(hwnd,1):(address-0xa8000,0xa800,0),(hwnd,5):(values[6],values[5],0)}));return
                handled=(inventory_windows.dispatch(name,read,read_rect,write_rect) if inventory_windows is not None else None)
                if isinstance(handled,dict):
                    start_window_callbacks(handled);return
                if handled is None and use_menus is not None:handled=use_menus.dispatch(name,read,menu_text)
                if handled is not None:
                    if name=='DEFWINDOWPROC':cpu.reg_write(UC_X86_REG_DX,0)
                    ret(*handled);return
        if request.get('operation') in ('merchant-sale', 'merchant-buy', 'merchant-identify', 'inventory-transfer', 'item-drop'):
            imported = env['stubs'].get(address)
            if imported is not None and imported[0] == 3:
                ordinal = imported[1]
                sp = cpu.reg_read(UC_X86_REG_SP)
                args = 0xd0000 + sp + 4
                if ordinal == 191:  # CHILDWINDOWFROMPOINT: supplied semantic drop window.
                    ret(6, object_list_target_window); return
                if ordinal == 76:  # PTINRECT: semantic inventory-slot mouse hit only.
                    # Original1020:0c2e still scans all15 original rectangle pointers;
                    # original1068:0614, not this USER boundary, decides admissibility.
                    x, y, rectangle, selector = struct.unpack('<4H', cpu.mem_read(args, 8))
                    ret(8, int(inventory_target_slot is not None and selector == 0xd000 and
                               rectangle == 0x1d4 + inventory_target_slot * 10)); return
                if ordinal == 133:  # GETWINDOWWORD(HWND,index).
                    index, window = struct.unpack('<2H', cpu.mem_read(args, 4))
                    ret(4, sale_window_words.get((window, index), 0)); return
                if ordinal == 134:  # SETWINDOWWORD(HWND,index,value).
                    value, index, window = struct.unpack('<3H', cpu.mem_read(args, 6))
                    old = sale_window_words.get((window, index), 0)
                    sale_window_words[window, index] = value
                    ret(6, old); return
                if ordinal == 33:  # GETCLIENTRECT(HWND,LPRECT): two original 80px columns.
                    offset, selector, window = struct.unpack('<3H', cpu.mem_read(args, 6))
                    cpu.mem_write((selector << 4) + offset, struct.pack('<4H', 0, 0, 160, 400))
                    ret(6, 1); return
                if ordinal == 71: ret(2, 0); return  # SHOWCURSOR.
                if ordinal == 229: ret(2, object_list_target_window); return  # GETTOPWINDOW.
        if env['stubs'].get(address) == (3, 60):  # USER GETACTIVEWINDOW: declared active dialog/owner.
            ret(0,0x7002 if selector_dialog and selector_dialog.get('callback') else 0x7001 if church_dialog and church_dialog.get('activeCallback') else item_story_owner())
            return
        if env['stubs'].get(address) == (3, 110):  # USER POSTMESSAGE(HWND,UINT,WPARAM,LPARAM).
            sp = cpu.reg_read(UC_X86_REG_SP)
            low, high, command, message, window = struct.unpack('<5H', cpu.mem_read(0xd0000 + sp + 4, 10))
            if (message, command, low, high) != (0x111, 0x68, 0, 0):
                raise NotImplementedError('Native posted command is not connected to the headless step dispatcher')
            posted_messages.append(dict(window=window, message=message, command=command, parameter=0))
            ret(10, 1)
            return
        if score_environment is not None:
            score=score_environment;sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            def near_string(pointer):return bytes(cpu.mem_read(0xd0000+pointer,256)).split(b'\0',1)[0].decode('latin1')
            imported=env['stubs'].get(address)
            if imported==(3,1):
                flags=struct.unpack('<H',cpu.mem_read(args,2))[0]
                caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
                if flags!=0 or caller!=(0x2778,segments[1]['address']>>4):
                    raise NotImplementedError('Score environment permits only original26ec write-failure OK acknowledgement')
                # Original2778 ignores AX; the existing text observer below records
                # the actual failure notice. No Yes/No choice is synthesized.
            if imported==(1,47):ret(4,1);return  # Actual Castle module lookup.
            if imported==(1,49):
                count,offset,selector,module=struct.unpack('<4H',cpu.mem_read(args,8))
                if module!=1 or count<2:raise ValueError('Unexpected score module filename request')
                text=score['moduleFilename'].encode('ascii')[:count-1]
                cpu.mem_write((selector<<4)+offset,text+b'\0');ret(8,len(text));return
            if address==segments[2]['address']+0x01e0:
                pointer,mode_pointer=struct.unpack('<2H',cpu.mem_read(args,4));path=near_string(pointer);mode=near_string(mode_pointer)
                if path!=r'C:\COTW\castle1.scr':raise NotImplementedError(f'Unexpected original score filename {path!r}')
                if mode not in ('r+b','w+b'):raise NotImplementedError(f'Unexpected original score open mode {mode!r}')
                success=score['contents'] is not None and score['readOpenSuccess'] if mode=='r+b' else score['writeOpenSuccess']
                score['operations'].append(dict(operation='open',path=path,mode=mode,success=success))
                score['stream']=0x5f00 if success else None;score['position']=0
                if success and mode=='w+b':score['contents']=b''
                ret(0,score['stream'] or 0);return
            if address in (segments[2]['address']+0x0522,segments[2]['address']+0x05a4,segments[2]['address']+0x01fa,segments[2]['address']+0x02ea,segments[2]['address']+0x00bc):
                entry=address-segments[2]['address']
                if score['stream'] is None:raise ValueError('Score CRT operation without an open stream')
                if entry==0x0522:
                    stream,low,high,origin=struct.unpack('<4H',cpu.mem_read(args,8));offset=(high<<16)|low
                    if offset&0x80000000:offset-=0x100000000
                    if origin not in (0,1,2):raise ValueError('Invalid score file seek origin')
                    score['position']=(0 if origin==0 else score['position'] if origin==1 else len(score['contents']))+offset
                    if stream!=score['stream'] or score['position']<0:raise ValueError('Invalid score file seek stream/position')
                    score['operations'].append(dict(operation='seek',offset=offset,origin=origin,position=score['position']));ret(0,0);return
                if entry==0x05a4:
                    stream=struct.unpack('<H',cpu.mem_read(args,2))[0]
                    if stream!=score['stream']:raise ValueError('Invalid score tell stream')
                    cpu.reg_write(UC_X86_REG_DX,score['position']>>16);ret(0,score['position']&65535);return
                if entry in (0x01fa,0x02ea):
                    pointer,unit,count,stream=struct.unpack('<4H',cpu.mem_read(args,8));start=score['position']
                    if unit==0 or stream!=score['stream']:raise ValueError('Invalid score transfer unit/stream')
                    if entry==0x01fa:
                        raw=score['contents'][start:start+unit*count];cpu.mem_write(0xd0000+pointer,raw)
                    else:
                        raw=bytes(cpu.mem_read(0xd0000+pointer,unit*count));old=score['contents'];score['contents']=old[:start]+raw+old[start+len(raw):]
                    score['position']+=len(raw);score['operations'].append(dict(operation='read' if entry==0x01fa else 'write',bytes=len(raw),unit=unit,count=count));ret(0,len(raw)//unit);return
                stream=struct.unpack('<H',cpu.mem_read(args,2))[0]
                if stream!=score['stream']:raise ValueError('Invalid score close stream')
                score['operations'].append(dict(operation='close'));score['stream']=None;ret(0,0);return
        if disk_files and address == segments[2]['address'] + 0x01fa:
            sp = cpu.reg_read(UC_X86_REG_SP)
            pointer, unit, count, stream = struct.unpack('<4H', cpu.mem_read(0xd0000 + sp + 4, 8))
            fd = cpu.mem_read(0xd0000 + stream + 7, 1)[0]
            if fd in disk_fds:
                source = disk_files[disk_fds[fd]]
                start = disk_positions.setdefault(fd, 0)
                raw = source[start:start + unit * count]
                cpu.mem_write(0xd0000 + pointer, raw)
                disk_positions[fd] = start + len(raw)
                cache_file_operations.append(dict(operation='read',path=disk_fds[fd],offset=start,requested=unit*count,read=len(raw)))
                ret(0, len(raw) // unit)
                return
        if address == segments[2]['address'] + 0x02ea:  # Original CRT fwrite over the virtual disk file.
            sp = cpu.reg_read(UC_X86_REG_SP)
            pointer, unit, count, stream = struct.unpack('<4H', cpu.mem_read(0xd0000 + sp + 4, 8))
            fd = cpu.mem_read(0xd0000 + stream + 7, 1)[0]
            if fd in disk_fds:
                path = disk_fds[fd]
                start = disk_positions.setdefault(fd, 0)
                raw = bytes(cpu.mem_read(0xd0000 + pointer, unit * count))
                if cache_write_limit is not None:
                    raw = raw[:max(0, cache_write_limit - cache_write_bytes)]
                cache_write_bytes += len(raw)
                contents = bytearray(disk_files[path])
                if start + len(raw) > len(contents): contents.extend(bytes(start + len(raw) - len(contents)))
                contents[start:start + len(raw)] = raw
                disk_files[path] = bytes(contents)
                disk_positions[fd] = start + len(raw)
                cache_file_operations.append(dict(operation='write',path=path,offset=start,requested=unit*count,written=len(raw),result=len(raw)//unit if unit else 0))
                ret(0, len(raw) // unit if unit else 0)
                return
        if disk_files and address == segments[2]['address'] + 0x00bc:
            sp = cpu.reg_read(UC_X86_REG_SP)
            stream = struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0]
            fd = cpu.mem_read(0xd0000 + stream + 7, 1)[0]
            if fd in disk_fds:
                disk_positions.pop(fd, None)
                # Original CRT00bc tail01a0 releases this FILE slot; otherwise a
                # later reader spuriously allocates another process-local stream.
                cpu.mem_write(0xd0000 + stream + 6, b'\0')
                cache_file_operations.append(dict(operation='close',path=disk_fds.pop(fd),stream=stream))
                ret(0, 0)
                return
        if disk_files and address == segments[2]['address'] + 0x09dc:
            sp = cpu.reg_read(UC_X86_REG_SP)
            path_offset = struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0]
            path = bytes(cpu.mem_read(0xd0000 + path_offset, min(32, 65536 - path_offset))).split(b'\0')[0].decode('latin1').upper()
            if path in disk_files:
                cache_file_operations.append(dict(operation='delete',path=path,bytes=len(disk_files[path])))
                del disk_files[path]
                ret(0, 0)
                return
        if (request.get('operation') in ('level-enter','queued-movement') and request['input'].get('acknowledge') is False and
                address==segments[11]['address']+0x1d72):
            sp=cpu.reg_read(UC_X86_REG_SP)
            return_ip,return_cs,*args=struct.unpack('<6H',cpu.mem_read(0xd0000+sp,12))
            if (return_ip,return_cs)!=(0x789,segments[10]['address']>>4) or args!=[0,0x157,0x36a,word(0x4eae)]:
                raise ValueError('Level entry reached another native acknowledgement operation')
            pending_entry_ack=dict(titleId=0x157,textId=0x36a,owner=word(0x4eae),nativeEntry='1058:1d72')
            cpu.emu_stop()
            return
        if review_dialog is not None and address == segments[22]['address']:
            # 1088:1c4a WM_DESTROY has reached the original Save As entry.
            # Retain the call boundary; save-loop/file-host work has its own oracle.
            if request.get('operation') == 'review-story-command' and request['input'].get('saveResult') == 1:
                sp = cpu.reg_read(UC_X86_REG_SP)
                if struct.unpack('<2H', cpu.mem_read(0xd0000 + sp, 4)) != (0x1da9, segments[17]['address'] >> 4):
                    raise ValueError('Successful Save As stub requires the original story-window caller')
                ret(0, 1)
                return
            review_dialog['pendingSaveAs']=True
            cpu.emu_stop()
            return
        if address == segments[17]['address'] + 0x1aee:
            sp = cpu.reg_read(UC_X86_REG_SP)
            mode, page, parent = struct.unpack('<3H', cpu.mem_read(0xd0000 + sp + 4, 6))
            # 1088:1aee receives a page COUNT, not a two-value presentation mode.
            # 1080:070a effect a6 requests three pages starting at 12. Preserve
            # the original entry's single first-page history write below.
            if (review_dialog is not None and not (0<=page<=15 and 0<=mode<=3) or
                    review_dialog is None and (page<1 or page+mode>16)):
                raise ValueError(f'Invalid native story presentation count/page: {mode}/{page}')
            story_pages.append(dict(mode=mode, page=page, parent=parent))
            if review_dialog is None:
                cpu.mem_write(0xd0000 + 0x4d2e + page, b'\x01')
                ret(6)
                return
        if request.get('operation') in ('cursor-to-map','player-examine-host','cursor-command') and address == segments[11]['address'] + 0x66:
            cursor_projection_entries += 1
        if menu_cursor is not None and address in (segments[11]['address']+0x252,segments[21]['address']+0x7fd,segments[0]['address']+0xab7):
            cursor_preparation_events.append(dict(nativeEntry='1058:0252' if address==segments[11]['address']+0x252 else '10a8:07fd' if address==segments[21]['address']+0x7fd else '1000:0ab7',
                player=list(reversed(bytes(cpu.mem_read(0xd4d1c,2)))),queuedAction=word(0x32c),screenPoint=cursor_screen_point.copy()))
            if address==segments[11]['address']+0x252:return  # Execute original bytes instead of the inherited presentation-only skip.
        if cursor_screen_point is not None and address==segments[11]['address']+0x1c2:
            cursor_placement_entries += 1
        if request.get('operation') in ('player-disarm','player-examine') and address == segments[11]['address'] + 0x66:
            sp = cpu.reg_read(UC_X86_REG_SP)
            if disarm_cursor is not None:
                x_pointer, y_pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
                cpu.mem_write(0xd0000 + x_pointer, struct.pack('<H', disarm_cursor[0]))
                cpu.mem_write(0xd0000 + y_pointer, struct.pack('<H', disarm_cursor[1]))
            ret(4, int(disarm_cursor is not None))
            return
        if request.get('operation') == 'queued-door' and address == segments[11]['address'] + 0x66:
            sp = cpu.reg_read(UC_X86_REG_SP)
            x_pointer, y_pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
            x, y = request['input']['x'], request['input']['y']
            cpu.mem_write(0xd0000 + x_pointer, struct.pack('<H', x))
            cpu.mem_write(0xd0000 + y_pointer, struct.pack('<H', y))
            ret(4, 1)
            return
        if address == segments[16]['address'] + 0x70a:
            sp = cpu.reg_read(UC_X86_REG_SP)
            effect_dispatches.append(struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 14, 2))[0])
        if address == segments[11]['address'] + 0x1628:
            visibility_calls += 1
        if address == segments[20]['address'] + 0x1418:
            refresh_calls += 1
        if address == segments[20]['address'] + 0x1326:
            invalidation_calls += 1
        if address == segments[0]['address'] + 0x1e2e:
            sound_calls += 1
        if address == segments[21]['address'] + 0x3854:
            drawing_calls += 1  # Phase pixel-copy wrapper; same boundary as check_phase_cast.py.
            ret(2)
            return
        if address == segments[21]['address'] + 0x2096:
            drawing_calls += 1  # GDI-only animation; 10a8:2096 does not write gameplay state.
            ret(6)
            return
        if address == segments[21]['address'] + 0x1cb4:
            sp = cpu.reg_read(UC_X86_REG_SP)
            return_ip, return_cs = struct.unpack('<HH', cpu.mem_read(0xd0000 + sp, 4))
            if is_simple_icon_presentation_wait(return_cs, return_ip, segments[20]['address'] >> 4):
                presentation_wait_skips += 1
                ret(2)  # Exact RETF2 boundary; unknown callers retain original clock waits.
                return
        if address == segments[2]['address'] + 0xa38:
            animation_clock_calls += 1
            if clock_samples is None:
                raise ValueError('Active native animation requires explicit DOS clock samples')
            if clock_index == len(clock_samples):
                raise ValueError('Animation clock sample stream exhausted')
            centiseconds = clock_samples[clock_index]
            clock_index += 1
            hour, centiseconds = divmod(centiseconds, 360000)
            minute, centiseconds = divmod(centiseconds, 6000)
            second, hundredth = divmod(centiseconds, 100)
            sp = cpu.reg_read(UC_X86_REG_SP)
            target = struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0]
            cpu.mem_write(0xd0000 + target, bytes((hour, minute, second, hundredth)))
            ret(0)
            return
        if address == segments[9]['address'] + 0x57e:
            status_calls += 1
            return  # Do not invoke the legacy hook's status-update shortcut.
        if pending_random and address == pending_random[-1][0]:
            return_address, before, bound = pending_random.pop()
            append_random_draw(before, bound, return_address)
        if address == segments[11]['address'] + 0x314:
            sp = cpu.reg_read(UC_X86_REG_SP)
            ip, cs, bound = struct.unpack('<3H', cpu.mem_read(0xd0000 + sp, 6))
            pending_random.append(((cs << 4) + ip, random_state(), bound))
        if address == segments[9]['address'] + 0xca:
            sp = cpu.reg_read(UC_X86_REG_SP)
            mode, pointer = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
            messages.append(bytes(cpu.mem_read(0xd0000 + pointer, min(4096, 65536-pointer))).split(b'\0')[0].decode('latin1'))
            ret(4)
            return
        if (use_menus is not None and address == segments[9]['address'] + 0x298 and
                ('target' in request['input'] or request['input'].get('cancel'))):
            args=0xd0000+cpu.reg_read(UC_X86_REG_SP)+4
            if struct.unpack('<2H',cpu.mem_read(args,4))[1]==0x206:
                # Observe original prompt producer before its formatter00ca; queued
                # return combat can append messages AFTER it within the whole caller.
                whole_use_prompt_indices.append(len(messages))
        if address == segments[21]['address'] + 0x1e5c and spell_menu_dialog is None:
            slots = struct.unpack('<10h', cpu.mem_read(0xd081c, 20))
            cpu.mem_write(0xd081a, struct.pack('<H', max((index + 1 for index, slot in enumerate(slots) if slot >= 0), default=0)))
            # Original1f94 RETF: callers include FAR1008:336c, not only
            # same-segment PUSHCS/CALL. A near return executes unrelated code.
            ret(0)
            return
        if address == segments[11]['address'] + 0x14ac:
            if len(native_spell_choices) == len(scripted_spell_choices) and not observe_spell_choice:
                raise ValueError('Native level-up requires another scripted spell choice')
            level = word(0x4d04)
            tier = max(1, level >> 1)
            table = bytes(cpu.mem_read(0xd063a, 432))
            choices = []
            for index in range(32):
                if table[index * 12 + 2] > tier: break
                if table[index * 12 + 4] == 255: choices.append(index)
            if len(native_spell_choices) == len(scripted_spell_choices):
                return  # Execute original MakeProcInstance/DialogBox, stopping at its blocking boundary.
            choice = scripted_spell_choices[len(native_spell_choices)]
            if choice not in choices:
                raise ValueError(f'Spell {choice} is not an eligible native level-up choice: {choices}')
            native_spell_choices.append(choice)
            sp = cpu.reg_read(UC_X86_REG_SP) - 6
            cpu.mem_write(0xd0000 + sp, struct.pack('<3H', 0x14e9, segments[11]['address'] >> 4, choice))
            cpu.reg_write(UC_X86_REG_SP, sp)
            cpu.reg_write(UC_X86_REG_CS, segments[21]['address'] >> 4)
            cpu.reg_write(UC_X86_REG_IP, 0)
            return
        if address == segments[0]['address'] + 0x1e46:
            ret(0)  # The step interface has no pending native window messages.
            return
        if address in env['stubs']:
            module, ordinal = env['stubs'][address]
            if observe_spell_choice:
                sp=cpu.reg_read(UC_X86_REG_SP)
                return_ip,return_cs=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
                if module==1 and ordinal==51 and (return_cs,return_ip)==(segments[11]['address']>>4,0x14bd):
                    instance,offset,selector=struct.unpack('<3H',cpu.mem_read(0xd0000+sp+4,6))
                    if (instance,offset,selector)!=(word(0x3d28),0x2308,segments[6]['address']>>4):
                        raise ValueError('Unexpected native level-up dialog procedure')
                    cpu.reg_write(UC_X86_REG_DX,selector);ret(6,offset);return
                if module==3 and (return_cs,return_ip)==(segments[11]['address']>>4,0x14e2):
                    import xml.etree.ElementTree as ET
                    if machine['user_exports'] is None:
                        machine['user_exports']={int(e.attrib['ORDINAL']):e.attrib['NAME'] for e in ET.parse('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16/user.exports').getroot()}
                    if machine['user_exports'][ordinal]=='DIALOGBOX':
                        args=struct.unpack('<6H',cpu.mem_read(0xd0000+sp+4,12))
                        if args!=(0x2308,segments[6]['address']>>4,item_story_owner(),0x133,0,word(0x3d28)):
                            raise ValueError('Unexpected native level-up dialog boundary')
                        table=bytes(cpu.mem_read(0xd063a,432));choices=[]
                        for index in range(32):
                            if table[index*12+2]>max(1,word(0x4d04)>>1):break
                            if table[index*12+4]==255:choices.append(index)
                        if item_story_host:review_dialog['modalOwners'].append(dict(resource=0x133,parent=args[2],boundary='1058:14dd before DialogBox INIT'))
                        pending_spell_choice=dict(level=word(0x4d04),choices=choices,context=cpu.context_save(),address=address)
                        cpu.emu_stop();return
            sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
            return_ip,return_cs=struct.unpack('<HH',cpu.mem_read(0xd0000+sp,4))
            def selector_args(count):return struct.unpack('<'+'H'*count,cpu.mem_read(args,count*2))
            learned_selector=request.get('operation')=='spell-immediate' and request['input'].get('index') in (10,17)
            selector_caller_supported=timed_selector_caller or learned_selector or request.get('operation','turn')=='item-use-command' or church_dialog is not None and church_dialog.get('activeCallback')
            if selector_caller_supported and module==1 and ordinal==51 and (return_cs,return_ip)==(segments[6]['address']>>4,0x1c2):
                instance,offset,selector=selector_args(3)
                if (instance,offset,selector)!=(word(0x3d28),0x210,segments[6]['address']>>4):
                    raise ValueError('Unexpected resource131 procedure instance')
                cpu.reg_write(UC_X86_REG_DX,selector);ret(6,offset);return
            if selector_caller_supported and module==1 and ordinal==52 and (return_cs,return_ip)==(segments[6]['address']>>4,0x1f8):
                if selector_args(2)!=(0x210,segments[6]['address']>>4):raise ValueError('Unexpected resource131 procedure release')
                ret(4);return
            if module==3 and (selector_caller_supported and (return_cs,return_ip)==(segments[6]['address']>>4,0x1eb) or selector_dialog is not None and selector_dialog.get('callback')):
                if machine['user_exports'] is None:
                    import xml.etree.ElementTree as ET
                    machine['user_exports']={int(e.attrib['ORDINAL']):e.attrib['NAME'] for e in ET.parse('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16/user.exports').getroot()}
                name=machine['user_exports'][ordinal]
                if name=='DIALOGBOX' and (return_cs,return_ip)==(segments[6]['address']>>4,0x1eb):
                    parent=0x7001 if church_dialog and church_dialog.get('activeCallback') else item_story_owner()
                    if selector_args(6)!=(0x210,segments[6]['address']>>4,parent,0x131,0,word(0x3d28)):
                        raise ValueError('Unexpected resource131 dialog caller')
                    if item_story_host:review_dialog['modalOwners'].append(dict(resource=0x131,parent=parent,boundary='1030:01e6 before DialogBox INIT'))
                    mode=word(0x3d66)
                    if mode not in (15,25) or learned_selector and mode!=(15 if request['input']['index']==10 else 25):raise NotImplementedError('Resource131 selector mode is not recovered for this caller')
                    selector_dialog=dict(context=cpu.context_save(),mode=mode,entries=[],ended=False,result=None,selected=-1,callback=False,initialized=False,confirmation=None)
                    if mode==25 and church_dialog is not None:church_dialog['selector']=selector_dialog
                    cpu.reg_write(UC_X86_REG_CS,segments[1]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0xf000);return
                if selector_dialog is not None and selector_dialog['callback']:
                    if name=='SENDDLGITEMMESSAGE':
                        low,high,param,message,control,window=selector_args(6)
                        if (window,control)!=(0x7002,100):raise ValueError('Undeclared resource131 list')
                        if message==0x401:
                            label=bytes(cpu.mem_read((high<<4)+low,1024)).split(b'\0',1)[0].decode('latin1')
                            selector_dialog['entries'].append(label);cpu.reg_write(UC_X86_REG_DX,0);ret(12,len(selector_dialog['entries'])-1);return
                        if message==0x409:
                            selected=selector_dialog['selected'];cpu.reg_write(UC_X86_REG_DX,65535 if selected<0 else 0);ret(12,selected&65535);return
                        raise NotImplementedError('Unrecovered resource131 list message')
                    if name=='ENDDIALOG':
                        result,window=selector_args(2)
                        if window!=0x7002:raise ValueError('Undeclared resource131 selector completion')
                        selector_dialog.update(ended=True,result=result);ret(4,1);return
            if church_dialog is not None:
                sp=cpu.reg_read(UC_X86_REG_SP);args=0xd0000+sp+4
                def church_args(count):return struct.unpack('<'+'H'*count,cpu.mem_read(args,count*2))
                if module==1 and ordinal==51:
                    return_ip,return_cs=struct.unpack('<HH',cpu.mem_read(0xd0000+sp,4))
                    instance,offset,selector=church_args(3)
                    if ((return_cs,return_ip)!=(segments[17]['address']>>4,0x5d1) or
                        (offset,selector)!=(0xa38,segments[6]['address']>>4) or instance!=word(0x3d28)):
                        raise NotImplementedError('Unrecovered MakeProcInstance caller outside1088:059c temple entry')
                    cpu.reg_write(UC_X86_REG_DX,selector);ret(6,offset);return
                if module==1 and ordinal==52 and church_dialog['context'] is not None:
                    return_ip,return_cs=struct.unpack('<HH',cpu.mem_read(0xd0000+sp,4))
                    offset,selector=church_args(2)
                    if (return_cs,return_ip)!=(segments[17]['address']>>4,0x5fb) or (offset,selector)!=(0xa38,segments[6]['address']>>4):
                        raise ValueError('Unexpected temple procedure instance release')
                    ret(4);return
                if module==3:
                    if machine['user_exports'] is None:
                        import xml.etree.ElementTree as ET
                        machine['user_exports']={int(e.attrib['ORDINAL']):e.attrib['NAME'] for e in ET.parse('/home/robin/.local/opt/ghidra_12.1.4_PUBLIC/Ghidra/Features/Base/data/symbols/win16/user.exports').getroot()}
                    name=machine['user_exports'][ordinal]
                    if name=='DIALOGBOX':
                        return_ip,return_cs=struct.unpack('<HH',cpu.mem_read(0xd0000+sp,4))
                        offset,selector,parent,resource,resource_selector,instance=church_args(6)
                        if ((return_cs,return_ip)!=(segments[17]['address']>>4,0x5f4) or
                            (offset,selector,resource,resource_selector)!=(0xa38,segments[6]['address']>>4,0x136,0) or
                            parent!=word(0x4eae) or instance!=word(0x3d28)):
                            raise NotImplementedError(('Unrecovered dialog outside temple resource136',hex(return_cs),hex(return_ip),church_args(6)))
                        church_dialog['context']=cpu.context_save()
                        cpu.reg_write(UC_X86_REG_CS,segments[1]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0xf000)
                        return
                    if church_dialog.get('activeCallback'):
                        if name=='GETDLGITEM':
                            control,window=church_args(2)
                            if window!=0x7001 or control not in (*range(0xcc,0xd8),0xaf,2):
                                raise ValueError('Undeclared temple control')
                            ret(4,0x9000+control);return
                        if name=='ENABLEWINDOW':
                            enabled,control=church_args(2)
                            if not 0x9000<=control<0xa000:raise ValueError('Undeclared temple control HWND')
                            church_dialog['enabled'][control-0x9000]=bool(enabled);ret(4,1);return
                        if name=='CHECKRADIOBUTTON':
                            selected,last,first,window=church_args(4)
                            if window!=0x7001:raise ValueError('Undeclared temple radio group HWND')
                            ret(8,1);return
                        if name=='SENDDLGITEMMESSAGE':
                            low,high,param,message,control,window=church_args(6)
                            if (low,high,message,window)!=(1,0,0x404,0x7001) or (control,param) not in ((0xaf,0),(2,1)):
                                raise NotImplementedError('Unrecovered temple control message beyond BM_SETSTYLE')
                            cpu.reg_write(UC_X86_REG_DX,0);ret(12);return
                        if name=='SETFOCUS':
                            control,=church_args(1)
                            if control!=0x9002:raise ValueError('Undeclared temple focus control')
                            ret(2);return
                        if name=='ENDDIALOG':
                            result,window=church_args(2)
                            if (result,window)!=(0,0x7001):raise ValueError('Undeclared temple dialog completion')
                            church_dialog['ended']=True;ret(4,1);return
            if module == 1 and ordinal == 97:  # GETTEMPFILENAME for virtual level-cache streams.
                sp = cpu.reg_read(UC_X86_REG_SP)
                output_offset, output_segment, token, prefix_offset, prefix_segment, drive = struct.unpack('<6H', cpu.mem_read(0xd0000 + sp + 4, 12))
                prefix = bytes(cpu.mem_read((prefix_segment << 4) + prefix_offset, 3)).split(b'\0')[0]
                if prefix != b'cw' or drive & 0xff:
                    raise NotImplementedError('Unrecovered native temporary-file prefix or drive')
                if token == 0:
                    for _ in range(65535):
                        token=next_disk_cache
                        next_disk_cache=1 if token==65535 else token+1
                        if f'CW{token:04X}.TMP' not in disk_files:break
                    else:raise NotImplementedError('Virtual temporary-file token space exhausted')
                    disk_files[f'CW{token:04X}.TMP'] = b''
                    cache_file_operations.append(dict(operation='create',path=f'CW{token:04X}.TMP',token=token))
                path = f'CW{token:04X}.TMP'
                cpu.mem_write((output_segment << 4) + output_offset, path.encode('ascii') + b'\0')
                ret(12, token)
                return
            if module == 1 and ordinal == 74:  # OPENFILE for the virtual cache stream.
                sp = cpu.reg_read(UC_X86_REG_SP)
                style, _, _, path_offset, path_segment = struct.unpack('<5H', cpu.mem_read(0xd0000 + sp + 4, 10))
                path = bytes(cpu.mem_read((path_segment << 4) + path_offset, 32)).split(b'\0')[0].decode('ascii').upper()
                if style == 0 and path not in disk_files:
                    cache_file_operations.append(dict(operation='open-missing',path=path))
                    ret(10, 0xffff)
                    return
                if style not in (0, 0x1002) or path not in disk_files:
                    raise NotImplementedError('Unrecovered native temporary-file open mode or path')
                if style == 0x1002: disk_files[path] = b''
                fd = next(candidate for candidate in range(4, 256) if candidate not in disk_fds)
                disk_fds[fd] = path
                disk_positions[fd] = 0
                ret(10, fd)
                return
            if module == 1 and ordinal == 132:  # GETWINFLAGS is a Win16 presentation/platform query.
                ret(0)
                return
            if module == 1 and ordinal == 102:  # DOS3CALL clock queries use the managed driver's pinned local time.
                function = cpu.reg_read(UC_X86_REG_AX) >> 8
                set_clock_result(function)
                ret(0, cpu.reg_read(UC_X86_REG_AX))
                return
            if module == 2 and ordinal == 128:
                sp = cpu.reg_read(UC_X86_REG_SP)
                denominator, numerator, number = struct.unpack('<3h', cpu.mem_read(0xd0000 + sp + 4, 6))
                negative = (number ^ numerator ^ denominator) & 0x8000
                divisor = abs(denominator)
                product = abs(number) * abs(numerator) + (49152 if divisor == 32768 else divisor // 2)
                success = divisor != 0 and product // divisor < 32768
                result = (-(product // divisor) if negative else product // divisor) if success else (0x8000 if negative else 0x7fff)
                ret(6, result & 0xffff)
                cpu.reg_write(UC_X86_REG_DX, int(success))
                return
            if module == 2 and ordinal in (4, 19, 20, 23, 31, 44, 54, 69):
                lengths = {4: 4, 19: 6, 20: 6, 23: 18, 31: 10, 44: 4, 54: 8, 69: 2}
                purge = lengths[ordinal]
                if ordinal == 31: animation_pixel_calls += 1
                ret(purge, 0x6666 if ordinal == 54 else 1)
                return
            if module == 3 and ordinal == 1:  # USER MESSAGEBOX; preserve gameplay text, omit the dialog.
                sp = cpu.reg_read(UC_X86_REG_SP)
                text_offset, text_selector = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 10, 4))
                pointer = text_selector * 16 + text_offset
                messages.append(bytes(cpu.mem_read(pointer, min(4096, 0x100000 - pointer))).split(b'\0')[0].decode('latin1'))
                style = struct.unpack('<H', cpu.mem_read(0xd0000 + sp + 4, 2))[0] & 0xf
                if observe_special_modal and struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4)) == (0x1daf,segments[11]['address']>>4):
                    bp=cpu.reg_read(UC_X86_REG_BP)
                    parent=struct.unpack('<2H',cpu.mem_read(0xd0000+bp+2,4))
                    arguments=struct.unpack('<3H',cpu.mem_read(0xd0000+bp+6,6))
                    if parent==(0x1870,segments[17]['address']>>4) and arguments==(0,0x157,0x36b):
                        if special_modals or pending_random:raise RuntimeError('Expected one completed-RNG highway modal boundary')
                        special_modals.append(dict(state=snapshot_state(),messages=list(messages),randomDraws=list(draws)))
                if selector_dialog is not None and selector_dialog.get('callback') and style==4:
                    caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
                    if caller!=(0x29a,segments[6]['address']>>4):raise NotImplementedError('Selector question outside1030:0295')
                    title_offset,title_selector=struct.unpack('<2H',cpu.mem_read(0xd0000+sp+6,4))
                    title=bytes(cpu.mem_read((title_selector<<4)+title_offset,512)).split(b'\0',1)[0].decode('latin1')
                    text=messages.pop()  # Exactly observed1030:0295 resource37b UI event, not gameplay text.
                    selector_questions.append(dict(title=title,text=text))
                    selector_dialog['confirmation']=dict(title=title,text=text,context=cpu.context_save(),address=address)
                    cpu.emu_stop();return
                if identification_dialog is not None and style==4:
                    caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
                    if caller!=(0x12ce,segments[4]['address']>>4):
                        raise NotImplementedError('Identification question outside original1020:12c9')
                    identification_dialog['text']=messages[-1]
                    identification_dialog['fee']=struct.unpack('<I',cpu.mem_read(0xd0000+cpu.reg_read(UC_X86_REG_BP)-6,4))[0]
                    if 'proceed' not in request['input']:
                        identification_dialog['pending']=True
                        identification_dialog['address']=address
                        cpu.emu_stop();return
                    identification_dialog['answered']=True
                    ret(12,6 if request['input']['proceed'] else 7);return
                if purchase_dialog is not None and style==4:
                    caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
                    if caller!=(0x13c4,segments[4]['address']>>4):
                        raise NotImplementedError('Purchase question outside original1020:13bf')
                    purchase_dialog['text']=messages[-1]
                    purchase_dialog['price']=struct.unpack('<I',cpu.mem_read(0xd0000+cpu.reg_read(UC_X86_REG_BP)-6,4))[0]
                    if 'proceed' not in request['input']:
                        purchase_dialog['pending']=True
                        purchase_dialog['context']=cpu.context_save()
                        purchase_dialog['address']=address
                        cpu.emu_stop()  # Retain original caller at its actual MessageBox boundary.
                        return
                    purchase_dialog['answered']=True
                    ret(12,6 if request['input']['proceed'] else 7)
                    return
                if church_dialog is not None and church_dialog.get('activeCallback') and style == 4:
                    caller=struct.unpack('<2H',cpu.mem_read(0xd0000+sp,4))
                    if caller!=(0x1daf,segments[11]['address']>>4) or not 0xd3<=word(0xcc2)<=0xd6:
                        raise NotImplementedError('Unrecovered Temple question outside1030:0cdc ->1058:1d72')
                    answers=request['input'].get('confirmations',[])
                    index=church_dialog['confirmationIndex']
                    if index==len(answers):
                        church_dialog['confirmationPending']=True
                        cpu.emu_stop()  # Original MessageBox reached; no return or payment yet.
                        return
                    church_dialog['confirmationIndex']+=1
                    ret(12,6 if answers[index] else 7)
                    return
                ret(12, (6 if request.get('input', {}).get('proceed', True) else 7) if style in (3, 4) else 1)
                return
            if module == 3 and ordinal == 70 and request.get('operation') in ('player-disarm','player-examine'):
                # SETCURSORPOS takes y,x on the Pascal stack. Retain only its logical tile.
                sp = cpu.reg_read(UC_X86_REG_SP)
                y, x = struct.unpack('<2h', cpu.mem_read(0xd0000 + sp + 4, 4))
                disarm_default = [x // 32 + word(0x3d84), y // 32 + word(0x4be8)]
                ret(4, 1)
                return
            if module == 3 and ordinal == 17:  # GETCURSORPOS: provide the requested map tile's center.
                sp = cpu.reg_read(UC_X86_REG_SP)
                point, selector = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp + 4, 4))
                if request.get('operation') in ('cursor-to-map','player-examine-host'):
                    screen = request['input']['screenPoint']
                    cursor_host_calls.append(dict(api='GetCursorPos',point=list(screen)))
                else:
                    x, y = magic_arrow_target
                    left, top = word(0x3d84), word(0x4be8)
                    screen = [(x-left)*32+16,(y-top)*32+16]
                cpu.mem_write((selector << 4) + point, struct.pack('<2h', *screen))
                ret(4, 1)
                return
            if module == 3 and ordinal in (28, 29):  # Explicit host translation; legacy component hosts retain origin zero.
                if request.get('operation') in ('cursor-to-map','player-examine-host'):
                    sp=cpu.reg_read(UC_X86_REG_SP)
                    point,selector,window=struct.unpack('<3H',cpu.mem_read(0xd0000+sp+4,6))
                    if ordinal!=29 or window!=0x1234:raise ValueError('Undeclared cursor host conversion')
                    screen=struct.unpack('<2h',cpu.mem_read((selector<<4)+point,4));origin=request['input']['clientOrigin']
                    client=[(screen[i]-origin[i]+32768)%65536-32768 for i in range(2)]
                    cursor_host_calls.append(dict(api='ScreenToClient',window=window,point=client))
                    cpu.mem_write((selector<<4)+point,struct.pack('<2h',*client))
                ret(6, 1)
                return
            if module == 3 and ordinal in (18, 19):  # SETCAPTURE / RELEASECAPTURE: cursor presentation boundary.
                ret(2 if ordinal == 18 else 0, 0 if ordinal == 18 else 1)
                return
            if module == 3 and ordinal == 109:  # Peek without removing the declared input.
                sp = cpu.reg_read(UC_X86_REG_SP)
                _, maximum, minimum, _, _, _ = struct.unpack('<6H', cpu.mem_read(0xd0000 + sp + 4, 12))
                if rest_input is not None and (minimum, maximum) == (0x100, 0x100): rest_polls[0] += 1
                match = rest_input is not None and rest_polls[0] >= rest_input['afterAdvances'] and (
                    rest_input['kind'] == 'keyboard' and (minimum, maximum) == (0x100, 0x100) or
                    rest_input['kind'] == 'mouse' and (minimum, maximum) == (0x201, 0x209))
                ret(12, int(match))
                return
            if module == 3 and ordinal == 107:  # DEFWINDOWPROC: window-chain fallback has no gameplay result here.
                ret(10, 0)
                return
            if module == 3 and ordinal == 104 and request.get('operation') in ('player-examine','player-examine-host','spell-immediate'):
                if request.get('operation')!='spell-immediate':examine_beeps.append(word(cpu.reg_read(UC_X86_REG_SP)+4))
                ret(2,1)
                return
            if module == 3 and ordinal == 71:  # SHOWCURSOR is presentation-only.
                ret(2, 0)
                return
            if module == 3 and ordinal == 61:  # SCROLLWINDOW redraws the scrolled client area.
                ret(14, 1)
                return
            if module == 3 and ordinal in (66, 68):
                ret(2 if ordinal == 66 else 4, 1)
                return
            if module == 1 and ordinal in (15, 16, 17, 18, 19, 20):
                sp = cpu.reg_read(UC_X86_REG_SP)
                args = 0xd0000 + sp + 4
                if ordinal == 15:
                    size, high, flags = struct.unpack('<3H', cpu.mem_read(args, 6))
                    return_ip, return_cs = struct.unpack('<2H', cpu.mem_read(0xd0000 + sp, 4))
                    if fail_initial_cache_allocation and (return_cs, return_ip) == (segments[22]['address'] >> 4, 0x1ced):
                        # Native-only OS failure injection: original10b0:1ce8 owns its disk fallback.
                        fail_initial_cache_allocation = False
                        ret(6, 0)
                        return
                    if size == 0 or high != 0 or flags != 0x42:
                        raise NotImplementedError(f'Unrecovered GlobalAlloc form: {size}, {high}, {flags:#x}')
                    occupied_cache_handles = {struct.unpack_from('<H', data, 0x3d8c + level * 36)[0]
                                              for level in range(22)}
                    while global_handle_next in global_blocks or global_handle_next in occupied_cache_handles:
                        global_handle_next += 2
                    handle = global_handle_next
                    global_handle_next += 2
                    segment, pointer = reserve_global(size)
                    global_blocks[handle] = [segment, pointer, size, 0]
                    cpu.mem_write((segment << 4) + pointer, bytes(size))
                    ret(6, handle)
                elif ordinal == 16:
                    flags, size, high, handle = struct.unpack('<4H', cpu.mem_read(args, 8))
                    if size == 0 or high != 0 or flags != 0x42 or handle not in global_blocks:
                        raise NotImplementedError('Unrecovered GlobalReAlloc form')
                    segment, pointer, old_size, locks = global_blocks[handle]
                    if locks: raise ValueError('GlobalReAlloc while locked')
                    raw = bytes(cpu.mem_read((segment << 4) + pointer, min(size, old_size)))
                    new_segment, new_pointer = reserve_global(size)
                    cpu.mem_write((new_segment << 4) + new_pointer, raw + bytes(max(0, size - old_size)))
                    global_blocks[handle] = [new_segment, new_pointer, size, 0]
                    ret(8, handle)
                elif ordinal == 17:
                    handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
                    if handle not in global_blocks: raise ValueError(f'GlobalFree of unknown handle {handle:#x}')
                    if global_blocks[handle][3]: raise ValueError('GlobalFree while locked')
                    del global_blocks[handle]
                    ret(2, 0)
                elif ordinal == 18:
                    handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
                    if handle not in global_blocks: raise ValueError(f'GlobalLock of unknown handle {handle:#x}')
                    segment, pointer, size, locks = global_blocks[handle]
                    global_blocks[handle][3] += 1
                    ret(2, pointer)
                    cpu.reg_write(UC_X86_REG_DX, segment)
                elif ordinal == 19:
                    handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
                    if handle not in global_blocks or global_blocks[handle][3] == 0:
                        raise ValueError(f'GlobalUnlock without a matching lock: {handle:#x}')
                    global_blocks[handle][3] -= 1
                    ret(2, int(global_blocks[handle][3] != 0))
                else:
                    handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
                    if handle not in global_blocks: raise ValueError(f'GlobalSize of unknown handle {handle:#x}')
                    size = global_blocks[handle][2]
                    cpu.reg_write(UC_X86_REG_DX, size >> 16)
                    ret(2, size & 0xffff)
                return
            if module==1 and ordinal==10:
                handle=struct.unpack('<H',cpu.mem_read(0xd0000+cpu.reg_read(UC_X86_REG_SP)+4,2))[0]
                if handle not in heap:raise ValueError('LocalSize requires an actual retained local allocation')
                ret(2,heap[handle][1]);return
            if module == 1 and ordinal in (5, 6, 7):
                sp = cpu.reg_read(UC_X86_REG_SP)
                args = 0xd0000 + sp + 4
                if ordinal in (5,6) and queue_allocation_return is not None and queue_allocation_outcomes is not None:
                    if not queue_allocation_outcomes:raise ValueError('Missing scheduled queue allocation outcome')
                    if not queue_allocation_outcomes.pop(0):ret(4 if ordinal==5 else 6,0);return
                if ordinal == 5:
                    length, flags = struct.unpack('<2H', cpu.mem_read(args, 4))
                    if flags != 0x42:
                        raise NotImplementedError('Unrecovered local allocation flags')
                    handle = allocate_handle()
                    pointer = reserve(length, handle)
                    heap[handle] = (pointer, length)
                    write_handle_entry(handle, pointer)
                    cpu.mem_write(0xd0000 + pointer, bytes(length))
                    if allocation_trace is not None:
                        allocation_trace.append(dict(operation='alloc', handle=handle, length=length, caller=allocation_caller()))
                    ret(4, handle)
                elif ordinal == 6:
                    flags, length, handle = struct.unpack('<3H', cpu.mem_read(args, 6))
                    if flags != 0x42:
                        raise NotImplementedError('Unrecovered local resize flags')
                    pointer, old = heap[handle]
                    raw = bytes(cpu.mem_read(0xd0000 + pointer, min(old, length)))
                    pointer = reserve(length, handle)
                    heap[handle] = (pointer, length)
                    write_handle_entry(handle, pointer)
                    cpu.mem_write(0xd0000 + pointer, raw + bytes(max(0, length-old)))
                    if allocation_trace is not None:
                        allocation_trace.append(dict(operation='realloc', handle=handle, oldLength=old, length=length, caller=allocation_caller()))
                    ret(6, handle)
                else:
                    handle = struct.unpack('<H', cpu.mem_read(args, 2))[0]
                    if handle == 0:
                        ret(2, 0)
                        return
                    if allocation_trace is not None:
                        allocation_trace.append(dict(operation='free', handle=handle, caller=allocation_caller()))
                    write_handle_entry(handle, 0)
                    del heap[handle]
                    ret(2, 0)
                return
        original_hook(cpu, address, size, user)

    # Explicit partial component choices retain the existing headless selector
    # contract; whole item commands execute real resource131 callbacks below.
    if not timed_selector_caller and request.get('operation','turn') != 'item-use-command' and not (request.get('operation')=='spell-immediate' and request['input'].get('index') in (10,17)):
        identify_choice='identifyIndex' in request['input'] or request['input'].get('cancelIdentify')
        curse_choice='removeCurseIndex' in request['input'] or request['input'].get('cancelRemoveCurse')
        if identify_choice and curse_choice:
            raise NotImplementedError('Mixed selector modes require the whole item-use-command callback envelope')
        if identify_choice or curse_choice:
            mode=15 if identify_choice else 25
            if request['input'].get('cancelIdentify' if identify_choice else 'cancelRemoveCurse'):
                selector=b'\xc7\x06\x66\x3d\x00\x00\x31\xc0\xca\x02\x00'
            else:
                index=request['input']['identifyIndex' if identify_choice else 'removeCurseIndex']
                if type(index)is not int or not 0<=index<=65535:raise ValueError('Invalid selector index')
                selector=(b'\xc7\x06\x66\x3d'+struct.pack('<H',mode)+b'\x6a\x00\x68'+struct.pack('<H',index)+
                    b'\x6a'+bytes([mode])+b'\x9a'+struct.pack('<HH',0x0708,segments[6]['address']>>4)+
                    b'\xc7\x06\x66\x3d\x00\x00\xca\x02\x00')
            cpu.mem_write(segments[6]['address']+0x019c,selector)
    cpu.hook_add(UC_HOOK_CODE, hook)
    if trace_level_entry_clock:
        def trace_entry_stack_write(cpu, access, address, size, value, user):
            if level_entry_stack_target is not None and address < level_entry_stack_target + 4 and address + size > level_entry_stack_target:
                level_entry_stack_writes.append({'cs': cpu.reg_read(UC_X86_REG_CS), 'ip': cpu.reg_read(UC_X86_REG_IP),
                                                 'offset': address - level_entry_stack_target, 'size': size, 'value': value})
        cpu.hook_add(UC_HOOK_MEM_WRITE, trace_entry_stack_write)
    def selector_callback(message,command=0,notification=0):
        sentinel=segments[1]['address']+0xf000
        cpu.mem_write(0xdf800,struct.pack('<7H',0xf000,segments[1]['address']>>4,0,notification,command,message,0x7002))
        cpu.reg_write(UC_X86_REG_SP,0xf800);cpu.reg_write(UC_X86_REG_BP,0xfc00)
        cpu.reg_write(UC_X86_REG_CS,segments[6]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0x210)
        selector_dialog['callback']=True
        try:cpu.emu_start(segments[6]['address']+0x210,sentinel,count=10_000_000)
        finally:selector_dialog['callback']=False
        if cpu.reg_read(UC_X86_REG_IP)!=0xf000 and selector_dialog['confirmation'] is None:raise RuntimeError('Resource131 selector callback did not return')

    def initialize_selector():
        if selector_dialog['initialized']:return
        selector_callback(0x110);selector_dialog['initialized']=True
        selector_dialog['eligibleHandles']=[]
        for row in range(len(selector_dialog['entries'])):
            saved=cpu.context_save();stack=bytes(cpu.mem_read(0xdf400,0xc00));game=bytes(cpu.mem_read(0xd0000,0x6000))
            cpu.mem_write(0xdf800,struct.pack('<5H',0xf000,segments[1]['address']>>4,selector_dialog['mode'],row,0x7002))
            cpu.reg_write(UC_X86_REG_SP,0xf800);cpu.reg_write(UC_X86_REG_BP,0xfc00)
            cpu.reg_write(UC_X86_REG_CS,segments[6]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0x708)
            cpu.emu_start(segments[6]['address']+0x708,segments[1]['address']+0xf000,count=1_000_000)
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Selector index diagnostic did not return')
            selector_dialog['eligibleHandles'].append(cpu.reg_read(UC_X86_REG_AX))
            if bytes(cpu.mem_read(0xd0000,0x6000))!=game:raise RuntimeError('Selector diagnostic changed gameplay data')
            cpu.mem_write(0xdf400,stack);cpu.context_restore(saved)

    def validate_selector_choice(choice):
        if choice is None or type(choice)is int and 0<=choice<=65535:return
        if isinstance(choice,dict):
            if set(choice)=={'proceed'} and type(choice['proceed'])is bool:return
            if (set(choice)<= {'command','index'} and choice.get('command') in ('ok','double-click') and
                    (choice.get('index') is None or type(choice['index'])is int and 0<=choice['index']<=65535)):return
        raise ValueError('Selector decision requires an index, null Cancel, command/index, or explicit proceed')

    def complete_selector(choice):
        nonlocal selector_dialog
        validate_selector_choice(choice)
        if isinstance(choice,dict) and 'proceed' in choice:
            question=selector_dialog['confirmation']
            if question is None:raise ValueError('No pending selector question')
            cpu.context_restore(question['context']);ret(12,6 if choice['proceed'] else 7)
            selector_dialog['confirmation']=None;selector_dialog['callback']=True
            try:cpu.emu_start((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP),segments[1]['address']+0xf000,count=10_000_000)
            finally:selector_dialog['callback']=False
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Selector question continuation did not return')
        else:
            if selector_dialog['confirmation'] is not None:raise ValueError('Resolve the pending selector question first')
            index=choice.get('index') if isinstance(choice,dict) else choice
            if index is not None and not 0<=index<len(selector_dialog['entries']):
                raise ValueError('Selection index is not an original resource131 list entry')
            selector_dialog['selected']=-1 if index is None else index
            command=choice.get('command') if isinstance(choice,dict) else None
            selector_callback(0x111,100 if command=='double-click' else 1 if isinstance(choice,dict) or choice is not None else 2,
                2 if command=='double-click' else 0)
        if not selector_dialog['ended']:return None
        finished=selector_dialog
        cpu.context_restore(finished['context']);ret(12,finished['result']);selector_dialog=None
        cpu.emu_start((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP),segments[1]['address']+0xf000,count=100_000_000)
        if cpu.reg_read(UC_X86_REG_IP)!=0xf000 and pending_spell_choice is None and pending_entry_ack is None:
            raise RuntimeError('Original resource131 caller continuation did not return')
        return dict(entries=list(finished['entries']),eligibleHandles=finished['eligibleHandles'],result=finished['result'])

    def run_selector_decisions(inputs, require_used=True):
        decisions={15:inputs.get('identifySelections',[None] if inputs.get('cancelIdentify') else [inputs['identifyIndex']] if 'identifyIndex' in inputs else []),
            25:inputs.get('removeCurseSelections',[None] if inputs.get('cancelRemoveCurse') else [inputs['removeCurseIndex']] if 'removeCurseIndex' in inputs else [])}
        for choices in decisions.values():
            if not isinstance(choices,list):raise ValueError('Selector decisions must be a list')
            for choice in choices:validate_selector_choice(choice)
        decision_indices=timed_selector_decision_indices if timed_selector_caller else {15:0,25:0}
        completed_selectors={15:identify_selectors,25:remove_curse_selectors}
        while selector_dialog is not None:
            initialize_selector();mode=selector_dialog['mode'];index=decision_indices[mode]
            if index==len(decisions[mode]):break
            finished=complete_selector(decisions[mode][index]);decision_indices[mode]+=1
            if finished is not None:completed_selectors[mode].append(finished)
        if require_used and any(decision_indices[mode]!=len(choices) for mode,choices in decisions.items()):raise ValueError('Unused selector decisions')

    def call_observing_spell_choice(number,entry,args):
        # Full mana recovery on earned floors can exceed100 million native instructions.
        high_handles=operation=='mana-rest' and max(records,default=0)<0xf000 and max(records,default=0)>=0xd800
        if operation=='mana-rest' and max(records,default=0)>=0xf000:
            raise ValueError('Native mana-rest stack cannot safely clear retained handles')
        try:env['call'](number,entry,args,instruction_budget=200_000_000 if operation=='mana-rest' else 100_000_000,stack_top=0xf800 if high_handles else 0xe000)
        except RuntimeError:
            if pending_entry_ack is not None and ((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP))==segments[11]['address']+0x1d72:
                return False
            if pending_spell_choice is None or ((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP))!=pending_spell_choice['address']:
                raise
            # Retain CPU at the actual blocking resource133 DialogBox import;
            # neither a default choice nor the enclosing caller tail has run.
            return False
        if timed_selector_caller and selector_dialog is not None:
            run_selector_decisions(request['input'], require_used=False)
        return selector_dialog is None and pending_spell_choice is None and pending_entry_ack is None

    operation = request.get('operation', 'turn')
    turn_result = None
    use_command_menu = None
    whole_initial_result = None
    if operation=='cursor-command':
        inputs=request['input']
        if set(inputs)!={'action','screenPoint','clientOrigin'} or type(inputs['action'])is not int or inputs['action'] not in (*range(0x0b,0x18),0x1b):
            raise ValueError('Cursor command requires action0b..17/1b, screenPoint and clientOrigin')
        for name in ('screenPoint','clientOrigin'):
            point=inputs[name]
            if not isinstance(point,list) or len(point)!=2 or any(type(value)is not int or not -32768<=value<=32767 for value in point):
                raise ValueError('Cursor command host points must be signed16 pairs')
        if word(0x4eae)!=0x1234:raise ValueError('Cursor command requires declared main HWND1234')
        if word(0x330)!=0:raise NotImplementedError('Native1038:04a4 inherited repeat requires its potentially unbounded caller continuation;1058:0ff6 is the nearby-object scan')
        env['call'](8,0x04a4,[inputs['action']],instruction_budget=100_000_000)
    elif operation=='cursor-to-map':
        inputs=request['input']
        if set(inputs)!={'screenPoint','clientOrigin'}:raise ValueError('Cursor projection requires only screenPoint/clientOrigin')
        for name in ('screenPoint','clientOrigin'):
            point=inputs[name]
            if not isinstance(point,list) or len(point)!=2 or any(type(v)is not int or not -32768<=v<=32767 for v in point):
                raise ValueError('Cursor host points must be signed16 pairs')
        if word(0x4eae)!=0x1234:raise ValueError('Cursor projection requires declared HWND1234')
        sentinel=struct.pack('<2H',0x7a7a,0x6b6b);cpu.mem_write(0xdf000,sentinel)
        env['call'](12,0x0066,[0xf000,0xf002])
        output=bytes(cpu.mem_read(0xdf000,4));inside=cpu.reg_read(UC_X86_REG_AX)!=0
        if not inside and output!=sentinel:raise AssertionError('Original0066 wrote output on failure')
        x,y=struct.unpack('<2h',output);cursor_projection=dict(x=x,y=y) if inside else None
    elif operation=='construct-fixed-state':
        for reg,value in ((UC_X86_REG_CS,segments[1]['address']>>4),(UC_X86_REG_DS,0xd000),
                (UC_X86_REG_SS,0xd000),(UC_X86_REG_BP,0xf800),(UC_X86_REG_SP,0xf000)):
            cpu.reg_write(reg,value)
        cpu.emu_start(segments[1]['address']+0x3194,segments[1]['address']+0x32f7,count=1_000_000)
        if cpu.reg_read(UC_X86_REG_IP)!=0x32f7:raise RuntimeError('Original player initializer did not reach32f7')
        if request['input'].get('startupInventory',False):
            if inventory_windows is None:raise ValueError('Startup inventory requires an explicit successful window host')
            for offset,value in ((0x4128,inventory_windows.windows[inventory_windows.parent]['client'][2]),(0x412a,inventory_windows.windows[inventory_windows.parent]['client'][3])):
                cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
            cpu.emu_start(segments[1]['address']+0x32f7,segments[1]['address']+0x3313,count=1_000_000)
            if cpu.reg_read(UC_X86_REG_IP)!=0x3313:raise RuntimeError('Original startup did not reach post-funding3313')
            if starting_dialog is not None:
                starting_dialog['handle']=max(inventory_windows.windows)+1
                if starting_dialog['handle']>65535:raise ValueError('Startup dialog HWND space exhausted')
                cpu.mem_write(0xdf806,struct.pack('<H',0x1234))  # Original caller HWND argument at SS:BP+6.
                cpu.emu_start(segments[1]['address']+0x3313,segments[1]['address']+0x3359,count=1_000_000)
                if cpu.reg_read(UC_X86_REG_IP)!=0x3359 or not starting_dialog['ended']:raise RuntimeError('Original starting spell caller did not finish')
        env['call'](11,0,[])
        # Declared existing opening-world recipe host context, before real0494.
        for offset,value in ((0x495e,27),(0x4d68,28),(0x3d84,0),(0x4be8,0),(0x4dde,27),(0x3cf6,28),
                (0x336,0),(0x334,0),(0x33a,0),(0x338,0),(0x4eae,0x1234)):
            cpu.mem_write(0xd0000+offset,struct.pack('<H',value))
        env['call'](11,0x494,[0,request['input']['entry'],request['input']['area']],instruction_budget=100_000_000)
        if request['input'].get('activateInput',False):env['call'](1,0x1e96,[1])
    elif operation=='score-update':
        env['call'](2,0x27ba,[],instruction_budget=100_000_000)
    elif operation in ('terminal-cleanup','terminal-phase','terminal-complete','terminal-window'):
        if operation=='terminal-cleanup' and request['input']:raise ValueError('Terminal cleanup takes empty input')
        if operation=='terminal-phase' and (set(request['input'])!={'phase'} or type(request['input']['phase']) is not int or request['input']['phase'] not in (5,6,7)):
            raise ValueError('Terminal phase requires phase5,6or7')
        if word(0x4d88) and inventory_windows is None:
            raise NotImplementedError('Terminal cleanup parent destruction requires declared BEFORE inventoryWindowContext')
        if operation=='terminal-cleanup':env['call'](2,0x336c,[],instruction_budget=100_000_000)
        elif operation=='terminal-phase':env['call'](1,0x1e96,[request['input']['phase']],instruction_budget=100_000_000)
        else:
            if operation=='terminal-window':env['call'](1,0x0b72,[0,0,0,15,word(0x4eae)],instruction_budget=100_000_000)
            else:env['call'](2,0x35b8,[],instruction_budget=100_000_000)
            for action in request['input'].get('highScoreActions',[]):
                if action=='dispatch-posted':
                    pending=list(score_posted);score_posted.clear()
                    messages_to_send=[(item['message'],item['command']) for item in pending if score_window['open']]
                else:
                    if not score_window['open']:raise ValueError('High-score action requires an open declared score window')
                    messages_to_send=[(15,0)] if action=='paint' else [(0x111,2 if action=='reset' else 1)] if action in ('reset','done') else [(16,0)]
                for message,command in messages_to_send:
                    if action=='dispatch-posted' and not score_window['open']:continue
                    score_callback_active=True;score_painting=message==15
                    if score_painting:score_paints.append(dict(beginWindow=0,beginSucceeded=False,endWindow=None,lines=[]))
                    score_callbacks.append(dict(handle=score_context['handle'],message=message,nativeEntry='1008:2a74'))
                    try:env['call'](2,0x2a74,[0,0,command,message,score_context['handle']],instruction_budget=100_000_000)
                    finally:score_painting=False;score_callback_active=False

    elif operation=='rune-begin':
        if request['input']:raise ValueError('Direct Rune producer takes no item, queue or future-destination input')
        env['call'](17,0x070a,[0,0,0,0,0,126])
    elif operation == 'container-open':
        handle = request['input']['container']
        if type(handle) is not int or handle not in heap:
            raise ValueError('Container must name a retained native record')
        raw = bytes(cpu.mem_read(0xd0000 + heap[handle][0], heap[handle][1]))
        if len(raw) < 40 or not raw[9] & 0x80:
            raise ValueError('Selected record is not a container')
        # Successful headless object-list creation: retain the original0298 frame and
        # execute its03bf gameplay tail. Window/layout/menu handles are presentation.
        entry = segments[5]['address'] + 0x0298
        prologue = bytes(cpu.mem_read(entry, 15))
        cpu.mem_write(entry, prologue + b'\xe9' + struct.pack('<h', 0x03bf - (0x0298 + 18)))
        env['call'](6, 0x0298, [0, handle, 0])
    elif operation == 'trap-trigger':
        if set(request['input'])-{'spellChoices','animationClockCentiseconds','localDateTime'}:raise ValueError('Trap trigger takes optional spell-choice/clock host inputs')
        x, y = data[0x4d1d], data[0x4d1c]
        cell = 0xce2 + (y * 64 + x) * 3
        tile, _, index = bytes(cpu.mem_read(0xd0000 + cell, 3))
        handle = word(0x4960 + index * 2)
        category = cpu.mem_read(segments[20]['address'] + 0x10f + tile * 4, 1)[0]
        if category != 11 or index == 0 or handle not in heap or heap[handle][1] < 5:
            raise ValueError('Trap trigger requires a current category11 tile and retained trap record')
        call_observing_spell_choice(18, 0x0b70, [])
    elif operation == 'fountain-drink':
        if set(request['input'])-{'animationClockCentiseconds','localDateTime','spellChoices'}:raise ValueError('Fountain drink accepts clock and spell-choice inputs')
        call_observing_spell_choice(18,0x2134,[])
    elif operation == 'floor-pickup':
        if request['input']:raise ValueError('Floor pickup takes no input')
        env['call'](8,0x04a4,[28])
    elif operation == 'free-hand':
        env['call'](8, 0x0e2e, [])
    elif operation == 'item-drop':
        if set(request['input'])-{'handle','quantityText','localDateTime'}:
            raise ValueError('Drop accepts an actual bag handle and optional quantity text/null Cancel')
        object_list_target_window=3
        env['call'](5,0x0ed0,[0,0,2])
    elif operation == 'inventory-transfer':
        inputs = request['input'];handle = inputs.get('handle');destination = inputs.get('destination')
        origin=transfer_context['sourceKind']
        raw=bytes(cpu.mem_read(0xd0000+heap[handle][0],heap[handle][1]))

        object_list_target_window=transfer_context['targetWindow'] if destination in ('belt','container') else 1
        if destination in ('belt','container'):
            sale_window_words[(object_list_target_window,0)]=transfer_context['targetRow']
        inventory_target_slot=7 if destination=='hand' else 13 if destination=='bag' else inputs['slot'] if destination=='equipment' else None
        slot=inputs.get('slot',0)
        if destination=='container' and 'slot' not in inputs:
            target=inputs['targetHandle'];target_raw=bytes(cpu.mem_read(0xd0000+heap[target][0],heap[target][1]))
            slot=struct.unpack_from('<H',target_raw,36)[0]
        x,y=(slot%2*80+40,slot//2*80+40) if destination in ('belt','container') else (0,0)
        source_window=1 if origin in ('hand','equipment') else transfer_context['sourceRow']+2
        if origin not in ('hand','equipment'):sale_window_words[(source_window,0)]=transfer_context['sourceRow']
        env['call'](5,0x0ed0,[x,y,source_window])
    elif operation=='merchant-identify':
        context=identification_context
        object_list_target_window=context['targetWindow']
        sale_window_words[(context['targetWindow'],0)]=context['targetRow']
        try:env['call'](5,0x0ed0,[0,0,context['sourceWindow']])
        except RuntimeError:
            if not identification_dialog['pending'] or ((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP))!=identification_dialog['address']:
                raise
    elif operation=='merchant-buy':
        inputs=request['input'];handle=inputs.get('handle');shop=word(0x5ae)
        if (set(inputs)-{'handle','proceed','localDateTime','quantityText'} or
                type(handle)is not int or ('proceed'in inputs and type(inputs['proceed'])is not bool) or
                ('quantityText' in inputs and inputs['quantityText'] is not None and type(inputs['quantityText']) is not str) or
                shop not in (0,1,4,5,6,7) or data[0x4eb6]!=2):
            raise ValueError('Buy requires actual retail stock and optional explicit yes/no decision')
        stock=word(0x52e+shop*14);player=word(0x4dea)
        if stock not in heap or player not in heap:raise ValueError('Buy requires actual stock and player')
        def record_bytes(h):return bytes(cpu.mem_read(0xd0000+heap[h][0],heap[h][1]))
        bag=struct.unpack_from('<H',record_bytes(player),108)[0]
        if bag not in heap:raise ValueError('Buy requires an actual bag')
        stock_raw=record_bytes(stock);count=struct.unpack_from('<H',stock_raw,36)[0]
        children=[struct.unpack_from('<H',stock_raw,43+i*5)[0] for i in range(count)]
        if children.count(handle)!=1:raise ValueError('Buy requires uniquely owned stock item')
        purchase_dialog['stockHandle']=stock
        selected=children.index(handle);rows=bytearray(34)
        for index,owner in ((0,stock),(1,bag)):
            offset=index*17;struct.pack_into('<H',rows,offset,index+2);rows[offset+10]=2;rows[offset+11]=1-index
            struct.pack_into('<HH',rows,offset+13,selected if index==0 else 65535,owner)
        for offset,value in {0x4b60:bytes(rows),0x4cbc:struct.pack('<H',2),0x4d88:struct.pack('<H',1),
                0x4914:bytes(2),0x1c6:struct.pack('<H',selected),0x1c8:struct.pack('<H',selected),
                0x4d8c:struct.pack('<H',handle),0x4ebc:struct.pack('<H',1)}.items():
            cpu.mem_write(0xd0000+offset,value)
        try:env['call'](5,0x0ed0,[0,0,2])
        except RuntimeError:
            if not purchase_dialog['pending'] or ((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP))!=purchase_dialog['address']:
                raise
    elif operation == 'merchant-sale':
        handle = request['input'].get('handle')
        shop = word(0x5ae)
        if shop not in (0, 1, 3, 4, 5, 6, 7) or type(request['input'].get('proceed')) is not bool:
            raise ValueError('Sale requires a retail/junk merchant and a yes/no decision')
        stock = 0 if shop == 3 else word(0x52e + shop * 14)
        if shop != 3 and stock not in heap:
            raise ValueError('Retail sale requires the merchant stock record')
        # This state is normally supplied by the original object-list windows and
        # mouse-down selection. Execute the WHOLE original drag-release operation.
        context=merchant_sale_context(request['state'],request['input'])
        object_list_target_window=context['targetWindow']
        sale_window_words[(context['targetWindow'],0)]=context['targetRow']
        if context['sourceRow'] is not None:
            sale_window_words[(context['sourceWindow'],0)]=context['sourceRow']
        for offset,value in context['before'].items():cpu.mem_write(0xd0000+offset,value)
        if request.get('nativeWindowCaller') is True:
            request_window=context['sourceWindow']
            if request_window != 1: raise ValueError('Native inventory-window release requires a fixed-slot source')
            cpu.mem_write(0xd0098, struct.pack('<H', 4))  # Original mouse-down owns the drag.
            env['call'](4, 0, [0, 0, 0, 0x202, request_window])
        else:
            env['call'](5, 0x0ed0, [0, 0, context['sourceWindow']])
    elif operation == 'item-name-command':
        inputs=request['input'];handle=inputs.get('handle');text=inputs.get('text')
        if type(handle) is not int or not 0<=handle<=65535 or text is not None and type(text) is not str or set(inputs)-{'handle','text','selectionContext'}:
            raise ValueError('Name Object requires handle, explicit text/null Cancel and optional selectionContext')
        if text is not None:
            try:text.encode('latin1')
            except UnicodeEncodeError as error:raise ValueError('Name Object edit text must be Latin1') from error
        context=inputs.get('selectionContext')
        if context is None:
            player=word(0x4dea)
            if player not in heap:raise ValueError('Name Object requires retained player inventory')
            raw=bytes(cpu.mem_read(0xd0000+heap[player][0],heap[player][1]))
            matches=[slot for slot in range(15) if struct.unpack_from('<H',raw,43+slot*5)[0]==handle]
            if len(matches)!=1:raise ValueError('Name Object handle requires one fixed player slot or explicit selectionContext')
            context={'fixedSlot':matches[0]}
        if not isinstance(context,dict) or set(context) not in ({'fixedSlot'},{'activeRow'}):
            raise ValueError('Name Object selectionContext is fixedSlot or activeRow')
        if 'fixedSlot' in context:
            slot=context['fixedSlot']
            if type(slot) is not int or not 0<=slot<15:raise ValueError('Name Object fixedSlot must be0..14')
            cpu.mem_write(0xd4914,struct.pack('<H',0xffff));cpu.mem_write(0xd4156,struct.pack('<H',slot))
        else:
            row=context['activeRow']
            if type(row) is not int or not 0<=row<word(0x4cbc):raise ValueError('Name Object activeRow must exist in retained window list')
            cpu.mem_write(0xd4914,struct.pack('<H',row))
        env['call'](6,0x143a,[],instruction_budget=100_000_000)
    elif operation == 'spell-menu-command':
        inputs=request['input']
        if set(inputs)!={'assignments','close'} or type(inputs['close'])is not bool or not isinstance(inputs['assignments'],list):
            raise ValueError('Spell Menu requires assignments and boolean close')
        learned=sum(cpu.mem_read(0xd063e+index*12,1)[0] not in (254,255) for index in range(32))
        for assignment in inputs['assignments']:
            if not isinstance(assignment,dict) or set(assignment)!={'slot','choice'} or type(assignment['slot'])is not int or not -1<=assignment['slot']<10 or type(assignment['choice'])is not int or not -1<=assignment['choice']<=learned:
                raise ValueError('Spell Menu assignment requires slot-1..9 and right-list choice-1..learned32count')
        env['call'](1,0x019c,[0,0,0xd1,0x111,word(0x4cc0)],instruction_budget=100_000_000)
    elif operation == 'character-details-command':
        inputs=request['input'];text=inputs.get('text')
        if not {'text'}<=set(inputs) or set(inputs)-{'text','attributes'} or type(inputs.get('attributes',False))is not bool or text is not None and type(text)is not str:
            raise ValueError('Character details requires explicit name text or null Cancel')
        if text is not None:
            text=text.split('\0',1)[0]
            try:text.encode('latin1')
            except UnicodeEncodeError as error:raise ValueError('Character name must be Latin1') from error
        env['call'](1,0x019c,[0,0,0xbc,0x111,word(0x4cc0)],instruction_budget=100_000_000)
    elif operation == 'gameplay-options-command':
        inputs=request['input']
        if set(inputs)!={'checks'}:raise ValueError('Gameplay Options requires checks (seven booleans or null INIT-only)')
        checks=inputs['checks']
        if checks is not None and (not isinstance(checks,list) or len(checks)!=7 or any(type(check) is not bool for check in checks)):
            raise ValueError('Gameplay Options requires seven checkbox booleans')
    elif operation in ('review-story-command','story-text-command'):
        inputs=request['input']
        allowed = {'actions', 'saveResult', 'wholeCaller'} if operation == 'review-story-command' else {'actions'}
        if not {'actions'} <= set(inputs) <= allowed or not isinstance(inputs['actions'],list) or ('saveResult' in inputs and (type(inputs['saveResult']) is not int or inputs['saveResult'] != 1)):
            raise ValueError('Story text host requires a parameterized actions array')
        if 'wholeCaller' in inputs and (inputs['wholeCaller'] is not True or inputs.get('saveResult') != 1):
            raise ValueError('Whole Review caller requires a declared successful Save As return')
        if inputs.get('wholeCaller'):
            env['call'](1,0x019c,[0,0,0xcf,0x111,word(0x4cc0)],instruction_budget=100_000_000)
            if review_dialog['callerContext'] is None:raise RuntimeError('Review Story did not open its original dialog')
    elif operation=='quantity-select':
        handle=request['input']['handle'];source=request['input']['sourceContainer']
        if 'restoreToSource' in request['input'] and type(request['input']['restoreToSource']) is not bool:raise ValueError('Quantity restoreToSource must be boolean')
        if handle not in heap or source not in heap:raise ValueError('Quantity core requires retained owned records')
        raw=bytes(cpu.mem_read(0xd0000+heap[handle][0],heap[handle][1]));parent=bytes(cpu.mem_read(0xd0000+heap[source][0],heap[source][1]))
        if not raw[9]&8 or len(parent)<40 or not parent[9]&128:raise ValueError('Quantity core requires actual quantity child/container')
        children=[struct.unpack_from('<H',parent,43+i*5)[0] for i in range(struct.unpack_from('<H',parent,36)[0])]
        if handle not in children:raise ValueError('Quantity source does not own the selected child')
        cpu.mem_write(0xd3d66,struct.pack('<3H',handle,int(parent[:2]==bytes((16,13))),source))
        quantity_dialog.update(core=True,started=True)
    elif operation == 'inventory-merge':
        env['call'](14,0x0572,[request['input']['destination'],request['input']['source']])
    elif operation == 'container-empty':
        env['call'](14,0x1d74,[request['input']['handle']])
    elif operation == 'currency-wallet':
        env['call'](12,0x16b6,[])
    elif operation == 'currency-change':
        inputs=request['input'];mode=inputs.get('mode')
        if mode not in ('pay','credit','collect','transfer'):raise ValueError('Unknown original currency operation')
        if mode=='transfer':
            source=inputs.get('handle');player_pointer=heap[word(0x4dea)][0]
            purse=struct.unpack('<H',cpu.mem_read(0xd0000+player_pointer+113,2))[0]
            if source not in heap or not purse:raise ValueError('Purse transfer requires retained source and destination purses')
            env['call'](14,0x1834,[purse,source])
        elif mode=='collect':
            handle=inputs.get('handle');player_pointer=heap[word(0x4dea)][0]
            purse=struct.unpack('<H',cpu.mem_read(0xd0000+player_pointer+113,2))[0]
            if type(handle) is not int or handle not in heap or not purse:
                raise ValueError('Currency collect requires an actual purse and coin handle')
            env['call'](14,0x179a,[purse,handle])
        else:
            amount=inputs.get('amount')
            if type(amount) is not int or not 0<=amount<=0xffffffff:raise ValueError('Currency amount must be uint32')
            if mode=='pay':env['call'](12,0x176a,[amount&65535,amount>>16])
            else:
                index=inputs.get('index')
                if type(index) is not int or not 0<=index<4:raise ValueError('Currency denomination must be0..3')
                env['call'](12,0x18f6,[index,amount&65535,amount>>16])
    elif operation == 'bank-deposit':
        if request['input']:
            raise ValueError('Bank deposit takes no input')
        env['call'](18, 0x035c, [])
    elif operation == 'church-visit':
        if request['input'].get('action') not in (*range(1,9),*range(43,51)) or type(request['input'].get('close',True)) is not bool:
            raise ValueError('Temple visit requires an ordinary entry action and close decision')
        if not isinstance(request['input'].get('confirmations',[]),list) or any(type(value) is not bool for value in request['input'].get('confirmations',[])):
            raise ValueError('Temple confirmations must be explicit Yes/No decisions')
        decisions=request['input'].get('removeCurseSelections',[])
        if not isinstance(decisions,list):raise ValueError('Remove Curse selections must be a list')
        for choice in decisions:validate_selector_choice(choice)
        env['call'](8,0x04a4,[request['input']['action']])
    elif operation == 'bank-visit':
        if type(request['input'].get('proceed')) is not bool or request['input'].get('action') not in (*range(1,9), *range(43,51)):
            raise ValueError('Bank visit requires the yes/no decision')
        env['call'](8, 0x04a4, [request['input']['action']])
    elif operation == 'container-take':
        source, handle = request['input']['container'], request['input']['handle']
        if source not in heap or handle not in heap:
            raise ValueError('Unresolved transfer record')
        source_pointer = heap[source][0]
        source_raw = bytes(cpu.mem_read(0xd0000 + source_pointer, heap[source][1]))
        incoming = bytes(cpu.mem_read(0xd0000 + heap[handle][0], heap[handle][1]))
        if source_raw[:2] == bytes((16,13)) or incoming[9] & 8:
            raise NotImplementedError('1030:23b0 quantity selection/purse transfer is not recovered')
        children = [struct.unpack_from('<H', source_raw, 43 + index * 5)[0]
                    for index in range(struct.unpack_from('<H', source_raw, 36)[0])]
        slot = children.index(handle)
        player = word(0x4dea)
        bag = struct.unpack('<H', cpu.mem_read(0xd0000 + heap[player][0] + 43 + 13 * 5, 2))[0]
        env['call'](14, 0x06d4, [slot, source, handle])
        env['call'](14, 0x0162, [1, 65535, bag, handle])
        if cpu.reg_read(UC_X86_REG_AX) == 0:
            env['call'](14, 0x0162, [0, slot if source_raw[9] & 0x40 else 65535, source, handle])
        env['call'](12, 0x10b8, [100, 0])
        env['call'](12, 0x0bb0, [0, cpu.reg_read(UC_X86_REG_AX)])
    elif operation == 'level-enter':
        level, entry = request['input'].get('level'), request['input'].get('entry')
        if type(level) is not int or not 0 <= level <= 21 or type(entry) is not int or entry not in (*range(6), 65535):
            raise ValueError('Invalid level transition input')
        if 'acknowledge' in request['input'] and type(request['input']['acknowledge']) is not bool:
            raise ValueError('Level-entry acknowledgement decision must be boolean')
        call_observing_spell_choice(11,0x0494,[0,entry,level])

    elif operation == 'sort-pack':
        if request['input']:raise ValueError('Sort Pack takes no gameplay arguments')
        env['call'](14,0x1b7c,[])
    elif operation == 'sort-pack-command':
        if request['input']:raise ValueError('Sort Pack menu command takes no gameplay arguments')
        call_observing_spell_choice(1,0x019c,[0,0,0xb6,0x111,word(0x4eae)])
    elif operation == 'player-door':
        inputs = request['input']
        action, x, y = inputs.get('action'), inputs.get('x'), inputs.get('y')
        if type(action) is not int or action not in (11, 22, 24) or type(x) is not int or not 0 <= x < 64 or type(y) is not int or not 0 <= y < 64:
            raise ValueError('Invalid player door input')
        env['call'](9, {11: 0x88e, 22: 0x9d4, 24: 0xaee}[action], [x, y])
    elif operation in ('normal-paint','scene'):
        if request['input'] or paint is None:
            raise ValueError('Normal paint requires empty input and explicit paintContext')
        hwnd=word(0x4eae)
        if operation=='scene':
            if cpu.mem_read(0xd4eb6,1)[0]!=1:
                raise NotImplementedError('Public semantic scene normal painter requires phase1')
            paint.invalidate(hwnd,None)  # Scene itself invalidates; BEFORE dirt remains truthful.
        event=dict(hwnd=hwnd,dirtyRect=paint.bounds(hwnd) or [0,0,0,0],viewport=[word(0x3d84),word(0x4be8)],mode=0)
        paint.events.append(event);paint_frames.append(dict(finish=None,event=event))
        # This top-level raw WM_PAINT boundary intentionally runs even with an
        # empty rectangle; unlike UpdateWindow,03aa still refreshes the registry.
        try:env['call'](21,0x3aa,[0,hwnd])
        finally:paint_frames.pop()
    elif operation == 'player-run':
        direction = request['input'].get('action')
        if type(direction) is not int or direction not in range(1,9):raise ValueError('Run direction must be1..8')
        # Original uppercase character translator sets0330/0332;04a4 owns the whole loop.
        env['call'](8,0,[ord('KULNJBHY'[direction-1])])
        action=cpu.reg_read(UC_X86_REG_AX)
        call_observing_spell_choice(8,0x4a4,[action])
    elif operation == 'queued-movement':
        action = request['input'].get('action')
        regenerate = request['input'].get('regenerate', False)
        if type(regenerate) is not bool or regenerate and action not in (9, 10):
            raise ValueError('Regeneration requires a stair action')
        if 'acknowledge' in request['input'] and type(request['input']['acknowledge']) is not bool:
            raise ValueError('Queued entry acknowledgement decision must be boolean')
        if type(action) is not int or action not in (*range(1, 11), *range(43, 51)):
            raise ValueError('Invalid queued movement input')
        if regenerate:
            env['call'](8, 0, [ord('(' if action == 9 else ')')])
            if cpu.reg_read(UC_X86_REG_AX) != action:
                raise AssertionError('Native stair translator returned an unexpected action')
        call_observing_spell_choice(8, 0x4a4, [action])
        if pending_spell_choice is None and selector_dialog is None and posted_messages:
            # WNDPROC1000:019c WM_COMMAND68 dispatches action51. Browser inventory
            # is already present; component inputs supply an existing Win16 HWND.
            # With4cbc=0, original1020:0df0 has no native object-list windows to refresh.
            if word(0x4d88) == 0:
                raise NotImplementedError('Native merchant presentation requires an existing inventory window (1008:0d4c)')
            env['call'](8, 0x4a4, [51])
    elif operation == 'merchant-close-core':
        if request['input']:raise ValueError('Merchant close core takes no input')
        env['call'](18,0x0ab6,[])
    elif operation == 'merchant-close':
        if request['input']:
            raise ValueError('Merchant close takes no input')
        # Original action52 changes phase2→1, closes1088:0ab6 and consumes its return step.
        env['call'](8, 0x4a4, [52])
    elif operation == 'player-wait':
        if request['input'].get('action') != 40:
            raise ValueError('Player wait input must use action 40')
        call_observing_spell_choice(8, 0x4a4, [40])
    elif operation == 'player-search':
        if request['input'].get('action') != 42:
            raise ValueError('Player search input must use action 42')
        call_observing_spell_choice(8, 0x4a4, [42])
    elif operation == 'player-rest':
        if set(request['input'])-{'action','animationClockCentiseconds','localDateTime','identifySelections','removeCurseSelections','spellChoices','pendingRestInput'} or request['input'].get('action') not in (59,80):
            raise ValueError('Player rest takes action59/80 and optional pinned clock inputs')
        call_observing_spell_choice(8,0x04a4,[request['input']['action']])
    elif operation == 'health-rest':
        if set(request['input']) - {'animationClockCentiseconds', 'localDateTime', 'pendingRestInput'}:
            raise ValueError('Health rest takes only optional pinned clock fields')
        env['call'](8, 0x0f62, [], instruction_budget=100_000_000)
    elif operation == 'mana-rest':
        if set(request['input']) - {'animationClockCentiseconds', 'localDateTime', 'identifySelections', 'removeCurseSelections', 'spellChoices', 'pendingRestInput'}:
            raise ValueError('Mana rest takes only optional pinned clock fields')
        call_observing_spell_choice(8, 0x10ce, [])
    elif operation in ('spell-magic-arrow', 'spell-sleep-monster', 'spell-slow-monster', 'spell-haste-monster', 'spell-fireball', 'spell-ball-lightning', 'spell-cold-ball', 'spell-teleport-away', 'spell-clone-monster', 'spell-transmogrify'):
        prompt_start = len(messages)
        spell_index = 31 if operation == 'spell-transmogrify' else 35 if operation == 'spell-clone-monster' else 34 if operation == 'spell-teleport-away' else 13 if operation == 'spell-cold-ball' else 28 if operation == 'spell-fireball' else 29 if operation == 'spell-ball-lightning' else 33 if operation == 'spell-haste-monster' else 24 if operation == 'spell-slow-monster' else 23 if operation == 'spell-sleep-monster' else 3
        env['call'](22, 0x00e4, [spell_index], instruction_budget=100_000_000)
        if word(0x98) == 6 and word(0x830) == spell_index and word(0x32a) == 0x29:
            magic_arrow_prompts.extend(messages[-1:])
            del messages[-1:]
            env['call'](22, 0x0332, [], instruction_budget=100_000_000)
    elif operation in ('spell-phase-door', 'spell-immediate'):
        index = request['input'].get('index')
        target_spells=(2,3,6,7,13,15,16,23,24,28,29,31,33,34,35)
        immediate_spells = (0, 1, 2, 4, 5, 8, 9, 10, 11, 12, 14, 17, 18, 19, 20, 25, 26, 27, 30, 32)+target_spells
        modal_fields={'removeCurseIndex','cancelRemoveCurse','removeCurseSelections'} if index==17 else {'identifyIndex','cancelIdentify'}
        target_stage=request['input'].get('targetStage','initial')
        whole_input=request['input'].get('wholeInput',False)
        target_fields={'targetStage','target'} if operation=='spell-immediate' and index in target_spells else set()
        if (set(request['input']) - ({'index','animationClockCentiseconds','localDateTime','proceed','realTimeAnimation'}|modal_fields|({'spellChoices','wholeInput','menuCursor','finishQueuedInput'} if operation=='spell-immediate' else set())|target_fields) or
                type(index) is not int or
                type(whole_input)is not bool or
                (operation == 'spell-phase-door' and index != 4) or
                (operation == 'spell-immediate' and index not in immediate_spells) or
                target_stage not in ('initial','resolve','cancel') or
                ('target' in request['input']) != (target_stage=='resolve')):
            raise ValueError('Immediate spell step requires a supported spell index')
        finish_queued=request['input'].get('finishQueuedInput',False)
        if type(finish_queued)is not bool or finish_queued and whole_input:
            raise ValueError('finishQueuedInput requires a boolean component spell request, without wholeInput')
        if whole_input:
            if word(0x81c)!=index:raise ValueError('Whole spell input requires its declared index in shortcut slot0')
            call_observing_spell_choice(1,0x019c,[0,0,0x95,0x111,word(0x4cc0)])
        elif operation=='spell-immediate':call_observing_spell_choice(22,0x00e4,[index])
        else:env['call'](22,0x00e4,[index],instruction_budget=100_000_000)
        if index in (10,17):run_selector_decisions(request['input'],require_used=selector_dialog is not None)
        if target_stage!='initial' and pending_spell_choice is None and word(0x32a)==0x29 and word(0x830)==index:
            if whole_input:
                if menu_cursor is not None and target_stage=='resolve':
                    # This external click follows completed target preparation and its queued return.
                    origin=cursor_client_origin;target=request['input']['target']
                    cursor_screen_point[:]=[((target[axis]-word(0x3d84 if axis==0 else 0x4be8))*32+16+origin[axis]+32768)%65536-32768 for axis in range(2)]
                    cursor_input_events.append(dict(kind='target-click',screenPoint=cursor_screen_point.copy()))
                # Spell mode6 belongs to the dungeon child; main019c WM_CHAR only handles scroll mode3.
                call_observing_spell_choice(1,0x0b72,[0,0,13 if target_stage=='resolve' else 27,0x102,word(0x4eae)])
            elif target_stage=='resolve':call_observing_spell_choice(22,0x0332,[])
            else:call_observing_spell_choice(8,0x04a4,[0x15])
        if finish_queued and pending_spell_choice is None and selector_dialog is None and word(0x32c)==0x39:
            cpu.mem_write(0xd032c,bytes(2))
            call_observing_spell_choice(8,0x04a4,[0x39])
    elif operation == 'item-name':
        handle = request['input']['handle']
        # Caller string buffer at DS:f000..f1ff is above both the logical heap
        # (ends below dc00) and emulated stack entry e000. Its NUL-terminated
        # result is presentation output; overwritten bytes after NUL are scratch.
        cpu.mem_write(0xdf000, bytes([0xa5] * 512))
        env['call'](16, 0x0808, [0, 0, 0xf000, handle])
    elif operation == 'item-identify':
        handle = request['input']['handle']
        env['call'](14, 0x1956, [3, heap[handle][0]])
    elif operation == 'equipment-transfer':
        # Composed successful bag<->player branches of1020:0ed0, without screen/window dispatch.
        inputs = request['input']; activate = inputs['activate']; slot = inputs['slot']
        player = word(0x4dea)
        player_pointer = heap[player][0]
        bag = struct.unpack('<H', cpu.mem_read(0xd0000 + player_pointer + 43 + 13 * 5, 2))[0]
        handle = inputs['handle'] if activate else struct.unpack('<H', cpu.mem_read(0xd0000 + player_pointer + 43 + slot * 5, 2))[0]
        env['call'](14, 0x06d4, [0xffff if activate else slot, bag if activate else player, handle])
        env['call'](14, 0x0162, [1, slot if activate else 0xffff, player if activate else bag, handle])
        if cpu.reg_read(UC_X86_REG_AX) != 1: raise ValueError('Equipment insertion failed')
        env['call'](14, 0x134c if activate else 0x1422, [slot, handle])
        env['call'](12, 0x10b8, [100, 0])
        env['call'](12, 0x0bb0, [0, cpu.reg_read(UC_X86_REG_AX)])
    elif operation == 'item-factory':
        inputs = request['input']
        for field in ('allowAttachFailure','replacePack'):
            if field in inputs and type(inputs[field]) is not bool:raise ValueError('Invalid native factory setup outcome option')
        env['call'](14, 0x07c2, [inputs.get('mode', 0), inputs['subtype'], inputs['kind'], inputs.get('depth', 1)])
        created = cpu.reg_read(UC_X86_REG_AX)
        if inputs.get('replacePack'):
            if inputs['kind']!=16 or inputs.get('attachToBag') or inputs.get('attachToContainer') is not None:
                raise ValueError('Pack replacement setup requires one native factory pack and no other destination')
            player=word(0x4dea);pointer=heap[player][0]
            old=struct.unpack('<H',cpu.mem_read(0xd0000+pointer+0x6c,2))[0]
            if old:env['call'](14,0x06d4,[13,player,old])
            env['call'](14,0x0162,[1,13,player,created])
            if cpu.reg_read(UC_X86_REG_AX)!=1:raise ValueError('Native factory pack did not fit the player slot')
        if inputs.get('attachToBag'):
            player = word(0x4dea)
            bag = struct.unpack('<H', cpu.mem_read(0xd0000 + heap[player][0] + 43 + 13 * 5, 2))[0]
            env['call'](14, 0x0162, [1, 0xffff, bag, created])
            factory_attachment=cpu.reg_read(UC_X86_REG_AX)==1
            if not factory_attachment and not inputs.get('allowAttachFailure',False): raise ValueError('Factory item did not fit bag')
        if inputs.get('attachToContainer') is not None:
            if inputs.get('attachToBag'):
                raise ValueError('Factory setup takes only one destination parent')
            # Prepared component setup for a fresh unparented factory item, not a transfer command.
            env['call'](14, 0x0162, [1, inputs.get('containerSlot', 0xffff), inputs['attachToContainer'], created])
            if cpu.reg_read(UC_X86_REG_AX) != 1: raise ValueError('Factory item did not fit prepared container')
        cpu.reg_write(UC_X86_REG_AX, created)
    elif operation == 'item-use-command':
        inputs=request['input']
        if set(inputs)-{'selectionIndex','animationClockCentiseconds','localDateTime','identifyIndex','cancelIdentify','identifySelections','removeCurseSelections','removeCurseIndex','cancelRemoveCurse','target','cancel','realTimeAnimation','spellChoices','storyWindowHost'}:
            raise ValueError('Whole initial1000:019c Use command takes selectionIndex, clocks and existing declared modal/target choices')
        selection=inputs.get('selectionIndex')
        original_item_selection(request['state'],selection)
        # Real menu generation/naming writes4158; no input-derived table injection.
        env['call'](6,0x04c4,[])
        main=use_menus.window_menus.get(word(0x4cc0),use_menus.main)
        root_entries=use_menus.menus[main]
        if len(root_entries)<=5 or not root_entries[5]['popup']:
            raise ValueError('Original04c4 did not create an eligible Use popup')
        popup=root_entries[5]['id']
        # WM_INITMENUPOPUP lParam low=5/high=0 invokes actual0692/073e.
        env['call'](1,0x019c,[5,0,popup,0x117,word(0x4eae)])
        entries=[]
        for entry in use_menus.menus[popup]:
            command=entry['id'];ordinal=command-0x77
            physical=word(0x4158+ordinal*2)
            entries.append(dict(command=command,selectionIndex=physical,enabled=not bool(entry['flags']&3),text=entry['text']))
        chosen=next((entry for entry in entries if entry['selectionIndex']==selection),None)
        if chosen is None:raise ValueError('Requested selection is absent from the original generated Use menu')
        if not 0x77<=chosen['command']<=0x90:
            raise ValueError('Native generated Use entry exceeds the original WNDPROC Use-command range77..90')
        if not chosen['enabled']:raise ValueError('Original generated Use menu disables this selection')
        use_command_menu=dict(entries=entries,selectedCommand=chosen['command'])
        # Complete caller:1522 then ONE0ab7 CALL04a4;04a4 itself may consume
        # replacement queued actions through its own original internal loop.
        call_observing_spell_choice(1,0x019c,[0,0,chosen['command'],0x111,word(0x4eae)])
        run_selector_decisions(inputs)
        # A suspended void command has not returned; INIT callback AX is not its result.
        whole_initial_result=0 if selector_dialog is not None or pending_spell_choice is not None else cpu.reg_read(UC_X86_REG_AX)
        resolve_item_target = pending_spell_choice is None and selector_dialog is None and word(0x98)==6 and word(0x32a)==0x29 and ('target' in inputs or inputs.get('cancel'))
        if resolve_item_target:
            for index in whole_use_prompt_indices:magic_arrow_prompts.append(messages[index])
            for index in reversed(whole_use_prompt_indices):del messages[index]
            # Initial WNDPROC has ALREADY executed0ab7. Reuse only the existing
            # direct target/cancel continuation, never1522 or its epilogue again.
            if inputs.get('cancel'):env['call'](8,0x04a4,[21])
            else:env['call'](22,0x0332,[],instruction_budget=100_000_000)
    elif operation in ('item-use', 'item-use-selection'):
        # Keep original selection and the legacy bag composition distinct.
        if operation == 'item-use-selection':
            inputs = request['input']
            if set(inputs) - {'selectionIndex', 'target', 'cancel', 'animationClockCentiseconds', 'localDateTime', 'realTimeAnimation', 'identifyIndex', 'cancelIdentify', 'removeCurseIndex', 'cancelRemoveCurse'}:
                raise ValueError('Original item selection takes selectionIndex and optional use/clock inputs')
            selection = inputs.get('selectionIndex')
            _, handle = original_item_selection(request['state'], selection)
            # Original1028:0692 disables menu entries while073e finds a future cooldown.
            env['call'](6, 0x073e, [heap[handle][0]])
            if cpu.reg_read(UC_X86_REG_AX):
                raise ValueError('Original item selection is disabled by its active cooldown')
            env['call'](14, 0x1522, [selection])
        else:
            # Semantic adapter, NOT original1028:04c4/1000:088e caller setup.
            # The substituted bag remains visible to due actors.
            handle = request['input'].get('handle')
            if type(handle) is not int or handle not in heap:
                raise ValueError('Item-use handle must name a retained native record')
            player_pointer, bag, selection = item_selection_index(handle)
            selected_container = bytes(cpu.mem_read(0xd0000 + player_pointer + 0x3f, 2))
            cpu.mem_write(0xd0000 + player_pointer + 0x3f, struct.pack('<H', bag))
            try:
                env['call'](14, 0x1522, [selection])
            finally:
                cpu.mem_write(0xd0000 + player_pointer + 0x3f, selected_container)
        resolve_item_target = word(0x98) == 6 and word(0x32a) == 0x29 and ('target' in request['input'] or request['input'].get('cancel'))
        if resolve_item_target:
            magic_arrow_prompts.extend(messages[-1:]); del messages[-1:]
        #1000:0ab7 command epilogue: target setup can close a merchant and
        #queue the return step, which precedes the next target/cancel input.
        if word(0x98) == 6 and word(0x32a) == 0x29 and word(0x32c) in (*range(1, 11), *range(43, 51)):
            action = word(0x32c)
            cpu.mem_write(0xd032c, bytes(2))
            env['call'](8, 0x04a4, [action])
        if resolve_item_target:
            if request['input'].get('cancel'):
                env['call'](8, 0x04a4, [21])
            else:
                env['call'](22, 0x0332, [], instruction_budget=100_000_000)
    elif operation=='player-examine-host':
        inputs=request['input'];stage=inputs.get('stage','resolve')
        if set(inputs)-{'stage','screenPoint','clientOrigin'} or stage not in ('begin','resolve','cancel'):
            raise ValueError('Invalid original-host Examine stage')
        for name in ('screenPoint','clientOrigin'):
            point=inputs.get(name)
            if not isinstance(point,list) or len(point)!=2 or any(type(v)is not int or not -32768<=v<=32767 for v in point):
                raise ValueError('Examine host points must be signed16 pairs')
        if word(0x4eae)!=0x1234:raise ValueError('Examine requires declared HWND1234')
        env['call'](8,0x04a4,[0x19])
        if stage!='begin':env['call'](8,0x04a4,[0x15 if stage=='cancel' else 0x1a])
    elif operation in ('player-disarm','player-examine'):
        inputs = request['input']
        stage = inputs.get('stage', 'resolve')
        if stage not in ('begin', 'cancel', 'resolve', 'confirm') or stage == 'confirm' and operation != 'player-disarm':
            raise ValueError('Unknown target stage')
        for point in (inputs.get('cursor'), inputs.get('target')):
            if point is not None and (not isinstance(point,list) or len(point)!=2 or any(type(v) is not int or not 0<=v<64 for v in point)):
                raise ValueError('Cursor and target must be two map coordinates')
        if stage in ('resolve', 'confirm') and inputs.get('target') is None:
            raise ValueError('Target resolution requires a target')
        if stage == 'confirm':
            if word(0x32a) != 0x35:
                raise ValueError('Disarm confirmation requires its pending native command0x35')
        else:
            env['call'](8, 0x4a4, [0x19 if operation=='player-examine' else 0x36])
        if stage == 'cancel': env['call'](8, 0x4a4, [0x15])
        elif stage in ('resolve', 'confirm'):
            disarm_cursor = inputs['target']
            call_observing_spell_choice(8, 0x4a4, [0x1a if operation=='player-examine' else 0x35])
    elif operation == 'queued-door':
        inputs = request['input']
        action, x, y = inputs.get('action'), inputs.get('x'), inputs.get('y')
        if type(action) is not int or action not in (11, 22, 24) or type(x) is not int or not 0 <= x < 64 or type(y) is not int or not 0 <= y < 64:
            raise ValueError('Invalid queued door input')
        env['call'](8, 0x4a4, [action])
    elif operation == 'player-expiry':
        inputs = request['input']
        elapsed = inputs.get('elapsed')
        if set(inputs) - {'elapsed', 'animationClockCentiseconds', 'spellChoices', 'identifySelections', 'removeCurseSelections'} or type(elapsed) is not int or not 0 <= elapsed <= 65535:
            raise ValueError('Player expiry requires an unsigned elapsed time')
        call_observing_spell_choice(17, 0x02e4, [elapsed, 0x4ce6, 0x4e1e])
    elif operation == 'turn':
        elapsed, stop = request['input']['elapsed'], request['input']['stop']
        if type(elapsed) is not int or not 0 <= elapsed <= 65535 or not isinstance(stop, bool):
            raise ValueError('Invalid turn input')
        primary_returned = call_observing_spell_choice(12, 0xbb0, [int(stop), elapsed])
        turn_result = cpu.reg_read(UC_X86_REG_AX) if primary_returned else 0  # Suspended result is a placeholder, not native AX.
        queued_adapter_started = False
        while pending_spell_choice is None and selector_dialog is None and word(0x32c):
            queued_adapter_started = True
            action = word(0x32c)
            if action in (*range(1, 11), *range(43, 51)):
                cpu.mem_write(0xd032c, bytes(2))
                call_observing_spell_choice(8, 0x04a4, [action])
                continue
            if action != 0x39:
                raise NotImplementedError(f'Unrecovered native queued action {action:#06x} with delay {word(0x32e):#06x}')
            delayed = word(0x32e)
            cpu.mem_write(0xd032c, bytes(4))
            cpu.mem_write(0xd4944, b'\x01')
            try:
                call_observing_spell_choice(12, 0xbb0, [0, delayed])
            finally:
                if pending_spell_choice is None and selector_dialog is None: cpu.mem_write(0xd4944, b'\x00')
    elif operation == 'fixed-room-populate':
        level = word(0x96)
        if level not in (6, 10, 13, 15, 17, 20):
            raise ValueError('Fixed-room population retains the six supplied floor contexts')
        # CS-relative tables require a private clone of relocated1050 code:
        # CS:e200 in its original allocation would alias another code segment.
        original_base = segments[10]['address']; clone_base = 0x60000; table = 0xe200
        clone = bytearray(cpu.mem_read(original_base, len(segments[10]['original'])))
        struct.pack_into('<H', clone, 0x67 + level * 36, table)
        cpu.mem_write(clone_base, bytes(clone))
        cpu.mem_write(clone_base + table, struct.pack('<H', 1) + fixed_room_context['descriptor'])
        fixed_room_context['codeBase'] = clone_base
        outputs = 0xe100
        cpu.mem_write(0xd0000 + outputs, bytes(4))
        segments[10]['address'] = clone_base
        try:
            env['call'](11, 0x224c, [outputs, outputs + 2], instruction_budget=10_000_000)
        finally:
            segments[10]['address'] = original_base
        fixed_room_context['outputWords'] = list(struct.unpack('<2H', cpu.mem_read(0xd0000 + outputs, 4)))
    elif operation == 'special-room':
        inputs = request['input']
        definition, lit = inputs.get('definition'), inputs.get('lit')
        if set(inputs) != {'definition', 'lit'} or type(definition) is not int or not -1 <= definition <= 22 or type(lit) is not bool:
            raise ValueError('Special room requires shipped definition-1..22 and boolean lit')
        # Four native output references live in the development stack arena;
        # failed placement must leave them untouched, not fabricate geometry.
        outputs = 0xe100  # Disjoint from env.call return/argument frame at DS:e000.
        cpu.mem_write(0xd0000 + outputs, struct.pack('<4H', *([0xa55a] * 4)))
        env['call'](11, 0x1f42, [int(lit), outputs, outputs + 2, outputs + 4, outputs + 6, definition & 65535], instruction_budget=100_000_000)
        special_room_words = list(struct.unpack('<4H', cpu.mem_read(0xd0000 + outputs, 8)))
    elif operation == 'random':
        bound = request['input']['bound']
        if type(bound) is not int or not 0 <= bound <= 65535:
            raise ValueError('Invalid random bound')
        env['call'](12, 0x314, [bound])
    elif operation == 'creature-effect-cleanup':
        actor = request['input']['actor']
        if type(actor) is not int or not 0 <= actor <= 65535:
            raise ValueError('Invalid actor handle')
        env['call'](19, 0x2a66, [actor])
    elif operation == 'creature-melee':
        inputs = request['input']
        actor, descriptor = inputs.get('actor'), inputs.get('descriptor')
        charge = inputs.get('charge')
        if (type(actor) is not int or actor not in heap or not isinstance(descriptor, str) or
                len(descriptor) != 8 or not isinstance(charge, bool)):
            raise ValueError('Invalid creature melee input')
        try:
            descriptor = bytes.fromhex(descriptor)
        except ValueError as error:
            raise ValueError('Invalid creature melee descriptor') from error
        pointer, length = heap[actor]
        if length < 38:
            raise ValueError('Creature record is too short for an attack descriptor')
        descriptor_pointer = pointer + 34
        cpu.mem_write(0xd0000 + descriptor_pointer, bytes(descriptor))
        env['call'](19, 0x2044, [int(charge), descriptor_pointer, pointer])
    elif operation == 'creature-template-melee':
        inputs = request['input']
        species, descriptor_index, charge = inputs.get('species'), inputs.get('descriptorIndex'), inputs.get('charge')
        code = segments[19]['original']
        if (type(species) is not int or not 0 <= species <= 255 or
                type(descriptor_index) is not int or not 0 <= descriptor_index <= 255 or not isinstance(charge, bool)):
            raise ValueError('Invalid creature template melee input')
        pointer = struct.unpack_from('<H', code, 0xa96 + species * 2)[0]
        if not pointer:
            raise ValueError('Unknown creature species')
        length = 34 + code[pointer + 18] * 4
        if pointer + length > len(code) or code[pointer + 1] != species or descriptor_index >= code[pointer + 18]:
            raise ValueError('Invalid creature template or attack descriptor')
        actor = allocate_handle()
        actor_pointer = reserve(length, actor)
        raw = bytearray(code[pointer:pointer + length])
        struct.pack_into('<H', raw, 28, actor)
        heap[actor] = (actor_pointer, length)
        cpu.mem_write(0xd0000 + actor, struct.pack('<H', actor_pointer))
        cpu.mem_write(0xd0000 + actor_pointer, bytes(raw))
        descriptor_pointer = actor_pointer + 34 + descriptor_index * 4
        env['call'](19, 0x2044, [int(charge), descriptor_pointer, actor_pointer])
    elif operation == 'spell-learning':
        inputs=request['input'];parameter=inputs.get('parameter')
        if set(inputs)!={'parameter'} or type(parameter)is not int or parameter not in (*range(36),65535):
            raise ValueError('Spell learning requires a shipped index or automatic selector65535')
        env['call'](17,0x070a,[0,0,0,0,parameter,104])
    elif operation == 'health-effect':
        inputs = request['input']
        mode, flags, parameter = (inputs.get(name) for name in ('mode', 'flags', 'parameter'))
        if (type(mode) is not int or mode not in (0, 1) or
                any(type(value) is not int or not 0 <= value <= 65535 for value in (flags, parameter))):
            raise ValueError('Invalid health-effect callback input')
        env['call'](17, 0x070a, [0, mode, flags, 0, parameter, 10])
    elif operation == 'equipment-weight-effect':
        inputs = request['input']
        if not isinstance(inputs.get('subtract'), bool):
            raise ValueError('Invalid equipment weight direction')
        args = [inputs.get(name) for name in ('parameter', 'arg0', 'arg1')]
        if any(type(value) is not int or not 0 <= value <= 65535 for value in args):
            raise ValueError('Invalid equipment effect words')
        parameter, arg0, arg1 = args
        effect_type = inputs.get('type', 57)
        if type(effect_type) is not int or effect_type not in (*range(1, 8), 10, 11, 12, 13, 14, 25, 26, *range(35, 46), 56, 57, 60, 61, 62, 63, 64, 70, 71, 72, 73, 93, *range(130, 135)):
            raise ValueError('Unsupported equipment effect type')
        env['call'](17, 0x070a, [0, int(inputs['subtract']), arg0, arg1, parameter, effect_type])
    elif operation == 'queue-effect-insert':
        inputs = request['input']
        fields = [inputs.get(name) for name in ('arg0', 'arg1', 'parameter', 'type', 'duration')]
        if any(type(value) is not int or not 0 <= value <= 65535 for value in fields):
            raise ValueError('Invalid scheduled effect words')
        arg0, arg1, parameter, effect_type, duration = fields
        queue = inputs.get('queue', 'player')
        if queue not in ('player', 'world'): raise ValueError('Unknown scheduled effect queue')
        pending, current = (0x4154, 0x4de0) if queue == 'world' else (0x4ce6, 0x4e1e)
        env['call'](17, 0, [arg0, arg1, parameter, effect_type, duration, pending, current])
    else:
        raise ValueError('Unknown step operation')
    if name_dialog is not None and name_dialog['started']:
        def name_callback(message,command=0):
            cpu.mem_write(0xdf800,struct.pack('<7H',0xf000,segments[1]['address']>>4,0,0,command,message,0x7004))
            cpu.reg_write(UC_X86_REG_SP,0xf800);cpu.reg_write(UC_X86_REG_BP,0xfc00)
            cpu.reg_write(UC_X86_REG_CS,segments[6]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0x1236)
            name_dialog['callback']=True
            try:cpu.emu_start(segments[6]['address']+0x1236,segments[1]['address']+0xf000,count=10_000_000)
            finally:name_dialog['callback']=False
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Name Object callback did not return')
        name_callback(0x110)
        if name_dialog['defaultText'] is None:raise RuntimeError('Name Object INIT did not set edit text')
        if text is not None:name_dialog['text']=text
        name_callback(0x111,2 if text is None else 1)
        if not name_dialog['ended']:raise RuntimeError('Name Object decision did not end original dialog')
        cpu.context_restore(name_dialog['context']);ret(12,name_dialog['result'])
        cpu.emu_start((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP),segments[1]['address']+0xf000,count=100_000_000)
        if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Original Name Object caller continuation did not return')
    if spell_menu_dialog is not None:
        if spell_menu_dialog['context'] is None:raise RuntimeError('Spell Menu command did not open original resource13b')
        def spell_menu_callback(message,command=0):
            cpu.mem_write(0xdf800,struct.pack('<7H',0xf000,segments[1]['address']>>4,0,0,command,message,0x7009))
            cpu.reg_write(UC_X86_REG_SP,0xf800);cpu.reg_write(UC_X86_REG_BP,0xfc00)
            cpu.reg_write(UC_X86_REG_CS,segments[6]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0x27ca)
            spell_menu_dialog['callback']=True
            try:cpu.emu_start(segments[6]['address']+0x27ca,segments[1]['address']+0xf000,count=10_000_000)
            finally:spell_menu_dialog['callback']=False
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Original Spell Menu callback did not return')
        spell_menu_dialog['initialSlots']=list(struct.unpack('<10h',cpu.mem_read(0xd081c,20)))
        spell_menu_callback(0x110)
        if len(spell_menu_dialog['lists'][0x439])!=10 or len(spell_menu_dialog['lists'][0x43a])!=learned+1:
            raise RuntimeError('Original Spell Menu INIT list lengths differ from supplied state')
        spell_menu_dialog['initialSlotTexts']=spell_menu_dialog['lists'][0x439].copy()
        for assignment in inputs['assignments']:
            spell_menu_dialog['selection'].update({0x439:assignment['slot'],0x43a:assignment['choice']})
            spell_menu_callback(0x111,0x411)
        if inputs['close']:
            spell_menu_callback(0x111,1)
            if not spell_menu_dialog['ended']:raise RuntimeError('Original Spell Menu Done did not end dialog')
            cpu.context_restore(spell_menu_dialog['context']);ret(12,0)
            cpu.emu_start((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP),segments[1]['address']+0xf000,count=100_000_000)
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Original Spell Menu caller queued tail did not return')
    if character_dialog is not None:
        def character_callback(message,command=0,attributes=False):
            # Nested140 must not overwrite the suspended135 callback's locals.
            stack=0xf000 if attributes else 0xf800
            cpu.mem_write(0xd0000+stack,struct.pack('<7H',0xf000,segments[1]['address']>>4,0,0,command,message,0x7008 if attributes else 0x7007))
            cpu.reg_write(UC_X86_REG_SP,stack);cpu.reg_write(UC_X86_REG_BP,stack+0x400)
            entry=0x2bf0 if attributes else 0x1be6
            cpu.reg_write(UC_X86_REG_CS,segments[6]['address']>>4);cpu.reg_write(UC_X86_REG_IP,entry)
            character_dialog['callback']=True
            try:cpu.emu_start(segments[6]['address']+entry,segments[1]['address']+0xf000,count=10_000_000)
            finally:character_dialog['callback']=False
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Original Character details callback did not return')
        character_callback(0x110)
        character_dialog['initialTexts']=character_dialog['texts'].copy()
        if request['input'].get('attributes',False):
            if any(word(0x4918+index*2)!=0 for index in range(23,32)):
                raise NotImplementedError('Attributes1030:2c35 table entry outside original CS allocation requires its storage semantics')
            character_callback(0x111,0x411)
            if character_dialog['attributesContext'] is None:raise RuntimeError('Attributes did not open original resource140')
            character_callback(0x110,attributes=True);character_callback(0x111,1,attributes=True)
            if not character_dialog['attributesEnded']:raise RuntimeError('Attributes did not end original dialog')
            cpu.context_restore(character_dialog['attributesContext']);ret(12,0)
            cpu.emu_start((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP),segments[1]['address']+0xf000,count=10_000_000)
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Original Attributes parent callback did not return')
        if text is not None:character_dialog['texts'][0x97]=text
        character_callback(0x111,2 if text is None else 1)
        if not character_dialog['ended']:raise RuntimeError('Character details decision did not end original dialog')
        cpu.context_restore(character_dialog['context']);ret(12,character_dialog['result'])
        cpu.emu_start((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP),segments[1]['address']+0xf000,count=100_000_000)
        if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Original Character details caller continuation did not return')
    if options_dialog is not None:
        def options_callback(message,command=0):
            cpu.mem_write(0xdf800,struct.pack('<7H',0xf000,segments[1]['address']>>4,0,0,command,message,0x7005))
            cpu.reg_write(UC_X86_REG_SP,0xf800);cpu.reg_write(UC_X86_REG_BP,0xfc00)
            cpu.reg_write(UC_X86_REG_CS,segments[6]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0x2a40)
            options_dialog['activeCallback']=True
            try:cpu.emu_start(segments[6]['address']+0x2a40,segments[1]['address']+0xf000,count=10_000_000)
            finally:options_dialog['activeCallback']=False
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Original Gameplay Options callback did not return')
        options_callback(0x110)
        if set(options_dialog['initial'])!=set(range(0x3e9,0x3f0)):
            raise RuntimeError('Gameplay Options INIT did not set all seven controls')
        if checks is not None:
            options_dialog['controls'].update({0x3e9+i:int(check) for i,check in enumerate(checks)})
            options_callback(0x111,1)
            if not options_dialog['ended']:raise RuntimeError('Gameplay Options OK did not end original dialog')
    if review_dialog is not None and (not caller_story_host or movement_story_host and 'storyActions' in request['input']):
        def review_state():
            return dict(entries=review_dialog['entries'].copy(),selectedIndex=review_dialog['selection'],
                open=review_dialog['open'],mainEnabled=review_dialog['mainEnabled'],
                texts=[dict(index=index,page=review_dialog['windowWords'][window['handle']].get(0,0),
                            remaining=review_dialog['windowWords'][window['handle']].get(2,0),alive=window['alive'])
                       for index,window in enumerate(review_dialog['textWindows'])])
        def review_callback(message,command=0,notification=0):
            cpu.mem_write(0xdf800,struct.pack('<7H',0xf000,segments[1]['address']>>4,0,notification,command,message,0x7006))
            cpu.reg_write(UC_X86_REG_SP,0xf800);cpu.reg_write(UC_X86_REG_BP,0xfc00)
            cpu.reg_write(UC_X86_REG_CS,segments[6]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0x2930)
            review_dialog['activeCallback']=True
            try:cpu.emu_start(segments[6]['address']+0x2930,segments[1]['address']+0xf000,count=10_000_000)
            finally:review_dialog['activeCallback']=False
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Original Review Story callback did not return')
        def review_text_callback(window,message,command=0):
            cpu.mem_write(0xdf800,struct.pack('<7H',0xf000,segments[1]['address']>>4,0,0,command,message,window))
            cpu.reg_write(UC_X86_REG_SP,0xf800);cpu.reg_write(UC_X86_REG_BP,0xfc00)
            cpu.reg_write(UC_X86_REG_CS,segments[17]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0x1c4a)
            review_dialog['activeCallback']=True
            try:cpu.emu_start(segments[17]['address']+0x1c4a,segments[1]['address']+0xf000,count=10_000_000)
            finally:review_dialog['activeCallback']=False
            if not review_dialog['pendingSaveAs'] and cpu.reg_read(UC_X86_REG_IP)!=0xf000:
                raise RuntimeError('Original story text callback did not return')
        def review_button_callback(window,key):
            button=next(entry['button'] for entry in review_dialog['textWindows'] if entry['handle']==window)
            cpu.mem_write(0xdf800,struct.pack('<7H',0xf000,segments[1]['address']>>4,0,0,key,0x100,button))
            cpu.reg_write(UC_X86_REG_SP,0xf800);cpu.reg_write(UC_X86_REG_BP,0xfc00)
            cpu.reg_write(UC_X86_REG_CS,segments[17]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0x1faa)
            review_dialog['activeCallback']=True
            try:cpu.emu_start(segments[17]['address']+0x1faa,segments[1]['address']+0xf000,count=10_000_000)
            finally:review_dialog['activeCallback']=False
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Original story button callback did not return')
        def review_window(action):
            index=action.get('window')
            if index is None:
                live=[entry for entry in review_dialog['textWindows'] if entry['alive']]
                if not live:raise ValueError('Review action requires a live text window')
                return live[-1]
            if type(index)is not int or not 0<=index<len(review_dialog['textWindows']):raise ValueError('Invalid Review text creation index')
            entry=review_dialog['textWindows'][index]
            if not entry['alive']:raise ValueError('Review text window already closed')
            return entry
        def drain_review_posts():
            while review_dialog['posted'] and not review_dialog['pendingSaveAs']:
                window,message,param,low,high=review_dialog['posted'].pop(0)
                if message==0x111:review_text_callback(window,0x111,param)
                elif message==0x10:review_text_callback(window,0x10)
                elif message==2:
                    review_text_callback(window,2)
                    # WM_DESTROY has entered; the owned window is logically gone
                    # even when the gameplay Save As call pauses that callback.
                    next(entry for entry in review_dialog['textWindows'] if entry['handle']==window)['alive']=False
                else:raise ValueError('Undeclared Review posted message')
        story_text_operation=operation=='story-text-command' or movement_story_host
        def story_text_state():
            return dict(mainEnabled=review_dialog['mainEnabled'],
                texts=review_state()['texts'])
        if not story_text_operation:review_callback(0x110)
        review_dialog['actions'].append(dict(action='init',state=story_text_state() if story_text_operation else review_state()))
        story_actions=request['input']['storyActions'] if movement_story_host else inputs['actions']
        for action in story_actions:
            if not isinstance(action,dict):raise ValueError('Story action requires a command object')
            if movement_story_host and set(action)=={'command','action'} and action['command']=='move':
                if not review_dialog['mainEnabled'] or review_dialog['pendingSaveAs']:
                    raise ValueError('Queued story movement requires an enabled main window and no pending Save As')
                movement_action=action['action']
                if type(movement_action)is not int or movement_action not in (*range(1,11),*range(43,51)):
                    raise ValueError('Invalid movement after story close')
                env['call'](8,0x04a4,[movement_action],instruction_budget=100_000_000)
            elif story_text_operation and not movement_story_host and set(action)=={'command','count','page'} and action['command']=='create':
                count,page=action['count'],action['page']
                if type(count)is not int or type(page)is not int or not 0<=count<=3 or not 0<=page<=15:
                    raise ValueError('Story text Create requires a valid original count/page')
                env['call'](18,0x1aee,[count,page,word(0x4eae)],instruction_budget=1_000_000)
            elif not story_text_operation and set(action)=={'command','index'} and action['command']=='select':
                index=action['index']
                if type(index)is not int or not 0<=index<len(review_dialog['entries']):raise ValueError('Review selection index out of range')
                review_dialog['selection']=index
            elif not story_text_operation and action=={'command':'view'}:review_callback(0x111,0xff)
            elif not story_text_operation and action=={'command':'double-click'}:review_callback(0x111,0x64,2)
            elif action.get('command')=='paint' and set(action) in ({'command'},{'command','window'}):
                window=review_window(action)
                review_text_callback(window['handle'],15)
            elif action.get('command') in ('next','done','escape','close-text') and set(action) in ({'command'},{'command','window'}):
                window=review_window(action);remaining=review_dialog['windowWords'][window['handle']].get(2,0)
                if action['command']=='next' and remaining==1 or action['command']=='done' and remaining!=1:
                    raise ValueError('Review text action disagrees with current Next/Done label')
                if action['command'] in ('next','done'):review_text_callback(window['handle'],0x111,1)
                elif action['command']=='escape':review_button_callback(window['handle'],27)
                else:review_text_callback(window['handle'],0x10)
                drain_review_posts()
            elif not story_text_operation and action=={'command':'close-review'}:
                review_callback(0x111,2)
                for window in reversed(review_dialog['textWindows']):
                    if window['alive']:
                        review_text_callback(window['handle'],2)
                        window['alive']=False
                review_dialog['mainEnabled']=True  # Declared Win16 modal-owner return, not original callback code.
            else:raise ValueError('Unsupported Review Story action')
            review_dialog['actions'].append(dict(action=action['command'],state=story_text_state() if story_text_operation else review_state()))
            if review_dialog['pendingSaveAs']:
                if action is not story_actions[-1]:
                    raise ValueError('Review Story actions cannot continue beyond pending original Save As')
                break
        if request['input'].get('wholeCaller'):
            if review_dialog['open'] or review_dialog['pendingSaveAs']:raise ValueError('Whole Review caller requires a closed dialog')
            cpu.context_restore(review_dialog['callerContext']);ret(12,0)
            cpu.emu_start((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP),segments[1]['address']+0xf000,count=100_000_000)
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Original Review Story caller queued tail did not return')
    if quantity_dialog is not None and not quantity_dialog['started'] and 'quantityText' in request['input']:
        raise ValueError('Unused quantity decision: original operation did not open resource137')
    if quantity_dialog is not None and quantity_dialog['started']:
        quantity_dialog.update(sourceHandle=word(0x3d66),sourceContainer=word(0x3d6a),purseSource=bool(word(0x3d68)))
        def quantity_callback(message,command=0):
            # Original caller e000 and other modal callbacks f000 remain untouched.
            cpu.mem_write(0xdf800,struct.pack('<7H',0xf000,segments[1]['address']>>4,0,0,command,message,0x7003))
            cpu.reg_write(UC_X86_REG_SP,0xf800);cpu.reg_write(UC_X86_REG_BP,0xfc00)
            cpu.reg_write(UC_X86_REG_CS,segments[6]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0x23b0)
            quantity_dialog['callback']=True
            try:cpu.emu_start(segments[6]['address']+0x23b0,segments[1]['address']+0xf000,count=10_000_000)
            finally:quantity_dialog['callback']=False
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Number callback did not return')
        quantity_callback(0x110)
        if 'quantityText' in request['input']:
            text=request['input']['quantityText']
            if text is not None and type(text) is not str:raise ValueError('quantityText must be explicit text or null Cancel')
            if text is not None:quantity_dialog['text']=text
            quantity_callback(0x111,2 if text is None else 1)
            if not quantity_dialog['ended']:raise RuntimeError('Number choice did not end original dialog')
            if quantity_dialog['core'] and request['input'].get('restoreToSource',False):
                selected=quantity_dialog['result']
                quantity_dialog['restoreResult']=0
                if selected:
                    source=quantity_dialog['sourceContainer'];raw=bytes(cpu.mem_read(0xd0000+heap[source][0],heap[source][1]))
                    children=[struct.unpack_from('<H',raw,43+j*5)[0] for j in range(struct.unpack_from('<H',raw,36)[0])]
                    source_slot=children.index(quantity_dialog['sourceHandle'])
                    env['call'](14,0x0162,[0,source_slot if raw[9]&64 else 0xffff,source,selected])
                    quantity_dialog['restoreResult']=cpu.reg_read(UC_X86_REG_AX)
            if not quantity_dialog['core']:
                cpu.context_restore(quantity_dialog['context']);ret(12,quantity_dialog['result'])
                cpu.emu_start((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP),segments[1]['address']+0xf000,count=100_000_000)
                if cpu.reg_read(UC_X86_REG_IP)!=0xf000:
                    if not any(dialog is not None and dialog['pending'] and
                            ((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP))==dialog['address']
                            for dialog in (purchase_dialog,identification_dialog)):
                        raise RuntimeError('Original quantity transfer continuation did not return')
    if church_dialog is not None and church_dialog['context'] is not None:
        def church_callback(message,command=0):
            # Separate callback stack preserves the suspended original DialogBox caller.
            sentinel=segments[1]['address']+0xf000
            cpu.mem_write(0xdf000,struct.pack('<7H',0xf000,segments[1]['address']>>4,0,0,command,message,0x7001))
            cpu.reg_write(UC_X86_REG_SP,0xf000);cpu.reg_write(UC_X86_REG_BP,0xf800)
            cpu.reg_write(UC_X86_REG_CS,segments[6]['address']>>4);cpu.reg_write(UC_X86_REG_IP,0xa38)
            church_dialog['activeCallback']=True
            try:cpu.emu_start(segments[6]['address']+0xa38,sentinel,count=10_000_000)
            finally:church_dialog['activeCallback']=False
            if cpu.reg_read(UC_X86_REG_IP)!=0xf000 and not church_dialog['confirmationPending']:
                raise RuntimeError('Temple callback did not return')
        def remove_curse_selector():
            initialize_selector()
            decisions=request['input'].get('removeCurseSelections',[])
            while selector_dialog is not None:
                index=church_dialog['selectionIndex']
                if index==len(decisions):return False
                choice=decisions[index];church_dialog['selectionIndex']+=1
                church_dialog['activeCallback']=True
                try:finished=complete_selector(choice)
                finally:church_dialog['activeCallback']=False
                if finished is not None:church_dialog['selectors'].append(finished)
                church_dialog['selector']=selector_dialog
            return True
        church_callback(0x110)
        if operation=='church-visit':
            services=request['input'].get('services',[])
            for service_index,service in enumerate(services):
                if type(service) is not int or not 0xcc<=service<=0xd7 or church_dialog['enabled'].get(service,True) is False:
                    raise ValueError('Disabled or invalid temple service')
                church_callback(0x111,service)
                if church_dialog['confirmationPending']:
                    if service_index!=len(services)-1 or request['input'].get('close',True):
                        raise ValueError('Resolve the pending Temple question before another service or Exit')
                    break
                church_callback(0x111,0xaf)
                if church_dialog['selector'] is not None and not remove_curse_selector():
                    if service_index!=len(services)-1 or request['input'].get('close',True):
                        raise ValueError('Resolve pending Remove Curse before another service or Exit')
                    break
            if church_dialog['selectionIndex']!=len(request['input'].get('removeCurseSelections',[])):
                raise ValueError('Unused Remove Curse selector decisions')
            if church_dialog['confirmationIndex']!=len(request['input'].get('confirmations',[])):
                raise ValueError('Unused Temple confirmation decisions')
            if request['input'].get('close',True):
                church_callback(0x111,2)
                if not church_dialog['ended']:raise RuntimeError('Temple Exit did not end original dialog')
                cpu.context_restore(church_dialog['context']);ret(12,0)
                cpu.emu_start((cpu.reg_read(UC_X86_REG_CS)<<4)+cpu.reg_read(UC_X86_REG_IP),segments[1]['address']+0xf000,count=100_000_000)
                if cpu.reg_read(UC_X86_REG_IP)!=0xf000:raise RuntimeError('Temple entry continuation did not return')
    if timed_selector_caller:
        run_selector_decisions(request['input'])
    if len(native_spell_choices) != len(scripted_spell_choices):
        raise ValueError('Unused scripted spell-choice inputs')
    # The sentinel stops emulation before its hook can observe the final RNG return.
    if pending_random:
        address, before, bound = pending_random.pop()
        actual = (cpu.reg_read(UC_X86_REG_CS) << 4) + cpu.reg_read(UC_X86_REG_IP)
        if address != actual or pending_random:
            raise RuntimeError('Incomplete native RNG call trace')
        append_random_draw(before, bound, address)
    name_serialization = None
    name_probe = request.get('quantityNameSerialization')
    if name_probe is not None:
        if operation != 'quantity-select' or type(name_probe) is not int or not 0 < name_probe < 0xffff:
            raise ValueError('Quantity name serialization requires a nonzero native handle')
        pointer = struct.unpack('<H', cpu.mem_read(0xd0000 + name_probe, 2))[0]
        if 0 not in cpu.mem_read(0xd0000 + pointer, min(256, 0x10000 - pointer)):
            raise ValueError('Name probe requires a NUL within the original 255-byte input limit')
        context = cpu.context_save()
        saved_data = bytes(cpu.mem_read(0xd0000, 0x10000))
        try:
            cpu.mem_write(0xd0cc6, struct.pack('<HH', 0, 256))
            cpu.mem_write(0xe0100, bytes(256))
            env['call'](23, 0x2286, [0x100, 0xe000, name_probe])
            length = word(0x0cc6)
            name_serialization = dict(handle=name_probe, pointer=pointer,
                bytes=bytes(cpu.mem_read(0xe0100, length)).hex(), nativeEntry='10b0:2286',
                scope='same-emulator quantity result; existing Win16 allocation shims')
        finally:
            cpu.mem_write(0xd0000, saved_data)
            cpu.context_restore(context)
    inventory_selection_checks=[]
    if inventory_windows is not None:
        for check in request['inventoryWindowContext'].get('selectionChecks',[]):
            handle=check['handle'];window=inventory_windows.windows.get(handle)
            if window is None or not window['alive']:
                raise ValueError('Selection proof must name a surviving declared HWND')
            x,y=check['clientPoint']
            if any(type(value) is not int or not -32768<=value<=32767 for value in (x,y)):
                raise ValueError('Native0bb4 selection proof requires a signed16 client point')
            command_context=cpu.context_save()
            try:
                env['call'](5,0x0bb4,[x&65535,y&65535,handle])
                slot=cpu.reg_read(UC_X86_REG_AX)
            finally:
                cpu.context_restore(command_context)
            row=window['words'][0];owner=word(0x4b60+17*row+15)
            selected=0
            if slot!=65535:
                pointer=heap[owner][0];selected=struct.unpack('<H',cpu.mem_read(0xd0000+pointer+43+slot*5,2))[0]
            inventory_selection_checks.append(dict(handle=handle,rowIndex=row,owner=owner,slot=slot,selectedHandle=selected,
                columns=bytes(cpu.mem_read(0xd4b60+row*17+10,1))[0],scrollTop=window['words'].get(2,0),clientPoint=[x,y]))
            if slot!=check['expectedSlot'] or selected!=check['expectedHandle']:
                raise AssertionError(('Original1020:0bb4 semantic selection mismatch',inventory_selection_checks[-1],check))
    if fail_initial_cache_allocation:
        raise ValueError('Initial cache allocation failure was not reached')
    output = snapshot_state()
    output_data = bytes.fromhex(output['data'])
    result = 0 if operation in ('cursor-command','player-run', 'player-disarm', 'player-examine', 'player-examine-host', 'player-door', 'queued-door', 'queued-movement', 'player-wait', 'player-rest', 'player-search', 'fountain-drink', 'floor-pickup', 'health-rest', 'mana-rest', 'spell-phase-door', 'spell-immediate', 'spell-magic-arrow', 'spell-sleep-monster', 'spell-slow-monster', 'spell-haste-monster', 'spell-fireball', 'spell-ball-lightning', 'spell-cold-ball', 'spell-teleport-away', 'spell-clone-monster', 'spell-transmogrify', 'item-use', 'item-use-selection', 'player-expiry', 'creature-effect-cleanup', 'equipment-weight-effect', 'spell-learning', 'health-effect', 'creature-melee', 'creature-template-melee') else turn_result if operation == 'turn' else cpu.reg_read(UC_X86_REG_AX)
    if operation in ('trap-trigger','level-enter','construct-fixed-state','rune-begin','merchant-close-core','normal-paint','scene','terminal-cleanup','terminal-phase','terminal-complete','terminal-window'): result = 0  # Void routines; final presentation return is incidental.
    if operation == 'item-use-command':result=whole_initial_result
    if operation in ('equipment-transfer', 'item-name', 'sort-pack', 'sort-pack-command'): result = 0
    if operation in ('container-open', 'container-take', 'item-drop', 'free-hand'): result = 0
    if operation in ('merchant-close', 'bank-deposit', 'bank-visit', 'church-visit', 'merchant-sale', 'merchant-buy', 'merchant-identify', 'inventory-transfer', 'item-name-command', 'gameplay-options-command', 'character-details-command', 'spell-menu-command', 'review-story-command', 'story-text-command'): result = 0
    if operation=='currency-change' and request['input']['mode'] not in ('collect','transfer'):result=0
    if operation=='currency-wallet':result=cpu.reg_read(UC_X86_REG_AX)|(cpu.reg_read(UC_X86_REG_DX)<<16)
    if operation=='quantity-select':result=quantity_dialog.get('restoreResult',quantity_dialog['result'] or 0)
    if observe_special_modal and len(special_modals)!=1:raise ValueError('Requested highway modal boundary was not reached')
    result_data = dict(state=output, result=result, messages=messages, randomDraws=draws,
                specialModal=special_modals[0] if special_modals else None,
                nativeCacheFileOperations=cache_file_operations,
                nativeUpdateWindowCalls=update_window_calls,
                nativePaintEvents=paint.events if paint is not None else [],
                nativePaintSeenSites=paint_seen_sites,
                nativePaintPendingRegions=({str(hwnd):regions for hwnd,regions in paint.dirty.items() if regions} if paint is not None else {}),
                storyPages=story_pages,
                postedMessages=posted_messages,
                nativeVisibilityCalls=visibility_calls, nativeActorRefreshCalls=refresh_calls, nativeDrawingCalls=drawing_calls,
                nativeInvalidationCalls=invalidation_calls, nativeStatusCalls=status_calls,
                nativeSoundCalls=sound_calls, nativeAnimationClockCalls=animation_clock_calls,
                nativeSpellChoices=native_spell_choices,selectorQuestions=selector_questions,
                nativeEffectDispatches=effect_dispatches,
                nativeAnimationPixelCalls=animation_pixel_calls,
                nativePresentationWaitSkips=presentation_wait_skips,
                presentationWaitContract=dict(nativeRange='10a8:1cb4–1da6',
                    verifiedCallerReturns=['10a0:1f85','10a0:2095'],
                    scope='simple-icon pure presentation wait only; no gameplay/RNG/event pump; return AX unused',
                    excluded='other callers and direct DOS clocks, including2470/228a, execute unchanged'))
    if timed_selector_caller or operation=='item-use-command' or operation=='spell-immediate' and request['input']['index'] in (10,17):
        for mode,name,completed in ((15,'identifyDialog',identify_selectors),(25,'removeCurseDialog',remove_curse_selectors)):
            pending=selector_dialog is not None and selector_dialog['mode']==mode
            result_data[name]=dict(pending=pending,entries=selector_dialog['entries'] if pending else [],
                eligibleHandles=selector_dialog['eligibleHandles'] if pending else [],mode=mode if pending else 0,
                selectionConfirmation={k:selector_dialog['confirmation'][k] for k in ('title','text')} if pending and selector_dialog['confirmation'] else None,
                completedSelectors=len(completed),selectorResults=completed,wholeCallerCompleted=selector_dialog is None and pending_spell_choice is None)
    if name_serialization is not None:result_data['quantityNameSerialization']=name_serialization
    if operation=='queued-door':result_data['oracleContract']='original-1038:04a4-door-with-map-coordinate-0066-boundary'
    if operation == 'fixed-room-populate':
        result_data['fixedRoomPopulation'] = dict(placementCalls=fixed_room_context['placementCalls'],
            outputWords=fixed_room_context['outputWords'])
        result_data['oracleContract'] = dict(name='original-fixed-room-item-population-component', nativeEntry='1050:224c',
            wholeNativeRoutine=False, wholeNativeCommand=False,
            scope='original224c instructions and population callees in a relocated-code clone; one declared item-only descriptor table;1f42 supplies declared successful geometry; no placement/table-selection/actor/connection/failure equivalence claim')
    if operation=='special-room':
        result_data['specialRoom']=dict(placed=bool(result), outputWords=special_room_words,
            geometry=({'x': special_room_words[2], 'y': special_room_words[3],
                       'rightExclusive': special_room_words[0], 'bottomExclusive': special_room_words[1]} if result else None))
        result_data['oracleContract']=dict(name='original-special-room-placement', nativeEntry='1050:1f42',
            bounds=([special_room_words[2], special_room_words[3], special_room_words[0], special_room_words[1]] if result else None),
            wholeNativeRoutine=True, wholeNativeCommand=False,
            scope='original placement, object allocation and corridor callees; real temporary heap copies allocated/freed; output references published only on success; no generator/quest caller or allocation-failure equivalence claim')
    if operation=='trap-trigger':
        result_data['oracleContract']=dict(nativeEntry='1088:0b70',wholeNativeCommand=False,wholeNativeRoutine=pending_spell_choice is None,
            scope='actual current-tile trap dispatcher and reached native callees; existing presentation/import host retained; movement, scheduler and outer window caller excluded')
    if operation=='trap-trigger':
        result_data['nativeEntrySuspended']=pending_spell_choice is not None
        result_data['entryContract']=dict(nativeEntry='1088:0b70 case11 ->1050:0494/0714',wholeCallerCompleted=pending_spell_choice is None,
            returnValueAvailable=False,pendingBoundary='resource133 before DialogBox INIT; original trap dispatcher CPU retained before post-entry233 message; movement caller excluded')
    if operation=='fountain-drink':result_data['oracleContract']='original-1088:2134-command-body'
    if operation=='floor-pickup':result_data['oracleContract']='original-1038:04a4-pickup-28'
    if operation=='player-rest':result_data['oracleContract']='whole-native-1038:04a4-rest-59-80'
    if operation=='construct-fixed-state':
        funded=request['input'].get('startupInventory',False)
        if starting_dialog is not None:result_data['startingSpellDialog']=starting_dialog
        result_data['oracleContract']=dict(name='original-fixed-state-construction',
            nativeEntry=('1008:3194..3359' if starting_dialog is not None else '1008:3194..3313' if funded else '1008:3194..32f7')+' ->1050:0000 ->1050:0494'+(' ->1000:1e96(1)' if request['input'].get('activateInput',False) else ''),
            wholeNativeCommand=False,attributesAppliedBeforeInitialization=True,startupInventoryAndFunding=funded,
            originalInputActivation=request['input'].get('activateInput',False),
            hostContext=dict(viewportWidth=27,viewportHeight=28,parentWindow=0x1234,
                inventoryCreation=('declared successful CREATE/initial child SIZE, zero nonclient insets, logical font/cursor, absent system menu' if funded else 'excluded')),
            scope='fresh shippedDS and empty heap; original initialization and fixed-world entry; character creation dialog and icon tail excluded; optional startingSpell executes original133 INIT/OK through3359; activateInput explicitly calls1000:1e96(1), otherwise phase0 remains')
    if operation=='spell-learning':
        result_data['oracleContract']=dict(nativeEntry='1080:070a case104 ->10a8:0000',wholeNativeCommand=False,scope='original direct learning callback; no inventory, level, mana or known-spell patch')
    if operation=='rune-begin':
        result_data['oracleContract']=dict(name='original-direct-rune-producer',nativeEntry='1080:070a type126',
            arguments=[0,0,0,0,0,126],wholeNativeCommand=False,
            scope='actual shared direct126 producer, not an item-use caller or substituted expiry queue; no turn/time advance')
    if operation=='player-examine-host':
        result_data.update(examineTarget=None,examineBeeps=examine_beeps,cursorHostCalls=cursor_host_calls,nativeProjectionEntries=cursor_projection_entries,oracleContract='original-1038:04a4-examine-with-0066-Win16-host',cursorContract=dict(boundary='original0066-declared-Win16-host',wholeHostInput=True,windowMessageLoop=False,original0066Executed=cursor_projection_entries>0))
    if operation=='cursor-command':
        result_data.update(cursorHostCalls=cursor_host_calls,cursorLifecycleCalls=cursor_lifecycle_calls,cursorScreenPoint=cursor_screen_point,cursorBeeps=examine_beeps,
            nativeProjectionEntries=cursor_projection_entries,nativeCursorPlacementEntries=cursor_placement_entries,
            oracleContract=dict(nativeEntry='1038:04a4 ->1040:082c/0972/0eb2/088e/09d4 ->1058:0066/01c2',wholeNativeCommand=True,
                scope='original queued caller, door begin/confirm/cancel and mutable declared successful USER pointer/translations/cursor/capture; natural door autoqueue; no OS message-loop, desktop clipping, host failure or nonzero0330 repeat claim'))
    if operation=='cursor-to-map':
        result_data.update(cursorProjection=cursor_projection,cursorHostCalls=cursor_host_calls,nativeProjectionEntries=cursor_projection_entries,oracleContract='original-1058:0066-with-declared-Win16-host')
    if operation in ('player-disarm','player-examine'):
        result_data['examineTarget' if operation=='player-examine' else 'disarmTarget']=disarm_default
        result_data['oracleContract']='whole-native-1038:04a4-examine-19-1a-15' if operation=='player-examine' else 'whole-native-1038:04a4-disarm-confirm-35' if request['input'].get('stage') == 'confirm' else 'whole-native-1038:04a4-disarm-36-35-15'
        if operation=='player-examine':result_data['examineBeeps']=examine_beeps
        result_data['cursorContract']=dict(boundary='map-coordinate-0066-component-shim',wholeHostInput=False,original0066Executed=False)
    if operation in PAINT_CONTEXT_OPERATIONS and operation!='normal-paint':
        result_data['paintContract']=dict(nativeEntry='USER.UpdateWindow ->10a0:03aa(mode0)',
            normalCallerSites=['1040:0392','10a0:1cdf'],
            actualPainter=bool(paint.events) if paint is not None else False,explicitHostContext=paint is not None,
            hostBindings=dict(mainWindow=struct.unpack_from('<H',data,0x4eae)[0],cachedCompatibleDcs=list(struct.unpack_from('<2H',data,0x413c))),
            scope=('actual original normal painter/137e/1106/08c4; real API dirty-region tracking; successful abstract GDI, no pixels or automatic browser dirty-region provenance'
                   if paint is not None else 'legacy headless UpdateWindow counter only; no native WM_PAINT or actor-seen proof'))
    if operation in ('normal-paint','scene'):
        result_data['paintContract']=dict(nativeEntry='10a0:03aa(mode0,HWND)',actualPainter=True,explicitHostContext=True,
            dispatch='raw-WM_PAINT-even-empty-rcPaint',wholeNativeCommand=False,
            scope='original normal painter/137e/1106/08c4; registered actor refresh after empty tile rectangle; successful abstract GDI, no pixels or automatic browser paint provenance')
    if operation=='scene':
        result_data['paintContract'].update(nativeEntry='public semantic scene full-invalidate ->10a0:03aa(mode0)',
            dispatch='explicit-component-full-invalidate-and-normal-painter',wholeNativeCommand=False,
            scope='public Scene presentation component: full invalidate then original normal painter; no whole original gameplay caller or non-phase1 painter claim')
    if operation in PAINT_CONTEXT_OPERATIONS:
        result_data['paintContract']['afterHost']=(dict(clientRect=paint.client,dirtyRects=paint.regions(word(0x4eae))) if paint is not None else None)
        result_data['paintContract']['tierCDataRanges']=([dict(start=0x5b4,endExclusive=0x5b6,
            justification='brush-origin latch only: sole read10a0:0a82 gates13de/137e beforeFillRect; writes13cd/2a1b; actor flags,05b2,4104,RNG remain strict')]
            if paint is not None and paint.events else [])
    if operation=='equipment-transfer':
        result_data['oracleContract']='native-only-equipment-setup-composition'
    if operation=='spell-immediate' and request['input']['index'] in (10,17):
        result_data['oracleContract']=dict(name='original-learned-identify-controller' if request['input']['index']==10 else 'original-learned-remove-curse-controller',nativeEntry='10a8:00e4',wholeNativeCommand=False,
            scope='original mana, scheduler and01e0/1308/136c/1030:019c/resource131 callbacks; pendingSpellChoice marks resource133 before INIT; identifyDialog/removeCurseDialog mark131 after INIT; outerWNDPROC excluded')
    if operation=='spell-immediate' and request['input'].get('finishQueuedInput',False):
        result_data['oracleContract']=dict(name='spell-component-with-native-queued-delay',nativeEntry='10a8:00e4/0332',nativeQueuedEntry='1038:04a4',wholeNativeCommand=False,
            scope='original spell component followed by original04a4 for a queued paralysis delay; outer WNDPROC and terminal presentation excluded')
    if menu_cursor is not None:
        result_data.update(cursorHostCalls=cursor_host_calls,cursorLifecycleCalls=cursor_lifecycle_calls,cursorScreenPoint=cursor_screen_point,
            nativePlacementEntries=cursor_placement_entries,cursorPreparationEvents=cursor_preparation_events,cursorInputEvents=cursor_input_events,
            cursorContract=dict(nativeEntry='10a8:07b4 ->1058:0252/01c2',original0252Executed=any(event['nativeEntry']=='1058:0252' for event in cursor_preparation_events),
                scope='declared menu USER pointer/client origin, original cursor preparation before queued input; later target pair is a separate external click; no whole USER lifecycle claim'))
    if operation=='spell-immediate' and request['input'].get('wholeInput',False):
        result_data['oracleContract']=dict(name='original-learned-spell-input-callers',nativeEntry='1000:019c MENU95 ->10a8:00e4;1000:0b72 WM_CHAR ->1038:0000/04a4',
            wholeNativeCommand=pending_spell_choice is None and selector_dialog is None,
            scope='declared shortcut0 menu producer and optional dungeon Enter/Escape, including original queued tails; existing pointer/resource/XP hosts remain partial; no manual queue drain or whole USER lifecycle claim')
    if observe_spell_choice:
        result_data['pendingSpellChoice']=({k:pending_spell_choice[k] for k in ('level','choices')} if pending_spell_choice else None)
    if operation in ('player-wait', 'queued-movement', 'player-run', 'player-rest', 'mana-rest', 'player-search', 'player-disarm'):
        result_data['nativeEntrySuspended']=pending_spell_choice is not None or selector_dialog is not None or pending_entry_ack is not None
        if operation=='queued-movement' and 'acknowledge' in request['input']:
            result_data['pendingEntryAcknowledgement']=pending_entry_ack
            result_data['entryStoryPages']=story_pages
        result_data['entryContract']=dict(nativeEntry=('1038:04a4 action40' if operation == 'player-wait' else '1038:04a4 original running loop' if operation == 'player-run' else '1038:04a4 ->1038:0f62/10ce rest loop' if operation == 'player-rest' else '1038:10ce mana rest loop' if operation == 'mana-rest' else '1038:04a4 ->1040:1686 search' if operation == 'player-search' else '1038:04a4 ->1040:0d12 Disarm' if operation == 'player-disarm' else '1038:04a4 ->1040:021d attack/022f scheduler/0234..0274 object cleanup or ordinary movement') + ' ->1058:0bb0 including original player/world expiry',
            wholeCallerCompleted=pending_spell_choice is None and selector_dialog is None and pending_entry_ack is None, returnValueAvailable=False,
            pendingBoundary='original1030:01e6 resource131 or1058:1398 resource133 before DialogBox INIT; 1058:1d72 parchment acknowledgement may also retain queued-movement; actual outer caller CPU retained (direct10ce for mana-rest,04a4 otherwise); result0 is typed void-ABI placeholder, not native AX')
    if operation=='turn':
        result_data['nativeEntrySuspended']=pending_spell_choice is not None or selector_dialog is not None
        result_data['entryContract']=dict(nativeEntry='1058:0bb0 including original calendar player/world expiry order',
            wholeCallerCompleted=pending_spell_choice is None and selector_dialog is None, returnValueAvailable=primary_returned,
            primaryCallerCompleted=primary_returned, queuedAdapterStarted=queued_adapter_started,
            queuedAdapterPending=primary_returned and (pending_spell_choice is not None or selector_dialog is not None),
            returnScope='original primary1058:0bb0 AX captured before legacy queued-time child; unavailable primary result uses typed0 placeholder',
            pendingBoundary='original1030:01e6 resource131 or1058:1398 resource133 before DialogBox INIT; nativeEntrySuspended describes retained CPU in primary or queued child; wholeCallerCompleted describes the composite adapter, separately from primary return availability')
    if operation=='player-expiry':
        result_data['nativeEntrySuspended']=pending_spell_choice is not None or selector_dialog is not None
        result_data['entryContract']=dict(nativeEntry='1080:02e4 ->0332 ->070a and reached original effect callees',
            wholeCallerCompleted=pending_spell_choice is None and selector_dialog is None,
            pendingBoundary='original1030:01e6 resource131 or1058:1398 resource133 DialogBox before presentation INIT; outer player expiry CPU context retained; enclosing1058:0bb0 scheduler excluded')
    if trace_level_entry_clock:
        result_data['nativeLevelEntryClockTrace'] = level_entry_clocks
        result_data['nativeLevelEntryStackTrace'] = level_entry_stack
        result_data['nativeLevelEntryStackWrites'] = level_entry_stack_writes
    if level_entry_stack_words is not None:
        result_data['nativeLevelEntryStackOverride'] = {'words': level_entry_stack_words,
            'scope': 'synthetic caller-stack words at 1050:0601; not an observed host history'}
    if operation=='level-enter':
        result_data['nativeEntrySuspended']=pending_spell_choice is not None or selector_dialog is not None or pending_entry_ack is not None
        result_data['pendingEntryAcknowledgement']=pending_entry_ack
        if 'acknowledge' in request['input']:result_data['entryStoryPages']=story_pages
        result_data['entryContract']=dict(nativeEntry='1050:0494/0714',wholeCallerCompleted=pending_spell_choice is None and selector_dialog is None and pending_entry_ack is None,
            pendingBoundary='1058:1d72 resource36a before MessageBox for acknowledge=false; 1058:1398 resource133 DialogBox before presentation INIT when spell choice pending; CPU retained, no default choice')
    if church_dialog is not None and church_dialog['context'] is not None:
        result_data['templeDialog']=dict(selectedService=word(0xcc2),closed=church_dialog['ended'],
            confirmationPending=church_dialog['confirmationPending'],
            removeCursePending=church_dialog['selector'] is not None,
            selectionConfirmation={k:selector_dialog['confirmation'][k] for k in ('title','text')} if selector_dialog and selector_dialog['confirmation'] else None,
            removeCurseEntries=church_dialog['selector']['entries'] if church_dialog['selector'] else [],
            removeCurseEligibleHandles=church_dialog['selector'].get('eligibleHandles',[]) if church_dialog['selector'] else [],
            removeCurseSelectors=church_dialog['selectors'],
            enabledServices=[i for i in range(0xcc,0xd8) if church_dialog['enabled'].get(i,True)],
            nativeEntry='1088:059c',callback='1030:0a38',wholeCallerCompleted=church_dialog['ended'],
            scope='original movement caller suspended at resource136; original init/service/Exit and declared resource131 selector0210 callbacks; original caller resumes only after Exit; original selector question1030:0295 resource37b retains its actual CPU continuation until explicitYes/No')
    if quantity_dialog is not None and quantity_dialog['started']:
        result_data['quantityDialog']=dict(sourceHandle=quantity_dialog['sourceHandle'],sourceContainer=quantity_dialog['sourceContainer'],
            purseSource=quantity_dialog['purseSource'],defaultText=quantity_dialog['defaultText'],pending=not quantity_dialog['ended'],
            selectedHandle=quantity_dialog['result'] or 0,removeOriginal=quantity_dialog['removeOriginal'],nativeCallback='1030:23b0',resource=0x137,
            scope='original INIT/OK/Cancel, edit105 max255-byte text; cursor/centering API arguments are presentation only')
    if operation=='quantity-select':
        result_data['oracleContract']=dict(name='original-number-dialog-callback',nativeEntry='1030:23b0',wholeNativeCommand=False,
            scope='caller globals explicitly bound to actual quantity child/source; original callback and optional explicit0162 restoration composition only, not subsequent0ed0 transfer')
    if operation=='currency-change':
        result_data['oracleContract']=dict(name='original-currency-helper',
            nativeEntry={'pay':'1058:176a','credit':'1058:18f6','collect':'1068:179a','transfer':'1068:1834'}[request['input']['mode']],
            wholeNativeCommand=False,scope='complete original currency helper; caller admission and UI/scheduler envelope are separate')
    if operation in ('terminal-cleanup','terminal-phase','terminal-complete','terminal-window'):
        result_data['terminalCleanup']=dict(freeOrder=[event['handle'] for event in allocation_trace if event['operation']=='free'],retainedHandles=sorted(heap),destroyedWindows=inventory_windows.destroyed if inventory_windows is not None else [],destroyedIcons=destroyed_icons)
    if operation=='terminal-cleanup':
        result_data['oracleContract']=dict(nativeEntry='1008:336c',wholeNativeCommand=False,scope='actual terminal world/inventory/cache/effect teardown; no phase4 painter,35b8 score or phase-transition caller',
            windowHostBoundary='declared WM_DESTROY parent-first then children; actual1018/1020 callbacks, primary Microsoft message ordering, no claim of complete Win3.1 host emulation')
    if operation in ('terminal-phase','terminal-complete','terminal-window'):
        result_data['terminalPhase']=dict(hostCalls=terminal_host_calls)
        result_data['nativeTerminalHostCalls']=terminal_raw_host_calls
        result_data['oracleContract']=dict(nativeEntry='1000:1e96(5/6/7) ->1008:336c ->1000:1b7c',wholeNativeCommand=False,
            scope='actual terminal phase continuation; hostCalls observe outer1e96/1b7c imports with GetMenu-return identity projected to its owning window; cleanup host regions separate; no phase4 WM_PAINT/score caller')
    if operation in ('terminal-complete','terminal-window'):
        result_data['scoreWindow']=score_window
        result_data['nativeScoreCallbacks']=score_callbacks
        result_data['nativeScoreWindowCalls']=score_window_calls
        result_data['nativeScorePostedMessages']=score_posted
        result_data['scoreWindowPaints']=score_paints if 'highScoreActions' in request['input'] else None
        result_data['oracleContract']=dict(nativeEntry='1008:35b8 ->27ba/1000:1e96/336c/29e6',wholeNativeCommand=False,
            scope='actual terminal finalizer; successful HighScore creation executes original2a74 WM_CREATE with declared standard Button controls/procedure identities; only explicit highScoreActions trigger actual2a74 Paint/Reset/Done/Close; declared standard-control host and GDI, not complete Win3.1 window emulation')
    if operation=='terminal-window':
        result_data['terminalWindowPaints']=main_paints
        result_data['nativeTerminalFormatters']=main_formatters
        result_data['nativeFormatterScratch']=output_data[0x0ccc:0x0cd4].hex()
        result_data['terminalFormatterContract']=dict(nativeEntry='1010:07e6',producerEntries=['1008:18b8','1008:1b94'],pointerWords=[0xccc,0xcd0] if main_formatters else [],strictBytes=[0xcce,0xccf,0xcd2,0xcd3],identity='terminal-date-output',scope='EpisodeI successful terminal date formatter only; actual Base/Current invariants retained; unrelated FILE tableA30..AC8 and all other data unchanged')
        result_data['mainPaintHost']=dict(clientRect=main_region.client,dirtyRects=main_region.regions(word(0x4eae)))
        result_data['oracleContract']=dict(nativeEntry='1000:0b72 WM_PAINT ->1008:18b8/1b94 ->0fa1/35b8',wholeNativeCommand=True,
            scope='actual phase4/5/6 main WM_PAINT and original phase4 finalizer; declared successful MM_TEXT GDI resources, fixed 8x16 text measurement presentation host; raw CRT formatter stream pointers retained, not normalized')
    if score_environment is not None:
        result_data['scoreUpdate']=dict(nativeEntry='1008:27ba ->260c/26ec',wholeNativeCommand=False,
            file=None if score_environment['contents'] is None else score_environment['contents'].hex(),
            table=output_data[0x41e0:0x48c0].hex(),operations=score_environment['operations'],
            scope='actual score load/rank/insert/write with declared virtual CRT streams and module filename; phase4 WM_PAINT/cleanup/HighScore child lifecycle excluded')
    if operation == 'item-name':
        result_data['itemName'] = bytes(cpu.mem_read(0xdf000, 512)).split(b'\0', 1)[0].decode('latin1')
    if operation == 'item-name-command':
        result_data['nameObjectDialog']=dict(opened=name_dialog['started'],defaultText=name_dialog['defaultText'],
            selectedHandle=name_dialog['selectedHandle'],
            accepted=name_dialog['started'] and request['input']['text'] is not None,
            nativeEntry='1028:143a',callback='1030:1236',resource=0x132,wholeCallerCompleted=True)
        result_data['oracleContract']=dict(name='original-name-object-command',nativeEntry='1028:143a ->1030:1236',
            wholeNativeCommand=True,scope='original selected-item gating, resource132 INIT/OK/Cancel, name lifetime and caller refresh; declared modal Win16 edit host')
    if operation == 'spell-menu-command':
        result_data['spellMenuDialog']=dict(initialSlots=spell_menu_dialog['initialSlots'],initialSlotTexts=spell_menu_dialog['initialSlotTexts'],
            choices=spell_menu_dialog['lists'][0x43a],slots=list(struct.unpack_from('<10h',output_data,0x81c)),
            slotTexts=spell_menu_dialog['lists'][0x439],count=struct.unpack_from('<H',output_data,0x81a)[0],pending=not spell_menu_dialog['ended'],
            selectedSlot=spell_menu_dialog['selection'][0x439],selectedChoice=spell_menu_dialog['selection'][0x43a])
        result_data['spellMenuEntries']=use_menus.menus[spell_menu_dialog['popup']]
        result_data['oracleContract']=dict(name='original-spell-menu-dialog-caller',nativeEntry='1000:019c menuD1 ->1030:27ca',
            wholeNativeCommand=spell_menu_dialog['ended'],wholeDialogCaller=spell_menu_dialog['ended'],
            scope='original resource13b INIT/Assign/Done, native0580/0724/1e5c and formatter, caller procedure cleanup and queued0ab7 tail; declared Win16 listboxes/menu objects, successful procedure/dialog allocation and absent toolbar children; Help and USER activation/lifetime excluded')
    if operation == 'character-details-command':
        result_data['characterDetailsDialog']=dict(texts=character_dialog['initialTexts'],bars=character_dialog['bars'],
            ranges=character_dialog['ranges'],defaultText=character_dialog['initialTexts'][0x97],accepted=text is not None,
            customIcon=output_data[0x4d23],nameBuffer=output_data[0x40ae:0x40fe].hex(),attributes=character_dialog['attributes'])
        result_data['characterDetailsIconRequests']=character_dialog['iconRequests']
        result_data['characterDetailsIconControls']=character_dialog['icons']
        result_data['oracleContract']=dict(name='original-character-details-dialog-caller',nativeEntry='1000:019c menuBC ->1030:1b90 ->1030:1be6',
            wholeNativeCommand=True,wholeDialogCaller=True,
            scope='original resource135 INIT/name-only OK/Cancel, optional original nested140 Attributes callbacks, caller cleanup and queued0ab7 tail; existing custom icon/path preserved; original0e16 changed-path file/icon loader, Help and USER activation/lifetime excluded',
            iconIdentity='declared host LoadIcon resource identity0x4000+resource; DS4d24 is a two-byte process-local HICON, not gameplay')
    if operation == 'gameplay-options-command':
        result_data['gameplayOptionsDialog']=dict(initialRaw=[options_dialog['initial'][0x3e9+i] for i in range(7)],
            checks=[bool(options_dialog['initial'][0x3e9+i]) for i in range(7)],
            committed=options_dialog['ended'])
        result_data['optionsWindowCalls']=options_dialog['showCalls']
        result_data['oracleContract']=dict(name='original-options-dialog-callback',nativeEntry='1030:2a40',
            wholeNativeCommand=False,scope='actual resource13e INIT/OK and original1000:1ab8 plus1000:0b72/0fd0 WM_SIZE DS writes under declared software-host client dimensions; commandD3 caller, Win16 outer-to-client metrics, repaint and description HWND callback excluded')
    if review_dialog is not None:
        result_data['storyResourceOutcomes']=review_dialog['resourceOutcomes']
        result_data['storyWindowPaintState']=dict(mainEnabled=review_dialog['mainEnabled'],
            history=output_data[0x4d2e:0x4d3e].hex(),
            texts=[dict(index=index,page=review_dialog['windowWords'][window['handle']].get(0,0),
                remaining=review_dialog['windowWords'][window['handle']].get(2,0),alive=window['alive'],
                dirty=window['dirty'],lastPaintText=window['lastPaintText'])
                for index,window in enumerate(review_dialog['textWindows'])],
            paintCalls=review_dialog['paintCalls'],
            scope='initial dirty state and outer-sized client rectangle are declared CreateWindow host inputs; explicit INVALIDATERECT and single requested WM_PAINT run original code; no automatic repaint, nonclient metrics, pixel output or USER retry/lifetime proof')
    if operation == 'review-story-command':
        result_data['reviewStoryDialog']=review_dialog['actions']
        result_data['reviewStoryResourceLoads']=review_dialog['resourceLoads']
        result_data['reviewStoryPendingSaveAs']=review_dialog['pendingSaveAs']
        result_data['oracleContract']=dict(name='original-review-story-dialog-callback',nativeEntry='1030:2930',wholeNativeCommand=False,
            scope=('actual1000:019c Review caller and queued tail with a declared successful10b0:0000 return and modal host; file writing, geometry and USER sibling destruction order excluded' if inputs.get('wholeCaller') else 'actual resource13d and story callbacks with a declared successful10b0:0000 return; file writing, Win16 dialog owner setup, geometry, USER sibling destruction order and outer caller continuation excluded' if inputs.get('saveResult') == 1 else 'actual resource13d INIT/WM_COMMAND callback and original story presenter/text-window callbacks through pending10b0:0000 Save As entry; Win16 dialog owner setup, window geometry, USER-owned sibling destruction order and Save As continuation excluded'))
    if operation == 'story-text-command':
        result_data['storyTextWindows']=review_dialog['actions']
        result_data['storyTextPresenterRequests']=story_pages
        result_data['storyTextResourceLoads']=review_dialog['resourceLoads']
        result_data['storyTextPendingSaveAs']=review_dialog['pendingSaveAs']
        result_data['oracleContract']=dict(name='original-campaign-story-text-windows',nativeEntry='1088:1aee ->1088:1c4a/1faa',wholeNativeCommand=False,
            scope='original story presenter/text-window callbacks through pending10b0:0000 Save As entry under declared owner HWND; Win16 geometry, USER lifetime and Save As continuation excluded')
    if movement_story_host:
        result_data['queuedStoryWindowHost']=dict(mainEnabled=review_dialog['mainEnabled'],
            texts=[dict(index=index,handle=window['handle'],owner=window['owner'],alive=window['alive'],
                page=review_dialog['windowWords'][window['handle']].get(0,0),
                remaining=review_dialog['windowWords'][window['handle']].get(2,0))
                for index,window in enumerate(review_dialog['textWindows'])],
            resourceLoads=review_dialog['resourceLoads'],modalOwners=review_dialog['modalOwners'],
            actions=review_dialog['actions'],pendingSaveAs=review_dialog['pendingSaveAs'])
        result_data['storyTextPendingSaveAs']=review_dialog['pendingSaveAs']
        result_data['storyTextWindows']=dict(mainEnabled=review_dialog['mainEnabled'],
            texts=[{key:text[key] for key in ('index','page','remaining')}
                   for text in result_data['queuedStoryWindowHost']['texts'] if text['alive']])
        result_data['oracleContract']=dict(nativeEntry='1038:04a4 ->1040:0392 ->1088:0b70/177c ->1088:1aee/1c4a',
            wholeNativeCommand=False,wholeQueuedCaller=True,
            storyWindowHost=dict(nativePresenter=True,
                scope='original queued movement/event caller, actual presenter/text WM_CREATE and explicit storyActions callbacks through pending10b0:0000 Save As entry; optional move resumes direct1038:04a4 after main enable without draining posted merchant/modal continuations; declared Win16 resource/child host, not outer USER routing, pixel output, automatic repaint or Save As completion'))
    if operation == 'item-use':
        result_data['oracleContract'] = dict(ITEM_USE_ORACLE_CONTRACT)
    if operation == 'item-use-selection':
        result_data['oracleContract'] = dict(name='original-item-selection-dispatch',
            nativeEntry='1068:1522', originalSelectionPreserved=True, wholeNativeCommand=False,
            scope='original selection dispatch and existing target continuation; WNDPROC menu lifecycle not invoked')
    if operation == 'item-use-command':
        result_data['oracleContract']=dict(name='original-wm-command-use',nativeEntry='1000:019c',
            menuGenerationEntry='1028:04c4',wholeNativeCommand=True,wholeInitialCommand=True,
            initialCommandCompleted=pending_spell_choice is None and selector_dialog is None,
            spellChoiceBoundary='original1058:1398 resource133 before DialogBox INIT; CPU context retained until actual choice',
            wholeTargetLifecycle=False if 'target' in request['input'] or request['input'].get('cancel') else None,
            scope='whole initial WM_INITMENUPOPUP/WM_COMMAND including declared synchronous modal choice; optional target/cancel uses existing direct continuation, not its whole WNDPROC lifecycle; story-window lifecycle separate',
            synchronousModalAdapter='wholeitemcommand uses original1030:019c/resource131/0210 callbacks and0708 index resolution; partial legacy operations retain existing headless modal adapter')
        result_data['useCommandMenu']=use_command_menu
        result_data['nativeWindowTextCalls']=whole_use_window_text
        if item_story_host:
            result_data['itemStoryWindowHost']=dict(mainEnabled=review_dialog['mainEnabled'],
                texts=[dict(index=index,handle=window['handle'],owner=window['owner'],alive=window['alive'],
                    page=review_dialog['windowWords'][window['handle']].get(0,0),
                    remaining=review_dialog['windowWords'][window['handle']].get(2,0))
                    for index,window in enumerate(review_dialog['textWindows'])],
                resourceLoads=review_dialog['resourceLoads'],modalOwners=review_dialog['modalOwners'])
            result_data['oracleContract']['storyWindowHost']=dict(nativePresenter=True,
                scope='original1088:1aee and WM_CREATE through live descriptor/modal boundary; latest created live text is declared GetActiveWindow owner; no USER activation/lifetime or arbitrary modal input replay',
                scriptedXpChoices='existing direct level-choice core adapter, not original DialogBox callbacks')
    if inventory_windows is not None:
        result_data['inventoryWindowState']=dict(destroyed=inventory_windows.destroyed,callbacks=window_callback_results,
            windows={str(handle):window for handle,window in inventory_windows.windows.items()},selectionChecks=inventory_selection_checks)
    if operation=='item-factory' and request['input'].get('allowAttachFailure'):
        result_data['factoryAttachment']=factory_attachment
    if is_sort_operation:
        result_data['sortInvalidatedWindows']=sort_invalidations
        result_data['oracleContract']=dict(nativeEntry='1000:019c menuB6 ->1068:1b7c ->1000:0ab7/1038:04a4' if operation=='sort-pack-command' else '1068:1b7c ->1bd8/1956/1010:0932',wholeNativeCommand=operation=='sort-pack-command',wholeNativeRoutine=True,scope='actual menu caller and queued-input tail' if operation=='sort-pack-command' else 'actual sort routine; parent window-procedure tail and asynchronous repaint excluded')
    if operation in ('container-open', 'container-take'):
        result_data['oracleContract'] = dict(
            name='headless-container-first-open-tail' if operation == 'container-open' else 'container-transfer-helper-composition',
            nativeEntry='1028:0298 prologue ->03bf' if operation == 'container-open' else '1068:06d4 ->1068:0162 [restore0162 on failure] ->1058:10b8 ->1058:0bb0',
            wholeNativeCommand=False,
            scope='Original first-open page6/flag tail only; native entry is patched to skip window creation.' if operation == 'container-open' else 'Already-open ordinary source; original remove/append/restore/scaled100/scheduler helpers only.',
            excluded='Native window creation, logical rows/selection, layout and whole1020:0ed0 caller; public window save/load has separate whole-window tests.')
    if operation in ('merchant-sale', 'merchant-buy', 'merchant-identify', 'inventory-transfer', 'item-drop'):
        result_data['oracleContract'] = 'native-1018:0000-release' if request.get('nativeWindowCaller') is True else 'whole-native-1020:0ed0'
    if operation=='merchant-identify':
        result_data['identificationDialog']=dict(pending=identification_dialog['pending'],answered=identification_dialog['answered'],
            text=identification_dialog['text'],fee=identification_dialog['fee'],nativeEntry='1020:12c9',
            wholeCallerCompleted=not identification_dialog['pending'] and not (quantity_dialog['started'] and not quantity_dialog['ended']))
    if operation=='merchant-buy':
        result_data['purchaseDialog']=dict(pending=purchase_dialog['pending'],answered=purchase_dialog['answered'],
            text=purchase_dialog['text'],price=purchase_dialog['price'],reachedUiTail=purchase_dialog['reachedUiTail'],
            sourceCount=purchase_dialog['sourceCount'],nativeEntry='1020:13bf',wholeCallerCompleted=not purchase_dialog['pending'] and not (quantity_dialog['started'] and not quantity_dialog['ended']))
    if operation=='merchant-sale':
        result_data['comparisonAdapterLimitations']=[MERCHANT_SALE_ADAPTER_LIMITATION]
    if magic_arrow_target is not None and operation!='spell-immediate' or request.get('operation') in ('item-use', 'item-use-selection', 'item-use-command') and request['input'].get('cancel'):
        result_data['targetPrompts'] = magic_arrow_prompts
    if allocation_trace is not None:
        result_data['localAllocationTrace'] = allocation_trace
    return result_data


if __name__ == '__main__':
    for line in sys.stdin:
        try:
            print(json.dumps(step(json.loads(line)), separators=(',', ':')), flush=True)
        except Exception as error:
            print(json.dumps(dict(error=str(error), errorType=type(error).__name__)), flush=True)
