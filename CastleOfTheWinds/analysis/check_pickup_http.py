"""Walk to the original armor, Get the pile, equip it, and revisit its spent floor."""
import contextlib,io,runpy,json
from pathlib import Path
from collections import deque
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_http.py')))
request,directions,graphics=env['request'],env['directions'],env['graphics']
created=request('/api/games',{'attributes':[72,20,72,66],'female':False});prefix='/api/games/'+created['id']
for _ in range(30):
 state=request(prefix+'/move',{'action':1})
 if state['area']==1:break
assert state['area']==1
route,entry=env['approach_target']((state['x'],state['y']),(24,0))
for action in route:state=request(prefix+'/move',{'action':action})
state=request(prefix+'/move',{'action':entry});assert state['area']==2

def walk(target):
 for _ in range(160):
  state=request(prefix)['state'];assert not state['deathReason'],state
  if state['spellChoice']:
   request(prefix+'/spells/learn',{'index':state['spellChoice']['choices'][0]['index']});continue
  origin=(state['x'],state['y'])
  if origin==target:return state
  cells=request(prefix+'/scene')['scene']['cells'];queue=deque([(origin,[])]);seen={origin};route=None
  while queue and route is None:
   (x,y),path=queue.popleft()
   for action,(dx,dy) in enumerate(directions,1):
    point=(x+dx,y+dy)
    if point in seen or not(0<=point[0]<48 and 0<=point[1]<40):continue
    cell=cells[point[1]*48+point[0]]
    if cell['flags']&1 or not graphics[0x10e+cell['terrain']*4]&128:continue
    if point==target:route=path+[action];break
    seen.add(point);queue.append((point,path+[action]))
  assert route,('No route',origin,target)
  request(prefix+'/move',{'action':route[0]})
 raise AssertionError('Walking or bump combat did not reach target')

before=walk((18,19));assert before['ground'],before
armor=next(item for item in before['ground'] if 'Armor' in item['name'] or 'Mail' in item['name'])
picked=request(prefix+'/items/get',{});assert picked['clock']==before['clock'] and picked['ground']==[] and picked['wallet']>=before['wallet']
assert picked['message'].split('\r\n')==[item['name'] for item in reversed(before['ground'])]
carried=next(item for item in picked['bag'] if item['handle']==armor['handle']);assert carried['canEquip'] and not carried['canSell']
assert not any(obj['position']=={'x':18,'y':19} for obj in request(prefix+'/scene')['scene']['objects'])
empty=request(prefix+'/items/get',{});assert empty['message']=='Floor is Empty!' and empty['clock']==picked['clock']
walk((24,38));returned=request(prefix+'/move',{'action':5});assert returned['area']==1
equipped=request(prefix+'/equipment/equip',{'handle':armor['handle']});assert equipped['clock']>returned['clock']
slot=next(item for item in equipped['equipment'] if item['handle']==armor['handle']);assert slot['slot']==0
removed=request(prefix+'/equipment/unequip',{'slot':0});assert any(item['handle']==armor['handle'] and item['canSell'] for item in removed['bag'])
revisited=request(prefix+'/move',{'action':1});assert revisited['area']==2
spent=request(prefix)['state'];assert any(item['handle']==armor['handle'] for item in spent['bag'])
remaining=[obj for obj in request(prefix+'/scene')['scene']['objects'] if obj['position']=={'x':18,'y':19}]
assert all(obj['state'][2]==0 and obj['state'][3]==0 for obj in remaining)
print(json.dumps(dict(result='PASS pickup HTTP',pickedItems=len(before['ground']),walletIncrease=picked['wallet']-before['wallet'],armor=armor['name'],equippedName=slot['name'],getElapsed=picked['clock']-before['clock'],revisitFloorRootEmpty=True)))
