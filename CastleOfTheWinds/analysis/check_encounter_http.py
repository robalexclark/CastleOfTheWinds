"""Public walking/scene/combat/death flow; prerequisite creates isolated sessions."""
import contextlib,io,runpy,json,sys
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_http.py')))
request,prefix,directions,graphics=env['request'],env['prefix'],env['directions'],env['graphics']
from collections import deque
passive='--death' in sys.argv
if passive:
 created=request('/api/games',{'attributes':[20,72,20,20],'female':False});prefix='/api/games/'+created['id']
 for _ in range(30):
  state=request(prefix+'/move',{'action':1})
  if state['area']==1:break
 assert state['area']==1
 route,entry=env['approach_target']((state['x'],state['y']),(24,0))
 for action in route:state=request(prefix+'/move',{'action':action})
 state=request(prefix+'/move',{'action':entry});assert state['area']==2
checked_assets=set();bumps=0;choices=0;hurt=0;initial_actors=None;last_count=None
for step in range(200):
 state=request(prefix)['state']
 if state['deathReason']:break
 if state['spellChoice']:
  learned=state['spellChoice']['choices'][0]['index'];state=request(prefix+'/spells/learn',{'index':learned});choices+=1;continue
 frame=request(prefix+'/scene');scene=frame['scene'];cells=scene['cells']
 for asset in frame['assets']:
  if asset['resourceIndex'] in checked_assets:continue
  with env['urllib'].request.urlopen(env['BASE']+'/api/1/resource/'+str(asset['resourceIndex'])) as response:
   image=env['Image'].open(io.BytesIO(response.read()));image.load()
   if asset['kind']==2:assert image.size==(32,32)
  checked_assets.add(asset['resourceIndex'])
 actors={(obj['position']['x'],obj['position']['y']) for obj in scene['objects'] if obj['state'][0] or obj['state'][1]}
 if initial_actors is None:initial_actors=len(actors);assert initial_actors==4
 last_count=len(actors)
 if not actors:break
 origin=(state['x'],state['y']);queue=deque([(origin,[])]);seen={origin};path=None
 while queue and path is None:
  (x,y),route=queue.popleft()
  for action,(dx,dy) in enumerate(directions,1):
   point=(x+dx,y+dy)
   if point in actors:path=route+[action];break
   if point in seen or not(0<=point[0]<48 and 0<=point[1]<40):continue
   cell=cells[point[1]*48+point[0]]
   if cell['flags']&1 or not graphics[0x10e+cell['terrain']*4]&128:continue
   seen.add(point);queue.append((point,route+[action]))
 assert path,('No route to remaining creature',origin,actors)
 action=path[0];dx,dy=directions[action-1];target=(origin[0]+dx,origin[1]+dy)
 if passive and target in actors:
  options=[]
  for candidate,(dx,dy) in enumerate(directions,1):
   point=(origin[0]+dx,origin[1]+dy)
   if point in actors or not(0<=point[0]<48 and 0<=point[1]<40):continue
   cell=cells[point[1]*48+point[0]]
   if cell['flags']&1 or not graphics[0x10e+cell['terrain']*4]&128:continue
   distance=min(max(abs(point[0]-x),abs(point[1]-y)) for x,y in actors);options.append((distance,candidate,point))
  if options:_,action,target=min(options)
 moved=request(prefix+'/move',{'action':action})
 assert moved['area']==2 and moved['clock']>=state['clock']
 if moved['health']<state['health']:hurt+=1
 if target in actors:
  bumps+=1;assert (moved['x'],moved['y'])==origin and moved['message']
 # Redraw after every action, as the client does, including pending-choice/death frames.
 assert request(prefix+'/scene')['scene']['width']==48
else:raise AssertionError(('Encounter did not settle',bumps,state))
assert (passive or bumps>0) and (state['deathReason'] or last_count<initial_actors),(bumps,state)
if passive:assert state['deathReason'],state
if state['deathReason']:
 before=request(prefix)['state'];assert state['deathReason'].startswith('Killed by ')
 for route,body in [('/spells/cast',{'index':0}),('/items/get',{}),('/move',{'action':1}),('/equipment/unequip',{'slot':0}),('/merchant/buy',{'handle':1}),('/merchant/close',{})]:
  request(prefix+route,body,409);assert request(prefix)['state']==before
 assert request(prefix+'/scene')['scene']['width']==48
print(json.dumps(dict(result='PASS encounter HTTP',passiveDeathCheck=passive,decodedAssets=len(checked_assets),steps=step+1,bumpAttacks=bumps,spellChoices=choices,damagingTurns=hurt,remainingCreatures=last_count,deathReason=state['deathReason'])))
