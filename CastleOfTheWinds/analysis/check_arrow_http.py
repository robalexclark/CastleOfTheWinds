"""Public Magic Arrow targeting, original projectile resources, retries and empty-target completion."""
import contextlib,io,runpy,json,time,urllib.request
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_http.py')))
request=env['request']
created=request('/api/games',{'attributes':[72,44,72,42],'female':False,'startingSpell':3});prefix='/api/games/'+created['id'];before=created['state'];state=request(prefix+'/spells/cast',{'index':3});cast=state['casting'];assert cast['phase']=='target' and cast['spellIndex']==3
for point in [(-1,0),(27,0),(0,28),(2147483647,0)]:request(prefix+'/spells/target',{'castId':cast['id'],'x':point[0],'y':point[1]},400);assert request(prefix)['state']==state
cancel=request(prefix+'/spells/cancel',{'castId':cast['id']});assert cancel['clock']==before['clock'] and cancel['mana']==before['mana']-1 and cancel['casting'] is None
assert request(prefix+'/spells/cancel',{'castId':cast['id']})==cancel
state=request(prefix+'/spells/cast',{'index':3});body={'castId':state['casting']['id'],'x':13,'y':7};state=request(prefix+'/spells/target',body);assert state['casting']['phase']=='animation';assert request(prefix+'/spells/target',body)==state
frames=0;started=time.monotonic();resources=set()
while state['casting']:
 frame=state['casting'];assert frame['spellIndex']==3 and frame['sequence']==frames and frame['projectile'] and not frame['points'];resources.add(frame['projectile']['resourceIndex'])
 assert state['clock']==before['clock'];assert request(prefix)['state']==state
 request(prefix+'/move',{'action':1},409)
 state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']});assert request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})==state;frames+=1
assert frames and state['clock']==before['clock']+50 and state['mana']==before['mana']-2 and time.monotonic()-started>=frames*.1
assert request(prefix+'/spells/target',body)==state and 'Magic Arrow' in state['message']
for resource in resources:
 with urllib.request.urlopen(env['BASE']+'/api/1/resource/'+str(resource)) as response:
  image=env['Image'].open(io.BytesIO(response.read()));image.load();assert image.size==(32,32)
# Reach a live creature through real movement, then resolve a guaranteed short-range native hit.
from collections import deque
created=request('/api/games',{'attributes':[72,44,72,42],'female':False,'startingSpell':3});prefix='/api/games/'+created['id'];state=created['state']
for _ in range(30):
 state=request(prefix+'/move',{'action':1})
 if state['area']==1:break
route,entry=env['approach_target']((state['x'],state['y']),(24,0))
for action in route:state=request(prefix+'/move',{'action':action})
state=request(prefix+'/move',{'action':entry});assert state['area']==2
def clear_ray(origin,target,scene):
 x,y=origin;tx,ty=target;dx,dy=abs(tx-x),abs(ty-y);sx=1 if tx>x else -1;sy=1 if ty>y else -1
 if dx>dy:
  error=dy*2-dx
  while True:
   x+=sx
   if x==tx:break
   if error>=0:y+=sy;error-=dx*2
   error+=dy*2
   if env['graphics'][0x10e+scene['cells'][y*48+x]['terrain']*4]&64:return False
 elif dy:
  error=dx*2-dy
  while True:
   y+=sy
   if y==ty:break
   if error>=0:x+=sx;error-=dy*2
   error+=dx*2
   if env['graphics'][0x10e+scene['cells'][y*48+x]['terrain']*4]&64:return False
 return True
for step in range(80):
 scene=request(prefix+'/scene')['scene'];actors={(obj['position']['x'],obj['position']['y']) for obj in scene['objects'] if obj['state'][0] or obj['state'][1]};origin=(state['x'],state['y'])
 target=min(actors,key=lambda point:max(abs(point[0]-origin[0]),abs(point[1]-origin[1])))
 available=[point for point in actors if max(abs(point[0]-origin[0]),abs(point[1]-origin[1]))<=5 and clear_ray(origin,point,scene)]
 if available:target=available[0];break
 queue=deque([(origin,[])]);seen={origin};path=None
 while queue and path is None:
  (x,y),actions=queue.popleft()
  for action,(dx,dy) in enumerate(env['directions'],1):
   point=(x+dx,y+dy)
   if point in seen or point in actors or not(0<=point[0]<48 and 0<=point[1]<40):continue
   cell=scene['cells'][point[1]*48+point[0]]
   if cell['flags']&1 or not env['graphics'][0x10e+cell['terrain']*4]&128:continue
   if any(max(abs(actor[0]-point[0]),abs(actor[1]-point[1]))<=5 and clear_ray(point,actor,scene) for actor in actors):path=actions+[action];break
   seen.add(point);queue.append((point,actions+[action]))
 assert path
 state=request(prefix+'/move',{'action':path[0]});assert not state['deathReason']
else:raise AssertionError('Could not approach a live creature')
count=len(actors);beforeCombat=state
for shot in range(4):
 pending=request(prefix+'/spells/cast',{'index':3})
 if pending['casting']['phase']=='confirmation':pending=request(prefix+'/spells/confirm',{'castId':pending['casting']['id'],'proceed':True})
 state=request(prefix+'/spells/target',{'castId':pending['casting']['id'],'x':target[0],'y':target[1]})
 while state['casting']:
  frame=state['casting'];state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
 while state['spellChoice']:state=request(prefix+'/spells/learn',{'index':state['spellChoice']['choices'][0]['index']})
 assert not state['deathReason'] and 'Magic Arrow hit' in state['message']
 scene=request(prefix+'/scene')['scene'];remaining=[obj for obj in scene['objects'] if obj['state'][0] or obj['state'][1]]
 if len(remaining)<count:break
 target=min(((obj['position']['x'],obj['position']['y']) for obj in remaining),key=lambda point:max(abs(point[0]-state['x']),abs(point[1]-state['y'])))
else:raise AssertionError('Magic Arrow did not kill the nearby creature')
assert 'dead!' in state['message'] and state['clock']>beforeCombat['clock']
print(json.dumps(dict(result='PASS Magic Arrow HTTP',frames=frames,resources=sorted(resources),pendingResume=True,targetAndFrameRetries=True,cancelNoRefund=True,liveCreatureKilled=True,combatMessage=state['message'])))
