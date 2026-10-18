"""Public Light targeting, cancellation, retry safety and current scene publication."""
import contextlib,io,runpy,json,uuid
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_http.py')))
request=env['request']
created=request('/api/games',{'attributes':[72,44,72,42],'female':False,'startingSpell':2});prefix='/api/games/'+created['id'];before=created['state']
state=request(prefix+'/spells/cast',{'index':2});cast=state['casting'];assert cast['phase']=='target' and cast['spellIndex']==2
assert state['mana']==before['mana']-1 and state['clock']==before['clock']
assert request(prefix)['state']==state
request(prefix+'/move',{'action':1},409)
request(prefix+'/spells/frame',{'castId':cast['id'],'sequence':0},400)
request(prefix+'/spells/confirm',{'castId':cast['id'],'proceed':True},400)
for body in ({},{'castId':cast['id']},{'castId':str(uuid.uuid4()),'x':13,'y':17},*({'castId':cast['id'],'x':x,'y':y} for x,y in [(-1,0),(27,0),(0,28),(2147483647,0)])):
 request(prefix+'/spells/target',body,400);assert request(prefix)['state']==state
cancelled=request(prefix+'/spells/cancel',{'castId':cast['id']});assert cancelled['casting'] is None and cancelled['clock']==before['clock'] and cancelled['mana']==state['mana'] and 'Command Aborted.' in cancelled['message']
assert request(prefix+'/spells/cancel',{'castId':cast['id']})==cancelled
state=request(prefix+'/spells/cast',{'index':2});body={'castId':state['casting']['id'],'x':state['x'],'y':state['y']}
state=request(prefix+'/spells/target',body);assert state['casting'] is None and state['clock']==before['clock']+50 and state['mana']==before['mana']-2
assert request(prefix+'/spells/target',body)==state
assert request(prefix+'/scene')['scene']['width']==27
for _ in range(30):
 state=request(prefix+'/move',{'action':1})
 if state['area']==1:break
assert state['area']==1 and request(prefix+'/scene')['scene']['width']==48
route,entry=env['approach_target']((state['x'],state['y']),(24,0))
for action in route:state=request(prefix+'/move',{'action':action})
state=request(prefix+'/move',{'action':entry});assert state['area']==2
scene=request(prefix+'/scene')['scene'];w,h=scene['width'],scene['height'];cells=scene['cells'];point=None
# An adjacent target has no intermediate ray tile; its non-room effect is exactly the surrounding 3x3.
for dx,dy in ((0,0),*env['directions']):
 x,y=state['x']+dx,state['y']+dy
 if not(0<=x<w and 0<=y<h) or cells[y*w+x]['flags']&32:continue
 affected=[yy*w+xx for yy in range(max(0,y-1),min(h,y+2)) for xx in range(max(0,x-1),min(w,x+2))]
 if any(cells[i]['flags']&6!=6 or cells[i]['terrain'] in (1,10) for i in affected):point=(x,y);break
assert point,'No unlit adjacent target'
before=state;pending=request(prefix+'/spells/cast',{'index':2});state=request(prefix+'/spells/target',{'castId':pending['casting']['id'],'x':point[0],'y':point[1]})
after=request(prefix+'/scene')['scene'];changed=0
for i in affected:
 assert after['cells'][i]['flags']&6==6
 terrain=cells[i]['terrain'];expected={1:2,10:11}.get(terrain,(terrain+27)&255 if env['graphics'][0x10d+terrain*4]&128 else terrain)
 assert after['cells'][i]['terrain']==expected
 changed+=after['cells'][i]['terrain']!=terrain or after['cells'][i]['flags']!=cells[i]['flags']
assert changed and state['clock']==before['clock']+50 and state['mana']==before['mana']-1
state=request(prefix+'/move',{'action':1});state=request(prefix+'/move',{'action':5})
assert state['area']==1
state=request(prefix+'/move',{'action':1});assert state['area']==2
revisited=request(prefix+'/scene')['scene']
for i in affected:
 assert revisited['cells'][i]['terrain']==after['cells'][i]['terrain'] and revisited['cells'][i]['flags']&4
print(json.dumps(dict(result='PASS Light HTTP',invalidTargets=7,cancelRetry=True,targetRetry=True,areas=[0,1,2],changedCells=changed,lightingSurvivesRevisit=True)))
