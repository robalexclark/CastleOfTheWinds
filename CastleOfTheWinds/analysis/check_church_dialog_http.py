"""Exercise the Episode I temple modal through the public HTTP API."""
import json
import os
from pathlib import Path
import time
import urllib.error
import urllib.request

import check_public_save_restart as public


def expect_conflict(url, body=None, status=409):
    data = None if body is None else json.dumps(body).encode()
    request = urllib.request.Request(url, data=data,
        headers={'Content-Type': 'application/json'} if data is not None else {})
    try:
        urllib.request.urlopen(request, timeout=10)
    except urllib.error.HTTPError as error:
        if error.code == status:
            return
        raise AssertionError(f'{url} returned HTTP {error.code}, expected {status}') from error
    raise AssertionError(f'{url} unexpectedly succeeded while the temple modal was open')


process, base = public.start_server()
try:
    game = public.request(base, '/api/games', {
        'attributes': [72, 45, 72, 41], 'female': False, 'startingSpell': 4})
    prefix = '/api/games/' + game['id']
    state = game['state']
    for _ in range(4):
        state = public.request(base, prefix + '/move', {'action': 5})
    state = public.request(base, prefix + '/move', {'action': 5})
    assert state['church']['name'] == 'Temple of Odin'
    assert any(service['id'] == 0xd2 and service['enabled'] and service['price'] == 1000
               for service in state['church']['services'])

    expect_conflict(base + prefix + '/save')
    expect_conflict(base + prefix + '/move', {'action': 5})
    assert public.request(base, prefix)['state'] == state

    state = public.request(base, prefix + '/church/service', {'id': 0xd2})
    assert state['church'] is not None and state['wallet'] == game['state']['wallet'] - 1000
    state = public.request(base, prefix + '/church/close', {})
    assert state['church'] is None

    save = public.request(base, prefix + '/save', binary_response=True)
    loaded = public.request(base, '/api/games/load', save, 'application/octet-stream')
    restored = public.request(base, '/api/games/' + loaded['id'])['state']
    assert restored['church'] is None and restored['wallet'] == state['wallet']
    assert restored['area'] == state['area'] and restored['bag'] == state['bag']
    confirmation_component=Path(os.environ['COTW_PREPARED_ENDING_SAVE_PATH']).with_name('temple-confirmation.sav')
    confirmation_game=public.request(base,'/api/games/load',confirmation_component.read_bytes(),'application/octet-stream')
    confirmation_prefix='/api/games/'+confirmation_game['id']
    state=public.request(base,confirmation_prefix+'/move',{'action':5})
    funds=state['wallet']+state['bank']; initial_clock=state['clock']
    state=public.request(base,confirmation_prefix+'/church/service',{'id':0xd4})
    assert state['church']['confirmation']['serviceId']==0xd4 and state['church']['confirmation']['text']
    for endpoint,body,status in (('/church/close',{},400),('/church/service',{'id':0xd4},400),('/church/service/confirm',{},400),('/save',None,409)):
        expect_conflict(base+confirmation_prefix+endpoint,body,status)
        assert public.request(base,confirmation_prefix)['state']==state
    state=public.request(base,confirmation_prefix+'/church/service/confirm',{'proceed':False})
    assert state['church']['confirmation'] is None and state['wallet']+state['bank']==funds and state['clock']==initial_clock
    state=public.request(base,confirmation_prefix+'/church/service',{'id':0xd4})
    state=public.request(base,confirmation_prefix+'/church/service/confirm',{'proceed':True})
    assert state['church']['confirmation'] is None and state['wallet']+state['bank']==funds-3000 and state['clock']==initial_clock
    assert not next(service for service in state['church']['services'] if service['id']==0xd4)['enabled']
    expect_conflict(base+confirmation_prefix+'/church/service/confirm',{'proceed':True},400)
    public.request(base,confirmation_prefix+'/church/close',{})
    confirmation_save=public.request(base,confirmation_prefix+'/save',binary_response=True)
    restored_confirmation=public.request(base,'/api/games/load',confirmation_save,'application/octet-stream')['state']
    assert restored_confirmation['church'] is None and restored_confirmation['wallet']+restored_confirmation['bank']==funds-3000
    print('PASS prepared public Temple temporary attribute restoration: pending, No, Yes, atomic guards, one payment and save/load.')
    # Prepared component emitted by the existing managed Temple self-test, never campaign evidence.
    component=Path(os.environ['COTW_PREPARED_ENDING_SAVE_PATH']).with_name('temple-healing.sav')
    prepared=public.request(base,'/api/games/load',component.read_bytes(),'application/octet-stream')
    healing_prefix='/api/games/'+prepared['id']
    initial=prepared['state']
    before_entry=public.request(base,'/__dev/games/'+prepared['id']+'/step-state')
    state=public.request(base,healing_prefix+'/move',{'action':5})
    assert state['church'] is not None and state['clock']==initial['clock']
    after_entry=state
    funds=state['wallet']+state['bank']; health=state['health']
    state=public.request(base,healing_prefix+'/church/service',{'id':0xcc})
    after_service=state
    assert state['casting']['phase']=='animation' and state['church'] is not None
    assert state['wallet']+state['bank']==funds-500 and state['clock']==initial['clock']
    for endpoint,body,status in (('/church/close',{},400),('/church/service',{'id':0xcc},400),('/save',None,409)):
        expect_conflict(base+healing_prefix+endpoint,body,status)
        assert public.request(base,healing_prefix)['state']==state
    for _ in range(512):
        frame=state.get('casting')
        if not frame:break
        assert frame['phase']=='animation'
        time.sleep(1/60)
        state=public.request(base,healing_prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
        assert state['church'] is not None and state['clock']==initial['clock']
    else:raise AssertionError('Temple paid healing did not finish within512 rendered frames')
    assert state['health']>health and state['wallet']+state['bank']==funds-500
    after_animation=state
    state=public.request(base,healing_prefix+'/church/close',{})
    after_close=public.request(base,'/__dev/games/'+prepared['id']+'/step-state')
    component.with_name('temple-healing-public-proof.json').write_text(json.dumps({
        'classification':'prepared-public-component-not-campaign','beforeEntryDev':before_entry,
        'afterCloseDev':after_close,'initial':initial,'afterEntry':after_entry,
        'afterService':after_service,'afterAnimation':after_animation,'completed':state},indent=2))
    assert state['church'] is None and state['casting'] is None
    assert (state['x'],state['y'])==(initial['x'],initial['y']) and state['clock']>initial['clock']
    healed_save=public.request(base,healing_prefix+'/save',binary_response=True)
    healed=public.request(base,'/api/games/load',healed_save,'application/octet-stream')['state']
    assert healed['health']==state['health'] and healed['wallet']==state['wallet']
    print('PASS prepared public Temple paid healing: rendered frames, pending guards, deferred close and save/load.')
    print('PASS public temple flow: modal input/save guards, paid Rune service, close, and save/load.')
finally:
    public.stop_server(process)
