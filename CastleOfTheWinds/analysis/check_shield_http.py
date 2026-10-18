"""Public Shield casting, native cap, confirmation, cache transitions and real-turn expiry."""
import contextlib,io,runpy,time,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_http.py')))
request=env['request'];created=request('/api/games',{'attributes':[45]*4,'female':False,'startingSpell':5});prefix='/api/games/'+created['id'];initial=created['state'];state=initial
assert state['spells']==[{'index':5,'name':'Shield','manaCost':1,'canCast':True}]
for count in range(5):
 before=state;state=request(prefix+'/spells/cast',{'index':5});frame=state['casting']
 assert frame['spellIndex']==5 and frame['phase']=='animation' and len(frame['points'])==100 and all(point['color']=='#ffffff' for point in frame['points'])
 assert state['clock']==before['clock'] and state['mana']==before['mana']-1 and state['health']==before['health']
 request(prefix+'/move',{'action':1},409);assert request(prefix)['state']==state
 time.sleep(1.02);state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':0})
 assert state['casting'] is None and state['clock']==before['clock']+50 and state['message']=='You feel protected!'
assert state['mana']==0
before=state;prompt=request(prefix+'/spells/cast',{'index':5});assert prompt['casting']['phase']=='confirmation' and prompt['casting']['spellIndex']==5
state=request(prefix+'/spells/confirm',{'castId':prompt['casting']['id'],'proceed':False});assert state==before
prompt=request(prefix+'/spells/cast',{'index':5});state=request(prefix+'/spells/confirm',{'castId':prompt['casting']['id'],'proceed':True})
assert state['casting'] is None and state['mana']==-1 and state['clock']==before['clock']+50 and 'Nothing happens...' in state['message']
for i in range(30):
 state=request(prefix+'/move',{'action':1})
 if state['area']==1:break
assert state['area']==1
request(prefix+'/move',{'action':1});state=request(prefix+'/move',{'action':5});assert state['area']==0
state=request(prefix+'/move',{'action':5});state=request(prefix+'/move',{'action':5})
expired=0
for steps in range(600):
 state=request(prefix+'/move',{'action':3 if steps%2==0 else 7});assert state['area']==0 and state['casting'] is None
 expired+=state['message'].count('You feel less protected!')
 if expired==5:break
assert expired==5
before=state;state=request(prefix+'/spells/cast',{'index':5})
if state['casting']['phase']=='confirmation':state=request(prefix+'/spells/confirm',{'castId':state['casting']['id'],'proceed':True})
assert state['casting']['phase']=='animation' and state['casting']['spellIndex']==5
frame=state['casting'];time.sleep(1.02);state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
assert state['clock']==before['clock']+50 and state['message'].endswith('You feel protected!')
print(json.dumps(dict(result='PASS Shield HTTP',normalCasts=5,capChargesManaAndTime=True,cancelUnchanged=True,roundTripAreas=[0,1,0],expiredLayers=expired,expiryMovementSteps=steps+1,recastAfterExpiry=True)))
