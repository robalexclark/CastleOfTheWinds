"""Smoke-check a running local opening session server; no game files are changed."""
import json, urllib.request, urllib.error, uuid, io, struct, os
from pathlib import Path
from collections import deque
from PIL import Image
BASE=os.environ.get('CASTLE_HTTP_BASE','http://127.0.0.1:5080')
def request(path, body=None, expected=200):
    data=None if body is None else json.dumps(body).encode()
    req=urllib.request.Request(BASE+path,data=data,headers={'Content-Type':'application/json'})
    try:
        with urllib.request.urlopen(req) as response: status,payload=response.status,response.read()
    except urllib.error.HTTPError as error: status,payload=error.code,error.read()
    assert status==expected,(path,status,payload)
    if not payload.strip():return None
    try:return json.loads(payload)
    except json.JSONDecodeError:
        if status>=400:return None
        raise
choices=request('/api/1/starting-spells')
assert [choice['name'] for choice in choices]==['Heal Minor Wounds','Detect Objects','Light','Magic Arrow','Phase Door','Shield']
for selection in range(6):
    selected=request('/api/games',{'attributes':[45]*4,'female':False,'startingSpell':selection})
    assert selected['state']['spells']==[{'index':selection,'name':choices[selection]['name'],'manaCost':1,'canCast':selection in (0,1,2,3,4,5)}]
for difficulty in range(4):
    selected=request('/api/games',{'attributes':[45]*4,'female':False,'difficulty':difficulty})
    assert selected['difficulty']==difficulty
for difficulty in (-1,4,65536): request('/api/games',{'attributes':[45]*4,'female':False,'difficulty':difficulty},400)
no_choice=request('/api/games',{'attributes':[45]*4,'female':False});no_choice_prefix='/api/games/'+no_choice['id']
assert no_choice['state']['spellChoice'] is None
for body in ({},{'index':None},{'index':0},{'index':-1},{'index':36}):request(no_choice_prefix+'/spells/learn',body,400)
assert request(no_choice_prefix)['state']==no_choice['state']
request('/api/games/'+str(uuid.uuid4())+'/spells/learn',{'index':0},404)
for selection in (-1,6): request('/api/games',{'attributes':[45]*4,'female':False,'startingSpell':selection},400)
male=request('/api/games',{'attributes':[45]*4,'female':False})
female=request('/api/games',{'attributes':[45]*4,'female':True})
assert male['id']!=female['id'] and male['avatarResourceIndex']!=female['avatarResourceIndex']
for game in (male,female):
    state=game['state']; assert (state['x'],state['y'])==(13,17)
    assert state['attributes']==[45]*4 and len(state['calendar'])==7
    with urllib.request.urlopen(BASE+'/api/1/resource/'+str(game['avatarResourceIndex'])) as response:
        image=Image.open(io.BytesIO(response.read())); image.load(); assert image.size==(32,32)
id=male['id']; before=request('/api/games/'+id)['state']
for action in (0,11,65536): request('/api/games/'+id+'/move',{'action':action},400)
assert request('/api/games/'+id)['state']==before
# Actions9/10 are legitimate stair commands everywhere; off a stair they report the original text.
for action,text in ((9,'No stairs up here'),(10,'No stairs down here')):
    assert request('/api/games/'+id+'/move',{'action':action})['message']==text
for attributes in ([20]*4,[72]*4,[45,45,45],[256,45,45,45]): request('/api/games',{'attributes':attributes},400)
request('/api/games/'+str(uuid.uuid4()),expected=404)
# Walk through the original northern exit and return via its original connection.
for step in range(30):
    before=request('/api/games/'+id)['state']
    moved=request('/api/games/'+id+'/move',{'action':1})
    assert moved['clock']>=before['clock']
    if moved['area']==1:
        assert (moved['x'],moved['y'])==(10,39)
        break
else: raise AssertionError('Northern exit did not reach the first area')
request('/api/games/'+id+'/move',{'action':1})
returned=request('/api/games/'+id+'/move',{'action':5})
assert (returned['area'],returned['x'],returned['y'])==(0,13,0)
assert request('/api/games/'+female['id'])['state']==female['state']
# Explore the reachable opening graph through real commands, including both persistent sign tiles.
found=set();visited={(13,0)};directions=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
def explore():
    current=request('/api/games/'+id)['state'];origin=(current['x'],current['y']);visited.add(origin)
    if origin in ((7,7),(18,6)):
        found.add(origin)
    for action,(dx,dy) in enumerate(directions,1):
        target=(max(0,min(26,origin[0]+dx)),max(0,min(27,origin[1]+dy)))
        if target in visited:continue
        try: moved=request('/api/games/'+id+'/move',{'action':action})
        except AssertionError as error:
            if error.args[0][1]==409:continue
            raise
        position=(moved['x'],moved['y'])
        if moved.get('merchant'):
            visited.add(position);closed=request('/api/games/'+id+'/merchant/close',{})
            assert (closed['x'],closed['y'])==origin
            continue
        if position==origin:continue
        if position in ((7,7),(18,6)):assert moved['message']=='The door to the farm is locked.'
        if explore():return True
        back=request('/api/games/'+id+'/move',{'action':(action+3)%8+1})
        assert (back['x'],back['y'])==origin
    return len(found)==2
assert explore() and found=={(7,7),(18,6)},found
# Complete first-merchant interaction through the public API.
merchant_game=request('/api/games',{'attributes':[45]*4,'female':False});merchant_id=merchant_game['id']
for action in (6,7,7): state=request('/api/games/'+merchant_id+'/move',{'action':action})
assert state['wallet']==1500 and len(state['merchant']['stock'])==26
for _ in range(3):
    state=request('/api/games/'+merchant_id+'/merchant/buy',{'handle':state['merchant']['stock'][0]['handle']})
    assert state['purchase'] is not None
    state=request('/api/games/'+merchant_id+'/merchant/buy/resolve',{'proceed':True})
assert state['wallet']==240 and len(state['bag'])==3 and state['clock']==376
request('/api/games/'+merchant_id+'/merchant/buy',{'handle':state['bag'][0]['handle']},400)
request('/api/games/'+merchant_id+'/move',{'action':3},409)
resume=request('/api/games/'+merchant_id)['state'];assert resume['bag']==state['bag'] and resume['merchant']==state['merchant']
failed=request('/api/games/'+merchant_id+'/merchant/buy',{'handle':state['merchant']['stock'][0]['handle']})
assert failed['purchase'] is not None
failed=request('/api/games/'+merchant_id+'/merchant/buy/resolve',{'proceed':True})
assert failed['wallet']==240 and failed['clock']==376 and len(failed['merchant']['stock'])==23
closed=request('/api/games/'+merchant_id+'/merchant/close',{})
assert (closed['x'],closed['y'],closed['clock'])==(11,18,401) and closed['merchant'] is None
request('/api/games/'+merchant_id+'/merchant/close',{},400)
reopened=request('/api/games/'+merchant_id+'/move',{'action':7});assert len(reopened['merchant']['stock'])==23 and reopened['wallet']==240
request('/api/games/'+merchant_id+'/merchant/close',{})
# Sales and gear must preserve ownership and reject stale handles atomically.
def merchant_with_purchases():
    game=request('/api/games',{'attributes':[45]*4,'female':False,'startingSpell':5})
    prefix='/api/games/'+game['id']
    for action in (6,7,7): state=request(prefix+'/move',{'action':action})
    for _ in range(3):
        state=request(prefix+'/merchant/buy',{'handle':state['merchant']['stock'][0]['handle']})
        assert state['purchase'] is not None
        state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
    return prefix,state
prefix,state=merchant_with_purchases();armor=state['bag'][0]['handle']
state=request(prefix+'/merchant/sell',{'handle':armor})
assert state['junkSale'] and not state['junkSale']['identificationNotice']
state=request(prefix+'/merchant/sale/resolve',{'proceed':True})
if state.get('junkSale'):state=request(prefix+'/merchant/sale/acknowledge',{})
assert (state['wallet'],len(state['bag']),len(state['merchant']['stock']),state['clock'])==(840,2,24,476)
request(prefix+'/merchant/sell',{'handle':armor},400)
assert request(prefix)['state']=={**state,'message':''}
assert request(prefix+'/merchant/close',{})['clock']==501
prefix,state=merchant_with_purchases();armor=state['bag'][0]['handle']
state=request(prefix+'/equipment/equip',{'handle':armor})
assert state['equipment'][0]['handle']==armor and len(state['bag'])==2 and state['clock']==476
request(prefix+'/equipment/equip',{'handle':armor},400)
state=request(prefix+'/equipment/unequip',{'slot':2})
dagger=next(item['handle'] for item in state['bag'] if item['name'].endswith('Dagger'))
assert len(state['bag'])==3 and state['clock']==526
state=request(prefix+'/equipment/equip',{'handle':dagger})
assert state['equipment'][2]['handle']==dagger and state['clock']==626
state=request(prefix+'/equipment/unequip',{'slot':0})
assert state['equipment'][0]['handle']==0 and len(state['bag'])==3 and state['clock']==676
for slot in (0,7,15): request(prefix+'/equipment/unequip',{'slot':slot},400)
assert request(prefix)['state']=={**state,'message':''}
assert request(prefix+'/merchant/close',{})['clock']==701
# Preserve purchased/equipped items and cached stock across real walking transitions.
prefix,state=merchant_with_purchases();armor=state['bag'][0]['handle']
state=request(prefix+'/equipment/equip',{'handle':armor});original_bag=[(item['handle'],item['name']) for item in state['bag']];original_gear=state['equipment'];stock_names=[item['name'] for item in state['merchant']['stock']]
request(prefix+'/merchant/close',{})
# Return to the central road, then take the north exit.
for action in (3,3): state=request(prefix+'/move',{'action':action})
for _ in range(30):
    state=request(prefix+'/move',{'action':1})
    if state['area']==1: break
assert (state['area'],state['x'],state['y'])==(1,10,39)
assert [(item['handle'],item['name']) for item in state['bag']]==original_bag and state['equipment']==original_gear and state['wallet']==240
assert request(prefix)['state']['area']==1
# First-visit road text becomes a spent marker; the farm story keeps gameplay disabled until Done.
area_scene=request('/api/1/first-area-scene')['scene'];cells=area_scene['cells']
source=(Path(__file__).resolve().parents[2]/'castwind/castle1/CASTLE1.EXE').read_bytes()
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+20*8);graphics=source[sector<<shift:(sector<<shift)+size]
def approach_target(start,target):
    queue=deque([(start,[])]);seen={start}
    while queue:
        (x,y),path=queue.popleft()
        for action,(dx,dy) in enumerate(directions,1):
            point=(x+dx,y+dy)
            if point==target:return path,action
            if point in seen or not(0<=point[0]<48 and 0<=point[1]<40):continue
            cell=cells[point[1]*48+point[0]]
            if cell['flags']&1 or not graphics[0x10e+cell['terrain']*4]&128:continue
            seen.add(point);queue.append((point,path+[action]))
    raise AssertionError(('No approach to fixed-area event',target))
path,road_action=approach_target((10,39),(24,24))
for action in path:state=request(prefix+'/move',{'action':action})
road=request(prefix+'/move',{'action':road_action})
assert road['message']=='You see a badly neglected highway, and a trail leading into the mountains.'
request(prefix+'/move',{'action':(road_action+3)%8+1})
assert request(prefix+'/move',{'action':road_action})['message']==''
state=request(prefix+'/move',{'action':(road_action+3)%8+1})
story_path,story_action=approach_target((state['x'],state['y']),(42,31))
for action in story_path:state=request(prefix+'/move',{'action':action})
before=request(prefix)['state'];state=request(prefix+'/move',{'action':story_action})
assert state['story']['id']==1 and state['story']['text'].startswith('You gaze once more at the charred ruins') and '\r\n' in state['story']['text']
assert '#' not in state['story']['text'] and '\x1a' not in state['story']['text'] and state['clock']==before['clock']+25
pending=request(prefix)['state'];assert pending['story']==state['story']
request(prefix+'/spells/cast',{'index':0},409)
request(prefix+'/spells/learn',{'index':0},409)
for area,action,body in [('items/','get',{}),('','move',{'action':1}),('equipment/','equip',{'handle':pending['bag'][0]['handle']}),('equipment/','unequip',{'slot':0}),('merchant/','sell',{'handle':pending['bag'][0]['handle']}),('merchant/','buy',{'handle':1}),('merchant/','close',{})]:
    request(prefix+'/'+area+action,body,409);assert request(prefix)['state']==pending
state=request(prefix+'/story/close',{});assert state['story'] is None and state['clock']==pending['clock']
request(prefix+'/story/close',{},400)
state=request(prefix+'/move',{'action':(story_action+3)%8+1})
for action in reversed(story_path):state=request(prefix+'/move',{'action':(action+3)%8+1})
for action in reversed(path):state=request(prefix+'/move',{'action':(action+3)%8+1})
assert (state['area'],state['x'],state['y'])==(0,13,0)
for _ in range(18): state=request(prefix+'/move',{'action':5})
for _ in range(3): state=request(prefix+'/move',{'action':7})
assert state['merchant'] and [item['name'] for item in state['merchant']['stock']]==stock_names
assert state['wallet']==240 and state['equipment']==original_gear
request(prefix+'/merchant/close',{})
for action in (3,3):state=request(prefix+'/move',{'action':action})
for _ in range(30):
    state=request(prefix+'/move',{'action':1})
    if state['area']==1:break
assert state['area']==1
for action in path:state=request(prefix+'/move',{'action':action})
state=request(prefix+'/move',{'action':road_action});assert state['message']==''
revisit_path,revisit_action=approach_target((state['x'],state['y']),(42,31))
for action in revisit_path:state=request(prefix+'/move',{'action':action})
state=request(prefix+'/move',{'action':revisit_action});assert state['story'] is None
state=request(prefix+'/move',{'action':1});assert (state['x'],state['y'])==(42,30)
clock=state['clock'];state=request(prefix+'/move',{'action':2})
assert (state['x'],state['y'],state['clock'])==(43,29,clock+25)
next_path,next_action=approach_target((state['x'],state['y']),(24,0))
for action in next_path:state=request(prefix+'/move',{'action':action})
before=request(prefix)['state'];state=request(prefix+'/move',{'action':next_action})
assert (state['area'],state['x'],state['y'])==(2,24,39) and state['deathReason'] is None
frame=request(prefix+'/scene');assert (frame['scene']['width'],frame['scene']['height'])==(48,40) and len(frame['operations'])>=1920
assert next(brush['color'] for brush in frame['brushes'] if brush['id']==0)=='#ffffff'
assert any(draw['kind']==1 and draw['resourceId']==0 for draw in frame['operations'])
assert frame==request(prefix+'/scene')
for asset in frame['assets']:
    with urllib.request.urlopen(BASE+'/api/1/resource/'+str(asset['resourceIndex'])) as response:
        image=Image.open(io.BytesIO(response.read()));image.load();assert image.width>0 and image.height>0
request('/api/games/'+str(uuid.uuid4())+'/scene',expected=404)
state=request(prefix+'/move',{'action':1});state=request(prefix+'/move',{'action':5})
assert (state['area'],state['x'],state['y'])==(1,24,0) and state['bag']==before['bag'] and state['equipment']==before['equipment']
state=request(prefix+'/move',{'action':1});assert state['area']==2
assert request(prefix+'/scene')['scene']['width']==48
empty_game=request('/api/games',{'attributes':[45]*4,'female':False});empty_prefix='/api/games/'+empty_game['id']
empty=request(empty_prefix+'/items/get',{});assert empty['ground']==[] and empty['clock']==empty_game['state']['clock'] and empty['message']=='Floor is Empty!'
request('/api/games/'+str(uuid.uuid4())+'/items/get',{},404)
for action in (6,7,7):store_state=request(empty_prefix+'/move',{'action':action})
assert store_state['merchant'];request(empty_prefix+'/spells/cast',{'index':0},409);before_store=request(empty_prefix)['state'];request(empty_prefix+'/items/get',{},409);assert request(empty_prefix)['state']==before_store
scene=request('/api/1/first-area-scene');assert (scene['scene']['width'],scene['scene']['height'],len(scene['operations']))==(48,40,2019)
for page in ('/play.html','/play.js','/opening-scene.html'):
    with urllib.request.urlopen(BASE+page) as response: assert response.status==200
print('PASS opening HTTP: creation, numeric arrays, both original avatars, movement, invalid inputs, session isolation, both persistent signs, six starting spells, merchant purchases/sales/resume/reopen/close, equipment ownership/time/validation, town/first-area walking and stock-preserving return, first-visit road messages, farm story/modal guards/Done/one-shot persistence, original terrain154 entry/time, occupied second-area entry/fog scene/assets/cache return/revisit, spell-choice schema/no-pending/missing-session/modal validation, original scene operations and pages.')
