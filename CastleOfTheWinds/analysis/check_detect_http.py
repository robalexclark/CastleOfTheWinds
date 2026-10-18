"""Public Detect Objects: prepaid time, ring frames/retries, distant floor reveal and interruption."""
import contextlib,io,runpy,time,json
from collections import deque
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_http.py')))
request=env['request'];directions=env['directions'];graphics=env['graphics']
def finish(prefix,state):
 frames=arcs=0;started=time.monotonic();paid=state['clock']
 while state['casting']:
  frame=state['casting'];assert frame['spellIndex']==1 and frame['phase']=='animation' and frame['sequence']==frames and not frame['points']
  radii=([16*(frames+1)] if frames<4 else [16*(frames+1),16*(frames-3)] if frames<8 else [16*(frames-3)])
  assert [arc['radius'] for arc in frame['arcs']]==radii;arcs+=len(radii)
  state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']});assert state['clock']==paid
  assert request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})==state
  frames+=1
 assert frames==12 and arcs==16 and state['message'].endswith('You sense objects')
 return state,frames,arcs,time.monotonic()-started
created=request('/api/games',{'attributes':[45]*4,'female':False,'startingSpell':1});prefix='/api/games/'+created['id'];before=created['state']
started=request(prefix+'/spells/cast',{'index':1});assert started['clock']==before['clock']+300 and started['mana']==before['mana']-1 and started['casting']['spellIndex']==1
request(prefix+'/move',{'action':1},409);assert request(prefix)['state']==started
state,frames,arcs,duration=finish(prefix,started);assert duration>=1.4
created=request('/api/games',{'attributes':[72,44,72,42],'female':False,'startingSpell':1});prefix='/api/games/'+created['id'];state=created['state']
for _ in range(30):
 state=request(prefix+'/move',{'action':1})
 if state['area']==1:break
assert state['area']==1
route,entry=env['approach_target']((state['x'],state['y']),(24,0))
for action in route:state=request(prefix+'/move',{'action':action})
state=request(prefix+'/move',{'action':entry});assert state['area']==2
scene=request(prefix+'/scene')['scene'];cell=scene['cells'][19*48+18];assert cell['objectIndex'] and not cell['flags']&2
before=state;started=request(prefix+'/spells/cast',{'index':1});assert started['clock']==before['clock']+300 and started['casting']
state,_,_,_=finish(prefix,started);after=request(prefix+'/scene')['scene'];assert after['cells'][19*48+18]['flags']&2
assert after['cells'][19*48+18]['terrain']==cell['terrain'] and after['cells'][19*48+18]['objectIndex']==cell['objectIndex']
# Approach a live creature without bumping it, then let native stop-on-activity scheduling interrupt the cast.
for step in range(80):
 scene=request(prefix+'/scene')['scene'];actors={(obj['position']['x'],obj['position']['y']) for obj in scene['objects'] if obj['state'][0] or obj['state'][1]};origin=(state['x'],state['y'])
 if min(max(abs(origin[0]-x),abs(origin[1]-y)) for x,y in actors)<=1:break
 queue=deque([(origin,[])]);seen={origin};route=None
 while queue and route is None:
  (x,y),path=queue.popleft()
  for action,(dx,dy) in enumerate(directions,1):
   point=(x+dx,y+dy)
   if point in seen or point in actors or not(0<=point[0]<48 and 0<=point[1]<40):continue
   cell=scene['cells'][point[1]*48+point[0]]
   if cell['flags']&1 or not graphics[0x10e+cell['terrain']*4]&128:continue
   if min(max(abs(point[0]-ax),abs(point[1]-ay)) for ax,ay in actors)<=1:route=path+[action];break
   seen.add(point);queue.append((point,path+[action]))
 assert route
 state=request(prefix+'/move',{'action':route[0]});assert not state['deathReason']
else:raise AssertionError('Could not approach a creature')
before=state;interrupted=request(prefix+'/spells/cast',{'index':1})
assert interrupted['casting'] is None and 'You are interrupted!' in interrupted['message'] and interrupted['mana']==before['mana']-1 and interrupted['clock']>before['clock'], (origin,list(actors),interrupted['message'],interrupted['clock']-before['clock'])
assert request(prefix+'/scene')['scene']['width']==48
print(json.dumps(dict(result='PASS Detect Objects HTTP',animationFrames=frames,arcOperations=arcs,wallSeconds=round(duration,3),prepaidClockUnits=300,distantFloorRevealed=True,nearbyInterruption=True,interruptedClockUnits=interrupted['clock']-before['clock'],deathReason=interrupted['deathReason'])))
