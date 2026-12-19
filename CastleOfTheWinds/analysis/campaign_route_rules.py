"""Pure campaign decisions and explicit native input-context mappings; no runtime I/O."""
from datetime import datetime,timezone
import copy
from collections import deque
import struct

DIRECTIONS = ((0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1))

class PaintHostState(dict):
    """Logical game state with separate observed main-window provenance."""
    def __init__(self, state, paint_host=None):
        super().__init__(state)
        self.paint_host = copy.deepcopy(paint_host)


def exact_rectangle_union(rectangles):
    """Canonical geometric union, retaining holes and ignoring redundant components."""
    rectangles = [tuple(r) for r in rectangles if r[0] < r[2] and r[1] < r[3]]
    edges = sorted({y for r in rectangles for y in (r[1], r[3])})
    bands = []
    for top, bottom in zip(edges, edges[1:]):
        intervals = []
        for left, right in sorted((r[0], r[2]) for r in rectangles if r[1] <= top and bottom <= r[3]):
            if intervals and left <= intervals[-1][1]:
                intervals[-1] = (intervals[-1][0], max(intervals[-1][1], right))
            else:
                intervals.append((left, right))
        if not intervals:
            continue
        intervals = tuple(intervals)
        if bands and bands[-1][1] == top and bands[-1][2] == intervals:
            bands[-1] = (bands[-1][0], bottom, intervals)
        else:
            bands.append((top, bottom, intervals))
    return tuple(bands)


def paint_comparison_context(state, host):
    """Project only successful software-host process identities, never gameplay bytes."""
    if not isinstance(host, dict) or set(host) != {'clientRect', 'dirtyRects', 'virtualResources'} or type(host['virtualResources']) is not bool:
        raise ValueError('Actual paint-host client, dirty regions and resource policy are required')
    def rectangle(value):
        if not isinstance(value, (list, tuple)) or len(value) != 4 or any(type(x) is not int or not -32768 <= x <= 32767 for x in value):
            raise ValueError('Invalid observed Win16 rectangle')
        return list(value)
    client = rectangle(host['clientRect'])
    if client[:2] != [0, 0] or client[2] <= 0 or client[3] <= 0 or not isinstance(host['dirtyRects'], list):
        raise ValueError('Invalid observed paint client or pending regions')
    context = dict(clientRect=client, dirtyRects=[rectangle(r) for r in host['dirtyRects']])
    data = bytearray.fromhex(state['data'])
    if len(data) != 65536:
        raise ValueError('Paint projection requires a complete game data segment')
    if host['virtualResources']:
        # Original successful bootstrap owns a main HWND and two compatible DCs.
        # Their numeric identities are process-local; availability is explicit.
        for offset, value in ((0x4eae, 0x1234), (0x413c, 0x7777), (0x413e, 0x7778)):
            struct.pack_into('<H', data, offset, value)
    return dict(state, data=data.hex()), context


def require_same_paint_host(expected, actual):
    if not isinstance(actual, dict) or actual.get('clientRect') != expected['clientRect']:
        raise AssertionError('Paint client mismatch')
    if exact_rectangle_union(actual['dirtyRects']) != exact_rectangle_union(expected['dirtyRects']):
        raise AssertionError('Pending paint region mismatch')


class AnimationClockState(PaintHostState):
    """Game-state mapping with separate, nonserialized observed animation inputs."""
    def __init__(self, state, trace, session=None, paint_host=None):
        super().__init__(state, paint_host)
        self.animation_clock_trace = trace
        self.animation_clock_session = session
        self.inventory_transfer_tail = None

    def animation_clock_samples_to(self, after):
        before=self.animation_clock_trace
        following=getattr(after,'animation_clock_trace',None)
        if not isinstance(before,dict) or not isinstance(following,dict):
            raise ValueError('Actual animation-clock input trace is missing')
        if self.animation_clock_session != getattr(after,'animation_clock_session',None):
            raise ValueError('Actual animation-clock input trace changed session')
        start,end,samples=following.get('start'),following.get('end'),following.get('samples')
        cursor=before.get('end')
        if (type(start) is not int or type(end) is not int or type(cursor) is not int or
                not isinstance(samples,list) or end-start!=len(samples) or not start<=cursor<=end or
                any(type(value) is not int or not 0<=value<8640000 for value in samples)):
            raise ValueError('Actual animation-clock input trace is invalid or its prefix was evicted')
        return samples[cursor-start:]

MERCHANT_SALE_ADAPTER_LIMITATION = ('Managed/public sale adapter lacks original1020:1890-18d4 pre-time source-count capture before191c->1058:0bb0 inventory-changing callbacks. Active phase2 qualifies the input envelope, not actor inactivity. Strict logical selection comparisons must fail any resulting difference; no fields are excluded.')

def merchant_sale_context(state, inputs):
    """Declare the original bag/merchant object-list envelope from BEFORE ownership.

    These rows exist only in comparison copies, never in the public session.
    Logical owner/selection fields remain strict; no native output is copied.
    Active phase2 is an envelope qualifier, never a promise of paused actors.
    """
    data=bytes.fromhex(state['data']);records=state['records']
    word=lambda raw,offset:struct.unpack_from('<H',raw,offset)[0]
    handle=inputs.get('handle');shop=word(data,0x5ae)
    if type(handle) is not int or not 0<handle<=65535 or type(inputs.get('proceed')) is not bool:
        raise ValueError('Sale context requires an item handle and explicit yes/no decision')
    if shop not in (0,1,3,4,5,6,7):raise ValueError('Sale context requires an actual retail or junk merchant')
    if data[0x4eb6]!=2:raise ValueError('Original sale comparison context requires an active phase2 merchant')
    player_handle=word(data,0x4dea);player=bytes.fromhex(records[str(player_handle)]);bag=word(player,108)
    if bag and str(bag) not in records:raise ValueError('Sale context requires a retained bag')
    belt=word(player,63)
    owners=[player_handle]+([bag] if bag else [])
    if belt and records.get(str(belt)) and bytes.fromhex(records[str(belt)])[0]==15:owners.append(belt)
    opened=inputs.get('sourceContainer')
    if opened and opened not in owners:owners.append(opened)
    matches=[]
    for owner in owners:
        if str(owner) not in records:continue
        raw=bytes.fromhex(records[str(owner)]);count=word(raw,36)
        matches.extend((owner,index) for index in range(count) if word(raw,43+index*5)==handle)
    if len(matches)!=1:raise ValueError('Sale context requires unique source ownership')
    source,index=matches[0];stock=0 if shop==3 else word(data,0x52e+shop*14)
    if shop!=3 and (not stock or str(stock) not in records):raise ValueError('Sale context requires actual merchant stock')
    parents=([bag] if bag else [])+[stock]
    target_row=len(parents)-1
    if source not in (player_handle,bag):parents.append(source)
    source_row=None if source==player_handle else parents.index(source)
    rows=bytearray(17*len(parents))
    for row,owner in enumerate(parents):
        start=row*17;struct.pack_into('<H',rows,start,row+2);rows[start+10]=2;rows[start+11]=row
        rows[start+11]=1 if row==target_row else 0
        struct.pack_into('<HH',rows,start+13,index if row==source_row else 65535,owner)
    before={0x4b60:bytes(rows),0x4cbc:struct.pack('<H',len(parents)),0x4d88:struct.pack('<H',1),0x4914:struct.pack('<H',65535 if source_row is None else source_row),
            0x1c6:struct.pack('<H',index),0x1c8:struct.pack('<H',index),0x4d8c:struct.pack('<H',handle),0x4ebc:struct.pack('<H',1)}
    return dict(before=before,bagHandle=bag,stockHandle=stock,sourceIndex=index,sourceHandle=source,
                sourceRow=source_row,sourceWindow=1 if source_row is None else source_row+2,targetRow=target_row,targetWindow=target_row+2)


def merchant_buy_context(state, inputs):
    """Original retail stock/bag HWND rows, in comparison copies only."""
    data=bytes.fromhex(state['data']);records=state['records']
    word=lambda raw,offset:struct.unpack_from('<H',raw,offset)[0]
    handle=inputs.get('handle');shop=word(data,0x5ae)
    if type(handle) is not int or not 0<handle<=65535 or type(inputs.get('proceed')) is not bool:
        raise ValueError('Purchase context requires an item and explicit price decision')
    if data[0x4eb6]!=2 or shop not in (0,1,4,5,6,7):
        raise ValueError('Purchase context requires an active retail merchant')
    player=bytes.fromhex(records[str(word(data,0x4dea))]);bag=word(player,108)
    stock=word(data,0x52e+shop*14)
    if not bag or not stock or str(bag) not in records or str(stock) not in records:
        raise ValueError('Purchase context requires actual stock and bag records')
    raw=bytes.fromhex(records[str(stock)]);count=word(raw,36)
    if len(raw)<40+count*5:raise ValueError('Truncated purchase stock')
    indices=[i for i in range(count) if word(raw,43+i*5)==handle]
    if len(indices)!=1:raise ValueError('Purchase context requires unique stock ownership')
    item=bytes.fromhex(records[str(handle)]);quantity=bool(item[9]&8)
    if quantity and 'quantityText' not in inputs:
        raise ValueError('Quantity purchase context requires its actual text or Cancel')
    index=indices[0];rows=bytearray(34)
    for row,owner in enumerate((stock,bag)):
        start=row*17;struct.pack_into('<H',rows,start,row+2);rows[start+10]=2;rows[start+11]=1-row
        struct.pack_into('<HH',rows,start+13,index if row==0 else 65535,owner)
    before={0x4b60:bytes(rows),0x4cbc:struct.pack('<H',2),0x4d88:struct.pack('<H',1),
            0x4914:bytes(2),0x4156:data[0x4156:0x4158],0x1c6:struct.pack('<H',index),
            0x1c8:struct.pack('<H',index),0x4d8c:struct.pack('<H',handle),0x4ebc:struct.pack('<H',1)}
    return dict(before=before,stockHandle=stock,sourceIndex=index,handle=handle,
                quantity=quantity,proceed=inputs['proceed'])


def merchant_buy_after_context(context, outcome):
    """Project original179f selection from the actual PRE-191c purchase receipt."""
    before=context['before'];rows=bytearray(before[0x4b60]);tail=False
    if outcome is not None:
        outcome={key[0].lower()+key[1:]:value for key,value in outcome.items()}
        if (outcome.get('destination')!='bag' or outcome.get('sourceOwner')!=context['stockHandle'] or
                outcome.get('fromHand') is not False or outcome.get('targetIsIcon') is not False or
                type(outcome.get('handle')) is not int or not 0<outcome['handle']<=65535 or
                not context['quantity'] and outcome['handle']!=context['handle']):
            raise ValueError('Purchase receipt has the wrong source, target or item')
        if (type(outcome.get('reachedUiTail')) is not bool or type(outcome.get('sourceCount')) is not int or
                not 0<=outcome['sourceCount']<=65535 or not context['proceed']):
            raise ValueError('Invalid pre-scheduler purchase receipt')
        tail=outcome['reachedUiTail']
        if tail:
            count=outcome['sourceCount'];signed_count=count if count<32768 else count-65536
            selected=context['sourceIndex']
            selected=65535 if not count else (selected-1)&65535 if struct.unpack_from('<h',rows,13)[0]>=signed_count else selected
            struct.pack_into('<H',rows,13,selected);struct.pack_into('<H',rows,30,0)
    return {0x4b60:bytes(rows),0x4cbc:before[0x4cbc],0x4d88:before[0x4d88],
            0x4156:before[0x4156],0x4914:struct.pack('<H',1 if tail else 0),
            0x1c6:struct.pack('<H',65535),0x1c8:struct.pack('<H',65535)}


def merchant_buy_public_messages(native, managed, public_prompt):
    keys=('pending','answered','text','price','reachedUiTail','sourceCount','wholeCallerCompleted')
    original=native['purchaseDialog'];replay=managed['purchaseDialog']
    if {k:original[k] for k in keys}!={k:replay[k] for k in keys}:
        raise AssertionError('Native/managed purchase dialog differs')
    if original['text']!=public_prompt:raise AssertionError('Actual public purchase prompt differs')
    messages=native['messages']
    if public_prompt is None:return messages
    if messages[:1]!=[public_prompt]:raise AssertionError('Original purchase prompt is not the first dialog emission')
    return messages[1:]


def merchant_sale_after_context(context, state, entered_yes_tail):
    """Original0ed0 selection reducer, using this side's actual source count.

    A failed append still reaches the Yes tail; it must not be confused with
    successful sale/credit. Cancel and early refusal leave selections unchanged.
    Development limitation: this side's final count is used, while original1890
    captures it before191c scheduler callbacks. Strict comparison intentionally
    fails if a callback changes the relevant count/selection; never mask it.
    """
    if type(entered_yes_tail) is not bool:raise ValueError('Sale completion requires explicit entered-Yes-tail classification')
    before=context['before'];rows=bytearray(before[0x4b60]);index=context['sourceIndex']
    if entered_yes_tail:
        if context['sourceRow'] is not None:
            raw=bytes.fromhex(state['records'][str(context['sourceHandle'])]);count=struct.unpack_from('<H',raw,36)[0]
            selected=65535 if count==0 else index-1 if index>=count else index
            struct.pack_into('<H',rows,context['sourceRow']*17+13,selected)
        struct.pack_into('<H',rows,context['targetRow']*17+13,0)
    after={0x4b60:bytes(rows),0x4cbc:before[0x4cbc],0x4d88:before[0x4d88],0x4914:struct.pack('<H',context['targetRow'] if entered_yes_tail else (65535 if context['sourceRow'] is None else context['sourceRow'])),
           0x1c6:struct.pack('<H',65535),0x1c8:struct.pack('<H',index if entered_yes_tail and context['sourceRow'] is None else 65535)}
    return after


def item_drop_context(state, inputs):
    """Declare actual bag and ground HWND rows for whole original1020:0ed0."""
    data=bytes.fromhex(state['data']);records=state['records']
    def word(raw,offset):return struct.unpack_from('<H',raw,offset)[0]
    if word(data,0x5ae)!=0xffff:
        raise NotImplementedError('Original1088:0ab6 ->1020:0ed0 ground Drop caller envelope requires cleared05ae; retained merchant index with public dungeon phase is not a native whole-caller comparison')
    handle=inputs.get('handle');player=word(data,0x4dea)
    if type(handle) is not int or not 0<handle<=65535:raise ValueError('Drop requires an actual item handle')
    inventory=bytes.fromhex(records[str(player)]);bag=word(inventory,108)
    raw=bytes.fromhex(records[str(bag)])
    children=[word(raw,43+i*5) for i in range(word(raw,36))]
    if children.count(handle)!=1:raise ValueError('Drop requires unique direct bag ownership')
    selected=children.index(handle);floor=0
    index=data[0xce4+(data[0x4d1c]*64+data[0x4d1d])*3]
    if index:
        obj=bytes.fromhex(records[str(word(data,0x4960+index*2))])
        if word(obj,0):raise NotImplementedError('1020:0ed0 drop onto an occupied actor cell is not recovered')
        floor=word(obj,2)
    rows=bytearray(34)
    for i,owner in enumerate((bag,floor)):
        row=i*17;struct.pack_into('<H',rows,row,i+2);rows[row+10]=2;rows[row+11]=i
        struct.pack_into('<HH',rows,row+13,selected if i==0 else 65535,owner)
    before={0x4b60:bytes(rows),0x4cbc:struct.pack('<H',2),0x4d88:struct.pack('<H',1),
            0x4914:bytes(2),0x1c6:struct.pack('<H',selected),0x1c8:struct.pack('<H',selected),
            0x4d8c:struct.pack('<H',handle),0x4ebc:struct.pack('<H',1)}
    return dict(before=before,sourceIndex=selected,bagHandle=bag,floorHandle=floor,playerHandle=player,handle=handle)


def inventory_transfer_context(state, inputs):
    """Map semantic transfer input to original1020:0ed0 Win16 selection context.

    Resolve ownership ONCE from before-state. Row+15 handles retain their exact
    actual container meaning; this map never changes heap ownership or viewport.
    Row selections+13 and4914 are logical UI state, compared without exclusions.
    Their reducer consumes the actual pre-scheduler transfer outcome.
    """
    data=bytes.fromhex(state['data'])
    records=state['records']
    def word(raw,offset):return struct.unpack_from('<H',raw,offset)[0]
    def record(handle):
        if str(handle) not in records:raise ValueError('Transfer context requires a retained actual inventory')
        return bytes.fromhex(records[str(handle)])
    player=word(data,0x4dea);raw=record(player)
    bag=word(raw,43+13*5);belt=word(raw,0x3f);hand=word(raw,43+7*5)
    def contents(handle):
        if not handle:return []
        container=record(handle)
        if len(container)<40 or not container[9]&128:raise ValueError('Transfer context requires an actual container')
        return [word(container,43+index*5) for index in range(word(container,36))]
    if not bag:
        raise NotImplementedError('Unimplemented Win16 context mapping for1020:0ed0 without an actual bag window')
    actual_belt=belt if belt and record(belt)[0]==15 else 0
    handle=inputs.get('handle')
    if type(handle) is not int or not 0<handle<=0xffff:
        raise ValueError('Transfer context requires a uint16 item handle')
    owners=[]
    if handle==hand and hand:owners.append(('hand',7))
    owners.extend(('equipment',slot) for slot in range(13) if slot!=7 and word(raw,43+slot*5)==handle)
    for kind,parent in (('bag',bag),('belt',actual_belt)):
        owners.extend((kind,index) for index,item in enumerate(contents(parent)) if item==handle and item)
    opened_source=inputs.get('sourceContainer',0)
    if opened_source and opened_source not in (bag,actual_belt):
        owners.extend(('container',index) for index,item in enumerate(contents(opened_source)) if item==handle and item)
    if len(owners)!=1:raise ValueError('Transfer context requires unique direct bag, fixed inventory or actual belt ownership')
    source,index=owners[0];destination=inputs['destination']
    if destination not in ('hand','bag','belt','equipment','container'):raise ValueError('Unknown transfer destination')
    # The API chooses a real fixed slot; the native caller still enforces applicability.
    if destination=='equipment' and (type(inputs.get('slot')) is not int or not 0<=inputs['slot']<15):
        raise ValueError('Equipment driver context requires an original fixed slot')
    if destination=='bag' and not bag:raise ValueError('Transfer context requires an actual bag destination')
    use_belt=source=='belt' or destination=='belt'
    if use_belt and not actual_belt:raise ValueError('Transfer context requires an actual belt')
    if destination=='belt' and (type(inputs.get('slot')) is not int or not 0<=inputs['slot']<len(contents(actual_belt))):
        raise ValueError('Transfer context requires an actual belt destination slot')
    parents=[(bag,'bag')]+([(actual_belt,'belt')] if use_belt else [])
    if source=='container':parents.append((opened_source,'container'))
    if destination=='container':
        target=inputs.get('targetHandle')
        if type(target) is not int or not 0<target<=0xffff:raise ValueError('Opened target requires a container handle')
        target_items=contents(target)
        target_raw=record(target)
        if target_raw[9]&64 and (type(inputs.get('slot')) is not int or not 0<=inputs['slot']<len(target_items)):
            raise ValueError('Fixed opened target requires a valid slot')
        if target not in [parent for parent,_ in parents]:parents.append((target,'container'))
    else:target=actual_belt if destination=='belt' else 0
    target_row=next((i for i,(parent,_) in enumerate(parents) if parent==target),None) if target else None
    source_row=next((i for i,(_,kind) in enumerate(parents) if kind==source),None)
    rows=bytearray(17*len(parents))
    for row,(parent,kind) in enumerate(parents):
        window=row+2
        start=row*17
        struct.pack_into('<H',rows,start,window);rows[start+10]=2
        struct.pack_into('<HH',rows,start+13,index if row==source_row else 0xffff,parent)
    before={0x4b60:bytes(rows),0x4cbc:struct.pack('<H',len(parents)),
            0x4d88:struct.pack('<H',1),0x4914:struct.pack('<H',0xffff if source in ('hand','equipment') else source_row),
            0x4156:struct.pack('<H',index if source in ('hand','equipment') else 7 if destination=='hand' else inputs['slot'] if destination=='equipment' else 13),
            0x1c6:struct.pack('<H',index),0x1c8:struct.pack('<H',index),
            0x4d8c:struct.pack('<H',handle),0x4ebc:struct.pack('<H',1)}
    after={offset:before[offset] for offset in (0x4b60,0x4cbc,0x4d88,0x4914,0x4156)}
    # Original0ed0 clears drag state; source object-list cleanup also resets1c8.
    # 0098/4d8c/4ebc remain strict public/native outputs, never projected here.
    after.update({0x1c6:struct.pack('<H',0xffff),0x1c8:struct.pack('<H',index if source in ('hand','equipment') else 0xffff)})
    return dict(before=before,after=after,sourceKind=source,sourceIndex=index,
                bagHandle=bag,beltHandle=actual_belt,sourceContainer=opened_source,playerHandle=player,handle=handle,destination=destination,
                sourceRow=source_row,targetRow=target_row,targetWindow=target_row+2 if target_row is not None else 1,
                targetFixedSlot=inputs.get('slot') if destination=='equipment' else 7)


def inventory_transfer_after_context(context, outcome):
    """Original179f–18da selection, using immutable PRE-191c source count.

    No moved/success inference: failed insertion/restoration still reaches tail.
    This projection declares virtual Win16 input context; it never copies native
    output, and does not replace actual public heap/callback changes.
    """
    if not isinstance(outcome,dict):raise ValueError('Missing pre-scheduler inventory-transfer outcome')
    outcome={key[0].lower()+key[1:]:value for key,value in outcome.items()}
    if outcome.get('handle')!=context['handle'] or outcome.get('destination')!=context['destination']:
        raise ValueError('Inventory-transfer outcome does not belong to this request')
    source=context['sourceKind']
    owner=context['bagHandle'] if source=='bag' else context['beltHandle'] if source=='belt' else context['sourceContainer'] if source=='container' else context['playerHandle']
    if outcome.get('sourceOwner')!=owner or outcome.get('fromHand')!=(source in ('hand','equipment')):
        raise ValueError('Inventory-transfer outcome has the wrong actual source owner')
    if type(outcome.get('reachedUiTail')) is not bool or type(outcome.get('targetIsIcon')) is not bool or type(outcome.get('sourceCount')) is not int or not 0<=outcome['sourceCount']<=65535:
        raise ValueError('Invalid pre-scheduler inventory-transfer outcome')
    after=dict(context['after']);rows=bytearray(context['before'][0x4b60])
    tail=outcome['reachedUiTail'];source=context['sourceKind']
    if tail:
        if not outcome['targetIsIcon']:
            is_list=context['destination'] in ('belt','container')
            target_row=context['targetRow'] if is_list else None
            after[0x4914]=struct.pack('<H',target_row if is_list else 0xffff)
            if not is_list:after[0x4156]=struct.pack('<H',context['targetFixedSlot'])
            elif struct.unpack_from('<H',rows,target_row*17+13)[0]==0xffff:struct.pack_into('<H',rows,target_row*17+13,0)
        if source not in ('hand','equipment'):
            row=context['sourceRow']*17
            selected=struct.unpack_from('<h',rows,row+13)[0]
            owner=struct.unpack_from('<H',rows,row+15)[0];count=outcome['sourceCount']
            signed_count=count if count<32768 else count-65536
            value=0xffff if not owner or not count else (selected-1)&0xffff if selected>=signed_count else selected&0xffff
            struct.pack_into('<H',rows,row+13,value)
    after[0x4b60]=bytes(rows)
    after[0x1c8]=struct.pack('<H',context['sourceIndex'] if source in ('hand','equipment') and tail else 0xffff)
    return after


def apply_inventory_transfer_context(state,writes):
    data=bytearray.fromhex(state['data'])
    for offset,value in writes.items():data[offset:offset+len(value)]=value
    return dict(state,data=data.hex())


def town_return_connectors(save):
    table=struct.unpack_from('<I',save,28)[0]
    metadata=table+23*4+2*36+12
    return [(save[metadata+i*4+1],save[metadata+i*4]) for i in range(6)
            if save[metadata+i*4+2]==1]

def normalize_timed_queue_tail(native, managed):
    if len(native)<4 or len(managed)<4:return False
    count,capacity=struct.unpack_from('<HH',native)
    if struct.unpack_from('<HH',managed)!=(count,capacity) or count>capacity or \
            len(native)!=len(managed) or len(native)!=4+capacity*10:
        return False
    live_end=4+count*10
    if native[:live_end]!=managed[:live_end]:return False
    native[live_end:]=managed[live_end:]
    return True

def is_synchronous_healing_item(raw):
    healing={(1,2):(20,8),(1,10):(40,16),(1,16):(60,24),(1,27):(100,32),(2,5):(20,8),(2,31):(40,16)}
    percentage,minimum=healing.get((raw[0],raw[1]),(0,0)) if len(raw)>=2 else (0,0)
    return len(raw)==22 and percentage!=0 and raw[10]==0x11 and raw[8]&0x14==0x14 and raw[8]&0xc0==0x40 and \
        raw[13]==0x10 and struct.unpack_from('<H',raw,12)[0]&0x3ff==100 and \
        struct.unpack_from('<HH',raw,16)==(percentage,minimum) and struct.unpack_from('<H',raw,14)[0]==0 and \
        struct.unpack_from('<H',raw,20)[0]==0


def is_mana_restoration_item(raw):
    if len(raw)!=22 or raw[0]!=1 or (raw[8]!=0x54 or raw[9]&~1!=2 or raw[10:12]!=bytes.fromhex('1100')) or \
            struct.unpack_from('<HH',raw,12)!=(0x1072,0) or struct.unpack_from('<H',raw,20)[0]!=0:
        return False
    percentage,minimum={12:(30,12),17:(60,25),28:(100,40)}.get(raw[1],(0,0))
    return percentage!=0 and struct.unpack_from('<HH',raw,16)==(percentage,minimum)


def is_cure_poison_item(raw):
    for expected in (bytes.fromhex('010bdc05000000005402110078100000010000000000'),
                     bytes.fromhex('020fdc05000000005402110078100000000000000000')):
        if len(raw)==len(expected) and ((raw[9]^expected[9])&~3)==0 and all(
                index==9 or raw[index]==expected[index] for index in range(len(raw))):return True
    return False


def native_comparison_clock_matches(host, expected_utc):
    actual=datetime.fromisoformat(host['utcNow'].replace('Z','+00:00')).astimezone(timezone.utc)
    expected=datetime.fromisoformat(expected_utc.replace('Z','+00:00')).astimezone(timezone.utc)
    return actual==expected and host['offsetSeconds']==28800 and host['hasDaylight']


def normalize_actor_refresh_latch(native_data, managed_data, refresh_calls):
    if refresh_calls and native_data[0x4142] == 1 and managed_data[0x4142] == 0:
        native_data[0x4142] = 0
        return True
    return False


def normalize_native_bitmap_handles(native_data, managed_data):
    # 10a0:20f2/212a own only LOADBITMAP handles here; either side can retain
    # imported shim1234 after the other has freed it. All other values stay strict.
    changed = False
    for offset in range(0x4dee, 0x4e1e, 2):
        native_value = native_data[offset:offset + 2]
        managed_value = managed_data[offset:offset + 2]
        if native_value != managed_value and native_value in (b'\x34\x12', b'\0\0') and managed_value in (b'\x34\x12', b'\0\0'):
            native_data[offset:offset + 2] = managed_data[offset:offset + 2] = b'\0\0'
            changed = True
        elif native_value != managed_value:
            return False
    return changed


def normalize_native_key_bindings(native_data, managed_data):
    # 10a0:212a writes Win32 key bindings; HTTP actions already name gameplay commands.
    native_data[0x409e:0x40ae] = managed_data[0x409e:0x40ae]


def is_container_record(record):
    if len(record) < 45 or not record[9] & 0x80:
        return False
    count = int.from_bytes(record[36:38], 'little')
    capacity = int.from_bytes(record[38:40], 'little')
    if count > capacity:
        return False
    for index in range(count):
        offset = 43 + index * 5
        if offset + 2 > len(record) or int.from_bytes(record[offset:offset + 2], 'little') % 2:
            return False
    return True


def floor_items(scene, data, records):
    for obj in scene['objects']:
        index = obj['index']
        map_handle = int.from_bytes(data[0x4960 + index * 2:0x4962 + index * 2], 'little')
        if not map_handle or map_handle not in records:
            continue
        map_record = records[map_handle]
        if len(map_record) != 8 or int.from_bytes(map_record[:2], 'little') != 0 or map_record[4:8] != b'\0' * 4:
            continue
        container_handle = int.from_bytes(map_record[2:4], 'little')
        if not container_handle:
            continue
        container = records[container_handle]
        if not is_container_record(container):
            continue
        count = int.from_bytes(container[36:38], 'little')
        for slot in range(count):
            item_handle = int.from_bytes(container[43 + slot * 5:45 + slot * 5], 'little')
            yield (obj['position']['x'], obj['position']['y']), records[item_handle]


def floor_item_tiles(scene, data, records, kind, subtype):
    return list(dict.fromkeys(point for point,item in floor_items(scene,data,records)
                              if item[:2]==bytes((kind,subtype))))


def secret_door_search_positions(door, width, height):
    x, y = door
    return [(x + dx, y + dy) for dx, dy in ((0, -1), (1, 0), (0, 1), (-1, 0))
            if 0 <= x + dx < width and 0 <= y + dy < height]


def choose_secret_route(candidates):
    return min(candidates, key=lambda candidate: candidate[:2]) if candidates else None

def campaign_phase_door_position_is_new(position, attempted):
    position=tuple(position)
    if position in attempted:return False
    attempted.add(position)
    return True


def safer_target_order(targets, player, actors):
    distance = lambda first, second: max(abs(first[0] - second[0]), abs(first[1] - second[1]))
    return sorted(targets, key=lambda target: (-min((distance(target, actor) for actor in actors), default=64),
                                                 distance(target, player), target[1], target[0]))


def nearest_target_order(routes):
    return sorted(routes, key=lambda target: (routes[target] is None,
                                              len(routes[target]) if routes[target] is not None else 0,
                                              target[1], target[0]))

def nearest_campaign_target_order(targets, player, priority=()):
    return sorted(targets, key=lambda target: (target not in priority,
                                               max(abs(target[0] - player[0]), abs(target[1] - player[1])),
                                               target[1], target[0]))


def actor_safe(point, actors, radius):
    return all(max(abs(point[0] - actor[0]), abs(point[1] - actor[1])) > radius for actor in actors)


def choose_retreat_action(candidates):
    return min(candidates, key=lambda candidate: (-candidate[0], candidate[1], candidate[2])) if candidates else None


def should_checkpoint_floor(rank, deepest_rank):
    return rank > deepest_rank

def is_recovery_town(area):
    return area in (1, 7)


def town_service_events(scene, graphics):
    """Original1088:0b70 event dispatch, using current native object records."""
    result={'church':[], 'bank':[], 'merchants':[]}
    shops={3:0,4:1,6:3,15:4,16:5,17:6,18:7}
    for obj in scene['objects']:
        raw=obj['state']
        if len(raw)!=8:raise ValueError('Expected an eight-byte native map-object record.')
        point=(obj['position']['x'],obj['position']['y'])
        cell=scene['cells'][point[1]*scene['width']+point[0]]
        if cell['objectIndex']!=obj['index'] or not cell['flags']&1 or raw[0] or raw[1]:continue
        # MoveCore sends category11 to TriggerTrap, including typed12, not church/retail.
        if graphics[0x10f+cell['terrain']*4]==11:continue
        event=raw[5]>>2
        if event==5:result['church'].append(point)
        elif event==2:result['bank'].append(point)
        elif event in shops:result['merchants'].append((shops[event],point))
    return {kind:sorted(set(values)) for kind,values in result.items()}


def campaign_recovery_sale_candidate(raw):
    # Conservative controller policy, not native sale admission. Retain consumables,
    # unknown/named/usable gear and unclassified effect families instead of selling them.
    if len(raw)<22 or raw[0] not in (6,7) or not raw[9]&1 or raw[8]&4 or raw[6:8]!=b'\0\0':return False
    count,capacity=raw[10]&15,raw[10]>>4
    if count!=1 or capacity<count or len(raw)!=max(22,12+10*capacity):return False
    word=struct.unpack_from('<H',raw,12)[0]
    return word&0x3ff==({6:13,7:3}[raw[0]]) and word&0x5000==0


def native_depth(data, area):
    """Episode I metadata depth, distinct from its overland/map area identifier."""
    if len(data) != 65536 or type(area) is not int or not 0 <= area <= 21:
        raise ValueError('Native depth requires a complete Episode I data segment and area0..21')
    return struct.unpack_from('<H', data, 0x3d88 + area * 36)[0]


def early_melee_training(player):
    return (3<=player['area']<=5 and player['level']==2 and not any(
        spell['index'] in (3,7) and spell['canCast'] for spell in player['spells']))


def campaign_training_profiles(player, profiles):
    if early_melee_training(player):
        return [actor for actor in profiles if actor[2]*2<=player['maximumHealth']]
    return profiles


def campaign_training_target(depth, minimum_level, current_level, depth_scaled=False):
    # Acceptance-controller scheduling heuristic, never a native descent requirement.
    return max(minimum_level, 3 if depth>=4 else 2, (depth + 2) // 3) if depth_scaled else max(minimum_level, min(depth, current_level + 1))

def campaign_training_complete(current_level, target_level, eligible_targets):
    """Current safe targets may be exhausted before the heuristic XP target is reached."""
    return current_level >= target_level or (eligible_targets is not None and not eligible_targets)


def campaign_descent_ready(area, terrain, current_level, minimum_level, depth, eligible_targets):
    """Acceptance readiness only; ordinary road movement is not a dungeon down stair."""
    return area < 3 or terrain != 19 or campaign_training_complete(current_level,
        campaign_training_target(depth, minimum_level, current_level, depth_scaled=True), eligible_targets)


class CampaignTrainingProgress:
    """Stop re-engaging an observed actor after all damage was lost without XP."""
    def __init__(self):
        self.experience = None
        self.actors = {}

    def select(self, identity, health, experience):
        if experience != self.experience:
            self.actors.clear()
            self.experience = experience
        self.actors.setdefault(identity, [health, health])

    def observe(self, experience, health_by_identity):
        if experience != self.experience:
            self.actors.clear()
            self.experience = experience
            return None
        for identity in list(self.actors):
            if identity not in health_by_identity:
                del self.actors[identity]
                continue
            baseline, minimum = self.actors[identity]
            health = health_by_identity[identity]
            if minimum < baseline and health >= baseline:
                return identity
            self.actors[identity][1] = min(minimum, health)
        return None


def retain_campaign_target(current, candidates):
    return current if current in candidates else candidates[0] if candidates else None

def campaign_depth_target_reached(depth, minimum_level, current_level):
    return current_level >= campaign_training_target(depth, minimum_level, current_level, depth_scaled=True)

def has_poison_attack_descriptor(entity):
    if len(entity) < 34 or len(entity) < 34 + entity[18] * 4:
        raise ValueError('Expected a complete creature record.')
    return any(5 <= entity[35 + index * 4] >> 1 <= 7 for index in range(entity[18]))

def melee_immune_target(player, scene, state, creature_definitions, action):
    dx,dy=DIRECTIONS[action-1]
    target=(player['x']+dx,player['y']+dy)
    for actor in scene['objects']:
        if any(actor['state'][:2]) and (actor['position']['x'],actor['position']['y'])==target:
            species=bytes.fromhex(state['records'][str(actor['state'][0]|actor['state'][1]<<8)])[1]
            return bool(struct.unpack_from('<H',creature_definitions,0xc7+species*18)[0]&0x10)
    return False


def uncured_adjacent_poisoner(player, scene, state):
    records=state['records']
    if any(is_cure_poison_item(bytes.fromhex(records.get(str(item['handle']),'')))
           for item in player.get('bag',[])) or any(
            spell['index']==12 and spell['canCast'] and spell['manaCost']<=player['mana']
            for spell in player['spells']):return False
    return any(any(actor['state'][:2]) and
               max(abs(actor['position']['x']-player['x']),abs(actor['position']['y']-player['y']))<=1 and
               has_poison_attack_descriptor(bytes.fromhex(records[str(actor['state'][0]|actor['state'][1]<<8)]))
               for actor in scene['objects'])


def training_actor_profiles(data, records, has_cure):
    registry_handle=struct.unpack_from('<H',data,0x4eba)[0]
    if registry_handle==0:return []
    registry=records.get(registry_handle)
    if registry is None or len(registry)<4:raise ValueError('Missing or truncated creature registry.')
    count=struct.unpack_from('<H',registry)[0]
    if len(registry)<4+count*2:raise ValueError('Truncated creature registry.')
    actors=[]
    for index in range(count):
        handle=struct.unpack_from('<H',registry,4+index*2)[0]
        actor=records.get(handle)
        if actor is None:raise ValueError('Creature registry references a missing actor.')
        if len(actor)<34 or struct.unpack_from('<H',actor,28)[0]!=handle:
            raise ValueError('Creature registry references an invalid actor record.')
        if has_cure or not has_poison_attack_descriptor(actor):
            attacks=tuple(actor[35+index*4]>>1 for index in range(actor[18]))
            actors.append(((actor[23],actor[22]),struct.unpack_from('<H',actor,2)[0],
                           struct.unpack_from('<H',actor,4)[0],actor[1],34 in attacks))
    return actors

def training_actor_positions(data, records, has_cure):
    actors=training_actor_profiles(data,records,has_cure)
    return [actor[0] for actor in sorted(actors,key=lambda actor:(actor[4],actor[3],actor[0]))]

def safer_training_target_order(actors, player, excluded_actors):
    distance=lambda first,second:max(abs(first[0]-second[0]),abs(first[1]-second[1]))
    occupied = {actor[0] for actor in actors} | set(excluded_actors)
    return [actor[0] for actor in sorted(actors,key=lambda actor:(actor[4],actor[2],actor[1],
        any(other != actor[0] and distance(actor[0],other) <= 4 for other in occupied),
        -min((distance(actor[0],other) for other in excluded_actors),default=64),
        distance(actor[0],player),actor[0][1],actor[0][0]))]

def campaign_recovery_item_types(poisoned, need_mana):
    poison_cures = ((1, 11), (2, 15))
    if poisoned:
        return poison_cures
    items = ((1, 2), (1, 10), (1, 16), (1, 27), (2, 5), (2, 31))
    return poison_cures + items + (((1, 12), (1, 17), (1, 28)) if need_mana else ())

def armor_protection_bonus(record):
    return equipment_protection_bonus(record) if record and record[0]==7 else 0


def equipment_protection_bonus(record):
    if len(record)<12 or len(record)<12+(record[10]&15)*10:
        return 0
    return sum(struct.unpack_from('<H',record,16+index*10)[0]
               for index in range(record[10]&15)
               if struct.unpack_from('<H',record,12+index*10)[0]&0x400 and
               struct.unpack_from('<H',record,12+index*10)[0]&0x3ff==56)

def preferred_equipment_slots(kind):
    return {5:(10,),6:(2,),7:(0,),8:(5,),9:(12,),10:(1,),11:(6,),
               12:(11,),13:(3,8),14:(9,),15:(4,)}.get(kind,())


def pickup_equipment_slot(item, record, equipment):
    preferred=preferred_equipment_slots(record[0])
    occupied={entry['slot'] for entry in equipment if entry['handle']}
    return next((slot for slot in preferred if slot in item['equipmentSlots'] and slot not in occupied),None)

def normal_weapon_damage_score(raw):
    # Twice expected damage; only identified normal weapons with one native damage effect.
    if (len(raw)<22 or raw[0]!=6 or not raw[9]&1 or raw[9]&6 or raw[10]&15!=1 or
            struct.unpack_from('<H',raw,12)[0]!=0x0c0d):return None
    bonus,dice,sides=struct.unpack_from('<hHH',raw,16)
    if bonus<0 or not dice or not sides:return None
    return dice*(sides+1)+2*bonus


def choose_weapon_upgrade(stock, records, equipment, funds):
    current=next((item for item in equipment if item['slot']==2 and item['handle']),None)
    if current is not None and not current.get('canRemove'):return None
    current_damage=normal_weapon_damage_score(bytes.fromhex(records.get(str(current['handle']),''))) if current is not None else 0
    if current_damage is None:return None
    candidates=[]
    for item in stock:
        if item['price']>funds:continue
        score=normal_weapon_damage_score(bytes.fromhex(records.get(str(item['handle']),'')))
        if score is not None and score>current_damage:
            candidates.append((score,-item['price'],-item['handle'],item))
    return max(candidates)[-1] if candidates else None


def choose_armor_upgrade(stock, records, current_bonus, funds):
    candidates=[]
    for item in stock:
        raw=records.get(str(item['handle']))
        if item['price']<=funds and raw is not None:
            bonus=armor_protection_bonus(bytes.fromhex(raw))
            if bonus>current_bonus:candidates.append((bonus,-item['price'],item['handle'],item))
    return max(candidates)[-1] if candidates else None

def choose_empty_protection_upgrade(stock, records, equipment, funds):
    occupied=set()
    for item in equipment:
        if not item['handle']:continue
        raw=bytes.fromhex(records.get(str(item['handle']),''))
        # Identified, removable effect-free gear provides no protection or utility to retain.
        if not (len(raw)>=12 and raw[0]!=6 and raw[9]&1 and not raw[10]&15 and item.get('canRemove')):
            occupied.add(item['slot'])
    candidates=[]
    for item in stock:
        raw=bytes.fromhex(records.get(str(item['handle']),''))
        if len(raw)<12 or item['price']>funds or not raw[9]&1 or raw[9]&6==4:continue
        slot=next((slot for slot in preferred_equipment_slots(raw[0]) if slot not in occupied),None)
        if slot is None or raw[0]==6:continue
        # Evaluate the same native protection records as body armor, without replacing occupied slots.
        bonus=equipment_protection_bonus(raw)
        if 0<bonus<0x8000:candidates.append((bonus,-item['price'],item['handle'],slot,item))
    if not candidates:return None
    _,_,_,slot,item=max(candidates)
    return item,slot


def campaign_recovery_funding_target(stock, records, poisoned, injured):
    predicates = (is_cure_poison_item,) if poisoned else (is_synchronous_healing_item,) if injured else ()
    prices = [item['price'] for item in stock if str(item['handle']) in records and
              any(predicate(bytes.fromhex(records[str(item['handle'])])) for predicate in predicates)]
    return min(prices) if prices else None

def cached_town_route_lengths(state, graphics):
    """Known cached terrain routes; secrets and unsupported events remain unproven."""
    data=bytes.fromhex(state['data']);caches=state.get('levelCaches',{});result={}
    if len(data)!=65536:raise ValueError('Expected the original data segment for cached routing.')
    level=struct.unpack_from('<H',data,0x96)[0]
    if level>21:raise ValueError('Invalid Episode I floor for cached routing.')
    for floor in range(3,level):
        if is_recovery_town(floor):continue
        base=0x3d86+floor*36
        token=struct.unpack_from('<H',data,base+8)[0]
        raw=caches.get('memory',{}).get(str(floor))
        if raw is None:raw=caches.get('disk',{}).get(str(token))
        if raw is None:continue
        payload=bytes.fromhex(raw);height,width=data[base+10:base+12]
        if len(payload)<16 or not(0<width<=64 and 0<height<=64):
            raise ValueError('Invalid cached floor header or dimensions.')
        offset=16
        if struct.unpack_from('<H',payload,14)[0]:
            if len(payload)<offset+4:raise ValueError('Truncated cached effect queue.')
            count,capacity=struct.unpack_from('<HH',payload,offset)
            if count>capacity:raise ValueError('Invalid cached effect queue count.')
            offset+=max(14,4+count*10)
        terrain=[]
        while len(terrain)<4096:
            if offset+2>len(payload):raise ValueError('Truncated cached terrain plane.')
            count,value=payload[offset:offset+2];offset+=2
            if not count or len(terrain)+count>4096:raise ValueError('Invalid cached terrain run.')
            terrain.extend([value]*count)
        connections=[tuple(data[base+12+i*4:base+16+i*4]) for i in range(6)]
        for ey,ex,destination,_ in connections:
            if not 0<destination<floor:continue
            target=(ex,ey);distances={target:0};pending=deque([target])
            while pending:
                x,y=pending.popleft()
                for dx,dy in DIRECTIONS:
                    point=(x+dx,y+dy)
                    if point in distances or not(0<=point[0]<width and 0<=point[1]<height):continue
                    tile=terrain[point[1]*64+point[0]]
                    if graphics[0x10f+tile*4]==11 and tile not in (0x22,0x3d,0xa1):continue
                    if tile!=16 and not graphics[0x10e+tile*4]&128:continue
                    distances[point]=distances[(x,y)]+1;pending.append(point)
            for y,x,destination,_ in connections:
                if destination:result[(floor,(x,y),target)]=distances.get((x,y))
    return result


def campaign_town_stair_order(data, level, route_lengths, cached_routes=None):
    def connections(floor):
        base=0x3d86+floor*36+12
        return [(data[base+i*4+1],data[base+i*4],data[base+i*4+2],data[base+i*4+3])
                for i in range(6)]
    tables={floor:connections(floor) for floor in range(2,level+1)}
    def leg_distance(floor,origin,target):
        key=(floor,origin,target)
        if cached_routes is not None and key in cached_routes:
            distance=cached_routes[key]
            return float('inf') if distance is None else distance
        return abs(origin[0]-target[0])+abs(origin[1]-target[1])
    def town_distance(floor, entry, seen=frozenset()):
        if floor<=2 or is_recovery_town(floor):return 0
        key=(floor,entry)
        if entry>=6 or key in seen:return float('inf')
        x,y,_,_=tables[floor][entry];seen=seen|{key}
        exits=[(ex,ey,destination,next_entry) for ex,ey,destination,next_entry in tables[floor]
               if 0<destination<floor]
        return min((leg_distance(floor,(x,y),(ex,ey))+town_distance(destination,next_entry,seen)
                    for ex,ey,destination,next_entry in exits),default=float('inf'))
    candidates=[]
    for x,y,destination,entry in tables[level]:
        distance=route_lengths.get((x,y))
        if not 0<destination<level:continue
        candidates.append((town_distance(destination,entry),distance if distance is not None else float('inf'),y,x))
    if level>7:
        reachable=sorted(row for row in candidates if all(cost<float('inf') for cost in row[:2]))
        if reachable:return [(x,y) for _,_,y,x in reachable]
    best=min((town_cost for town_cost,_,_,_ in candidates),default=float('inf'))
    if best == float('inf'):
        return campaign_town_stair_order(data,level,route_lengths) if cached_routes else []
    return [(x,y) for town_cost,_,y,x in sorted(candidates)
            if town_cost == best or level>7 and town_cost<float('inf')]


def should_checkpoint_progress(state, previous):
    if previous is None:
        return True
    if any(key not in previous for key in ('level', 'maximumHealth', 'health', 'mana', 'wallet', 'experience')):
        return True
    if state['health'] < previous['health'] or state['mana'] < previous['mana']:
        return False
    bag = sorted([[item['name'], item['price']] for item in state.get('bag', [])])
    equipment = sorted([[item['name'], item['slot']] for item in state.get('equipment', [])
                        if item.get('name') != 'Empty'])
    return (state['level'] > previous['level'] or state.get('experience', 0) > previous['experience'] or
            state['maximumHealth'] > previous['maximumHealth'] or
            state.get('maximumMana', 0) > previous.get('maximumMana', 0) or
            state['health'] > previous['health'] or state['mana'] > previous['mana'] or
            state['wallet'] > previous['wallet'] or bag != previous.get('bag', []) or
            equipment != previous.get('equipment', []))


def should_replace_campaign_checkpoint(rank, deepest_rank, state, previous):
    return rank > deepest_rank or (rank == deepest_rank and should_checkpoint_progress(state, previous))


def can_rest_for_health(player, actors):
    return player['health'] < player['maximumHealth'] and not any(
        (actor['state'][0] or actor['state'][1]) and
        max(abs(actor['position']['x'] - player['x']), abs(actor['position']['y'] - player['y'])) <= 4
        for actor in actors)


def timed_effect_entries(state):
    data = bytes.fromhex(state['data'])
    records = state['records']
    for pointer in (0x504, 0x506):
        handle = int.from_bytes(data[pointer:pointer + 2], 'little')
        if not handle:
            continue
        record = bytes.fromhex(records[str(handle)])
        count = int.from_bytes(record[0:2], 'little')
        capacity = int.from_bytes(record[2:4], 'little')
        if count > capacity or len(record) < 4 + capacity * 10:
            raise ValueError('Invalid timed-effect record in campaign state')
        for index in range(count):yield struct.unpack_from('<5H',record,4+index*10)


def has_timed_effect(state, effect_type):
    return any(entry[1]==effect_type for entry in timed_effect_entries(state))


def can_outlast_poison(state,health):
    # Bound all remaining poison damage without relying on regeneration or resistance.
    damage=sum((remaining or 65536)*parameter
               for remaining,kind,parameter,_,_ in timed_effect_entries(state) if kind==32)
    return health>damage


def has_player_shield(state):
    data = bytes.fromhex(state['data'])
    records = state['records']
    def is_shield(raw, offset):
        remaining, effect_type, parameter, arg0, arg1 = struct.unpack_from('<5H', raw, offset)
        return remaining != 0 and (effect_type, parameter, arg0, arg1) == (3, 0xfffa, 0, 0)
    if is_shield(data, 0x4e1e):
        return True
    handle = struct.unpack_from('<H', data, 0x4ce6)[0]
    if not handle:
        return False
    record = bytes.fromhex(records[str(handle)])
    count, capacity = struct.unpack_from('<HH', record)
    if count > capacity or len(record) != 4 + capacity * 10:
        raise ValueError('Invalid player-expiry record in campaign state')
    return any(is_shield(record, 4 + index * 10) for index in range(count))


def should_cast_campaign_shield(available, active, threatened=True):
    return available and not active and threatened


def should_rest_for_mana(mana, maximum_mana, threatened, shield_active, spells=()):
    # During a hunt, two escapes suffice when Phase Door is the only spell.
    target = maximum_mana
    if len(spells) == 1 and spells[0]['index'] == 4:
        target = min(target, 2 * spells[0]['manaCost'])
    return mana < target and not threatened and not shield_active


def should_cast_campaign_heal(health, maximum_health, spells, mana):
    return health * 2 <= maximum_health and any(
        spell['index'] == 0 and spell['canCast'] and spell['manaCost'] <= mana for spell in spells)


def should_cast_campaign_phase_door(health, maximum_health, spells, mana, threatened=False,
                                   health_limit=(1, 2)):
    return (threatened or not should_cast_campaign_heal(health, maximum_health, spells, mana)) and \
        health * health_limit[1] <= maximum_health * health_limit[0] and any(
        spell['index'] == 4 and spell['canCast'] and
        spell['manaCost'] <= mana
        for spell in spells)

def should_retreat_for_poison(poisoned, has_cure, enabled):
    return enabled and poisoned and not has_cure

def campaign_church_service(services, poisoned, funds):
    eligible={0xd1} if poisoned else range(0xcc,0xd0)
    return next((service for service in sorted(services,key=lambda service:service['price'],reverse=True)
                 if service['id'] in eligible and service['enabled'] and service['price']<=funds),None)

def should_refresh_final_floor(mana, health, maximum_health, actor_near, attempted):
    return not attempted and (mana <= 0 or actor_near and health < maximum_health)

def final_floor_resources_ready(state):
    reserve=sum(spell['manaCost'] for spell in state.get('spells',[]) if spell['index'] in (4,5) and spell['canCast'])
    return (state['health']*4>=state['maximumHealth']*3 and state['mana']*2>=state['maximumMana'] and
            state['mana']>=reserve)


def transition_handle_maps(initial, native_data, managed_data, native_records, managed_records):
    """Match retained records and rooted references without assuming heap address order."""
    records=(native_records,managed_records)
    matched={};reverse={};pending=[]
    def bind(native,managed):
        if native not in native_records or managed not in managed_records:
            if native!=managed:raise ValueError('Unmatched transition handle')
            return
        if ((native in matched and matched[native]!=managed) or
                (managed in reverse and reverse[managed]!=native)):
            raise ValueError('Ambiguous transition handle')
        if native not in matched:
            matched[native]=managed;reverse[managed]=native;pending.append((native,managed))
    for handle in initial & native_records.keys() & managed_records.keys():bind(handle,handle)
    for offset in (*range(0x4960,0x4b60,2),0x4154,0x4de0,0x4dea,0x4eba):
        native=int.from_bytes(native_data[offset:offset+2],'little')
        managed=int.from_bytes(managed_data[offset:offset+2],'little')
        if native in native_records or managed in managed_records:bind(native,managed)
    def references(handle,record,handles):
        if record.endswith(b'\0') and all(32<=value<127 for value in record[:-1]):return set()
        if (len(record)>=34 and len(record)==34+record[18]*4 and
                int.from_bytes(record[28:30],'little')==handle):
            candidates={8,28}
        elif is_container_record(record):
            children={43+index*5 for index in range(int.from_bytes(record[36:38],'little'))}
            definitions=set(range(12,36,2)) if record[0]==16 else {2,4,*range(12,28,2)}
            overlap={word for child in children for word in (child-1,child)}
            live_end=42+int.from_bytes(record[36:38],'little')*5
            candidates=(set(range(0,min(len(record)-1,live_end),2))-definitions-overlap)|children
        else:candidates=set(range(0,len(record)-1,2))
        return {offset for offset in candidates if int.from_bytes(record[offset:offset+2],'little') in handles}
    while pending:
        native,managed=pending.pop();left=native_records[native];right=managed_records[managed]
        if len(left)!=len(right):raise ValueError('Transition record lengths differ')
        offsets=references(native,left,native_records)
        if offsets!=references(managed,right,managed_records):raise ValueError('Transition references differ')
        for offset in offsets:bind(int.from_bytes(left[offset:offset+2],'little'),
                                   int.from_bytes(right[offset:offset+2],'little'))
    if len(matched)!=len(native_records) or len(reverse)!=len(managed_records):
        raise ValueError('Transition contains unrooted records')
    return matched,{handle:handle for handle in managed_records}


def canonicalize_record_handles(handle, record, handles):
    if record.endswith(b'\0') and all(32 <= value < 127 for value in record[:-1]):
        return
    entity = (len(record) >= 34 and len(record) == 34 + record[18] * 4 and
              int.from_bytes(record[28:30], 'little') == handle)
    if entity:
        for offset in (8, 28):
            value = int.from_bytes(record[offset:offset + 2], 'little')
            if value in handles:
                record[offset:offset + 2] = handles[value].to_bytes(2, 'little')
        return
    if is_container_record(record):
        count = int.from_bytes(record[36:38], 'little')
        # Factory fields copied from the definitions table are values, even when they equal live handles.
        definition_words = (set(range(12, 36, 2)) if record[0] == 16 else
                            {2, 4, *range(12, 28, 2)})
        child_words = set()
        for index in range(count):
            offset = 43 + index * 5
            child_words.update((offset - 1, offset))
            value = int.from_bytes(record[offset:offset + 2], 'little')
            if value == 0:
                continue
            if value not in handles:
                raise AssertionError(('Unresolved container child handle', value))
            record[offset:offset + 2] = handles[value].to_bytes(2, 'little')
        for offset in range(0, len(record) - 1, 2):
            if offset in definition_words or offset in child_words:
                continue
            value = int.from_bytes(record[offset:offset + 2], 'little')
            if value in handles:
                record[offset:offset + 2] = handles[value].to_bytes(2, 'little')
        return
    # Container child handles start at odd byte 43 and overlap the aligned word at 42.
    for offset in range(0, len(record) - 1, 2):
        value = int.from_bytes(record[offset:offset + 2], 'little')
        if value in handles:
            record[offset:offset + 2] = handles[value].to_bytes(2, 'little')


def training_bolt_index(spells, mana):
    reserve=min((spell['manaCost'] for spell in spells if spell['canCast'] and spell['index'] in (0,4)),default=0)
    return next((index for index in (7,3) if any(spell['index']==index and spell['canCast'] and
                spell['manaCost']+reserve<=mana for spell in spells)),None)

def can_cast_training_bolt(spells, mana):
    return training_bolt_index(spells,mana) is not None


def find_hrungnir(scene,records):
    targets={}
    for obj in scene['objects']:
        handle=obj['state'][0]|(obj['state'][1]<<8)
        record=bytes.fromhex(records.get(str(handle)) or '')
        if len(record)>1 and record[1]==74:
            targets[(obj['position']['x'],obj['position']['y'])]=handle
    return targets


def east_guard_corridor(scene,origin,boss):
    x,y=origin
    bx,by=boss
    if not scene.get('cells') or x-bx<=10 or not 5<=by-y<=9:return None
    def floor(u,v):
        return (0<=u<scene['width'] and 0<=v<scene['height'] and
                scene['cells'][v*scene['width']+u]['terrain']==1)
    if not floor(x+1,y) or not floor(x+2,y) or floor(x,y+1):return None
    for row in range(by-2,by+4):
        if not floor(x-1,row) or floor(x,row-1) or floor(x,row+1):continue
        end=x
        while floor(end,row):end+=1
        if 9<=end-x<=12:return x-1,row,end-1
    return None


def north_passage_steps(scene,origin,boss,*,reentry=False):
    # Stage across the wall only when a clear north passage leads above the boss.
    x,y=origin
    bx,by=boss
    if not 6<=by-y<=9 or not scene.get('cells'):return None
    def floor(u,v):
        return (0<=u<scene['width'] and 0<=v<scene['height'] and
                scene['cells'][v*scene['width']+u]['terrain']==1)
    if not floor(x,y) or not floor(bx,by) or not any(not floor(bx,v) for v in range(y+1,by)):return None
    if reentry and abs(x-bx)<=2:return []
    if reentry and x<bx:
        end=x
        while end-x<10 and floor(end+1,y):end+=1
        if abs(end-1-bx)>1 or floor(end+1,y):return None
        return [3]*(end-1-x)
    if not 12<=x-bx<=22:return None
    # Cross the narrow bridge, then turn south into the first open room.
    if not any(floor(u,y-2) and not floor(u,y-1) and not floor(u,y) for u in range(bx,x)):return None
    for end in range(bx+2,bx+7):
        if not all(floor(end,v) for v in (y-1,y,y+1)):continue
        if floor(end+1,y-1) and all(floor(u,y-2) for u in range(end+2,x-1)) and floor(x-1,y-1):
            return [8,8]+[7]*(x-end-4)+[6,6]
    return None


def amulet_detour(origin,drop,guards):
    # Only sidestep a lone adjacent pursuer crossing a short, straight approach.
    x,y=origin
    dx,dy=drop[0]-x,drop[1]-y
    distance=max(abs(dx),abs(dy))
    if dx*dy or not 2<=distance<=4:return []
    adjacent=[(x-gx,y-gy) for gx,gy in guards if max(abs(x-gx),abs(y-gy))==1]
    if len(adjacent)!=1:return []
    sx,sy=adjacent[0]
    if sx*dx+sy*dy:return []
    dx,dy=dx//distance,dy//distance
    # Move two tiles sideways and pass the drop by three before turning back.
    return [(dx+sx,dy+sy)]*2+[(dx,dy)]*(distance+1)+[(-sx,-sy)]*2


def volley_retreat_step(origin,boss,guards,scene,graphics):
    if not guards:return None
    def distance(a,b):
        return max(abs(a[0]-b[0]),abs(a[1]-b[1]))
    candidates=[]
    for action,(dx,dy) in enumerate(DIRECTIONS,1):
        point=(origin[0]+dx,origin[1]+dy)
        if not (0<=point[0]<scene['width'] and 0<=point[1]<scene['height']):continue
        if point in guards or distance(point,boss)<=distance(origin,boss):continue
        terrain=scene['cells'][point[1]*scene['width']+point[0]]['terrain']
        if not graphics[0x10e+4*terrain]&128 or graphics[0x10f+4*terrain]==11:continue
        if not bolt_path_clear(point,boss,scene,graphics,guards):continue
        clearance=min(distance(point,guard) for guard in guards)
        if clearance>=min(distance(origin,guard) for guard in guards):
            candidates.append((-clearance,action))
    return min(candidates)[1] if candidates else None


def boss_withdrawal_step(player,boss,scene,graphics):
    origin=(player['x'],player['y'])
    def distance(a,b):return max(abs(a[0]-b[0]),abs(a[1]-b[1]))
    separation=distance(origin,boss)
    if separation>3:return None
    enemies={(o['position']['x'],o['position']['y']) for o in scene['objects'] if any(o['state'][:2])}
    stairs=[(i%scene['width'],i//scene['width']) for i,cell in enumerate(scene['cells']) if cell['terrain']==18]
    candidates=[]
    for action,(dx,dy) in enumerate(DIRECTIONS,1):
        point=(origin[0]+dx,origin[1]+dy)
        if not (0<=point[0]<scene['width'] and 0<=point[1]<scene['height']):continue
        cell=scene['cells'][point[1]*scene['width']+point[0]]
        terrain=cell['terrain']
        if (point in enemies or distance(point,boss)<=separation or not graphics[0x10e+4*terrain]&128
                or graphics[0x10f+4*terrain]==11):continue
        clearance=min((distance(point,other) for other in enemies if other!=boss),default=8)
        if clearance>1:
            stair_distance=min((distance(point,stair) for stair in stairs),default=0)
            candidates.append((-min(clearance,4),stair_distance,action))
    return min(candidates)[2] if candidates else None


def bolt_path_clear(origin, target, scene, graphics, actors):
    # Native 10a8:13fe rounds ties toward the target and excludes both endpoints.
    x,y=origin
    dx,dy=target[0]-x,target[1]-y
    length=max(abs(dx),abs(dy))
    for n in range(1,length):
        def offset(delta):
            magnitude=(2*n*abs(delta)+length)//(2*length)
            return -magnitude if delta<0 else magnitude
        point=x+offset(dx),y+offset(dy)
        terrain=scene['cells'][point[1]*scene['width']+point[0]]['terrain']
        if point in actors or graphics[0x10e+4*terrain]&64:return False
    return True


def map_target_in_view(data,x,y):
    left=struct.unpack_from('<H',data,0x3d84)[0]
    top=struct.unpack_from('<H',data,0x4be8)[0]
    width,height=struct.unpack_from('<hh',data,0x412c)
    return 0<=(x-left)*32+16<width and 0<=(y-top)*32+16<height


def visible_bolt_target(player, rendered, step, creature_definitions, allowed_targets=None, *, graphics=None, species_filter=None):
    data=bytes.fromhex(step['data'])
    icons={(draw['x']//32,draw['y']//32,draw['resourceId'])
           for draw in rendered['operations'] if draw['kind']==2}
    actors={(obj['position']['x'],obj['position']['y']) for obj in rendered['scene']['objects'] if any(obj['state'][:2])}
    candidates=[]
    for obj in rendered['scene']['objects']:
        handle=obj['state'][0]|(obj['state'][1]<<8)
        if not handle:continue
        x,y=obj['position']['x'],obj['position']['y']
        if not map_target_in_view(data,x,y):continue
        if allowed_targets is not None and (x,y) not in allowed_targets:continue
        distance=max(abs(x-player['x']),abs(y-player['y']))
        species=bytes.fromhex(step['records'][str(handle)])[1]
        if species_filter is not None and species!=species_filter:continue
        arrow=training_bolt_index(player.get('spells',[]),player.get('mana',0))==3
        offset,mask=(0xc9,1) if arrow else (0xc7,2)
        if struct.unpack_from('<H',creature_definitions,offset+18*species)[0]&mask:continue
        icon=struct.unpack_from('<H',creature_definitions,0x670+2*species)[0]
        if distance<=5 and (x,y,icon) in icons and (graphics is None or
                bolt_path_clear((player['x'],player['y']),(x,y),rendered['scene'],graphics,actors)):
            candidates.append((distance,x,y))
    return min(candidates)[1:] if candidates else None


def adjacent_actor_action(player, objects):
    x, y = player['x'], player['y']
    actors = [obj for obj in objects if (obj['state'][0] or obj['state'][1]) and
              max(abs(obj['position']['x'] - x), abs(obj['position']['y'] - y)) == 1]
    if not actors:
        return None
    actor = min(actors, key=lambda obj: (obj['position']['y'], obj['position']['x']))
    offset = (actor['position']['x'] - x, actor['position']['y'] - y)
    return DIRECTIONS.index(offset) + 1


def early_isolated_adjacent_action(player, objects, eligible_profiles):
    if not (3<=player['area']<=6 or 10<=player['area']<=20) or player['health']*2<=player['maximumHealth']:return None
    nearby=[obj for obj in objects if (obj['state'][0] or obj['state'][1]) and
            max(abs(obj['position']['x']-player['x']),abs(obj['position']['y']-player['y']))<=4]
    if len(nearby)!=1:return None
    point=(nearby[0]['position']['x'],nearby[0]['position']['y'])
    if not any(actor[0]==point and actor[2]*2<=player['maximumHealth'] for actor in eligible_profiles):return None
    return adjacent_actor_action(player,nearby)


def route_prefix_to_actor(origin, route, actors):
    position = origin
    for index, action in enumerate(route):
        dx, dy = DIRECTIONS[action - 1]
        position = (position[0] + dx, position[1] + dy)
        if position in actors:
            return route[:index], position
    return route, None


def pending_item_target_public_messages(operation, before, native, managed, retained_before):
    """Known BEFORE history projection for original1048:00ca mode0 append.

    This checks all public text; it never filters arbitrary suffixes. Native and
    managed command emissions remain strict. No complete30-entry history claim.
    """
    prompt='Command Pending: Magic Spell...'
    if operation!='item-use-command' or not isinstance(retained_before,str):
        raise AssertionError('Pending item history requires original command and BEFORE public message')
    old=retained_before.split('\r\n') if retained_before else []
    if len(old)>29:raise NotImplementedError('Unvalidated1048:00ca history transport: more than29 known retained lines')
    if native['messages']!=[prompt] or managed['messages']!=[prompt] or native['randomDraws'] or managed['randomDraws']:
        raise AssertionError('Pending item history requires only the new target prompt, without activity')
    data=bytes.fromhex(before['data'])
    if data[0x98:0x9a]==b'\x06\0':raise AssertionError('Pending item history requires newly opened target input')
    for outcome in (native,managed):
        after=bytes.fromhex(outcome['state']['data'])
        if (after[0x3cfa:0x3cfe]!=data[0x3cfa:0x3cfe] or data[0x32c:0x32e]!=b'\0\0' or after[0x32c:0x32e]!=b'\0\0' or
                after[0x98:0x9a]!=b'\x06\0' or after[0x32a:0x32c]!=b'\x29\0'):
            raise AssertionError('Pending item history requires unchanged clock, empty movement queue and native target state')
    return [prompt]+old
