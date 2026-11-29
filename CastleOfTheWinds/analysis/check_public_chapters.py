"""Check bounded Episode I public chapters without claiming a completed campaign.

The prepared ending save is produced by the managed all suite. This check uses
public HTTP commands. Some bounded comparisons prepare native-format save fields
in memory; no campaign save or fixture is rewritten.
"""

import argparse
import ast
import base64
import gzip
import hashlib
import json
import os
import struct
import subprocess
import time
import tempfile
import uuid
from collections import deque
import urllib.error
from pathlib import Path

from check_public_save_restart import ROOT, DLL, cache_levels, open_ending_flow, request, start_server, stop_server


def regeneration_keys(base):
    """Compare original stair-key translation and public HTTP away from stairs."""
    from turn_driver import step
    for action in (9, 10):
        game = request(base, '/api/games', dict(attributes=[45] * 4, female=False, startingSpell=0, difficulty=0))
        prefix = '/api/games/' + game['id']
        before = request(base, '/__dev/games/' + game['id'] + '/step-state')['state']
        native = step(dict(operation='queued-movement', state=before,
            input=dict(action=action, regenerate=True, localDateTime='1993-08-07T14:22:09+00:00')))
        public = request(base, prefix + '/move', dict(action=action, regenerate=True))
        after = request(base, '/__dev/games/' + game['id'] + '/step-state')['state']
        assert bytes.fromhex(after['data'])[:0x6000] == bytes.fromhex(native['state']['data'])[:0x6000]
        assert after['records'] == native['state']['records'] and after['nextHandle'] == native['state']['nextHandle']
        assert public['message'].splitlines() == native['messages'] and not native['randomDraws']
        for invalid in (dict(action=1, regenerate=True),
                        dict(action=action, regenerate=True, clientX=0, clientY=0)):
            try: request(base, prefix + '/move', invalid)
            except RuntimeError as error: assert 'HTTP 400' in str(error)
            else: raise AssertionError('Regeneration accepted an invalid move')
            assert request(base, '/__dev/games/' + game['id'] + '/step-state')['state'] == after
    from campaign_route_rules import AnimationClockState
    with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
        state = json.load(stream)['state']
    data = bytearray.fromhex(state['data'])
    struct.pack_into('<H', data, 0x486, 0); struct.pack_into('<I', data, 0x3cfa, 1)
    metadata = 0x3d92 + 16 * 36 + 3 * 4
    data[metadata + 2:metadata + 4] = bytes((6, 0))
    prepare = dict(operation='scene', state=dict(state, data=data.hex()), input=dict(exportSave=True))
    completed = subprocess.run(['dotnet', str(DLL), '--turn-driver'], cwd=ROOT, input=json.dumps(prepare) + '\n',
                               text=True, capture_output=True, check=True)
    save = base64.b64decode(json.loads(completed.stdout)['save'], validate=True)
    loaded = request(base, '/api/games/load', save, 'application/octet-stream')
    assert loaded['state']['area'] == 16
    game = loaded['id']; prefix = '/api/games/' + game
    def probe():
        exported = request(base, '/__dev/games/' + game + '/step-state')
        return AnimationClockState(exported['state'], exported['animationClockTrace'], game, exported['paintHost'])
    before = probe()
    moved = request(base, prefix + '/move', dict(action=10, regenerate=True))
    assert moved['area'] == 6
    after = probe()
    comparison = public_step_comparator()['_compare_public_step']('queued-movement',
        dict(action=10, publicInput=True, regenerate=True), before, expected_state=after,
        expected_messages=moved['message'].splitlines())
    saved = request(base, prefix + '/save', binary_response=True)
    process, fresh = start_server()
    try:
        restored = request(fresh, '/api/games/load', saved, 'application/octet-stream')
        for field in ('area', 'clock', 'health', 'mana', 'level', 'x', 'y', 'bag', 'equipment'):
            assert restored['state'][field] == moved[field], field
        saved_again = request(fresh, '/api/games/' + restored['id'] + '/save', binary_response=True)
        assert cache_levels(saved) == cache_levels(saved_again)
    finally:
        stop_server(process)
    return dict(nativeTranslatorMatched=True, invalidActionAtomic=True, preparedHttpTransition=True,
                nativeManagedPublic=comparison['status'], orderedRngDraws=comparison['randomDraws'],
                freshProcessSaveLoad=True, campaignComplete=False)


def starting_spell_shortcuts(base):
    """Native10a8:1e5c count/slots, including a new-process save load."""
    def check(address,game,choice):
        data=bytes.fromhex(request(address,'/__dev/games/'+game+'/step-state')['state']['data'])
        assert struct.unpack_from('<HH',data,0x81a)==(1,choice)
        assert struct.unpack_from('<9H',data,0x81e)==(65535,)*9
    from turn_driver import step
    context=dict(parent=dict(handle=0x7400,clientRect=[0,0,432,448],
        windowRect=[0,0,432,448],clientOrigin=[0,0]),windows=[])
    saves=[]
    for choice in range(6):
        native=step(dict(operation='construct-fixed-state',inventoryWindowContext=context,
            input=dict(attributes=[45]*4,difficulty=0,seed=0,area=0,entry=0,
                localDateTime='1993-08-07T14:22:09+00:00',startupInventory=True,startingSpell=choice,activateInput=True)))
        created=request(base,'/api/games',dict(attributes=[45]*4,female=False,startingSpell=choice,difficulty=0))
        assert created['state']['message']=='\r\n'.join(native['messages'])
        check(base,created['id'],choice)
        saves.append(request(base,'/api/games/'+created['id']+'/save',binary_response=True))
    process,fresh=start_server()
    try:
        with tempfile.TemporaryDirectory(prefix='cotw-starting-shortcuts-') as directory:
            for choice,stream in enumerate(saves):
                path=Path(directory)/f'starting-{choice}.sav';path.write_bytes(stream)
                loaded=request(fresh,'/api/games/load',path.read_bytes(),'application/octet-stream')
                check(fresh,loaded['id'],choice)
    finally:stop_server(process)
    return dict(startingChoices=6,shortcutCount=1,freshProcessDiskLoad=True,campaignComplete=False)


def story_owned_experience(base, save):
    import campaign_route_rules as rules
    compare = public_step_comparator()['_compare_public_step']
    loaded = request(base, '/api/games/load', save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    def probe():
        exported = request(base, '/__dev/games/' + loaded['id'] + '/step-state')
        return rules.AnimationClockState(exported['state'], exported['animationClockTrace'], loaded['id'], exported['paintHost'])
    before = probe()
    pending = request(base, prefix + '/items/use', {'selectionIndex': 7})
    assert pending['spellChoice'] is not None and pending['storyWindows'] and not pending['storyMainEnabled']
    windows = pending['storyWindows']
    try:
        request(base, prefix + '/story/text/close', {'windowId': windows[0]['id'], 'done': True})
    except RuntimeError as error:
        assert 'HTTP 409:' in str(error)
    else:
        raise AssertionError('Story text bypassed its pending spell-choice modal')
    choice = pending['spellChoice']['choices'][0]['index']
    completed = request(base, prefix + '/spells/learn', {'index': choice})
    assert completed['spellChoice'] is None and completed['storyWindows'] == windows and not completed['storyMainEnabled']
    compare('item-use-command', dict(selectionIndex=7, spellChoices=[choice]), before,
            expected_state=probe(), expected_messages=completed['message'].splitlines())
    return {'choiceWithoutTextClosure': True, 'textOwnerPreserved': True,
            'nativeGameplayContinuationMatched': True, 'fullWindowHostVerified': False, 'campaignComplete': False}


def story_descriptor_modal(base, save, effect):
    loaded=request(base,'/api/games/load',save,'application/octet-stream')
    prefix='/api/games/'+loaded['id'];clock=loaded['state']['clock']
    pending=request(base,prefix+'/items/use',{'selectionIndex':7})
    windows=pending['storyWindows']
    assert len(windows)==1 and windows[0]['page']==12 and windows[0]['remaining']==3
    assert pending['clock']==clock and not pending['storyMainEnabled']
    frozen=request(base,prefix)['state']
    for endpoint,body in (('/save',None),('/move',{'action':40}),
            ('/story/text/close',{'windowId':windows[0]['id'],'done':True})):
        try:request(base,prefix+endpoint,body)
        except RuntimeError as error:assert 'HTTP 409:' in str(error),(endpoint,str(error))
        else:raise AssertionError('Pending descriptor modal admitted '+endpoint)
        assert request(base,prefix)['state']==frozen
    if effect==103:
        finished=request(base,prefix+'/spells/learn',{'index':pending['spellChoice']['choices'][0]['index']})
    else:
        route='identify' if effect==10 else 'remove-curse'
        finished=request(base,prefix+'/spells/'+route,{'castId':pending['casting']['id'],'handle':None})
    assert finished['spellChoice'] is None and finished['casting'] is None
    assert finished['clock']==clock+50 and not finished['storyMainEnabled']
    assert len(finished['storyWindows'])==2 and finished['storyWindows'][0]==windows[0]
    assert all(text['page']==12 and text['remaining']==3 for text in finished['storyWindows'])
    return {'effect':effect,'textBeforeModal':True,'ownerRetained':True,'laterDescriptorResumedOnce':True,'callerTime':50,'campaignComplete':False}


def campaign_story_windows(base, save):
    loaded = request(base, '/api/games/load', save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    state = request(base, prefix + '/items/use', {'selectionIndex': 7})
    windows = state['storyWindows']
    assert len(windows) == 2 and all(text['page'] == 12 and text['remaining'] == 3 for text in windows)
    assert not state['storyMainEnabled']
    state = request(base, prefix + '/story/text/close', {'windowId': windows[0]['id'], 'done': True})
    assert state['storyMainEnabled'] and len(state['storyWindows']) == 1
    state = request(base, prefix + '/story/text/next', {'windowId': windows[1]['id']})
    assert state['storyWindows'][0]['page'] == 13 and state['storyWindows'][0]['remaining'] == 2
    clock = state['clock']
    state = request(base, prefix + '/move', {'action': 40})
    assert state['clock'] == clock + 50 and state['storyWindows'][0]['id'] == windows[1]['id']
    request(base, prefix + '/save', binary_response=True)
    state = request(base, prefix + '/items/use', {'selectionIndex': 7})
    ending = next(text for text in state['storyWindows'] if text['page'] == 15)
    state = request(base, prefix + '/story/text/close', {'windowId': ending['id'], 'done': True})
    assert state['ending']['phase'] == 'save' and any(text['id'] == windows[1]['id'] for text in state['storyWindows'])
    stream = request(base, prefix + '/save', binary_response=True)
    state = request(base, prefix + '/story/ending', {'result': 1})
    assert state['deathReason'] == 'A Total Winner' and any(text['id'] == windows[1]['id'] for text in state['storyWindows'])
    return {'nativeUseProducedIndependentWindows': True, 'escapeDiscardedRemainingPages': True,
            'mainInputAndSaveWithSibling': True, 'endingWithSurvivingSibling': True,
            'saveBytes': len(stream), 'saveSha256': hashlib.sha256(stream).hexdigest(), 'campaignComplete': False}


def review_story(base, save):
    loaded = request(base, '/api/games/load', save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    state = request(base, prefix + '/story/review', {})
    assert state['storyReview']['selectedIndex'] is None
    assert [entry['page'] for entry in state['storyReview']['entries']] == [3, 4, 15]
    assert not request(base, prefix + '/story/review/view', {})['storyReview']['texts']
    for path, body in (('/move', {'action': 40}), ('/save', None)):
        try:
            request(base, prefix + path, body)
        except RuntimeError as error:
            assert 'HTTP 409:' in str(error)
        else:
            raise AssertionError('Review admitted ' + path)
    request(base, prefix + '/story/review/select', {'index': 0})
    first = request(base, prefix + '/story/review/view', {})['storyReview']['texts'][0]
    state = request(base, prefix + '/story/review/view', {})
    assert len(state['storyReview']['texts']) == 2
    state = request(base, prefix + '/story/review/text/next', {'windowId': first['id']})
    assert [(text['page'], text['remaining']) for text in state['storyReview']['texts']] == [(4, 1), (3, 2)]
    request(base, prefix + '/story/review/text/close', {'windowId': first['id'], 'done': True})
    request(base, prefix + '/story/review/select', {'index': 1})
    zero = request(base, prefix + '/story/review/view', {})['storyReview']['texts'][-1]
    state = request(base, prefix + '/story/review/text/next', {'windowId': zero['id']})
    assert state['storyReview']['texts'][-1]['remaining'] == 65535
    request(base, prefix + '/story/review/select', {'index': 2})
    request(base, prefix + '/story/review/view', {})
    state = request(base, prefix + '/story/review/close', {})
    assert state['storyReview'] is None and state['ending']['phase'] == 'save'
    stream = request(base, prefix + '/save', binary_response=True)
    state = request(base, prefix + '/story/ending', {'result': 1})
    assert state['deathReason'] == 'A Total Winner'
    return {'independentWindows': True, 'zeroCountWrap': True, 'ownerCloseEnding': True,
            'saveBytes': len(stream), 'saveSha256': hashlib.sha256(stream).hexdigest(),
            'campaignComplete': False}


def gameplay_options(base):
    created = request(base, '/api/games', {
        'attributes': [45, 45, 45, 45], 'female': False,
        'difficulty': 0, 'startingSpell': 0,
    })
    prefix = '/api/games/' + created['id']
    opened = request(base, prefix + '/options', {})
    checks = opened['gameplayOptions']['checks']
    assert len(checks) == 7
    try:
        request(base, prefix + '/move', {'action': 40})
    except RuntimeError as error:
        assert 'HTTP 409:' in str(error)
    else:
        raise AssertionError('Options dialog admitted movement')
    checks[1] = not checks[1]
    checks[6] = not checks[6]
    finished = request(base, prefix + '/options/resolve', {'checks': checks})
    assert finished['gameplayOptions'] is None and finished['clock'] == opened['clock']
    stream = request(base, prefix + '/save', binary_response=True)
    loaded = request(base, '/api/games/load', stream, 'application/octet-stream')
    restored = request(base, '/api/games/' + loaded['id'] + '/options', {})
    assert restored['gameplayOptions']['checks'][1] == checks[1]
    request(base, '/api/games/' + loaded['id'] + '/options/resolve', {'checks': restored['gameplayOptions']['checks']})
    return {'runOptionSaveReloaded': True, 'dialogSpendsTime': False, 'liveLoadContext': live_load_context(base)}



def live_load_context(base):
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    created=request(base,'/api/games',dict(attributes=[45]*4,female=False,difficulty=0,startingSpell=4))
    game=created['id'];prefix='/api/games/'+game
    def probe(game_id=game):
        exported=request(base,'/__dev/games/'+game_id+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],game_id,exported['paintHost'])
    initial=probe();saved_random=bytes.fromhex(initial['data'])[0x4eb2:0x4eb6]
    stream=request(base,prefix+'/save',binary_response=True)
    checks=request(base,prefix+'/options',{})['gameplayOptions']['checks']
    saved_run=checks[1];checks=[not value for value in checks];checks[0]=True;checks[4]=False
    request(base,prefix+'/options/resolve',dict(checks=checks))
    before=probe();cast=request(base,prefix+'/spells/cast',dict(index=4))
    assert cast['casting'] is None and not cast['deathReason']
    source=probe()
    compare('spell-phase-door',dict(index=4),before,expected_state=source,expected_messages=cast['message'].splitlines())
    source_data=bytes.fromhex(source['data']);current_random=source_data[0x4eb2:0x4eb6]
    assert current_random!=saved_random,'RNG regression needs a real public command that advances the stream'
    endpoint='/api/games/load?currentGameId='+game
    for url,body,status in ((endpoint,b'bad',400),('/api/games/load?currentGameId=bad',stream,400),
            ('/api/games/load?currentGameId=00000000-0000-0000-0000-000000000000',stream,404)):
        try:request(base,url,body,'application/octet-stream')
        except RuntimeError as error:assert 'HTTP '+str(status)+':' in str(error),(url,error)
        else:raise AssertionError('Invalid load context/file was accepted')
        assert probe()==source,'Failed Load mutated the old game'
    loaded=request(base,endpoint,stream,'application/octet-stream')
    after=probe(loaded['id']);actual=bytes.fromhex(after['data'])
    expected=checks[:];expected[1]=saved_run
    options=request(base,'/api/games/'+loaded['id']+'/options',{})['gameplayOptions']['checks']
    assert options==expected
    request(base,'/api/games/'+loaded['id']+'/options/resolve',dict(checks=options))
    assert actual[0x4eb2:0x4eb6]==current_random
    assert actual[0x412c:0x4130]==source_data[0x412c:0x4130]
    assert actual[0x495e:0x4960]==source_data[0x495e:0x4960] and actual[0x4d68:0x4d6a]==source_data[0x4d68:0x4d6a]
    assert loaded['state']['area']==created['state']['area'] and loaded['state']['x']==created['state']['x'] and loaded['state']['y']==created['state']['y']
    assert probe()==source,'Successful Load mutated the old game'
    fresh=request(base,'/api/games/load',stream,'application/octet-stream')
    assert bytes.fromhex(probe(fresh['id'])['data'])[0x4eb2:0x4eb6]==saved_random
    return dict(liveOptionsPreserved=True,savedRunWins=True,exactClientPreserved=True,liveRngRetained=True,
        freshContextSavedRngRestored=True,sourceAtomic=True,nativePhaseDoorMatched=True,preparedCampaign=False)


def live_casting_duration_restart():
    from turn_driver import step
    outcomes=[]
    for difficulty,duration in enumerate((0,100,101,65535)):
        process,base=start_server()
        try:
            created=request(base,'/api/games',{'attributes':[45]*4,'female':False,'difficulty':difficulty,'startingSpell':0})
            saved=bytearray(request(base,'/api/games/'+created['id']+'/save',binary_response=True))
            # Native01fe writes spell table063a after128+128+80+64+6+24 bytes.
            struct.pack_into('<H',saved,430+6,duration)
            loaded=request(base,'/api/games/load',bytes(saved),'application/octet-stream');prefix='/api/games/'+loaded['id']
            options=request(base,prefix+'/options',{})['gameplayOptions']['checks'];options[4]=False
            request(base,prefix+'/options/resolve',{'checks':options})
            initial=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
            cast=request(base,prefix+'/spells/cast',{'index':0})
            assert cast['casting'] is None
            actual=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
            native=step({'operation':'spell-immediate','state':initial,'input':{'index':0}})
            assert bytes.fromhex(actual['data'])[:0x6000]==bytes.fromhex(native['state']['data'])[:0x6000]
            assert actual['records']==native['state']['records'] and actual['nextHandle']==native['state']['nextHandle']
            assert cast['message'].splitlines()==native['messages'] and native['randomDraws']==[]
            stream=request(base,prefix+'/save',binary_response=True)
            with tempfile.TemporaryDirectory(prefix='cotw-duration-restart-') as directory:
                path=Path(directory)/'character.sav';path.write_bytes(stream)
                stop_server(process);process=None;process,base=start_server()
                resumed=request(base,'/api/games/load',path.read_bytes(),'application/octet-stream')
                state=request(base,'/__dev/games/'+resumed['id']+'/step-state')['state'];data=bytes.fromhex(state['data'])
                assert struct.unpack_from('<H',data,0x640)[0]==duration
                assert resumed['state']['clock']==cast['clock'] and resumed['state']['health']==cast['health']
            outcomes.append({'difficulty':difficulty,'durationWord':duration,'nativeStateMatched':True,'freshProcessPreserved':True})
        finally:
            if process is not None:stop_server(process)
    return {'profiles':outcomes,'campaignComplete':False}


def spell_menu_restart():
    from turn_driver import step
    outcomes=[]
    for difficulty in range(4):
        process,base=start_server()
        try:
            created=request(base,'/api/games',{'attributes':[45]*4,'female':False,'difficulty':difficulty,'startingSpell':0})
            prefix='/api/games/'+created['id']
            initial=request(base,'/__dev/games/'+created['id']+'/step-state')['state']
            opened=request(base,prefix+'/spells/menu',{})
            view=opened['spellMenu'];assert len(view['slots'])==10 and view['choices']
            spell=view['choices'][0]['index']
            for endpoint,body,status in (('/move',{'action':40},409),('/save',None,409),('/character',{},409),
                    ('/spells/menu/assign',{'slot':'bad','spellIndex':None},400),
                    ('/spells/menu/assign',{'slot':10,'spellIndex':None},400),
                    ('/spells/menu/assign',{'slot':0,'spellIndex':32},400)):
                try:request(base,prefix+endpoint,body)
                except RuntimeError as error:assert 'HTTP '+str(status)+':' in str(error),(endpoint,str(error))
                else:raise AssertionError('Spell menu admitted invalid/pending '+endpoint)
                assert request(base,'/__dev/games/'+created['id']+'/step-state')['state']==initial
            for slot,value in ((9,spell),(0,None),(4,spell),(5,spell)):
                request(base,prefix+'/spells/menu/assign',{'slot':slot,'spellIndex':value})
            final=request(base,prefix+'/spells/menu/close',{})
            assert final['spellMenu'] is None and final['spellShortcuts'][9]==spell and final['spellShortcuts'][0]==-1
            assert final['spellShortcuts'][4:6]==[spell,spell] and final['clock']==opened['clock']
            choice=1+[row['index'] for row in view['choices']].index(spell)
            native=step({'operation':'spell-menu-command','state':initial,'input':{'assignments':[{'slot':9,'choice':choice},{'slot':0,'choice':0},{'slot':4,'choice':choice},{'slot':5,'choice':choice}],'close':True}})
            actual=request(base,'/__dev/games/'+created['id']+'/step-state')['state']
            assert bytes.fromhex(actual['data'])[:0x6000]==bytes.fromhex(native['state']['data'])[:0x6000]
            assert actual['records']==native['state']['records'] and actual['nextHandle']==native['state']['nextHandle']
            assert native['randomDraws']==[]
            saved=request(base,prefix+'/save',binary_response=True)
            with tempfile.TemporaryDirectory(prefix='cotw-spell-menu-restart-') as directory:
                path=Path(directory)/'character.sav';path.write_bytes(saved)
                stop_server(process);process=None
                process,base=start_server()
                restored=request(base,'/api/games/load',path.read_bytes(),content_type='application/octet-stream')
                restored_data=bytes.fromhex(request(base,'/__dev/games/'+restored['id']+'/step-state')['state']['data'])
                assert struct.unpack_from('<H',restored_data,0x81a)[0]==10
                assert restored['state']['spellShortcuts']==final['spellShortcuts']
                reopened=request(base,'/api/games/'+restored['id']+'/spells/menu',{})
                assert reopened['spellMenu']['slotTexts']==request_spell_slot_texts(view,spell)
            outcomes.append({'difficulty':difficulty,'saveBytes':len(saved),'shortcutsPreserved':True})
        finally:
            if process is not None:stop_server(process)
    return {'profiles':outcomes,'campaignComplete':False}


def request_spell_slot_texts(view,spell):
    texts=list(view['slotTexts']);name=next(row['name'] for row in view['choices'] if row['index']==spell)
    for slot in (4,5,9):texts[slot]='Alt '+str(slot)+': '+name
    texts[0]='Alt 0: '+view['noneText']
    return texts


def character_details_restart():
    from turn_driver import step
    outcomes=[]
    for difficulty,text in enumerate(('Traveller','Frédéric','', 'N'*100)):
        process,base=start_server()
        try:
            created=request(base,'/api/games',{'attributes':[45,45,45,45],'female':bool(difficulty&1),'difficulty':difficulty,'startingSpell':0})
            prefix='/api/games/'+created['id']
            initial=request(base,'/__dev/games/'+created['id']+'/step-state')['state']
            opened=request(base,prefix+'/character',{})
            view=opened['characterDetails'];assert view and len(view['fields'])==11 and len(view['attributes'])==4
            for image in (view['avatarResourceIndex'],view['difficultyResourceIndex']):
                assert request(base,'/api/1/resource/'+str(image),binary_response=True).startswith(bytes((0,0,1,0)))
            frozen=request(base,prefix)['state']
            for endpoint,body,status in (('/move',{'action':40},409),('/save',None,409),('/options',{},409),
                    ('/character/resolve',{},400),('/character/resolve',{'text':12},400),('/character/resolve',{'text':'\u20ac'},400)):
                try:request(base,prefix+endpoint,body)
                except RuntimeError as error:assert 'HTTP '+str(status)+':' in str(error),(endpoint,str(error))
                else:raise AssertionError('Character dialog admitted invalid/pending '+endpoint)
                assert request(base,prefix)['state']==frozen
                assert request(base,'/__dev/games/'+created['id']+'/step-state')['state']==initial
            nested=request(base,prefix+'/character/attributes',{})
            assert nested['characterDetails']['descriptions'] is not None
            try:request(base,prefix+'/character/resolve',{'text':'Premature'})
            except RuntimeError as error:assert 'HTTP 409:' in str(error)
            else:raise AssertionError('Parent character dialog bypassed Attributes')
            request(base,prefix+'/character/attributes/close',{})
            cancelled=request(base,prefix+'/character/resolve',{'text':None})
            assert cancelled['characterDetails'] is None and cancelled['clock']==opened['clock']
            assert request(base,'/__dev/games/'+created['id']+'/step-state')['state']==initial
            request(base,prefix+'/character',{})
            completed=request(base,prefix+'/character/resolve',{'text':text})
            after=request(base,'/__dev/games/'+created['id']+'/step-state')['state']
            native=step(dict(operation='character-details-command',state=initial,input=dict(text=text,attributes=True)))
            assert native['oracleContract']['wholeNativeCommand']
            # Existing differential boundary: handle table/heap/SS scratch are represented by logical records, not raw backing bytes.
            left=bytes.fromhex(native['state']['data'])[:0x6000];right=bytes.fromhex(after['data'])[:0x6000]
            differences={index for index,(a,b) in enumerate(zip(left,right)) if a!=b}
            assert differences<=set(range(0x4d24,0x4d26)),differences
            assert native['state']['records']==after['records'] and native['state']['nextHandle']==after['nextHandle']
            assert native['randomDraws']==[] and completed['clock']==opened['clock']
            stream=request(base,prefix+'/save',binary_response=True)
            with tempfile.TemporaryDirectory(prefix='cotw-character-restart-') as directory:
                path=Path(directory)/'character.sav';path.write_bytes(stream)
                stop_server(process);process,base=start_server()
                loaded=request(base,'/api/games/load',path.read_bytes(),'application/octet-stream')
                restored=request(base,'/api/games/'+loaded['id']+'/character',{})['characterDetails']
                assert restored['name']==text[:79] and restored['fields']==view['fields']
            outcomes.append({'difficulty':difficulty,'nativeStateMatched':True,'modalInputAtomic':True,'nestedAttributes':True,
                'freshProcessNamePreserved':True,'saveBytes':len(stream),'campaignComplete':False})
        finally:stop_server(process)
    return outcomes


def name_object_restart():
    process, base = start_server()
    try:
        created = request(base, '/api/games', {
            'attributes': [45, 45, 45, 45], 'female': False,
            'difficulty': 0, 'startingSpell': 0,
        })
        prefix = '/api/games/' + created['id']
        gear = next(item for item in created['state']['equipment'] if item['canName'])
        opened = request(base, prefix + '/items/name', {'handle': gear['handle']})
        assert opened['nameObject']['defaultText'] == gear['name']
        for path, body in (('/move', {'action': 40}), ('/save', None)):
            try:
                request(base, prefix + path, body)
            except RuntimeError as error:
                assert "HTTP 409:" in str(error)
            else:
                raise AssertionError('Pending naming dialog admitted ' + path)
        cancelled = request(base, prefix + '/items/name/resolve', {'text': None})
        assert cancelled['nameObject'] is None
        request(base, prefix + '/items/name', {'handle': gear['handle']})
        named = request(base, prefix + '/items/name/resolve', {'text': '  Traveller  '})
        expected = next(item for item in named['equipment'] if item['handle'] == gear['handle'])['name']
        assert '  Traveller  ' in expected
        stream = request(base, prefix + '/save', binary_response=True)
        with tempfile.TemporaryDirectory(prefix='cotw-name-restart-') as directory:
            path = Path(directory) / 'name.sav'
            path.write_bytes(stream)
            stop_server(process)
            process, base = start_server()
            loaded = request(base, '/api/games/load', path.read_bytes(), 'application/octet-stream')
            assert any(item['name'] == expected for item in loaded['state']['equipment'])
        return {'freshProcessNamePreserved': True, 'saveBytes': len(stream)}
        return {'dialogCancelAndSaveBlocking': True, 'freshProcessCustomName': expected,
                'saveBytes': len(stream), 'saveSha256': hashlib.sha256(stream).hexdigest()}
    finally:
        stop_server(process)


def opening_to_town(base):
    created = request(base, '/api/games', {
        'attributes': [45, 45, 45, 45], 'female': False,
        'difficulty': 0, 'startingSpell': 0,
    })
    prefix = '/api/games/' + created['id']
    state = created['state']
    if state['area'] != 0:
        raise AssertionError(f'New character started in area{state["area"]}')
    waited = request(base, prefix + '/move', {'action': 40})
    if waited['clock'] - state['clock'] != 50 or (waited['x'], waited['y']) != (state['x'], state['y']):
        raise AssertionError('Native Wait must spend50 unscaled clock units without moving')
    state = waited
    for _ in range(32):
        state = request(base, prefix + '/move', {'action': 1})
        if state['deathReason']:
            raise AssertionError(f'Opening route ended in death: {state["deathReason"]}')
        if state['area'] == 1:
            break
    else:
        raise AssertionError('Public movement did not connect the opening area to town')

    town_save = request(base, prefix + '/save', binary_response=True)
    reloaded = request(base, '/api/games/load', town_save, 'application/octet-stream')
    restored = request(base, '/api/games/' + reloaded['id'])['state']
    for field in ('area', 'x', 'y', 'clock', 'level', 'health', 'mana', 'wallet', 'bank'):
        if restored[field] != state[field]:
            raise AssertionError(f'Town save/load changed {field}')
    # Native save/load may reallocate item handles; compare item identity by its
    # player-visible properties rather than its process-local allocation number.
    for field in ('bag', 'equipment'):
        before = [{key: value for key, value in item.items() if key != 'handle'} for item in state[field]]
        after = [{key: value for key, value in item.items() if key != 'handle'} for item in restored[field]]
        if after != before:
            raise AssertionError(f'Town save/load changed {field}')
    return {
        'newCharacterReachedTown': True,
        'townSaveReloaded': True,
        'townSaveBytes': len(town_save),
        'townSaveSha256': hashlib.sha256(town_save).hexdigest(),
    }



def fixed_area_round_trip():
    """One unchanged new character; no generated-floor tactics or prepared state."""
    process,base=start_server()
    visited=[]
    def move(action):
        state=request(base,prefix+'/move',{'action':action})
        if state['deathReason'] or state['story'] or state['spellChoice']:
            raise AssertionError(('Fixed-area smoke interrupted',state['area'],state['message']))
        if not visited or visited[-1]!=state['area']:visited.append(state['area'])
        return state
    def event_route(state,merchant):
        scene=request(base,prefix+'/scene')['scene']
        graphics=public_step_comparator()['graphics']
        objects={obj['index']:obj['state'] for obj in scene['objects']}
        origin=(state['x'],state['y']);previous={origin:None};queue=deque([origin]);found=None
        directions=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
        while queue and found is None:
            x,y=queue.popleft()
            for action,(dx,dy) in enumerate(directions,1):
                point=(x+dx,y+dy)
                if point in previous or not(0<=point[0]<scene['width'] and 0<=point[1]<scene['height']):continue
                cell=scene['cells'][point[1]*scene['width']+point[0]];terrain=cell['terrain']
                obj=objects.get(cell['objectIndex']);category=graphics[0x10f+terrain*4]
                target=obj is not None and (obj[5]>>2 in (3,4,15) if merchant else obj[5]>>2==7)
                if obj is not None and (not target or any(obj[:4])):continue
                definition=graphics[0x10e+terrain*4]
                if not(definition&128 or 103<=terrain<=118 and cell['objectIndex'] and definition&63):continue
                if category==11:continue
                previous[point]=((x,y),action)
                if target:found=point;break
                queue.append(point)
        if found is None:raise AssertionError('No fixed-area public route to '+('retail shop' if merchant else 'connection'))
        actions=[]
        while found!=origin:
            found,action=previous[found];actions.append(action)
        return reversed(actions)
    try:
        created=request(base,'/api/games',{'attributes':[45]*4,'female':False,'difficulty':0,'startingSpell':0})
        prefix='/api/games/'+created['id'];state=created['state'];visited.append(state['area'])
        for _ in range(17):state=move(1)
        assert (state['area'],state['x'],state['y'])==(1,10,39)
        # Original fixed town corridor; independent of generated-floor reachability.
        actions=[1]*32+[3,3,1]+[3]*6+[1]+[3]*4+[1,3,3]+[1]*4
        for action in actions:state=move(action)
        assert (state['area'],state['x'],state['y'])==(2,24,39)
        state=move(1);state=move(5)
        assert (state['area'],state['x'],state['y'])==(1,24,0)
        for action in event_route(state,False):state=move(action)
        assert state['area']==0
        for action in event_route(state,True):state=move(action)
        merchant=state['merchant'];assert merchant is not None
        item=next((item for item in merchant['stock'] if 0<item['price']<=state['wallet']),None)
        if item is None:raise AssertionError('Fixed-profile shop has no affordable item; no replacement profile permitted')
        wallet=state['wallet'];stock=len(merchant['stock'])
        quote=request(base,prefix+'/merchant/buy',{'handle':item['handle']})
        assert quote['purchase'] is not None
        state=request(base,prefix+'/merchant/buy/resolve',{'proceed':True})
        assert state['wallet']==wallet-item['price'] and len(state['merchant']['stock'])==stock-1
        assert any(entry['handle']==item['handle'] for entry in state['bag'])
        state=request(base,prefix+'/merchant/close',{})
        after_shop=[]
        for action in (40,42,59,80):
            state=request(base,prefix+'/move',{'action':action})
            assert state['merchant'] is None and not state['deathReason'] and not state['story']
            after_shop.append(action)
        stream=request(base,prefix+'/save',binary_response=True)
    finally:stop_server(process)
    with tempfile.TemporaryDirectory(prefix='cotw-fixed-area-restart-') as directory:
        path=Path(directory)/'round-trip.sav';path.write_bytes(stream)
        process,fresh_base=start_server()
        try:
            loaded=request(fresh_base,'/api/games/load',path.read_bytes(),'application/octet-stream')
            restored=loaded['state'];restored_prefix='/api/games/'+loaded['id']
            for field in ('area','x','y','level','clock','health','maximumHealth','mana','maximumMana','wallet','bank','story','spells'):
                assert restored[field]==state[field],field
            for field in ('bag','equipment'):
                normalize=lambda rows:[{k:v for k,v in row.items() if k!='handle'} for row in rows]
                assert normalize(restored[field])==normalize(state[field]),field
            from check_public_save_restart import require_inactive_caches_preserved,story_flags,effect
            roundtrip=request(fresh_base,restored_prefix+'/save',binary_response=True)
            cached=require_inactive_caches_preserved(stream,roundtrip,state['area'])
            assert story_flags(stream)==story_flags(roundtrip) and effect(stream)==effect(roundtrip)
        finally:stop_server(process)
    return dict(newCharacter=True,visitedAreas=visited,retailPurchase=True,ordinaryCommandsAfterShop=after_shop,diskSaveBytes=len(stream),
        diskSaveSha256=hashlib.sha256(stream).hexdigest(),originProcessStopped=True,freshProcessLoad=True,
        inactiveFloorsPreserved=cached,generatedDungeonCampaign=False)


def empty_player_expiry_restart(prepared_save):
    """A format edge composed by ApplicationSaveSelfTest, not a campaign save."""
    def queue(base,game):
        state=request(base,'/__dev/games/'+game+'/step-state')['state']
        data=bytes.fromhex(state['data']);handle=struct.unpack_from('<H',data,0x4ce6)[0]
        assert handle!=0
        record=bytes.fromhex(state['records'][str(handle)])
        assert len(record)==14 and struct.unpack_from('<HH',record)==(0,0)
        return record,data[0x4e1e:0x4e28]
    process,base=start_server()
    try:
        loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
        expected=loaded['state'];expected_queue=queue(base,loaded['id'])
        stream=request(base,'/api/games/'+loaded['id']+'/save',binary_response=True)
    finally:stop_server(process)
    with tempfile.TemporaryDirectory(prefix='cotw-empty-expiry-restart-') as directory:
        path=Path(directory)/'empty-expiry.sav';path.write_bytes(stream)
        process,base=start_server()
        try:
            loaded=request(base,'/api/games/load',path.read_bytes(),'application/octet-stream')
            assert queue(base,loaded['id'])==expected_queue
            for field in ('area','x','y','level','clock','health','mana','wallet','bank','spells'):
                assert loaded['state'][field]==expected[field],field
            second=request(base,'/api/games/'+loaded['id']+'/save',binary_response=True)
            reloaded=request(base,'/api/games/load',second,'application/octet-stream')
            assert queue(base,reloaded['id'])==expected_queue
        finally:stop_server(process)
    return dict(preparedComponent=True,allocatedEmptyPlayerExpiryPreserved=True,capacity=0,storageBytes=14,
                sourceProcessStopped=True,freshProcessLoad=True,repeatedSaveLoad=True,saveBytes=len(stream),
                saveSha256=hashlib.sha256(stream).hexdigest(),campaignComplete=False)


def bank_deposit(base, prepared_save):
    loaded = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    initial = loaded['state']
    scene = request(base, prefix + '/scene')['scene']
    bank = next(obj['position'] for obj in scene['objects'] if obj['state'][5] >> 2 == 2)
    delta = (bank['x'] - initial['x'], bank['y'] - initial['y'])
    directions = ((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
    action = directions.index(delta) + 1
    if initial['area'] != 7 or initial['wallet'] == 0:
        raise AssertionError('Composed bank component must have spendable funds at the original town bank')

    def rejected(path, body, status, expected):
        try:
            request(base, prefix + path, body)
        except RuntimeError as error:
            if f'HTTP {status}:' not in str(error):
                raise
        else:
            raise AssertionError('Pending bank dialog admitted ' + path)
        if request(base, prefix)['state'] != expected:
            raise AssertionError('Rejected bank command mutated its pending state')

    question = request(base, prefix + '/move', {'action': action})
    assert question['bankDeposit']['deposited'] is False
    assert question['clock'] == initial['clock'] and question['wallet'] == initial['wallet']
    assert 'deposit' in question['bankDeposit']['text'].lower()
    rejected('/save', None, 409, question)
    rejected('/move', {'action': 1}, 409, question)
    rejected('/spells/cast', {'index': 0}, 409, question)
    rejected('/bank/close', {}, 400, question)
    rejected('/bank/resolve', {}, 400, question)
    declined = request(base, prefix + '/bank/resolve', {'proceed': False})
    assert declined['bankDeposit'] is None
    assert (declined['x'],declined['y']) == (initial['x'],initial['y'])
    assert declined['wallet'] == initial['wallet'] and declined['bank'] == initial['bank']
    assert declined['clock'] > initial['clock']
    rejected('/bank/resolve', {'proceed': False}, 400, declined)

    question = request(base, prefix + '/move', {'action': action})
    assert question['clock'] == declined['clock']
    receipt = request(base, prefix + '/bank/resolve', {'proceed': True})
    assert receipt['bankDeposit']['deposited'] is True
    assert receipt['bankDeposit']['title'] == question['bankDeposit']['title']
    assert 'letter of credit' in receipt['bankDeposit']['text'].lower()
    assert receipt['wallet'] == 0 and receipt['bank'] == initial['bank'] + initial['wallet']
    assert receipt['clock'] == question['clock']
    rejected('/save', None, 409, receipt)
    rejected('/move', {'action': 1}, 409, receipt)
    rejected('/bank/resolve', {'proceed': True}, 400, receipt)
    completed = request(base, prefix + '/bank/close', {})
    assert completed['bankDeposit'] is None and completed['clock'] > receipt['clock']
    assert (completed['x'],completed['y']) == (initial['x'],initial['y'])
    assert completed['wallet'] == 0 and completed['bank'] == receipt['bank']
    rejected('/bank/close', {}, 400, completed)

    saved = request(base, prefix + '/save', binary_response=True)
    process, fresh_base = start_server()
    try:
        restored = request(fresh_base, '/api/games/load', saved, 'application/octet-stream')['state']
        for key in ('area','x','y','clock','health','mana','wallet','bank','bankDeposit'):
            if restored[key] != completed[key]:
                raise AssertionError('Fresh-process bank save changed ' + key)
    finally:
        stop_server(process)
    shared = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    shared_prefix = '/api/games/' + shared['id']
    opened = request(base, shared_prefix + '/items/container/open', {'handle':shared['state']['purse']['handle']})
    coin = opened['container']['items'][0]['handle']
    request(base, shared_prefix + '/items/name', {'handle':coin})
    request(base, shared_prefix + '/items/name/resolve', {'text':'Shared bank coins'})
    request(base, shared_prefix + '/items/container/take', {'handle':coin})
    request(base, shared_prefix + '/items/quantity/resolve', {'text':'5'})
    request(base, shared_prefix + '/items/container/close', {})
    question = request(base, shared_prefix + '/move', {'action':action})
    assert question['bankDeposit'] is not None
    debug = '/__dev/games/' + shared['id'] + '/step-state'
    before = request(base, debug)['state']
    name = struct.unpack_from('<H', bytes.fromhex(before['records'][str(coin)]), 6)[0]
    import turn_driver
    native = turn_driver.step(dict(operation='bank-deposit', state=before, input={}))
    assert str(name) not in native['state']['records']
    assert struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(coin)]), 6)[0] == name
    try:request(base, shared_prefix + '/bank/resolve', {'proceed':True})
    except RuntimeError as error:assert 'HTTP 409' in str(error) and '1088:0436' in str(error)
    else:raise AssertionError('Bank deposit freed a shared name')
    assert request(base, debug)['state'] == before and request(base, shared_prefix)['state'] == question
    request(base, shared_prefix + '/bank/resolve', {'proceed':False})
    assert request(base, shared_prefix + '/save', binary_response=True)
    unique = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    unique_prefix = '/api/games/' + unique['id']
    opened = request(base, unique_prefix + '/items/container/open', {'handle':unique['state']['purse']['handle']})
    request(base, unique_prefix + '/items/container/take', {'handle':opened['container']['items'][0]['handle']})
    taken = request(base, unique_prefix + '/items/quantity/resolve', {'text':'5'})
    split = next(item['handle'] for item in taken['bag'] if item['name'].startswith('5 pieces of Copper'))
    request(base, unique_prefix + '/items/name', {'handle':split})
    request(base, unique_prefix + '/items/name/resolve', {'text':'Unique bank coins'})
    request(base, unique_prefix + '/items/container/close', {})
    question = request(base, unique_prefix + '/move', {'action':action})
    assert question['bankDeposit'] is not None
    before = request(base, '/__dev/games/' + unique['id'] + '/step-state')['state']
    name = struct.unpack_from('<H', bytes.fromhex(before['records'][str(split)]), 6)[0]
    native = turn_driver.step(dict(operation='bank-deposit', state=before, input={}))
    assert str(name) not in native['state']['records'] and str(split) not in native['state']['records']
    receipt = request(base, unique_prefix + '/bank/resolve', {'proceed':True})
    assert receipt['bankDeposit']['deposited'] and receipt['bank'] == initial['bank'] + initial['wallet']
    completed = request(base, unique_prefix + '/bank/close', {})
    stream = request(base, unique_prefix + '/save', binary_response=True)
    process, fresh_base = start_server()
    try:
        restored = request(fresh_base, '/api/games/load', stream, 'application/octet-stream')['state']
        assert restored['bank'] == completed['bank'] and restored['wallet'] == completed['wallet']
    finally:stop_server(process)
    return {'confirmationDeclined': True, 'receiptBeforeTimeAdvance': True,
            'modalCommandsAtomic': True, 'bankCredit': completed['bank'],
            'freshProcessCreditPreserved': True, 'sharedNameRefusedAtomically': True, 'uniqueNameDeposited': True}



def junk_store(base, prepared_save):
    """Prepared shop-3 component only; no campaign acceptance claim."""
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id'];initial=loaded['state']
    scene=request(base,prefix+'/scene')['scene']
    store=next(obj['position'] for obj in scene['objects'] if obj['state'][5]>>2==6)
    directions=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
    action=directions.index((store['x']-initial['x'],store['y']-initial['y']))+1
    opened=request(base,prefix+'/move',{'action':action})
    assert opened['merchant'] is not None and not opened['merchant']['stock']

    def rejected(path,body,status,expected):
        try:request(base,prefix+path,body)
        except RuntimeError as error:
            if f'HTTP {status}:' not in str(error):raise
        else:raise AssertionError('Junk-store command unexpectedly succeeded: '+path)
        if request(base,prefix)['state']!=expected:raise AssertionError('Rejected junk-store command mutated state: '+path)

    rejected('/merchant/buy',{'handle':65534},400,opened)
    # The two native-factory unknown Water potions were appended last in the prepared bag.
    unknown=[item for item in opened['bag'] if item['canSell'] and 'potion' in item['name'].lower() and 'water' not in item['name'].lower()]
    assert len(unknown)>=2
    item,sibling=unknown[-2:];handle=item['handle'];sibling_handle=sibling['handle']
    money_time=(opened['wallet'],opened['bank'],opened['clock'])
    names=[entry['name'] for entry in opened['bag']]
    quote=request(base,prefix+'/merchant/sell',{'handle':handle})
    pending=quote['junkSale'];assert pending['handle']==handle and pending['price']>0
    assert pending['title'] and pending['text'] and not pending['identificationNotice']
    assert (quote['wallet'],quote['bank'],quote['clock'])==money_time
    rejected('/move',{'action':1},409,quote);rejected('/save',None,409,quote)
    rejected('/merchant/sale/acknowledge',{},400,quote)
    declined=request(base,prefix+'/merchant/sale/resolve',{'proceed':False})
    assert declined['junkSale'] is None and (declined['wallet'],declined['bank'],declined['clock'])==money_time
    assert [entry['name'] for entry in declined['bag']]==names
    rejected('/merchant/sale/resolve',{'proceed':False},400,declined)
    quote=request(base,prefix+'/merchant/sell',{'handle':handle});price=quote['junkSale']['price']
    assert price==pending['price']
    receipt=request(base,prefix+'/merchant/sale/resolve',{'proceed':True})
    assert receipt['junkSale']['identificationNotice'] and receipt['junkSale']['price']==price
    assert receipt['junkSale']['handle']==handle and any(entry['handle']==handle for entry in receipt['bag'])
    assert (receipt['wallet'],receipt['bank'],receipt['clock'])==money_time
    known_sibling=next(entry for entry in receipt['bag'] if entry['handle']==sibling_handle)
    assert 'water' in known_sibling['name'].lower() and known_sibling['name']!=sibling['name']
    rejected('/move',{'action':1},409,receipt);rejected('/save',None,409,receipt)
    rejected('/merchant/sale/resolve',{'proceed':True},400,receipt)
    completed=request(base,prefix+'/merchant/sale/acknowledge',{})
    assert completed['junkSale'] is None and all(entry['handle']!=handle for entry in completed['bag'])
    assert all(entry['handle']!=handle for entry in completed['ground'])
    assert completed['wallet']==money_time[0]+price and completed['bank']==money_time[1]
    assert completed['clock']>money_time[2]
    rejected('/merchant/sale/acknowledge',{},400,completed)
    closed=request(base,prefix+'/merchant/close',{})
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
        for key in ('area','x','y','clock','health','mana','wallet','bank','junkSale'):
            if restored[key]!=closed[key]:raise AssertionError('Fresh-process junk-store save changed '+key)
        assert [entry['name'] for entry in restored['bag']]==[entry['name'] for entry in closed['bag']]
        assert any(entry['name']==known_sibling['name'] for entry in restored['bag'])
    finally:stop_server(process)
    return {'preparedComponentOnly':True,'noStockBuyRejected':True,'declinedSaleUnchanged':True,
            'identificationBeforeCredit':True,'sharedSubtypeKnowledge':True,'modalCommandsAtomic':True,
            'fixedQuote':price,'saleTime':completed['clock']-money_time[2],'freshProcessFundsAndKnowledgePreserved':True}


def purse_currency_roundtrip(base):
    created = request(base, '/api/games', dict(attributes=[45] * 4, female=False, difficulty=0, startingSpell=0))
    prefix = '/api/games/' + created['id']
    initial = created['state']
    purse = initial['purse']['handle']
    opened = request(base, prefix + '/items/container/open', {'handle': purse})
    coin = opened['container']['items'][0]['handle']
    assert request(base, prefix + '/items/container/take', {'handle': coin})['quantitySelection'] is not None
    taken = request(base, prefix + '/items/quantity/resolve', {'text': '5'})
    split = next(item for item in taken['bag'] if item['name'].startswith('5 pieces of Copper'))
    assert request(base, prefix + '/items/transfer', {'handle': split['handle'], 'destination': 'container', 'slot': 0})['quantitySelection'] is not None
    returned = request(base, prefix + '/items/quantity/resolve', {'text': '5'})
    assert returned['wallet'] == initial['wallet'] and returned['clock'] == initial['clock'] + 200
    assert all(item['handle'] != split['handle'] for item in returned['bag'])
    saved = request(base, prefix + '/save', binary_response=True)
    process, fresh_base = start_server()
    try:
        restored = request(fresh_base, '/api/games/load', saved, 'application/octet-stream')['state']
        assert restored['wallet'] == returned['wallet'] and restored['clock'] == returned['clock']
    finally:
        stop_server(process)
    return {'publicPurse': True, 'partialTakeAndReturn': True, 'transferTime': 200, 'freshProcessLoad': True}


def prepare_fatal_merchant_equipment(base, prepared_save):
    from turn_driver import step
    loaded = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    source = request(base, '/__dev/games/' + loaded['id'] + '/step-state')['state']
    original = bytes.fromhex(source['data'])
    made = step(dict(operation='item-factory', state=source,
        input=dict(kind=11, subtype=4, mode=64, depth=3, attachToBag=True)))
    state = step(dict(operation='inventory-transfer', state=made['state'],
        input=dict(handle=made['result'], destination='equipment', slot=6)))['state']
    data = bytearray.fromhex(state['data'])
    data[0x4ce8]=3; data[0x4cf0]=251; data[0x4cf4]=0; data[0x4cf8]=5; data[0x4cec]=3
    # Discard the native comparison's synthetic window rows, restoring the real host state.
    for start,end in ((0x4b60,0x4be8),(0x4cbc,0x4cbe),(0x4d88,0x4d8a)):
        data[start:end]=original[start:end]
    prepared = dict(state,data=data.hex())
    exported = subprocess.run(['dotnet',str(DLL),'--turn-driver'], cwd=ROOT,
        input=json.dumps(dict(operation='scene',state=prepared,input=dict(exportSave=True)))+'\n',
        text=True,capture_output=True,check=True)
    return base64.b64decode(json.loads(exported.stdout)['save'],validate=True)


def merchant_fatal_equipment(base, prepared_save):
    from campaign_route_rules import AnimationClockState
    save=prepare_fatal_merchant_equipment(base, prepared_save)
    loaded=request(base,'/api/games/load',save,'application/octet-stream')
    game=loaded['id']; prefix='/api/games/'+game; state=loaded['state']
    scene=request(base,prefix+'/scene')['scene']
    target=next(obj['position'] for obj in scene['objects'] if obj['state'][5]>>2==6)
    directions=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
    action=directions.index((target['x']-state['x'],target['y']-state['y']))+1
    state=request(base,prefix+'/move',dict(action=action))
    assert state['merchant'] is not None
    handle=next(item['handle'] for item in state['equipment'] if item['slot']==6)
    def probe():
        exported=request(base,'/__dev/games/'+game+'/step-state')
        state=AnimationClockState(exported['state'],exported['animationClockTrace'],game,exported['paintHost'])
        state.inventory_transfer_tail=exported.get('inventoryTransferTail')
        return state
    before=probe()
    result=request(base,prefix+'/items/transfer',dict(handle=handle,destination='hand'))
    after=probe()
    comparison=public_step_comparator()['_compare_public_step']('inventory-transfer',dict(handle=handle,destination='hand'),before,
        expected_state=after,expected_messages=result['message'].splitlines())
    assert result['deathReason'] and result['merchant'] is None
    return dict(nativeManagedPublic=True,preparedPlayerAttributes=True,originalFactoryItem=True,
                nativePaintRegionMatched=True,campaignComplete=False)


def merchant_carried_sales(base, prepared_save):
    from turn_driver import step
    results = {}
    for origin in ('hand', 'belt', 'equipment', 'container'):
        loaded = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
        if origin in ('belt', 'container'):
            state = request(base, '/__dev/games/' + loaded['id'] + '/step-state')['state']
            made = step(dict(operation='item-factory', state=state,
                input=dict(kind=15 if origin == 'belt' else 16, subtype=3 if origin == 'belt' else 1,
                           mode=64, depth=3, attachToBag=True)))
            exported = subprocess.run(['dotnet', str(DLL), '--turn-driver'], cwd=ROOT,
                input=json.dumps(dict(operation='scene', state=made['state'], input=dict(exportSave=True))) + '\n',
                text=True, capture_output=True, check=True)
            loaded = request(base, '/api/games/load', base64.b64decode(json.loads(exported.stdout)['save'], validate=True), 'application/octet-stream')
        prefix = '/api/games/' + loaded['id']; state = loaded['state']
        if origin == 'equipment':
            item = next(value for value in state['equipment'] if value['slot'] == 2)
        else:
            item = next(value for value in state['bag'] if not value['canOpen'])
            if origin == 'hand':
                state = request(base, prefix + '/items/transfer', dict(handle=item['handle'], destination='hand'))
            elif origin == 'belt':
                belt = next(value for value in state['bag'] if value['canOpen'] and value['canEquip'] and 4 in value['equipmentSlots'])
                state = request(base, prefix + '/items/transfer', dict(handle=belt['handle'], destination='equipment', slot=4))
                state = request(base, prefix + '/items/transfer', dict(handle=item['handle'], destination='belt', slot=0))
            else:
                pouch = next(value for value in state['bag'] if value['canOpen'])
                request(base, prefix + '/items/container/open', dict(handle=pouch['handle']))
                state = request(base, prefix + '/items/transfer', dict(handle=item['handle'], destination='container'))
        scene = request(base, prefix + '/scene')['scene']
        store = next(obj['position'] for obj in scene['objects'] if obj['state'][5] >> 2 == 6)
        directions = ((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
        action = directions.index((store['x'] - state['x'], store['y'] - state['y'])) + 1
        state = request(base, prefix + '/move', dict(action=action))
        if origin == 'belt':
            belt = next(value for value in state['equipment'] if value['slot'] == 4)
            state = request(base, prefix + '/items/container/open', dict(handle=belt['handle']))
        visible = (next(value for value in state['equipment'] if value['handle'] == item['handle'])
                   if origin in ('hand', 'equipment') else next(value for value in state['container']['items'] if value['handle'] == item['handle']))
        assert visible['canSell'] and visible['price'] > 0
        before = (state['wallet'], state['bank'], state['clock'])
        request(base, prefix + '/merchant/sell', dict(handle=item['handle']))
        declined = request(base, prefix + '/merchant/sale/resolve', dict(proceed=False))
        assert (declined['wallet'], declined['bank'], declined['clock']) == before
        request(base, prefix + '/merchant/sell', dict(handle=item['handle']))
        sold = request(base, prefix + '/merchant/sale/resolve', dict(proceed=True))
        if sold['junkSale'] and sold['junkSale']['identificationNotice']:
            sold = request(base, prefix + '/merchant/sale/acknowledge', {})
        assert sold['wallet'] + sold['bank'] > before[0] + before[1]
        if origin in ('hand', 'equipment'):
            assert all(value['handle'] != item['handle'] for value in sold['equipment'])
        else:
            assert all(value['handle'] != item['handle'] for value in sold['container']['items'])
        closed = request(base, prefix + '/merchant/close', {})
        stream = request(base, prefix + '/save', binary_response=True)
        process, fresh = start_server()
        try:
            restored = request(fresh, '/api/games/load', stream, 'application/octet-stream')['state']
            assert (restored['wallet'], restored['bank'], restored['clock']) == (closed['wallet'], closed['bank'], closed['clock'])
            assert [(value['slot'], value['name']) for value in restored['equipment']] == [(value['slot'], value['name']) for value in closed['equipment']]
        finally: stop_server(process)
        results[origin] = dict(cancelPreserved=True, saleCredited=True, freshProcessLoad=True)
    return results


def two_handed_attack_window(base):
    from turn_driver import step
    with gzip.open(ROOT / 'evidence/ghidra/player-two-handed-sword-episode-1.json.gz', 'rt') as stream:
        trace = json.load(stream)['traces'][0]
    source = trace['before']; secondary = trace['secondary']
    made = step(dict(operation='item-factory', state=source,
        input=dict(kind=16, subtype=1, mode=64, depth=3)))
    container = bytearray.fromhex(made['state']['records'][str(made['result'])])
    container[10:12] = bytes.fromhex(source['records'][str(secondary)])[10:12]
    state = dict(source, records=dict(source['records'])); state['records'][str(secondary)] = container.hex()
    data = bytearray.fromhex(state['data']); struct.pack_into('<H', data, 0x5ae, 65535)
    for level in range(22): struct.pack_into('<HH', data, 0x3d8c + level * 36, 0, 0)
    struct.pack_into('<H', data, 0x4cbc, 0); struct.pack_into('<H', data, 0x4d88, 0)
    state.update(data=data.hex(), levelCaches=dict(memory={}, disk={}, nextMemoryHandle=0x4000, nextDiskCacheToken=1))
    exported = subprocess.run(['dotnet', str(DLL), '--turn-driver'], cwd=ROOT,
        input=json.dumps(dict(operation='scene', state=state, input=dict(exportSave=True))) + '\n',
        text=True, capture_output=True, check=True)
    saved = base64.b64decode(json.loads(exported.stdout)['save'], validate=True)
    game = request(base, '/api/games/load', saved, 'application/octet-stream')
    prefix = '/api/games/' + game['id']; debug = '/__dev/games/' + game['id'] + '/step-state'
    hand = next(item for item in game['state']['equipment'] if item['slot'] == 7)
    request(base, prefix + '/items/container/open', {'handle': hand['handle']})
    attacked = request(base, prefix + '/move', {'action': 7})
    assert 'You drop something to wield your sword with both hands' in attacked['message']
    assert attacked['container'] is None
    assert any(item['name'] == hand['name'] for item in attacked['ground'])
    assert struct.unpack_from('<H', bytes.fromhex(request(base, debug)['state']['data']), 0x4cbc)[0] == 0
    saved = request(base, prefix + '/save', binary_response=True)
    process, fresh = start_server()
    try:
        restored = request(fresh, '/api/games/load', saved, 'application/octet-stream')['state']
        assert restored['area'] == attacked['area']
        assert [item['name'] for item in restored['ground']] == [item['name'] for item in attacked['ground']]
    finally: stop_server(process)
    return dict(openWindowClosed=True, freshProcessLoad=True)


def sale_open_container(base, prepared_save):
    from turn_driver import step
    loaded = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    state = request(base, '/__dev/games/' + loaded['id'] + '/step-state')['state']
    made = step(dict(operation='item-factory', state=state,
        input=dict(kind=16, subtype=1, mode=64, depth=3, attachToBag=True)))
    exported = subprocess.run(['dotnet', str(DLL), '--turn-driver'], cwd=ROOT,
        input=json.dumps(dict(operation='scene', state=made['state'], input=dict(exportSave=True))) + '\n',
        text=True, capture_output=True, check=True)
    saved = base64.b64decode(json.loads(exported.stdout)['save'], validate=True)
    game = request(base, '/api/games/load', saved, 'application/octet-stream')
    prefix = '/api/games/' + game['id']; debug = '/__dev/games/' + game['id'] + '/step-state'
    pouch = next(item for item in game['state']['bag'] if item['canOpen'])
    request(base, prefix + '/items/container/open', {'handle': pouch['handle']})
    scene = request(base, prefix + '/scene')['scene']
    store = next(obj['position'] for obj in scene['objects'] if obj['state'][5] >> 2 == 6)
    directions = ((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
    action = directions.index((store['x'] - game['state']['x'], store['y'] - game['state']['y'])) + 1
    request(base, prefix + '/move', {'action': action})
    def rows(): return struct.unpack_from('<H', bytes.fromhex(request(base, debug)['state']['data']), 0x4cbc)[0]
    before = rows()
    request(base, prefix + '/merchant/sell', {'handle': pouch['handle']})
    request(base, prefix + '/merchant/sale/resolve', {'proceed': False})
    assert rows() == before
    request(base, prefix + '/merchant/sell', {'handle': pouch['handle']})
    sold = request(base, prefix + '/merchant/sale/resolve', {'proceed': True})
    assert sold['container'] is None and rows() == before - 1
    closed = request(base, prefix + '/merchant/close', {})
    saved = request(base, prefix + '/save', binary_response=True)
    process, fresh = start_server()
    try:
        restored = request(fresh, '/api/games/load', saved, 'application/octet-stream')['state']
        assert [item['name'] for item in restored['bag']] == [item['name'] for item in closed['bag']]
    finally: stop_server(process)
    return dict(cancelRetainsWindow=True, saleClosesWindow=True, freshProcessLoad=True)


def thief_stolen_open_container(base):
    """Prepared native-created belt/pouch state; public input owns the open windows."""
    from turn_driver import step
    with gzip.open(ROOT / 'evidence/ghidra/entity-thief-handler-episode-1.json.gz', 'rt') as stream:
        trace = next(t for t in json.load(stream)['traces'] if t['scenario']['name'] == 'steal-nested-item')
    state = dict(trace['before'], records=dict(trace['before']['records']))
    actor = trace['actor']; original = bytes.fromhex(state['records'][str(actor)])
    data = bytes.fromhex(state['data']); player = struct.unpack_from('<H', data, 0x4dea)[0]
    belt = struct.unpack_from('<H', bytes.fromhex(state['records'][str(player)]), 63)[0]
    def postpone():
        data = bytes.fromhex(state['data']); raw = bytearray(original)
        struct.pack_into('<I', raw, 14, struct.unpack_from('<I', data, 0x3cfa)[0] + 100000)
        state['records'][str(actor)] = raw.hex()
    postpone()
    state = step(dict(operation='item-factory', state=state,
        input=dict(kind=16, subtype=9, mode=64, depth=3, replacePack=True)))['state']
    for _ in range(3):
        postpone()
        handle = struct.unpack_from('<H', bytes.fromhex(state['records'][str(belt)]), 43)[0]
        state = step(dict(operation='inventory-transfer', state=state, input=dict(handle=handle, destination='bag')))['state']
    made = step(dict(operation='item-factory', state=state,
        input=dict(kind=16, subtype=1, mode=64, depth=3, attachToContainer=belt)))
    state = made['state']; data = bytearray.fromhex(state['data']); raw = bytearray(original)
    struct.pack_into('<I', raw, 14, struct.unpack_from('<I', data, 0x3cfa)[0] - 1)
    state['records'][str(actor)] = raw.hex()
    struct.pack_into('<I', data, 0x4eb2, struct.unpack_from('<I', bytes.fromhex(trace['before']['data']), 0x4eb2)[0])
    # The source trace did not retain cache payloads; begin this component with none.
    for level in range(22): struct.pack_into('<HH', data, 0x3d8c + level * 36, 0, 0)
    # The synthetic transfer host has no live windows; public Open creates them.
    struct.pack_into('<H', data, 0x4cbc, 0); struct.pack_into('<H', data, 0x4d88, 0)
    struct.pack_into('<H', data, 0x4914, 0xffff); data[0x4b60:0x4be8] = bytes(136)
    state.update(data=data.hex(), levelCaches=dict(memory={}, disk={}, nextMemoryHandle=0x4000, nextDiskCacheToken=1))
    prepared = subprocess.run(['dotnet', str(DLL), '--turn-driver'], cwd=ROOT,
        input=json.dumps(dict(operation='scene', state=state, input=dict(exportSave=True))) + '\n',
        text=True, capture_output=True, check=True)
    output = json.loads(prepared.stdout)
    if 'save' not in output: raise RuntimeError('Thief setup save failed: ' + str(output))
    saved = base64.b64decode(output['save'], validate=True)
    game = request(base, '/api/games/load', saved, 'application/octet-stream')
    prefix = '/api/games/' + game['id']; debug = '/__dev/games/' + game['id'] + '/step-state'
    belt = next(item['handle'] for item in game['state']['equipment'] if item['slot'] == 4)
    opened = request(base, prefix + '/items/container/open', {'handle': belt})
    pouch_item = next(item for item in opened['container']['items'] if item['canOpen'])
    pouch = pouch_item['handle']
    assert request(base, prefix + '/items/container/open', {'handle': pouch})['container']['handle'] == pouch
    before = bytes.fromhex(request(base, debug)['state']['data'])
    result = request(base, prefix + '/move', {'action': 40})
    after = bytes.fromhex(request(base, debug)['state']['data'])
    assert result['message'] == 'Something seems missing...' and result['container'] is None
    assert struct.unpack_from('<H', after, 0x4cbc)[0] == struct.unpack_from('<H', before, 0x4cbc)[0] - 1
    saved = request(base, prefix + '/save', binary_response=True)
    fresh, address = start_server()
    try:
        restored = request(address, '/api/games/load', saved, 'application/octet-stream')
        container = restored['state']['container']
        assert container is None or container['name'] != pouch_item['name']
    finally: stop_server(fresh)
    return dict(preparedComponent=True, stolenWindowClosed=True, freshProcessLoad=True, campaignComplete=False)


def named_purse_alias_refusal(base):
    created = request(base, '/api/games', dict(attributes=[45] * 4, female=False, difficulty=0, startingSpell=0))
    prefix = '/api/games/' + created['id']
    debug = '/__dev/games/' + created['id'] + '/step-state'
    initial = request(base, debug)['state']
    data = bytes.fromhex(initial['data'])
    player = struct.unpack_from('<H', data, 0x4dea)[0]
    purse = created['state']['purse']['handle']
    assert created['state']['purse']['canOpen']
    assert purse == struct.unpack_from('<H', bytes.fromhex(initial['records'][str(player)]), 113)[0]
    opened = request(base, prefix + '/items/container/open', {'handle': purse})
    coin = opened['container']['items'][0]['handle']
    request(base, prefix + '/items/name', {'handle': coin})
    request(base, prefix + '/items/name/resolve', {'text': 'Named coins'})
    pending = request(base, prefix + '/items/container/take', {'handle': coin})
    assert pending['quantitySelection'] is not None
    taken = request(base, prefix + '/items/quantity/resolve', {'text': '5'})
    split = next(item for item in taken['bag'] if item['name'].startswith('5 pieces of Copper'))
    request(base, prefix + '/items/name', {'handle': split['handle']})
    before_rename = request(base, debug)['state']
    try:
        request(base, prefix + '/items/name/resolve', {'text': 'Changed'})
    except RuntimeError as error:
        assert 'HTTP 409' in str(error) and '1060:51d4' in str(error) and 'Cancel this dialog, save and reload' in str(error)
    else:raise AssertionError('Shared-name replacement left an unresolved purse name')
    assert request(base, debug)['state'] == before_rename
    request(base, prefix + '/items/name/resolve', {'text': None})
    saved = request(base, prefix + '/save', binary_response=True)
    with tempfile.TemporaryDirectory(prefix='cotw-shared-name-') as directory:
        path = Path(directory) / 'saved.sav'
        path.write_bytes(saved)
        process, fresh = start_server()
        try:
            loaded = request(fresh, '/api/games/load', path.read_bytes(), 'application/octet-stream')
            reloaded_prefix = '/api/games/' + loaded['id']
            reloaded_split = next(item for item in loaded['state']['bag'] if item['name'].startswith('5 pieces of Copper'))
            request(fresh, reloaded_prefix + '/items/name', {'handle': reloaded_split['handle']})
            renamed = request(fresh, reloaded_prefix + '/items/name/resolve', {'text': 'Changed'})
            assert renamed['nameObject'] is None
            opened = request(fresh, reloaded_prefix + '/items/container/open', {'handle': renamed['purse']['handle']})
            reloaded_coin = opened['container']['items'][0]['handle']
            records = request(fresh, '/__dev/games/' + loaded['id'] + '/step-state')['state']['records']
            name_handle = struct.unpack_from('<H', bytes.fromhex(records[str(reloaded_coin)]), 6)[0]
            assert bytes.fromhex(records[str(name_handle)]) == b'Named coins\0'
            path.write_bytes(request(fresh, reloaded_prefix + '/save', binary_response=True))
        finally:
            stop_server(process)
        process, fresh = start_server()
        try:
            restored = request(fresh, '/api/games/load', path.read_bytes(), 'application/octet-stream')
            restored_split = next(item for item in restored['state']['bag'] if item['name'].startswith('5 pieces of Copper'))
            records = request(fresh, '/__dev/games/' + restored['id'] + '/step-state')['state']['records']
            name_handle = struct.unpack_from('<H', bytes.fromhex(records[str(restored_split['handle'])]), 6)[0]
            assert bytes.fromhex(records[str(name_handle)]) == b'Changed\0'
            reloaded_prefix = '/api/games/' + restored['id']
            opened = request(fresh, reloaded_prefix + '/items/container/open', {'handle': restored['state']['purse']['handle']})
            restored_coin = opened['container']['items'][0]['handle']
            name_handle = struct.unpack_from('<H', bytes.fromhex(records[str(restored_coin)]), 6)[0]
            assert bytes.fromhex(records[str(name_handle)]) == b'Named coins\0'
        finally:
            stop_server(process)
    before_cancel = request(base, debug)['state']
    pending = request(base, prefix + '/items/transfer', {'handle': split['handle'], 'destination': 'container', 'slot': 0})
    assert pending['quantitySelection'] is not None
    cancelled = request(base, prefix + '/items/quantity/resolve', {'text': None})
    assert cancelled['quantitySelection'] is None and cancelled['clock'] == taken['clock']
    assert request(base, debug)['state']['records'] == before_cancel['records']
    pending = request(base, prefix + '/items/transfer', {'handle': split['handle'], 'destination': 'container', 'slot': 0})
    assert pending['quantitySelection'] is not None
    before = request(base, debug)['state']
    before_public = request(base, prefix)['state']
    try:
        request(base, prefix + '/items/quantity/resolve', {'text': '5'})
    except RuntimeError as error:
        assert 'HTTP 409' in str(error) and '1058:1fac' in str(error)
    else:
        raise AssertionError('Shared-name purse merge did not refuse its unresolved native heap operation')
    assert request(base, debug)['state'] == before
    assert request(base, prefix)['state'] == before_public
    request(base, prefix + '/items/quantity/resolve', {'text': None})
    assert request(base, prefix + '/save', binary_response=True)
    request(base, prefix + '/items/drop', {'handle': split['handle']})
    dropped = request(base, prefix + '/items/quantity/resolve', {'text': '5'})
    ground = dropped['ground'][0]['handle']
    before_get = request(base, debug)['state']
    import turn_driver
    name = struct.unpack_from('<H', bytes.fromhex(before_get['records'][str(ground)]), 6)[0]
    native = turn_driver.step(dict(operation='floor-pickup', state=before_get, input={}))
    assert str(name) not in native['state']['records']
    assert struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(coin)]), 6)[0] == name
    try:request(base, prefix + '/items/get', {})
    except RuntimeError as error:
        assert 'HTTP 409' in str(error) and '1058:1fac' in str(error) and 'Save and reload the game, then retry Get' in str(error)
    else:raise AssertionError('Shared-name floor pickup left an unresolved purse name')
    assert request(base, debug)['state'] == before_get
    ground_save = request(base, prefix + '/save', binary_response=True)
    process, fresh = start_server()
    try:
        restored = request(fresh, '/api/games/load', ground_save, 'application/octet-stream')
        fresh_prefix = '/api/games/' + restored['id']
        fresh_debug = '/__dev/games/' + restored['id'] + '/step-state'
        restored_state = request(fresh, fresh_debug)['state']
        fresh_ground = restored['state']['ground'][0]['handle']
        fresh_purse = restored['state']['purse']['handle']
        opened = request(fresh, fresh_prefix + '/items/container/open', {'handle': fresh_purse})
        fresh_coin = opened['container']['items'][0]['handle']
        records = restored_state['records']
        ground_name = struct.unpack_from('<H', bytes.fromhex(records[str(fresh_ground)]), 6)[0]
        purse_name = struct.unpack_from('<H', bytes.fromhex(records[str(fresh_coin)]), 6)[0]
        assert ground_name != purse_name
        assert bytes.fromhex(records[str(ground_name)]) == bytes.fromhex(records[str(purse_name)]) == b'Named coins\0'
        picked = request(fresh, fresh_prefix + '/items/get', {})
        assert not picked['ground']
        assert picked['wallet'] == created['state']['wallet']
        after_records = request(fresh, fresh_debug)['state']['records']
        survivor_name = struct.unpack_from('<H', bytes.fromhex(after_records[str(fresh_coin)]), 6)[0]
        assert bytes.fromhex(after_records[str(survivor_name)]) == b'Named coins\0'
        picked_save = request(fresh, fresh_prefix + '/save', binary_response=True)
    finally:
        stop_server(process)
    process, fresh = start_server()
    try:
        reloaded = request(fresh, '/api/games/load', picked_save, 'application/octet-stream')
        assert not reloaded['state']['ground'] and reloaded['state']['wallet'] == picked['wallet']
        opened = request(fresh, '/api/games/' + reloaded['id'] + '/items/container/open',
                         {'handle': reloaded['state']['purse']['handle']})
        reloaded_coin = opened['container']['items'][0]['handle']
        records = request(fresh, '/__dev/games/' + reloaded['id'] + '/step-state')['state']['records']
        name_handle = struct.unpack_from('<H', bytes.fromhex(records[str(reloaded_coin)]), 6)[0]
        assert bytes.fromhex(records[str(name_handle)]) == b'Named coins\0'
    finally:
        stop_server(process)
    for _ in range(16):
        current = request(base, prefix + '/move', {'action':1})
        assert current['area'] == 0
    before_exit = request(base, debug)['state']
    native = turn_driver.step(dict(operation='queued-movement', state=before_exit, input=dict(action=1)))
    assert str(name) not in native['state']['records']
    assert struct.unpack_from('<H', bytes.fromhex(native['state']['records'][str(coin)]), 6)[0] == name
    try:request(base, prefix + '/move', {'action':1})
    except RuntimeError as error:
        assert 'HTTP 409' in str(error) and '1050:1b22' in str(error) and 'Save and reload the game, then retry moving' in str(error)
    else:raise AssertionError('Shared-name floor release left an unresolved purse name')
    assert request(base, debug)['state'] == before_exit
    exit_save = request(base, prefix + '/save', binary_response=True)
    process, fresh = start_server()
    try:
        loaded = request(fresh, '/api/games/load', exit_save, 'application/octet-stream')
        loaded_prefix = '/api/games/' + loaded['id']
        crossed = request(fresh, loaded_prefix + '/move', {'action':1})
        assert crossed['area'] == 1
        assert crossed['wallet'] == loaded['state']['wallet']
        assert request(fresh, loaded_prefix + '/save', binary_response=True)
    finally:
        stop_server(process)
    # Compose an original container around the same floor coin; this is not a captured save.
    data = bytes.fromhex(before_get['data'])
    cell = 0xce4 + (data[0x4d1c] * 64 + data[0x4d1d]) * 3
    obj = struct.unpack_from('<H', data, 0x4960 + data[cell] * 2)[0]
    root = struct.unpack_from('<H', bytes.fromhex(before_get['records'][str(obj)]), 2)[0]
    made = turn_driver.step(dict(operation='item-factory', state=before_exit,
        input=dict(kind=16, subtype=1, mode=64, depth=3)))
    nested_state = made['state']; nested = made['result']; records = nested_state['records']
    container = bytearray.fromhex(records[str(nested)]); floor = bytearray.fromhex(records[str(root)])
    struct.pack_into('<H', container, 10, root)
    struct.pack_into('<HH', container, 36, 1, 1)
    struct.pack_into('<H', container, 43, ground)
    for offset in (12, 16):
        struct.pack_into('<I', container, offset, struct.unpack_from('<I', container, offset)[0] + 5)
        struct.pack_into('<I', floor, offset, struct.unpack_from('<I', floor, offset)[0] + 1000)
    struct.pack_into('<H', floor, 43, nested)
    records[str(nested)] = container.hex(); records[str(root)] = floor.hex()
    command = dict(operation='queued-movement', state=nested_state, input=dict(action=1))
    native = turn_driver.step(command)
    assert str(name) not in native['state']['records']
    result = subprocess.run(['dotnet', str(DLL), '--turn-driver'], cwd=ROOT, input=json.dumps(command)+'\n',
                            text=True, capture_output=True, check=True)
    managed = json.loads(result.stdout)
    assert '1050:1b22' in managed['unsupported'] and managed['state'] == nested_state
    # Reuse an existing original actor record, with the same nested inventory as its loot.
    actor_state = json.loads(json.dumps(nested_state)); actor_records = actor_state['records']
    with gzip.open(ROOT / 'analysis/recovery/episode-1-global-cache-arena-regression.json.gz', 'rt') as stream:
        arena = json.load(stream)['state']
    arena_data = bytes.fromhex(arena['data'])
    registry = struct.unpack_from('<H', arena_data, 0x4eba)[0]
    original_actor = struct.unpack_from('<H', bytes.fromhex(arena['records'][str(registry)]), 4)[0]
    actor = bytearray.fromhex(arena['records'][str(original_actor)])
    actor_handle = actor_state['nextHandle']; actor_registry = actor_handle + 2; actor_state['nextHandle'] += 4
    struct.pack_into('<H', actor, 8, root); struct.pack_into('<H', actor, 28, actor_handle)
    actor[22], actor[23] = data[0x4d1c], data[0x4d1d]
    current_data = bytearray.fromhex(actor_state['data'])
    struct.pack_into('<I', actor, 14, struct.unpack_from('<I', current_data, 0x3cfa)[0] + 10000)
    struct.pack_into('<H', current_data, 0x4eba, actor_registry)
    actor_state['data'] = current_data.hex()
    actor_records[str(actor_handle)] = actor.hex()
    actor_records[str(actor_registry)] = struct.pack('<3H', 1, 1, actor_handle).hex()
    object_record = bytearray.fromhex(actor_records[str(obj)])
    struct.pack_into('<HH', object_record, 0, actor_handle, 0); actor_records[str(obj)] = object_record.hex()
    command = dict(operation='queued-movement', state=actor_state, input=dict(action=1))
    native = turn_driver.step(command)
    assert str(name) not in native['state']['records']
    result = subprocess.run(['dotnet', str(DLL), '--turn-driver'], cwd=ROOT, input=json.dumps(command)+'\n',
                            text=True, capture_output=True, check=True)
    managed = json.loads(result.stdout)
    assert '1050:1b22' in managed['unsupported'] and managed['state'] == actor_state
    fresh = request(base, '/api/games', dict(attributes=[45] * 4, female=False, difficulty=0, startingSpell=0))
    prefix = '/api/games/' + fresh['id']
    opened = request(base, prefix + '/items/container/open', {'handle': fresh['state']['purse']['handle']})
    request(base, prefix + '/items/container/take', {'handle': opened['container']['items'][0]['handle']})
    taken = request(base, prefix + '/items/quantity/resolve', {'text': '5'})
    coin = next(item for item in taken['bag'] if item['name'].startswith('5 pieces of Copper'))
    request(base, prefix + '/items/name', {'handle': coin['handle']})
    request(base, prefix + '/items/name/resolve', {'text': 'Unique coins'})
    request(base, prefix + '/items/transfer', {'handle': coin['handle'], 'destination': 'container', 'slot': 0})
    merged = request(base, prefix + '/items/quantity/resolve', {'text': '5'})
    assert merged['wallet'] == fresh['state']['wallet'] and all(item['handle'] != coin['handle'] for item in merged['bag'])
    stream = request(base, prefix + '/save', binary_response=True)
    process, fresh_base = start_server()
    try:
        restored = request(fresh_base, '/api/games/load', stream, 'application/octet-stream')['state']
        assert restored['wallet'] == merged['wallet']
    finally:stop_server(process)
    fresh = request(base, '/api/games', dict(attributes=[45] * 4, female=False, difficulty=0, startingSpell=0))
    prefix = '/api/games/' + fresh['id']; debug = '/__dev/games/' + fresh['id'] + '/step-state'
    opened = request(base, prefix + '/items/container/open', {'handle':fresh['state']['purse']['handle']})
    coin = opened['container']['items'][0]['handle']
    request(base, prefix + '/items/name', {'handle':coin})
    request(base, prefix + '/items/name/resolve', {'text':'First'})
    state = request(base, debug)['state']
    name = struct.unpack_from('<H', bytes.fromhex(state['records'][str(coin)]), 6)[0]
    assert 0x20 <= (name & 255) <= 0x7e and 0x20 <= (name >> 8) <= 0x7e
    weapon = next(slot['handle'] for slot in fresh['state']['equipment'] if slot['slot']==2)
    request(base, prefix + '/items/name', {'handle':weapon})
    request(base, prefix + '/items/name/resolve', {'text':'Prefix' + chr(name & 255) + chr(name >> 8)})
    request(base, prefix + '/items/name', {'handle':coin})
    renamed = request(base, prefix + '/items/name/resolve', {'text':'New'})
    assert renamed['nameObject'] is None and request(base, prefix + '/save', binary_response=True)
    return {'publicEndpoints': True, 'walletHandleFromPublicState': True,
            'sharedNameRefusedAtomically': True, 'sharedRenameRefusedAtomically': True, 'sharedPickupRefusedAtomically': True,
            'sharedFloorReleaseRefusedAtomically': True, 'nestedFloorReleaseRefusedAtomically': True,
            'actorLootReleaseRefusedAtomically': True,
            'uniqueWholeStackMerged': True, 'createdNamesDistinguished': True, 'saveStillAvailable': True,
            'sharedNamesFreshProcessDiskRecovery': True, 'sharedGroundPickupFreshProcessRecovery': True,
            'sharedFloorExitFreshProcessRecovery': True}


def merchant_title_name_roundtrip(base):
    """A restored shop title is text even when its bytes coincide with a name handle."""
    source = (ROOT / 'evidence/ghidra/application-save-merchant-tail-episode-1.bin').read_bytes()
    loaded = request(base, '/api/games/load', source, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    gear = next(item['handle'] for item in loaded['state']['equipment'] if item['canName'])
    request(base, prefix + '/items/name', {'handle': gear})
    request(base, prefix + '/items/name/resolve', {'text': 'Old'})
    stream = request(base, prefix + '/save', binary_response=True)

    loaded = request(base, '/api/games/load', stream, 'application/octet-stream')
    gear = next(item['handle'] for item in loaded['state']['equipment'] if item['canName'])
    state = request(base, '/__dev/games/' + loaded['id'] + '/step-state')['state']
    name = struct.unpack_from('<H', bytes.fromhex(state['records'][str(gear)]), 6)[0]
    title = struct.unpack_from('<H', stream, 20)[0] + 140
    assert stream[title] >= 8 and name & 255 and name >> 8
    modified = bytearray(stream)
    modified[title + 7:title + 9] = struct.pack('<H', name)

    process, fresh = start_server()
    try:
        loaded = request(fresh, '/api/games/load', bytes(modified), 'application/octet-stream')
        prefix = '/api/games/' + loaded['id']
        gear = next(item['handle'] for item in loaded['state']['equipment'] if item['canName'])
        state = request(fresh, '/__dev/games/' + loaded['id'] + '/step-state')['state']
        assert struct.unpack_from('<H', bytes.fromhex(state['records'][str(gear)]), 6)[0] == name
        request(fresh, prefix + '/items/name', {'handle': gear})
        assert request(fresh, prefix + '/items/name/resolve', {'text': 'New'})['nameObject'] is None
        renamed = request(fresh, prefix + '/save', binary_response=True)
    finally:
        stop_server(process)
    process, fresh = start_server()
    try:
        loaded = request(fresh, '/api/games/load', renamed, 'application/octet-stream')
        assert any('New' in item['name'] for item in loaded['state']['equipment'])
    finally:
        stop_server(process)
    return True


def name_allocation_roundtrips(base):
    """Name allocation identity across native saves and floor-cache loads."""
    created = request(base, '/api/games', dict(attributes=[45] * 4, female=False, difficulty=0, startingSpell=0))
    prefix = '/api/games/' + created['id']
    opened = request(base, prefix + '/items/container/open', {'handle':created['state']['purse']['handle']})
    coin = opened['container']['items'][0]['handle']
    weapon = next(slot['handle'] for slot in created['state']['equipment'] if slot['slot']==2)
    for handle, text in ((coin,'First'), (weapon,'Other')):
        request(base, prefix + '/items/name', {'handle':handle})
        request(base, prefix + '/items/name/resolve', {'text':text})
    stream = request(base, prefix + '/save', binary_response=True)
    process, fresh = start_server()
    try:
        loaded = request(fresh, '/api/games/load', stream, 'application/octet-stream')
        prefix = '/api/games/' + loaded['id']; debug = '/__dev/games/' + loaded['id'] + '/step-state'
        opened = request(fresh, prefix + '/items/container/open', {'handle':loaded['state']['purse']['handle']})
        coin = opened['container']['items'][0]['handle']
        weapon = next(slot['handle'] for slot in loaded['state']['equipment'] if slot['slot']==2)
        state = request(fresh, debug)['state']
        name = struct.unpack_from('<H', bytes.fromhex(state['records'][str(coin)]), 6)[0]
        assert name & 255 and name >> 8
        request(fresh, prefix + '/items/name', {'handle':weapon})
        request(fresh, prefix + '/items/name/resolve', {'text':'Prefix' + chr(name & 255) + chr(name >> 8)})
        stream = request(fresh, prefix + '/save', binary_response=True)
    finally:stop_server(process)
    process, fresh = start_server()
    try:
        loaded = request(fresh, '/api/games/load', stream, 'application/octet-stream')
        prefix = '/api/games/' + loaded['id']; debug = '/__dev/games/' + loaded['id'] + '/step-state'
        opened = request(fresh, prefix + '/items/container/open', {'handle':loaded['state']['purse']['handle']})
        coin = opened['container']['items'][0]['handle']
        state = request(fresh, debug)['state']
        assert struct.unpack_from('<H', bytes.fromhex(state['records'][str(coin)]), 6)[0] == name
        weapon = next(slot['handle'] for slot in loaded['state']['equipment'] if slot['slot']==2)
        other_name = struct.unpack_from('<H', bytes.fromhex(state['records'][str(weapon)]), 6)[0]
        assert bytes.fromhex(state['records'][str(other_name)])[6:8] == struct.pack('<H', name)
        request(fresh, prefix + '/items/name', {'handle':coin})
        assert request(fresh, prefix + '/items/name/resolve', {'text':'New'})['nameObject'] is None
        assert request(fresh, prefix + '/save', binary_response=True)
    finally:stop_server(process)

    created = request(base, '/api/games', dict(attributes=[45] * 4, female=False, difficulty=0, startingSpell=0))
    prefix = '/api/games/' + created['id']; debug = '/__dev/games/' + created['id'] + '/step-state'
    opened = request(base, prefix + '/items/container/open', {'handle':created['state']['purse']['handle']})
    coin = opened['container']['items'][0]['handle']
    request(base, prefix + '/items/name', {'handle':coin})
    request(base, prefix + '/items/name/resolve', {'text':'First'})
    state = request(base, debug)['state']
    name = struct.unpack_from('<H', bytes.fromhex(state['records'][str(coin)]), 6)[0]
    weapon = next(slot['handle'] for slot in created['state']['equipment'] if slot['slot']==2)
    request(base, prefix + '/items/name', {'handle':weapon})
    request(base, prefix + '/items/name/resolve', {'text':'Prefix' + chr(name & 255) + chr(name >> 8)})
    request(base, prefix + '/items/container/close', {})
    request(base, prefix + '/equipment/unequip', {'slot':2})
    request(base, prefix + '/items/drop', {'handle':weapon})
    for _ in range(17):state = request(base, prefix + '/move', {'action':1})
    assert state['area'] == 1
    state = request(base, prefix + '/move', {'action':5})
    assert state['area'] == 0
    opened = request(base, prefix + '/items/container/open', {'handle':state['purse']['handle']})
    coin = opened['container']['items'][0]['handle']
    state = request(base, debug)['state']
    assert struct.unpack_from('<H', bytes.fromhex(state['records'][str(coin)]), 6)[0] == name
    assert any(bytes.fromhex(record).startswith(b'Prefix' + struct.pack('<H', name) + b'\0')
               for record in state['records'].values())
    request(base, prefix + '/items/name', {'handle':coin})
    assert request(base, prefix + '/items/name/resolve', {'text':'New'})['nameObject'] is None
    assert request(base, prefix + '/save', binary_response=True)
    return dict(freshProcessNames=True, restoredFloorNames=True,
                restoredMerchantTitle=merchant_title_name_roundtrip(base))


def container_inventory(base, prepared_save):
    loaded = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    initial = loaded['state']
    chest = next(item for item in initial['bag'] if item['canOpen'])
    opened = request(base, prefix + '/items/container/open', {'handle': chest['handle']})
    nested = next(item for item in opened['container']['items'] if item['canOpen'])
    opened = request(base, prefix + '/items/container/open', {'handle': nested['handle']})
    if opened['container']['parentHandle'] != chest['handle']:
        raise AssertionError('Nested contents lost their accessible parent')
    backed = request(base, prefix + '/items/container/back', {})
    if backed['container']['handle'] != chest['handle']:
        raise AssertionError('Back did not restore the parent contents')
    opened = request(base, prefix + '/items/container/open', {'handle': nested['handle']})
    if opened['clock'] != initial['clock']:
        raise AssertionError('Container browsing advanced gameplay time')
    weapon = next(item for item in opened['container']['items'] if not item['canOpen'])
    if any(item['handle'] == weapon['handle'] for item in initial['bag']):
        raise AssertionError('Nested equipment was exposed as direct bag inventory')
    taken = request(base, prefix + '/items/container/take', {'handle': weapon['handle']})
    if taken['clock'] != initial['clock'] + 100 or taken['container']['items']:
        raise AssertionError('Extraction did not charge100 or empty its source')
    if not any(item['handle'] == weapon['handle'] for item in taken['bag']):
        raise AssertionError('Extracted item did not enter the ordinary bag')
    transfer = {'handle': weapon['handle'], 'destination': 'container'}
    if taken['container']['fixedSlots']:
        transfer['slot'] = 0
    placed = request(base, prefix + '/items/transfer', transfer)
    if placed['clock'] != initial['clock'] + 200 or not any(item['handle'] == weapon['handle'] for item in placed['container']['items']):
        raise AssertionError('Putting the item into the open container did not move it with the native time cost')
    if any(item['handle'] == weapon['handle'] for item in placed['bag']):
        raise AssertionError('Putting the item into the open container left it in the bag')
    placed_save = request(base, prefix + '/save', binary_response=True)
    check_process, check_base = start_server()
    try:
        restored = request(check_base, '/api/games/load', placed_save, 'application/octet-stream')['state']
        if restored['container'] is None or not any(item['name'] == weapon['name'] for item in restored['container']['items']):
            raise AssertionError('Fresh-process load lost the item placed in the open container')
    finally:
        stop_server(check_process)
    taken = request(base, prefix + '/items/container/take', {'handle': weapon['handle']})
    if taken['clock'] != initial['clock'] + 300 or taken['container']['items']:
        raise AssertionError('Taking the item back did not restore its former ownership')
    closed = request(base, prefix + '/items/container/close', {})
    if closed['container'] is not None:
        raise AssertionError('Container contents did not close')
    for endpoint, body in (('open', {'handle': 65534}), ('take', {'handle': weapon['handle']})):
        try:
            request(base, prefix + '/items/container/' + endpoint, body)
        except RuntimeError as error:
            if 'HTTP 400' not in str(error):
                raise
        else:
            raise AssertionError('Inaccessible or stale container command was accepted')
    after_refusals = request(base, prefix)['state']
    if after_refusals != closed:
        raise AssertionError('Rejected container command changed the public state')
    equipped = next(slot for slot in closed['equipment'] if slot['slot'] == 2)
    if equipped['handle']:
        request(base, prefix + '/equipment/unequip', {'slot': 2})
    equipped_state = request(base, prefix + '/equipment/equip', {'handle': weapon['handle']})
    if next(slot for slot in equipped_state['equipment'] if slot['slot'] == 2)['handle'] != weapon['handle']:
        raise AssertionError('Extracted equipment did not use the existing equipment flow')
    saved = request(base, prefix + '/save', binary_response=True)
    process, fresh_base = start_server()
    try:
        fresh_loaded = request(fresh_base, '/api/games/load', saved, 'application/octet-stream')
        restored = fresh_loaded['state']
        for field in ('area', 'x', 'y', 'clock', 'level', 'health', 'mana'):
            if restored[field] != equipped_state[field]:
                raise AssertionError('Fresh-process container save changed ' + field)
        if next(slot for slot in restored['equipment'] if slot['slot'] == 2)['name'] != next(slot for slot in equipped_state['equipment'] if slot['slot'] == 2)['name']:
            raise AssertionError('Fresh-process save lost the extracted equipment')
        if restored['container'] is None or restored['container']['name'] != backed['container']['name']:
            raise AssertionError('Fresh-process loading lost the surviving logical sibling window')
        fresh_prefix = '/api/games/' + fresh_loaded['id']
        chest = next(item for item in restored['bag'] if item['canOpen'])
        opened = request(fresh_base, fresh_prefix + '/items/container/open', {'handle': chest['handle']})
        nested = next(item for item in opened['container']['items'] if item['canOpen'])
        opened = request(fresh_base, fresh_prefix + '/items/container/open', {'handle': nested['handle']})
        if opened['container']['items']:
            raise AssertionError('Fresh-process save duplicated the extracted item in its old container')
    finally:
        stop_server(process)
    direct = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    direct_prefix = '/api/games/' + direct['id']
    direct_state = direct['state']
    hand = next(item for item in direct_state['equipment'] if item['slot'] == 7)
    if hand['handle']:
        direct_state = request(base, direct_prefix + '/items/transfer', {'handle': hand['handle'], 'destination': 'bag'})
    chest = next(item for item in direct_state['bag'] if item['canOpen'])
    opened = request(base, direct_prefix + '/items/container/open', {'handle': chest['handle']})
    nested = next(item for item in opened['container']['items'] if item['canOpen'])
    opened = request(base, direct_prefix + '/items/container/open', {'handle': nested['handle']})
    weapon = next(item for item in opened['container']['items'] if not item['canOpen'])
    held = request(base, direct_prefix + '/items/transfer', {'handle': weapon['handle'], 'destination': 'hand'})
    assert held['clock'] == opened['clock'] + 100
    assert next(item for item in held['equipment'] if item['slot'] == 7)['handle'] == weapon['handle']
    assert all(item['handle'] != weapon['handle'] for item in held['container']['items'])
    equipped_session = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    equipped_prefix = '/api/games/' + equipped_session['id']
    chest = next(item for item in equipped_session['state']['bag'] if item['canOpen'])
    view = request(base, equipped_prefix + '/items/container/open', {'handle': chest['handle']})
    nested = next(item for item in view['container']['items'] if item['canOpen'])
    view = request(base, equipped_prefix + '/items/container/open', {'handle': nested['handle']})
    item = next(item for item in view['container']['items'] if item['canEquip'])
    slot = item['equipmentSlots'][0]
    equipped = request(base, equipped_prefix + '/items/transfer', {'handle': item['handle'], 'destination': 'equipment', 'slot': slot})
    assert equipped['clock'] == view['clock'] + 100
    assert next(entry for entry in equipped['equipment'] if entry['slot'] == slot)['handle'] == item['handle']
    held_save = request(base, direct_prefix + '/save', binary_response=True)
    process, fresh_base = start_server()
    try:
        restored = request(fresh_base, '/api/games/load', held_save, 'application/octet-stream')['state']
        assert next(item for item in restored['equipment'] if item['slot'] == 7)['name'] == weapon['name']
    finally:
        stop_server(process)
    return {'nestedNavigation': True, 'ordinaryExtraction': True, 'openContainerInsertion': True, 'transferTime': 100,
            'directHandTransfer': True, 'existingEquipmentFlow': True, 'freshProcessOwnershipPreserved': True}


def original_item_requests(base, save):
    """Prepared component proof: malformed selections reject before any mutation."""
    loaded=request(base,'/api/games/load',save,'application/octet-stream')
    prefix='/api/games/'+loaded['id'];state=loaded['state']
    if not state['bag']:
        hand=next((item for item in state['equipment'] if item['slot']==7 and item['handle']),None)
        if hand is None:raise AssertionError('Prepared item-input proof needs a carried item')
        state=request(base,prefix+'/items/transfer',dict(handle=hand['handle'],destination='bag'))
    bag_handle=state['bag'][0]['handle']
    selected=next(iter(state.get('useMenu',[])),dict(selectionIndex=7))['selectionIndex']
    rejected=[dict(selectionIndex=selected,handle=bag_handle),dict(handle=0),dict(handle=bag_handle),{}]
    rejected.extend(dict(selectionIndex=value) for value in (-1,65536,0.5,True,None))
    before=request(base,prefix);before_step=request(base,'/__dev/games/'+loaded['id']+'/step-state')
    for body in rejected:
        try:request(base,prefix+'/items/use',body)
        except RuntimeError as error:
            if 'HTTP 400' not in str(error):raise
        else:raise AssertionError(('Malformed original item selection was accepted',body))
        if request(base,prefix)!=before or request(base,'/__dev/games/'+loaded['id']+'/step-state')!=before_step:
            raise AssertionError(('Rejected item selection changed public state, heap or RNG',body))
    return dict(preparedComponent=True,rejectedRequests=len(rejected),unchangedState=True)


def quantity_selection(base, prepared_save):
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id']; initial=loaded['state']
    source=next(item for item in initial['bag'] if item['name'].startswith('10 pieces of '))
    state=request(base,prefix+'/items/transfer',{'handle':source['handle'],'destination':'hand'})
    assert state['quantitySelection']['maximum']==10 and state['quantitySelection']['defaultText']=='10'
    for endpoint,body,status in (('/items/quantity/resolve',{},400),('/items/quantity/resolve',{'text':3},400),('/move',{'action':1},409),('/items/drop',{'handle':source['handle']},409),('/save',None,409)):
        try:
            request(base,prefix+endpoint,body)
        except RuntimeError as error:
            assert isinstance(error.__cause__, urllib.error.HTTPError) and error.__cause__.code==status,(endpoint,str(error),status)
        else:raise AssertionError('Pending quantity command unexpectedly succeeded: '+endpoint)
        assert request(base,prefix)['state']==state
    cancelled=request(base,prefix+'/items/quantity/resolve',{'text':None})
    assert cancelled['quantitySelection'] is None and cancelled['clock']==initial['clock'] and cancelled['bag']==initial['bag']
    request(base,prefix+'/items/transfer',{'handle':source['handle'],'destination':'hand'})
    partial=request(base,prefix+'/items/quantity/resolve',{'text':'3coins'})
    assert partial['quantitySelection'] is None and partial['clock']==initial['clock']+100
    hand=next(slot for slot in partial['equipment'] if slot['slot']==7)
    assert hand['handle'] and hand['name']==source['name'].replace('10 pieces','3 pieces',1)
    assert any(item['name']==source['name'].replace('10 pieces','7 pieces',1) for item in partial['bag'])
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
        assert restored['quantitySelection'] is None and restored['clock']==partial['clock']
        assert next(slot for slot in restored['equipment'] if slot['slot']==7)['name']==hand['name']
        assert [item['name'] for item in restored['bag']]==[item['name'] for item in partial['bag']]
    finally:stop_server(process)
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id'];initial=loaded['state']
    source=next(item for item in initial['bag'] if item['name'].startswith('10 pieces of '))
    pending=request(base,prefix+'/items/drop',{'handle':source['handle']})
    assert pending['quantitySelection']['maximum']==10 and pending['clock']==initial['clock']
    exported=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
    data=bytes.fromhex(exported['data']);index=data[0xce4+(data[0x4d1c]*64+data[0x4d1d])*3]
    obj=bytes.fromhex(exported['records'][str(struct.unpack_from('<H',data,0x4960+index*2)[0])])
    floor=struct.unpack_from('<H',obj,2)[0]
    assert floor and struct.unpack_from('<H',bytes.fromhex(exported['records'][str(floor)]),36)[0]==0
    for row in range(struct.unpack_from('<H',data,0x4cbc)[0]):
        offset=0x4b60+row*17
        if data[offset+11]&1:assert struct.unpack_from('<H',data,offset+15)[0]==floor
    cancelled=request(base,prefix+'/items/quantity/resolve',{'text':None})
    assert cancelled['clock']==initial['clock'] and cancelled['bag']==initial['bag']
    request(base,prefix+'/items/drop',{'handle':source['handle']})
    dropped=request(base,prefix+'/items/quantity/resolve',{'text':'3'})
    assert dropped['clock']==initial['clock']+100 and dropped['quantitySelection'] is None
    assert any(item['name']==source['name'].replace('10 pieces','3 pieces',1) for item in dropped['ground'])
    assert any(item['name']==source['name'].replace('10 pieces','7 pieces',1) for item in dropped['bag'])
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
        assert restored['clock']==dropped['clock'] and restored['ground']==dropped['ground'] and restored['bag']==dropped['bag']
    finally:stop_server(process)
    return {'preparedComponent':True,'cancelRetainsSource':True,'partialTransfer':True,'freshProcessOwnershipPreserved':True,
            'dropGroundOwnerBeforeQuantity':True,'dropCancelRetainsOwner':True,'dropFreshProcessOwnershipPreserved':True}


def merchant_player_target_expiry(base, prepared_save):
    """Prepared player expiry, ordinary HTTP movement and shop purchase."""
    loaded = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']
    state = loaded['state']
    for action in (6, 7, 7):
        state = request(base, prefix + '/move', {'action': action})
        assert state['casting'] is None
    assert state['merchant']['type'] == 0
    item = next(item for item in state['merchant']['stock'] if 0 < item['price'] <= state['wallet'])
    purchase = request(base, prefix + '/merchant/buy', {'handle': item['handle']})
    assert purchase['purchase'] is not None
    target = request(base, prefix + '/merchant/buy/resolve', {'proceed': True})
    assert target['merchant'] is None and target['casting']['phase'] == 'target' and target['casting']['spellIndex'] == 3
    assert any(entry['handle'] == item['handle'] for entry in target['bag'])
    cancelled = request(base, prefix + '/spells/cancel', {'castId': target['casting']['id']})
    assert cancelled['casting'] is None
    saved = request(base, prefix + '/save', binary_response=True)
    process, fresh_base = start_server()
    try:
        restored = request(fresh_base, '/api/games/load', saved, 'application/octet-stream')['state']
        assert restored['clock'] == cancelled['clock']
        assert any(entry['name'] == item['name'] for entry in restored['bag'])
    finally:
        stop_server(process)
    return {'preparedPlayerExpiry': True, 'merchantPurchase': True, 'targetCancelled': True, 'freshProcessLoad': True}


def merchant_learned_casting(base):
    """Normal HTTP town commands; no generated floors or campaign retries."""
    outcomes=[]
    for index in (0,2):
        created=request(base,'/api/games',{'attributes':[45]*4,'female':False,'difficulty':0,'startingSpell':index})
        prefix='/api/games/'+created['id'];state=created['state']
        for action in (6,7,7):state=request(base,prefix+'/move',dict(action=action))
        assert state['merchant']['type']==0
        spell=next(spell for spell in state['spells'] if spell['index']==index)
        assert spell['canCast']
        before=state;raw=request(base,'/__dev/games/'+created['id']+'/step-state')['state']
        data=bytes.fromhex(raw['data']);stock=struct.unpack_from('<H',data,0x52e)[0]
        state=request(base,prefix+'/spells/cast',dict(index=index))
        assert state['mana']==before['mana']-spell['manaCost'] and state['wallet']==before['wallet']
        if index==0:
            assert state['merchant']['type']==0 and state['casting'] is None
            assert state['clock']==before['clock']+50
            assert [item['handle'] for item in state['merchant']['stock']]==[item['handle'] for item in before['merchant']['stock']]
            state=request(base,prefix+'/merchant/close',{})
        else:
            assert state['merchant'] is None and state['casting']['phase']=='target' and state['casting']['spellIndex']==2
            # Native 1058:10b8/10fc scale the queued shop-return movement, not spell time.
            move_percent=struct.unpack_from('<H',data,0x4d18)[0]
            divisor,factor=struct.unpack_from('<HH',data,0x4d14)
            move_cost=max(1,((50*move_percent)&0xffffffff)//100)&0xffff
            move_cost=max(1,((move_cost*factor)&0xffffffff)//divisor)&0xffff
            assert state['clock']==before['clock']+move_cost and (state['x'],state['y'])!=(before['x'],before['y'])
            after=request(base,'/__dev/games/'+created['id']+'/step-state')['state']
            data=bytes.fromhex(after['data'])
            assert struct.unpack_from('<H',data,0x5ae)[0]==65535 and struct.unpack_from('<H',data,0x32c)[0]==0
            assert struct.unpack_from('<I',data,0x524)[0]==before['clock']
            assert struct.unpack_from('<H',data,0x52e)[0]==stock and after['records'][str(stock)]==raw['records'][str(stock)]
            cursor=state['cursor']
            expected_client=[(before[axis]-struct.unpack_from('<H',bytes.fromhex(raw['data']),offset)[0])*32+16 for axis,offset in (('x',0x3d84),('y',0x4be8))]
            assert [cursor['clientX'],cursor['clientY']]==expected_client
            assert (state['casting']['x'],state['casting']['y'])==(before['x'],before['y'])
            clock=state['clock']
            state=request(base,prefix+'/spells/cancel',dict(castId=state['casting']['id']))
            assert state['casting'] is None and state['merchant'] is None and state['clock']==clock
        stream=request(base,prefix+'/save',binary_response=True)
        process,fresh=start_server()
        try:
            restored=request(fresh,'/api/games/load',stream,'application/octet-stream')['state']
            for key in ('area','x','y','clock','mana','health','wallet','bank'):
                assert restored[key]==state[key],key
            assert restored['merchant'] is None and restored['casting'] is None
        finally:stop_server(process)
        outcomes.append(dict(spell=index,retainedShop=index==0,closedBeforeTarget=index==2,freshProcessPreserved=True))
    return dict(outcomes=outcomes,campaignComplete=False)


def loaded_target_command(base):
    """Prepared saved target words; the chooser supplies an outside pointer, not a new cast."""
    created=request(base,'/api/games',{'attributes':[45]*4,'female':False,'difficulty':0,'startingSpell':2})
    original=created['state']
    save=bytearray(request(base,'/api/games/'+created['id']+'/save',binary_response=True))
    offset=struct.unpack_from('<H',save,12)[0]
    struct.pack_into('<HHH',save,offset+17,0x29,0x29,2)
    outcomes=[]
    for action in ('cancel','target'):
        process,fresh=start_server()
        try:
            loaded=request(fresh,'/api/games/load',bytes(save),'application/octet-stream')
            state=loaded['state'];prefix='/api/games/'+loaded['id']
            assert state['casting']['phase']=='target' and state['casting']['spellIndex']==2
            assert state['mana']==original['mana'] and state['clock']==original['clock']
            raw=request(fresh,'/__dev/games/'+loaded['id']+'/step-state')['state']
            assert struct.unpack_from('<H',bytes.fromhex(raw['data']),0x32c)[0]==0
            body={'castId':state['casting']['id']}
            if action=='target':body.update(x=state['x'],y=state['y'])
            completed=request(fresh,prefix+'/spells/'+action,body)
            assert completed['casting'] is None and completed['mana']==original['mana'] and completed['clock']==original['clock']
            stream=request(fresh,prefix+'/save',binary_response=True)
            restored=request(fresh,'/api/games/load',stream,'application/octet-stream')['state']
            assert restored['casting'] is None and restored['mana']==completed['mana'] and restored['clock']==completed['clock']
            outcomes.append(action)
        finally:stop_server(process)
    return dict(preparedComponent=True,queuedTargetNotRecast=True,freshProcessActions=outcomes,campaignComplete=False)


def pending_target_save(base):
    """Ordinary new-character cast -> save -> fresh-process load, without preparing save fields."""
    outcomes=[]
    for spell,action in ((2,'target'),(3,'cancel')):
        created=request(base,'/api/games',{'attributes':[45]*4,'female':False,'difficulty':0,'startingSpell':spell})
        prefix='/api/games/'+created['id']
        pending=request(base,prefix+'/spells/cast',{'index':spell})
        assert pending['casting']['phase']=='target'
        before=request(base,'/__dev/games/'+created['id']+'/step-state')['state']
        deferred=struct.unpack_from('<H',bytes.fromhex(before['data']),0x32e)[0]
        stream=request(base,prefix+'/save',binary_response=True)
        after=request(base,prefix)['state']
        assert after['casting']['id']==pending['casting']['id']
        assert after['mana']==pending['mana'] and after['clock']==pending['clock']
        state_offset=struct.unpack_from('<H',stream,12)[0]
        assert struct.unpack_from('<HH',stream,state_offset+19)==(0x29,spell)
        live=request(base,'/__dev/games/'+created['id']+'/step-state')['state']
        assert struct.unpack_from('<H',bytes.fromhex(live['data']),0x32e)[0]==deferred
        process,fresh=start_server()
        try:
            loaded=request(fresh,'/api/games/load',stream,'application/octet-stream')
            state=loaded['state'];restored_prefix='/api/games/'+loaded['id']
            assert state['casting']['phase']=='target' and state['casting']['spellIndex']==spell
            assert state['mana']==pending['mana'] and state['clock']==pending['clock']
            raw=request(fresh,'/__dev/games/'+loaded['id']+'/step-state')['state']
            assert struct.unpack_from('<H',bytes.fromhex(raw['data']),0x32e)[0]==0
            body={'castId':state['casting']['id']}
            if action=='target':body.update(x=state['x'],y=state['y'])
            completed=request(fresh,restored_prefix+'/spells/'+action,body)
            assert completed['casting'] is None and completed['mana']==pending['mana'] and completed['clock']==pending['clock']
            finished=request(fresh,restored_prefix+'/save',binary_response=True)
            again=request(fresh,'/api/games/load',finished,'application/octet-stream')['state']
            assert again['casting'] is None and again['mana']==completed['mana'] and again['clock']==completed['clock']
        finally:stop_server(process)
        outcomes.append(dict(spell=spell,completedWith=action,freshProcessPreserved=True))
    return dict(ordinaryPublicInputs=True,outcomes=outcomes,nativeDeferredTimeNotSerialized=True,campaignComplete=False)


def pending_point_target_save(base):
    """Ordinary pending commands survive disk bytes and a fresh HTTP server; no prepared fields."""
    outcomes=[]
    for name,action in (('open',0x0b),('close',0x16),('examine',0x1a),('disarm',0x35)):
        created=request(base,'/api/games',{'attributes':[45]*4,'female':False,'difficulty':0,'startingSpell':0})
        prefix='/api/games/'+created['id']
        pending=request(base,prefix+('/examine' if name=='examine' else '/traps/disarm' if name=='disarm' else '/move'),
                        {} if name in ('examine','disarm') else {'action':12 if name=='open' else 23})
        key='door' if name in ('open','close') else name
        assert pending[key] is not None
        stream=request(base,prefix+'/save',binary_response=True)
        offset=struct.unpack_from('<H',stream,12)[0]
        assert struct.unpack_from('<H',stream,offset+19)[0]==action
        process,fresh=start_server()
        try:
            loaded=request(fresh,'/api/games/load',stream,'application/octet-stream')
            state=loaded['state'];target='/api/games/'+loaded['id']
            assert state[key] is not None and state['mana']==pending['mana'] and state['clock']==pending['clock']
            canceled=request(fresh,target+('/examine/cancel' if name=='examine' else '/traps/disarm/cancel' if name=='disarm' else '/move'),
                             {} if name in ('examine','disarm') else {'action':21,'clientX':-1,'clientY':-1})
            assert canceled[key] is None and canceled['mana']==pending['mana'] and canceled['clock']==pending['clock']
            again=request(fresh,'/api/games/load',request(fresh,target+'/save',binary_response=True),'application/octet-stream')['state']
            assert again[key] is None and again['clock']==canceled['clock']
            resumed=request(fresh,'/api/games/load',stream,'application/octet-stream')
            state=resumed['state'];target='/api/games/'+resumed['id']
            if name in ('open','close'):
                body={'action':action,'clientX':(state['x']-state['cursor']['left'])*32+16,
                      'clientY':(state['y']-state['cursor']['top'])*32+16}
                completed=request(fresh,target+'/move',body)
            else:
                completed=request(fresh,target+('/examine/target' if name=='examine' else '/traps/disarm/target'),
                                  {'x':state['x'],'y':state['y']})
            assert completed[key] is None and completed['mana']==pending['mana'] and completed['clock']==pending['clock']
            completed_stream=request(fresh,target+'/save',binary_response=True)
            again=request(fresh,'/api/games/load',completed_stream,'application/octet-stream')['state']
            assert again[key] is None and again['clock']==completed['clock']
        finally:stop_server(process)
        outcomes.append(name)
    return dict(ordinaryPublicInputs=True,freshProcessCanceled=outcomes,freshProcessSelfTargetCompleted=outcomes,campaignComplete=False)


def timed_rest_interrupt(base, prepared_saves):
    """Original rest resumes its pending selector before observing queued input."""
    from campaign_route_rules import AnimationClockState
    compare = public_step_comparator()['_compare_public_step']
    results = []
    for action in (59, 80):
        for index, saved in prepared_saves.items():
            loaded = request(base, '/api/games/load', saved, 'application/octet-stream')
            game = loaded['id']; prefix = '/api/games/' + game; token = str(uuid.uuid4())
            def probe():
                exported = request(base, '/__dev/games/' + game + '/step-state')
                return AnimationClockState(exported['state'], exported['animationClockTrace'], game, exported['paintHost'])
            before = probe()
            pending = request(base, prefix + '/move', {'action':action, 'restRequestId':token})
            assert pending['casting']['phase'] == 'item-selection' and pending['casting']['spellIndex'] == index
            try:request(base, prefix + '/items/use', {'selectionIndex':2})
            except RuntimeError as error:assert 'HTTP 409:' in str(error)
            else:raise AssertionError('Suspended rest admitted an unrelated item command')
            assert not request(base, prefix + '/rest/interrupt', {'requestId':str(uuid.uuid4())})['accepted']
            assert request(base, prefix + '/rest/interrupt', {'requestId':token})['accepted']
            route = '/spells/identify' if index == 10 else '/spells/remove-curse'
            completed = request(base, prefix + route, {'castId':pending['casting']['id'], 'handle':None})
            after = probe()
            assert 'You are interrupted!' in completed['message']
            assert not request(base, prefix + '/rest/interrupt', {'requestId':token})['accepted']
            inputs = {'action':action, 'identifySelections' if index == 10 else 'removeCurseSelections':[None],
                      'pendingRestInput':{'kind':'keyboard', 'afterAdvances':1}}
            comparison = compare('player-rest', inputs, before, expected_state=after,
                                 expected_messages=completed['message'].splitlines())
            results.append(dict(action=action, selector=index, nativeManagedPublicMatched=True,
                                orderedRngDraws=comparison['randomDraws']))
    return results


def timed_item_selectors(base, prepared_saves, action=40, disarm=False, timed_lists=False):
    """Prepared callback records; ordinary action, modal decisions and disk restart through HTTP."""
    import campaign_route_rules as rules
    compare_native = public_step_comparator()['_compare_public_step']
    def compare(*args, **kwargs):
        try:return compare_native(*args, **kwargs)
        except AssertionError as error:
            raise AssertionError(f'timed command action={action} disarm={disarm} queue={queue} index={index} select={select}: {error}') from error
    operation = 'player-disarm' if disarm else 'queued-movement' if action == 7 else 'player-rest' if action in (59, 80) else 'player-search' if action == 42 else 'player-wait'
    outcomes = []
    for (queue, index), saved in prepared_saves.items():
        for select in (False, True):
            loaded = request(base, '/api/games/load', saved, 'application/octet-stream')
            game = loaded['id']; prefix = '/api/games/' + game
            def probe():
                exported = request(base, '/__dev/games/' + game + '/step-state')
                return rules.AnimationClockState(exported['state'], exported['animationClockTrace'], game, exported['paintHost'])
            initial = loaded['state']
            if disarm:
                target = [initial['x'] + 1, initial['y']]
                request(base, prefix + '/traps/disarm', dict(x=target[0], y=target[1]))
            before = probe()
            command_input = dict(stage='confirm', target=target) if disarm else dict(action=action)
            def command():
                return request(base, prefix + '/traps/disarm/target', dict(x=target[0], y=target[1])) if disarm else request(base, prefix + '/move', dict(action=action))
            current = (0x506 if queue == 'fast' else 0x504) if timed_lists else (0x4e1e if queue == 'player' else 0x4de0)
            if timed_lists:
                head = struct.unpack_from('<H', bytes.fromhex(before['data']), current)[0]
                restored_index = struct.unpack_from('<H', bytes.fromhex(before['records'][str(head)]), 8)[0]
            else:restored_index = struct.unpack_from('<H', bytes.fromhex(before['data']), current + 4)[0]
            if restored_index != index:
                # Native10b0:2eeb clears the live current-world parameter's pointer flag on load.
                # Retain this original input; it cannot validate the intended selector.
                assert (queue, index, restored_index) == ('world', 17, 16)
                pending = command(); paused = probe()
                if disarm:
                    assert pending['casting'] is None and struct.unpack_from('<H', bytes.fromhex(paused['data']), 0x32a)[0] == 0
                else:
                    assert pending['casting']['phase'] == 'target' and pending['casting']['spellIndex'] == 16
                comparison = compare(operation, command_input, before, expected_state=paused,
                                     expected_messages=pending['message'].splitlines())
                if disarm:
                    next_turn = request(base, prefix + '/move', {'action':40}); following = probe()
                    compare('player-wait', {'action':40}, paused, expected_state=following, expected_messages=next_turn['message'].splitlines())
                outcomes.append(dict(action=action, disarm=disarm, queue=queue, index=index, requestedSelection=select,
                                     expectedNativeLoadAlias=16, intendedSelectorHttpValidated=False,
                                     nativeManagedPublicMatched=True, orderedRngDraws=comparison['randomDraws']))
                continue
            pending = command(); paused = probe()
            assert pending['casting']['phase'] == 'item-selection' and pending['casting']['spellIndex'] == index
            assert pending['clock'] > initial['clock'] and pending['mana'] == initial['mana']
            if not disarm and action in (40, 59):assert pending['clock'] == initial['clock'] + 50
            assert (bytes.fromhex(paused['data'])[0x4eb7] & 0x40) == (0x40 if action == 80 else 0)
            if timed_lists:
                assert struct.unpack_from('<H', bytes.fromhex(paused['data']), current)[0] == head
                assert struct.unpack_from('<H', bytes.fromhex(paused['records'][str(head)]), 4)[0] == 1
            else:assert struct.unpack_from('<H', bytes.fromhex(paused['data']), current)[0] == 0
            if disarm:assert struct.unpack_from('<H', bytes.fromhex(paused['data']), 0x32a)[0] == 0x35
            compare(operation, command_input, before, expected_state=paused,
                    expected_messages=pending['message'].splitlines())
            for endpoint, body in (('/move', {'action':action}), ('/save', None), ('/items/use', {'selectionIndex':2})):
                try:request(base, prefix + endpoint, body, binary_response=endpoint == '/save')
                except RuntimeError as error:assert 'HTTP 409:' in str(error), (endpoint, str(error))
                else:raise AssertionError('Timed selector admitted ' + endpoint)
                assert probe() == paused
            targets = pending['identifyTargets' if index == 10 else 'removeCurseTargets']
            assert targets
            handle = targets[0]['handle'] if select else None
            route = '/spells/identify' if index == 10 else '/spells/remove-curse'
            completed = request(base, prefix + route, {'castId':pending['casting']['id'], 'handle':handle})
            after = probe()
            inputs = dict(command_input, **{'identifySelections' if index == 10 else 'removeCurseSelections':[0 if select else None]})
            comparison = compare(operation, inputs, before, expected_state=after,
                                 expected_messages=completed['message'].splitlines())
            assert completed['casting'] is None and completed['clock'] >= pending['clock']
            if action in (40, 42):assert completed['clock'] == pending['clock'] and completed['mana'] == initial['mana']
            assert bytes.fromhex(after['data'])[0x4eb7] & 0x40 == 0
            if disarm:assert struct.unpack_from('<H', bytes.fromhex(after['data']), 0x32a)[0] == 0
            stream = request(base, prefix + '/save', binary_response=True)
            with tempfile.TemporaryDirectory(prefix='cotw-timed-selector-restart-') as directory:
                path = Path(directory) / 'completed.sav'; path.write_bytes(stream)
                process, fresh = start_server()
                try:
                    resumed = request(fresh, '/api/games/load', path.read_bytes(), 'application/octet-stream')
                    restored = request(fresh, '/__dev/games/' + resumed['id'] + '/step-state')['state']
                    original_data, restored_data = bytes.fromhex(after['data']), bytes.fromhex(restored['data'])
                    length = 2 if timed_lists else 10
                    assert restored_data[current:current + length] == original_data[current:current + length]
                    assert resumed['state']['casting'] is None
                    for field in ('area', 'clock', 'health', 'mana', 'level', 'x', 'y'):
                        assert resumed['state'][field] == completed[field], field
                    def weapon_flags(state):
                        data = bytes.fromhex(state['data']); player = struct.unpack_from('<H', data, 0x4dea)[0]
                        weapon = struct.unpack_from('<H', bytes.fromhex(state['records'][str(player)]), 43 + 2 * 5)[0]
                        return bytes.fromhex(state['records'][str(weapon)])[9]
                    assert weapon_flags(restored) == weapon_flags(after)
                finally:stop_server(process)
            outcomes.append(dict(action=action, disarm=disarm, queue=queue, index=index, selected=select, nativeManagedPublicMatched=True,
                                 freshProcessPersistence=True, orderedRngDraws=comparison['randomDraws'], saveBytes=len(stream)))
    return dict(preparedComponent=True, suppliedProducerReachability=False, campaignComplete=False, outcomes=outcomes)


def pending_door_action_save(base, prepared_save):
    """Prepared original floor/near-door position; real pending command, disk restart and action."""
    import campaign_route_rules as rules
    compare = public_step_comparator()['_compare_public_step']
    loaded = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    scene = request(base, '/api/games/' + loaded['id'] + '/scene')['scene']
    width, height = scene['width'], scene['height']
    candidates = []
    for index, cell in enumerate(scene['cells']):
        if cell['terrain'] not in (16, 17):continue
        x, y = index % width, index // width
        for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            px, py = x + dx, y + dy
            if 0 <= px < width and 0 <= py < height:
                neighbor = scene['cells'][py * width + px]
                if neighbor['terrain'] in (1, 2) and neighbor['objectIndex'] == 0:
                    candidates.append(((x, y), (px, py), cell['terrain']))
    assert candidates, 'Composed original floor has no door with an empty adjacent floor; retain input'
    target, position, terrain = candidates[0]
    # Documented component preparation, never a campaign route or runtime admission.
    current = bytearray(prepared_save)
    current[128 + 0x34], current[128 + 0x35] = position[1], position[0]
    current = bytes(current)
    actions = ((22, 16), (11, 17)) if terrain == 17 else ((11, 17), (22, 16))
    outcomes = []
    for action, expected_terrain in actions:
        loaded = request(base, '/api/games/load', current, 'application/octet-stream')
        prefix = '/api/games/' + loaded['id']
        pending = request(base, prefix + '/move', {'action':12 if action == 11 else 23})
        assert pending['door'] is not None
        stream = request(base, prefix + '/save', binary_response=True)
        with tempfile.TemporaryDirectory(prefix='cotw-door-target-restart-') as directory:
            path = Path(directory) / 'pending.sav'; path.write_bytes(stream)
            process, fresh = start_server()
            try:
                resumed = request(fresh, '/api/games/load', path.read_bytes(), 'application/octet-stream')
                game = resumed['id']; state = resumed['state']; prefix = '/api/games/' + game
                assert state['door'] is not None and state['clock'] == pending['clock']
                def probe():
                    exported = request(fresh, '/__dev/games/' + game + '/step-state')
                    return rules.AnimationClockState(exported['state'], exported['animationClockTrace'], game, exported['paintHost'])
                before = probe()
                client = [(target[0] - state['cursor']['left']) * 32 + 16,
                          (target[1] - state['cursor']['top']) * 32 + 16]
                completed = request(fresh, prefix + '/move', {'action':action, 'clientX':client[0], 'clientY':client[1]})
                after = probe()
                comparison = compare('cursor-command', dict(action=action, screenPoint=client, clientOrigin=[0, 0]),
                                     before, expected_state=after, expected_messages=completed['message'].splitlines())
                cell = 0xce2 + (target[1] * 64 + target[0]) * 3
                assert completed['door'] is None and bytes.fromhex(after['data'])[cell] == expected_terrain
                current = request(fresh, prefix + '/save', binary_response=True)
                path.write_bytes(current)
                stop_server(process); process, fresh = start_server()
                again = request(fresh, '/api/games/load', path.read_bytes(), 'application/octet-stream')
                raw = request(fresh, '/__dev/games/' + again['id'] + '/step-state')['state']
                assert bytes.fromhex(raw['data'])[cell] == expected_terrain and again['state']['door'] is None
                for field in ('area', 'clock', 'health', 'mana', 'level', 'x', 'y'):
                    assert again['state'][field] == completed[field], field
                outcomes.append(dict(action=action, terrain=expected_terrain, orderedRngDraws=comparison['randomDraws'],
                                     saveBytes=len(current), saveSha256=hashlib.sha256(current).hexdigest()))
            finally:stop_server(process)
    return dict(preparedComponent=True, campaignComplete=False, nativeManagedPublicMatched=True,
                freshProcessPendingAndCompleted=True, outcomes=outcomes)


def pending_disarm_action_save(base, prepared_save):
    """Actual saved Disarm confirmation; original36 begin is not replayed by the oracle."""
    from check_public_save_restart import ROOT, DLL
    loaded = request(base, '/api/games/load', prepared_save, 'application/octet-stream')
    prefix = '/api/games/' + loaded['id']; initial = loaded['state']
    target = [initial['x'] + 1, initial['y']]
    pending = request(base, prefix + '/traps/disarm', {'x':target[0], 'y':target[1]})
    stream = request(base, prefix + '/save', binary_response=True)
    with tempfile.TemporaryDirectory(prefix='cotw-disarm-target-restart-') as directory:
        path = Path(directory) / 'pending.sav'; path.write_bytes(stream)
        process, fresh = start_server()
        try:
            resumed = request(fresh, '/api/games/load', path.read_bytes(), 'application/octet-stream')
            prefix = '/api/games/' + resumed['id']; state = resumed['state']
            assert state['disarm'] is not None and state['clock'] == pending['clock']
            before = request(fresh, '/__dev/games/' + resumed['id'] + '/step-state')['state']
            data = bytes.fromhex(before['data']); cell = 0xce2 + (target[1] * 64 + target[0]) * 3
            assert struct.unpack_from('<H', data, 0x32a)[0] == 0x35 and data[cell] in (0x22, 0x3d, 0xa1)
            completed = request(fresh, prefix + '/traps/disarm/target', {'x':target[0], 'y':target[1]})
            after = request(fresh, '/__dev/games/' + resumed['id'] + '/step-state')['state']
            line = json.dumps(dict(operation='player-disarm', state=before, input=dict(stage='confirm', target=target))) + '\n'
            result = subprocess.run([str(ROOT / 'analysis/venv/bin/python'), str(ROOT / 'analysis/turn_driver.py')],
                                    input=line, text=True, capture_output=True, check=True)
            native = json.loads(result.stdout)
            managed_result = subprocess.run(['dotnet', str(DLL), '--turn-driver'],
                                            input=line, text=True, capture_output=True, check=True)
            managed = json.loads(managed_result.stdout)
            assert 'error' not in native and 'error' not in managed, (native, managed)
            assert not managed['evidenceReads'] and managed['unsupported'] is None
            assert native['oracleContract'] == 'whole-native-1038:04a4-disarm-confirm-35'
            assert native['messages'] == managed['messages'] == completed['message'].splitlines()
            assert native['randomDraws'] == managed['randomDraws']
            assert bytes.fromhex(native['state']['data'])[:0x6000] == bytes.fromhex(managed['state']['data'])[:0x6000] == bytes.fromhex(after['data'])[:0x6000]
            for field in ('records', 'nextHandle'):assert native['state'][field] == managed['state'][field] == after[field], field
            assert completed['disarm'] is None and completed['clock'] == state['clock'] + 600
            cleared = {0x22:1, 0x3d:2, 0xa1:3}[data[cell]]
            final_data = bytes.fromhex(after['data']); assert final_data[cell] == cleared
            saved = request(fresh, prefix + '/save', binary_response=True); path.write_bytes(saved)
            stop_server(process); process, fresh = start_server()
            again = request(fresh, '/api/games/load', path.read_bytes(), 'application/octet-stream')
            raw = request(fresh, '/__dev/games/' + again['id'] + '/step-state')['state']
            fresh_data = bytes.fromhex(raw['data'])
            assert fresh_data[cell:cell + 2] == final_data[cell:cell + 2]
            assert fresh_data[0x4d06:0x4d0e] == final_data[0x4d06:0x4d0e]
            assert again['state']['disarm'] is None
            for field in ('area', 'clock', 'health', 'mana', 'level', 'x', 'y'):
                assert again['state'][field] == completed[field], field
        finally:stop_server(process)
    return dict(preparedComponent=True, campaignComplete=False, nativeManagedPublicMatched=True,
                confirmationWithoutBegin=True, trapCleared=True, freshProcessPendingAndCompleted=True,
                orderedRngScope='native and managed drivers; HTTP final state and messages',
                orderedRngDraws=len(native['randomDraws']), saveBytes=len(saved), saveSha256=hashlib.sha256(saved).hexdigest())


def carried_merchant_identification(base):
    """Bounded new-character town service checks; not campaign acceptance."""
    sources=[]
    for source in ('equipment','hand','bag'):
        created=request(base,'/api/games',{'attributes':[45]*4,'female':False,'difficulty':0,'startingSpell':0})
        prefix='/api/games/'+created['id'];state=created['state']
        weapon=next(item for item in state['equipment'] if item['slot']==2 and item['handle'])
        handle=weapon['handle']
        if source!='equipment':
            state=request(base,prefix+'/items/transfer',dict(handle=handle,destination=source))
        for action in (1,1,1,1,7,7,7):state=request(base,prefix+'/move',dict(action=action))
        assert state['merchant']['type']==2
        target=next(item for item in (state['bag'] if source=='bag' else state['equipment']) if item['handle']==handle)
        assert target['canIdentify'] and target['identificationFee']==500
        clock=state['clock'];wallet=state['wallet']
        for proceed in (False,True):
            state=request(base,prefix+'/merchant/identify',dict(handle=handle))
            assert state['identification']['handle']==handle and state['identification']['fee']==500
            assert state['clock']==clock and state['wallet']==wallet
            state=request(base,prefix+'/merchant/identify/resolve',dict(proceed=proceed))
            assert state['identification'] is None and state['clock']==clock
            assert state['wallet']==wallet-(500 if proceed else 0)
            assert any(item['handle']==handle for item in (state['bag'] if source=='bag' else state['equipment']))
        sources.append(source)
        state=request(base,prefix+'/merchant/close',{})
        stream=request(base,prefix+'/save',binary_response=True)
        process,fresh=start_server()
        try:
            restored=request(fresh,'/api/games/load',stream,'application/octet-stream')['state']
            assert restored['wallet']==state['wallet'] and restored['clock']==state['clock']
            assert [(item['name'],item.get('slot')) for item in (restored['bag'] if source=='bag' else restored['equipment'])] == [(item['name'],item.get('slot')) for item in (state['bag'] if source=='bag' else state['equipment'])]
        finally:stop_server(process)
    return dict(sources=sources,knownItemCharged=True,noOwnershipOrClockChange=True,freshProcessPreserved=True,campaignComplete=False)


def restored_sage_default_fee(base):
    """Original-factory items and distinct restored sage stock; no campaign claim."""
    from turn_driver import step
    outcomes = []
    for kind, subtype, cursed_hand in ((19, 0, False), (20, 1, False), (19, 0, True), (20, 1, True)):
        created = request(base, '/api/games', dict(attributes=[45] * 4, female=False, startingSpell=0, difficulty=0))
        state = request(base, '/__dev/games/' + created['id'] + '/step-state')['state']
        made = step(dict(operation='item-factory', state=state,
                         input=dict(kind=kind, subtype=subtype, mode=64, depth=3, attachToBag=True)))
        state = made['state']; handle = made['result']
        if cursed_hand:
            records = dict(state['records']); item = bytearray.fromhex(records[str(handle)])
            item[9] = (item[9] & ~6) | 4; records[str(handle)] = item.hex()
            state = dict(state, records=records)
        data = bytearray.fromhex(state['data']); records = dict(state['records'])
        player = struct.unpack_from('<H', data, 0x4dea)[0]
        bag = struct.unpack_from('<H', bytes.fromhex(records[str(player)]), 108)[0]
        stock = bytearray.fromhex(records[str(bag)])
        stock_item = state['nextHandle']; stock_owner = stock_item + 2
        records[str(stock_item)] = records[str(handle)]
        struct.pack_into('<H', stock, 36, 1); stock[40:] = bytes(len(stock) - 40)
        struct.pack_into('<H', stock, 43, stock_item); records[str(stock_owner)] = stock.hex()
        struct.pack_into('<H', data, 0x54a, stock_owner)
        prepare = dict(operation='scene', state=dict(state, data=data.hex(), records=records, nextHandle=stock_owner + 2),
                       input=dict(exportSave=True))
        completed = subprocess.run(['dotnet', str(DLL), '--turn-driver'], cwd=ROOT, input=json.dumps(prepare) + '\n',
                                   text=True, capture_output=True, check=True)
        prepared = json.loads(completed.stdout)
        if 'save' not in prepared: raise AssertionError(('Sage preparation failed', kind, cursed_hand, prepared))
        save = base64.b64decode(prepared['save'], validate=True)
        loaded = request(base, '/api/games/load', save, 'application/octet-stream')
        game = loaded['id']; prefix = '/api/games/' + game
        if cursed_hand:
            handle = loaded['state']['bag'][0]['handle']
            request(base, prefix + '/items/transfer', dict(handle=handle, destination='hand'))
        for action in (1, 1, 1, 1, 7, 7, 7):
            current = request(base, prefix + '/move', dict(action=action))
        assert current['merchant']['type'] == 2 and len(current['merchant']['stock']) == 1
        target = next(item for item in current['equipment'] if item['slot'] == 7) if cursed_hand else current['bag'][0]
        handle = target['handle']; fee = (7 << 16 if cursed_hand else 0) | (kind - 1)
        assert target['canIdentify'] and target['identificationFee'] == fee
        for proceed in (False, True):
            before = request(base, '/__dev/games/' + game + '/step-state')['state']
            native = step(dict(operation='merchant-identify', state=before, input=dict(handle=handle, proceed=proceed)))
            pending = request(base, prefix + '/merchant/identify', dict(handle=handle))
            assert pending['identification']['fee'] == native['identificationDialog']['fee'] == fee
            assert pending['identification']['text'] == native['identificationDialog']['text']
            wallet = current['wallet']; clock = current['clock']
            current = request(base, prefix + '/merchant/identify/resolve', dict(proceed=proceed))
            after = request(base, '/__dev/games/' + game + '/step-state')['state']
            assert current['wallet'] == wallet - (fee if proceed and wallet >= fee else 0) and current['clock'] == clock
            assert after['records'][str(handle)] == native['state']['records'][str(handle)] and not native['randomDraws']
            before_data = bytes.fromhex(before['data']); player = struct.unpack_from('<H', before_data, 0x4dea)[0]
            inventory = bytes.fromhex(before['records'][str(player)])
            purse = struct.unpack_from('<H', inventory, 113)[0]; coins = bytes.fromhex(before['records'][str(purse)])
            for owned in [purse] + [struct.unpack_from('<H', coins, 43 + i * 5)[0] for i in range(4)]:
                assert after['records'][str(owned)] == native['state']['records'][str(owned)]
        current = request(base, prefix + '/merchant/close', {})
        saved = request(base, prefix + '/save', binary_response=True)
        process, fresh = start_server()
        try:
            restored = request(fresh, '/api/games/load', saved, 'application/octet-stream')['state']
            assert restored['wallet'] == current['wallet'] and restored['clock'] == current['clock']
            for field in ('bag', 'equipment'):
                assert [item['name'] for item in restored[field]] == [item['name'] for item in current[field]]
        finally:
            stop_server(process)
        outcomes.append(dict(kind=kind, cursedHand=cursed_hand, fee=fee))
    return dict(factoryKinds=outcomes, nonemptyDistinctStock=True, feeItemAndPurseMatchNative=True,
                freshProcessPreserved=True, nativeWindowHostEquivalent=False, campaignComplete=False)


def rune_ignored_arguments(base, prepared_save):
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    saved=request(base,'/api/games/'+loaded['id']+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
        game=restored['id'];prefix='/api/games/'+game
        def probe():
            exported=request(fresh_base,'/__dev/games/'+game+'/step-state')
            return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],game,exported['paintHost'])
        assert struct.unpack_from('<5H',bytes.fromhex(probe()['data']),0x4e1e)==(1,127,65535,0x1234,0xabcd)
        for _ in range(30):
            before=probe();state=request(fresh_base,prefix+'/move',{'action':40});after=probe()
            compare('player-wait',dict(action=40),before,expected_state=after,expected_messages=state['message'].splitlines())
            if struct.unpack_from('<H',bytes.fromhex(after['data']),0x4e1e)[0]==0:break
        else:raise AssertionError('Saved nonzero Rune callback did not expire through ordinary Wait')
        assert state['area']==restored['state']['area']==0 and state['message']
        assert struct.unpack_from('<H',bytes.fromhex(after['data']),0x508)[0]==0
    finally:stop_server(process)
    return dict(preparedComponent=True,nonzeroArgumentsPreservedAcrossRestart=True,blockedExpiryMatchedNative=True)


def delayed_learning(base, prepared_save):
    """Prepared descriptor, not a claim about a shipped scheduled-item producer."""
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    game=loaded['id'];prefix='/api/games/'+game
    def probe(address,identifier):
        exported=request(address,'/__dev/games/'+identifier+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],identifier,exported['paintHost'])
    before=probe(base,game)
    consumed=request(base,prefix+'/items/use',{'selectionIndex':7})
    compare('item-use-command',dict(selectionIndex=7),before,expected_state=probe(base,game),expected_messages=consumed['message'].splitlines())
    assert all(spell['index']!=17 for spell in consumed['spells'])
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
        game=restored['id'];prefix='/api/games/'+game;state=restored['state']
        assert all(spell['index']!=17 for spell in state['spells'])
        for _ in range(30):
            before=probe(fresh_base,game)
            state=request(fresh_base,prefix+'/move',{'action':40})
            compare('player-wait',dict(action=40),before,expected_state=probe(fresh_base,game),expected_messages=state['message'].splitlines())
            if any(spell['index']==17 for spell in state['spells']):break
        else:raise AssertionError('Scheduled learning did not expire after fresh-process load')
        assert 'learn' in state['message'].lower()
    finally:stop_server(process)
    return dict(preparedComponent=True,sourceConsumedBeforeLearning=True,freshProcessExpiryMatchedNative=True)


def delayed_item_target(base, prepared_save):
    """Exercise a synthetic scheduled descriptor through public inputs and restart."""
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id']
    state=request(base,prefix+'/items/use',{'selectionIndex':7})
    assert state['casting'] is None
    stream=request(base,prefix+'/save',binary_response=True)
    process,fresh=start_server()
    try:
        restored=request(fresh,'/api/games/load',stream,'application/octet-stream')
        prefix='/api/games/'+restored['id']
        for _ in range(30):
            state=request(fresh,prefix+'/move',{'action':40})
            if state['casting'] is not None:break
        else:raise AssertionError('Scheduled item target did not open after fresh-process load')
        assert state['casting']['phase']=='target' and state['casting']['spellIndex']==3
        state=request(fresh,prefix+'/spells/target',{'castId':state['casting']['id'],'x':state['x'],'y':state['y']})
        assert state['casting'] is None
        stream=request(fresh,prefix+'/save',binary_response=True)
        restored=request(fresh,'/api/games/load',stream,'application/octet-stream')['state']
        assert restored['casting'] is None and restored['clock']==state['clock']
    finally:stop_server(process)
    return dict(preparedComponent=True,publicTargetCompleted=True,freshProcessPreserved=True)


def delayed_item_selectors(base, prepared_saves):
    """Native and public item command, expiry and selector outcomes."""
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    outcomes=[]
    for index, prepared_save in prepared_saves.items():
        for select in (False, True):
            loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
            game=loaded['id'];prefix='/api/games/'+game
            def probe():
                exported=request(base,'/__dev/games/'+game+'/step-state')
                return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],game,exported['paintHost'])
            before=probe()
            used=request(base,prefix+'/items/use',{'selectionIndex':7})
            compare('item-use-command',dict(selectionIndex=7),before,expected_state=probe(),expected_messages=used['message'].splitlines())
            for _ in range(30):
                before=probe();pending=request(base,prefix+'/move',{'action':40});paused=probe()
                compare('player-wait',dict(action=40),before,expected_state=paused,expected_messages=pending['message'].splitlines())
                if pending['casting'] is not None:break
            else:raise AssertionError('Scheduled item selector did not open')
            assert pending['casting']['phase']=='item-selection' and pending['casting']['spellIndex']==index
            targets=pending['identifyTargets' if index==10 else 'removeCurseTargets']
            assert targets
            route='/spells/identify' if index==10 else '/spells/remove-curse'
            completed=request(base,prefix+route,{'castId':pending['casting']['id'],'handle':targets[0]['handle'] if select else None})
            field='identifySelections' if index==10 else 'removeCurseSelections'
            after=probe()
            compare('player-wait',dict(action=40,**{field:[0 if select else None]}),before,expected_state=after,expected_messages=completed['message'].splitlines())
            assert completed['casting'] is None
            item=bytes.fromhex(after['records'][str(targets[0]['handle'])])
            assert (item[9] & (1 if index==10 else 7)) == ((1 if index==10 else 7) if select else (0 if index==10 else 5))
            outcomes.append(dict(index=index,selected=select))
    return dict(preparedComponent=True,nativeManagedPublicMatched=True,outcomes=outcomes)


def pending_teleport_restart(base, prepared_saves):
    """Prepared player/timed callbacks and a separate native world-format alias control."""
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    outcomes=[]
    for pointer,saved in prepared_saves.items():
        loaded=request(base,'/api/games/load',saved,'application/octet-stream')
        if pointer==0x4de0:
            state=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
            assert struct.unpack_from('<H',bytes.fromhex(state['data']),pointer+4)[0]==24
            outcomes.append(dict(pointer=pointer,nativeFormatAlias=24,teleportExecuted=False))
            continue
        pending=request(base,'/api/games/'+loaded['id']+'/save',binary_response=True)
        with tempfile.TemporaryDirectory(prefix='cotw-pending-teleport-') as directory:
            path=Path(directory)/'pending.sav';path.write_bytes(pending)
            process,fresh=start_server()
            try:
                loaded=request(fresh,'/api/games/load',path.read_bytes(),'application/octet-stream')
                game=loaded['id'];prefix='/api/games/'+game
                def probe():
                    exported=request(fresh,'/__dev/games/'+game+'/step-state')
                    return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],game,exported['paintHost'])
                before=probe();data=bytes.fromhex(before['data'])
                index=(struct.unpack_from('<H',data,pointer+4)[0] if pointer==0x4e1e else
                       struct.unpack_from('<H',bytes.fromhex(before['records'][str(struct.unpack_from('<H',data,pointer)[0])]),8)[0])
                assert index==25,(pointer,index)
                state=request(fresh,prefix+'/move',dict(action=40));after=probe()
                compare('player-wait',dict(action=40),before,expected_state=after,expected_messages=state['message'].splitlines())
                assert struct.unpack_from('<H',bytes.fromhex(after['data']),pointer)[0]==0
                assert state['casting'] is None and not state['deathReason']
                completed=request(fresh,prefix+'/save',binary_response=True)
                path=Path(directory)/'completed.sav';path.write_bytes(completed)
            finally:stop_server(process)
            process,fresh=start_server()
            try:
                restored=request(fresh,'/api/games/load',path.read_bytes(),'application/octet-stream')
                for field in ('x','y','health','mana','level','clock','wallet'):
                    assert restored['state'][field]==state[field],(pointer,field)
                exported=request(fresh,'/__dev/games/'+restored['id']+'/step-state')['state']
                assert struct.unpack_from('<H',bytes.fromhex(exported['data']),pointer)[0]==0
            finally:stop_server(process)
        outcomes.append(dict(pointer=pointer,pendingIndex=25,nativeManagedPublicMatched=True,
                             freshProcessBeforeAndAfterExpiry=True,saveBytes=len(completed),
                             saveSha256=hashlib.sha256(completed).hexdigest(),preparedComponent=True,campaignComplete=False))
    return outcomes


def delayed_sleep(base, prepared_save):
    """Prepared scheduled descriptor; no shipped scheduled143 producer is claimed."""
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    def probe(address,game):
        exported=request(address,'/__dev/games/'+game+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],game,exported['paintHost'])
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    game=loaded['id'];before=probe(base,game)
    consumed=request(base,'/api/games/'+game+'/items/use',{'selectionIndex':7})
    compare('item-use-command',dict(selectionIndex=7),before,expected_state=probe(base,game),expected_messages=consumed['message'].splitlines())
    saved=request(base,'/api/games/'+game+'/save',binary_response=True)
    with tempfile.TemporaryDirectory(prefix='cotw-delayed-sleep-') as directory:
        path=Path(directory)/'pending.sav';path.write_bytes(saved)
        process,fresh=start_server()
        try:
            loaded=request(fresh,'/api/games/load',path.read_bytes(),'application/octet-stream')
            game=loaded['id'];expired=False
            for _ in range(30):
                before=probe(fresh,game)
                state=request(fresh,'/api/games/'+game+'/move',{'action':40})
                after=probe(fresh,game)
                compare('player-wait',dict(action=40),before,expected_state=after,expected_messages=state['message'].splitlines())
                if struct.unpack_from('<H',bytes.fromhex(after['data']),0x4e1e)[0]==0:
                    assert 'You fall asleep!' in state['message']
                    assert state['clock']==struct.unpack_from('<I',bytes.fromhex(before['data']),0x3cfa)[0]+650
                    assert struct.unpack_from('<H',bytes.fromhex(after['data']),0x32c)[0]==0
                    expired=True;break
            assert expired,'Scheduled Sleep did not expire after fresh-process load'
            request(fresh,'/api/games/'+game+'/save',binary_response=True)
        finally:stop_server(process)
    return dict(preparedComponent=True,freshProcessExpiryMatchedNative=True,queuedSleepTime=600,campaignComplete=False)


def sleep_scroll(base, prepared_save):
    """Original factory descriptor through public Use; not an earned campaign item."""
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id'];before=loaded['state']
    hand=next(item for item in before['equipment'] if item['slot']==7)
    selected=next(item for item in before['useMenu'] if item['handle']==hand['handle'])
    assert selected['enabled']
    used=request(base,prefix+'/items/use',{'selectionIndex':selected['selectionIndex']})
    assert used['clock']==before['clock']+700 and used['casting'] is None and used['story'] is None
    assert 'You fall asleep!' in used['message']
    assert next(item for item in used['equipment'] if item['slot']==7)['handle']==0
    stream=request(base,prefix+'/save',binary_response=True)
    restored=request(base,'/api/games/load',stream,'application/octet-stream')['state']
    for field in ('clock','area','x','y','health','mana','casting','story'):assert restored[field]==used[field],field
    return dict(originalFactory=True,ordinaryAndQueuedTime=700,consumed=True,saveReload=True,campaign=False)


def active_weapon(base, prepared_save):
    """Original factory cooldown descriptor through public Use, not a campaign item."""
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id'];before=loaded['state']
    hand=next(item for item in before['equipment'] if item['slot']==7)
    selected=next(item for item in before['useMenu'] if item['handle']==hand['handle'])
    assert selected['enabled']
    def probe():
        exported=request(base,'/__dev/games/'+loaded['id']+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],loaded['id'],exported['paintHost'])
    native_before=probe()
    used=request(base,prefix+'/items/use',{'selectionIndex':selected['selectionIndex']})
    for _ in range(512):
        frame=used.get('casting')
        if not frame or frame['phase']!='animation':break
        time.sleep(1/60)
        used=request(base,prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
    else:raise AssertionError('Active weapon animation did not complete')
    compare('item-use-command',dict(selectionIndex=selected['selectionIndex']),native_before,expected_state=probe(),
            expected_messages=used['message'].splitlines())
    assert used['clock']==before['clock']+100 and used['casting'] is None
    assert next(item for item in used['equipment'] if item['slot']==7)['handle']==hand['handle']
    assert not next(item for item in used['useMenu'] if item['handle']==hand['handle'])['enabled']
    stream=request(base,prefix+'/save',binary_response=True)
    restored=request(base,'/api/games/load',stream,'application/octet-stream')['state']
    for field in ('clock','area','x','y','health','mana','equipment','useMenu'):assert restored[field]==used[field],field
    return dict(originalFactory=True,nativeManagedPublicMatched=True,retained=True,cooldown=True,saveReload=True,campaign=False)


def missing_cache_fallback(prepared_save):
    """Resume a native-format save produced after the missing-file Rune fallback."""
    compare=public_step_comparator()['_compare_public_step']
    table=struct.unpack_from('<H',prepared_save,28)[0];descriptor=table+23*4+9*36+6
    memory,disk=struct.unpack_from('<HH',prepared_save,descriptor)
    assert memory and disk==65535
    process,base=start_server()
    try:
        loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id'];initial=loaded['state'];assert initial['area']==9
        def probe():return request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        before=probe();assert struct.unpack_from('<HH',bytes.fromhex(before['data']),0x3d8c+9*36)==(0,0)
        completed=request(base,prefix+'/move',{'action':40})
        after=probe()
        compare('player-wait',dict(action=40),before,expected_state=after,expected_messages=completed['message'].splitlines())
        assert completed['clock']==initial['clock']+50
        stream=request(base,prefix+'/save',binary_response=True)
        saved_state=probe()
        assert struct.unpack_from('<HH',bytes.fromhex(saved_state['data']),0x3d8c+9*36)==(0,0)
        assert saved_state['levelCaches']['memory']==before['levelCaches']['memory']
    finally:stop_server(process)
    process,base=start_server()
    try:
        loaded=request(base,'/api/games/load',stream,'application/octet-stream');restored=loaded['state']
        for field in ('clock','area','x','y','health','mana','level','equipment','bag','spells'):
            assert restored[field]==completed[field],field
        final=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        assert final['levelCaches']['memory']==before['levelCaches']['memory']
        assert final['levelCaches']['disk']==before['levelCaches']['disk']
    finally:stop_server(process)
    return dict(preparedComponent=True,dualDescriptorLoad=True,activeCacheConsumed=True,postSaveCacheReleased=True,
                nativeManagedPublicWaitMatched=True,inactiveCachesPreserved=True,freshProcessSaveReload=True,campaign=False)


def highway_modal(base, prepared_save):
    """Prepared event19 operation, not a shipped opening object or campaign run."""
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id'];before=loaded['state']
    assert before['area']==0 and before['story'] is None
    scene=request(base,prefix+'/scene')['scene']
    target=next(obj['position'] for obj in scene['objects'] if obj['state'][5]>>2==19)
    directions=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
    action=directions.index((target['x']-before['x'],target['y']-before['y']))+1
    pending=request(base,prefix+'/move',{'action':action})
    assert pending['area']==0 and pending['story']['id']==0x36b
    assert pending['clock']==(before['clock']+0xd2f00)&0xffffffff
    for path,body in (('/save',None),('/move',{'action':40}),('/run',{'action':3})):
        try:request(base,prefix+path,body)
        except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==409
        else:raise AssertionError('Highway modal admitted '+path)
        assert request(base,prefix)['state']==pending
    completed=request(base,prefix+'/story/close',{})
    assert completed['area']==1 and completed['story'] is None and completed['clock']>pending['clock']
    try:request(base,prefix+'/story/close',{})
    except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==400
    else:raise AssertionError('Highway acknowledgement ran twice')
    assert request(base,prefix)['state']==completed
    stream=request(base,prefix+'/save',binary_response=True)
    restored=request(base,'/api/games/load',stream,'application/octet-stream')['state']
    for field in ('area','x','y','clock','health','mana','story'):assert restored[field]==completed[field],field
    return dict(sourceAreaAtModal=0,areaAfterAcknowledgement=1,blockedInputAndSave=True,exactlyOnce=True,saveReload=True,campaign=False)


def rune_cached_entry_choice(base, prepared_save, animation=False):
    """Prepared cached experience; original Rune factory item, public Use/Wait/choice and fresh-process persistence."""
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    game=loaded['id'];prefix='/api/games/'+game;state=loaded['state']
    assert state['area']==0 and state['level']==1 and state['spellChoice'] is None
    options=request(base,prefix+'/options',{})
    checks=options['gameplayOptions']['checks'];checks[4]=animation
    state=request(base,prefix+'/options/resolve',{'checks':checks})
    def probe():
        exported=request(base,'/__dev/games/'+game+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],game,exported['paintHost'])
    held=next(item['handle'] for item in state['equipment'] if item['slot']==7)
    selected=next(item for item in state['useMenu'] if item['handle']==held)
    before=probe();operation='item-use-command';inputs={'selectionIndex':selected['selectionIndex']}
    state=request(base,prefix+'/items/use',inputs);after=probe()
    compare(operation,inputs,before,expected_state=after,expected_messages=state['message'].splitlines())
    for waits in range(30):
        if state['spellChoice'] is not None:break
        before=probe();operation='player-wait';inputs={'action':40}
        state=request(base,prefix+'/move',inputs);after=probe()
        compare(operation,inputs,before,expected_state=after,expected_messages=state['message'].splitlines())
    if state['spellChoice'] is None:raise AssertionError('Original Rune did not reach its cached experience choice within30ordinary Wait inputs')
    assert state['area']==3 and state['level']==2
    raw=bytes.fromhex(after['data'])
    assert struct.unpack_from('<3H',raw,0x4e1e)==(0,127,0) and struct.unpack_from('<H',raw,0x508)[0]==1
    for route,body,status in (('/move',{'action':40},409),('/save',None,409),('/spells/learn',{'index':999},400)):
        try:request(base,prefix+route,body,binary_response=route=='/save')
        except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status
        else:raise AssertionError('Pending Rune cached entry admitted '+route)
        assert probe()==after
    choice=state['spellChoice']['choices'][0]['index']
    completed=request(base,prefix+'/spells/learn',{'index':choice});finished=probe()
    compare(operation,dict(inputs,spellChoices=[choice]),before,expected_state=finished,expected_messages=completed['message'].splitlines())
    assert completed['area']==3 and completed['spellChoice'] is None
    assert struct.unpack_from('<H',bytes.fromhex(finished['data']),0x508)[0]==0
    assert next(item['handle'] for item in completed['equipment'] if item['slot']==7)==0
    stream=request(base,prefix+'/save',binary_response=True)
    process,fresh=start_server()
    try:
        restored=request(fresh,'/api/games/load',stream,'application/octet-stream')['state']
        for field in ('area','clock','health','mana','level','x','y','spells'):assert restored[field]==completed[field],field
        assert restored['spellChoice'] is None
    finally:stop_server(process)
    return dict(preparedComponent=True,animation=animation,originalRuneUse=True,ordinaryWaitReachedNestedChoice=True,
                nativeManagedPublicMatched=True,pendingCommandsAtomic=True,freshProcessSaveLoad=True,
                saveBytes=len(stream),saveSha256=hashlib.sha256(stream).hexdigest(),campaignComplete=False)


def trapdoor_cached_entry_choice(base, prepared_save):
    """Prepared type11/cached experience; ordinary public movement owns the paused caller."""
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    game=loaded['id'];prefix='/api/games/'+game;initial=loaded['state']
    def probe():
        exported=request(base,'/__dev/games/'+game+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],game,exported['paintHost'])
    before=probe();raw=bytes.fromhex(before['data']);x,y=raw[0x4d1d],raw[0x4d1c]
    action=None
    for direction,(dx,dy) in enumerate(((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1)),1):
        tx,ty=x+dx,y+dy
        if tx<0 or ty<0 or tx>=64 or ty>=64:continue
        cell=0xce2+(ty*64+tx)*3;index=raw[cell+2]
        if raw[cell]!=34 or index==0:continue
        handle=struct.unpack_from('<H',raw,0x4960+index*2)[0]
        if bytes.fromhex(before['records'][str(handle)])[4]&0x7f==11:action=direction;break
    assert action is not None,'Prepared trapdoor has no adjacent ordinary input'
    inputs=dict(action=action);pending=request(base,prefix+'/move',inputs);after=probe()
    compare('queued-movement',inputs,before,expected_state=after,expected_messages=pending['message'].splitlines())
    assert pending['area']>initial['area'] and pending['spellChoice'] is not None and pending['clock']==initial['clock']
    assert 'You fall through a trap door!' not in pending['message']
    for route,body,status in (('/move',{'action':40},409),('/save',None,409),('/spells/learn',{'index':999},400)):
        try:request(base,prefix+route,body,binary_response=route=='/save')
        except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status
        else:raise AssertionError('Pending trapdoor admitted '+route)
        assert probe()==after
    choice=pending['spellChoice']['choices'][0]['index']
    completed=request(base,prefix+'/spells/learn',{'index':choice});finished=probe()
    compare('queued-movement',dict(inputs,spellChoices=[choice]),before,expected_state=finished,expected_messages=completed['message'].splitlines())
    assert completed['spellChoice'] is None and completed['clock']>initial['clock']
    assert completed['message'].splitlines()[-1]=='You fall through a trap door!'
    stream=request(base,prefix+'/save',binary_response=True)
    process,fresh=start_server()
    try:
        restored=request(fresh,'/api/games/load',stream,'application/octet-stream')['state']
        for field in ('area','clock','health','mana','level','x','y','spells'):assert restored[field]==completed[field],field
        assert restored['spellChoice'] is None
    finally:stop_server(process)
    return dict(preparedComponent=True,ordinaryMovement=True,nativeManagedPublicMatched=True,pendingCommandsAtomic=True,
                freshProcessSaveLoad=True,saveBytes=len(stream),saveSha256=hashlib.sha256(stream).hexdigest(),campaignComplete=False)


def cached_entry_choice(base, prepared_save):
    # Load in an independent process before taking the ordinary public down stair.
    process,fresh_base=start_server()
    try:
        loaded=request(fresh_base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id']; before=loaded['state']
        assert before['area']==9 and before['spellChoice'] is None
        pending=request(fresh_base,prefix+'/move',{'action':10})
        assert pending['area']==10 and pending['spellChoice'] is not None and pending['clock']==before['clock']
        try:request(fresh_base,prefix+'/save',binary_response=True)
        except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==409
        else:raise AssertionError('Pending cached entry admitted Save As')
        assert request(fresh_base,prefix)['state']==pending
        completed=request(fresh_base,prefix+'/spells/learn',{'index':pending['spellChoice']['choices'][0]['index']})
        assert completed['spellChoice'] is None and completed['area']==10 and completed['clock']>before['clock']
        saved=request(fresh_base,prefix+'/save',binary_response=True)
    finally:stop_server(process)
    loaded=request(base,'/api/games/load',saved,'application/octet-stream')['state']
    for field in ('area','clock','level','health','mana'):
        assert loaded[field]==completed[field],field
    assert loaded['spellChoice'] is None
    return {'preparedComponent':True,'ordinaryStairPaused':True,'choiceResumedEntry':True,'freshProcessSaveLoad':True,'callerTime':completed['clock']-before['clock']}



def cached_entry_item_selectors(base, prepared_saves):
    """Prepared caches, original acknowledgement/selector order and public persistence."""
    import campaign_route_rules as rules
    compare = public_step_comparator()['_compare_public_step']
    outcomes = []
    for storage, saved in prepared_saves.items():
        for select in (False, True):
            loaded = request(base, '/api/games/load', saved, 'application/octet-stream')
            game = loaded['id']; prefix = '/api/games/' + game
            def probe():
                exported = request(base, '/__dev/games/' + game + '/step-state')
                return rules.AnimationClockState(exported['state'], exported['animationClockTrace'], game, exported['paintHost'])
            before = probe()
            acknowledgement = request(base, prefix + '/move', {'action':5})
            assert acknowledgement['story']['id'] == 0x36a and acknowledgement['casting'] is None
            compare('queued-movement', dict(action=5, acknowledge=False), before,
                    expected_state=probe(), expected_messages=[])
            pending = request(base, prefix + '/story/close', {})
            assert pending['casting']['phase'] == 'item-selection' and pending['casting']['spellIndex'] == 10
            assert [window['page'] for window in pending['storyWindows']] == [2]
            compare('queued-movement', dict(action=5, acknowledge=True), before, expected_state=probe(),
                    expected_messages=[acknowledgement['story']['text']])
            for route, body in (('/save', None), ('/move', dict(action=40))):
                try:request(base, prefix + route, body, binary_response=route == '/save')
                except RuntimeError as error:assert 'HTTP 409:' in str(error)
                else:raise AssertionError('Cached selector admitted ' + route)
            handle = pending['identifyTargets'][0]['handle'] if select else None
            completed = request(base, prefix + '/spells/identify', dict(castId=pending['casting']['id'], handle=handle))
            after = probe()
            comparison = compare('queued-movement', dict(action=5, acknowledge=True, identifySelections=[0 if select else None]),
                                 before, expected_state=after, expected_messages=[acknowledgement['story']['text']] + completed['message'].splitlines())
            assert completed['casting'] is None and completed['clock'] > acknowledgement['clock']
            for window in completed['storyWindows']:
                request(base, prefix + '/story/text/close', dict(windowId=window['id'], done=True))
            stream = request(base, prefix + '/save', binary_response=True)
            with tempfile.TemporaryDirectory(prefix='cotw-cached-selector-') as directory:
                path = Path(directory) / 'completed.sav'; path.write_bytes(stream)
                process, fresh = start_server()
                try:
                    restored = request(fresh, '/api/games/load', path.read_bytes(), 'application/octet-stream')['state']
                    for field in ('area', 'clock', 'level', 'health', 'mana'):
                        assert restored[field] == completed[field], field
                finally:stop_server(process)
            outcomes.append(dict(storage=storage, selected=select, nativeManagedPublicMatched=True,
                                 orderedRngDraws=comparison['randomDraws'], freshProcessPersistence=True))
    return dict(preparedComponent=True, campaignComplete=False, outcomes=outcomes)


def zero_clock_cache(base, prepared_save):
    process,fresh_base=start_server()
    try:
        loaded=request(fresh_base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id']; before=loaded['state']
        assert before['area']==9
        completed=request(fresh_base,prefix+'/move',{'action':10})
        assert completed['area']==10 and completed['spellChoice'] is None and completed['clock']>before['clock']
        scene=request(fresh_base,prefix+'/scene')['scene']
        saved=request(fresh_base,prefix+'/save',binary_response=True)
    finally:stop_server(process)
    restored=request(base,'/api/games/load',saved,'application/octet-stream')
    for field in ('area','clock','level','health','mana'):
        assert restored['state'][field]==completed[field],field
    after=request(base,'/api/games/'+restored['id']+'/scene')['scene']
    # Native saves reallocate actor/inventory handles; retain their alias topology,
    # object order/positions and all non-pointer bytes, plus the full remaining scene.
    def logical_scene(value):
        value=json.loads(json.dumps(value)); handles={}
        for obj in value['objects']:
            for offset in (0,2):
                handle=obj['state'][offset] | obj['state'][offset+1]<<8
                logical=handles.setdefault(handle,len(handles)+1) if handle else 0
                obj['state'][offset:offset+2]=[logical&255,logical>>8]
        return value
    assert logical_scene(after)==logical_scene(scene)
    return {'preparedComponent':True,'ordinaryStairReconstructed':True,'freshProcessSaveLoad':True}


def fixed_zero_clock_cache(base, prepared_save):
    process,fresh_base=start_server()
    try:
        loaded=request(fresh_base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id']; before=loaded['state']
        assert before['area']==7
        completed=request(fresh_base,prefix+'/move',{'action':1})
        assert completed['area']==8 and completed['spellChoice'] is None and completed['clock']>before['clock']
        scene=request(fresh_base,prefix+'/scene')['scene']
        state=request(fresh_base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        data=bytes.fromhex(state['data'])
        object_count=sum(int.from_bytes(data[offset:offset+2],'little')!=0 for offset in range(0x4962,0x4b60,2))
        assert object_count>5
        saved=request(fresh_base,prefix+'/save',binary_response=True)
    finally:stop_server(process)
    loaded=request(base,'/api/games/load',saved,'application/octet-stream')
    for field in ('area','clock','level','health','mana'):
        assert loaded['state'][field]==completed[field],field
    after=request(base,'/api/games/'+loaded['id']+'/scene')['scene']
    assert after==scene
    return {'preparedComponent':True,'ordinaryNorthConnectionReconstructed':True,'retainedObjectCount':object_count,'freshProcessSaveLoad':True}


def opening_fixed_zero_clock_cache(base, prepared_save):
    process,fresh_base=start_server()
    try:
        loaded=request(fresh_base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id']; before=loaded['state']
        assert before['area']==1
        completed=request(fresh_base,prefix+'/move',{'action':1})
        assert completed['area']==2 and completed['clock']>before['clock']
        scene=request(fresh_base,prefix+'/scene')['scene']
        state=request(fresh_base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        data=bytes.fromhex(state['data']); registry=int.from_bytes(data[0x4eba:0x4ebc],'little')
        actor_count=int.from_bytes(bytes.fromhex(state['records'][str(registry)])[:2],'little')
        assert actor_count>4
        saved=request(fresh_base,prefix+'/save',binary_response=True)
    finally:stop_server(process)
    restored=request(base,'/api/games/load',saved,'application/octet-stream')
    for field in ('area','clock','level','health','mana'):
        assert restored['state'][field]==completed[field],field
    after=request(base,'/api/games/'+restored['id']+'/scene')['scene']
    def logical_scene(value):
        value=json.loads(json.dumps(value)); handles={}
        for obj in value['objects']:
            for offset in (0,2):
                handle=obj['state'][offset] | obj['state'][offset+1]<<8
                logical=handles.setdefault(handle,len(handles)+1) if handle else 0
                obj['state'][offset:offset+2]=[logical&255,logical>>8]
        return value
    assert logical_scene(after)==logical_scene(scene)
    return {'preparedComponent':True,'ordinaryTownConnectionReconstructed':True,'retainedRegistryActors':actor_count,'freshProcessSaveLoad':True}


def ordered_identify(base, prepared_save):
    outcomes=[]
    for cancel in (False,True):
        loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id']; initial=loaded['state']
        source=next(slot for slot in initial['equipment'] if slot['slot']==7)['handle']
        before=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        raw=bytes.fromhex(before['records'][str(source)])
        pending=request(base,prefix+'/items/use',{'selectionIndex':7})
        for _ in range(512):
            frame=pending.get('casting')
            if not frame or frame['phase']!='animation':break
            time.sleep(1/60)
            pending=request(base,prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
        else:raise AssertionError('Ordered healing did not reach Identify within 512 frames')
        assert pending['casting']['phase']=='item-selection' and pending['casting']['spellIndex']==10
        assert next(slot for slot in pending['equipment'] if slot['slot']==7)['handle']==source
        assert any(item['handle']==source for item in pending['identifyTargets'])
        assert pending['clock']==initial['clock']
        cast_id=pending['casting']['id']
        pending_snapshot=request(base,prefix)['state']
        pending_dev=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        for endpoint,body,status in (('/spells/identify',{'castId':'00000000-0000-0000-0000-000000000000','handle':source},400),('/spells/identify',{'castId':cast_id,'handle':65535},400),('/save',None,409),('/move',{'action':1},409)):
            try:request(base,prefix+endpoint,body)
            except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status,(endpoint,str(error))
            else:raise AssertionError('Ordered Identify admitted invalid/pending input: '+endpoint)
            assert request(base,prefix)['state']==pending_snapshot
            assert request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']==pending_dev
        question=request(base,prefix+'/spells/identify',{'castId':cast_id,'handle':None,'submit':True})
        assert question['selectionConfirmation']['text'] and question['clock']==pending['clock']
        declined=request(base,prefix+'/spells/identify',{'castId':cast_id,'handle':None,'proceed':False})
        assert declined['selectionConfirmation'] is None and declined['casting']['id']==cast_id and declined['clock']==pending['clock']
        if cancel:
            request(base,prefix+'/spells/identify',{'castId':cast_id,'handle':None,'submit':True})
            completed=request(base,prefix+'/spells/identify',{'castId':cast_id,'handle':None,'proceed':True})
        else:
            completed=request(base,prefix+'/spells/identify',{'castId':cast_id,'handle':source})
        assert completed['casting'] is None and completed['clock']==initial['clock']+100
        assert next(slot for slot in completed['equipment'] if slot['slot']==7)['handle']==0
        assert completed['message']
        after=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        data=bytes.fromhex(after['data']); knowledge=(0x3d6c if raw[0]==1 else 0x3d7c)+(raw[1]>>3)
        assert data[knowledge] & (1<<(raw[1]&7))
        assert source not in [int(handle) for handle in after['records']]
        saved=request(base,prefix+'/save',binary_response=True)
        process,fresh_base=start_server()
        try:
            restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
            assert restored['casting'] is None and restored['clock']==completed['clock']
            assert next(slot for slot in restored['equipment'] if slot['slot']==7)['handle']==0
        finally:stop_server(process)
        outcomes.append({'cancel':cancel,'sourceConsumed':True,'callerTime':completed['clock']-initial['clock'],'familyKnown':True,'message':completed['message'],'freshProcessSaveLoad':True})
    return {'preparedComponent':True,'outcomes':outcomes}


def ordered_remove_curse(base, prepared_save):
    outcomes=[]
    for cancel in (False,True):
        loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id']; initial=loaded['state']
        source=next(slot for slot in initial['equipment'] if slot['slot']==7)['handle']
        before=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        assert bytes.fromhex(before['records'][str(source)])[9]==5
        pending=request(base,prefix+'/items/use',{'selectionIndex':7})
        assert pending['casting']['phase']=='item-selection' and pending['casting']['spellIndex']==17
        assert any(item['handle']==source for item in pending['removeCurseTargets'])
        assert pending['clock']==initial['clock']
        cast_id=pending['casting']['id']; canonical=request(base,prefix)['state']
        pending_dev=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        for endpoint,body,status in (('/spells/identify',{'castId':cast_id,'handle':source},400),('/spells/remove-curse',{'castId':'00000000-0000-0000-0000-000000000000','handle':source},400),('/spells/remove-curse',{'castId':cast_id,'handle':65535},400),('/save',None,409),('/move',{'action':1},409)):
            try:request(base,prefix+endpoint,body)
            except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status,(endpoint,str(error))
            else:raise AssertionError('Remove Curse admitted invalid/pending input: '+endpoint)
            assert request(base,prefix)['state']==canonical
            assert request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']==pending_dev
        completed=request(base,prefix+'/spells/remove-curse',{'castId':cast_id,'handle':None if cancel else source})
        for _ in range(512):
            frame=completed.get('casting')
            if not frame or frame['phase']!='animation':break
            time.sleep(1/60)
            completed=request(base,prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
        else:raise AssertionError('Remove Curse did not finish following healing within512 frames')
        assert completed['casting'] is None and completed['clock']==initial['clock']+50
        assert next(slot for slot in completed['equipment'] if slot['slot']==7)['handle']==source
        assert 'amulet' not in completed['message'].lower()
        after=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        assert bytes.fromhex(after['records'][str(source)])[9]==(5 if cancel else 7)
        assert bytes.fromhex(after['data'])[0x3d6c:0x3d84]==bytes.fromhex(before['data'])[0x3d6c:0x3d84]
        saved=request(base,prefix+'/save',binary_response=True)
        process,fresh_base=start_server()
        try:
            restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
            assert restored['state']['casting'] is None and restored['state']['clock']==completed['clock']
            restored_source=next(slot for slot in restored['state']['equipment'] if slot['slot']==7)['handle']
            restored_dev=request(fresh_base,'/__dev/games/'+restored['id']+'/step-state')['state']
            assert bytes.fromhex(restored_dev['records'][str(restored_source)])[9]==(5 if cancel else 7)
        finally:stop_server(process)
        outcomes.append({'cancel':cancel,'sourceFlags':5 if cancel else 7,'callerTime':completed['clock']-initial['clock'],'freshProcessSaveLoad':True})
    return {'preparedComponent':True,'outcomes':outcomes}


def learned_remove_curse(base, prepared_save, empty_save):
    outcomes=[]
    for empty,cancel in ((False,False),(False,True),(True,True)):
        loaded=request(base,'/api/games/load',empty_save if empty else prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id']; initial=loaded['state']
        assert next(spell for spell in initial['spells'] if spell['index']==17)['canCast']
        pending=request(base,prefix+'/spells/cast',{'index':17})
        assert pending['casting']['phase']=='item-selection' and pending['casting']['spellIndex']==17
        assert pending['mana']==initial['mana']-4 and pending['clock']==initial['clock']+600
        assert bool(pending['removeCurseTargets']) is not empty
        target=None if cancel else pending['removeCurseTargets'][0]['handle']
        canonical=request(base,prefix)['state']; pending_dev=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
        assert int.from_bytes(bytes.fromhex(pending_dev['data'])[0x4c28:0x4c2a],'little')==0
        cast_id=pending['casting']['id']
        for endpoint,body,status in (('/spells/identify',{'castId':cast_id,'handle':target},400),('/spells/remove-curse',{'castId':'00000000-0000-0000-0000-000000000000','handle':target},400),('/spells/remove-curse',{'castId':cast_id,'handle':65535},400),('/move',{'action':1},409),('/save',None,409)):
            try:request(base,prefix+endpoint,body)
            except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status,(endpoint,str(error))
            else:raise AssertionError('Learned Remove Curse admitted invalid/pending input: '+endpoint)
            assert request(base,prefix)['state']==canonical
            assert request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']==pending_dev
        if empty:
            question=request(base,prefix+'/spells/remove-curse',{'castId':cast_id,'handle':None,'submit':True})
            assert question['selectionConfirmation']['text'] and question['clock']==pending['clock'] and question['mana']==pending['mana']
            question_snapshot=request(base,prefix)['state']
            for body in ({'castId':cast_id,'handle':None},{'castId':cast_id,'handle':None,'proceed':None}):
                try:request(base,prefix+'/spells/remove-curse',body)
                except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==400
                else:raise AssertionError('Pending selector question accepted a missing Yes/No answer')
                assert request(base,prefix)['state']==question_snapshot
            declined=request(base,prefix+'/spells/remove-curse',{'castId':cast_id,'handle':None,'proceed':False})
            assert declined['selectionConfirmation'] is None and declined['casting']['id']==cast_id
            request(base,prefix+'/spells/remove-curse',{'castId':cast_id,'handle':None,'submit':True})
            completed=request(base,prefix+'/spells/remove-curse',{'castId':cast_id,'handle':None,'proceed':True})
        else:
            completed=request(base,prefix+'/spells/remove-curse',{'castId':cast_id,'handle':target})
        assert completed['casting'] is None and completed['mana']==pending['mana'] and completed['clock']==pending['clock']
        if target is not None:
            after=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
            assert bytes.fromhex(after['records'][str(target)])[9]==bytes.fromhex(pending_dev['records'][str(target)])[9]|7
        saved=request(base,prefix+'/save',binary_response=True)
        process,fresh_base=start_server()
        try:
            restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
            assert restored['casting'] is None and restored['mana']==completed['mana'] and restored['clock']==completed['clock']
            assert [slot['name'] for slot in restored['equipment']]==[slot['name'] for slot in completed['equipment']]
        finally:stop_server(process)
        outcomes.append({'empty':empty,'cancel':cancel,'manaCost':4,'timeBeforeSelection':600,'additionalTimeAfterSelection':0,'freshProcessSaveLoad':True})
    return {'preparedComponent':True,'outcomes':outcomes}


def learned_remove_curse_level_choice(base, prepared_save):
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id']; initial=loaded['state']
    interrupted=request(base,prefix+'/spells/cast',{'index':17})
    assert interrupted['spellChoice'] is not None and interrupted['casting'] is None
    assert interrupted['level']==initial['level']+1
    canonical=request(base,prefix)['state']
    try:request(base,prefix+'/save',binary_response=True)
    except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==409
    else:raise AssertionError('Casting-time level choice admitted Save As')
    assert request(base,prefix)['state']==canonical
    pending=request(base,prefix+'/spells/learn',{'index':interrupted['spellChoice']['choices'][0]['index']})
    assert pending['spellChoice'] is None and pending['casting']['phase']=='item-selection' and pending['casting']['spellIndex']==17
    assert pending['clock']==initial['clock']+600 and pending['mana']==pending['maximumMana']
    assert 'interrupted' not in pending['message'].lower()
    completed=request(base,prefix+'/spells/remove-curse',{'castId':pending['casting']['id'],'handle':None})
    assert completed['casting'] is None and completed['clock']==pending['clock'] and completed['mana']==pending['mana']
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
        for field in ('clock','mana','maximumMana','level'):
            assert restored[field]==completed[field],field
        assert restored['casting'] is None and restored['spellChoice'] is None
    finally:stop_server(process)
    return {'preparedComponent':True,'castingLevelChoiceResumedSelector':True,'levelUpManaRetained':True,'totalCastingTime':600,'additionalTimeAfterSelection':0,'freshProcessSaveLoad':True}


def merchant_purchase(base, prepared_save, insufficient_save):
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    def enter_original_shop(game):
        prefix='/api/games/'+game['id']; state=game['state']
        scene=request(base,prefix+'/scene')['scene']
        shop=next(obj['position'] for obj in scene['objects'] if obj['state'][5]>>2==3)
        directions=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))
        action=directions.index((shop['x']-state['x'],shop['y']-state['y']))+1
        opened=request(base,prefix+'/move',{'action':action})
        assert opened['merchant'] is not None and opened['merchant']['type']==0
        return prefix,opened
    prefix,initial=enter_original_shop(loaded)
    source_state=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
    source_data=bytes.fromhex(source_state['data']); player=int.from_bytes(source_data[0x4dea:0x4dec],'little')
    player_record=bytes.fromhex(source_state['records'][str(player)])
    bag=int.from_bytes(player_record[43+13*5:45+13*5],'little')
    initial=request(base,prefix+'/items/container/open',{'handle':bag})
    assert initial['container']['handle']==bag
    item=next(item for item in initial['merchant']['stock'] if 0<item['price']<=initial['wallet']+initial['bank'])
    pending=request(base,prefix+'/merchant/buy',{'handle':item['handle']})
    assert pending['purchase']['handle']==item['handle'] and pending['purchase']['price']==item['price']
    assert pending['purchase']['title'] and pending['purchase']['text']
    for field in ('clock','wallet','bank','bag','merchant'):assert pending[field]==initial[field],field
    canonical=request(base,prefix)['state']; pending_dev=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
    for endpoint,body,status in (('/merchant/buy/resolve',{},400),('/merchant/close',{},409),('/items/container/close',{},409),('/items/container/back',{},409),('/merchant/buy',{'handle':item['handle']},409),('/move',{'action':1},409),('/save',None,409)):
        try:request(base,prefix+endpoint,body)
        except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status,(endpoint,str(error))
        else:raise AssertionError('Purchase admitted invalid/pending input: '+endpoint)
        assert request(base,prefix)['state']==canonical
        assert request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']==pending_dev
    declined=request(base,prefix+'/merchant/buy/resolve',{'proceed':False})
    assert declined['purchase'] is None
    for field in ('clock','wallet','bank','bag','merchant'):assert declined[field]==initial[field],field
    request(base,prefix+'/merchant/buy',{'handle':item['handle']})
    purchased=request(base,prefix+'/merchant/buy/resolve',{'proceed':True})
    assert purchased['purchase'] is None and purchased['clock']==initial['clock']+100
    assert purchased['wallet']+purchased['bank']==initial['wallet']+initial['bank']-item['price']
    assert any(bag_item['handle']==item['handle'] for bag_item in purchased['bag'])
    closed=request(base,prefix+'/merchant/close',{})
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
        for field in ('clock','wallet','bank','area'):assert restored[field]==closed[field],field
        assert [entry['name'] for entry in restored['bag']]==[entry['name'] for entry in closed['bag']]
    finally:stop_server(process)
    poor=request(base,'/api/games/load',insufficient_save,'application/octet-stream')
    poor_prefix,poor_initial=enter_original_shop(poor)
    costly=next(item for item in poor_initial['merchant']['stock'] if item['price']>poor_initial['wallet']+poor_initial['bank'])
    quote=request(base,poor_prefix+'/merchant/buy',{'handle':costly['handle']})
    assert quote['purchase'] is not None
    refused=request(base,poor_prefix+'/merchant/buy/resolve',{'proceed':True})
    assert refused['purchase'] is None and refused['message']
    for field in ('clock','wallet','bank','bag','merchant'):assert refused[field]==poor_initial[field],field
    return {'preparedComponent':True,'quoteBeforePayment':True,'declineUnchanged':True,'acceptedPrice':item['price'],'acceptedTime':100,'insufficientFundsUnchanged':True,'freshProcessSaveLoad':True}


def free_hand(base, prepared_save):
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id']; initial=loaded['state']
    item=initial['bag'][0]
    dropped=request(base,prefix+'/items/drop',{'handle':item['handle']})
    assert any(entry['handle']==item['handle'] for entry in dropped['ground'])
    before=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
    taken=request(base,prefix+'/items/free-hand',{})
    after=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
    assert taken['clock']==dropped['clock'] and not taken['ground']
    assert next(entry for entry in taken['equipment'] if entry['slot']==7)['handle']==item['handle']
    assert before['data'][0x4eb2*2:0x4eb6*2]==after['data'][0x4eb2*2:0x4eb6*2]
    occupied=request(base,prefix+'/items/free-hand',{})
    assert occupied['clock']==taken['clock'] and occupied['message']
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
        assert restored['clock']==taken['clock'] and not restored['ground']
        assert next(entry for entry in restored['equipment'] if entry['slot']==7)['name']==next(entry for entry in taken['equipment'] if entry['slot']==7)['name']
    finally:stop_server(process)
    return {'preparedComponent':True,'freeHandTime':0,'randomUnchanged':True,'freshProcessSaveLoad':True}


def running_command(base, prepared_save, experience_save):
    outcomes=[]
    for experience,saved in ((False,prepared_save),(True,experience_save)):
        loaded=request(base,'/api/games/load',saved,'application/octet-stream')
        prefix='/api/games/'+loaded['id'];initial=loaded['state']
        result=request(base,prefix+'/run',{'action':3})
        if experience:
            assert result['spellChoice'] is not None
            for path,body,status in (('/run',{'action':3},409),('/move',{'action':40},409),('/save',None,409),('/spells/learn',{'index':999},400)):
                try:request(base,prefix+path,body,binary_response=path=='/save')
                except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status,(path,str(error))
                else:raise AssertionError('Pending Run accepted '+path)
                assert request(base,prefix)['state']==result
            while result.get('spellChoice'):
                result=request(base,prefix+'/spells/learn',{'index':result['spellChoice']['choices'][0]['index']})
        assert (result['x'],result['y'])==(10,5) and result['clock']>initial['clock']
        saved=request(base,prefix+'/save',binary_response=True)
        process,fresh_base=start_server()
        try:
            restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
            for field in ('x','y','clock','level','health','mana','area'):assert restored[field]==result[field],field
        finally:stop_server(process)
        outcomes.append({'experiencePause':experience,'completedAtWall':True,'freshProcessSaveLoad':True})
    return {'preparedComponent':True,'runs':outcomes}



def fountain_level_choice(prepared_save):
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    process,base=start_server()
    try:
        loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id'];initial=loaded['state']
        def probe():
            exported=request(base,'/__dev/games/'+loaded['id']+'/step-state')
            return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],loaded['id'],exported['paintHost'])
        before=probe()
        pending=request(base,prefix+'/fountain/drink',{});paused=probe()
        assert pending['spellChoice'] is not None and pending['level']==initial['level']+1
        compare('fountain-drink',dict(spellChoices=[]),before,expected_state=paused,
                expected_messages=pending['message'].splitlines())
        for path,body,status in (('/move',{'action':40},409),('/save',None,409),('/spells/learn',{'index':999},400)):
            try:request(base,prefix+path,body,binary_response=path=='/save')
            except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status,(path,str(error))
            else:raise AssertionError('Pending fountain choice admitted '+path)
            assert probe()==paused
        choice=pending['spellChoice']['choices'][0]['index']
        completed=request(base,prefix+'/spells/learn',{'index':choice});after=probe()
        assert completed['spellChoice'] is None and completed['clock']==initial['clock']
        compare('fountain-drink',dict(spellChoices=[choice]),before,expected_state=after,
                expected_messages=completed['message'].splitlines())
        saved=request(base,prefix+'/save',binary_response=True)
    finally:stop_server(process)
    with tempfile.TemporaryDirectory(prefix='cotw-fountain-restart-') as directory:
        path=Path(directory)/'fountain.sav';path.write_bytes(saved)
        process,fresh_base=start_server()
        try:
            loaded=request(fresh_base,'/api/games/load',path.read_bytes(),'application/octet-stream')
            restored=loaded['state']
            for field in ('area','x','y','clock','calendar','health','maximumHealth','mana','maximumMana','level','attributes','spells','wallet','bank','deathReason'):
                assert restored[field]==completed[field],field
            for field in ('bag','equipment'):
                semantic=lambda values:[{k:v for k,v in item.items() if k!='handle'} for item in values]
                assert semantic(restored[field])==semantic(completed[field]),field
            assert restored['spellChoice'] is None
            reloaded_export=request(fresh_base,'/__dev/games/'+loaded['id']+'/step-state')
            reloaded=reloaded_export['state']
            original=bytes.fromhex(after['data']);current=bytes.fromhex(reloaded['data'])
            height,width=struct.unpack_from('<HH',original,0x480)
            assert struct.unpack_from('<HH',current,0x480)==(height,width)
            for row in range(height):
                start=0xce2+row*192
                assert original[start:start+width*3]==current[start:start+width*3],('floor',row)
            scene_before=rules.AnimationClockState(reloaded,reloaded_export['animationClockTrace'],loaded['id'],reloaded_export['paintHost'])
            scene=request(fresh_base,'/api/games/'+loaded['id']+'/scene')
            assert scene['operations'] and scene['state']['level']==completed['level']
            scene_export=request(fresh_base,'/__dev/games/'+loaded['id']+'/step-state')
            scene_after=rules.AnimationClockState(scene_export['state'],scene_export['animationClockTrace'],loaded['id'],scene_export['paintHost'])
            compare('scene',{},scene_before,expected_state=scene_after,expected_messages=scene['state']['message'].splitlines())
        finally:stop_server(process)
    return dict(preparedComponent=True,nativeManagedPublicMatched=True,pendingCommandsAtomic=True,
                depletionAfterChoice=True,freshProcessDiskSaveLoad=True,sceneProduced=True,nativePaintPipelineMatched=True,saveBytes=len(saved),
                saveSha256=hashlib.sha256(saved).hexdigest(),campaignComplete=False)


def item_queued_experience(base, prepared_save):
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    state_offset=struct.unpack_from('<H',prepared_save,12)[0]
    assert struct.unpack_from('<H',prepared_save,state_offset+17)[0]==45  # Prepared queued run-east input, not an ordinary campaign save.
    saved_x,saved_y=prepared_save[128+0x35],prepared_save[128+0x34]
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id'];pending=loaded['state']
    def probe():
        exported=request(base,'/__dev/games/'+loaded['id']+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],loaded['id'],exported['paintHost'])
    paused=probe()
    # Native WNDPROC drains032c after loading; the movement scheduler now owns this choice before Use.
    assert pending['spellChoice'] is not None and (pending['x'],pending['y'])==(saved_x+1,saved_y)
    assert next(slot for slot in pending['equipment'] if slot['slot']==7)['handle']!=0
    assert struct.unpack_from('<H',bytes.fromhex(paused['data']),0x32c)[0]==0
    assert struct.unpack_from('<H',bytes.fromhex(paused['data']),0x330)[0]==0
    for path,body,status in (('/move',{'action':1},409),('/items/use',{'selectionIndex':7},409),('/save',None,409),('/spells/learn',{'index':999},400)):
        try:request(base,prefix+path,body,binary_response=path=='/save')
        except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status,(path,str(error))
        else:raise AssertionError('Pending loaded movement scheduler admitted '+path)
        assert probe()==paused
    choice=pending['spellChoice']['choices'][0]['index']
    completed=request(base,prefix+'/spells/learn',{'index':choice})
    assert completed['spellChoice'] is None and (completed['x'],completed['y'])==(pending['x'],pending['y'])
    before_use=probe()
    completed=request(base,prefix+'/items/use',{'selectionIndex':7});after_use=probe()
    assert completed['spellChoice'] is None and (completed['x'],completed['y'])==(pending['x'],pending['y'])
    compare('item-use-command',dict(selectionIndex=7),before_use,expected_state=after_use,
            expected_messages=completed['message'].splitlines())
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
        for field in ('area','x','y','clock','health','mana','level','spells'):
            assert restored[field]==completed[field],field
        assert restored['spellChoice'] is None and next(slot for slot in restored['equipment'] if slot['slot']==7)['handle']==0
    finally:stop_server(process)
    return dict(preparedComponent=True,preparedLoadChoiceOwnershipChecked=True,itemUseNativeManagedPublicMatched=True,
                queuedMovementDispatchedAtLoad=True,pendingCommandsAtomic=True,freshProcessSaveLoad=True,
                repeatFlagPersisted=False,campaignComplete=False)


def compound_charged(base, prepared_save):
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id'];initial=loaded['state']
    source=next(slot for slot in initial['equipment'] if slot['slot']==7)['handle']
    def probe():
        exported=request(base,'/__dev/games/'+loaded['id']+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],loaded['id'],exported['paintHost'])
    before=probe();original=bytes.fromhex(before['records'][str(source)])
    completed=request(base,prefix+'/items/use',{'selectionIndex':7})
    pending=bytes.fromhex(probe()['records'][str(source)])
    assert completed['casting']['phase']=='animation' and completed['clock']==initial['clock']
    assert completed['health']==initial['health'] and struct.unpack_from('<H',pending,14)[0]==7
    assert pending[2:6]!=original[2:6] and pending[10]==0x33
    for _ in range(512):
        frame=completed.get('casting')
        if not frame or frame['phase']!='animation':break
        time.sleep(1/60)
        completed=request(base,prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
    else:raise AssertionError('Compound charged animation did not complete')
    after=probe()
    compare('item-use-command',dict(selectionIndex=7),before,expected_state=after,
            expected_messages=completed['message'].splitlines())
    item=bytes.fromhex(after['records'][str(source)])
    assert item[10]==0x33 and struct.unpack_from('<H',item,14)[0]==7
    assert item[2:6]!=original[2:6] and completed['health']==21
    assert completed['clock']==initial['clock']+100 and completed['casting'] is None
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
        for field in ('area','clock','health','mana','level','x','y'):
            assert restored['state'][field]==completed[field],field
        fresh=request(fresh_base,'/__dev/games/'+restored['id']+'/step-state')['state']
        final_source=next(slot for slot in restored['state']['equipment'] if slot['slot']==7)['handle']
        assert bytes.fromhex(fresh['records'][str(final_source)])==item
    finally:stop_server(process)
    return dict(preparedComponent=True,nativeManagedPublicMatched=True,descriptorCount=3,
                chargeDebitedBeforeEffects=True,freshProcessSaveLoad=True,campaignComplete=False)


def ordered_gain_level(base, prepared_save):
    import campaign_route_rules as rules
    namespace=public_step_comparator();compare=namespace['_compare_public_step']
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id'];initial=loaded['state']
    source=next(slot for slot in initial['equipment'] if slot['slot']==7)['handle']
    def probe():
        exported=request(base,'/__dev/games/'+loaded['id']+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],loaded['id'],exported['paintHost'])
    before=probe();choices=[]
    pending=request(base,prefix+'/items/use',{'selectionIndex':7})
    while pending['spellChoice'] is not None and len(choices)<16:
        after=probe()
        compare('item-use-command',dict(selectionIndex=7,spellChoices=choices),before,expected_state=after,
                expected_messages=pending['message'].split('\r\n') if pending['message'] else [])
        assert pending['clock']==initial['clock'] and str(source) in after['records']
        assert struct.unpack_from('<H',bytes.fromhex(after['data']),0x4c28)[0]==source
        for endpoint,body,status in (('/spells/learn',{'index':65535},400),('/save',None,409),('/move',{'action':1},409)):
            try:request(base,prefix+endpoint,body)
            except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status,(endpoint,str(error))
            else:raise AssertionError('Ordered Gain Level admitted invalid/pending input: '+endpoint)
            assert probe()==after
        choice=pending['spellChoice']['choices'][0]['index'];choices.append(choice)
        pending=request(base,prefix+'/spells/learn',{'index':choice})
    assert pending['spellChoice'] is None and len(choices)>=2
    assert pending['level']==initial['level']+2 and pending['clock']==initial['clock']+100
    after=probe()
    compare('item-use-command',dict(selectionIndex=7,spellChoices=choices),before,expected_state=after,
            expected_messages=pending['message'].split('\r\n') if pending['message'] else [])
    assert str(source) not in after['records'] and struct.unpack_from('<H',bytes.fromhex(after['data']),0x4c28)[0]==0
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
        for field in ('area','level','clock','health','maximumHealth','mana','maximumMana','spells'):
            assert restored[field]==pending[field],field
        assert restored['spellChoice'] is None and next(slot for slot in restored['equipment'] if slot['slot']==7)['handle']==0
    finally:stop_server(process)
    return dict(preparedComponent=True,nativeManagedPublicMatched=True,orderedGainLevels=2,
                choices=choices,callerTime=100,freshProcessSaveLoad=True,campaignComplete=False)


def public_step_comparator():
    import campaign_route_rules as rules
    from check_public_save_restart import ROOT, SOURCE, TEST_NOW
    analysis=ROOT/'analysis'
    source=(analysis/'check_dungeon_entry_http.py').read_text()
    functions=[node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef) and
               node.name in ('prepare_target_comparison_state','_compare_public_step')]
    if len(functions)!=2:raise AssertionError('Actual campaign comparison functions are missing')
    image=(SOURCE/'castle1/CASTLE1.EXE').read_bytes()
    ne=struct.unpack_from('<I',image,60)[0];table=ne+struct.unpack_from('<H',image,ne+34)[0]
    sector,size=struct.unpack_from('<HH',image,table+20*8);shift=struct.unpack_from('<H',image,ne+50)[0]
    namespace=dict(vars(rules),json=json,struct=struct,subprocess=subprocess,Path=Path,
        ANALYSIS=analysis,test_now=TEST_NOW,graphics=image[sector<<shift:(sector<<shift)+(size or 65536)],
        step_comparison_diagnostic={})
    exec(compile(ast.Module(body=functions,type_ignores=[]),'<actual-public-comparator>','exec'),namespace)
    return namespace


def sort_pack(base, save, pending_action=0):
    if pending_action:
        save=bytearray(save);state_offset=struct.unpack_from('<H',save,12)[0]
        struct.pack_into('<H',save,state_offset+17,pending_action);save=bytes(save)
    loaded=request(base,'/api/games/load',save,'application/octet-stream');game=loaded['id'];prefix='/api/games/'+game
    if pending_action==0x19:
        assert loaded['state'].get('examine') is not None, 'Load did not dispatch its saved Examine command'
        request(base,prefix+'/examine/cancel',{})
    before=request(base,'/__dev/games/'+game+'/step-state')['state']
    if pending_action:
        assert struct.unpack_from('<H',bytes.fromhex(before['data']),0x32c)[0]==0, 'Load deferred its saved command'
    native=json.loads(subprocess.run([str(Path(__file__).parent/'venv/bin/python'),str(Path(__file__).parent/'turn_driver.py')],
        input=json.dumps(dict(operation='sort-pack-command',state=before,input={})),text=True,capture_output=True,check=True).stdout)
    if not native['oracleContract']['wholeNativeCommand']:raise AssertionError('Sort Pack oracle omitted its caller')
    sorted_state=request(base,prefix+'/inventory/sort',{})
    after=request(base,'/__dev/games/'+game+'/step-state')['state']
    if bytes.fromhex(native['state']['data'])[:0x6000] != bytes.fromhex(after['data'])[:0x6000] or native['state']['records'] != after['records'] or native['state']['nextHandle'] != after['nextHandle']:
        raise AssertionError('Public Sort Pack changed native gameplay or logical records')
    if native['randomDraws']:raise AssertionError('Prepared zero-duration Sort Pack unexpectedly consumed RNG')
    if struct.unpack_from('<H',bytes.fromhex(after['data']),0x32c)[0] != 0:raise AssertionError('Sort Pack left its queued caller action pending')
    for field in ('clock','health','mana','wallet','bank','level'):
        if sorted_state[field] != loaded['state'][field]:raise AssertionError('Sort Pack changed '+field)
    stream=request(base,prefix+'/save',binary_response=True)
    process,restored_base=start_server()
    try:
        restored=request(restored_base,'/api/games/load',stream,'application/octet-stream')['state']
        if [(x['name'],x['price']) for x in restored['bag']] != [(x['name'],x['price']) for x in sorted_state['bag']]:
            raise AssertionError('Fresh-process save lost sorted pack order')
    finally:stop_server(process)
    return dict(preparedComponent=True,nativeManagedPublicMatched=True,orderedRngDraws=0,freshProcessOrderPreserved=True)


def public_paint_transport(base, prepared_save):
    """Replay actual HTTP snapshots, including host state, without running a campaign probe."""
    import campaign_route_rules as rules
    namespace=public_step_comparator()
    compare=namespace['_compare_public_step']
    def load(name):
        loaded=request(base,'/api/games/load',prepared_save.with_name(name).read_bytes(),'application/octet-stream')
        return loaded['id']
    def probe(game):
        exported=request(base,'/__dev/games/'+game+'/step-state')
        if exported.get('paintHost') is None:raise AssertionError('Public paint host was not exported')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],game,exported['paintHost'])
    def command(game,path,body,operation,inputs):
        before=probe(game)
        response=request(base,'/api/games/'+game+path,body)
        after=probe(game)
        result=compare(operation,inputs,before,expected_state=after)
        if result['paintComparison']!='declared-main-window':raise AssertionError('Public replay became headless')
        native=namespace['step_comparison_diagnostic']['native']
        return before,after,native,response
    def word(state,offset):return struct.unpack_from('<H',bytes.fromhex(state['data']),offset)[0]
    def actor(state):
        raw=bytes.fromhex(state['records'][str(word(state,0x4eba))])
        handles=struct.unpack_from('<'+'H'*struct.unpack_from('<H',raw)[0],raw,4)
        return next(bytes.fromhex(state['records'][str(h)]) for h in handles
                    if bytes.fromhex(state['records'][str(h)])[1]==55)

    scroll=load('public-paint-scroll.sav')
    before,after,native,response=command(scroll,'/run',{'action':3},'player-run',{'action':3})
    if word(before,0x3d84)==word(after,0x3d84) or not native['nativePaintEvents']:
        raise AssertionError('Public Run did not exercise actual scrolling paint')
    if response['x']!=40:raise AssertionError('Prepared public Run did not reach its wall')

    empty=load('public-paint-manticore.sav')
    before,after,native,_=command(empty,'/move',{'action':40},'player-wait',{'action':40})
    if before.paint_host['dirtyRects'] or native['nativePaintEvents']:
        raise AssertionError('Empty-region Manticore control unexpectedly painted')
    if native['nativeUpdateWindowCalls']==0 or struct.unpack_from('<H',actor(after),30)[0]!=struct.unpack_from('<H',actor(before),30)[0]-1:
        raise AssertionError('Empty-region Manticore did not execute the ranged boundary')

    pending=load('public-paint-manticore-pending.sav')
    setup_before,setup_after,_,setup_response=command(pending,'/move',{'action':3},'queued-movement',{'action':3})
    if setup_response['x']!=21 or struct.unpack_from('<H',actor(setup_before),30)[0]!=struct.unpack_from('<H',actor(setup_after),30)[0]:
        raise AssertionError('Pending-dirt setup failed to move or let the Manticore attack early')
    if struct.unpack_from('<I',actor(setup_before),14)[0]<=struct.unpack_from('<I',bytes.fromhex(setup_after['data']),0x3cfa)[0]:
        raise AssertionError('Prepared Manticore deadline did not protect the setup move')
    before,after,native,_=command(pending,'/move',{'action':40},'player-wait',{'action':40})
    if not before.paint_host['dirtyRects'] or not native['nativePaintEvents']:
        raise AssertionError('Pending-region Manticore did not flush actual prior dirt')
    if struct.unpack_from('<H',actor(after),30)[0]!=struct.unpack_from('<H',actor(before),30)[0]-1:
        raise AssertionError('Pending-region Manticore did not fire')

    redraw=load('public-paint-reinvalidated.sav')
    command(redraw,'/move',{'action':3},'queued-movement',{'action':3})
    command(redraw,'/move',{'action':1},'queued-movement',{'action':1})
    before,after,native,_=command(redraw,'/scene',None,'scene',{})
    if not actor(before)[11]&1 or actor(after)[11]&1:
        raise AssertionError('Explicit public Scene did not clear the now-hidden actor')
    if not after.paint_host['dirtyRects'] or not native['nativePaintEvents']:
        raise AssertionError('Post-EndPaint actor invalidation was lost')
    return dict(preparedComponent=True,scrollingRun=True,manticoreEmpty=True,manticorePending=True,
                postPaintInvalidation=True,contextSource='actual public BEFORE/AFTER exports',campaignComplete=False)


def equipment_ring_boots(base, prepared_save):
    outcomes=[]
    for slot in (3,8):
        loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id']; initial=loaded['state']
        raw_items=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']['records']
        ring=next(item for item in initial['bag'] if bytes.fromhex(raw_items[str(item['handle'])])[:2]==bytes((13,1)))
        assert {3,8}.issubset(ring['equipmentSlots'])
        rejected=request(base,prefix+'/equipment/equip',{'handle':ring['handle'],'slot':0})
        assert rejected==initial, 'Native wrong-kind target changed state or emitted a message'
        assert request(base,prefix)['state']==initial
        equipped=request(base,prefix+'/equipment/equip',{'handle':ring['handle'],'slot':slot})
        assert next(item for item in equipped['equipment'] if item['slot']==slot)['handle']==ring['handle']
        assert equipped['clock']==initial['clock']+100 and equipped['message']!='Equipped.'
        removed=request(base,prefix+'/equipment/unequip',{'slot':slot})
        assert removed['clock']==equipped['clock']+50 and next(item for item in removed['equipment'] if item['slot']==slot)['handle']==0
        assert any(item['handle']==ring['handle'] for item in removed['bag'])
        saved=request(base,prefix+'/save',binary_response=True)
        process,fresh_base=start_server()
        try:
            restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')['state']
            for field in ('clock','attributes','health','mana','area'):assert restored[field]==removed[field],field
            assert [item['name'] for item in restored['bag']]==[item['name'] for item in removed['bag']]
        finally:stop_server(process)
        outcomes.append({'ringPosition':1 if slot==3 else 2,'equipTime':100,'removeTime':50,'freshProcessSaveLoad':True})
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    helmets=[]
    for subtype in (5,6):
        loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id']
        def probe():
            exported=request(base,'/__dev/games/'+loaded['id']+'/step-state')
            state=rules.AnimationClockState(exported['state'],exported['animationClockTrace'],loaded['id'],exported['paintHost'])
            state.inventory_transfer_tail=exported.get('inventoryTransferTail')
            return state
        before=probe()
        handle=next(item['handle'] for item in loaded['state']['bag']
                    if bytes.fromhex(before['records'][str(item['handle'])])[:2]==bytes((9,subtype)))
        assert 12 in next(item for item in loaded['state']['bag'] if item['handle']==handle)['equipmentSlots']
        equipped=request(base,prefix+'/equipment/equip',dict(handle=handle,slot=12))
        compare('inventory-transfer',dict(handle=handle,destination='equipment',slot=12),before,
                expected_state=probe(),expected_messages=equipped['message'].splitlines())
        assert next(item for item in equipped['equipment'] if item['slot']==12)['handle']==handle
        saved=request(base,prefix+'/save',binary_response=True)
        process,fresh_base=start_server()
        try:
            restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
            fresh=request(fresh_base,'/__dev/games/'+restored['id']+'/step-state')['state']
            for field in ('area','clock','health','mana','attributes'):assert restored['state'][field]==equipped[field],field
            worn=next(item for item in restored['state']['equipment'] if item['slot']==12)
            assert bytes.fromhex(fresh['records'][str(worn['handle'])])[:2]==bytes((9,subtype))
            assert bytes.fromhex(fresh['data'])[0x4d0e:0x4d10]==bytes.fromhex(probe()['data'])[0x4d0e:0x4d10]
        finally:stop_server(process)
        before=probe()
        removed=request(base,prefix+'/equipment/unequip',dict(slot=12))
        compare('inventory-transfer',dict(handle=handle,destination='bag'),before,
                expected_state=probe(),expected_messages=removed['message'].splitlines())
        assert next(item for item in removed['equipment'] if item['slot']==12)['handle']==0
        helmets.append(dict(subtype=subtype,nativeManagedPublicEquipAndRemove=True,freshProcessEquippedSave=True))
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id']; initial=loaded['state']
    raw_items=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']['records']
    boots=next(item for item in initial['bag'] if bytes.fromhex(raw_items[str(item['handle'])])[:2]==bytes((14,5)))
    assert 9 in boots['equipmentSlots']
    equipped=request(base,prefix+'/equipment/equip',{'handle':boots['handle'],'slot':9})
    assert not next(item for item in equipped['equipment'] if item['slot']==9)['canRemove']
    refused=request(base,prefix+'/equipment/unequip',{'slot':9})
    assert refused['clock']==equipped['clock'] and refused['message']
    assert next(item for item in refused['equipment'] if item['slot']==9)['handle']==boots['handle']
    return {'preparedComponent':True,'rings':outcomes,'helmets':helmets,'cursedBootsRefuseWithoutTime':True}


def ground_inventory_window_save(base, prepared_save):
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id']; initial=loaded['state']
    ground=next(item for item in initial['ground'] if item['canOpen'])['handle']
    opened=request(base,prefix+'/items/container/open',{'handle':ground})
    assert opened['story']['id']==6
    opened=request(base,prefix+'/story/close',{})
    before=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
    data=bytes.fromhex(before['data']); count=int.from_bytes(data[0x4cbc:0x4cbe],'little')
    saved=request(base,prefix+'/save',binary_response=True)
    after=request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']; end=bytes.fromhex(after['data'])
    assert int.from_bytes(end[0x4cbc:0x4cbe],'little')==count-1
    assert before['records']==after['records'] and data[0x3cfa:0x3cfe]==end[0x3cfa:0x3cfe] and data[0x4eb2:0x4eb6]==end[0x4eb2:0x4eb6]
    state=request(base,prefix)['state']
    assert state['container'] is None and any(item['handle']==ground for item in state['ground'])
    process,fresh_base=start_server()
    try:
        fresh=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
        fresh_prefix='/api/games/'+fresh['id']; restored=fresh['state']
        restored_ground=next(item for item in restored['ground'] if item['canOpen'])['handle']
        opened=request(fresh_base,fresh_prefix+'/items/container/open',{'handle':restored_ground})
        assert opened['story'] is None
        weapon=opened['container']['items'][0]['handle']
        taken=request(fresh_base,fresh_prefix+'/items/container/take',{'handle':weapon})
        assert taken['container'] is None and any(item['handle']==weapon for item in taken['bag'])
        request(fresh_base,fresh_prefix+'/items/container/open',{'handle':restored_ground})
        picked=request(fresh_base,fresh_prefix+'/items/get',{})
        assert picked['container']['handle']==restored_ground and any(item['handle']==restored_ground for item in picked['bag'])
        assert picked['clock']==taken['clock'] and not picked['ground']
        moved=request(fresh_base,fresh_prefix+'/move',{'action':1})
        assert moved['clock']>picked['clock'] and moved['container']['handle']==restored_ground
        resaved=request(fresh_base,fresh_prefix+'/save',binary_response=True)
        assert resaved
    finally:stop_server(process)
    return {'groundOpenSaveWithoutPickup':True,'firstOpenOnce':True,'freshProcessLoad':True,'takeNormalExit':True,'pickupRetainsNowCarriedView':True,'ordinaryMovementAndResave':True}


def inventory_window_save(base, prepared_save, prepared_transfers=None):
    """Retained native sibling views plus ordinary frontend refresh, across processes."""
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id']; initial=loaded['state']
    def rows(address, game):
        state=request(address,'/__dev/games/'+game+'/step-state')['state']
        data=bytes.fromhex(state['data'])
        word=lambda offset:int.from_bytes(data[offset:offset+2],'little')
        return data,[(word(0x4b60+i*17),data[0x4b6b+i*17]&1,word(0x4b6d+i*17),word(0x4b6f+i*17)) for i in range(word(0x4cbc))]
    before,original_rows=rows(base,loaded['id'])
    assert len(original_rows)==4 and original_rows[-1][1]==1 and original_rows[-1][3]==0 and original_rows[-1][2]==0 and before[0x4eb6]==1
    assert initial['ground'] and initial['container'] and initial['container']['parentHandle'] is not None
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        fresh=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
        fresh_prefix='/api/games/'+fresh['id']; state=fresh['state']
        after,restored_rows=rows(fresh_base,fresh['id'])
        assert len(restored_rows)==4 and restored_rows[-1][1]==1 and restored_rows[-1][3]==0 and restored_rows[-1][2]==0 and after[0x4eb6]==1
        assert [item['name'] for item in state['ground']]==[item['name'] for item in initial['ground']]
        assert state['container']['name']==initial['container']['name']
        assert after[0x4128:0x412c]==before[0x4128:0x412c]
        # Close the active sibling only; the other windows retain their identity.
        active=state['container']['handle']
        active_row=next(row for row in restored_rows if row[3]==active)
        closed=request(fresh_base,fresh_prefix+'/items/container/close',{})
        _,remaining=rows(fresh_base,fresh['id'])
        assert closed['container'] is None and [row[0] for row in remaining]==[row[0] for row in restored_rows if row[0]!=active_row[0]]
        chosen=next(item for item in closed['bag'] if item.get('canOpen'))
        opened=request(fresh_base,fresh_prefix+'/items/container/open',{'handle':chosen['handle']})
        if opened.get('story'):opened=request(fresh_base,fresh_prefix+'/story/close',{})
        assert opened['container']['handle']==chosen['handle']
        resaved=request(fresh_base,fresh_prefix+'/save',binary_response=True)
        assert resaved and opened['clock']==initial['clock']
    finally:stop_server(process)
    # A normal public open must also create a saveable native parent lifecycle.
    created=request(base,'/api/games',{'attributes':[45,45,45,45],'female':False,'difficulty':0,'startingSpell':0})
    new_prefix='/api/games/'+created['id']
    new_raw=request(base,'/__dev/games/'+created['id']+'/step-state')['state']
    new_data=bytes.fromhex(new_raw['data']); player=int.from_bytes(new_data[0x4dea:0x4dec],'little')
    inventory=bytes.fromhex(new_raw['records'][str(player)])
    bag=int.from_bytes(inventory[108:110],'little')
    opened=request(base,new_prefix+'/items/container/open',{'handle':bag})
    if opened.get('story'):request(base,new_prefix+'/story/close',{})
    _,new_rows=rows(base,created['id'])
    assert len(new_rows)==2 and new_rows[0][1]==1 and new_rows[1][3]==bag
    ordinary_save=request(base,new_prefix+'/save',binary_response=True)
    ordinary=request(base,'/api/games/load',ordinary_save,'application/octet-stream')
    assert ordinary['state']['container'] is not None
    if prepared_transfers is not None:
        loaded=request(base,'/api/games/load',prepared_transfers,'application/octet-stream')
        transfer_prefix='/api/games/'+loaded['id']; initial=loaded['state']
        weapon=initial['bag'][0]['handle']; held=next(item for item in initial['equipment'] if item['slot']==7)['handle']
        moved=request(base,transfer_prefix+'/items/transfer',{'handle':weapon,'destination':'hand'})
        data,live_rows=rows(base,loaded['id'])
        assert not moved['bag'] and live_rows[0][2]==65535 and moved['clock']==initial['clock']+100
        opened=request(base,transfer_prefix+'/items/container/open',{'handle':held})
        taken=request(base,transfer_prefix+'/items/container/take',{'handle':weapon})
        assert taken['bag'][0]['handle']==weapon
        dropped=request(base,transfer_prefix+'/items/drop',{'handle':weapon})
        data,live_rows=rows(base,loaded['id'])
        assert not dropped['bag'] and live_rows[0][2]==65535 and live_rows[1][2:]==(0,0)
        assert any(item['handle']==weapon for item in dropped['ground']) and data[0x4eb6]==1
    return {'preparedSiblingWindows':4,'populatedGroundRebound':True,'freshProcessSaveLoad':True,'closePreservesSiblingIdentity':True,'subsequentPublicOpenSave':True,'newCharacterParentLifecycle':True}


def missing_story_resources(base, absent_event_save, review_save):
    """Prepared HTTP state/persistence; native resource callbacks checked separately."""
    import campaign_route_rules as rules
    compare = public_step_comparator()['_compare_public_step']
    loaded = request(base, '/api/games/load', absent_event_save, 'application/octet-stream')
    game = loaded['id']; prefix = '/api/games/' + game
    def probe():
        exported = request(base, '/__dev/games/' + game + '/step-state')
        return rules.AnimationClockState(exported['state'], exported['animationClockTrace'], game, exported['paintHost'])
    before = probe()
    entered = request(base, prefix + '/move', {'action': 3})
    after = probe()
    compare('queued-movement', {'action': 3, 'storyWindowHost': True}, before,
            expected_state=after, expected_messages=entered['message'].splitlines())
    data = bytes.fromhex(after['data'])
    cell = 0xce2 + (entered['y'] * 64 + entered['x']) * 3
    assert not entered['storyWindows'] and entered['storyMainEnabled']
    assert data[0x4d2e] == 1 and data[cell + 1] & 1 == 0 and data[cell + 2] == 0
    absent_saved = request(base, prefix + '/save', binary_response=True)
    snapshots = [('initial-missing-resource', absent_saved, entered, data[0x4d2e:0x4d3e], (cell, data[cell:cell + 3]))]

    loaded = request(base, '/api/games/load', review_save, 'application/octet-stream')
    game = loaded['id']; prefix = '/api/games/' + game
    initial = loaded['state']; initial_data = bytes.fromhex(probe()['data'])
    review = request(base, prefix + '/story/review', {})['storyReview']
    assert len(review['entries']) == 1
    request(base, prefix + '/story/review/select', {'index': 0})
    state = request(base, prefix + '/story/review/view', {})
    window = state['storyReview']['texts'][0]
    start_page = window['page']; assert window['remaining'] == 0
    last_text = window['text']
    for page in range(start_page + 1, 17):
        state = request(base, prefix + '/story/review/text/next', {'windowId': window['id']})
        window = state['storyReview']['texts'][0]
        assert window['page'] == page and window['remaining'] == (start_page - page) & 65535
        if page < 16:last_text = window['text']
    assert window['text'] == last_text and not state['storyReview']['mainEnabled']
    assert state['clock'] == initial['clock'] and state['ending'] is None
    assert bytes.fromhex(probe()['data'])[0x4d2e:0x4d3e] == initial_data[0x4d2e:0x4d3e]
    # done=true is the existing EnableWindow close path, also used for Escape.
    state = request(base, prefix + '/story/review/text/close', {'windowId': window['id'], 'done': True})
    assert state['ending'] is None and state['storyReview']['mainEnabled']
    state = request(base, prefix + '/story/review/close', {})
    assert state['ending'] is None
    reviewed_saved = request(base, prefix + '/save', binary_response=True)
    snapshots.append(('missing-repaint-page16', reviewed_saved, state, initial_data[0x4d2e:0x4d3e], None))
    results = []
    for label, stream, expected, history, saved_cell in snapshots:
        process, fresh_base = start_server()
        try:
            restored = request(fresh_base, '/api/games/load', stream, 'application/octet-stream')
            fresh = request(fresh_base, '/__dev/games/' + restored['id'] + '/step-state')['state']
            fresh_data = bytes.fromhex(fresh['data'])
            assert fresh_data[0x4d2e:0x4d3e] == history and fresh_data[0x4eb7] & 1 == 0
            if saved_cell is not None:assert fresh_data[saved_cell[0]:saved_cell[0] + 3] == saved_cell[1]
            for field in ('area', 'clock', 'health', 'mana', 'level', 'x', 'y'):
                assert restored['state'][field] == expected[field], field
        finally:stop_server(process)
        results.append(dict(branch=label, freshProcessHistory=True, noFalseEnding=True,
                            saveBytes=len(stream), saveSha256=hashlib.sha256(stream).hexdigest()))
    return dict(preparedComponent=True, campaignComplete=False, nativeResourceCallbacksComparedSeparately=True,
                consumedAbsentEventWithoutWindow=True, retainedAdvancedPageAndWrappedCount=True, outcomes=results)


def inert_map_event(base, prepared_save):
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    game=loaded['id'];prefix='/api/games/'+game
    cell=0xce2+(loaded['state']['y']*64+loaded['state']['x']+1)*3
    def probe():
        exported=request(base,'/__dev/games/'+game+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],game,exported['paintHost'])
    original=probe();data=bytes.fromhex(original['data']);index=data[cell+2]
    handle=str(struct.unpack_from('<H',data,0x4960+index*2)[0]);record=original['records'][handle]
    history=data[0x4d2e:0x4d3e]
    for action in (3,7,3):
        before=probe();state=request(base,prefix+'/move',{'action':action});after=probe()
        compare('queued-movement',dict(action=action),before,expected_state=after,expected_messages=state['message'].splitlines())
        data=bytes.fromhex(after['data'])
        assert not state['message'] and not state['storyWindows'] and state['storyMainEnabled']
        assert after['records'][handle]==record and data[cell+2]==index and data[cell+1]&1 and data[0x4d2e:0x4d3e]==history
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
        exported=request(fresh_base,'/__dev/games/'+restored['id']+'/step-state')['state'];data=bytes.fromhex(exported['data'])
        retained=str(struct.unpack_from('<H',data,0x4960+data[cell+2]*2)[0])
        assert exported['records'][retained]==record and data[cell+1]&1 and data[0x4d2e:0x4d3e]==history
    finally:stop_server(process)
    return dict(preparedComponent=True,repeatedEntryMatchedNative=True,eventPreserved=True,freshProcessOwnershipPreserved=True)


def one_shot_message_event(base, prepared_save):
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    game=loaded['id'];prefix='/api/games/'+game
    cell=0xce2+(loaded['state']['y']*64+loaded['state']['x']+1)*3
    def probe():
        exported=request(base,'/__dev/games/'+game+'/step-state')
        return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],game,exported['paintHost'])
    history=bytes.fromhex(probe()['data'])[0x4d2e:0x4d3e]
    for ordinal,action in enumerate((3,7,3)):
        before=probe();state=request(base,prefix+'/move',{'action':action});after=probe()
        compare('queued-movement',dict(action=action),before,expected_state=after,expected_messages=state['message'].splitlines())
        assert ('badly neglected highway' in state['message'])==(ordinal==0)
        assert not state['storyWindows'] and state['storyMainEnabled']
        data=bytes.fromhex(after['data'])
        assert data[0x4d2e:0x4d3e]==history and data[cell+1]&1==0 and data[cell+2]==0
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
        exported=request(fresh_base,'/__dev/games/'+restored['id']+'/step-state')['state']
        data=bytes.fromhex(exported['data'])
        assert data[cell:cell+3]==bytes.fromhex(after['data'])[cell:cell+3] and data[0x4d2e:0x4d3e]==history
    finally:stop_server(process)
    return dict(preparedComponent=True,nativeEntryAndRevisitMatched=True,noStoryHistoryMutation=True,freshProcessClearPreserved=True)


def ordinary_story_events(base, prepared_saves):
    """Prepared HTTP lifecycle; actual native windows are compared separately.

    HTTP state replay retains the existing queued history boundary. The opt-in
    queued story host independently checks actual creation/destruction and its
    declared process-local BUTTON binding. Neither is a campaign claim.
    """
    import campaign_route_rules as rules
    compare = public_step_comparator()['_compare_public_step']
    outcomes = []
    for page in (5, 15):
        loaded = request(base, '/api/games/load', prepared_saves[page], 'application/octet-stream')
        game = loaded['id']; prefix = '/api/games/' + game
        target = (loaded['state']['x'] + 1, loaded['state']['y'])
        cell = 0xce2 + (target[1] * 64 + target[0]) * 3
        def probe():
            exported = request(base, '/__dev/games/' + game + '/step-state')
            return rules.AnimationClockState(exported['state'], exported['animationClockTrace'], game, exported['paintHost'])
        def move(action):
            before = probe()
            result = request(base, prefix + '/move', {'action': action})
            after = probe()
            compare('queued-movement', {'action': action}, before,
                    expected_state=after, expected_messages=result['message'].splitlines())
            return result, after
        entered, after = move(3)
        assert len(entered['storyWindows']) == 1 and not entered['storyMainEnabled']
        window = entered['storyWindows'][0]
        assert window['page'] == page and window['remaining'] == 1 and window['text']
        data = bytes.fromhex(after['data'])
        assert data[0x4d2e + page] == 1 and data[cell + 1] & 1 == 0 and data[cell + 2] == 0
        for route, body in (('/move', {'action': 40}), ('/save', None)):
            try:request(base, prefix + route, body)
            except RuntimeError as error:
                assert isinstance(error.__cause__, urllib.error.HTTPError) and error.__cause__.code == 409
            else:raise AssertionError('Pending story text accepted ' + route)
            assert probe() == after
        closed = request(base, prefix + '/story/text/close', {'windowId': window['id'], 'done': True})
        assert closed['clock'] == entered['clock'] and not closed['storyWindows'] and closed['storyMainEnabled']
        if page == 5:
            move(7)
            revisited, after = move(3)
            assert not revisited['storyWindows']
        else:
            assert closed['ending']['phase'] == 'save'
            after = probe()
        saved = request(base, prefix + '/save', binary_response=True)
        if page == 15:
            winner = request(base, prefix + '/story/ending', {'result': 1})
            assert winner['deathReason'] == 'A Total Winner'
        process, fresh_base = start_server()
        try:
            restored = request(fresh_base, '/api/games/load', saved, 'application/octet-stream')
            fresh = request(fresh_base, '/__dev/games/' + restored['id'] + '/step-state')['state']
            fresh_data = bytes.fromhex(fresh['data'])
            assert fresh_data[cell:cell + 3] == bytes.fromhex(after['data'])[cell:cell + 3]
            assert fresh_data[0x4d2e + page] == 1
            if page == 15:assert fresh_data[0x4eb7] & 1
            for field in ('area', 'clock', 'health', 'mana', 'level', 'x', 'y'):
                assert restored['state'][field] == (closed if page == 15 else revisited)[field], field
        finally:stop_server(process)
        outcomes.append(dict(page=page, gameplayReplayMatched=True, publicWindowLifecycle=True,
                             clearedEventSurvivedRestart=True, endingReached=page == 15,
                             saveBytes=len(saved), saveSha256=hashlib.sha256(saved).hexdigest()))
    return dict(preparedComponent=True, campaignComplete=False,
                nativePresenterScope='actual queued-window host checked separately; HTTP replay uses existing history boundary',
                outcomes=outcomes)


def trap_effects(base, prepared_saves):
    """Prepared fixed-floor components through HTTP; no campaign claim."""
    import campaign_route_rules as rules
    compare = public_step_comparator()['_compare_public_step']
    outcomes = []

    def effect_entries(state, pointer):
        data = bytes.fromhex(state['data'])
        handle = struct.unpack_from('<H', data, pointer)[0]
        if not handle:return []
        record = bytes.fromhex(state['records'][str(handle)])
        return [struct.unpack_from('<5H', record, 4 + index * 10)
                for index in range(struct.unpack_from('<H', record)[0])]

    def persistent_effects(state):
        data = bytes.fromhex(state['data'])
        # Save/load rebuilds handles and spare capacity. Compare every active
        # effect entry and the inline expiry, preserving order and parameters.
        return (data[0x4d16:0x4d18], data[0x4e1e:0x4e28],
                effect_entries(state, 0x4ce6), effect_entries(state, 0x504), effect_entries(state, 0x506))

    for kind in prepared_saves:
        loaded = request(base, '/api/games/load', prepared_saves[kind], 'application/octet-stream')
        game = loaded['id']; prefix = '/api/games/' + game
        initial = loaded['state']; target = (initial['x'] + 1, initial['y'])

        def probe():
            exported = request(base, '/__dev/games/' + game + '/step-state')
            return rules.AnimationClockState(exported['state'], exported['animationClockTrace'], game, exported['paintHost'])

        before = probe(); data = bytes.fromhex(before['data'])
        cell = 0xce2 + (target[1] * 64 + target[0]) * 3
        index = data[cell + 2]
        handle = struct.unpack_from('<H', data, 0x4960 + index * 2)[0]
        assert initial['area'] == 8 and index and data[cell] in (0x22, 0x3d, 0xa1)
        assert bytes.fromhex(before['records'][str(handle)])[4] & 0x7f == kind
        completed = request(base, prefix + '/move', {'action': 3})
        after = probe()
        comparison = compare('queued-movement', {'action': 3}, before,
                             expected_state=after, expected_messages=completed['message'].splitlines())
        result = bytes.fromhex(after['data'])
        assert (completed['x'], completed['y']) == target
        assert result[cell + 1] & 0x10 == 0
        if kind in (13, 14):
            assert result[cell] == data[cell] and result[cell + 2] == index
            assert bytes.fromhex(after['records'][str(handle)])[4] & 0x7f == kind
        else:
            assert result[cell] == (0x25 if data[cell] == 0x22 else 0x40)
            assert result[cell + 2] == 0
        if kind == 13:
            assert any(entry[1:] == (32, 1, 0, 0) for entry in effect_entries(after, 0x504))
        elif kind in (14, 18):
            assert struct.unpack_from('<H', result, 0x4d16)[0] == (struct.unpack_from('<H', data, 0x4d16)[0] + 50) & 65535
            assert struct.unpack_from('<4H', result, 0x4e20) == (64, 0xffce, 0, 0)
        saved = request(base, prefix + '/save', binary_response=True)
        process, fresh_base = start_server()
        try:
            restored = request(fresh_base, '/api/games/load', saved, 'application/octet-stream')
            fresh = request(fresh_base, '/__dev/games/' + restored['id'] + '/step-state')['state']
            fresh_data = bytes.fromhex(fresh['data'])
            assert fresh_data[cell:cell + 2] == result[cell:cell + 2]
            assert bool(fresh_data[cell + 2]) == bool(result[cell + 2])
            if fresh_data[cell + 2]:
                fresh_handle = struct.unpack_from('<H', fresh_data, 0x4960 + fresh_data[cell + 2] * 2)[0]
                assert bytes.fromhex(fresh['records'][str(fresh_handle)]) == bytes.fromhex(after['records'][str(handle)])
            assert persistent_effects(fresh) == persistent_effects(after)
            if kind in (16, 17, 19, 20, 21):
                assert fresh_data[0x4ce8:0x4d1a] == result[0x4ce8:0x4d1a]
                def capacity(state):
                    player = struct.unpack_from('<H', bytes.fromhex(state['data']), 0x4dea)[0]
                    return struct.unpack_from('<I', bytes.fromhex(state['records'][str(player)]), 20)[0]
                assert capacity(fresh) == capacity(after)
            for field in ('area', 'clock', 'health', 'mana', 'level', 'x', 'y'):
                assert restored['state'][field] == completed[field], field
        finally:stop_server(process)
        outcomes.append(dict(kind=kind, nativeManagedPublicMatched=True, orderedRngMatched=True,
                             orderedRngDraws=comparison['randomDraws'], freshProcessPersistence=True,
                             saveBytes=len(saved), saveSha256=hashlib.sha256(saved).hexdigest()))
    return dict(preparedComponent=True, campaignComplete=False, outcomes=outcomes)


def disarm_trap(base, prepared_save):
    """Original fixed-floor8 trap component; no campaign or held-out claim."""
    import subprocess
    from check_public_save_restart import ROOT, DLL
    def compare(inputs,before,after,messages):
        line=json.dumps(dict(operation='player-disarm',input=inputs,state=before))+'\n'
        native=json.loads(subprocess.run([str(ROOT/'analysis/venv/bin/python'),str(ROOT/'analysis/turn_driver.py')],input=line,text=True,capture_output=True,check=True).stdout)
        managed=json.loads(subprocess.run(['dotnet',str(DLL),'--turn-driver'],input=line,text=True,capture_output=True,check=True).stdout)
        assert 'error' not in native and 'error' not in managed,(native,managed)
        assert managed['unsupported'] is None and not managed['evidenceReads']
        assert native['oracleContract']=='whole-native-1038:04a4-disarm-36-35-15'
        assert native['messages']==managed['messages']==messages
        assert native['randomDraws']==managed['randomDraws']
        assert bytes.fromhex(native['state']['data'])[:0x6000]==bytes.fromhex(managed['state']['data'])[:0x6000]==bytes.fromhex(after['data'])[:0x6000]
        for field in ('records','nextHandle'):assert native['state'][field]==managed['state'][field]==after[field],field
    loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
    prefix='/api/games/'+loaded['id']; initial=loaded['state']
    target=[initial['x']+1,initial['y']]
    def raw():return request(base,'/__dev/games/'+loaded['id']+'/step-state')['state']
    before=raw(); data=bytes.fromhex(before['data']);cell=0xce2+(target[1]*64+target[0])*3
    assert data[cell] in (0x22,0x3d,0xa1) and initial['area']==8
    pending=request(base,prefix+'/traps/disarm',{'x':target[0],'y':target[1]})
    assert pending['disarm']=={'x':target[0],'y':target[1]} and pending['clock']==initial['clock']
    pending_raw=raw()
    for route,body,status in (('/move',{'action':1},409),('/traps/disarm/target',{'x':-1,'y':0},400)):
        try:request(base,prefix+route,body)
        except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status
        else:raise AssertionError('Pending Disarm accepted '+route)
        assert raw()==pending_raw
    cancelled=request(base,prefix+'/traps/disarm/cancel',{})
    assert cancelled['disarm'] is None and cancelled['clock']==initial['clock']
    compare({'cursor':target,'stage':'cancel'},before,raw(),
                         pending['message'].splitlines()+cancelled['message'].splitlines())
    before=raw()
    pending=request(base,prefix+'/traps/disarm',{'x':target[0],'y':target[1]})
    completed=request(base,prefix+'/traps/disarm/target',{'x':target[0],'y':target[1]})
    after=raw(); result=bytes.fromhex(after['data'])
    assert completed['disarm'] is None and completed['clock']==initial['clock']+600
    assert result[cell]=={0x22:1,0x3d:2,0xa1:3}[data[cell]]
    compare({'cursor':target,'target':target},before,after,
                         pending['message'].splitlines()+completed['message'].splitlines())
    saved=request(base,prefix+'/save',binary_response=True)
    process,fresh_base=start_server()
    try:
        restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
        fresh=request(fresh_base,'/__dev/games/'+restored['id']+'/step-state')['state']
        fresh_data=bytes.fromhex(fresh['data'])
        assert fresh_data[cell:cell+2]==result[cell:cell+2] and fresh_data[0x4d06:0x4d0e]==result[0x4d06:0x4d0e]
        for field in ('area','clock','health','mana','level','x','y'):assert restored['state'][field]==completed[field],field
    finally:stop_server(process)
    return {'preparedComponent':True,'nativeManagedPublicMatched':True,'cancelWithoutTime':True,
            'pendingCommandsAtomic':True,'trapCleared':True,'timeSpent':600,'freshProcessMapAndExperience':True}


def examine(base, prepared_save):
    """Prepared public flow with actual native0066 and a declared logical host; no browser/campaign claim."""
    import campaign_route_rules as rules
    compare=public_step_comparator()['_compare_public_step']
    for stage in ('cancel','resolve'):
        loaded=request(base,'/api/games/load',prepared_save,'application/octet-stream')
        prefix='/api/games/'+loaded['id'];initial=loaded['state']
        def raw():
            exported=request(base,'/__dev/games/'+loaded['id']+'/step-state')
            return rules.AnimationClockState(exported['state'],exported['animationClockTrace'],loaded['id'],exported['paintHost'])
        before=raw();data=bytes.fromhex(before['data'])
        assert list(struct.unpack_from('<2H',data,0x412c))==before.paint_host['clientRect'][2:]
        client=[(initial['x']-struct.unpack_from('<H',data,0x3d84)[0])*32+16,
                (initial['y']-struct.unpack_from('<H',data,0x4be8)[0])*32+16]
        pending=request(base,prefix+'/examine',{})
        assert pending['examine']=={'x':initial['x'],'y':initial['y']}
        pending_raw=raw()
        for route,body,status in (('/move',{'action':1},409),('/inventory/sort',{},409),('/examine/target',{'x':-1,'y':0},400)):
            try:request(base,prefix+route,body)
            except RuntimeError as error:assert isinstance(error.__cause__,urllib.error.HTTPError) and error.__cause__.code==status
            else:raise AssertionError('Pending Examine accepted '+route)
            assert raw()==pending_raw
        if stage=='cancel':completed=request(base,prefix+'/examine/cancel',{})
        else:completed=request(base,prefix+'/examine/target',{'x':initial['x'],'y':initial['y']})
        assert completed['examine'] is None
        for field in ('clock','health','mana','level','wallet','bank','x','y'):assert completed[field]==initial[field],field
        after=raw()
        compare('player-examine-host',dict(stage=stage,screenPoint=client,clientOrigin=[0,0]),before,expected_state=after,
                expected_messages=pending['message'].splitlines()+completed['message'].splitlines())
        saved=request(base,prefix+'/save',binary_response=True)
        process,fresh_base=start_server()
        try:
            restored=request(fresh_base,'/api/games/load',saved,'application/octet-stream')
            state=restored['state'];assert state['examine'] is None
            for field in ('area','clock','health','mana','level','x','y'):assert state[field]==completed[field],field
            assert state['bag']==completed['bag']
            fresh=request(fresh_base,'/__dev/games/'+restored['id']+'/step-state')
            assert list(struct.unpack_from('<2H',bytes.fromhex(fresh['state']['data']),0x412c))==fresh['paintHost']['clientRect'][2:]
        finally:stop_server(process)
    return dict(preparedComponent=True,nativeManagedPublicMatched=True,original0066HostProjection=True,
                zeroTimeAndRng=True,pendingCommandsAtomic=True,freshProcessLoad=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--prepared-save', type=Path,
                        default=Path(os.environ['COTW_PREPARED_ENDING_SAVE_PATH'])
                        if 'COTW_PREPARED_ENDING_SAVE_PATH' in os.environ else None,
                        help='temporary pre-ending save composed by the managed all suite')
    args = parser.parse_args()
    if args.prepared_save is None or not args.prepared_save.is_file():
        parser.error('a composed pre-ending save is required via --prepared-save or '
                     'COTW_PREPARED_ENDING_SAVE_PATH')

    process, base = start_server()
    try:
        starting_shortcuts = starting_spell_shortcuts(base)
        regeneration = regeneration_keys(base)
        sleep = sleep_scroll(base,args.prepared_save.with_name('sleep-scroll.sav').read_bytes())
        scheduled_sleep = delayed_sleep(base,args.prepared_save.with_name('delayed-sleep.sav').read_bytes())
        pending_teleports = pending_teleport_restart(base,{pointer:args.prepared_save.with_name(f'pending-teleport-{pointer:x}.sav').read_bytes() for pointer in (0x4de0,0x4e1e,0x504,0x506)})
        weapons = [active_weapon(base,args.prepared_save.with_name(f'active-weapon-{seed:x}.sav').read_bytes()) for seed in (0x9e3779b9,0x3c6ef372)]
        cache_fallback = missing_cache_fallback(args.prepared_save.with_name('missing-cache-fallback.sav').read_bytes())
        highway = highway_modal(base,args.prepared_save.with_name('highway-modal.sav').read_bytes())
        story_xp = story_owned_experience(base, args.prepared_save.with_name("story-owned-experience.sav").read_bytes())
        descriptor_modals = [story_descriptor_modal(base,args.prepared_save.with_name(f'story-descriptor-modal-{effect}.sav').read_bytes(),effect) for effect in (103,10,17)]
        campaign_windows = campaign_story_windows(base, args.prepared_save.with_name("campaign-story-windows.sav").read_bytes())
        review = review_story(base, args.prepared_save.with_name("review-story.sav").read_bytes())
        options = gameplay_options(base)
        durations = live_casting_duration_restart()
        spell_menu = spell_menu_restart()
        character = character_details_restart()
        naming = name_object_restart()
        opening = opening_to_town(base)
        fixed_roundtrip = fixed_area_round_trip()
        empty_expiry = empty_player_expiry_restart(args.prepared_save.with_name('empty-player-expiry.sav').read_bytes())
        examined = examine(base,args.prepared_save.read_bytes())
        sorted_pack = sort_pack(base,args.prepared_save.read_bytes())
        sorted_pack_pending = sort_pack(base,args.prepared_save.read_bytes(),0x39)
        sorted_pack_examine = sort_pack(base,args.prepared_save.read_bytes(),0x19)
        bank = bank_deposit(base, args.prepared_save.with_name('bank-deposit.sav').read_bytes())
        free_hand_result = free_hand(base, args.prepared_save.with_name('equipment-ring-boots.sav').read_bytes())
        disarm = disarm_trap(base, args.prepared_save.with_name('disarm-trap.sav').read_bytes())
        saved_disarm = pending_disarm_action_save(base, args.prepared_save.with_name('disarm-trap.sav').read_bytes())
        saved_doors = pending_door_action_save(base, args.prepared_save.read_bytes())
        timed_selectors = timed_item_selectors(base, {(queue, index): args.prepared_save.with_name(f'timed-selector-{queue}-{index}.sav').read_bytes()
                                                     for queue in ('player', 'world') for index in (10, 17)})
        timed_outer = {str(action): timed_item_selectors(base,
            {(queue, index): args.prepared_save.with_name(f'timed-rest-{queue}-{index}.sav').read_bytes()
             for queue in ('player', 'world') for index in (10, 17)}, action)
            for action in (59, 80, 42)}
        rest_interrupt = timed_rest_interrupt(base, {index:args.prepared_save.with_name(f'timed-rest-player-{index}.sav').read_bytes()
                                                    for index in (10, 17)})
        timed_combat = {name: timed_item_selectors(base,
            {(queue, index): args.prepared_save.with_name(f'attack-selector-{name}-{queue}-{index}.sav').read_bytes()
             for queue in ('player', 'world') for index in (10, 17)}, action=7)
            for name in ('alive', 'lethal')}
        timed_combat['disarm'] = timed_item_selectors(base,
            {(queue, index): args.prepared_save.with_name(f'disarm-selector-{queue}-{index}.sav').read_bytes()
             for queue in ('player', 'world') for index in (10, 17)}, disarm=True)
        missing_resources = missing_story_resources(base, args.prepared_save.with_name('ordinary-story-event-0.sav').read_bytes(), args.prepared_save.with_name('story-missing-page-review.sav').read_bytes())
        inert_event = inert_map_event(base, args.prepared_save.with_name('inert-map-event.sav').read_bytes())
        one_shot_event = one_shot_message_event(base, args.prepared_save.with_name('one-shot-message-event.sav').read_bytes())
        ordinary_events = ordinary_story_events(base, {page: args.prepared_save.with_name(f'ordinary-story-event-{page}.sav').read_bytes() for page in (5, 15)})
        trap_effect_result = trap_effects(base, {kind: args.prepared_save.with_name(f'trap-effect-{kind}.sav').read_bytes() for kind in (13, 14, 16, 17, 18, 19, 20, 21)})
        running_result = running_command(base,args.prepared_save.with_name('running-corridor.sav').read_bytes(),args.prepared_save.with_name('running-experience.sav').read_bytes())
        paint_transport = public_paint_transport(base,args.prepared_save)
        equipment = equipment_ring_boots(base, args.prepared_save.with_name('equipment-ring-boots.sav').read_bytes())
        purchase = merchant_purchase(base, args.prepared_save.with_name('merchant-purchase.sav').read_bytes(), args.prepared_save.with_name('merchant-purchase-insufficient.sav').read_bytes())
        junk_save = args.prepared_save.with_name('junk-store.sav').read_bytes()
        junk = junk_store(base, junk_save)
        sale_window = sale_open_container(base, junk_save)
        carried_sales = merchant_carried_sales(base, junk_save)
        fatal_equipment = merchant_fatal_equipment(base, junk_save)
        containers = container_inventory(base, args.prepared_save.with_name('container-inventory.sav').read_bytes())
        purse_roundtrip = purse_currency_roundtrip(base)
        named_purse_alias = named_purse_alias_refusal(base)
        thief_window = thief_stolen_open_container(base)
        two_handed_window = two_handed_attack_window(base)
        name_roundtrips = name_allocation_roundtrips(base)
        inventory_windows = inventory_window_save(base, args.prepared_save.with_name('container-windows.sav').read_bytes(), args.prepared_save.with_name('container-window-transfers.sav').read_bytes())
        ground_windows = ground_inventory_window_save(base, args.prepared_save.with_name('container-ground-windows.sav').read_bytes())
        timed_list = timed_item_selectors(base, {(queue, index): args.prepared_save.with_name(f'timed-list-{pointer:x}-{index}.sav').read_bytes() for queue, pointer in (('fast',0x506),('slow',0x504)) for index in (10,17)}, timed_lists=True)
        cached_entry = cached_entry_choice(base, args.prepared_save.with_name('cached-entry-choice.sav').read_bytes())
        cached_selectors = cached_entry_item_selectors(base, {storage: args.prepared_save.with_name(f'cached-town-selector-{storage}.sav').read_bytes() for storage in ('memory', 'disk')})
        trapdoor_entry = trapdoor_cached_entry_choice(base, args.prepared_save.with_name('trapdoor-cached-entry-choice.sav').read_bytes())
        rune_entry = [rune_cached_entry_choice(base, args.prepared_save.with_name('rune-cached-entry-choice.sav').read_bytes(), animation) for animation in (False,True)]
        opening_zero_cache = opening_fixed_zero_clock_cache(base, args.prepared_save.with_name('opening-fixed-zero-clock-cache.sav').read_bytes())
        fixed_zero_cache = fixed_zero_clock_cache(base, args.prepared_save.with_name('fixed-zero-clock-cache.sav').read_bytes())
        zero_cache = zero_clock_cache(base, args.prepared_save.with_name('zero-clock-cache.sav').read_bytes())
        learned_curse_xp = learned_remove_curse_level_choice(base, args.prepared_save.with_name('learned-remove-curse-level-choice.sav').read_bytes())
        learned_curse = learned_remove_curse(base, args.prepared_save.with_name('learned-remove-curse.sav').read_bytes(), args.prepared_save.with_name('learned-remove-curse-empty.sav').read_bytes())
        remove_curse = ordered_remove_curse(base, args.prepared_save.with_name('ordered-remove-curse.sav').read_bytes())
        identify = ordered_identify(base, args.prepared_save.with_name('ordered-identify.sav').read_bytes())
        queued_item_choice = item_queued_experience(base, args.prepared_save.with_name('item-queued-experience.sav').read_bytes())
        fountain_choice = fountain_level_choice(args.prepared_save.with_name('fountain-next-level.sav').read_bytes())
        charged = compound_charged(base, args.prepared_save.with_name('compound-charged.sav').read_bytes())
        gain_level = ordered_gain_level(base, args.prepared_save.with_name('ordered-gain-level.sav').read_bytes())
        quantities = quantity_selection(base, args.prepared_save.with_name('quantity-selection.sav').read_bytes())
        rune_arguments = rune_ignored_arguments(base, args.prepared_save.with_name('rune-expiry-ignored-args.sav').read_bytes())
        merchant_identification = carried_merchant_identification(base)
        restored_sage = restored_sage_default_fee(base)
        merchant_casting = merchant_learned_casting(base)
        merchant_player_expiry = merchant_player_target_expiry(base, args.prepared_save.with_name('merchant-player-target.sav').read_bytes())
        loaded_target = loaded_target_command(base)
        saved_target = pending_target_save(base)
        saved_point_target = pending_point_target_save(base)
        delayed_spell = delayed_learning(base, args.prepared_save.with_name('delayed-learning.sav').read_bytes())
        delayed_target = delayed_item_target(base, args.prepared_save.with_name('scheduled-target-item.sav').read_bytes())
        delayed_selectors = delayed_item_selectors(base, {index:args.prepared_save.with_name(f'scheduled-selector-{index}.sav').read_bytes() for index in (10,17)})
        item_requests = original_item_requests(base, args.prepared_save.read_bytes())
        ending = open_ending_flow(base, args.prepared_save.read_bytes())
        if ending['phase'] != 'save' or ending['page']['id'] != 15:
            raise AssertionError('Prepared public ending did not reach page15 Save As')
        if ending['completed']['deathReason'] != 'A Total Winner':
            raise AssertionError('Prepared public ending did not resolve the winner text')
        print(json.dumps({
            'result': 'bounded-public-chapters-pass',
            'opening': opening,
            'nameObjectRestart': naming,
            'liveCastingDurationRestart': durations,
            'spellMenuRestart': spell_menu,
            'characterDetailsRestart': character,
            'gameplayOptions': options,
            'reviewStory': review,
            'campaignStoryWindows': campaign_windows,
            'storyOwnedExperience': story_xp,
            'storyDescriptorModals': descriptor_modals,
            'nameObjectRestart': name_object_restart(),
            'highwayModal': highway,
            'startingSpellShortcuts': starting_shortcuts,
            'regenerationKeys': regeneration,
            'sleepScroll': sleep,
            'scheduledSleep': scheduled_sleep,
            'pendingTeleportRestart': pending_teleports,
            'activeWeapons': weapons,
            'missingCacheFallback': cache_fallback,
            'fixedAreaRoundTrip': fixed_roundtrip,
            'emptyPlayerExpiryRestart': empty_expiry,
            'examine':examined,
            'containers': containers,
            'purseRoundtrip': purse_roundtrip,
            'namedPurseAlias': named_purse_alias,
            'thiefStolenWindow': thief_window,
            'twoHandedWindow': two_handed_window,
            'saleOpenContainer': sale_window,
            'merchantCarriedSales': carried_sales,
            'merchantFatalEquipment': fatal_equipment,
            'nameAllocationRoundtrips': name_roundtrips,
            'inventoryWindows': inventory_windows,
            'groundInventoryWindows': ground_windows,
            'quantitySelection': quantities,
            'delayedLearning': delayed_spell,
            'delayedItemTarget': delayed_target,
            'delayedItemSelectors': delayed_selectors,
            'runeIgnoredArguments': rune_arguments,
            'carriedMerchantIdentification': merchant_identification,
            'restoredSageDefaultFee': restored_sage,
            'merchantLearnedCasting': merchant_casting,
            'merchantPlayerExpiry': merchant_player_expiry,
            'loadedTargetCommand': loaded_target,
            'pendingTargetSave': saved_target,
            'pendingPointTargetSave': saved_point_target,
            'orderedIdentify': identify,
            'orderedGainLevel': gain_level,
            'compoundCharged': charged,
            'itemQueuedExperience': queued_item_choice,
            'fountainLevelChoice': fountain_choice,
            'orderedRemoveCurse': remove_curse,
            'learnedRemoveCurse': learned_curse,
            'learnedRemoveCurseLevelChoice': learned_curse_xp,
            'timedListSelectors': timed_list,
            'cachedEntryChoice': cached_entry,
            'cachedEntryItemSelectors': cached_selectors,
            'runeCachedEntry': rune_entry,
            'trapdoorCachedEntry': trapdoor_entry,
            'zeroClockCache': zero_cache,
            'fixedZeroClockCache': fixed_zero_cache,
            'openingFixedZeroClockCache': opening_zero_cache,
            'originalItemRequests': item_requests,
            'bank': bank,
            'junkStore': junk,
            'merchantPurchase': purchase,
            'freeHand': free_hand_result,
            'runningCommand': running_result,
            'sortPack':sorted_pack,
            'sortPackPendingTime':sorted_pack_pending,
            'sortPackPendingExamine':sorted_pack_examine,
            'paintHostReplay': paint_transport,
            'equipmentRingBoots': equipment,
            'disarmTrap': disarm,
            'savedDisarmAction': saved_disarm,
            'savedDoorActions': saved_doors,
            'timedItemSelectors': timed_selectors,
            'timedRestInterrupt': rest_interrupt,
            'timedRestAndSearchSelectors': timed_outer,
            'timedCombatSelectors': timed_combat,
            'missingStoryResources': missing_resources,
            'ordinaryStoryEvents': ordinary_events,
            'oneShotMessageEvent': one_shot_event,
            'inertMapEvent': inert_event,
            'trapEffects': trap_effect_result,
            'preparedEnding': {
                'page': ending['page']['id'], 'phase': ending['phase'],
                'winnerText': ending['completed']['deathReason'],
                'saveStreamBytes': len(ending['stream']),
                'saveStreamSha256': ending['streamSha256'],
            },
            'campaignComplete': False,
            'unverifiedConnection': 'new-character town -> Level6 parchment -> later floors -> acquired Hrungnir amulet',
        }))
    finally:
        stop_server(process)


if __name__ == '__main__':
    main()
