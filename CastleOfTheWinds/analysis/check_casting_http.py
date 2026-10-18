"""Real HTTP healing modal/animation lifecycle, retries, resume and action isolation."""
import contextlib,io,runpy,time,uuid,re,json
from pathlib import Path
with contextlib.redirect_stdout(io.StringIO()):env=runpy.run_path(str(Path(__file__).with_name('check_opening_http.py')))
request=env['request']
created=request('/api/games',{'attributes':[45]*4,'female':False,'startingSpell':0});prefix='/api/games/'+created['id'];initial=created['state']
assert initial['spells'][0]['canCast'] and initial['casting'] is None
for body in ({},{'index':None},{'index':-1},{'index':36},{'index':1}):request(prefix+'/spells/cast',body,400)
assert request(prefix)['state']==initial
for route,body in [('/spells/cast',{'index':0}),('/spells/confirm',{'castId':str(uuid.uuid4()),'proceed':False}),('/spells/frame',{'castId':str(uuid.uuid4()),'sequence':0})]:request('/api/games/'+str(uuid.uuid4())+route,body,404)
started=request(prefix+'/spells/cast',{'index':0});frame=started['casting'];assert frame['phase']=='animation' and frame['sequence']==0 and len(frame['points'])==100
assert started['mana']==initial['mana']-1 and started['clock']==initial['clock'] and started['health']==initial['health'] and not started['spells'][0]['canCast']
for point in frame['points']:assert frame['x']*32<=point['x']<frame['x']*32+32 and frame['y']*32<=point['y']<frame['y']*32+32 and re.fullmatch(r'#[0-9a-f]{6}',point['color'])
for route,body in [('/move',{'action':1}),('/items/get',{}),('/equipment/equip',{'handle':1}),('/equipment/unequip',{'slot':0}),('/merchant/buy',{'handle':1}),('/merchant/sell',{'handle':1}),('/merchant/close',{}),('/spells/cast',{'index':0})]:
 request(prefix+route,body,409);assert request(prefix)['state']==started
for body in ({},{'castId':frame['id']},{'castId':frame['id'],'sequence':-1},{'castId':frame['id'],'sequence':3},{'castId':str(uuid.uuid4()),'sequence':0}):request(prefix+'/spells/frame',body,400)
request(prefix+'/spells/confirm',{'castId':frame['id'],'proceed':True},400)
next_state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':0})
assert request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':0})==next_state
assert request(prefix)['state']==next_state
if next_state['casting']:
 time.sleep(1.05);last=next_state['casting'];finished=request(prefix+'/spells/frame',{'castId':last['id'],'sequence':last['sequence']})
 assert request(prefix+'/spells/frame',{'castId':last['id'],'sequence':last['sequence']})==finished
else:finished=next_state
assert finished['casting'] is None and finished['clock']==initial['clock']+50 and finished['mana']==initial['mana']-1 and finished['health']==finished['maximumHealth']
assert finished['message'].endswith('You feel healthier!') and finished['spells'][0]['canCast'] and finished['bag']==initial['bag'] and finished['equipment']==initial['equipment']
casts=1
while finished['mana']>0:
 started=request(prefix+'/spells/cast',{'index':0});frame=started['casting'];assert frame and frame['phase']=='animation';time.sleep(1.02)
 finished=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']});casts+=1;assert casts<20
assert finished['mana']==0
prompt=request(prefix+'/spells/cast',{'index':0});pending=prompt['casting'];assert pending['phase']=='confirmation' and pending['title'] and pending['text'] and not pending['points']
assert all(prompt[key]==finished[key] for key in ('mana','health','clock','calendar','attributes','bag','equipment'))
assert request(prefix)['state']==prompt
for route,body in [('/move',{'action':1}),('/items/get',{}),('/spells/cast',{'index':0})]:request(prefix+route,body,409);assert request(prefix)['state']==prompt
for body in ({},{'castId':pending['id']},{'castId':str(uuid.uuid4()),'proceed':False}):request(prefix+'/spells/confirm',body,400)
canceled=request(prefix+'/spells/confirm',{'castId':pending['id'],'proceed':False});assert canceled==finished
prompt=request(prefix+'/spells/cast',{'index':0});accepted=request(prefix+'/spells/confirm',{'castId':prompt['casting']['id'],'proceed':True});assert accepted['mana']==-1
if accepted['casting']:
 time.sleep(1.02);frame=accepted['casting'];accepted=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
assert accepted['casting'] is None and accepted['clock']==finished['clock']+50
print(json.dumps(dict(result='PASS casting HTTP',normalCasts=casts,animationPointsPerBatch=100,overdrawConfirmed=True,cancelUnchanged=True,frameRetriesUnchanged=True,resumeSnapshot=True,finalHealth=accepted['health'],deathReason=accepted['deathReason'])))
