"""Public Phase Door:32 stages, deferred relocation/time and retry-safe frame boundaries."""
import contextlib,io,runpy,json,time,uuid
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_http.py')))
request=env['request']
created=request('/api/games',{'attributes':[72,44,72,42],'female':False,'startingSpell':4});prefix='/api/games/'+created['id'];before=created['state'];state=request(prefix+'/spells/cast',{'index':4});origin=(before['x'],before['y']);started=time.monotonic()
for sequence in range(32):
 frame=state['casting'];assert frame['spellIndex']==4 and frame['sequence']==sequence and frame['appearing']==(sequence>=16) and len(frame['points'])==64
 assert state['clock']==before['clock'] and state['mana']==before['mana']-1
 assert request(prefix)['state']==state
 request(prefix+'/move',{'action':1},409)
 request(prefix+'/spells/frame',{'castId':str(uuid.uuid4()),'sequence':sequence},400)
 if sequence<16:assert (state['x'],state['y'])==origin
 if sequence==16:
  destination=(state['x'],state['y']);assert destination!=origin
  assert request(prefix+'/scene')['scene']['width']==27
 state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':sequence})
 assert request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':sequence})==state
assert state['casting'] is None and state['clock']==before['clock']+50 and (state['x'],state['y'])==destination
assert time.monotonic()-started>=.32
# Keep casting until the native insufficient-mana prompt, then decline without movement/time/mana mutation.
for attempt in range(20):
 before=state;state=request(prefix+'/spells/cast',{'index':4})
 if state['casting']['phase']=='confirmation':
  state=request(prefix+'/spells/confirm',{'castId':state['casting']['id'],'proceed':False});assert state['clock']==before['clock'] and state['mana']==before['mana'] and (state['x'],state['y'])==(before['x'],before['y']);break
 while state['casting']:
  frame=state['casting'];state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
else:raise AssertionError('No Phase Door overdraw prompt')
created=request('/api/games',{'attributes':[72,44,72,42],'female':False,'startingSpell':4});prefix='/api/games/'+created['id'];state=created['state']
for _ in range(30):
 state=request(prefix+'/move',{'action':1})
 if state['area']==1:break
assert state['area']==1
areas=[]
for area in (1,2):
 if area==2:
  route,entry=env['approach_target']((state['x'],state['y']),(24,0))
  for action in route:state=request(prefix+'/move',{'action':action})
  state=request(prefix+'/move',{'action':entry});assert state['area']==2
 before=state;state=request(prefix+'/spells/cast',{'index':4})
 for sequence in range(32):
  frame=state['casting'];assert frame['sequence']==sequence
  if sequence==16:assert request(prefix+'/scene')['scene']['width']==48
  state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':sequence})
 assert state['casting'] is None and state['area']==area and state['clock']==before['clock']+50 and state['mana']==before['mana']-1 and not state['deathReason']
 assert (state['x'],state['y'])!=(before['x'],before['y']) and request(prefix+'/scene')['scene']['width']==48
 areas.append(area)
print(json.dumps(dict(result='PASS Phase Door HTTP',frames=32,origin=origin,destination=destination,retries=True,pendingResume=True,declinedOverdraw=True,additionalAreas=areas)))
