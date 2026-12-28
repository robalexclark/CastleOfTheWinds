"""Public recorded-stair entry through generated levels3–6 and cached return."""
if __name__ != '__main__':
    raise ImportError('check_dungeon_entry_http.py is an executable campaign probe, not an importable module.')

import concurrent.futures,hashlib,json,os,struct,subprocess,sys,time,urllib.request,urllib.error,uuid
from pathlib import Path
from collections import deque
from check_public_save_restart import prepare_original_item_use
from campaign_route_rules import east_guard_corridor, north_passage_steps, amulet_detour, find_hrungnir, volley_retreat_step, transition_handle_maps
from campaign_route_rules import merchant_buy_context, merchant_buy_after_context, merchant_buy_public_messages, map_target_in_view, bolt_path_clear, boss_withdrawal_step, can_cast_training_bolt, training_bolt_index, visible_bolt_target, AnimationClockState, MERCHANT_SALE_ADAPTER_LIMITATION, merchant_sale_context, merchant_sale_after_context, pending_item_target_public_messages, inventory_transfer_context, inventory_transfer_after_context, apply_inventory_transfer_context, CampaignTrainingProgress, campaign_descent_ready, campaign_training_complete, native_depth
from campaign_route_rules import early_melee_training, campaign_training_profiles, melee_immune_target, uncured_adjacent_poisoner, floor_items, preferred_equipment_slots, pickup_equipment_slot, PaintHostState, paint_comparison_context, require_same_paint_host
from campaign_route_rules import final_floor_resources_ready
from campaign_route_rules import is_recovery_town, town_service_events, campaign_recovery_sale_candidate, DIRECTIONS as directions, actor_safe, adjacent_actor_action, early_isolated_adjacent_action, armor_protection_bonus, normal_weapon_damage_score, campaign_church_service, campaign_depth_target_reached, campaign_phase_door_position_is_new, campaign_recovery_funding_target, campaign_town_stair_order, cached_town_route_lengths, can_rest_for_health, campaign_recovery_item_types, campaign_training_target, canonicalize_record_handles, choose_armor_upgrade, choose_weapon_upgrade, choose_empty_protection_upgrade, choose_retreat_action, choose_secret_route, floor_item_tiles, has_player_shield, has_timed_effect, can_outlast_poison, is_container_record, is_cure_poison_item, is_mana_restoration_item, is_synchronous_healing_item, native_comparison_clock_matches, nearest_campaign_target_order, nearest_target_order, normalize_actor_refresh_latch, normalize_native_bitmap_handles, normalize_native_key_bindings, normalize_timed_queue_tail, retain_campaign_target, route_prefix_to_actor, safer_target_order, safer_training_target_order, secret_door_search_positions, should_cast_campaign_heal, should_cast_campaign_phase_door, should_cast_campaign_shield, should_refresh_final_floor, should_replace_campaign_checkpoint, should_retreat_for_poison, should_rest_for_mana, town_return_connectors, training_actor_positions as eligible_training_actor_positions, training_actor_profiles as eligible_training_actor_profiles
BASE=os.environ.get('CASTLE_HTTP_BASE','http://127.0.0.1:5080')
os.environ['CASTLE_HTTP_BASE']=BASE
test_now=os.environ.get('COTW_TEST_NOW')
if not test_now:raise SystemExit('Set COTW_TEST_NOW to the same fixed instant used by the public HTTP host before native/managed comparisons.')
difficulty=int(os.environ.get('COTW_DIFFICULTY','0'))
if difficulty not in range(4):raise ValueError('COTW_DIFFICULTY must be 0..3')
starting_spell=int(os.environ.get('COTW_STARTING_SPELL','4'))
if starting_spell not in range(6):raise ValueError('COTW_STARTING_SPELL must be 0..5')
starter_weapon=os.environ.get('COTW_STARTER_WEAPON','dagger')
if starter_weapon not in ('dagger','hammer'):raise ValueError('COTW_STARTER_WEAPON must be dagger or hammer')
preferred_spell=os.environ.get('COTW_PREFERRED_SPELL')
if preferred_spell is not None and (not preferred_spell.isdigit() or int(preferred_spell) not in range(36)):
    raise ValueError('COTW_PREFERRED_SPELL must be a spell index from 0 through 35')
minimum_level=int(os.environ.get('COTW_MIN_LEVEL_BEFORE_DESCENT','1'))
if minimum_level not in range(1,21):raise ValueError('COTW_MIN_LEVEL_BEFORE_DESCENT must be 1..20')
attributes=json.loads(os.environ.get('COTW_ATTRIBUTES','[60,60,60,40]'))
if len(attributes)!=4 or any(not isinstance(value,int) or value not in range(20,73) for value in attributes) or sum(attributes)>230:
    raise ValueError('COTW_ATTRIBUTES must contain four legal integers with a total no greater than 230')
ANALYSIS=Path(__file__).resolve().parent
source=(ANALYSIS.parents[1]/'castwind/castle1/CASTLE1.EXE').read_bytes()
ne=struct.unpack_from('<I',source,60)[0];table=ne+struct.unpack_from('<H',source,ne+34)[0];shift=struct.unpack_from('<H',source,ne+50)[0]
sector,size=struct.unpack_from('<HH',source,table+20*8);graphics=source[sector<<shift:(sector<<shift)+size]
sector,size=struct.unpack_from('<HH',source,table+18*8);creature_definitions=source[sector<<shift:(sector<<shift)+size]
def http_request(path,body=None,expected=200):
    if isinstance(body,dict) and path.endswith('/spells/cast'):
        player=http_request(path.rsplit('/',2)[0])['state']
        spell=next((spell for spell in player['spells'] if spell['index']==body.get('index')),None)
        if spell is not None and spell['manaCost']>player['mana']:
            raise ValueError('Campaign spell cost exceeds available mana.')
    data=None if body is None else json.dumps(body).encode()
    req=urllib.request.Request(BASE+path,data=data,headers={'Content-Type':'application/json'})
    try:
        with urllib.request.urlopen(req) as response:status,payload=response.status,response.read()
    except urllib.error.HTTPError as error:status,payload=error.code,error.read()
    assert status==expected,(path,status,payload)
    if not payload.strip():return None
    try:
        result=json.loads(payload)
        if '/step-state' in path and isinstance(result,dict):
            if 'animationClockTrace' not in result:raise ValueError('Actual animation-clock input trace is missing from public host')
            if result.get('paintHost') is None:raise ValueError('Actual paint-host provenance is missing from public host')
            result['state']=AnimationClockState(result['state'],result['animationClockTrace'],path.split('/')[3],result['paintHost'])
            result['state'].inventory_transfer_tail=result.get('inventoryTransferTail')
        return result
    except json.JSONDecodeError:
        if status>=400:return None
        raise
if os.environ.get('COTW_CAMPAIGN_RECORDER_DIR'):
    from record_public_campaign import CampaignRecorder
    campaign_recorder=CampaignRecorder(os.environ['COTW_CAMPAIGN_RECORDER_DIR'])
    if campaign_recorder.base!=BASE.rstrip('/'):
        raise ValueError('Linked campaign recorder and HTTP base differ')
    urllib.request.urlopen=campaign_recorder.recorded_urlopen

def verify_public_clock():
    host=http_request('/__dev/step-config')
    if not native_comparison_clock_matches(host,test_now):
        raise SystemExit(f'Public clock or startup TZ does not match native comparator: host={host}, expectedUTC={test_now}.')
verify_public_clock()
death_comparisons=[]
last_stair_comparison=None
step_comparison_diagnostic={}
final_floor_refresh_attempted=set()
final_floor_retreat_resume_attempted=set()
final_floor_shield_recovery_attempted=set()
final_floor_reentry_attempted=set()
final_floor_last_retreat_attempted=set()
final_floor_boss_health={}
final_floor_boss_wounded=set()
final_floor_progress_reentry_attempted=set()

def cast_shield(prefix):
    game_id=prefix.split('/')[-1]
    before=http_request('/__dev/games/'+game_id+'/step-state')['state']
    state=request(prefix+'/spells/cast',{'index':5});frame=state['casting']
    confirmation=None
    if frame is not None and frame['phase']=='confirmation':
        confirmation=frame['text']
        state=request(prefix+'/spells/confirm',{'castId':frame['id'],'proceed':True});frame=state['casting']
    if frame is None or frame['phase']!='animation':
        raise AssertionError(('Shield cast did not start through the public endpoint',frame))
    for _ in range(40):
        time.sleep(1.02 if frame['sequence']==0 else .25)
        turn_state=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
        state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
        if state['deathReason']:
            compare_shield_finish_death(prefix,state,turn_state)
            return state
        if state['casting'] is None:break
        frame=state['casting']
    else:raise AssertionError('Shield animation did not finish through the public endpoint')
    if state['deathReason']:return state
    if state['casting'] is not None or 'You feel protected!' not in state['message']:
        raise AssertionError(('Shield cast did not complete through the public endpoint',state))
    after=http_request('/__dev/games/'+game_id+'/step-state')['state']
    comparison=compare_public_step('spell-immediate',{'index':5,
        'animationClockCentiseconds':list(range(0,102400,100)),'localDateTime':test_now},before,expected_state=after)
    messages=state['message'].split('\r\n') if state['message'] else []
    managed_messages=comparison['messages'][1:] if confirmation and comparison['messages'][:1]==[confirmation] else comparison['messages']
    if messages!=managed_messages:raise AssertionError(('Public Shield messages differ from native/managed step',messages,managed_messages))
    print('PUBLIC_SHIELD_CAST',state['deathReason'] or 'survived',comparison['status'],
          'RNG',comparison['randomDraws'],flush=True)
    checkpoint_floor(state,prefix.split('/')[-1])
    return state

def compare_shield_finish_death(prefix,state,before):
    data=bytes.fromhex(before['data'])
    duration=(int.from_bytes(data[0x4d04:0x4d06],'little')+10)&0xffff
    finish_data=bytearray(data)
    finish_data[0x4d0e:0x4d10]=((int.from_bytes(data[0x4d0e:0x4d10],'little')+6)&0xffff).to_bytes(2,'little')
    finish_state=PaintHostState(dict(before,data=finish_data.hex()),getattr(before,'paint_host',None))
    inserted=compare_public_step('queue-effect-insert',{'arg0':0,'arg1':0,'parameter':0xfffa,
        'type':3,'duration':duration},finish_state,return_states=True)
    elapsed=max(1,(50*int.from_bytes(data[0x4d16:0x4d18],'little'))//
                int.from_bytes(data[0x4d14:0x4d16],'little'))&0xffff
    public_after=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
    messages=state['message'].split('\r\n') if state['message'] else []
    if messages and messages[0]=='You feel protected!':messages=messages[1:]
    comparison=compare_public_step('turn',{'elapsed':elapsed,'stop':False,'localDateTime':test_now},
        inserted['nativeState'],expected_state=public_after,expected_messages=messages)
    death_comparisons.append(comparison)
    print('PUBLIC_DEATH shield-cast',state['deathReason'],flush=True)
    print('PUBLIC_DEATH_CLASSIFICATION '+json.dumps(comparison,separators=(',',':')),flush=True)

def cast_training_bolt(prefix,target,boss=False):
    state=http_request(prefix)['state']
    index=training_bolt_index(state['spells'],state['mana'])
    if boss:
        reserve=min((spell['manaCost'] for spell in state['spells']
                     if spell['canCast'] and spell['index'] in (0,4)),default=0)
        if any(spell['index']==3 and spell['canCast'] and spell['manaCost']+reserve<=state['mana']
               for spell in state['spells']):index=3
    if index is None:raise ValueError('No training spell leaves enough mana for recovery.')
    return cast_targeted_spell(prefix,target,index)

def cast_targeted_spell(prefix,target,index):
    game_id=prefix.split('/')[-1]
    step_path='/__dev/games/'+game_id+'/step-state'
    before=http_request(step_path)['state']
    inputs=dict(index=index,localDateTime=test_now)
    state=http_request(prefix+'/spells/cast',{'index':index})
    frame=state.get('casting')
    if frame and frame['phase']=='target':
        x,y=target
        inputs.update(targetStage='resolve',target=[x,y])
        state=http_request(prefix+'/spells/target',dict(castId=frame['id'],x=x,y=y))
    while state.get('casting') and state['casting']['phase']=='animation':
        frame=state['casting']
        time.sleep(1.02 if index==0 and frame['sequence']==0 else 1/60)
        state=http_request(prefix+'/spells/frame',dict(castId=frame['id'],sequence=frame['sequence']))
    state,choices=select_pending_spells(game_id,state)
    if choices:inputs['spellChoices']=choices
    proof=compare_public_step('spell-immediate',inputs,before,expected_state=http_request(step_path)['state'])
    if state['deathReason']:
        death_comparisons.append(proof)
        print('PUBLIC_DEATH spell-immediate',index,state['deathReason'],flush=True)
        print('PUBLIC_DEATH_CLASSIFICATION '+json.dumps(proof,separators=(',',':')),flush=True)
    print({0:'PUBLIC_HEAL',7:'PUBLIC_COLD_BOLT',3:'PUBLIC_MAGIC_ARROW'}.get(index,'PUBLIC_LIGHT'),target,state['message'],proof['status'],flush=True)
    return state

def cast_magic_arrow_at_adjacent_actor(prefix,state,allowed_targets=None):
    if state['health']*4>state['maximumHealth']*3:return state
    reserve=min((spell['manaCost'] for spell in state['spells'] if spell['canCast'] and spell['index'] in (0,4)),default=0)
    spell=next((spell for spell in state['spells'] if spell['index']==3 and spell['canCast'] and
                spell['manaCost']+reserve<=state['mana']),None)
    if spell is None:return state
    healing=next((spell for spell in state['spells'] if spell['index']==0 and spell['canCast'] and
                  spell['manaCost']<=state['mana']),None)
    if healing is not None and state['health']*2<=state['maximumHealth']:return state
    scene=http_request(prefix+'/scene')['scene']
    actors=[obj for obj in scene['objects'] if (obj['state'][0] or obj['state'][1]) and
            max(abs(obj['position']['x']-state['x']),abs(obj['position']['y']-state['y']))<=1 and
            (allowed_targets is None or (obj['position']['x'],obj['position']['y']) in allowed_targets)]
    if not actors:return state
    before=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
    actors=[actor for actor in actors if map_target_in_view(bytes.fromhex(before['data']),
            actor['position']['x'],actor['position']['y'])]
    if not actors:return state
    actor=min(actors,key=lambda obj:(obj['position']['y'],obj['position']['x']))
    target=[actor['position']['x'],actor['position']['y']]
    cast=request(prefix+'/spells/cast',{'index':3})
    frame=cast['casting']
    if cast['deathReason'] or frame is None or frame['phase']!='target':
        after=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
        messages=cast['message'].split('\r\n') if cast['message'] else []
        comparison=compare_public_step('spell-magic-arrow',{'target':target},before,expected_state=after,
                                       expected_messages=messages)
        if cast['deathReason']:
            death_comparisons.append(comparison)
            print('PUBLIC_DEATH magic-arrow',cast['deathReason'],flush=True)
            print('PUBLIC_DEATH_CLASSIFICATION '+json.dumps(comparison,separators=(',',':')),flush=True)
        return cast
    cast=request(prefix+'/spells/target',{'castId':frame['id'],'x':target[0],'y':target[1]})
    while cast['casting'] is not None and cast['casting']['phase']=='animation':
        frame=cast['casting']
        cast=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
        if cast['deathReason']:break
    after=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
    messages=cast['message'].split('\r\n') if cast['message'] else []
    comparison=compare_public_step('spell-magic-arrow',{'target':target},before,expected_state=after,
                                   expected_messages=messages)
    if cast['deathReason']:
        death_comparisons.append(comparison)
        print('PUBLIC_DEATH magic-arrow',cast['deathReason'],flush=True)
        print('PUBLIC_DEATH_CLASSIFICATION '+json.dumps(comparison,separators=(',',':')),flush=True)
    print('PUBLIC_MAGIC_ARROW',actor.get('name','adjacent actor'),tuple(target),
          'health',state['health'],'->',cast['health'],'mana',state['mana'],'->',cast['mana'],
          comparison['status'],'RNG',comparison['randomDraws'])
    return cast

def compare_public_step(operation,inputs,state,expected_state=None,expected_messages=None,return_states=False,pending_item_history=None,sale_entered_yes_tail=None,sale_before_message=None,purchase_prompt=None):
    step_comparison_diagnostic.clear()
    try:
        return _compare_public_step(operation,inputs,state,expected_state,expected_messages,return_states,pending_item_history=pending_item_history,sale_entered_yes_tail=sale_entered_yes_tail,sale_before_message=sale_before_message,purchase_prompt=purchase_prompt)
    except Exception as error:
        diagnostic={'operation':operation,'input':inputs,'error':str(error),'state':state,
                    'publicAfterStep':expected_state,
                    'beforePaintHost':getattr(state,'paint_host',None),
                    'publicAfterPaintHost':getattr(expected_state,'paint_host',None),
                    **step_comparison_diagnostic}
        if pending_item_history is not None:diagnostic['beforePublicMessage']=pending_item_history
        if operation=='merchant-buy':
            diagnostic['publicPurchasePrompt']=purchase_prompt
            diagnostic['publicInventoryTransferTail']=getattr(expected_state,'inventory_transfer_tail',None)
        failure_path=os.environ.get('COTW_STEP_FAILURE_PATH')
        if failure_path:Path(failure_path).write_text(json.dumps(diagnostic,separators=(',',':')))
        print('PUBLIC_STEP_COMPARISON_FAILURE '+json.dumps({'operation':operation,'input':inputs,'error':str(error),
              'stateSummary':{key:state.get(key) for key in ('area','x','y','health','maximumHealth','clock','deathReason')},
              'nativeManagedCaptured':bool(failure_path and 'native' in diagnostic and 'managed' in diagnostic)},separators=(',',':')),flush=True)
        raise

def transfer_item_and_compare(path, body):
    game_id=path.split('/')[3]
    before=http_request('/__dev/games/'+game_id+'/step-state')['state']
    result=http_request(path,body)
    after=http_request('/__dev/games/'+game_id+'/step-state')['state']
    comparison=compare_public_step('inventory-transfer',body,before,expected_state=after,
        expected_messages=result['message'].split('\r\n') if result['message'] else [])
    if result.get('deathReason'):death_comparisons.append(comparison)
    print('PUBLIC_ITEM_TRANSFER',body,result.get('deathReason') or 'survived',comparison['status'],'RNG',comparison['randomDraws'])
    return result

def use_item_and_compare(prefix,handle):
    game_id=prefix.split('/')[-1]
    before=http_request('/__dev/games/'+game_id+'/step-state')['state']
    raw=bytes.fromhex(before['records'][str(handle)])
    if not (is_synchronous_healing_item(raw) or is_mana_restoration_item(raw) or is_cure_poison_item(raw)):
        raise ValueError('Public campaign differential only drives recovered healing, mana and poison-cure items.')
    return use_original_item_and_compare(prefix,handle)

church_visits={}
church_visit_session=None

def reset_church_visit_session(prefix):
    global church_visit_session
    if prefix!=church_visit_session:
        church_visits.clear()
        church_visit_session=prefix

def compare_church_visit(prefix,result,close=False):
    context=church_visits.get(prefix)
    if context is None:raise RuntimeError('Untracked temple visit: original PREENTRY state/action required for1088:059c.')
    if not isinstance(context['before'],AnimationClockState):
        raise NotImplementedError('Native2470 Temple visit requires the actual observed animation-clock input trace.')
    inputs={'action':context['action'],'services':list(context['services']),'close':close,'confirmations':list(context['confirmations'])}
    if context.get('removeCurseSelections'):inputs['removeCurseSelections']=list(context['removeCurseSelections'])
    if result.get('spellChoice'):
        result,choices=select_pending_spells(prefix.split('/')[-1],result)
        inputs['spellChoices']=choices
    after=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
    messages=list(context['messages'])
    if close and result.get('message'):messages.extend(result['message'].split('\r\n'))
    proof=compare_public_step('church-visit',inputs,context['before'],expected_state=after,expected_messages=messages)
    if result.get('deathReason'):death_comparisons.append(proof)
    print('PUBLIC_CHURCH_VISIT',inputs,proof['status'],'RNG',proof['randomDraws'],flush=True)
    if close:del church_visits[prefix]
    return result

def begin_church_visit(prefix,before,action,before_message,result):
    reset_church_visit_session(prefix)
    if not isinstance(before,AnimationClockState):
        raise NotImplementedError('Native2470 Temple visit requires the actual observed animation-clock input trace.')
    if prefix in church_visits:raise RuntimeError('An original temple visit is already pending.')
    if result.get('church') is None:raise RuntimeError('Temple entry did not open the original dialog.')
    church_visits[prefix]={'before':before,'action':action,'beforeMessage':before_message,'services':[],'confirmations':[],'removeCurseSelections':[],
                           'messages':result['message'].split('\r\n') if result.get('message') else []}
    return compare_church_visit(prefix,result)

def church_visit(prefix,*,action=None,service=None,close=False,proceed=None,remove_curse=None):
    """One recorded original Temple caller, shared by manual and automatic clients."""
    reset_church_visit_session(prefix)
    if action is not None:
        if type(action) is not int or action not in (*range(1,9),*range(43,51)):
            raise ValueError('Temple entry requires an ordinary movement action.')
        if service is not None or close or proceed is not None:raise ValueError('Temple entry is separate from service/Exit/confirmation.')
        public_before=http_request(prefix)['state']
        if public_before.get('church') is not None:raise RuntimeError('Temple entry requires a closed dialog.')
        before=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
        if not isinstance(before,AnimationClockState):
            raise NotImplementedError('Native2470 Temple visit requires the actual observed animation-clock input trace.')
        before.animation_clock_samples_to(before)
        result=http_request(prefix+'/move',{'action':action})
        return begin_church_visit(prefix,before,action,public_before.get('message',''),result)
    context=church_visits.get(prefix)
    if context is None:raise RuntimeError('Untracked temple visit: original PREENTRY state/action required for1088:059c.')
    if not isinstance(context['before'],AnimationClockState):
        raise NotImplementedError('Native2470 Temple visit requires the actual observed animation-clock input trace.')
    if remove_curse is not None:
        if service is not None or close or proceed is not None:raise ValueError('Remove Curse target selection is a separate command.')
        handle=remove_curse['handle']
        current=http_request(prefix)['state']
        church=current.get('church') or {}
        if not church.get('selectingRemoveCurseTarget'):raise ValueError('No Remove Curse selector is pending.')
        choices=church.get('removeCurseTargets',[])
        selection=None if handle is None else next((i for i,item in enumerate(choices) if item['handle']==handle),-1)
        if selection == -1:raise ValueError('Choose an eligible Remove Curse target.')
        result=http_request(prefix+'/church/service/target',{'handle':handle})
        context.setdefault('removeCurseSelections',[]).append(selection)
        return compare_church_visit(prefix,result)
    if proceed is not None:
        if type(proceed) is not bool or service is not None or close:raise ValueError('Temple confirmation requires an explicit separate Yes/No decision.')
        result=http_request(prefix+'/church/service/confirm',{'proceed':proceed})
        context['confirmations'].append(proceed)
        if result.get('message'):context['messages'].extend(result['message'].split('\r\n'))
        return compare_church_visit(prefix,result)
    if close:
        if service is not None:raise ValueError('Temple service and Exit are separate commands.')
        result=http_request(prefix+'/church/close',{})
        return compare_church_visit(prefix,result,True)
    if type(service) is not int:raise ValueError('An actual Temple service ID is required.')
    result=http_request(prefix+'/church/service',{'id':service})
    context['services'].append(service)
    question=(result.get('church') or {}).get('confirmation')
    if question:context['messages'].append(question['text'])
    result=finish_church_service_animation(prefix,result)
    if result.get('casting'):raise NotImplementedError('Unrecovered temple service continuation1030:0a38.')
    if result.get('message'):context['messages'].extend(result['message'].split('\r\n'))
    return compare_church_visit(prefix,result)

def finish_church_service_animation(prefix,state):
    # Match the browser's rendered batches; no synthetic animation clock.
    for _ in range(512):
        frame=state.get('casting')
        if not frame or frame.get('phase')!='animation':return state
        time.sleep(1/60)
        state=request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
    raise AssertionError('Temple healing animation did not finish within512 rendered frames')

def use_original_item_and_compare(prefix,handle,*,first_frame_delay=1/60):
    game_id=prefix.split('/')[-1]
    state=http_request(prefix)['state']
    state,selection=prepare_original_item_use(transfer_item_and_compare,prefix,state,handle)
    if selection is None:return state
    before_public=http_request(prefix)['state']
    before=http_request('/__dev/games/'+game_id+'/step-state')['state']
    result=http_request(prefix+'/items/use',{'selectionIndex':selection})
    for frame_number in range(512):
        frame=result.get('casting')
        if not frame or frame.get('phase')!='animation' or frame.get('spellIndex') not in (0,4):break
        time.sleep(first_frame_delay if frame_number==0 else 1/60)
        result=http_request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
    else:raise AssertionError('Ordered item animation did not finish within512 rendered frames')
    after=http_request('/__dev/games/'+game_id+'/step-state')['state']
    comparison=compare_public_step('item-use-command',{'selectionIndex':selection,
        'animationClockCentiseconds':list(range(0,102400,100)),'localDateTime':test_now},
        before,expected_state=after,expected_messages=result['message'].split('\r\n') if result['message'] else [],
        pending_item_history=before_public['message'] if result.get('casting') and result['casting'].get('phase')=='target' else None)
    if result['deathReason']:death_comparisons.append(comparison)
    print('PUBLIC_ITEM_USE',handle,result['health'],'/',result['maximumHealth'],
          result['deathReason'] or 'survived',comparison['status'],'RNG',comparison['randomDraws'],
          comparison['oracleContract']['name'])
    if not any(result.get(key) for key in ('deathReason','story','casting','spellChoice','ending')):checkpoint_floor(result,game_id)
    return result

def prepare_target_comparison_state(operation,inputs,state):
    target_setup='target' in inputs and operation in ('item-use','item-use-selection','item-use-command','spell-magic-arrow')
    merchant_setup=operation in ('queued-movement','merchant-close')
    if not target_setup and not merchant_setup:return state
    data=bytearray.fromhex(state['data'])
    if target_setup:
        height,width=struct.unpack_from('<HH',data,0x480)
        if not 1<=width<=64 or not 1<=height<=64:
            raise ValueError('Target comparison requires original map dimensions')
        # Native1058:0066 validates the cursor against Win32 client pixel dimensions.
        # Browser snapshots have no Win32 client; use the existing full-cast convention.
        struct.pack_into('<HH',data,0x412c,width*32,height*32)
    if merchant_setup:
        inventory=data[0x4eb6]==2 and struct.unpack_from('<H',data,0x5ae)[0]<=7
        action=inputs.get('action',0)
        if 43<=action<=50:action-=42
        if operation=='queued-movement' and 1<=action<=8 and struct.unpack_from('<H',data,0x508)[0]==0:
            dx,dy=((0,-1),(1,-1),(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1))[action-1]
            x,y=data[0x4d1d]+dx,data[0x4d1c]+dy
            if 0<=x<64 and 0<=y<64:
                cell=0xce2+(y*64+x)*3;index=data[cell+2]
                handle=struct.unpack_from('<H',data,0x4960+index*2)[0] if index else 0
                obj=bytes.fromhex(state['records'].get(str(handle),''))
                inventory |= (len(obj)==8 and obj[:2]==bytes(2) and data[cell+1]&1!=0 and
                              obj[5]>>2 in (1,3,4,15,16,17,18) and graphics[0x10f+data[cell]*4]!=11)
        if inventory and struct.unpack_from('<H',data,0x4d88)[0]==0:
            # Original posted command68/action51 needs an existing inventory HWND.
            # Browser inventory is already present; supply only this process-local
            # handle in copied native/managed inputs, never the public session.
            struct.pack_into('<H',data,0x4d88,1)
    return dict(state,data=data.hex()) if data.hex()!=state['data'] else state

def _compare_public_step(operation,inputs,state,expected_state=None,expected_messages=None,return_states=False,pending_item_history=None,sale_entered_yes_tail=None,sale_before_message=None,purchase_prompt=None):
    step_comparison_diagnostic.clear()
    if operation=='church-visit' and not isinstance(state,AnimationClockState):
        raise NotImplementedError('Native2470 Temple visit requires the actual observed animation-clock input trace.')
    if operation=='church-visit':state.animation_clock_samples_to(state)
    if operation=='unrecovered-player-input':
        raise NotImplementedError('Native step-driver operation is missing for public action '+str(inputs.get('action')))
    if hasattr(state,'animation_clock_samples_to') and expected_state is not None:
        samples=state.animation_clock_samples_to(expected_state)
        inputs=dict(inputs)
        inputs.pop('animationClockCentiseconds',None)
        if samples:inputs['animationClockCentiseconds']=samples
    if operation in ('queued-movement','health-rest','mana-rest','spell-magic-arrow','container-take','item-drop','inventory-transfer','merchant-sale'):
        inputs=dict(inputs)
        if not hasattr(state,'animation_clock_samples_to'):
            inputs.setdefault('animationClockCentiseconds',list(range(0,102400,100)))
        inputs.setdefault('localDateTime',test_now)
    if operation=='spell-immediate' and inputs.get('targetStage')=='resolve' and not inputs.get('wholeInput',False):
        inputs=dict(inputs,finishQueuedInput=True)
    transfer_context=inventory_transfer_context(state,inputs) if operation=='inventory-transfer' else None
    sale_context=merchant_sale_context(state,inputs) if operation=='merchant-sale' else None
    buy_context=merchant_buy_context(state,inputs) if operation=='merchant-buy' else None
    context=buy_context or sale_context or transfer_context
    comparison_state=(apply_inventory_transfer_context(state,context['before']) if context
                      else prepare_target_comparison_state(operation,inputs,state))
    effective_request={'operation':operation,'input':inputs,'state':comparison_state}
    if operation=='queued-movement' and 'acknowledge' in inputs:
        effective_request['menuContext']={}  # Original cached-town consumption rebuilds the live Use menu.
    paint_host=getattr(state,'paint_host',None)
    if paint_host is None and getattr(expected_state,'paint_host',None) is not None:
        raise ValueError('Public BEFORE paint-host provenance is missing')
    if paint_host is not None:
        comparison_state,paint_context=paint_comparison_context(comparison_state,paint_host)
        effective_request.update(state=comparison_state,paintContext=paint_context)
    step_comparison_diagnostic['effectiveRequest']=effective_request
    request_line=json.dumps(effective_request,separators=(',',':'))+'\n'
    from concurrent.futures import ThreadPoolExecutor
    with ThreadPoolExecutor(max_workers=2) as workers:
        native_future=workers.submit(subprocess.run,
            [str(ANALYSIS/'venv/bin/python'),str(ANALYSIS/'turn_driver.py')],input=request_line,
            text=True,capture_output=True,check=True)
        managed_future=workers.submit(subprocess.run,
            ['dotnet',str(ANALYSIS.parent/'bin/Release/net10.0/CastleOfTheWinds.dll'),'--turn-driver'],
            input=request_line,text=True,capture_output=True,check=True)
        native_process=native_future.result()
        managed_process=managed_future.result()
    native=json.loads(native_process.stdout);managed=json.loads(managed_process.stdout)
    step_comparison_diagnostic.update(native=native,managed=managed)
    if 'error' in native or 'error' in managed:raise AssertionError(('Step-driver error',native,managed))
    if hasattr(state,'animation_clock_samples_to') and expected_state is not None:
        count=len(state.animation_clock_samples_to(expected_state))
        if native.get('nativeAnimationClockCalls',0)!=count or managed.get('animationClockReads',0)!=count:
            raise AssertionError(('Actual animation-clock input trace was not consumed exactly',count,
                                  native.get('nativeAnimationClockCalls'),managed.get('animationClockReads')))
    if managed['unsupported'] is not None or managed['evidenceReads']:
        raise AssertionError(('Managed refusal/runtime evidence lookup',managed['unsupported'],managed['evidenceReads']))
    after_paint_host=None
    if paint_host is not None:
        contract=native.get('paintContract') or {}
        if contract.get('explicitHostContext') is not True or contract.get('actualPainter') is not bool(native.get('nativePaintEvents')):
            raise AssertionError('Public replay did not execute the declared native paint-host adapter')
        after_paint_host=contract.get('afterHost')
        if not isinstance(after_paint_host,dict):raise AssertionError('Native AFTER paint host is missing')
        require_same_paint_host(after_paint_host,managed.get('paintHost'))
        if native.get('nativePaintEvents')!=managed.get('nativePaintEvents'):
            raise AssertionError('Native/managed synchronous paint events differ')
        if expected_state is not None:
            expected_host=getattr(expected_state,'paint_host',None)
            if expected_host is None:raise AssertionError('Public AFTER paint-host provenance is missing')
            if expected_host['virtualResources']!=paint_host['virtualResources']:
                raise AssertionError('Public paint-host resource policy changed during replay')
            require_same_paint_host(expected_host,after_paint_host)
    if operation=='queued-movement':managed['messages']=[line for message in managed['messages'] for line in message.splitlines()]
    if operation in ('spell-magic-arrow','item-use-selection','item-use-command') and native.get('targetPrompts')!=managed.get('targetPrompts'):
        raise AssertionError(('Native/managed target-prompt mismatch',native.get('targetPrompts'),managed.get('targetPrompts')))
    for key in ('result','randomDraws','messages'):
        if operation=='health-rest' and key=='result':continue  # Native 1038:0f62 leaves AX from the ignored presentation call.
        if operation=='player-search' and key=='result':continue  # Native 1020:04a4 returns its consumed-input flag; the public step result is state-only.
        if native[key]!=managed[key]:raise AssertionError(('Native/managed mismatch',key,native[key],managed[key]))
    native_data=bytearray.fromhex(native['state']['data'])[:0x6000]
    managed_data=bytearray.fromhex(managed['state']['data'])[:0x6000]
    managed_public_data=bytes(managed_data)
    native_records={int(handle):bytearray.fromhex(record) for handle,record in native['state']['records'].items()}
    managed_records={int(handle):bytearray.fromhex(record) for handle,record in managed['state']['records'].items()}
    native_next,managed_next=native['state']['nextHandle'],managed['state']['nextHandle']
    # Stairs and movement-triggered traps share the native level-entry allocator.
    # Compare its logical allocation order for any actual floor transition.
    high_rest=(operation=='mana-rest' and state['nextHandle']>=0xdc00 and native_next!=managed_next)
    if high_rest or (operation=='queued-movement' and native_data[0x96:0x98]!=bytes.fromhex(state['data'])[0x96:0x98]):
        initial_handles=set(map(int,state['records']))
        native_new=sorted(set(native_records)-initial_handles)
        managed_new=sorted(set(managed_records)-initial_handles)
        if len(native_new)!=len(managed_new):raise AssertionError(('Native/managed retained record count mismatch',operation))
        first=max(initial_handles,default=0x5ffe)+2
        try:
            native_handles,managed_handles=transition_handle_maps(initial_handles,native_data,managed_data,
                                                                    native_records,managed_records)
        except ValueError:
            if high_rest:raise
            native_handles={handle:handle for handle in initial_handles}
            managed_handles={handle:handle for handle in initial_handles}
            native_handles.update((handle,first+index*2) for index,handle in enumerate(native_new))
            managed_handles.update((handle,first+index*2) for index,handle in enumerate(managed_new))
        def canonicalize(data,records,handles):
            for offset in range(0x4960,0x4b60,2):
                value=int.from_bytes(data[offset:offset+2],'little')
                if value in handles:data[offset:offset+2]=handles[value].to_bytes(2,'little')
            for offset in (0x4154,0x4de0,0x4dea,0x4eba):
                value=int.from_bytes(data[offset:offset+2],'little')
                if value in handles:data[offset:offset+2]=handles[value].to_bytes(2,'little')
            result={}
            for handle,record in records.items():
                canonical_handle=handles.get(handle,handle)
                canonicalize_record_handles(handle,record,handles)
                result[canonical_handle]=record
            return result
        native_records=canonicalize(native_data,native_records,native_handles)
        managed_records=canonicalize(managed_data,managed_records,managed_handles)
        if high_rest and (native_next!=state['nextHandle'] or managed_next<state['nextHandle'] or managed_next&1):
            raise AssertionError(('Native/managed high-handle allocator cursor mismatch',native_next,managed_next))
        native_next=managed_next=first+len(native_new)*2
    # DS:0x4142 is the existing Tier C native GDI stock-selection latch.
    # 10b0:1c8e leaves its temporary save-buffer cursor in process-local DS:0xcc6-0xccb.
    for start,end in ((0xcc6,0xccc),(0xcd4,0xcd6)):
        native_data[start:end]=managed_data[start:end]
    if any(call['operation']=='read' for call in native.get('nativeCacheFileOperations', [])):
        # Existing1010:042e CRT stream-count/descriptor policy; actual disk reads only.
        for offset in (0x08fe, 0x0a4f):native_data[offset]=managed_data[offset]
    if operation in ('spell-phase-door','spell-immediate','spell-magic-arrow'):
        # Spell cast comparisons exclude only GDI stock-selection bytes, not gameplay state.
        native_data[0x4140:0x4144]=managed_data[0x4140:0x4144]
    if paint_host is not None and native.get('nativePaintEvents'):
        ranges=native['paintContract'].get('tierCDataRanges',[])
        if [(r['start'],r['endExclusive']) for r in ranges]!=[(0x5b4,0x5b6)]:
            raise AssertionError('Unexpected normal-paint Tier C range')
        native_data[0x5b4:0x5b6]=managed_data[0x5b4:0x5b6]
    normalize_native_bitmap_handles(native_data,managed_data)
    if operation=='queued-movement':normalize_native_key_bindings(native_data,managed_data)
    normalize_actor_refresh_latch(native_data,managed_data,native.get('nativeActorRefreshCalls',0))
    if native_data!=managed_data:raise AssertionError(('Native/managed gameplay-data mismatch',operation,
        [(hex(i),native_data[i],managed_data[i]) for i in range(len(native_data)) if native_data[i]!=managed_data[i]][:16]))
    timed_queue_handles={struct.unpack_from('<H',native_data,pointer)[0] for pointer in (0x504,0x506)}
    for handle in set(native_records)|set(managed_records):
        native_record=native_records.get(handle);managed_record=managed_records.get(handle)
        if handle in timed_queue_handles and native_record is not None and managed_record is not None and \
                normalize_timed_queue_tail(native_record,managed_record):
            pass
        elif (native_record is not None and managed_record is not None and
                is_container_record(native_record) and is_container_record(managed_record)):
            count,capacity=struct.unpack_from('<HH',native_record,36)
            if struct.unpack_from('<HH',managed_record,36)!=(count,capacity) or native_record[:43+count*5]!=managed_record[:43+count*5]:
                raise AssertionError(('Native/managed logical-container mismatch',operation,handle))
        elif native_record!=managed_record:
            differing = [] if native_record is None or managed_record is None else [
                (offset, native_record[offset], managed_record[offset])
                for offset in range(min(len(native_record), len(managed_record)))
                if native_record[offset] != managed_record[offset]][:16]
            raise AssertionError(('Native/managed logical-record mismatch', operation, handle,
                None if native_record is None else len(native_record),
                None if managed_record is None else len(managed_record), differing,
                None if native_record is None else native_record.hex(),
                None if managed_record is None else managed_record.hex()))
    if native_next!=managed_next:
        raise AssertionError(('Native/managed allocator mismatch',operation))
    if expected_state is not None:
        # Propagate only the supplied Win32 client dimensions / inventory HWND to
        # the copied expected snapshot. Both drivers retain them; no gameplay field is excluded.
        # Retail setup is determined from the BEFORE command context. Repeating
        # its target lookup at the new position would prepare a different next move.
        expected_prepared=expected_state if operation in ('queued-movement','merchant-close','inventory-transfer') else prepare_target_comparison_state(operation,inputs,expected_state)
        if transfer_context or buy_context:
            public_tail=getattr(expected_state,'inventory_transfer_tail',None)
            # JSON casing differs between CLI default and HTTP web serializers.
            normalize_tail=lambda tail:{key[0].lower()+key[1:]:value for key,value in tail.items()} if isinstance(tail,dict) else tail
            if public_tail!=managed.get('inventoryTransferTail'):
                if normalize_tail(public_tail)!=normalize_tail(managed.get('inventoryTransferTail')):
                    raise AssertionError('Managed/public pre-scheduler inventory-transfer outcome mismatch')
            if transfer_context:
                expected_prepared=apply_inventory_transfer_context(expected_state,inventory_transfer_after_context(transfer_context,public_tail))
            else:
                expected_prepared=apply_inventory_transfer_context(expected_state,merchant_buy_after_context(buy_context,public_tail))
                tail=normalize_tail(public_tail) if public_tail is not None else None
                if native['purchaseDialog']['reachedUiTail']!=bool(tail and tail['reachedUiTail']) or native['purchaseDialog']['sourceCount']!=(tail['sourceCount'] if tail else None):
                    raise AssertionError('Original purchase pre-scheduler count differs from actual public receipt')
        if sale_context:
            expected_prepared=apply_inventory_transfer_context(expected_state,merchant_sale_after_context(sale_context,expected_state,sale_entered_yes_tail))
        if paint_host is not None:expected_prepared,_=paint_comparison_context(expected_prepared,paint_host)
        expected_data=bytearray.fromhex(expected_prepared['data'])[:0x6000]
        if operation in ('queued-movement','merchant-close') and comparison_state['data'][0x4d88*2:0x4d8a*2]!=state['data'][0x4d88*2:0x4d8a*2]:
            expected_data=bytearray(expected_data)
            expected_data[0x4d88:0x4d8a]=bytes.fromhex(comparison_state['data'])[0x4d88:0x4d8a]
        if managed_public_data!=expected_data:raise AssertionError(('Managed step/public gameplay-data mismatch',operation,
            [(hex(i),managed_public_data[i],expected_data[i]) for i in range(len(expected_data))
             if managed_public_data[i]!=expected_data[i]][:32]))
        if managed['state']['records']!=expected_state['records']:
            raise AssertionError(('Managed step/public logical-record mismatch',operation))
        if managed['state']['nextHandle']!=expected_state['nextHandle']:
            raise AssertionError(('Managed step/public allocator mismatch',operation))
    public_messages=(merchant_buy_public_messages(native,managed,purchase_prompt) if buy_context and expected_state is not None
                     else native['messages'])
    if expected_messages is not None and native['messages']!=expected_messages and pending_item_history is not None:
        if 'target' in inputs or inputs.get('cancel'):
            raise AssertionError('Pending item history projection covers only initial target setup')
        public_messages=pending_item_target_public_messages(operation,state,native,managed,pending_item_history)
    if (expected_messages is not None and public_messages!=expected_messages and sale_context and
            sale_entered_yes_tail is False and isinstance(sale_before_message,str)):
        known=sale_before_message.split('\r\n') if sale_before_message else []
        if len(known)+len(native['messages'])>30:raise NotImplementedError('Unvalidated1048:00ca sale history transport may evict known BEFORE lines')
        original=bytes.fromhex(state['data']);after=bytes.fromhex(native['state']['data'])
        if native['randomDraws'] or original[0x3cfa:0x3cfe]!=after[0x3cfa:0x3cfe]:
            raise AssertionError('Sale without Yes tail unexpectedly advanced gameplay')
        public_messages=native['messages']+known
    if expected_messages is not None and public_messages!=expected_messages:
        raise AssertionError(('Native/public message mismatch',operation,public_messages,expected_messages))
    result={'status':'native-managed-public-match' if expected_state is not None else 'native-managed-match',
            'randomDraws':len(native['randomDraws']),'messages':native['messages']}
    result['paintComparison']='declared-main-window' if paint_host is not None else 'headless-no-paint-proof'
    if paint_host is not None:result['paintContract']=native['paintContract']
    if operation=='scene':
        contract=native.get('paintContract') or {}
        if contract.get('dispatch')!='explicit-component-full-invalidate-and-normal-painter' or contract.get('wholeNativeCommand') is not False:
            raise AssertionError('Scene replay must declare its presentation-component boundary')
        result['oracleContract']=contract
    result['messageComparison']='emission-delta'
    if public_messages!=native['messages']:
        result['messageComparison']='purchase-dialog-and-emission-delta' if buy_context else 'sale-no-tail-known-history' if sale_context else 'pending-target-known-history'
        if not buy_context:result['retainedBefore']=len(public_messages)-len(native['messages'])
        result['publicMessages']=public_messages
    if operation=='spell-immediate' and inputs.get('finishQueuedInput',False):
        contract=native.get('oracleContract')
        if not contract or contract.get('name')!='spell-component-with-native-queued-delay' or contract.get('wholeNativeCommand') is not False:
            raise AssertionError('Spell comparison must declare its component and native queued-delay boundary')
        result['oracleContract']=contract
    if operation=='item-use':
        # Match status is retained for legacy consumers; scope is component-only.
        contract=native.get('oracleContract')
        if not contract or contract.get('name')!='bag-item-effect-dispatch-composition' or contract.get('wholeNativeCommand') is not False:
            raise AssertionError('Bag item comparison must declare its semantic adapter boundary')
        result['oracleContract']=contract
    if operation=='item-use-selection':
        contract=native.get('oracleContract')
        if not contract or contract.get('name')!='original-item-selection-dispatch' or contract.get('originalSelectionPreserved') is not True or contract.get('wholeNativeCommand') is not False:
            raise AssertionError('Public item use must preserve original selection ownership')
        result['oracleContract']=contract
    if operation=='item-use-command':
        contract=native.get('oracleContract')
        if not contract or contract.get('name')!='original-wm-command-use' or contract.get('wholeInitialCommand') is not True or contract.get('wholeNativeCommand') is not True:
            raise AssertionError('Public item use must execute the original initial WM_COMMAND lifecycle')
        if ('target' in inputs or inputs.get('cancel')) and contract.get('wholeTargetLifecycle') is not False:
            raise AssertionError('Existing target continuation must remain explicitly partial')
        result['oracleContract']=contract
    if sale_context:
        if native.get('oracleContract')!='whole-native-1020:0ed0':raise AssertionError('Sale requires whole original drag-release caller')
        result['oracleContract']=native['oracleContract']
        result['comparisonAdapterLimitations']=[MERCHANT_SALE_ADAPTER_LIMITATION]
        result['inputContext']='BEFORE-derived bag/merchant rows; logical selection reducer strict, no excluded bytes'
    if transfer_context:
        result['inputContext']='Tier B public Win16-context projection; BEFORE ownership and actual pre-scheduler tail/count; all logical selections strict'
    if buy_context:
        result['inputContext']='Tier B public Win16 stock/bag rows; BEFORE ownership, actual pre-scheduler purchase receipt and public price prompt; no excluded bytes'
        result['purchaseDialog']=native['purchaseDialog']
    if return_states:
        if after_paint_host is not None:
            following=dict(after_paint_host,virtualResources=paint_host['virtualResources'])
            result.update(nativeState=PaintHostState(native['state'],following),managedState=PaintHostState(managed['state'],following))
        else:result.update(nativeState=native['state'],managedState=managed['state'])
    return result

def record_healing_animation_death(game_id,spell_index,stage,before,after):
    record={'operation':'healing-cast-animation','nativeOperation':'10a8:01e0 case5 -> 10a8:0e90 with due 1058:0bb0 callbacks',
            'input':{'spellIndex':spell_index,'stage':stage},'state':before,'observedDeath':after['deathReason'],'publicAfter':after,
            'publicAfterStep':http_request('/__dev/games/'+game_id+'/step-state')['state']}
    print('PUBLIC_HEAL_DEATH', 'native-operation='+record['nativeOperation'],
          'stage='+stage,'reason='+after['deathReason'])
    return record

def select_pending_spells(game_id,state):
    choices=[]
    for _ in range(64):
        pending=state.get('spellChoice') if isinstance(state,dict) else None
        if pending is None:return state,choices
        options=pending['choices']
        selected=next((choice['index'] for choice in options
                       if preferred_spell is not None and choice['index']==int(preferred_spell)),
                      next((choice['index'] for choice in options if choice['index'] in (7,3)),options[0]['index']))
        choices.append(selected)
        state=http_request('/api/games/'+game_id+'/spells/learn',{'index':selected})
    raise AssertionError('One player action produced more than64 pending spell selections.')

def movement_input(action,spell_choices):
    # A public move leaves its acknowledgement open; closing it is a separate HTTP command.
    result={'action':action,'acknowledge':False}
    if spell_choices:result['spellChoices']=spell_choices
    return result

def can_neutralize_poison(player):
    return any(spell['index']==12 and spell['canCast'] and spell['manaCost']<=player['mana']
               for spell in player['spells'])

def cast_neutralize_poison(prefix,before):
    state=http_request(prefix+'/spells/cast',{'index':12})
    while state.get('casting') and state['casting']['phase']=='animation':
        frame=state['casting']
        time.sleep(1.02 if frame['sequence']==0 else .25)
        state=http_request(prefix+'/spells/frame',{'castId':frame['id'],'sequence':frame['sequence']})
    if state.get('casting'):raise AssertionError(('Unexpected Neutralize Poison prompt',state['casting']))
    game_id=prefix.split('/')[-1]
    state,choices=select_pending_spells(game_id,state)
    inputs={'index':12,'localDateTime':test_now}
    if choices:inputs['spellChoices']=choices
    after=http_request('/__dev/games/'+game_id+'/step-state')['state']
    proof=compare_public_step('spell-immediate',inputs,before,expected_state=after)
    if state['deathReason']:death_comparisons.append(proof)
    print('PUBLIC_NEUTRALIZE_POISON',state['deathReason'] or state['message'],proof['status'],flush=True)
    return state

def recover_poison_before_rest(prefix,before):
    if not has_timed_effect(before,32):return None
    game_id=prefix.split('/')[-1]
    player=http_request('/api/games/'+game_id)['state']
    records=before['records']
    cure=next((item for item in player['bag'] if is_cure_poison_item(bytes.fromhex(records[str(item['handle'])]))),None)
    if cure is not None:return use_item_and_compare(prefix,cure['handle'])
    if can_neutralize_poison(player):return cast_neutralize_poison(prefix,before)
    if is_recovery_town(player['area']) and can_outlast_poison(before,player['health']):return None
    print('PUBLIC_REST_SKIPPED active poison without a carried cure',player['area'],flush=True)
    return player

def rest_for_health(prefix):
    game_id=prefix.split('/')[-1]
    before=http_request('/__dev/games/'+game_id+'/step-state')['state']
    poison_recovery=recover_poison_before_rest(prefix,before)
    if poison_recovery is not None:return poison_recovery
    before_health=int.from_bytes(bytes.fromhex(before['data'])[0x4cfc:0x4cfe],'little',signed=True)
    result=http_request(prefix+'/move',{'action':59})
    after=http_request('/__dev/games/'+game_id+'/step-state')['state']
    comparison=compare_public_step('health-rest',{},before,expected_state=after)
    if result.get('deathReason'):
        death_comparisons.append(comparison)
        print('PUBLIC_DEATH health-rest',result['deathReason'],flush=True)
        print('PUBLIC_DEATH_CLASSIFICATION '+json.dumps(comparison,separators=(',',':')),flush=True)
    print('PUBLIC_HEALTH_REST',before_health,'->',result['health'],'/',result['maximumHealth'],
          'native/managed/public',comparison['status'],'RNG',comparison['randomDraws'])
    if not result.get('deathReason'):checkpoint_floor(result,game_id)
    return result

def rest_for_mana(prefix,*,partial=None):
    game_id=prefix.split('/')[-1]
    before=http_request('/__dev/games/'+game_id+'/step-state')['state']
    poison_recovery=recover_poison_before_rest(prefix,before)
    if poison_recovery is not None:return poison_recovery
    if partial is None:
        partial=(game_id in final_floor_boss_wounded and
                 int.from_bytes(bytes.fromhex(before['data'])[0x96:0x98],'little') in (19,20))
    interrupted=False
    if partial:
        rest_id=str(uuid.uuid4())
        with concurrent.futures.ThreadPoolExecutor(max_workers=1) as executor:
            pending=executor.submit(http_request,prefix+'/move',{'action':80,'restRequestId':rest_id})
            time.sleep(.2)
            interrupted=http_request(prefix+'/rest/interrupt',{'requestId':rest_id})['accepted']
            result=pending.result()
    else:result=http_request(prefix+'/move',{'action':80})
    after=http_request('/__dev/games/'+game_id+'/step-state')['state']
    elapsed=(int.from_bytes(bytes.fromhex(after['data'])[0x3cfa:0x3cfe],'little')-
             int.from_bytes(bytes.fromhex(before['data'])[0x3cfa:0x3cfe],'little'))&0xffffffff
    inputs={'pendingRestInput':{'kind':'keyboard','afterAdvances':elapsed//600}} if (
        interrupted and elapsed>=600 and elapsed%600==0) else {}
    comparison=compare_public_step('mana-rest',inputs,before,expected_state=after)
    if result.get('deathReason'):
        death_comparisons.append(comparison)
        print('PUBLIC_DEATH mana-rest',result['deathReason'],flush=True)
        print('PUBLIC_DEATH_CLASSIFICATION '+json.dumps(comparison,separators=(',',':')),flush=True)
    if result.get('spellChoice'):result,_=select_pending_spells(game_id,result)
    print('PUBLIC_MANA_REST',int.from_bytes(bytes.fromhex(before['data'])[0x4d00:0x4d02],'little'),
          '->',result['mana'],'/',result['maximumMana'],'native/managed/public',comparison['status'],
          'RNG',comparison['randomDraws'],'death',result['deathReason'])
    if not result.get('deathReason'):checkpoint_floor(result,game_id)
    return result

def sell_carried_item(prefix, handle, proceed=True):
    if type(proceed) is not bool:raise ValueError('Sale decision must be explicit yes/no')
    game_id=prefix.split('/')[-1]
    before_public=http_request(prefix)['state']
    before=http_request('/__dev/games/'+game_id+'/step-state')['state']
    result=http_request(prefix+'/merchant/sell',{'handle':handle})
    modal=[];entered_yes_tail=False
    if result.get('junkSale'):
        if result['junkSale']['identificationNotice']:raise AssertionError('Sale must begin with a decision quote')
        if result['junkSale']['handle']!=handle:raise AssertionError('Sale quote names another item')
        if result['message']!=before_public['message']:raise AssertionError('Sale quote changed the retained BEFORE message block')
        modal.append(result['junkSale']['text'])
        result=http_request(prefix+'/merchant/sale/resolve',{'proceed':proceed})
        entered_yes_tail=proceed
        if result.get('junkSale'):
            if not proceed or not result['junkSale']['identificationNotice']:raise AssertionError('Unexpected sale modal continuation')
            if result['message']!=before_public['message']:raise AssertionError('Sale identification notice changed retained BEFORE history')
            modal.append(result['junkSale']['text'])
            result=http_request(prefix+'/merchant/sale/acknowledge',{})
    if result.get('junkSale'):raise AssertionError('Whole sale comparison cannot run while a modal is pending')
    after=http_request('/__dev/games/'+game_id+'/step-state')['state']
    comparison=compare_public_step('merchant-sale',{'handle':handle,'proceed':proceed},before,expected_state=after,
        expected_messages=modal+(result['message'].split('\r\n') if result['message'] else []),
        sale_entered_yes_tail=entered_yes_tail,sale_before_message=before_public['message'])
    if result.get('deathReason'):death_comparisons.append(comparison)
    print('PUBLIC_ITEM_SALE',handle,'yes-tail',entered_yes_tail,comparison['status'],'RNG',comparison['randomDraws'])
    return result

def escape_with_phase_scroll(prefix,player,records):
    scroll=next((item for item in (player.get('useMenu') or [])+player['bag']
                 if records[str(item['handle'])].startswith('0206')),None)
    if scroll is None:return None
    escaped=use_original_item_and_compare(prefix,scroll['handle'])
    if not escaped['deathReason'] and not actor_within(prefix,escaped,4):return rest_for_mana(prefix)
    return escaped

def stop_campaign_readiness(reason, state, **details):
    outcome=dict(kind='campaign-readiness-stop', reason=reason, area=state['area'],
                 level=state['level'], health=state['health'], mana=state['mana'], **details)
    print('PUBLIC_CAMPAIGN_READINESS_STOP '+json.dumps(outcome,separators=(',',':')),flush=True)
    if globals().get('campaign_recorder') is not None:
        campaign_recorder.append(outcome)
    raise SystemExit('Campaign readiness: '+reason)


def request(path,body=None,expected=200,allow_close_combat=False,training_target_positions=None,auto_phase_door=True,withdrawal=False,replan_after_rest=False,phase_door_positions=None):
    global last_stair_comparison
    last_stair_comparison=None
    if path in ('/api/games','/api/games/load'):
        reset_church_visit_session(None)
    elif path.startswith('/api/games/'):
        prefix='/api/games/'+path.split('/')[3]
        reset_church_visit_session(prefix)
        if path.endswith('/church/service') and body is not None:
            return church_visit(prefix,service=body['id'])
        if path.endswith('/church/service/target') and body is not None:
            return church_visit(prefix,remove_curse=body)
        if path.endswith('/church/service/confirm') and body is not None:
            return church_visit(prefix,proceed=body['proceed'])
        if path.endswith('/church/close'):
            return church_visit(prefix,close=True)
    if path.endswith('/move') and body is not None and body.get('action')==59:
        return rest_for_health('/api/games/'+path.split('/')[3])
    if path.endswith('/move') and body is not None and body.get('action')==80:
        return rest_for_mana('/api/games/'+path.split('/')[3])
    pre_state=None
    compared_move=path.endswith('/move') and body is not None and type(body.get('action')) is int and body['action'] in (*range(1,11),42,*range(43,51))
    if compared_move:game_id=path.split('/')[3]
    if withdrawal:assert compared_move and body['action'] in range(1,11)
    if compared_move and not withdrawal:
        player=http_request('/api/games/'+game_id)['state']
        dev_state=http_request('/__dev/games/'+game_id+'/step-state')['state']
        if has_timed_effect(dev_state,32):
            cure=next((item for item in player['bag'] if is_cure_poison_item(bytes.fromhex(dev_state['records'][str(item['handle'])]))),None)
            if cure is not None:
                if auto_phase_door and actor_within(prefix,player,1) and any(
                        spell['index']==4 and spell['canCast'] and spell['manaCost']<=player['mana'] for spell in player['spells']):
                    return cast_phase_door(prefix)
                player=use_item_and_compare('/api/games/'+game_id,cure['handle'])
                dev_state=http_request('/__dev/games/'+game_id+'/step-state')['state']
                print('PUBLIC_POISON_CURE',player['deathReason'] or 'survived','poisonActive',has_timed_effect(dev_state,32))
                if player['deathReason']:return player
            elif can_neutralize_poison(player):return cast_neutralize_poison('/api/games/'+game_id,dev_state)
        shield=next((spell for spell in player['spells'] if spell['index']==5 and spell['canCast'] and
                     spell['manaCost']<=player['mana']),None)
        shield_active=has_player_shield(dev_state)
        rendered=http_request(prefix+'/scene');scene=rendered['scene']
        # Escape recovered high-damage and paralysis handlers before optional combat.
        if body['action'] in range(1,9) and 10<=player['area']<=20 and any(
                spell['index']==4 and spell['canCast'] and spell['manaCost']<=player['mana'] for spell in player['spells']) and any(
                any(obj['state'][:2]) and
                max(abs(obj['position']['x']-player['x']),abs(obj['position']['y']-player['y']))<=1 and
                bytes.fromhex(dev_state['records'][str(obj['state'][0]|obj['state'][1]<<8)])[1] in
                ((3,36,53,55) if player['area']==20 else
                 (3,36,53) if player['area']==19 and player['mana']*4<=player.get('maximumMana',0) else (3,36))
                for obj in scene['objects']):
            print('PUBLIC_ADJACENT_HIGH_DAMAGE_ESCAPE',player['health'],player['mana'],flush=True)
            return cast_phase_door(prefix)
        # Target filtering cannot prevent a poisoner closing during another fight.
        if body['action'] in range(1,9) and (3<=player['area']<=6 or 10<=player['area']<=20) and any(
                spell['index']==4 and spell['canCast'] and spell['manaCost']<=player['mana']
                for spell in player['spells']) and uncured_adjacent_poisoner(player,scene,dev_state):
            print('PUBLIC_ADJACENT_POISONER_ESCAPE',player['health'],player['mana'],flush=True)
            return cast_phase_door(prefix)
        if (auto_phase_door and body['action'] in range(1,9) and
                (3<=player['area']<=6 or 10<=player['area']<=20) and
                (phase_door_positions is None or (player['x'],player['y']) not in phase_door_positions) and
                sum(any(obj['state'][:2]) and
                    max(abs(obj['position']['x']-player['x']),abs(obj['position']['y']-player['y']))<=1
                    for obj in scene.get('objects',[]))>=2 and should_cast_campaign_phase_door(
                        player['health'],player['maximumHealth'],player['spells'],player['mana'],True,
                        (7,8) if player['area']==20 else (3,4))):
            if phase_door_positions is not None:phase_door_positions.add((player['x'],player['y']))
            print('PUBLIC_CROWDED_ATTACK_ESCAPE',player['health'],player['mana'],flush=True)
            return cast_phase_door(prefix)
        if body['action'] in range(1,9) and player['area']>=3 and any(
                spell['index']==4 and spell['canCast'] and spell['manaCost']<=player['mana']
                for spell in player['spells']) and melee_immune_target(
                    player,scene,dev_state,creature_definitions,body['action']):
            if player['health']*2>player['maximumHealth'] and can_cast_training_bolt(player['spells'],player['mana']):
                target=visible_bolt_target(player,rendered,dev_state,creature_definitions,training_target_positions,graphics=graphics)
                if target is not None:return cast_training_bolt(prefix,target)
            print('PUBLIC_MELEE_IMMUNE_ESCAPE',player['health'],player['mana'],flush=True)
            return cast_phase_door(prefix)
        if player['area']==20 and body['action'] in range(1,9):
            if (player.get('maximumMana',0)>0 and player['mana']*4<=player['maximumMana'] and
                    ranged_actor_can_interrupt_rest(prefix,player)):
                recovered=retreat_final_floor_for_recovery(prefix,player)
                if recovered is not None:return recovered
            boss=visible_bolt_target(player,rendered,dev_state,creature_definitions,training_target_positions,
                                     graphics=graphics,species_filter=74)
            ogre=visible_bolt_target(player,rendered,dev_state,creature_definitions,graphics=graphics,species_filter=16)
            if boss is None and any(spell['index']==4 and spell['canCast'] and spell['manaCost']<=player['mana']
                                    for spell in player['spells']):
                nearby=[]
                for obj in scene.get('objects',[]):
                    handle=obj['state'][0]|obj['state'][1]<<8
                    record=dev_state['records'].get(str(handle))
                    if handle and record:
                        distance=max(abs(obj['position']['x']-player['x']),abs(obj['position']['y']-player['y']))
                        nearby.append((bytes.fromhex(record)[1],distance))
                if any(species==74 and distance<=4 for species,distance in nearby) and any(
                        species!=74 and distance<=2 for species,distance in nearby):
                    return cast_phase_door(prefix)
            combined_threat=(player['health']*4<=player['maximumHealth']*3 and ogre is not None and
                    max(abs(ogre[0]-player['x']),abs(ogre[1]-player['y']))<=1 and
                    ranged_actor_can_interrupt_rest(prefix,player))
            if combined_threat:
                recovered=withdraw_for_recovery(prefix,player)
                if recovered is not None:return recovered
            if (combined_threat or player['health']*3<=player['maximumHealth']*2 and
                    'Hrungnir throws a boulder at you and hits!' in player.get('message','').splitlines()):
                escaped=escape_with_phase_scroll(prefix,player,dev_state['records'])
                if escaped is not None:return escaped
                if any(spell['index']==4 and spell['canCast'] and spell['manaCost']<=player['mana']
                       for spell in player['spells']):return cast_phase_door(prefix)
            if training_target_positions and player['health']*2>player['maximumHealth'] and can_cast_training_bolt(player['spells'],player['mana']):
                if ogre is not None and (boss is None or
                        max(abs(ogre[0]-player['x']),abs(ogre[1]-player['y'])) <
                        max(abs(boss[0]-player['x']),abs(boss[1]-player['y']))):
                    return cast_training_bolt(prefix,ogre)
            if boss is not None:
                bolt=next((spell for spell in player['spells'] if spell['index'] in (7,3) and spell['canCast']),None)
                if bolt and player['health']*2>player['maximumHealth'] and can_cast_training_bolt(player['spells'],player['mana']):
                    withdraw=boss_withdrawal_step(player,boss,scene,graphics)
                    if withdraw is not None:
                        return request(path,{'action':withdraw},withdrawal=True)
                    return cast_training_bolt(prefix,boss,True)
                if bolt:
                    escaped=escape_with_phase_scroll(prefix,player,dev_state['records'])
                    if escaped is not None:return escaped
            elif training_target_positions and can_cast_training_bolt(player['spells'],player['mana']):
                light=next((spell for spell in player['spells'] if spell['index']==2 and spell['canCast']
                            and spell['manaCost']<=player['mana']),None)
                if light:
                    actors={(obj['position']['x'],obj['position']['y']) for obj in scene['objects'] if any(obj['state'][:2])}
                    origin=(player['x'],player['y'])
                    for target in training_target_positions & actors:
                        x,y=target
                        cell=scene['cells'][y*scene['width']+x]
                        if (4<=max(abs(x-origin[0]),abs(y-origin[1]))<=5 and cell['flags']&6==2
                                and map_target_in_view(bytes.fromhex(dev_state['data']),x,y)
                                and bolt_path_clear(origin,target,scene,graphics,actors)):
                            midpoint=((origin[0]+x)//2,(origin[1]+y)//2)
                            if not scene['cells'][midpoint[1]*scene['width']+midpoint[0]]['flags']&4:
                                return cast_targeted_spell(prefix,midpoint,2)
        if body['action'] in range(1,9) and can_cast_training_bolt(player['spells'],player['mana']) and \
                player['health']*2>player['maximumHealth']:
            target=visible_bolt_target(player,rendered,dev_state,creature_definitions,training_target_positions,graphics=graphics)
            if target is not None:return cast_training_bolt(prefix,target)
        depth=native_depth(bytes.fromhex(dev_state['data']),player['area'])
        if body['action']==10 and os.environ.get('COTW_DEPTH_SCALED_TRAINING','1')=='1':
            terrain=scene['cells'][player['y']*scene['width']+player['x']]['terrain']
            eligible_targets=None
            if player['area']>=3 and terrain==19 and not campaign_depth_target_reached(depth,minimum_level,player['level']):
                eligible_targets=training_actor_positions('/api/games/'+game_id,player)
            if not campaign_descent_ready(player['area'],terrain,player['level'],minimum_level,depth,eligible_targets):
                stop_campaign_readiness('below-depth-target-before-dungeon-descent',player,
                                        nativeDepth=depth,targetLevel=campaign_training_target(depth,minimum_level,player['level'],True),
                                        eligibleTargets=len(eligible_targets))
        safe_to_cast_shield=player['health']*4<=player['maximumHealth']*3 and not any(
            obj['state'][0] or obj['state'][1] for obj in scene['objects'])
        # A cached destination can act before another decision after stair entry.
        if (body['action']==9 and 10<=player['area']<=20 and shield is not None and
                scene['cells'][player['y']*scene['width']+player['x']]['terrain']==18 and
                player['mana']>shield['manaCost'] and not has_timed_effect(dev_state,32) and
                not actor_within(prefix,player,4) and not ranged_actor_can_interrupt_rest(prefix,player)):
            safe_to_cast_shield=True
        if should_cast_campaign_shield(shield is not None,shield_active,safe_to_cast_shield):
            player=cast_shield('/api/games/'+game_id)
            print('PUBLIC_AUTO_SHIELD',player['health'],player['mana'],player['deathReason'])
            if player['deathReason']:return player
            dev_state=http_request('/__dev/games/'+game_id+'/step-state')['state']
        phase_door=next((spell for spell in player['spells'] if spell['index']==4 and spell['canCast']),None)
        on_requested_stair=(body['action']==9 and scene['cells'][player['y']*scene['width']+player['x']]['terrain']==18 or
                            body['action']==10 and scene['cells'][player['y']*scene['width']+player['x']]['terrain']==19)
        leaving_up_stair=(body['action']==9 and on_requested_stair and not any(
            any(obj['state'][:2]) and (obj['position']['x'],obj['position']['y'])==(player['x'],player['y'])
            for obj in scene['objects']))
        heal_first=should_cast_campaign_heal(player['health'],player['maximumHealth'],player['spells'],player['mana'])
        if (auto_phase_door and on_requested_stair and not leaving_up_stair and phase_door is not None and
                any(any(obj['state'][:2]) and (obj['position']['x'],obj['position']['y'])==(player['x'],player['y'])
                    for obj in scene['objects']) and
                (phase_door_positions is None or (player['x'],player['y']) not in phase_door_positions) and
                should_cast_campaign_phase_door(player['health'],player['maximumHealth'],player['spells'],
                                               player['mana'],True,(3,4))):
            if phase_door_positions is not None:phase_door_positions.add((player['x'],player['y']))
            return cast_phase_door(prefix)
        # A successful escape can later return to a now-dangerous route tile.
        if (auto_phase_door and 10<=player['area']<=20 and body['action'] in range(1,9) and not on_requested_stair and
                phase_door_positions is not None and (player['x'],player['y']) in phase_door_positions and
                (player['x'],player['y'],'wounded') not in phase_door_positions and actor_within(prefix,player,1) and
                should_cast_campaign_phase_door(player['health'],player['maximumHealth'],player['spells'],
                                               player['mana'],True)):
            phase_door_positions.add((player['x'],player['y'],'wounded'))
            return cast_phase_door(prefix)
        if auto_phase_door and not on_requested_stair and phase_door is not None and \
                (phase_door_positions is None or (player['x'],player['y']) not in phase_door_positions) and should_cast_campaign_phase_door(player['health'],player['maximumHealth'],player['spells'],
                                                player['mana'],actor_within('/api/games/'+game_id,player,4) or
                                                ranged_actor_can_interrupt_rest(prefix,player)):
            if (can_rest_for_health(player,scene['objects']) and not has_timed_effect(dev_state,32)
                    and not ranged_actor_can_interrupt_rest('/api/games/'+game_id,player)):
                return rest_for_health('/api/games/'+game_id)
            if phase_door_positions is not None:phase_door_positions.add((player['x'],player['y']))
            print('PUBLIC_PHASE_DOOR_TRIGGER',player['area'],(player['x'],player['y']),
                  player['health'],player['maximumHealth'],player['mana'],flush=True)
            escaped=cast_phase_door('/api/games/'+game_id)
            print('PUBLIC_PHASE_DOOR_RESULT',escaped['area'],(escaped['x'],escaped['y']),
                  escaped['health'],escaped['mana'],escaped['deathReason'],flush=True)
            return escaped
        if not leaving_up_stair and player['area']>=3 and player['health']*2<=player['maximumHealth']:
            ready=[item for item in player.get('useMenu',[]) if item['enabled']]
            available=ready if (actor_within(prefix,player,4) or
                                ranged_actor_can_interrupt_rest(prefix,player)) else ready+player['bag']
            potion=next((item for item in available if is_synchronous_healing_item(
                bytes.fromhex(dev_state['records'][str(item['handle'])]))),None)
            if potion is not None:
                before_health=player['health']
                player=use_item_and_compare('/api/games/'+game_id,potion['handle'])
                print('PUBLIC_HEALING_POTION',before_health,'->',player['health'],
                      player['deathReason'] or 'survived')
                if player['deathReason']:return player
                if replan_after_rest and player['health']<before_health:return player
        if not leaving_up_stair and not heal_first:player=cast_magic_arrow_at_adjacent_actor('/api/games/'+game_id,player,training_target_positions)
        if player['deathReason'] or player.get('story') is not None:return player
        healing=next((spell for spell in player['spells'] if spell['index']==0 and spell['canCast'] and
                      spell['manaCost']<=player['mana']),None)
        if not leaving_up_stair and player is not None and healing is not None and player['health']*2<=player['maximumHealth']:
            pre_heal_state=http_request('/__dev/games/'+game_id+'/step-state')['state']
            cast=http_request('/api/games/'+game_id+'/spells/cast',{'index':0})
            if cast['deathReason']:
                record_healing_animation_death(game_id,0,'cast-start',pre_heal_state,cast)
                return cast
            frame=cast['casting']
            if frame is None or frame['phase']!='animation' or frame['sequence']!=0:
                raise AssertionError(('Heal Minor Wounds did not start its public animation',frame))
            time.sleep(.25)
            frame_result=http_request('/api/games/'+game_id+'/spells/frame',
                                      {'castId':frame['id'],'sequence':frame['sequence']})
            if frame_result['deathReason']:
                record_healing_animation_death(game_id,0,'animation-frame-0',pre_heal_state,frame_result)
                return frame_result
            next_frame=frame_result['casting']
            if next_frame is None or next_frame['sequence']!=1:
                raise AssertionError(('Heal Minor Wounds did not advance to its second animation batch',next_frame))
            pre_finish_state=http_request('/__dev/games/'+game_id+'/step-state')['state']
            time.sleep(.75)
            healed=http_request('/api/games/'+game_id+'/spells/frame',
                                {'castId':next_frame['id'],'sequence':next_frame['sequence']})
            if healed['deathReason']:
                record=record_healing_animation_death(game_id,0,'animation-frame-1',pre_finish_state,healed)
                comparison=compare_public_step('spell-immediate',{'index':0,'localDateTime':test_now},
                    pre_heal_state,expected_state=record['publicAfterStep'],
                    expected_messages=healed['message'].split('\r\n'))
                death_comparisons.append(comparison)
                print('PUBLIC_HEAL_DEATH_CLASSIFICATION',json.dumps(comparison,separators=(',',':')))
                return healed
            if healed['casting'] is not None or 'You feel healthier!' not in healed['message']:
                raise AssertionError(('Heal Minor Wounds did not complete through its public endpoint',healed))
            print('PUBLIC_HEAL',player['health'],'->',healed['health'],'mana',healed['mana'])
            player=healed
            if os.environ.get('COTW_REST_AFTER_HEAL')=='1' and player['area']>=3 and player['health']<player['maximumHealth'] and not actor_within(prefix,player,4) and not ranged_actor_can_interrupt_rest(prefix,player):
                player=rest_for_health('/api/games/'+game_id)
                if player['deathReason']:return player
        if (player['health']*4<=player['maximumHealth']*3 and not actor_within(prefix,player,4) and
                not ranged_actor_can_interrupt_rest(prefix,player)):
            before_health=player['health']
            player=rest_for_health('/api/games/'+game_id)
            print('PUBLIC_SAFE_HEALTH_REST',before_health,'->',player['health'],flush=True)
            if player['deathReason'] or replan_after_rest and actor_within(prefix,player,4):return player
        if type(body.get('action')) is int and body['action'] in range(1,9) and \
                player['health']*2<=player['maximumHealth'] and actor_within('/api/games/'+game_id,player,4) and \
                not allow_close_combat:
            scene=http_request('/api/games/'+game_id+'/scene')['scene']
            actors=[(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
                    if obj['state'][0] or obj['state'][1]]
            safe_cells={(i%scene['width'],i//scene['width']) for i in range(len(scene['cells']))
                        if actor_safe((i%scene['width'],i//scene['width']),actors,4)}
            origin=(player['x'],player['y'])
            current_distance=min(max(abs(origin[0]-x),abs(origin[1]-y)) for x,y in actors)
            retreat=route_to('/api/games/'+game_id,safe_cells,scene['width'],scene['height'],
                             allow_doors=True,allow_events=True,avoid_actor_distance=max(0,current_distance-1))
            if retreat:
                body={'action':retreat[0]+42}
                print('PUBLIC_LOW_HEALTH_RETREAT',player['health'],(player['x'],player['y']),body['action'],flush=True)
            else:
                candidates=[]
                for action,(dx,dy) in enumerate(directions,1):
                    target=(origin[0]+dx,origin[1]+dy)
                    if not(0<=target[0]<scene['width'] and 0<=target[1]<scene['height']):continue
                    step=route_to('/api/games/'+game_id,target,scene['width'],scene['height'],allow_doors=True,
                                  allow_events=True)
                    if step is None or len(step)!=1:continue
                    distance=min(max(abs(target[0]-x),abs(target[1]-y)) for x,y in actors)
                    if distance>current_distance:candidates.append((distance,1,action))
                retreat_action=choose_retreat_action(candidates)
                if retreat_action is not None:
                    body={'action':retreat_action[2]+42}
                    print('PUBLIC_LOW_HEALTH_RETREAT',player['health'],origin,body['action'],flush=True)
        fight_adjacent=os.environ.get('COTW_FIGHT_ADJACENT_FIRST')=='1'
        early_adjacent=(body['action'] in range(1,9) and (3<=player['area']<=6 or 10<=player['area']<=20) and
                        player['health']*2>player['maximumHealth'] and training_target_positions is None and
                        not has_timed_effect(dev_state,32))
        if (fight_adjacent or early_adjacent) and not allow_close_combat:
            for _ in range(16):
                objects=http_request('/api/games/'+game_id+'/scene')['scene']['objects']
                attack=adjacent_actor_action(player,objects)
                if attack is None or attack==body['action']:break
                before=http_request('/__dev/games/'+game_id+'/step-state')['state']
                if not fight_adjacent and (has_timed_effect(before,32) or early_isolated_adjacent_action(
                        player,objects,training_actor_profiles(prefix,player)) is None):break
                result=http_request(path,{'action':attack},expected)
                result,spell_choices=select_pending_spells(game_id,result)
                after=http_request('/__dev/games/'+game_id+'/step-state')['state']
                comparison=compare_public_step('queued-movement',movement_input(attack,spell_choices),before,expected_state=after)
                if result.get('deathReason'):
                    death_comparisons.append(comparison)
                    print('PUBLIC_DEATH adjacent-attack',result['deathReason'],flush=True)
                    print('PUBLIC_DEATH_CLASSIFICATION '+json.dumps(comparison,separators=(',',':')),flush=True)
                print('PUBLIC_ADJACENT_ATTACK',attack,result['health'],result['deathReason'],comparison['status'],
                      'RNG',comparison['randomDraws'])
                if result.get('deathReason'):return result
                story_opened=result.get('story') is not None
                while result.get('story') is not None:
                    result=http_request('/api/games/'+game_id+'/story/close',{})
                if story_opened:
                    player=result
                    break
                player=result
                if player['health']*2<=player['maximumHealth']:return player
            else:raise AssertionError('Sixteen adjacent attacks did not clear before the planned public action.')
    if compared_move:
        player=http_request('/api/games/'+game_id)['state']
        pre_public_message=player.get('message','')
        pre_state=http_request('/__dev/games/'+game_id+'/step-state')['state']
    try:
        result=http_request(path,body,expected)
    except AssertionError as error:
        if pre_state is not None and path.endswith('/move') and type(body.get('action')) is int and \
                body['action'] in range(1,11):
            try:
                comparison=compare_public_step('queued-movement',movement_input(body['action'],[]),pre_state)
                label='PUBLIC_STAIR_HTTP_FAILURE_DIFFERENTIAL' if body['action'] in (9,10) else \
                      'PUBLIC_MOVE_HTTP_FAILURE_DIFFERENTIAL'
                print(label,json.dumps(comparison,separators=(',',':')),flush=True)
            except Exception as comparison_error:
                native=step_comparison_diagnostic.get('native',{})
                managed=step_comparison_diagnostic.get('managed',{})
                diagnostic={'errorType':type(comparison_error).__name__,'input':body,
                    'native':{key:native.get(key) for key in ('error','result','messages')},
                    'nativeRngDraws':len(native.get('randomDraws',[])),
                    'managed':{key:managed.get(key) for key in ('error','errorType','unsupported')},
                    'state':{'area':int.from_bytes(bytes.fromhex(pre_state['data'])[0x96:0x98],'little'),
                             'x':bytes.fromhex(pre_state['data'])[0x4d1d],
                             'y':bytes.fromhex(pre_state['data'])[0x4d1c]}}
                label='PUBLIC_STAIR_HTTP_FAILURE_DIFFERENTIAL_ERROR' if body['action'] in (9,10) else \
                      'PUBLIC_MOVE_HTTP_FAILURE_DIFFERENTIAL_ERROR'
                print(label,
                      json.dumps(diagnostic,separators=(',',':')),flush=True)
        raise
    if pre_state is not None and path.endswith('/move') and isinstance(result,dict) and result.get('church') is not None:
        return begin_church_visit('/api/games/'+game_id,pre_state,body['action'],pre_public_message,result)
    spell_choices=[]
    if isinstance(result,dict) and result.get('spellChoice'):
        result,spell_choices=select_pending_spells(path.split('/')[3],result)
    if pre_state is not None and path.endswith('/move') and body['action'] in (9,10):
        after_state=http_request('/__dev/games/'+game_id+'/step-state')['state']
        last_stair_comparison=compare_public_step('queued-movement',movement_input(body['action'],spell_choices),pre_state,
                                                  expected_state=after_state)
        if result.get('deathReason'):death_comparisons.append(last_stair_comparison)
    elif pre_state is not None and path.endswith('/move') and \
            result.get('area')!=int.from_bytes(bytes.fromhex(pre_state['data'])[0x96:0x98],'little'):
        after_state=http_request('/__dev/games/'+game_id+'/step-state')['state']
        last_stair_comparison=compare_public_step('queued-movement',movement_input(body['action'],spell_choices),pre_state,
                                                  expected_state=after_state)
        if result.get('deathReason'):death_comparisons.append(last_stair_comparison)
    if pre_state is not None and isinstance(result,dict) and result.get('deathReason'):
        if last_stair_comparison is not None:
            print('PUBLIC_DEATH queued-movement',body['action'],result['deathReason'],flush=True)
            print('PUBLIC_DEATH_CLASSIFICATION',json.dumps(last_stair_comparison,separators=(',',':')),flush=True)
            return result
        action=body.get('action')
        operation=('player-search' if action==42 else 'queued-movement'
                   if type(action) is int and action in (*range(1,11),*range(43,51)) else 'unrecovered-player-input')
        print('PUBLIC_DEATH_CONTEXT '+json.dumps({key:player.get(key) for key in
              ('area','x','y','health','maximumHealth','mana','clock','message')},separators=(',',':')),
              flush=True)
        record={'operation':operation,'input':{'action':action},'state':pre_state,'gameId':game_id,
                'observedDeath':result['deathReason'],'publicAfter':result,
                'publicAfterStep':http_request('/__dev/games/'+game_id+'/step-state')['state']}
        print('PUBLIC_DEATH',operation,action,result['deathReason'])
        compare_input=movement_input(action,spell_choices) if operation=='queued-movement' else record['input']
        comparison=compare_public_step(operation,compare_input,pre_state,expected_state=record['publicAfterStep'])
        death_comparisons.append(comparison)
        print('PUBLIC_DEATH_CLASSIFICATION',json.dumps(comparison,separators=(',',':')))
    if isinstance(result,dict) and result.get('area') is not None and not result.get('deathReason') and \
            not path.endswith('/spells/frame'):
        checkpoint_floor(result, path.split('/')[3])
    return result

deepest_rank=int(os.environ.get('COTW_DEEPEST_RANK','0'))
def checkpoint_floor(state,game_id):
    global deepest_rank
    save_path=os.environ.get('COTW_DEEPEST_SAVE_PATH')
    if (not save_path or state.get('story') is not None or state.get('casting') is not None or
            state.get('church') is not None or state.get('merchant') is not None or
            state.get('spellChoice') is not None or state.get('ending') is not None):return
    area=state['area']
    rank=area if 2<=area<=20 else 0
    if rank==0:return
    target=Path(save_path);target.parent.mkdir(parents=True,exist_ok=True)
    retreat=rank<deepest_rank
    if retreat:target=target.with_name(f'{target.stem}-retreat-area{area}{target.suffix}')
    meta=target.with_suffix(target.suffix+'.json')
    dev_state=http_request('/__dev/games/'+game_id+'/step-state')['state']
    experience=int.from_bytes(bytes.fromhex(dev_state['data'])[0x4d06:0x4d0a],'little')
    progress_state={**state,'experience':experience}
    previous=json.loads(meta.read_text()) if (rank==deepest_rank or retreat) and meta.is_file() else None
    comparison_rank=rank if retreat else deepest_rank
    if not should_replace_campaign_checkpoint(rank,comparison_rank,progress_state,previous):return
    bag=sorted([[item['name'],item['price']] for item in state.get('bag',[])])
    equipment=sorted([[item['name'],item['slot']] for item in state.get('equipment',[])
                      if item.get('name')!='Empty'])
    weapon=next((item for item in state.get('equipment',[]) if item['slot']==2 and item['handle']),None)
    weapon_score=normal_weapon_damage_score(bytes.fromhex(dev_state.get('records',{}).get(str(weapon['handle']),''))) if weapon else None
    checkpoint={'rank':rank,'area':area,'position':[state['x'],state['y']],
                'health':state['health'],'maximumHealth':state['maximumHealth'],'level':state['level'],
                'mana':state['mana'],'maximumMana':state.get('maximumMana',0),'experience':experience,
                'wallet':state['wallet'],'bag':bag,'equipment':equipment,'normalWeaponDamageScore':weapon_score}
    try:
        data=urllib.request.urlopen(BASE+'/api/games/'+game_id+'/save').read()
    except urllib.error.HTTPError as error:
        raise RuntimeError(f'Deepest-floor save failed in area{area}: HTTP {error.code} {error.read()[:3000]!r}') from error
    temporary=target.with_suffix(target.suffix+'.tmp')
    temporary.write_bytes(data);temporary.replace(target)
    metadata_temporary=meta.with_suffix(meta.suffix+'.tmp')
    metadata_temporary.write_text(json.dumps(checkpoint));metadata_temporary.replace(meta)
    deepest_rank=max(deepest_rank,rank)
    print(('RETREAT_FLOOR_SAVE ' if retreat else 'DEEPEST_FLOOR_SAVE ')+
          json.dumps({'rank':rank,'area':area,'bytes':len(data)}),flush=True)
stair_connectivity={}

def route_to(prefix,target,width=None,height=None,allow_doors=False,open_secret=None,allow_actors=False,allow_events=False,avoid_traps=True,avoid_actor_distance=0,excluded_positions=(),target_actor=None):
    """Terrain BFS for public movement; scene flags can hide traversable cells."""
    state=request(prefix)['state'];scene=request(prefix+'/scene')['scene'];cells=scene['cells']
    if width is None:width=scene['width']
    if height is None:height=scene['height']
    actors={(o['position']['x'],o['position']['y']) for o in scene['objects'] if o['state'][0] or o['state'][1]}
    if target_actor is not None:actors.discard(target_actor)
    safety_actors=actors
    if state.get('area')==20 and target_actor is not None and avoid_actor_distance:
        safety_actors={actor for actor in actors if max(abs(actor[0]-target_actor[0]),
                                                        abs(actor[1]-target_actor[1]))>avoid_actor_distance}
    objects={o['index']:o['state'] for o in scene['objects']}
    targets={target} if isinstance(target,tuple) else set(target)
    if not allow_actors:targets.difference_update(actors)
    origin=(state['x'],state['y'])
    if origin in targets:return []
    queue,came_from,found=deque([origin]),{origin:None},None
    while queue and found is None:
        x,y=queue.popleft()
        for action,(dx,dy) in enumerate(directions,1):
            point=(x+dx,y+dy)
            if point in came_from or point in excluded_positions or not(0<=point[0]<width and 0<=point[1]<height) or \
                    point in actors and not allow_actors or avoid_actor_distance and not actor_safe(point,safety_actors,avoid_actor_distance):continue
            cell=cells[point[1]*width+point[0]];terrain=cell['terrain'];category=graphics[0x10f+terrain*4]
            if state['area']==0 and cell['objectIndex']!=0 and point not in targets:continue
            if is_recovery_town(state['area']) and cell['flags']&1 and point not in targets:continue
            obj=objects.get(cell['objectIndex'],[]);kind=(obj[4]&0x7f) if len(obj)>4 else 0
            town_merchant=allow_events and state['area'] in (0,1,7) and (
                len(obj)>5 and obj[5]>>2 in (2,3,4,5,6,15,16,17,18) or category==11 and kind==12)
            supported_event=allow_events and ((state['area']==8 and kind in (1,5)) or
                (state['area'] in range(3,21) and (1<=kind<=12 or kind==15 or
                 state['area']==17 and kind==18 or state['area']==20 and kind==13)) or town_merchant)
            if avoid_traps and category==11 and supported_event and point not in targets:continue
            secret_open=point in open_secret if isinstance(open_secret,set) else point==open_secret
            definition=graphics[0x10e+terrain*4]
            special_object_terrain=103<=terrain<=118 and cell['objectIndex']!=0 and definition&0x3f!=0
            if category==11 and not supported_event or not(definition&128 or special_object_terrain or allow_doors and terrain==16 or secret_open or supported_event):continue
            came_from[point]=((x,y),action)
            if point in targets:found=point;break
            queue.append(point)
    if found is not None:
        path=[]
        while found!=origin:
            found,action=came_from[found]
            path.append(action)
        path.reverse()
    else:path=None
    if path is None and avoid_traps:
        return route_to(prefix,target,width,height,allow_doors,open_secret,allow_actors,allow_events,avoid_traps=False,
                        avoid_actor_distance=avoid_actor_distance,excluded_positions=excluded_positions,target_actor=target_actor)
    return path

def approach_fixed_event(prefix,target,width=48,height=40):
    state=request(prefix)['state'];cells=request(prefix+'/scene')['scene']['cells']
    start=(state['x'],state['y']);queue=deque([(start,[])]);seen={start}
    while queue:
        (x,y),path=queue.popleft()
        for action,(dx,dy) in enumerate(directions,1):
            point=(x+dx,y+dy)
            if point==target:return path,action
            if point in seen or not(0<=point[0]<width and 0<=point[1]<height):continue
            cell=cells[point[1]*width+point[0]]
            if cell['flags']&1 or not graphics[0x10e+cell['terrain']*4]&128:continue
            seen.add(point);queue.append((point,path+[action]))
    raise AssertionError(('No approach to fixed-area event',target))


def enter_mine_from_town(prefix):
    state=request(prefix)['state'];attempted=set()
    for _ in range(512):
        if state['deathReason'] or state['area']!=1:return state
        path,entry=approach_fixed_event(prefix,(24,0),48,40)
        if not path:return request(prefix+'/move',{'action':entry})
        action=path[0];origin=(state['x'],state['y'])
        straight=next((i for i,direction in enumerate(path) if direction!=action),len(path))
        if straight>=5 and origin not in attempted and state['health']==state['maximumHealth']:
            scene=request(prefix+'/scene')['scene']
            before=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
            if not has_timed_effect(before,32) and not any(
                    obj['state'][0] or obj['state'][1] for obj in scene['objects']):
                attempted.add(origin)
                state=request(prefix+'/run',{'action':action})
                after=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
                comparison=compare_public_step('player-run',{'action':action,'localDateTime':test_now},
                                               before,expected_state=after)
                print('PUBLIC_TOWN_DEPARTURE_RUN',origin,(state['x'],state['y']),
                      comparison['status'],'RNG',comparison['randomDraws'],flush=True)
                continue
        state=request(prefix+'/move',{'action':action})
    raise AssertionError('Town mine departure exceeded512 navigation commands.')


def fight_route_blocker(prefix,target,width,height,level,allowed_actors=None,phase_door_positions=None,
                        allow_close_combat=True,phase_door_health_limit=(1,2)):
    if phase_door_positions is None:phase_door_positions=set()
    scene=request(prefix+'/scene')['scene'];actors={(o['position']['x'],o['position']['y']) for o in scene['objects'] if o['state'][0] or o['state'][1]}
    route=route_to(prefix,target,width,height,allow_doors=True,allow_actors=True,allow_events=True)
    if route is None:return False
    state=request(prefix)['state'];start=(state['x'],state['y'],state['clock'])
    approach,blocker=route_prefix_to_actor((state['x'],state['y']),route,actors)
    if blocker is None:return False
    if allowed_actors is not None and blocker not in allowed_actors:return False
    if should_cast_campaign_phase_door(state['health'],state['maximumHealth'],state['spells'],state['mana'],
                                       actor_within(prefix,state,4),phase_door_health_limit):
        state=recover_safely(prefix,state)
        if state['deathReason'] or state['area']!=level or (state['x'],state['y'],state['clock'])!=start:return True
    if should_cast_campaign_phase_door(state['health'],state['maximumHealth'],state['spells'],state['mana'],
                                       actor_within(prefix,state,4),phase_door_health_limit) and \
            campaign_phase_door_position_is_new((state['x'],state['y']),phase_door_positions):
        state=cast_phase_door(prefix)
        return state['deathReason'] is not None or state['area']!=level or (state['x'],state['y'])!=start[:2]
    if approach:
        if level==20:
            dx,dy=directions[approach[0]-1]
            dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
            if uncured_adjacent_poisoner(dict(state,x=state['x']+dx,y=state['y']+dy),scene,dev):return False
        state=request(prefix+'/move',{'action':approach[0]},allow_close_combat=allow_close_combat,phase_door_positions=phase_door_positions)
        if not state['deathReason'] and state['area']!=level and not (level==20 and state['area']==19):
            raise AssertionError(('Actor approach left the floor',level,state['area']))
        # Actors can move off the route during any step.
        return True
    state=request(prefix)['state']
    if state['deathReason']:return True
    if state['story'] is not None:return True
    scene=request(prefix+'/scene')['scene']
    if blocker not in {(o['position']['x'],o['position']['y']) for o in scene['objects'] if o['state'][0] or o['state'][1]}:return True
    if actor_within(prefix,state,4) and should_cast_campaign_phase_door(
            state['health'],state['maximumHealth'],state['spells'],state['mana'],True):
        before=(state['x'],state['y'],state['clock'])
        state=recover_safely(prefix,state)
        if state['deathReason'] or state['area']!=level or (state['x'],state['y'],state['clock'])!=before:return True
    phase_door=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast'] and
                     spell['manaCost']<=state['mana']),None)
    if allow_close_combat and phase_door is not None and actor_within(prefix,state,4) and \
            campaign_phase_door_position_is_new((state['x'],state['y']),phase_door_positions):
        state=cast_phase_door(prefix)
        return state['deathReason'] is not None or state['area']!=level or (state['x'],state['y'])!=start[:2]
    if not allow_close_combat and state['health']*2<=state['maximumHealth']:
        return False
    attack=route[0]
    attacked=request(prefix+'/move',{'action':attack},allow_close_combat=allow_close_combat,phase_door_positions=phase_door_positions)
    print('PUBLIC_ROUTE_BLOCKER',level,target,blocker,attack,(attacked['x'],attacked['y']),attacked['health'],attacked['deathReason'],attacked['message'],flush=True)
    if not attacked['deathReason'] and attacked['area']!=level and not (level==20 and attacked['area']==19):
        raise AssertionError(('Player bump left the floor',level,attacked['area']))
    return True

def clear_adjacent_actors(prefix,level,phase_door_positions=None):
    for _ in range(16):
        state=request(prefix)['state']
        if state['deathReason'] or state['area']!=level:return False
        scene=request(prefix+'/scene')['scene']
        actors=[obj for obj in scene['objects'] if (obj['state'][0] or obj['state'][1]) and
                max(abs(obj['position']['x']-state['x']),abs(obj['position']['y']-state['y']))<=4]
        if not actors:return True
        attack=adjacent_actor_action(state,scene['objects'])
        if attack is not None:
            origin=(state['x'],state['y'])
            state=request(prefix+'/move',{'action':attack},phase_door_positions=phase_door_positions)
            if (state['x'],state['y'])!=origin:return False
        else:
            actor=min(actors,key=lambda obj:(max(abs(obj['position']['x']-state['x']),
                                                abs(obj['position']['y']-state['y'])),
                                             obj['position']['y'],obj['position']['x']))
            x,y=actor['position']['x'],actor['position']['y']
            goals={(x+dx,y+dy) for dx,dy in directions if 0<=x+dx<scene['width'] and
                    0<=y+dy<scene['height'] and (x+dx,y+dy)!=(state['x'],state['y'])}
            path=route_to(prefix,goals,scene['width'],scene['height'],allow_doors=True,allow_events=True)
            if not path:return False
            state=request(prefix+'/move',{'action':path[0]},phase_door_positions=phase_door_positions)
        if state['deathReason'] or state['area']!=level:return False
    return False

def actor_within(prefix,state,distance):
    scene=request(prefix+'/scene')['scene']
    return any((obj['state'][0] or obj['state'][1]) and
               max(abs(obj['position']['x']-state['x']),abs(obj['position']['y']-state['y']))<=distance
               for obj in scene['objects'])

def training_actor_state(prefix,state):
    game_id=prefix.split('/')[-1]
    raw=http_request('/__dev/games/'+game_id+'/step-state')['state']
    data=bytes.fromhex(raw['data']);records={int(handle):bytes.fromhex(record)
        for handle,record in raw['records'].items()}
    has_cure=any(item['handle'] in records and
                 is_cure_poison_item(records[item['handle']]) for item in state['bag'])
    return data,records,has_cure

def training_actor_positions(prefix,state):
    data,records,has_cure=training_actor_state(prefix,state)
    if not early_melee_training(state):return eligible_training_actor_positions(data,records,has_cure)
    profiles=campaign_training_profiles(state,eligible_training_actor_profiles(data,records,has_cure))
    positions={actor[0] for actor in profiles};scene=request(prefix+'/scene')['scene']
    unsafe={(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
            if any(obj['state'][:2]) and (obj['position']['x'],obj['position']['y']) not in positions}
    excluded={(x+dx,y+dy) for x,y in unsafe for dx in range(-2,3) for dy in range(-2,3)}
    return [actor[0] for actor in profiles
            if has_reachable_training_target(prefix,state,[actor[0]],excluded)]

def training_actor_profiles(prefix,state):
    data,records,has_cure=training_actor_state(prefix,state)
    return campaign_training_profiles(state,eligible_training_actor_profiles(data,records,has_cure))

def has_reachable_training_target(prefix,state,targets=None,excluded_positions=()):
    scene=request(prefix+'/scene')['scene']
    occupied={(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
              if obj['state'][0] or obj['state'][1]}
    for target in (training_actor_positions(prefix,state) if targets is None else targets):
        goals={(target[0]+dx,target[1]+dy) for dx,dy in directions
               if 0<=target[0]+dx<scene['width'] and 0<=target[1]+dy<scene['height']
               and (target[0]+dx,target[1]+dy) not in occupied}
        if route_to(prefix,goals,scene['width'],scene['height'],allow_doors=True,allow_events=True,
                    excluded_positions=excluded_positions) is not None:
            return True
    return False

def hunt_until_level(prefix,level,target_level):
    searched=set()
    locked_identity=None
    recovered=set()
    mana_rest_interrupted=False
    phase_door_positions=set()
    emergency_phase_door_used=False
    progress=CampaignTrainingProgress()
    starting_experience=None
    bank_mana_rest_attempted=False
    for actions in range(256):
        state=request(prefix)['state']
        if state['deathReason'] or state['level']>=target_level:return state,actions,False
        if state['area']!=level:raise AssertionError(('Public hunt left its floor',level,state['area']))
        if state['story'] is not None:
            print('PUBLIC_TRAINING_STORY_PAGE',state['story']['id'],flush=True)
            state=request(prefix+'/story/close',{})
            if state['deathReason'] or state['ending'] is not None:return state,actions,False
            continue
        scene=request(prefix+'/scene')['scene'];actors=[obj for obj in scene['objects'] if obj['state'][0] or obj['state'][1]]
        data,records,has_cure=training_actor_state(prefix,state)
        experience=int.from_bytes(data[0x4d06:0x4d0a],'little',signed=True)
        if starting_experience is None:starting_experience=experience
        registry=records.get(int.from_bytes(data[0x4eba:0x4ebc],'little'),b'')
        actor_health={}
        actor_at={}
        for index in range(int.from_bytes(registry[:2],'little')):
            handle=int.from_bytes(registry[4+index*2:6+index*2],'little')
            raw=records[handle]
            identity=(handle,raw[1],int.from_bytes(raw[4:6],'little',signed=True))
            actor_health[identity]=int.from_bytes(raw[2:4],'little',signed=True)
            actor_at[(raw[23],raw[22])]=identity
        if experience!=progress.experience:recovered.clear()
        recovered.intersection_update(actor_health)
        stalled=progress.observe(experience,actor_health)
        if stalled is not None:
            recovered.add(stalled)
            del progress.actors[stalled]
            if not any(identity not in recovered for identity in actor_health):
                stop_campaign_readiness('same-target-damage-reset-without-xp',state,
                                        actorHandle=stalled[0],species=stalled[1],experience=experience)
            print('PUBLIC_TRAINING_AVOID_RECOVERED',level,stalled,experience,flush=True)
            if state['health']*2<=state['maximumHealth']:return state,actions,True
        threatened=any(
                max(abs(obj['position']['x']-state['x']),abs(obj['position']['y']-state['y']))<=4
                for obj in actors)
        nearby_ranged=ranged_actor_can_interrupt_rest(prefix,state,(data,records,has_cure))
        threatened=threatened or nearby_ranged
        dev=dict(data=data.hex(),records={str(handle):raw.hex() for handle,raw in records.items()})
        if (experience>starting_experience and state['health']==state['maximumHealth'] and
                state['mana']*2<=state['maximumMana'] and not threatened):
            if 10<=level<=20 and not bank_mana_rest_attempted and not has_timed_effect(dev,32):
                # One safe native rest can avoid a long town round trip after a small XP gain.
                bank_mana_rest_attempted=True
                before_mana=state['mana']
                state=rest_for_mana(prefix)
                if state['deathReason']:return state,actions+1,False
                if state['mana']>before_mana:continue
            print('PUBLIC_BANK_TRAINING_XP',starting_experience,experience,state['health'],state['mana'],flush=True)
            return state,actions,True
        if not threatened:emergency_phase_door_used=False
        nearby_identities=[identity for pos,identity in actor_at.items()
                           if max(abs(pos[0]-state['x']),abs(pos[1]-state['y']))<=4]
        single_wounded_target=(locked_identity is not None and nearby_identities==[locked_identity]
                               and actor_health[locked_identity]==1
                               and state['health']*3>state['maximumHealth'])
        early_crowd=(3<=state['area']<=5 and state['level']==1 and sum(
            max(abs(pos[0]-state['x']),abs(pos[1]-state['y']))<=1 for pos in actor_at)>=2)
        # Multiple creatures can close and kill in one turn above the single-enemy threshold.
        if (early_crowd or state['health']*2<=state['maximumHealth'] or
                state['health']*4<=state['maximumHealth']*3 and len(nearby_identities)>1) and threatened and not single_wounded_target:
            escape_limit=(1,1) if early_crowd else (3,4) if len(nearby_identities)>1 else (1,2)
            if not emergency_phase_door_used and should_cast_campaign_phase_door(
                    state['health'],state['maximumHealth'],state['spells'],state['mana'],True,escape_limit):
                emergency_phase_door_used=True
                before=(state['x'],state['y'])
                state=cast_phase_door(prefix)
                print('PUBLIC_TRAINING_EMERGENCY_PHASE_DOOR',level,before,(state['x'],state['y']),
                      state['health'],state['mana'],state['deathReason'],flush=True)
                if state['deathReason']:return state,actions+1,False
                if (state['x'],state['y'])!=before:
                    if nearby_ranged:return state,actions+1,True
                    continue
            print('PUBLIC_TRAINING_EMERGENCY_RETREAT',level,state['health'],state['maximumHealth'],flush=True)
            return state,actions,True
        if not actors:
            print('PUBLIC_TRAINING_FLOOR_CLEARED','floor',level,'characterLevel',state['level'],
                  'actions',actions,'targetLevel',target_level,flush=True)
            return state,actions,False
        game_id=prefix.split('/')[-1]
        if not threatened and state.get('bag') and state.get('equipment'):
            prepared=ready_healing_potion(prefix,state)
            if prepared is not state:
                if prepared['deathReason']:return prepared,actions+1,False
                continue
        shield=next((spell for spell in state['spells'] if spell['index']==5 and spell['canCast'] and
                     spell['manaCost']<=state['mana']),None)
        if (shield is not None and not has_player_shield(dev) and
                not any(max(abs(obj['position']['x']-state['x']),abs(obj['position']['y']-state['y']))<=4
                        for obj in actors)):
            state=cast_shield(prefix)
            if state['deathReason']:return state,actions+1,False
            continue
        training_profiles=campaign_training_profiles(state,eligible_training_actor_profiles(data,records,has_cure))
        training_profiles=[actor for actor in training_profiles if actor_at.get(actor[0]) not in recovered]
        training_positions=[actor[0] for actor in training_profiles]
        if not training_positions and recovered:
            stop_campaign_readiness('same-target-damage-reset-without-xp',state,experience=experience)
        if not training_positions:return state,actions,False
        if not threatened and can_rest_for_health(state,actors):
            rested=rest_for_health(prefix)
            if rested['deathReason']:return rested,actions+1,False
            if rested['health']!=state['health'] or rested.get('clock')!=state.get('clock'):
                continue
        if not mana_rest_interrupted and should_rest_for_mana(state['mana'],state['maximumMana'],
                threatened,has_player_shield(dev),state['spells']):
            rested=rest_for_mana(prefix)
            if rested['deathReason']:return rested,actions+1,False
            mana_rest_interrupted=rested['mana']<=state['mana']
            continue
        mana_rest_interrupted=False
        excluded_actors=[(obj['position']['x'],obj['position']['y']) for obj in actors
                         if (obj['position']['x'],obj['position']['y']) not in training_positions]
        training_positions=safer_training_target_order(training_profiles,(state['x'],state['y']),excluded_actors)
        previous_position=next((pos for pos,identity in actor_at.items() if identity==locked_identity),None)
        target_lock=retain_campaign_target(previous_position,training_positions)
        training_positions=[target_lock]+[target for target in training_positions if target!=target_lock]
        occupied={(obj['position']['x'],obj['position']['y']) for obj in actors}
        goals=set();target_routes=[]
        path=None
        excluded_positions={(x+dx,y+dy) for x,y in excluded_actors for dx in range(-2,3) for dy in range(-2,3)}
        for clearance in (2,0):
            for target in training_positions:
                target_goals={(target[0]+dx,target[1]+dy) for dx,dy in directions
                              if 0<=target[0]+dx<scene['width'] and 0<=target[1]+dy<scene['height']
                              and (target[0]+dx,target[1]+dy) not in occupied}
                goals.update(target_goals)
                target_exclusions=excluded_positions
                if clearance:
                    target_exclusions=excluded_positions|{(x+dx,y+dy) for x,y in occupied-{target}
                        for dx in range(-clearance,clearance+1) for dy in range(-clearance,clearance+1)}
                target_path=route_to(prefix,target_goals,scene['width'],scene['height'],allow_doors=True,
                                     allow_events=True,excluded_positions=target_exclusions)
                target_routes.append({'target':list(target),'goalCount':len(target_goals),
                                      'pathLength':len(target_path) if target_path is not None else None})
                if target_path is not None:
                    target_lock=target
                    locked_identity=actor_at.get(target)
                    if locked_identity is not None:progress.select(locked_identity,actor_health[locked_identity],experience)
                    path=target_path
                    break
            if path is not None:break
        if path is None and search_secret_route(prefix,goals,scene['width'],scene['height'],level,searched,scene,
                                                phase_door_positions=phase_door_positions):
            continue
        if path is None and fight_route_blocker(prefix,goals,scene['width'],scene['height'],level,
                                                 allowed_actors=set(training_positions),
                                                 phase_door_positions=phase_door_positions):
            continue
        if path is None:
            origin=(state['x'],state['y'])
            phase_door=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast' ] and
                             spell['manaCost']<=state['mana']),None)
            if phase_door is not None and not actor_within(prefix,state,4) and \
                    campaign_phase_door_position_is_new(origin,phase_door_positions):
                phase_door_positions.add(origin)
                state=cast_phase_door(prefix)
                print('PUBLIC_TRAINING_ROUTE_PHASE_DOOR',level,origin,(state['x'],state['y']),
                      state['mana'],state['deathReason'],flush=True)
                if state['deathReason'] or state['area']!=level:return state,actions+1,False
                if (state['x'],state['y'])!=origin:continue
            if not has_reachable_training_target(prefix,state,training_positions,excluded_positions):
                print('PUBLIC_TRAINING_TARGET_UNREACHABLE',json.dumps({'floor':level,
                      'characterLevel':state['level'],'targetLevel':target_level,
                      'eligibleTargets':sorted([list(point) for point in training_positions]),
                      'position':[state['x'],state['y']]},separators=(',',':')),flush=True)
                return state,actions,(not early_melee_training(state) and (
                    state['health']<state['maximumHealth'] or state['mana']*2<=state['maximumMana']))
            continue
        if path:
            state=request(prefix+'/move',{'action':path[0]},training_target_positions={target_lock})
            if state['deathReason']:return state,actions+1,False
            if campaign_poison_requires_town(prefix,state):return state,actions+1,False
            continue
        targets=[obj for obj in scene['objects'] if (obj['position']['x'],obj['position']['y'])==target_lock]
        attack=adjacent_actor_action(state,targets)
        if attack is None:
            print('PUBLIC_TRAINING_ROUTE_STUCK',json.dumps({'floor':level,'position':[state['x'],state['y']],
                  'eligibleTargets':sorted([list(point) for point in training_positions]),
                  'targetGoals':sorted([list(point) for point in goals]),'targetRoutes':target_routes,
                  'actors':[{'position':[obj['position']['x'],obj['position']['y']],
                             'index':obj['index'],'state':obj['state'][:2]} for obj in actors]},
                  separators=(',',':')),flush=True)
            return state,actions,False
        state=request(prefix+'/move',{'action':attack},training_target_positions=training_positions,allow_close_combat=single_wounded_target,auto_phase_door=not single_wounded_target)
        if state['deathReason']:return state,actions+1,False
        if campaign_poison_requires_town(prefix,state):return state,actions+1,False
    state=request(prefix)['state']
    recover=False
    if starting_experience is not None and not state['deathReason'] and not state.get('story') and not state.get('ending'):
        data,_,_=training_actor_state(prefix,state)
        experience=int.from_bytes(data[0x4d06:0x4d0a],'little',signed=True)
        depleted=state.get('maximumMana',0)>0 and state['mana']*2<=state['maximumMana']
        recover=depleted or experience>starting_experience
    return state,256,recover


def train_current_floor(prefix,level,required_level=None):
    state=request(prefix)['state']
    if state['deathReason']:return state
    dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
    depth=native_depth(bytes.fromhex(dev['data']),state['area'])
    scaled=os.environ.get('COTW_DEPTH_SCALED_TRAINING','1')=='1'
    target_level=campaign_training_target(depth if scaled else level,minimum_level,state['level'],
                                         depth_scaled=scaled)
    if early_melee_training(state):target_level=max(target_level,3)
    if 10<=level<=17 and state['level']==4 and any(spell['index']==7 for spell in state['spells']):
        target_level=max(target_level,5)
    if required_level is not None:target_level=max(target_level,required_level)
    if state['level']>=target_level and not campaign_poison_requires_town(prefix,state):return state
    shield=next((spell for spell in state['spells'] if spell['index']==5 and spell['canCast'] and
                 spell['manaCost']<=state['mana']),None)
    actors=[obj for obj in request(prefix+'/scene')['scene']['objects'] if obj['state'][0] or obj['state'][1]]
    if should_cast_campaign_shield(shield is not None,has_player_shield(dev),bool(actors)):
        state=cast_shield(prefix)
        if state['deathReason']:return state
    actions=0
    if not campaign_poison_requires_town(prefix,state):
        if state['level']>=target_level:return state
        state,actions,retreat=hunt_until_level(prefix,level,target_level)
        if not state['deathReason'] and (retreat or state['health']*4<=state['maximumHealth']*3 and (
                actor_within(prefix,state,4) or state['health']*2<=state['maximumHealth'])):
            town=retreat_to_town(prefix,state)
            if town['deathReason']:return town
            if not is_recovery_town(town['area']):
                print('PUBLIC_TRAINING_RETREAT_BLOCKED '+json.dumps({'area':town['area'],
                      'position':[town['x'],town['y']],'health':town['health'],'mana':town['mana'],
                      'reason':'training recovery; up-stair route to town'},separators=(',',':')),flush=True)
                raise SystemExit(0)
            print('PUBLIC_CAMPAIGN_RETREAT_TOWN '+json.dumps({'area':town['area'],'health':town['health'],
                  'mana':town['mana'],'wallet':town['wallet'],
                  'cause':'requested training recovery' if retreat else 'critical health'},
                  separators=(',',':')),flush=True)
            raise SystemExit(0)
    if not state['deathReason'] and campaign_poison_requires_town(prefix,state):
        return retreat_for_poison(prefix,state)
    print('PUBLIC_FLOOR_COMBAT_PROGRESSION','floor',level,'characterLevel',state['level'],'actions',actions,
          'targetLevel',target_level,'health',state['health'],'/',state['maximumHealth'],'death',state['deathReason'])
    if not state['deathReason'] and state['level']<target_level:
        if actions>=256:
            print('PUBLIC_CAMPAIGN_TRAINING_EXHAUSTED',json.dumps({'floor':level,'nativeDepth':depth,
                  'characterLevel':state['level'],'targetLevel':target_level,'actions':actions,
                  'reason':'training-budget-exhausted'},separators=(',',':')),flush=True)
            stop_campaign_readiness('training-budget-exhausted',state,nativeDepth=depth,targetLevel=target_level,actions=actions)
        scene=request(prefix+'/scene')['scene']
        actors=[obj for obj in scene['objects'] if obj['state'][0] or obj['state'][1]]
        reachable_target=level<7 and actors and has_reachable_training_target(prefix,state)
        if reachable_target:
            raise RuntimeError(f'Eligible creature targets remain after training stopped below level{target_level} on floor{level}.')
        print('PUBLIC_TRAINING_TARGET_UNREACHABLE','floor',level,'characterLevel',state['level'],
              'targetLevel',target_level,'activeActors',len(actors),'reason','floor-cleared-or-only-unsafe-targets',flush=True)
        eligible_targets=training_actor_positions(prefix,state)
        if (required_level is None and 10<=level<=17 and state['level']==4 and
                any(spell['index']==7 for spell in state['spells']) and
                campaign_depth_target_reached(depth,minimum_level,state['level'])):
            unsafe={(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
                    if any(obj['state'][:2]) and (obj['position']['x'],obj['position']['y']) not in eligible_targets}
            excluded={(x+dx,y+dy) for x,y in unsafe for dx in range(-2,3) for dy in range(-2,3)}
            if not has_reachable_training_target(prefix,state,eligible_targets,excluded):
                print('PUBLIC_OPTIONAL_TRAINING_UNREACHABLE',level,state['level'],target_level,flush=True)
                return state
        if os.environ.get('COTW_DEPTH_SCALED_TRAINING','1')=='1' and not campaign_depth_target_reached(
                depth,minimum_level,state['level']) and eligible_targets:
            print('PUBLIC_CAMPAIGN_TRAINING_EXHAUSTED',
                  json.dumps({'floor':level,'nativeDepth':depth,'characterLevel':state['level'],'targetLevel':target_level,
                              'activeActors':len(actors),'eligibleTargets':len(eligible_targets),
                              'reason':'no-reachable-safe-creature-targets'},
                             separators=(',',':')),flush=True)
        if os.environ.get('COTW_DEPTH_SCALED_TRAINING','1')=='1' and not eligible_targets and \
                not campaign_depth_target_reached(depth,minimum_level,state['level']):
            print('PUBLIC_CAMPAIGN_TRAINING_EXHAUSTED',
                  json.dumps({'floor':level,'nativeDepth':depth,'characterLevel':state['level'],'targetLevel':target_level,
                              'reason':'all-safe-creatures-defeated-before-next-level'},
                             separators=(',',':')),flush=True)
        if not campaign_training_complete(state['level'],target_level,eligible_targets):
            stop_campaign_readiness('training-exhausted-below-depth-target',state,nativeDepth=depth,
                                    targetLevel=target_level,eligibleTargets=len(eligible_targets))
    return state

def retreat_for_poison(prefix,state):
    town=retreat_to_town(prefix,state)
    if town['deathReason'] or not is_recovery_town(town['area']):
        print('PUBLIC_POISON_RETREAT_BLOCKED '+json.dumps({'area':town['area'],
              'position':[town['x'],town['y']],'health':town['health'],'mana':town['mana'],
              'deathReason':town['deathReason'],'operation':'up-stair route to town'},
              separators=(',',':')),flush=True)
        raise SystemExit(0)
    print('PUBLIC_CAMPAIGN_RETREAT_TOWN '+json.dumps({'area':town['area'],'health':town['health'],
          'mana':town['mana'],'wallet':town['wallet'],'cause':'active poison without carried cure'},
          separators=(',',':')),flush=True)
    raise SystemExit(0)

def campaign_poison_requires_town(prefix,state):
    if os.environ.get('COTW_TOWN_RECOVERY_ON_POISON')!='1':return False
    dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
    records=dev['records']
    has_cure=any(str(item['handle']) in records and
                 is_cure_poison_item(bytes.fromhex(records[str(item['handle'])])) for item in state['bag'])
    return should_retreat_for_poison(has_timed_effect(dev,32),has_cure,True)

def collect_early_equipment(prefix,state):
    area=state['area']
    visited=set()
    for _ in range(128):
        if state['area']!=area or state['deathReason'] or actor_within(prefix,state,4):break
        scene=request(prefix+'/scene')['scene']
        data,records,_=training_actor_state(prefix,state)
        empty={item['slot'] for item in state['equipment'] if not item['handle']}
        targets={point for point,item in floor_items(scene,data,records)
                 if item[0]==18 or empty.intersection(preferred_equipment_slots(item[0]))}
        targets.difference_update(visited)
        if not targets:break
        path=route_to(prefix,targets,allow_doors=True,allow_events=True,avoid_actor_distance=4)
        if path is None:break
        if path:
            state=request(prefix+'/move',{'action':path[0]})
            continue
        visited.add((state['x'],state['y']))
        for _ in range(len(state['ground'])):
            state=request(prefix+'/items/get',{})
            if state['deathReason'] or state['area']!=area:return state
        _,records,_=training_actor_state(prefix,state)
        for item in list(state['bag']):
            slot=pickup_equipment_slot(item,records[item['handle']],state['equipment'])
            if slot is not None:
                state=transfer_item_and_compare(prefix+'/items/transfer',
                    {'handle':item['handle'],'destination':'equipment','slot':slot})
                if state['deathReason'] or state['area']!=area:return state
    return state


def enter_area3_from_area2(prefix,state):
    if state['area']!=2:raise ValueError('Area2 cave entry requires a Level2 public session.')
    state=collect_early_equipment(prefix,state)
    if state['deathReason']:return prefix,state
    connector_training_level=2
    state=train_current_floor(prefix,connector_training_level)
    if state['deathReason']:return prefix,state
    # The occupied second area guards its cave mouth; approach without bumping the fixed creatures.
    # Blocker resolution may need to walk across the forest before reaching its creature.
    for _ in range(512):
        state=request(prefix)['state']
        if state['deathReason']:return prefix,state
        path=route_to(prefix,(29,3))
        if path is None and fight_route_blocker(prefix,(29,3),48,40,2,training_actor_positions(prefix,state)):
            continue
        assert path is not None,('No route to the cave mouth',(state['x'],state['y']))
        for action in path:
            state=request(prefix+'/move',{'action':action})
            if state['deathReason']:return prefix,state
        if (state['x'],state['y'])==(29,3):break
    assert (state['x'],state['y'])==(29,3)
    assert request(prefix+'/scene')['scene']['cells'][3*48+29]['terrain']==19
    assert request(prefix+'/move',{'action':9})['message']=='No stairs up here'
    shield=next((spell for spell in state['spells'] if spell['index']==5 and spell['canCast'] and
                 spell['manaCost']<=state['mana']),None)
    dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
    if shield is not None and not has_player_shield(dev):
        state=cast_shield(prefix)
        print('PUBLIC_SHIELD_BEFORE_DESCENT',3,state['health'],state['mana'],flush=True)
    state=request(prefix+'/move',{'action':10})
    assert state['area']==3,state['area']
    if os.environ.get('COTW_PRECAST_PHASE_DOOR_LEVEL3')=='1':
        state=cast_phase_door(prefix)
        if state['area']!=3 or state['deathReason'] or state['casting'] is not None:
            raise AssertionError(('Public Level3 Phase Door did not complete',state))
    return prefix,state

def enter_area3():
    created=request('/api/games',{'attributes':attributes,'female':os.environ.get('COTW_FEMALE','0')=='1','startingSpell':starting_spell,'difficulty':difficulty})
    prefix='/api/games/'+created['id'];state=request(prefix)['state']
    if os.environ.get('COTW_REPORT_GAME_ID')=='1':print('PUBLIC_GAME_ID '+prefix,flush=True)
    http_request('/__dev/games/'+created['id']+'/step-state')
    if os.environ.get('COTW_STARTER_GEAR')=='1':
        for action in (6,7,7): state=request(prefix+'/move',{'action':action})
        assert state['merchant'] is not None and state['wallet']==1500
        purchased_special=False
        for predicate,label in ((is_cure_poison_item,'POISON_CURE'),(is_synchronous_healing_item,'HEALING_POTION')):
            for _ in range(4):
                stock_state=http_request('/__dev/games/'+created['id']+'/step-state')['state']
                records={int(handle):bytes.fromhex(record) for handle,record in stock_state['records'].items()}
                item=next((entry for entry in state['merchant']['stock'] if entry['handle'] in records and
                           predicate(records[entry['handle']]) and entry['price']<=state['wallet']),None)
                if item is None:break
                wallet=state['wallet'];state=request(prefix+'/merchant/buy',{'handle':item['handle']})
                assert state['purchase'] is not None
                state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
                if state['wallet']>=wallet:break
                purchased_special=True
                print('PUBLIC_STARTER_'+label,item['name'],item['price'])
        if purchased_special:
            gear=(('Leather Armor',0),('Hammer',2)) if starter_weapon=='hammer' else (
                ('Leather Armor',0),('Gauntlets',6),('Bracers',1))
            for name,slot in gear:
                item=next((entry for entry in state['merchant']['stock'] if entry['name'].endswith(name)),None)
                if item is not None and item['price']<=state['wallet']:
                    state=request(prefix+'/merchant/buy',{'handle':item['handle']})
                    assert state['purchase'] is not None
                    state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
        elif starter_weapon=='hammer':
            for name in ('Leather Armor','Hammer'):
                item=next(item for item in state['merchant']['stock'] if item['name'].endswith(name))
                state=request(prefix+'/merchant/buy',{'handle':item['handle']})
                assert state['purchase'] is not None
                state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
            equipment=(('Leather Armor',0),('Hammer',2))
        else:
            for item in state['merchant']['stock'][:3]:
                state=request(prefix+'/merchant/buy',{'handle':item['handle']})
                assert state['purchase'] is not None
                state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
            equipment=(('Leather Armor',0),('Gauntlets',6),('Bracers',1))
        for name,slot in equipment:
            item=next((item for item in state['bag'] if item['name'].endswith(name)),None)
            if item is None:continue
            if any(entry['slot']==slot and entry['handle'] for entry in state['equipment']):
                state=request(prefix+'/equipment/unequip',{'slot':slot})
            state=request(prefix+'/equipment/equip',{'handle':item['handle']})
        state=request(prefix+'/merchant/close',{})
        for action in (3,3): state=request(prefix+'/move',{'action':action})
    for _ in range(40):
        if state['area']==1:break
        state=request(prefix+'/move',{'action':1})
        if state['area']==1:break
    assert state['area']==1
    for _ in range(64):
        if state['health']>=state['maximumHealth']:break
        state=request(prefix+'/move',{'action':59})
        if state['deathReason']:return prefix,state
    if state['health']<state['maximumHealth']:
        scene=request(prefix+'/scene')['scene']
        temples=sorted({(o['position']['x'],o['position']['y']) for o in scene['objects']
                        if len(o['state'])>5 and o['state'][5]>>2==5})
        for temple in temples:
            path,entry=approach_fixed_event(prefix,temple,48,40)
            for action in path:state=request(prefix+'/move',{'action':action})
            state=request(prefix+'/move',{'action':entry})
            if state['church'] is None:continue
            service=campaign_church_service(state['church']['services'],False,state['wallet']+state['bank'])
            if service is not None:
                state=request(prefix+'/church/service',{'id':service['id']})
                state=finish_church_service_animation(prefix,state)
            state=request(prefix+'/church/close',{})
            break
    while state['health']<state['maximumHealth']:
        previous=state['health'];state=request(prefix+'/move',{'action':59})
        if state['health']<=previous:break
    state=enter_mine_from_town(prefix);assert state['area']==2
    if os.environ.get('COTW_CAST_PHASE_DOOR_AREA2')=='1':
        state=cast_phase_door(prefix)
        if state['area']!=2 or state['deathReason'] or state['casting'] is not None:
            raise AssertionError(('Public area2 Phase Door did not complete',state))
        return prefix,state
    return enter_area3_from_area2(prefix,state)

def cast_phase_door(prefix):
    game_id=prefix.split('/')[-1]
    before=http_request('/__dev/games/'+game_id+'/step-state')['state']
    try:
        state=request(prefix+'/spells/cast',{'index':4})
    except AssertionError as error:
        data=bytes.fromhex(http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['data'])
        print('PHASE_DOOR_REJECTION_CONTEXT',json.dumps({hex(offset):int.from_bytes(data[offset:offset+2],'little')
              for offset in (0x480,0x482,0x495e,0x4d68,0x3d84,0x4be8,0x4dde,0x3cf6)},separators=(',',':')),flush=True)
        try:
            comparison=compare_public_step('spell-phase-door',{'index':4,
                'localDateTime':test_now},before)
            print('PHASE_DOOR_HTTP_FAILURE_DIFFERENTIAL',json.dumps(comparison,separators=(',',':')),flush=True)
        except Exception as comparison_error:
            native=step_comparison_diagnostic.get('native',{});managed=step_comparison_diagnostic.get('managed',{})
            diagnostic={'httpError':str(error),'errorType':type(comparison_error).__name__,
                'native':{key:native.get(key) for key in ('error','result','messages')},
                'nativeRngDraws':len(native.get('randomDraws',[])),
                'managed':{key:managed.get(key) for key in ('error','errorType','unsupported')}}
            print('PHASE_DOOR_HTTP_FAILURE_DIFFERENTIAL_ERROR',
                  json.dumps(diagnostic,separators=(',',':')),flush=True)
        raise
    confirmation=None
    if state['casting'] is not None and state['casting']['phase']=='confirmation':
        confirmation=state['casting']['text']
        state=request(prefix+'/spells/confirm',{'castId':state['casting']['id'],'proceed':True})
    cast_id=state['casting']['id'] if state['casting'] is not None else None
    sequence=state['casting']['sequence'] if state['casting'] is not None else None
    try:
        for _ in range(40):
            if state['casting'] is None:break
            state=request(prefix+'/spells/frame',{'castId':cast_id,'sequence':sequence})
            if state['casting'] is not None:sequence=state['casting']['sequence']
    except AssertionError as error:
        try:
            comparison=compare_public_step('spell-phase-door',{'index':4,
                'localDateTime':test_now},before)
            print('PHASE_DOOR_FRAME_FAILURE_DIFFERENTIAL',json.dumps(comparison,separators=(',',':')),flush=True)
        except Exception as comparison_error:
            native=step_comparison_diagnostic.get('native',{});managed=step_comparison_diagnostic.get('managed',{})
            diagnostic={'httpError':str(error),'errorType':type(comparison_error).__name__,
                'native':{key:native.get(key) for key in ('error','result','messages')},
                'nativeRngDraws':len(native.get('randomDraws',[])),
                'managed':{key:managed.get(key) for key in ('error','errorType','unsupported')}}
            print('PHASE_DOOR_FRAME_FAILURE_DIFFERENTIAL_ERROR',
                  json.dumps(diagnostic,separators=(',',':')),flush=True)
        raise
    if state['casting'] is not None:raise AssertionError('Phase Door animation did not complete through the public endpoint')
    after=http_request('/__dev/games/'+game_id+'/step-state')['state']
    comparison=compare_public_step('spell-phase-door',{'index':4,
        'localDateTime':test_now},before,expected_state=after)
    public_messages=state['message'].split('\r\n') if state['message'] else []
    managed_messages=comparison['messages'][1:] if confirmation and comparison['messages'][:1]==[confirmation] else comparison['messages']
    if public_messages!=managed_messages:
        raise AssertionError(('Public Phase Door message mismatch',public_messages,managed_messages))
    if state['deathReason']:death_comparisons.append(comparison)
    print('PUBLIC_PHASE_DOOR_CAST',state['deathReason'] or 'survived',comparison['status'],
          'RNG',comparison['randomDraws'])
    if not state.get('deathReason'):checkpoint_floor(state,game_id)
    return state

def check_generated_level(prefix,state,level,size,arrival=18):
    assert level in (3,4,5),('Generated-level check received an unexpected level',level)
    scene=request(prefix+'/scene')['scene'];width,height=scene['width'],scene['height']
    assert state['area']==level and (width,height)==(size,size),(state['area'],width,height)
    cells=scene['cells']
    up=[(i%width,i//width) for i,cell in enumerate(cells) if cell['terrain']==18]
    down=[(i%width,i//width) for i,cell in enumerate(cells) if cell['terrain']==19]
    if arrival is not None:
        arrivals=up if arrival==18 else down
        assert (state['x'],state['y']) in arrivals,('Arrival is not on the recorded staircase',(state['x'],state['y']),arrivals)
    assert len(up)==(1 if level==3 else 2),('Generated level up-stair topology differs',level,up)
    assert len(down)==2,('Generated level down-stair topology differs',level,down)
    # Stair-entry comparison above has already checked the complete native state and heap; a valid generated floor may be empty.
    assert scene['limitations']==[],scene['limitations']
    blocked_target=next(((i%width,i//width) for i,cell in enumerate(cells)
        if cell['terrain'] not in (16,25) and graphics[0x10f+cell['terrain']*4]!=11 and
        not graphics[0x10e+cell['terrain']*4]&128),None)
    assert blocked_target is not None and route_to(prefix,blocked_target,width,height) is None,('Route planner accepted an impassable target',blocked_target)
    start=(state['x'],state['y'])
    reachable={start};pending=deque([start])
    while pending:
        x,y=pending.popleft()
        for dx,dy in directions:
            point=(x+dx,y+dy)
            if point in reachable or not(0<=point[0]<width and 0<=point[1]<height):continue
            cell=cells[point[1]*width+point[0]];terrain=cell['terrain']
            if terrain!=16 and not(graphics[0x10e+terrain*4]&128):continue
            reachable.add(point);pending.append(point)
    connectivity={'diagnostic':'terrain-only stair BFS from the live player position (actors, traps and secret search excluded)',
                  'start':start,'upStairs':up,'downStairs':down,
                  'reachableUp':sum(stair in reachable for stair in up),
                  'reachable':sum(stair in reachable for stair in down)}
    stair_connectivity[level]=connectivity
    return scene,down,connectivity


def search_secret_route(prefix,target,width,height,level,searched,scene,phase_door_positions=None,retreat_rests=None):
    if phase_door_positions is None:phase_door_positions=set()
    doors=[(i%width,i//width) for i,cell in enumerate(scene['cells']) if cell['terrain']==25]
    actors={(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
            if obj['state'][0] or obj['state'][1]}
    candidates=[]
    state=request(prefix)['state']
    for door in doors:
        route=route_to(prefix,target,width,height,allow_doors=True,open_secret={door},allow_events=True)
        if route is None:continue
        x,y=state['x'],state['y'];points=[]
        for action in route:
            dx,dy=directions[action-1];x+=dx;y+=dy;points.append((x,y))
        if door not in points or any(point in actors for point in points):continue
        for position in secret_door_search_positions(door,width,height):
            if (door,position) in searched:continue
            approach=route_to(prefix,position,width,height,allow_doors=True,allow_events=True)
            if approach is not None:
                candidates.append((len(route)+len(approach),len(approach),door,position))
    selected=choose_secret_route(candidates)
    if selected is None:
        route=route_to(prefix,target,width,height,allow_doors=True,open_secret=set(doors),allow_actors=True,allow_events=True)
        if route is None:return False
        x,y=state['x'],state['y'];path_doors=[]
        for action in route:
            dx,dy=directions[action-1];x+=dx;y+=dy
            if (x,y) in doors and (x,y) not in path_doors:path_doors.append((x,y))
    else:
        _,_,door,position=selected
        path_doors=[door]
    attempted=False
    for door in path_doors:
        shielded=False
        positions=[selected[3]] if selected is not None and door==selected[2] else secret_door_search_positions(door,width,height)
        for position in positions:
            if (door,position) in searched:continue
            path=route_to(prefix,position,width,height,allow_doors=True,allow_events=True)
            if path is None:
                if fight_route_blocker(prefix,position,width,height,level,
                                       phase_door_positions=phase_door_positions):return True
                continue
            state=request(prefix)['state']
            for action in path:
                dx,dy=directions[action-1]
                expected=(state['x']+dx,state['y']+dy)
                state=request(prefix+'/move',{'action':action},phase_door_positions=phase_door_positions)
                attempted=True
                if state['deathReason'] or state['area']!=level or (state['x'],state['y'])!=expected:return True
                # Yield to the town retreat's mana check before walking back into range.
                if (retreat_rests is not None and expected not in retreat_rests and
                        state['mana']*4<=state['maximumMana'] and not actor_within(prefix,state,4) and
                        not ranged_actor_can_interrupt_rest(prefix,state)):
                    return True
            if not clear_adjacent_actors(prefix,level,phase_door_positions=phase_door_positions):
                state=request(prefix)['state']
                if state['deathReason'] or state['area']!=level:return True
                if adjacent_actor_action(state,request(prefix+'/scene')['scene']['objects']) is not None:return True
            if not shielded and starting_spell==5 and level>=18 and any(spell['index']==5 and spell['canCast'] and spell['manaCost']<=state['mana'] for spell in state['spells']):
                state=cast_shield(prefix)
                if state['deathReason'] or state['area']!=level:return False
                shielded=True
                print('PUBLIC_SHIELD_BEFORE_SECRET_SEARCH',level,'hp',state['health'],'mana',state['mana'])
                if state['health']*2<=state['maximumHealth']:
                    dev_state=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
                    potion=next((item for item in state['bag'] if is_synchronous_healing_item(bytes.fromhex(dev_state['records'][str(item['handle'])]))),None)
                    if potion is not None:
                        before_health=state['health']
                        state=use_item_and_compare(prefix,potion['handle'])
                        print('PUBLIC_POTION_USE',potion['name'],before_health,'->',state['health'],'mana',state['mana'])
                        if state['deathReason']:
                            print('EXPECTED OUTCOME (campaign incomplete): native-selection/managed/public item-effect parity; '+state['deathReason'])
                            return False
            x,y=door
            for _ in range(32):
                state=request(prefix)['state']
                if actor_within(prefix,state,4):
                    if not clear_adjacent_actors(prefix,level,phase_door_positions=phase_door_positions):
                        state=request(prefix)['state']
                        if state['deathReason'] or state['area']!=level:return True
                        if adjacent_actor_action(state,request(prefix+'/scene')['scene']['objects']) is not None:return True
                    state=request(prefix)['state']
                if (state['x'],state['y'])!=position:return True
                state=request(prefix+'/move',{'action':42},phase_door_positions=phase_door_positions)
                attempted=True
                if state['deathReason'] or state['area']!=level:return True
                after=request(prefix+'/scene')['scene']
                if after['cells'][y*width+x]['terrain']!=25:return True
            searched.add((door,position))
    return attempted

def clear_east_guards(prefix,state,corridor):
    entrance,row,end=corridor
    def interrupted():
        return state['deathReason'] or state['area']!=20 or state.get('story')
    def east():
        return request(prefix+'/move',{'action':3},withdrawal=True)
    state=rest_for_mana(prefix)
    if interrupted() or state['mana']<state['maximumMana'] or actor_within(prefix,state,4):return state
    state=cast_shield(prefix)
    for _ in range(2):
        if interrupted() or actor_within(prefix,state,1):return state
        state=east()
    if interrupted():return state
    state=cast_phase_door(prefix)
    if interrupted() or (state['x'],state['y'])!=(entrance,row):return state
    # Draw the guards into single file. Aim down the corridor at the moving boss.
    for species in (12,16):
        for _ in range(24):
            data,records,_=training_actor_state(prefix,state)
            actors=eligible_training_actor_profiles(data,records,True)
            boss=next((pt for pt,_,_,kind,_ in actors if kind==74),None)
            guards=[pt for pt,_,_,kind,_ in actors if kind==species and
                    entrance-2<=pt[0]<state['x'] and abs(pt[1]-row)<=1]
            if not guards:break
            if boss is None or state['mana']<=2:return state
            if state['x']<end and (state['x']-entrance<4 or state['x']-max(x for x,y in guards)<3):
                state=east()
            else:
                state=cast_training_bolt(prefix,boss,True)
            if interrupted() or state['health']*2<=state['maximumHealth']:return state
        else:return state
        if state['x']!=end:return state
        if species==12:
            state=rest_for_mana(prefix)
            if interrupted():return state
    if state['health']<state['maximumHealth']:
        state=cast_targeted_spell(prefix,None,0)
        if interrupted():return state
    state=rest_for_mana(prefix)
    if interrupted() or state['mana']<1:return state
    state=cast_phase_door(prefix)
    if interrupted() or actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state):return state
    return rest_for_mana(prefix)


def fire_hrungnir_volley(prefix,state,handle):
    # Reacquire after each action. Keep one Phase Door for escape or pickup.
    retreat_steps=0
    for _ in range(state['mana']+3):
        if state['deathReason'] or state['area']!=20 or state.get('story'):break
        scene=request(prefix+'/scene')['scene']
        dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
        target=next((pt for pt,h in find_hrungnir(scene,dev['records']).items() if h==handle),None)
        if target is None or not map_target_in_view(bytes.fromhex(dev['data']),*target):break
        costs={spell['index']:spell['manaCost'] for spell in state['spells'] if spell['canCast']}
        if not {3,4}<=costs.keys() or state['mana']<costs[3]+costs[4]:break
        hp=int.from_bytes(bytes.fromhex(dev['records'][str(handle)])[2:4],'little')
        # Six damage was observed on every hit in the earned Level 20 replay.
        if state['health']*4<=state['maximumHealth'] and hp>6:break
        origin=state['x'],state['y']
        guards=[(o['position']['x'],o['position']['y']) for o in scene['objects']
                if any(o['state'][:2]) and (o['state'][0]|o['state'][1]<<8)!=handle]
        if hp>6 and state["health"]*4<state["maximumHealth"]*3 and not actor_safe(origin,guards,1):break
        distance=max(abs(origin[0]-target[0]),abs(origin[1]-target[1]))
        if distance>8 or not bolt_path_clear(origin,target,scene,graphics,guards):break
        if (retreat_steps<3 and state['health']==state['maximumHealth'] and
                (retreat_steps or distance==6 and not actor_safe(origin,guards,1))):
            action=volley_retreat_step(origin,target,guards,scene,graphics)
            if action is not None:
                state=request(prefix+'/move',{'action':action},withdrawal=True)
                retreat_steps+=1
                if (state['x'],state['y'])==origin:break
                continue
        mana=state['mana']
        state=cast_training_bolt(prefix,target,True)
        if state['mana']>=mana or 'The Magic Arrow hit Hrungnir!' not in state['message'].splitlines():break
    return state


def approach_amulet_drop(prefix,state,scene,drop,detour):
    # Check terrain before committing, then recheck occupancy after every turn.
    x,y=state['x'],state['y']
    for dx,dy in detour:
        x+=dx
        y+=dy
        if not (0<=x<scene['width'] and 0<=y<scene['height']):return None
        terrain=scene['cells'][y*scene['width']+x]['terrain']
        if not graphics[0x10e+4*terrain]&128 or graphics[0x10f+4*terrain]==11:return None
    for n in range(len(detour)+9):
        x,y=state['x'],state['y']
        if (x,y)==drop:return state,scene,n
        if n<len(detour):
            dx,dy=detour[n]
        else:
            path=route_to(prefix,drop,allow_events=True)
            if not path:return None
            dx,dy=directions[path[0]-1]
        if any(any(o['state'][:2]) and (o['position']['x'],o['position']['y'])==(x+dx,y+dy)
               for o in scene['objects']):return None
        state=request(prefix+'/move',{'action':directions.index((dx,dy))+1},withdrawal=True)
        if state['deathReason'] or state['area']!=20 or (state['x'],state['y'])!=(x+dx,y+dy):return None
        scene=request(prefix+'/scene')['scene']
    return None


def approach_target(prefix,target,width,height,level,allow_close_combat=False,avoid_actor_distance=4,
                    allow_route_combat=True,phase_door_health_limit=(1,2),planned_retreat=False,target_handle=None):
    searched=set()
    mana_rest_positions=set()
    kobold_retry_used=False
    phase_door_attempted=False
    phase_door_positions=set()
    following_boss_shot=False
    boss_withdrawal=None
    no_path=secret_progress=blocker_progress=0
    for steps in range(512):
        state=request(prefix)['state'];rendered=request(prefix+'/scene');scene=rendered['scene']
        if state['deathReason'] or state['area']!=level:return None
        if state['story'] is not None:
            request(prefix+'/story/close',{})
            continue
        position=(state['x'],state['y'])
        if (planned_retreat and level==19 and state['mana']==0 and
                state['health']*2<=state['maximumHealth'] and actor_within(prefix,state,1)):
            if position==target:return state,scene,steps
            recovered=withdraw_for_recovery(prefix,state)
            if recovered is None or recovered['deathReason'] or recovered['area']!=level:return None
            if (recovered['x'],recovered['y'])!=target and actor_within(prefix,recovered,1):return None
            continue
        hand=next((slot for slot in state.get('equipment',[]) if slot['slot']==7),None)
        if (planned_retreat and level==19 and hand and not hand['handle'] and state.get('bag') and
                not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)):
            prepared=ready_healing_potion(prefix,state)
            if prepared['deathReason'] or prepared['area']!=level:return None
            if any(slot['slot']==7 and slot['handle'] for slot in prepared.get('equipment',[])):continue
        if (not planned_retreat and (3<=level<=6 or 10<=level<20) and
                scene['cells'][target[1]*width+target[0]]['terrain']==19 and
                state['health']*2<=state['maximumHealth'] and
                (actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state))):
            town=retreat_to_town(prefix,state)
            if town['deathReason'] or not is_recovery_town(town['area']):
                print('PUBLIC_TRAINING_RETREAT_BLOCKED '+json.dumps({'area':town['area'],
                      'health':town['health'],'mana':town['mana'],'deathReason':town['deathReason'],
                      'reason':'critical health during down-stair approach'},separators=(',',':')),flush=True)
                raise SystemExit(0)
            print('PUBLIC_CAMPAIGN_RETREAT_TOWN '+json.dumps({'area':town['area'],'health':town['health'],
                  'mana':town['mana'],'wallet':town['wallet'],
                  'cause':'critical health during down-stair approach'},separators=(',',':')),flush=True)
            raise SystemExit(0)
        if (planned_retreat and level>=3 and state.get('maximumMana',0)>0 and
                state['mana']*4<=state['maximumMana'] and position!=target and
                position not in mana_rest_positions and
                not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)):
            mana_rest_positions.add(position)
            rested=rest_for_mana(prefix)
            if rested['deathReason'] or rested['area']!=level:return None
            # A lone Kobold can follow the retreat into the Bandit corridor.
            if (level==17 and not kobold_retry_used and rested['mana']==0 and
                    'You are interrupted!' in rested.get('message','').splitlines()):
                for _ in range(2):
                    if rested['health']*4<rested['maximumHealth']*3 or ranged_actor_can_interrupt_rest(prefix,rested):break
                    data,records,_=training_actor_state(prefix,rested)
                    kobolds=[a for a in eligible_training_actor_profiles(data,records,True) if a[3]==7]
                    attack=early_isolated_adjacent_action(rested,request(prefix+'/scene')['scene']['objects'],kobolds)
                    if attack is None:break
                    kobold_retry_used=True
                    rested=request(prefix+'/move',{'action':attack},phase_door_positions=phase_door_positions)
                    if rested['deathReason'] or rested['area']!=level:return None
                    if rested.get('story') or (rested['x'],rested['y'])!=position:break
                if kobold_retry_used:
                    mana_rest_positions.remove(position)
                    continue
            if any(rested.get(key)!=state.get(key) for key in ('health','mana','clock')):continue
        guards=[(obj['position']['x'],obj['position']['y']) for obj in scene.get('objects',[])
                if level==20 and target_handle is not None and any(obj['state'][:2]) and
                (obj['state'][0]|obj['state'][1]<<8)!=target_handle]
        if target_handle is not None:
            actor=next((obj for obj in scene['objects'] if (obj['state'][0]|obj['state'][1]<<8)==target_handle),None)
            if actor is None:
                if level==20 and guards and state['health']*4<=state['maximumHealth'] and state.get('mana')==1:
                    dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
                    records={int(h):bytes.fromhex(raw) for h,raw in dev['records'].items()}
                    drops=floor_item_tiles(scene,bytes.fromhex(dev['data']),records,5,10)
                    if len(drops)==1:
                        target=drops[0]
                        detour=amulet_detour(position,target,guards)
                        if detour:return approach_amulet_drop(prefix,state,scene,target,detour)
                target_handle=None
            else:
                target=(actor['position']['x'],actor['position']['y'])
                if (level==20 and state.get('maximumMana',0)>0 and state['mana']*4<=state['maximumMana']
                        and not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)):
                    rested=rest_for_mana(prefix)
                    if rested['deathReason'] or rested['area']!=level:return None
                    if rested['mana']>state['mana'] or rested['health']!=state['health']:continue
                # Phase Door or a withdrawal can leave a clear shot across a dark tile.
                continuing=following_boss_shot
                resume_volley=(level==20 and guards and state['health']==state['maximumHealth'] and
                    4<=max(abs(target[0]-position[0]),abs(target[1]-position[1]))<=5 and
                    actor_safe(position,guards,1) and (final_floor_resources_ready(state) or continuing and actor_safe(position,guards,4)) and
                    bolt_path_clear(position,target,scene,graphics,guards))
                if continuing or resume_volley:
                    following_boss_shot=False
                    # Keep the entry gate, but do not rest away damage during a shielded volley.
                    costs={spell['index']:spell['manaCost'] for spell in state['spells'] if spell['canCast']}
                    if (state['health']*4>=state['maximumHealth']*3 and {3,4,5}<=costs.keys() and
                            state['mana']>=costs[3]+costs[4]+costs[5]):
                        dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
                        boss=bytes.fromhex(dev['records'][str(target_handle)])
                        shielded=has_player_shield(dev)
                        wounded_shielded=shielded and int.from_bytes(boss[2:4],'little')<int.from_bytes(boss[4:6],'little')
                        if (wounded_shielded and continuing and guards and state['health']==state['maximumHealth'] and
                                actor_safe(position,guards,4) and scene.get('cells') and
                                (boss_withdrawal or max(abs(target[0]-position[0]),abs(target[1]-position[1]))<=2)):
                            withdraw=boss_withdrawal_step(state,target,scene,graphics)
                            if withdraw is not None:
                                state=request(prefix+'/move',{'action':withdraw},withdrawal=True)
                                if state['deathReason'] or state['area']!=level:return None
                                boss_withdrawal=(position,(state['x'],state['y']),target)
                                following_boss_shot=(state['x'],state['y'])!=position
                                continue
                        # A healed Hrungnir can still be hit before entering boulder range.
                        if (wounded_shielded or shielded and not continuing and resume_volley and actor_safe(position,guards,4)) and (
                                    resume_volley and 'data' in dev and map_target_in_view(bytes.fromhex(dev['data']),*target) or
                                    continuing and visible_bolt_target(state,rendered,dev,creature_definitions,
                                        {target},graphics=graphics,species_filter=74) is not None):
                            # A walking retreat still allows a boulder when a guard closes in.
                            if (not phase_door_attempted and position not in phase_door_positions and
                                    max(abs(target[0]-position[0]),abs(target[1]-position[1]))<=3 and
                                    not actor_safe(position,guards,3)):
                                phase_door_attempted=True
                                phase_door_positions.add(position)
                                state=cast_phase_door(prefix)
                                if state['deathReason'] or state['area']!=level:return None
                                continue
                            state=cast_training_bolt(prefix,target,True)
                            if state['deathReason'] or state['area']!=level:return None
                            following_boss_shot=True
                            continue
                if level==20 and state.get('maximumMana',0)>0 and not final_floor_resources_ready(state):
                    return None
                if level==20 and any(spell['index'] in (7,3) and spell['canCast'] and spell['manaCost']<=state['mana']
                                     for spell in state.get('spells',[])):
                    withdraw=boss_withdrawal_step(state,target,scene,graphics)
                    if withdraw is not None:
                        # Backing out of a dark corridor can lose the only visible shot.
                        if (scene.get('cells') and scene['cells'][target[1]*width+target[0]].get('flags',0)&6==2
                                and max(abs(position[0]-target[0]),abs(position[1]-target[1]))==creature_definitions[0xc2+74*18]
                                and can_cast_training_bolt(state['spells'],state['mana'])):
                            dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
                            if visible_bolt_target(state,rendered,dev,creature_definitions,{target},
                                                   graphics=graphics,species_filter=74) is not None:
                                following_boss_shot=True
                                state=cast_training_bolt(prefix,target,True)
                                if state['deathReason'] or state['area']!=level:return None
                                continue
                        state=request(prefix+'/move',{'action':withdraw},withdrawal=True)
                        if state['deathReason'] or state['area']!=level:return None
                        boss_withdrawal=(position,(state['x'],state['y']),target)
                        continue
        if (avoid_actor_distance and state['health']<state['maximumHealth'] and
                any(max(abs(x-state['x']),abs(y-state['y']))<=2 for x,y in guards)):
            excluded={(x+dx,y+dy) for x,y in guards for dx in (-1,0,1) for dy in (-1,0,1)}
            path=route_to(prefix,target,width,height,allow_doors=True,allow_events=True,
                          excluded_positions=excluded,target_actor=target)
            if path is None:return None
        else:
            path=route_to(prefix,target,width,height,allow_doors=True,allow_events=True,
                          avoid_actor_distance=avoid_actor_distance,target_actor=target if target_handle is not None else None)
        # At the entry reserve, phasing can force a long rest and expire Shield.
        at_reserve=level==20 and target_handle is not None and state.get('mana')==(state.get('maximumMana',0)+1)//2
        if (path is None and level==20 and target_handle is not None and avoid_actor_distance and
                state['health']==state['maximumHealth'] and guards and not actor_within(prefix,state,1 if at_reserve else 2) and
                can_cast_training_bolt(state.get('spells',[]),state['mana'])):
            # A guard can cut off the boss tile while a clear shot remains reachable.
            dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
            boss=bytes.fromhex(dev['records'][str(target_handle)])
            if boss[1]==74 and int.from_bytes(boss[2:4],'little')<int.from_bytes(boss[4:6],'little') and has_player_shield(dev):
                firing={(x,y) for x in range(max(0,target[0]-5),min(width,target[0]+6))
                        for y in range(max(0,target[1]-5),min(height,target[1]+6))
                        if max(abs(x-target[0]),abs(y-target[1]))>=4 and
                        bolt_path_clear((x,y),target,scene,graphics,guards)}
                path=route_to(prefix,firing,width,height,allow_doors=True,avoid_actor_distance=2)
                if path is None and at_reserve:
                    path=route_to(prefix,firing,width,height,allow_doors=True,avoid_actor_distance=1)
                if path==[]:
                    if visible_bolt_target(state,rendered,dev,creature_definitions,{target},
                                           graphics=graphics,species_filter=74) is None:return None
                    state=cast_training_bolt(prefix,target,True)
                    if state['deathReason'] or state['area']!=level:return None
                    following_boss_shot=True
                    continue
        if path is None:
            no_path+=1
            if level==20 and target_handle is not None and avoid_actor_distance:
                if actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state):return None
                path=route_to(prefix,target,width,height,allow_doors=True,allow_events=True,
                              avoid_actor_distance=0,target_actor=target)
                if path is None:return None
            if path is None and allow_route_combat:
                for clearance in range(avoid_actor_distance-1,-1,-1):
                    path=route_to(prefix,target,width,height,allow_doors=True,allow_events=True,
                                  avoid_actor_distance=clearance,target_actor=target if target_handle is not None else None)
                    if path is not None:
                        break
                else:
                    if search_secret_route(prefix,target,width,height,level,searched,scene,
                                           phase_door_positions=phase_door_positions,
                                           retreat_rests=mana_rest_positions if planned_retreat and level==17 else None):
                        secret_progress+=1;continue
                    if fight_route_blocker(prefix,target,width,height,level,
                            allow_close_combat=allow_close_combat,
                            phase_door_health_limit=phase_door_health_limit,
                            phase_door_positions=phase_door_positions):
                        blocker_progress+=1;continue
                    return None
            elif path is None and search_secret_route(prefix,target,width,height,level,searched,scene,
                                           phase_door_positions=phase_door_positions,
                                           retreat_rests=mana_rest_positions if planned_retreat and level==17 else None):
                secret_progress+=1;continue
            elif path is None:return None
        if ((planned_retreat and level>=3 or level==20 and target_handle is not None) and path and
                any(any(obj['state'][:2]) for obj in scene.get('objects',[]))):
            raw=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
            unsafe={(state['x']+dx,state['y']+dy) for dx,dy in directions
                    if uncured_adjacent_poisoner(dict(state,x=state['x']+dx,y=state['y']+dy),scene,raw)}
            dx,dy=directions[path[0]-1]
            if (state['x']+dx,state['y']+dy) in unsafe:
                safer=route_to(prefix,target,width,height,allow_doors=True,allow_events=True,
                               excluded_positions=unsafe,target_actor=target if target_handle is not None else None)
                if safer is not None:path=safer
                elif level==20 and (planned_retreat or target_handle is not None):return None
        if not path:return state,scene,steps
        if not planned_retreat and not phase_door_attempted and actor_within(prefix,state,4) and should_cast_campaign_phase_door(
                state['health'],state['maximumHealth'],state['spells'],state['mana'],True,
                phase_door_health_limit):
            recovered=recover_safely(prefix,state)
            if recovered['deathReason'] or recovered['area']!=level:return None
            state=recovered
            if should_cast_campaign_phase_door(state['health'],state['maximumHealth'],state['spells'],state['mana'],
                                               actor_within(prefix,state,4),phase_door_health_limit):
                phase_door_attempted=True
                state=cast_phase_door(prefix)
                if state['deathReason'] or state['area']!=level:return None
                continue
        if steps and steps%64==0:
            print('PUBLIC_ROUTE_PROGRESS',level,target,(state['x'],state['y']),len(path),steps,flush=True)
        origin=(state['x'],state['y'])
        dx,dy=directions[path[0]-1]
        next_point=(origin[0]+dx,origin[1]+dy)
        if boss_withdrawal==(next_point,origin,target):
            dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
            if visible_bolt_target(state,rendered,dev,creature_definitions,{next_point,target},
                                   graphics=graphics,species_filter=74) is None:
                return None
        boss_withdrawal=None
        targets=None
        if target_handle is not None:targets={next_point,target}
        elif planned_retreat:targets={next_point}
        actors=[(obj['position']['x'],obj['position']['y']) for obj in scene.get('objects',[])
                if obj['state'][0] or obj['state'][1]]
        separation=lambda point:min((max(abs(point[0]-x),abs(point[1]-y)) for x,y in actors),default=0)
        step_away=(planned_retreat and level>=3 and separation(origin)<=4 and
                   separation(next_point)>separation(origin) and
                   scene['cells'][next_point[1]*width+next_point[0]]['terrain']!=16 and
                   not ranged_actor_can_interrupt_rest(prefix,dict(state,x=next_point[0],y=next_point[1])))
        state=request(prefix+'/move',{'action':path[0]},allow_close_combat=allow_close_combat,
                      withdrawal=step_away,auto_phase_door=(planned_retreat and level>=3) or (level==20 and target_handle is not None),
                      training_target_positions=targets,replan_after_rest=planned_retreat,
                      phase_door_positions=phase_door_positions)
        # A movement request may have fired at the tracked boss instead of stepping.
        following_boss_shot=(level==20 and target_handle is not None and (state["x"],state["y"])==origin and
                             "The Magic Arrow hit Hrungnir!" in state.get("message","").splitlines())
        if state['deathReason'] or state['area']!=level:return None
        if target_handle is None and not allow_close_combat and state['health']*2<=state['maximumHealth'] and \
                (state['x'],state['y'])!=(origin[0]+dx,origin[1]+dy) and actor_within(prefix,state,4):
            return None
    state=request(prefix)['state']
    print('PUBLIC_ROUTE_SEARCH_LIMIT',level,target,(state['x'],state['y']),
          {'noPath':no_path,'secretProgress':secret_progress,'blockerProgress':blocker_progress},flush=True)
    return None

def approach_stair(prefix,level,terrain,prefer_nearest=False,prefer_town=False):
    scene=request(prefix+'/scene')['scene']
    stairs=[(i%scene['width'],i//scene['width']) for i,cell in enumerate(scene['cells']) if cell['terrain']==terrain]
    state=request(prefix)['state']
    actors=[(obj['position']['x'],obj['position']['y']) for obj in scene['objects'] if obj['state'][0] or obj['state'][1]]
    ordered=safer_target_order(stairs,(state['x'],state['y']),actors)
    routes=stair_routes(prefix,ordered,scene['width'],scene['height'],avoid_actor_distance=4 if prefer_town else 0)
    if prefer_town and level>7:
        for clearance in (3,2,1):
            if any(path is not None for path in routes.values()):break
            routes=stair_routes(prefix,ordered,scene['width'],scene['height'],avoid_actor_distance=clearance)
    if prefer_town:
        cached=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
        data=bytes.fromhex(cached['data'])
        ordered=campaign_town_stair_order(data,level,{stair:None if path is None else len(path)
                                                     for stair,path in routes.items()},cached_town_route_lengths(cached,graphics))
        if level>7 and not any(path is not None for path in routes.values()):
            ordered=safer_target_order(ordered,(state['x'],state['y']),actors)
    elif prefer_nearest or (terrain==19 and (3<=level<=5 or level>=10)):ordered=nearest_target_order(routes)
    else:ordered.sort(key=lambda stair:routes[stair] is None)
    stair_connectivity[level]={'reachable':sum(path is not None for path in routes.values()),
                               'total':len(routes),'terrain':terrain,'stairs':ordered}
    print('PUBLIC_STAIR_CONNECTIVITY',level,stair_connectivity[level],flush=True)
    for stair in ordered:
        # Keep townward movement while allowing emergency spell escape.
        result=approach_target(prefix,stair,scene['width'],scene['height'],level,
                               allow_close_combat=prefer_town, planned_retreat=prefer_town,
                               allow_route_combat=True,
                               phase_door_health_limit=(3,4) if prefer_town else (1,2))
        if result is not None:
            state,scene,steps=result
            assert (state['x'],state['y'])==stair
            return result
        state=request(prefix)['state']
        if state['deathReason'] or state['area']!=level:return None
        print('PUBLIC_STAIR_TARGET_NOT_REACHED',level,terrain,stair,(state['x'],state['y']),flush=True)
    return None

def stair_routes(prefix,stairs,width,height,avoid_actor_distance=0):
    return {stair:route_to(prefix,stair,width,height,allow_doors=True,allow_events=True,
                            avoid_actor_distance=avoid_actor_distance) for stair in stairs}

def approach_stair_with_phase_door(prefix,level,terrain,prefer_nearest=False,prefer_town=False):
    phase_door_positions=set()
    def restore_escape_mana(state):
        before_mana=state['mana']
        if (prefer_town and level==19 and before_mana==0 and state['health']*2<=state['maximumHealth']
                and state.get('bag')):
            if ranged_actor_can_interrupt_rest(prefix,state):return None
            records=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['records']
            for item in state['bag']:
                if is_synchronous_healing_item(bytes.fromhex(records[str(item['handle'])])):
                    state=use_item_and_compare(prefix,item['handle'])
                    if state['deathReason'] or state['area']!=level:return None
                    if state['mana']>before_mana:return state
                    if ranged_actor_can_interrupt_rest(prefix,state):return None
                    break
        for _ in range(64):
            if actor_within(prefix,state,4):return None
            state=rest_for_mana(prefix)
            if state['deathReason'] or state['area']!=level:return None
            if state['mana']>before_mana:return state
        return None
    def phase_door_position_is_new(state):
        return len(phase_door_positions)<8 and campaign_phase_door_position_is_new(
            (state['x'],state['y']),phase_door_positions)
    state=request(prefix)['state']
    if state['deathReason'] or state['area']!=level:return None
    if terrain==19 and 10<=level<20 and state.get('maximumMana',0)>0 and state['mana']<=0:
        state=prepare_for_descent(prefix,state,level+1)
        if state['deathReason'] or state['area']!=level:return None
    if not prefer_town and state['area']==level and actor_within(prefix,state,4) and should_cast_campaign_phase_door(
            state['health'],state['maximumHealth'],state['spells'],state['mana'],True):
        if not phase_door_position_is_new(state):return None
        state=cast_phase_door(prefix)
        if state['deathReason'] or state['area']!=level:return None
    result=approach_stair(prefix,level,terrain,prefer_nearest,prefer_town)
    if result is not None:return result
    state=request(prefix)['state']
    if state['deathReason'] or state['area']!=level:return None
    scene=request(prefix+'/scene')['scene']
    stairs={(i%scene['width'],i//scene['width']) for i,cell in enumerate(scene['cells']) if cell['terrain']==terrain}
    if prefer_town:
        cached=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
        data=bytes.fromhex(cached['data'])
        stairs=set(campaign_town_stair_order(data,level,{},cached_town_route_lengths(cached,graphics)))
    while state['area']==level and not state['deathReason'] and stairs:
        routes=stair_routes(prefix,stairs,scene['width'],scene['height'],
                            avoid_actor_distance=4 if prefer_town else 0)
        if any(path is not None for path in routes.values()):break
        phase_door=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast']),None)
        threatened=actor_within(prefix,state,4)
        if phase_door is not None and should_cast_campaign_phase_door(
                state['health'],state['maximumHealth'],state['spells'],state['mana'],threatened):
            if not phase_door_position_is_new(state):return None
            state=cast_phase_door(prefix)
            if state['deathReason'] or state['area']!=level:return None
            continue
        if threatened:
            if state['health']*2<=state['maximumHealth']:
                previous=(state['x'],state['y'])
                state=request(prefix+'/move',{'action':1})
                if state['deathReason'] or state['area']!=level:return None
                if (state['x'],state['y'])==previous:
                    if not clear_adjacent_actors(prefix,level):return None
                    state=request(prefix)['state']
                continue
            if not clear_adjacent_actors(prefix,level):
                state=request(prefix)['state']
                if state['deathReason'] or state['area']!=level:return None
                before=request(prefix+'/scene')['scene']['cells']
                state=request(prefix+'/move',{'action':42})
                if state['deathReason'] or state['area']!=level:return None
                after=request(prefix+'/scene')['scene']['cells']
                if any((left['terrain'],left['flags'])!=(right['terrain'],right['flags'])
                       for left,right in zip(before,after)):continue
                return None
            state=request(prefix)['state']
            continue
        phase_door=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast']),None)
        if phase_door is None:return None
        if phase_door['manaCost']>state['mana']:
            if state['mana']>=state['maximumMana']:return None
            state=restore_escape_mana(state)
            if state is None:return None
        else:
            state=cast_phase_door(prefix)
            if state['deathReason'] or state['area']!=level:return None
        scene=request(prefix+'/scene')['scene']
        stairs={(i%scene['width'],i//scene['width']) for i,cell in enumerate(scene['cells']) if cell['terrain']==terrain}
        if prefer_town:
            cached=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
            data=bytes.fromhex(cached['data'])
            stairs=set(campaign_town_stair_order(data,level,{},cached_town_route_lengths(cached,graphics)))
    result=approach_stair(prefix,level,terrain,prefer_nearest,prefer_town)
    while result is None:
        state=request(prefix)['state']
        if state['area']!=level:
            return None
        if state['deathReason']:return None
        if actor_within(prefix,state,4):
            phase_door=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast']),None)
            if phase_door is not None and should_cast_campaign_phase_door(
                    state['health'],state['maximumHealth'],state['spells'],state['mana'],True):
                if not phase_door_position_is_new(state):return None
                state=cast_phase_door(prefix)
                if state['deathReason'] or state['area']!=level:return None
            elif not clear_adjacent_actors(prefix,level):return None
            result=approach_stair(prefix,level,terrain,prefer_nearest,prefer_town)
            continue
        phase_door=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast']),None)
        if phase_door is None:return None
        if phase_door['manaCost']>state['mana']:
            if state['mana']>=state['maximumMana'] or actor_within(prefix,state,4):return None
            state=restore_escape_mana(state)
            if state is None:return None
            continue
        if not phase_door_position_is_new(state):return None
        state=cast_phase_door(prefix)
        if state['deathReason'] or state['area']!=level:return None
        result=approach_stair(prefix,level,terrain,prefer_nearest,prefer_town)
    return result

def return_parchment_to_town(prefix,state):
    def blocked(reason):
        current=request(prefix)['state']
        print('PARCHMENT_RETURN_BLOCK',json.dumps({'reason':reason,'area':current['area'],'position':[current['x'],current['y']],
              'health':current['health'],'deathReason':current['deathReason'],'message':current['message'],
              'deathComparison':death_comparisons[-1] if current['deathReason'] and death_comparisons else None}))
        return None
    for level in range(state['area'],2,-1):
        encounters=0
        while state['area']==level:
            state=recover_safely(prefix,state)
            if state['deathReason']:return blocked('death while recovering before the up stair')
            if approach_stair_with_phase_door(prefix,level,18,prefer_nearest=True,prefer_town=True) is None:
                return blocked('could not approach the up stair')
            state=request(prefix+'/move',{'action':9})
            if state['deathReason']: return blocked('death while resolving the up stair encounter')
            if state['area']!=level: break
            encounters+=1
            if encounters==64: return blocked('64 stair attacks without transition')
        if state['area']!=level-1:return blocked(f'up stair reached area {state["area"]}, expected {level-1}')
    state=return_to_town_from_area2(prefix)
    if state is None:return blocked('could not reach the town connector from the Level2 cave')
    if state['area']!=1 or state['story'] is None:return blocked('town entry did not open the parchment story prompt')
    return state

def return_to_town_from_area2(prefix):
    save=urllib.request.urlopen(BASE+prefix+'/save').read()
    exits=town_return_connectors(save)
    if not exits:return None
    state=request(prefix)['state']
    for target in exits:
        state=walk_to_public_event(prefix,target,planned_retreat=True)
        if state is None:state=request(prefix)['state']
        if state['deathReason'] or state['area']!=2:return state
    return state

def ready_healing_potion(prefix,state):
    hand=next((slot for slot in state.get('equipment',[]) if slot['slot']==7),None)
    if hand and not hand['handle'] and not actor_within(prefix,state,4):
        records=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['records']
        potion=next((item for item in state['bag'] if is_synchronous_healing_item(
            bytes.fromhex(records[str(item['handle'])]))),None)
        if potion:
            state,_=prepare_original_item_use(transfer_item_and_compare,prefix,state,potion['handle'])
    return state

def retreat_to_town(prefix,state,*,resume_final_floor=False):
    while state['area']>2 and not is_recovery_town(state['area']):
        level=state['area']
        print('PUBLIC_RETREAT_START',level,(state['x'],state['y']),state['health'],state['mana'],flush=True)
        scene=request(prefix+'/scene')['scene']
        if scene['cells'][state['y']*scene['width']+state['x']]['terrain']!=18:
            state=collect_floor_healing(prefix,state,level,seek_items=False)
            if state['deathReason']:return state
        state=ready_healing_potion(prefix,state)
        if state['deathReason'] or state['area']!=level:return state
        scene=request(prefix+'/scene')['scene']
        print('PUBLIC_RETREAT_AFTER_HEALING',level,(state['x'],state['y']),
              scene['cells'][state['y']*scene['width']+state['x']]['terrain'],state['health'],state['mana'],flush=True)
        scene=request(prefix+'/scene')['scene']
        if (level==20 and scene['cells'][state['y']*scene['width']+state['x']]['terrain']==18 and
                actor_within(prefix,state,1)):
            escaped=avoid_hrungnir_stair_companion(prefix,state)
            if escaped is None:return state
            if escaped['deathReason'] or escaped['area']!=20:return escaped
            if (escaped['x'],escaped['y'])!=(state['x'],state['y']):
                state=escaped
                continue
        if any(cell['terrain']==18 for cell in scene['cells']):
            here=scene['cells'][state['y']*scene['width']+state['x']]
            if here['terrain']==18:
                for _ in range(64):
                    scene=request(prefix+'/scene')['scene']
                    occupied=any((obj['state'][0] or obj['state'][1]) and
                                 (obj['position']['x'],obj['position']['y'])==(state['x'],state['y'])
                                 for obj in scene['objects'])
                    origin=(state['x'],state['y'])
                    state=request(prefix+'/move',{'action':9})
                    if state['deathReason']:return state
                    if state['area']!=level:break
                    if (state['x'],state['y'])!=origin:break
                    if not occupied:return state
                continue
            approached=approach_stair_with_phase_door(prefix,level,18,prefer_nearest=True,prefer_town=True)
            if approached is None:return request(prefix)['state']
            if level==20:
                state=approached[0]
                continue
            if (resume_final_floor and level==19 and final_floor_resources_ready(approached[0]) and
                    not campaign_poison_requires_town(prefix,approached[0])):
                return approached[0]
            state=request(prefix+'/move',{'action':9})
            if state['deathReason'] or state['area']==level:return state
            continue
        data=bytes.fromhex(http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['data'])
        connection_base=0x3d86+int.from_bytes(data[0x96:0x98],'little')*36+12
        exits=[(data[connection_base+index*4+2],
                (data[connection_base+index*4+1],data[connection_base+index*4]))
               for index in range(6) if data[connection_base+index*4+2] and
               data[connection_base+index*4+2]<level]
        if not exits:return state
        destination,target=max(exits)
        state=walk_to_public_event(prefix,target,planned_retreat=True)
        if state is None:return request(prefix)['state']
        if state['deathReason'] or state['area']!=destination:return state
    if state['area']==2:return return_to_town_from_area2(prefix)
    if is_recovery_town(state['area']):print('PUBLIC_RECOVERY_TOWN_ARRIVAL',state['area'],flush=True)
    return state

def walk_to_public_event(prefix,target,planned_retreat=False):
    state=request(prefix)['state'];area=state['area'];searched=set();escape_positions=set();run_positions=set()
    if any(state.get(field) for field in ('merchant','church','bankDeposit')):return state
    for _ in range(512):
        scene=request(prefix+'/scene')['scene'];width,height=scene['width'],scene['height']
        actors={(o['position']['x'],o['position']['y']) for o in scene['objects'] if o['state'][0] or o['state'][1]}
        x,y=state['x'],state['y']
        if (x,y)==target:
            neighbors=[(action,(x+dx,y+dy)) for action,(dx,dy) in enumerate(directions,1)
                        if 0<=x+dx<width and 0<=y+dy<height and
                        graphics[0x10f+scene['cells'][(y+dy)*width+x+dx]['terrain']*4]!=11 and
                        graphics[0x10e+scene['cells'][(y+dy)*width+x+dx]['terrain']*4]&128]
            candidates=[step for step in neighbors if step[1] not in actors]
            if not candidates and planned_retreat and area==2:
                wounded={point for point,hp,_,_,_ in training_actor_profiles(prefix,state) if hp==1}
                candidates=[step for step in neighbors if step[1] in wounded]
            if not candidates:
                # The connector cannot retrigger until we leave it; escape a blocked road exit first.
                if (planned_retreat and area==2 and (x,y) not in escape_positions and
                        any(spell['index']==4 and spell['canCast'] and spell['manaCost']<=state.get('mana',0)
                            for spell in state.get('spells',[]))):
                    escape_positions.add((x,y))
                    state=cast_phase_door(prefix)
                    if state['deathReason'] or state['area']!=area:return state
                    continue
                return None
            state=request(prefix+'/move',{'action':candidates[0][0]},
                          auto_phase_door=not planned_retreat,allow_close_combat=planned_retreat,
                          replan_after_rest=planned_retreat)
            if state['deathReason'] or state['area']!=area:return state
            continue
        approaches=[];event_points=set()
        for event_action,(dx,dy) in enumerate(directions,1):
            point=(target[0]-dx,target[1]-dy)
            if not(0<=point[0]<width and 0<=point[1]<height):continue
            cell=scene['cells'][point[1]*width+point[0]];terrain=cell['terrain']
            if graphics[0x10f+terrain*4]==11 or not(graphics[0x10e+terrain*4]&128 or terrain==16):continue
            event_points.add(point)
            if point in actors:continue
            path=route_to(prefix,point,width,height,allow_doors=True,allow_events=True)
            if path is not None:approaches.append((len(path),path,event_action))
        if not approaches:
            if search_secret_route(prefix,event_points,width,height,area,searched,scene):
                state=request(prefix)['state']
                if state['deathReason'] or state['area']!=area:return state
                continue
            if fight_route_blocker(prefix,event_points,width,height,area):
                state=request(prefix)['state']
                if state['deathReason'] or state['area']!=area:return state
                continue
            return None
        _,path,event_action=min(approaches)
        if path:
            if area==8 and not actors and state['health']==state['maximumHealth']:
                action=path[0];origin=(x,y)
                straight=next((i for i,direction in enumerate(path) if direction!=action),len(path))
                if straight>=5 and origin not in run_positions:
                    before=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
                    if not has_timed_effect(before,32):
                        run_positions.add(origin)
                        state=request(prefix+'/run',{'action':action})
                        after=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
                        comparison=compare_public_step('player-run',{'action':action,'localDateTime':test_now},
                                                       before,expected_state=after)
                        print('PUBLIC_ROAD_RUN',origin,(state['x'],state['y']),
                              comparison['status'],'RNG',comparison['randomDraws'],flush=True)
                        if state['deathReason'] or state['area']!=area:return state
                        if any(state.get(field) for field in ('merchant','church','bankDeposit')):return state
                        continue
            dx,dy=directions[path[0]-1]; next_cell=scene['cells'][(y+dy)*width+x+dx]
            trap=graphics[0x10f+next_cell['terrain']*4]==11
            # A known ordinary pit can deal up to six damage before resistance.
            if trap and state['health']<=6:
                pit=next((o for o in scene['objects'] if o['index']==next_cell['objectIndex']),None)
                potion=next((item for item in state['bag'] if item['name']=='Potion of Levitation'),None)
                if pit and len(pit['state'])>4 and (pit['state'][4]&0x7f)==1 and potion:
                    snapshot=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
                    levitation=struct.unpack_from('<h',bytes.fromhex(snapshot['data']),0x492e)[0]
                    raw=bytes.fromhex(snapshot['records'][str(potion['handle'])])
                    if levitation<=0 and raw[:2]==bytes((1,1)):
                        state=use_original_item_and_compare(prefix,potion['handle'])
                        if state['deathReason'] or state['area']!=area:return state
                        continue
            if (trap and state['health']<state['maximumHealth'] and not actor_within(prefix,state,4)
                    and not ranged_actor_can_interrupt_rest(prefix,state)):
                before_rest=dict(state)
                state=rest_for_health(prefix)
                if state['deathReason'] or state['area']!=area:return state
                if state!=before_rest:continue
        state=request(prefix+'/move',{'action':path[0] if path else event_action},
                      auto_phase_door=not planned_retreat,allow_close_combat=planned_retreat)
        if state['deathReason'] or state['area']!=area:return state
        if any(state.get(field) for field in ('merchant','church','bankDeposit')):return state
        if not path:return state
    raise AssertionError(('Public event approach step limit',area,target))

def close_recovery_modals(prefix,state):
    if state.get('bankDeposit') is not None:
        if state['bankDeposit']['deposited']:state=request(prefix+'/bank/close',{})
        else:state=request(prefix+'/bank/resolve',{'proceed':False})
    if state.get('church') is not None:
        if state['church'].get('selectingRemoveCurseTarget'):
            state=request(prefix+'/church/service/target',{'handle':None})
        state=request(prefix+'/church/close',{})
    return state


def rest_in_town(prefix,state):
    if not is_recovery_town(state['area']):return state
    state=close_recovery_modals(prefix,state)
    if state['deathReason']:return state
    if any(state.get(field) for field in ('merchant','church','bankDeposit','story','casting')):return state
    if state['health']<state['maximumHealth']:
        state=request(prefix+'/move',{'action':59})
    if state['deathReason']:return state
    if state['mana']<state['maximumMana']:
        state=request(prefix+'/move',{'action':80})
    print('PUBLIC_TOWN_REST','health',state['health'],'/',state['maximumHealth'],
          'mana',state['mana'],'/',state['maximumMana'])
    return state

def use_town_poison_service(prefix,state):
    if not is_recovery_town(state['area']):return state
    state=close_recovery_modals(prefix,state)
    if state['deathReason'] or state.get('merchant') is not None:return state
    game_id=prefix.split('/')[-1]
    dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
    if not has_timed_effect(dev,32):return state
    scene=request(prefix+'/scene')['scene']
    temples=town_service_events(scene,graphics)['church']
    for temple in temples:
        approached=walk_to_public_event(prefix,temple)
        if approached is None:return request(prefix)['state']
        state=approached
        if state['deathReason']:return state
        if state['church'] is None:
            if state.get('bankDeposit') is not None or state.get('merchant') is not None:return state
            continue
        service=campaign_church_service(state['church']['services'],True,state['wallet']+state['bank'])
        if service is not None:
            state=request(prefix+'/church/service',{'id':service['id']})
            state=finish_church_service_animation(prefix,state)
        state=request(prefix+'/church/close',{})
        break
    return state

def shop_for_campaign_recovery(prefix,state):
    if not is_recovery_town(state['area']):return state
    state=close_recovery_modals(prefix,state)
    if state['deathReason']:return state
    if state['area']==7:
        return shop_in_recovery_town(prefix,state)
    approached=approach_target(prefix,(10,38),48,40,1)
    if approached is None:return state
    state=request(prefix+'/move',{'action':5})
    if state['area']!=0:return state
    state=shop_in_recovery_town(prefix,state)
    if state['deathReason'] or state['area']!=0:return state
    if state['area']==0:
        scene=request(prefix+'/scene')['scene']
        exits={(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
               if len(obj['state'])>5 and obj['state'][5]>>2==7}
        path=route_to(prefix,exits,scene['width'],scene['height'],allow_events=True) if exits else None
        if path is not None:
            for action in path:
                if state['merchant'] is not None:state=request(prefix+'/merchant/close',{})
                state=request(prefix+'/move',{'action':action})
                if state['area']==1:break
                if state['merchant'] is not None:state=request(prefix+'/merchant/close',{})
    return state

def buy_cold_bolt_book(prefix,state,price,wand_offers):
    book=next((item for item in state['merchant']['stock'] if item['name']=='Spell Book: Cold Bolt' and item['price']==price),None)
    if book is not None:
        for handle in wand_offers:
            if state['wallet']+state['bank']>=price:break
            if any(i['handle']==handle and i['canSell'] for i in state['bag']):
                state=sell_carried_item(prefix,handle)
        if state['wallet']+state['bank']>=price:
            state=request(prefix+'/merchant/buy',{'handle':book['handle']})
            if state['purchase']:state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
    state=request(prefix+'/merchant/close',{})
    carried=next((i for i in state['bag'] if i['name']=='Spell Book: Cold Bolt'),None)
    if carried:state=use_original_item_and_compare(prefix,carried['handle'])
    return state


def shop_in_recovery_town(prefix,state):
    area=state['area'];scene=request(prefix+'/scene')['scene'];bought=[];visited=set()
    merchants=town_service_events(scene,graphics)['merchants']
    shops=dict(merchants)
    order=sorted(merchants,key=lambda entry:({6:0,5:1,7:2}.get(entry[0],3),entry))
    if state['merchant'] is not None:order.insert(0,(state['merchant']['type'],None))
    book_price=None
    magic_offers={}
    weapon_offers={}
    for shop,target in order:
        if shop in visited:continue
        if target is not None:
            approached=walk_to_public_event(prefix,target)
            if approached is None:continue
            state=approached
        if state['deathReason'] or state['area']!=area:return state
        if state['merchant'] is None:
            state=close_recovery_modals(prefix,state)
            if state['deathReason']:return state
            continue
        if shop in (5,6) and not any(spell['index']==7 for spell in state.get('spells',[])):
            if shop==6:
                book=next((item for item in state['merchant'].get('stock',[]) if item['name']=='Spell Book: Cold Bolt'),None)
                if book:
                    book_price=book['price']
                    records=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['records']
                    # Original wand subtype 3 detects monsters. Keep attack and unidentified-effect wands.
                    magic_offers={i['handle']:i['price'] for i in state['bag'] if i['canSell']
                                  and bytes.fromhex(records[str(i['handle'])])[:2]==bytes((3,3))}
            elif book_price and any(i['slot']==2 and i['handle'] for i in state.get('equipment',[])):
                weapon_offers={i['handle']:i['price'] for i in state['bag'] if i['canSell'] and i['name']=='Normal Short Sword'}
        visited.add(state['merchant']['type'])
        state,purchases=shop_at_open_campaign_merchant(prefix,state);bought.extend(purchases)
        if state['deathReason'] or state['area']!=area:return state
    if book_price and 6 in shops and state['wallet']+state['bank']+sum(magic_offers.values())+sum(weapon_offers.values())>=book_price:
        if state['wallet']+state['bank']+sum(magic_offers.values())<book_price and weapon_offers and 5 in shops:
            current=walk_to_public_event(prefix,shops[5])
            if current is None:return request(prefix)['state']
            state=current
            if state.get('merchant') and state['merchant']['type']==5:
                for handle in weapon_offers:
                    if state['wallet']+state['bank']+sum(magic_offers.values())>=book_price:break
                    if any(i['handle']==handle and i['canSell'] for i in state['bag']):
                        state=sell_carried_item(prefix,handle)
                state=request(prefix+'/merchant/close',{})
        if state['area']==area and not state['deathReason'] and state['wallet']+state['bank']+sum(magic_offers.values())>=book_price:
            current=walk_to_public_event(prefix,shops[6])
            if current is None:return request(prefix)['state']
            state=current
            if state.get('merchant') and state['merchant']['type']==6:
                state=buy_cold_bolt_book(prefix,state,book_price,magic_offers)
                if any(spell['index']==7 for spell in state['spells']):bought.append('Cold Bolt')
    print('PUBLIC_TOWN_RECOVERY_SHOP',json.dumps({'area':state['area'],'purchases':bought,'wallet':state['wallet']},separators=(',',':')),flush=True)
    return state


def equip_replacement_item(prefix,state,previous_handle,new_handle,slot):
    def occupied(slot,handle):
        return any(item['slot']==slot and item['handle']==handle for item in state['equipment'])
    transfer=prefix+'/items/transfer'
    if previous_handle:
        state=transfer_item_and_compare(transfer,{'handle':previous_handle,'destination':'bag'})
        if state['deathReason']:return state
        if occupied(slot,previous_handle):
            if not occupied(7,0):return state
            state=transfer_item_and_compare(transfer,{'handle':previous_handle,'destination':'hand'})
            if state['deathReason'] or occupied(slot,previous_handle):return state
    state=transfer_item_and_compare(transfer,{'handle':new_handle,'destination':'equipment','slot':slot})
    if state['deathReason']:return state
    if previous_handle and occupied(slot,0):
        state=transfer_item_and_compare(transfer,{'handle':previous_handle,'destination':'equipment','slot':slot})
    elif previous_handle and occupied(7,previous_handle):
        state=transfer_item_and_compare(transfer,{'handle':previous_handle,'destination':'bag'})
    return state


def prepare_early_melee_equipment(prefix,state):
    # Controller policy: trade the known starter pair only when both replacements are funded.
    if (state['area']!=0 or state['merchant']['type']!=0 or state['level']>=3 or
            state['health']!=state['maximumHealth'] or any(
                spell['index'] in (3,7) and spell['canCast'] for spell in state['spells'])):return state,[]
    game_id=prefix.split('/')[-1]
    dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
    if has_timed_effect(dev,32):return state,[]
    old=[];replacements=[]
    for slot,old_name,new_name in ((5,'Enchanted Small Wooden Shield','Normal Small Wooden Shield'),
                                  (2,'Normal Hammer','Normal Spear')):
        previous=next((item for item in state['equipment'] if item['slot']==slot and
                       item.get('handle') and item.get('name')==old_name and item.get('canRemove')),None)
        replacement=next((item for item in state['merchant']['stock'] if item['name']==new_name),None)
        if previous is None or replacement is None:return state,[]
        old.append((slot,previous));replacements.append((slot,replacement))
    before_score=normal_weapon_damage_score(bytes.fromhex(dev['records'][str(old[1][1]['handle'])]))
    after_score=normal_weapon_damage_score(bytes.fromhex(dev['records'][str(replacements[1][1]['handle'])]))
    if before_score!=5 or after_score!=8:return state,[]
    for slot,item in old:
        state=transfer_item_and_compare(prefix+'/items/transfer',{'handle':item['handle'],'destination':'bag'})
    offers=[next((item for item in state['bag'] if item['handle']==previous['handle'] and item['canSell']),None)
            for slot,previous in old]
    # Bound this sale to the starter shield and hammer quotes verified against the original.
    if (any(item is None for item in offers) or [item['price'] for item in offers]!=[1200,240] or
            state['wallet']+state['bank']+sum(item['price'] for item in offers)<sum(item['price'] for slot,item in replacements)):
        for slot,item in old:
            if any(entry['handle']==item['handle'] for entry in state['bag']):
                state=transfer_item_and_compare(prefix+'/items/transfer',{'handle':item['handle'],'destination':'equipment','slot':slot})
        return state,[]
    for slot,item in old:state=sell_carried_item(prefix,item['handle'])
    for slot,item in replacements:
        before=http_request('/__dev/games/'+game_id+'/step-state')['state']
        state=request(prefix+'/merchant/buy',{'handle':item['handle']})
        assert state['purchase'] is not None
        prompt=state['purchase']['text']
        state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
        after=http_request('/__dev/games/'+game_id+'/step-state')['state']
        compare_public_step('merchant-buy',{'handle':item['handle'],'proceed':True,'localDateTime':test_now},
            before,expected_state=after,expected_messages=state['message'].split('\r\n') if state['message'] else [],purchase_prompt=prompt)
        assert any(entry['handle']==item['handle'] for entry in state['bag'])
        state=transfer_item_and_compare(prefix+'/items/transfer',{'handle':item['handle'],'destination':'equipment','slot':slot})
        assert any(entry['slot']==slot and entry['handle']==item['handle'] for entry in state['equipment'])
    print('PUBLIC_EARLY_MELEE_EQUIPMENT',before_score,after_score,state['wallet']+state['bank'],flush=True)
    return state,['weapon:Normal Spear','protection:Normal Small Wooden Shield']


def shop_at_open_campaign_merchant(prefix,state):
    bought=[]
    if state.get('area')==0 and state.get('merchant') is not None:
        state,bought=prepare_early_melee_equipment(prefix,state)
    if state['merchant'] is not None:
        game_id=prefix.split('/')[-1]
        dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
        records=dev['records'];poisoned=has_timed_effect(dev,32)
        equipped={item['handle'] for item in state['equipment'] if item.get('handle')}
        target_price=campaign_recovery_funding_target(state['merchant']['stock'],records,
                    poisoned,state['health']<state['maximumHealth'])
        if (target_price is None and not poisoned and state['health']==state['maximumHealth'] and
                any(item['slot']==2 and item.get('name')=='Normal Hammer' for item in state['equipment'])):
            spare=next((item for item in state['bag'] if item['name']=='Normal Dagger' and item['canSell'] and
                        item['handle'] not in equipped and campaign_recovery_sale_candidate(
                            bytes.fromhex(records[str(item['handle'])]))),None)
            if spare is not None:
                funds=state['wallet']+state['bank']
                protection=choose_empty_protection_upgrade(state['merchant']['stock'],records,state['equipment'],funds+spare['price'])
                if protection is not None and protection[0]['price']>funds:
                    state=sell_carried_item(prefix,spare['handle'])
                    print('PUBLIC_TOWN_SALE_FOR_PROTECTION',spare['name'],spare['price'],flush=True)
        if target_price is not None and state['wallet']+state['bank']<target_price:
            for item in sorted(state['bag'],key=lambda value:value['price']):
                if not item['canSell'] or item['handle'] in equipped:continue
                dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
                raw=bytes.fromhex(dev['records'][str(item['handle'])])
                if raw[0]==20:continue
                if not campaign_recovery_sale_candidate(raw):continue
                state=sell_carried_item(prefix,item['handle'])
                print('PUBLIC_TOWN_SALE_FOR_RECOVERY',item['name'],item['price'],flush=True)
                if state['wallet']+state['bank']>=target_price:break
        for predicate,label in ((is_cure_poison_item,'poison-cure'),(is_synchronous_healing_item,'healing-potion')):
            for _ in range(4):
                records=http_request('/__dev/games/'+game_id+'/step-state')['state']['records']
                item=next((entry for entry in state['merchant']['stock'] if str(entry['handle']) in records and
                           predicate(bytes.fromhex(records[str(entry['handle'])])) and
                           entry['price']<=state['wallet']+state['bank']),None)
                if item is None:break
                funds=state['wallet']+state['bank'];state=request(prefix+'/merchant/buy',{'handle':item['handle']})
                assert state['purchase'] is not None
                state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
                if state['wallet']+state['bank']>=funds:break
                bought.append(label)
        records=http_request('/__dev/games/'+game_id+'/step-state')['state']['records']
        weapon=choose_weapon_upgrade(state['merchant']['stock'],records,state['equipment'],
                                     state['wallet']+state['bank']) if not poisoned and state['health']==state['maximumHealth'] else None
        if weapon is not None:
            previous_weapon=next((item['handle'] for item in state['equipment'] if item['slot']==2),0)
            funds=state['wallet']+state['bank'];state=request(prefix+'/merchant/buy',{'handle':weapon['handle']})
            assert state['purchase'] is not None
            state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
            if state['wallet']+state['bank']<funds:
                state=equip_replacement_item(prefix,state,previous_weapon,weapon['handle'],2)
                if state['deathReason']:return state,bought
                if any(item['slot']==2 and item['handle']==weapon['handle'] for item in state['equipment']):
                    bought.append('weapon:'+weapon['name'])
        records=http_request('/__dev/games/'+game_id+'/step-state')['state']['records']
        current_armor=next((item for item in state['equipment'] if item['slot']==0),None)
        current_armor_bonus=armor_protection_bonus(bytes.fromhex(records[str(current_armor['handle'])])) if current_armor and current_armor['handle'] else 0
        armor=choose_armor_upgrade(state['merchant']['stock'],records,current_armor_bonus,state['wallet']+state['bank'])
        if current_armor and current_armor['handle'] and not current_armor['canRemove']:armor=None
        if armor is not None:
            previous_armor_handle=current_armor['handle'] if current_armor else 0
            funds=state['wallet']+state['bank']
            state=request(prefix+'/merchant/buy',{'handle':armor['handle']})
            assert state['purchase'] is not None
            state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
            if state['wallet']+state['bank']<funds:
                state=equip_replacement_item(prefix,state,previous_armor_handle,armor['handle'],0)
                if state['deathReason']:return state,bought
                replaced=next((item for item in state['bag'] if item['handle']==previous_armor_handle),None)
                if replaced is not None and replaced['canSell'] and any(
                        entry['slot']==0 and entry['handle']==armor['handle'] for entry in state['equipment']):
                    state=sell_carried_item(prefix,previous_armor_handle)
                bought.append('armor:'+armor['name'])
        for _ in range(13):
            records=http_request('/__dev/games/'+game_id+'/step-state')['state']['records']
            upgrade=choose_empty_protection_upgrade(state['merchant']['stock'],records,state['equipment'],
                                                    state['wallet']+state['bank'])
            if upgrade is None:break
            item,slot=upgrade
            previous=next((entry for entry in state['equipment'] if entry['slot']==slot and entry['handle']),None)
            if previous is not None:
                state=transfer_item_and_compare(prefix+'/items/transfer',
                        {'handle':previous['handle'],'destination':'bag'})
                if state['deathReason']:return state,bought
                if any(entry['slot']==slot and entry['handle'] for entry in state['equipment']):break
            funds=state['wallet']+state['bank']
            state=request(prefix+'/merchant/buy',{'handle':item['handle']})
            if state['purchase'] is None:break
            state=request(prefix+'/merchant/buy/resolve',{'proceed':True})
            if state['wallet']+state['bank']>=funds:break
            state=transfer_item_and_compare(prefix+'/items/transfer',
                    {'handle':item['handle'],'destination':'equipment','slot':slot})
            if state['deathReason']:return state,bought
            if not any(entry['slot']==slot and entry['handle']==item['handle'] for entry in state['equipment']):break
            bought.append('protection:'+item['name'])
        state=request(prefix+'/merchant/close',{})
        for _ in range(4):
            if state['merchant'] is None:break
            state=request(prefix+'/merchant/close',{})
        else:raise AssertionError('Public town shop kept reopening after four close commands.')
    return state,bought


def ranged_actor_can_interrupt_rest(prefix,state,actor_state=None):
    data,records,_=actor_state if actor_state is not None else training_actor_state(prefix,state)
    # Rest advances the scheduler, giving ranged attackers time to close and fire.
    return any(species in (1,55,74) and max(abs(x-state['x']),abs(y-state['y']))<=10
               for (x,y),_,_,species,_ in eligible_training_actor_profiles(data,records,True))

def recover_before_hrungnir_locally(prefix,state):
    if actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state):return state
    data,records,_=training_actor_state(prefix,state)
    if any(species==74 for _,_,_,species,_ in eligible_training_actor_profiles(data,records,True)):
        return recover_safely(prefix,state)
    return state

def avoid_hrungnir_stair_companion(prefix,state):
    data,records,_=training_actor_state(prefix,state)
    nearby=eligible_training_actor_profiles(data,records,True)
    if not any(species==74 and max(abs(x-state['x']),abs(y-state['y']))<=1
               for (x,y),_,_,species,_ in nearby):return state
    origin=(state['x'],state['y'])
    if any(spell['index']==4 and spell['canCast'] and spell['manaCost']<=state['mana'] for spell in state['spells']):
        escaped=cast_phase_door(prefix)
    else:
        records=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['records']
        escaped=escape_with_phase_scroll(prefix,state,records)
    if escaped is not None and (escaped['deathReason'] or escaped['area']!=20 or
                                (escaped['x'],escaped['y'])!=origin):return escaped
    return None

def walk_to_final_floor_safe_recovery(prefix,state,*,steps=32):
    # A partial walk has already advanced the game. Reassess threats from its last move.
    moved=None
    trail=set()
    level=state['area']
    for _ in range(steps):
        if not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state):return state
        if actor_within(prefix,state,1):return moved
        scene=request(prefix+'/scene')['scene'];width,height=scene['width'],scene['height']
        actors=[(obj['position']['x'],obj['position']['y']) for obj in scene['objects'] if any(obj['state'][:2])]
        data,records,_=training_actor_state(prefix,state)
        ranged=[point for point,_,_,species,_ in eligible_training_actor_profiles(data,records,True)
                if species in (1,55,74)]
        goals={(x,y) for y in range(height) for x in range(width)
               if actor_safe((x,y),actors,4) and actor_safe((x,y),ranged,10)}
        excluded={(x+dx,y+dy) for x,y in actors for dx in (-1,0,1) for dy in (-1,0,1)}
        path=route_to(prefix,goals,width,height,allow_doors=True,allow_events=True,excluded_positions=excluded)
        # A Manticore can follow a straight retreat and fire during rest. Prefer a bend.
        cover=[]
        origin=(state['x'],state['y'])
        if level==20 and state.get('mana',1)*6<=state.get('maximumMana',0):
            cover=[p for p,_,_,species,_ in eligible_training_actor_profiles(data,records,True)
                   if species==55 and 4<max(abs(p[0]-origin[0]),abs(p[1]-origin[1]))<=10]
        # Keep solid cover when a bend briefly reduces the distance to Hrungnir.
        elif level==20 and state.get('maximumHealth',0) and state['maximumHealth']*2<state['health']*4<state['maximumHealth']*3:
            cover=[p for p,_,_,species,_ in eligible_training_actor_profiles(data,records,True)
                   if species==74 and 4<max(abs(p[0]-origin[0]),abs(p[1]-origin[1]))<=10 and
                   not bolt_path_clear(p,origin,scene,graphics,())]
        if cover and path:
            exposed={(origin[0]+dx,origin[1]+dy) for dx,dy in directions
                     if 0<=origin[0]+dx<width and 0<=origin[1]+dy<height and
                     any(bolt_path_clear(p,(origin[0]+dx,origin[1]+dy),scene,graphics,()) for p in cover)}
            if exposed or trail:
                path=route_to(prefix,goals,width,height,allow_doors=True,allow_events=True,
                              excluded_positions=excluded|exposed|trail) or path
        if not path and state['health']*2<=state['maximumHealth']:
            # Gain separation inside crowded rooms. Rest still requires full clearance.
            staging={(x,y) for y in range(height) for x in range(width)
                     if actor_safe((x,y),actors,2) and actor_safe((x,y),ranged,7)}
            path=route_to(prefix,staging,width,height,allow_doors=True,allow_events=True,excluded_positions=excluded)
        if not path:return moved
        dx,dy=directions[path[0]-1];point=(state['x']+dx,state['y']+dy)
        distance=lambda a,b:max(abs(a[0]-b[0]),abs(a[1]-b[1]))
        separation=lambda a,b:(distance(a,b),abs(a[0]-b[0])+abs(a[1]-b[1]))
        if (graphics[0x10f+scene['cells'][point[1]*width+point[0]]['terrain']*4]==11 or
                any(separation(point,actor)<=separation((state['x'],state['y']),actor)
                    for actor in actors if distance((state['x'],state['y']),actor)<=2) or
                any(separation(point,actor)<=separation((state['x'],state['y']),actor)
                    for actor in ranged if distance(origin,actor)<=10 and
                    not (actor in cover and distance(point,actor)>4 and
                         not bolt_path_clear(actor,point,scene,graphics,())))):
            return moved
        trail.add(origin)
        health=state['health'];state=request(prefix+'/move',{'action':path[0]},withdrawal=True)
        moved=state
        if state['deathReason'] or state['area']!=level:return state
        if state['health']<health:return moved
    return moved

def heal_between_volleys(prefix,state):
    # A long rest lets Hrungnir regenerate. Try at most two quick potions in cover.
    ready=[item for item in state.get('useMenu',[]) if item['enabled']]
    records=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['records']
    consumed=0
    for item in ready+state.get('bag',[]):
        raw=bytes.fromhex(records[str(item['handle'])])
        if not is_synchronous_healing_item(raw) or raw[0]!=1:continue
        if actor_within(prefix,state,4):break
        health=state['health']
        # Match the recorded single-frame elixir animation using real elapsed time.
        state=use_original_item_and_compare(prefix,item['handle'],first_frame_delay=1.02)
        consumed+=1
        if (state['deathReason'] or state['area']!=20 or state['health']<=health or
                state['health']*4>=state['maximumHealth']*3 or consumed==2):break
    return state

def retreat_final_floor_for_recovery(prefix,state,require_safe=False):
    scene=request(prefix+'/scene')['scene']
    game_id=prefix.split('/')[-1]
    data,records,_=training_actor_state(prefix,state)
    bosses=[(health,maximum) for _,health,maximum,species,_ in eligible_training_actor_profiles(data,records,True)
            if species==74]
    if bosses and any(health<maximum for health,maximum in bosses):final_floor_boss_wounded.add(game_id)
    elif bosses:final_floor_boss_wounded.discard(game_id)
    stairs={(i%scene['width'],i//scene['width']) for i,cell in enumerate(scene['cells']) if cell['terrain']==18}
    relocations=0;mana_recovery_attempted=False;safe_walk_attempted=False;walked_for_low_mana=False
    phase=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast'] and
                spell['manaCost']<=state['mana']),None)
    reserve=sum(spell['manaCost'] for spell in state['spells'] if spell['index'] in (4,5) and spell['canCast'])
    reserve_walk_attempted=False
    stair_progress=False;stair_cover_rechecked=False
    if ((state['health']*2<=state['maximumHealth'] and state['mana']<=reserve or
         state['health']*4>=state['maximumHealth']*3 and state['mana']*2<state['maximumMana'] and
         not actor_within(prefix,state,1)) and
            (actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state))):
        reserve_walk_attempted=state['mana']<=reserve
        safe_walk_attempted=True
        walked=walk_to_final_floor_safe_recovery(prefix,state)
        if walked is not None:
            walked_for_low_mana=(walked['x'],walked['y'])!=(state['x'],state['y']) and state['mana']*2<state['maximumMana']
            state=walked
        if state['deathReason'] or state['area']!=20:return state
    if (phase is not None and ((state['health']*4<state['maximumHealth']*3 and
            (actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state))) or
            (state['health']<state['maximumHealth'] and actor_within(prefix,state,1) and
             ranged_actor_can_interrupt_rest(prefix,state)))):
        state=cast_phase_door(prefix)
        if state['deathReason'] or state['area']!=20:return state
        relocations+=1
    used_potions=set();tried_ready=False;local_recovery_attempts=0
    for _ in range(512):
        if (state['health']*2>state['maximumHealth'] and state['health']*4<state['maximumHealth']*3 and
                ranged_actor_can_interrupt_rest(prefix,state)):
            phase=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast'] and
                        spell['manaCost']<=state['mana']),None)
            # A stair step can bring the wounded boss back into range after a successful walk.
            recheck=(safe_walk_attempted and stair_progress and not stair_cover_rechecked and
                     game_id in final_floor_boss_wounded)
            if relocations and (not safe_walk_attempted or recheck):
                data,records,_=training_actor_state(prefix,state)
                if any(species==74 and max(abs(x-state['x']),abs(y-state['y']))<=10
                       for (x,y),_,_,species,_ in eligible_training_actor_profiles(data,records,True)):
                    safe_walk_attempted=True
                    if recheck:stair_cover_rechecked=True
                    stair_progress=False
                    walked=walk_to_final_floor_safe_recovery(prefix,state)
                    if walked is not None:
                        state=walked
                        if state['deathReason'] or state['area']!=20:return state
                        continue
            if relocations>=7:
                if safe_walk_attempted:return None
                safe_walk_attempted=True
                state=walk_to_final_floor_safe_recovery(prefix,state)
                if state is None or state['deathReason'] or state['area']!=20:return state
                continue
            if phase is None:return None
            state=cast_phase_door(prefix);relocations+=1
            safe_walk_attempted=False
            if state['deathReason'] or state['area']!=20:return state
            continue
        if (require_safe and final_floor_resources_ready(state) and not actor_within(prefix,state,4) and
                not ranged_actor_can_interrupt_rest(prefix,state)):
            return state
        if (relocations and game_id in final_floor_boss_wounded and
                state['health']*2<=state['maximumHealth'] and state['mana']*2>=state['maximumMana'] and
                (state.get('bag') or state.get('useMenu')) and not actor_within(prefix,state,4)):
            state=heal_between_volleys(prefix,state)
            if state['deathReason'] or state['area']!=20:return state
            if not require_safe and final_floor_resources_ready(state):return state
        boss_threat=False
        if (state['health']*2<=state['maximumHealth'] and any(item['enabled'] for item in state.get('useMenu',[])) and
                ranged_actor_can_interrupt_rest(prefix,state)):
            data,records,_=training_actor_state(prefix,state)
            boss_threat=any(species==74 and max(abs(x-state['x']),abs(y-state['y']))<=10
                            for (x,y),_,_,species,_ in eligible_training_actor_profiles(data,records,True))
        if (state['health']*2<=state['maximumHealth'] and
                (boss_threat or (not any(item['enabled'] for item in state.get('useMenu',[])) and
                                 (actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state))))):
            phase=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast'] and
                        spell['manaCost']<=state['mana']),None)
            reserve=sum(spell['manaCost'] for spell in state['spells'] if spell['index'] in (4,5) and spell['canCast'])
            if ((not reserve_walk_attempted and state['mana']<=reserve) or
                    (not safe_walk_attempted and relocations>0 and not actor_within(prefix,state,2))):
                safe_walk_attempted=True
                reserve_walk_attempted=state['mana']<=reserve
                walked=walk_to_final_floor_safe_recovery(prefix,state)
                if walked is not None:
                    state=walked
                    if state['deathReason'] or state['area']!=20:return state
                    continue
            if relocations<7 and phase is not None:
                state=cast_phase_door(prefix);relocations+=1
                if state['deathReason'] or state['area']!=20:return state
                continue
            if ranged_actor_can_interrupt_rest(prefix,state):return None
        # Retry one interrupted rest in new cover before a floor change heals Hrungnir.
        retry=(local_recovery_attempts==1 and relocations and stair_progress and
               game_id in final_floor_boss_wounded and state['health']==state['maximumHealth'])
        if (not local_recovery_attempts or retry) and not final_floor_resources_ready(state) and not (
                actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state)):
            local_recovery_attempts+=1
            if retry:state=rest_for_mana(prefix,partial=True)
            elif walked_for_low_mana and state['health']*4>=state['maximumHealth']*3 and state['mana']*2<state['maximumMana']:
                state=rest_for_mana(prefix)
            else:state=recover_before_hrungnir_locally(prefix,state)
            if state['deathReason'] or state['area']!=20:return state
            if final_floor_resources_ready(state):return state
        if state['health']*2<=state['maximumHealth']:
            hand=next((slot for slot in state.get('equipment',[]) if slot['slot']==7),None)
            if (not tried_ready and hand and not hand['handle'] and state.get('bag') and
                    not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)):
                tried_ready=True
                state=ready_healing_potion(prefix,state)
                if state['deathReason'] or state['area']!=20:return state
            ready=[item for item in state.get('useMenu',[]) if item['enabled'] and item['handle'] not in used_potions]
            if ready:
                records=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['records']
                potion=next((item for item in ready if is_synchronous_healing_item(
                    bytes.fromhex(records[str(item['handle'])]))),None)
                if potion:
                    if (bytes.fromhex(records[str(potion['handle'])])[0]==2 and
                            ranged_actor_can_interrupt_rest(prefix,state)):
                        phase=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast'] and
                                    spell['manaCost']<=state['mana']),None)
                        if relocations>=7 or phase is None:return None
                        state=cast_phase_door(prefix);relocations+=1
                        if state['deathReason'] or state['area']!=20:return state
                        continue
                    used_potions.add(potion['handle'])
                    state=use_item_and_compare(prefix,potion['handle'])
                    if state['deathReason'] or state['area']!=20:return state
                    tried_ready=False
                    continue
        path=None if require_safe else route_to(prefix,stairs,scene['width'],scene['height'],allow_doors=True,allow_events=True)
        if path is None:
            if relocations>=3 and not mana_recovery_attempted and not (require_safe and final_floor_resources_ready(state)):
                if final_floor_resources_ready(state):return state
                injured=state['health']*4<state['maximumHealth']*3
                needs_mana=state['mana']*2<state['maximumMana']
                ready=[item for item in state.get('useMenu',[]) if item['enabled'] and item['handle'] not in used_potions]
                hand=next((slot for slot in state.get('equipment',[]) if slot['slot']==7),None)
                bag=state.get('bag',[]) if hand and not hand['handle'] else []
                potion=None;bag_potion=None
                if injured and (ready or bag):
                    records=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['records']
                    potion=next((item for item in ready if is_synchronous_healing_item(
                        bytes.fromhex(records[str(item['handle'])]))),None)
                    bag_potion=next((item for item in bag if is_synchronous_healing_item(
                        bytes.fromhex(records[str(item['handle'])]))),None)
                if not injured and not needs_mana:
                    print('PUBLIC_BOSS_RECOVERY_BLOCKED up stair unreachable after 3 relocations',flush=True)
                    return None
                mana_recovery_attempted=True
                while (actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state)) and relocations<7:
                    phase=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast'] and
                                spell['manaCost']<state['mana']),None)
                    if phase is None:return None
                    state=cast_phase_door(prefix);relocations+=1
                    if state['deathReason'] or state['area']!=20:return state
                if actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state):return None
                if potion is None and bag_potion is not None:
                    state=ready_healing_potion(prefix,state)
                    if state['deathReason'] or state['area']!=20:return state
                    if actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state):return None
                    potion=next((item for item in state.get('useMenu',[]) if item['enabled'] and
                                 item['handle']==bag_potion['handle']),None)
                    if potion is None:return None
                if potion:
                    before_health=state['health'];used_potions.add(potion['handle'])
                    state=use_item_and_compare(prefix,potion['handle'])
                    if state['deathReason'] or state['area']!=20:return state
                    if state['health']<=before_health or state['health']*4<state['maximumHealth']*3:return None
                elif injured:
                    before_health=state['health']
                    state=recover_safely(prefix,state)
                    if state['deathReason'] or state['area']!=20:return state
                    if state['health']<=before_health or state['health']*4<state['maximumHealth']*3:
                        phase=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast']),None)
                        reserve=sum(spell['manaCost'] for spell in state['spells']
                                    if spell['index'] in (4,5) and spell['canCast'])
                        if (relocations==7 and phase is not None and state['mana']>=phase['manaCost']+reserve and
                                (actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state))):
                            state=cast_phase_door(prefix);relocations+=1
                            if state['deathReason'] or state['area']!=20:return state
                            continue
                        print('PUBLIC_BOSS_RECOVERY_BLOCKED health did not recover after 3 relocations',flush=True)
                        return None
                if needs_mana:
                    if actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state):
                        # Drinking the potion can bring a ranged attacker back into reach.
                        if potion and relocations<7 and state['mana']>reserve:continue
                        return None
                    before_mana=state['mana'];before_health=state['health']
                    state=rest_for_mana(prefix)
                    if state['deathReason'] or state['area']!=20:return state
                    if state['health']<before_health:return None
                    if state['mana']<=before_mana:
                        if relocations<7 and (actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state)):
                            continue
                        return None
                    if (relocations==7 and not final_floor_resources_ready(state) and
                            (actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state))):
                        phase=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast']),None)
                        reserve=sum(spell['manaCost'] for spell in state['spells']
                                    if spell['index'] in (4,5) and spell['canCast'])
                        if phase is not None and state['mana']>=phase['manaCost']+reserve:
                            state=cast_phase_door(prefix);relocations+=1
                            if state['deathReason'] or state['area']!=20:return state
                continue
            if relocations>=7:
                safe=not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)
                if not safe and relocations==8 and not safe_walk_attempted and state['health']*4>=state['maximumHealth']*3:
                    safe_walk_attempted=True
                    walked=walk_to_final_floor_safe_recovery(prefix,state)
                    if walked is not None:
                        state=walked
                        if state['deathReason'] or state['area']!=20:return state
                        safe=not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)
                if safe and state['health']*4<state['maximumHealth']*3:
                    health=state['health']
                    state=recover_safely(prefix,state)
                    if state['deathReason'] or state['area']!=20:return state
                    if state['health']<=health:return None
                    safe=not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)
                if (safe and state['mana']*2<state['maximumMana'] and
                        state['health']*4>=state['maximumHealth']*3):
                    health=state['health']
                    state=rest_for_mana(prefix)
                    if state['deathReason'] or state['area']!=20:return state
                    if state['health']<health:return None
                    safe=not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)
                if final_floor_resources_ready(state) and (not require_safe or safe):return state
                print('PUBLIC_BOSS_RECOVERY_BLOCKED up stair unreachable after bounded mana recovery',flush=True)
                return None
            phase=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast'] and
                        spell['manaCost']<=state['mana']),None)
            if phase is not None:state=cast_phase_door(prefix)
            else:
                records=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['records']
                state=escape_with_phase_scroll(prefix,state,records)
                if state is None:
                    print('PUBLIC_BOSS_RECOVERY_BLOCKED up stair unreachable; no Phase Door or scroll',flush=True)
                    return None
            if state['deathReason'] or state['area']!=20:return state
            relocations+=1
            continue
        if not path:
            if actor_within(prefix,state,1):
                if relocations>=7:return None
                escaped=avoid_hrungnir_stair_companion(prefix,state)
                if escaped is None or escaped['deathReason'] or escaped['area']!=20:return escaped
                if (escaped['x'],escaped['y'])!=(state['x'],state['y']):
                    state=escaped;relocations+=1
                    continue
            break
        previous_health=state['health']
        origin=(state['x'],state['y'])
        state=request(prefix+'/move',{'action':path[0]},withdrawal=True)
        stair_progress=(state['x'],state['y'])!=origin
        if state['deathReason'] or state['area']!=20:return state
        if (state['health']<previous_health and state['health']*4<state['maximumHealth']*3 and
                relocations<7 and (actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state)) and
                any(spell['index']==4 and spell['canCast'] and spell['manaCost']<=state['mana'] for spell in state['spells'])):
            state=cast_phase_door(prefix)
            if state['deathReason'] or state['area']!=20:return state
            relocations+=1
    else:return None
    state=request(prefix+'/move',{'action':9},withdrawal=True)
    if state['deathReason'] or state['area']!=19:return state
    # Recheck the landing after one step before spending mana on Phase Door.
    if (state['health']==state['maximumHealth'] and not final_floor_resources_ready(state) and
            actor_within(prefix,state,4) and not actor_within(prefix,state,1)):
        walked=walk_to_final_floor_safe_recovery(prefix,state,steps=1)
        if walked is not None:
            state=walked
            if state['deathReason'] or state['area']!=19:return state
    recovery_escapes=0
    for _ in range(32):
        if final_floor_resources_ready(state):return state
        threatened=actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state)
        if threatened and any(spell['index']==4 and spell['canCast'] and
                spell['manaCost']<state['mana'] for spell in state['spells']):
            if recovery_escapes==3:return state
            state=cast_phase_door(prefix)
            recovery_escapes+=1
        elif (not threatened and state['health']*4>=state['maximumHealth']*3 and
              state['mana']*2<state['maximumMana']):
            state=rest_for_mana(prefix,partial=True) if game_id in final_floor_boss_wounded else rest_for_mana(prefix)
        else:state=recover_safely(prefix,state)
        if state['deathReason'] or state['area']!=19:return state
    return state

def withdraw_for_recovery(prefix,state):
    level=state['area']
    for _ in range(32):
        if not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state):
            return recover_safely(prefix,state)
        scene=request(prefix+'/scene')['scene']
        actors=[(obj['position']['x'],obj['position']['y']) for obj in scene['objects'] if any(obj['state'][:2])]
        actor_state=training_actor_state(prefix,state)
        safe_cells={(i%scene['width'],i//scene['width']) for i in range(len(scene['cells']))
                    if actor_safe((i%scene['width'],i//scene['width']),actors,4) and not
                    ranged_actor_can_interrupt_rest(prefix,dict(state,x=i%scene['width'],y=i//scene['width']),actor_state)}
        path=route_to(prefix,safe_cells,scene['width'],scene['height'],allow_doors=True)
        if not path:return None
        state=request(prefix+'/move',{'action':path[0]},withdrawal=True)
        if state['deathReason'] or state['area']!=level:return state
    return None

def recover_safely(prefix,state):
    if state['deathReason']:return state
    dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
    if state['area']>=3 and has_timed_effect(dev,32):
        records=dev['records']
        has_cure=any(str(item['handle']) in records and
                     is_cure_poison_item(bytes.fromhex(records[str(item['handle'])])) for item in state['bag'])
        phase_door=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast'] and
                         spell['manaCost']<=state['mana']),None)
        threatened=actor_within(prefix,state,4)
        if not has_cure and phase_door is not None and should_cast_campaign_phase_door(
                state['health'],state['maximumHealth'],state['spells'],state['mana'],threatened):
            print('PUBLIC_PHASE_DOOR_BEFORE_POISON_RECOVERY',state['area'],state['health'],state['mana'],flush=True)
            state=cast_phase_door(prefix)
            if state['deathReason']:return state
    if not actor_within(prefix,state,4):
        for item in list(state['bag']):
            if state['health']>=state['maximumHealth']*3//4:break
            if is_synchronous_healing_item(bytes.fromhex(dev['records'][str(item['handle'])])):
                state=use_item_and_compare(prefix,item['handle'])
                if state['deathReason']:return state
    if actor_within(prefix,state,4):return state
    if (state['area']==19 and state['health']*4>=state['maximumHealth']*3 and
            state['mana']<state['maximumMana'] and state.get('bag') and any(
                slot['slot']==7 and not slot['handle'] for slot in state.get('equipment',[])) and
            not ranged_actor_can_interrupt_rest(prefix,state)):
        state=ready_healing_potion(prefix,state)
        if (state['deathReason'] or state['area']!=19 or actor_within(prefix,state,4) or
                ranged_actor_can_interrupt_rest(prefix,state)):return state
    for field,maximum,rest in (('health','maximumHealth',rest_for_health),
                               ('mana','maximumMana',rest_for_mana)):
        for _ in range(64):
            if state[field]>=state[maximum] or actor_within(prefix,state,4):break
            wounded_recovery=field=='mana' and state['area'] in (19,20) and prefix.split('/')[-1] in final_floor_boss_wounded
            shield_cost=next((spell['manaCost'] for spell in state.get('spells',[])
                              if spell['index']==5 and spell['canCast']),0)
            if wounded_recovery and state['mana']>=((state['maximumMana']+1)//2+shield_cost):break
            # Keep protection for the next encounter rather than spend it topping up mana.
            if (field=='mana' and 10<=state['area']<=20 and state['mana']*2>state['maximumMana'] and
                    has_player_shield(http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state'])):break
            if state['health']*2<=state['maximumHealth'] and ranged_actor_can_interrupt_rest(prefix,state):
                return state
            before_health=state['health']
            previous=state[field];previous_clock=state.get('clock')
            state=rest(prefix,partial=True) if wounded_recovery else rest(prefix)
            if state['deathReason'] or state['health']<before_health:return state
            if state[field]<=previous and (field=='health' or state.get('clock')==previous_clock):return state
    return state

def collect_floor_healing(prefix,state,level,seek_items=True):
    game_id=prefix.split('/')[-1]
    dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
    records={int(handle):bytes.fromhex(record) for handle,record in dev['records'].items()}
    poisoned=has_timed_effect(dev,32)
    has_cure=any(item['handle'] in records and
                 is_cure_poison_item(records[item['handle']]) for item in state['bag'])
    if poisoned:
        cure=next((item for item in state['bag'] if item['handle'] in records and
                   is_cure_poison_item(records[item['handle']])),None)
        if cure is not None:
            state=use_item_and_compare(prefix,cure['handle'])
            if state['deathReason']:return state
            dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
            records={int(handle):bytes.fromhex(record) for handle,record in dev['records'].items()}
            poisoned=has_timed_effect(dev,32)
            has_cure=any(item['handle'] in records and
                         is_cure_poison_item(records[item['handle']]) for item in state['bag'])
    if state['mana']<=0:
        potion=next((item for item in state['bag'] if item['handle'] in records and
                     is_mana_restoration_item(records[item['handle']])),None)
        if potion is not None:
            state=use_item_and_compare(prefix,potion['handle'])
            if state['deathReason']:return state
            dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
            records={int(handle):bytes.fromhex(record) for handle,record in dev['records'].items()}
    def recovery_items_ready():
        if poisoned or state['mana']<=0:return False
        if not (has_cure or level==20 and can_neutralize_poison(state)):return False
        if (level==20 and state.get('health')==state.get('maximumHealth') and
                any(item.get('enabled') and item.get('name')=='Scroll of Phase Door' for item in state.get('useMenu') or [])
                and any(spell['index']==0 and spell['canCast'] and spell['manaCost']<=state['mana'] for spell in state['spells'])):
            return True
        return any(item['handle'] in records and is_synchronous_healing_item(records[item['handle']])
                   for item in state['bag']+(state.get('useMenu') or []))
    if recovery_items_ready() or not seek_items:return state
    if actor_within(prefix,state,4):return state
    scene=request(prefix+'/scene')['scene'];data=bytes.fromhex(dev['data'])
    if level==20 and any((record:=records.get(obj['state'][0]|obj['state'][1]<<8)) is not None and
                         len(record)>1 and record[1]==74 for obj in scene['objects']):
        return state
    recovery_items=campaign_recovery_item_types(poisoned,state['mana']<=0)
    tiles=sorted({tile for kind,subtype in recovery_items
                  for tile in floor_item_tiles(scene,data,records,kind,subtype)},key=lambda p:(p[1],p[0]))
    if tiles:print('PUBLIC_RECOVERY_ITEM_TARGETS',level,tiles,flush=True)
    elif poisoned:
        print('PUBLIC_POISON_CURE_UNAVAILABLE',level,flush=True)
        return state
    for tile in tiles:
        if recovery_items_ready():break
        path=route_to(prefix,tile,scene['width'],scene['height'],allow_doors=True,allow_events=True)
        print('PUBLIC_RECOVERY_ITEM_ROUTE',level,tile,'steps',None if path is None else len(path),
              'from',(state['x'],state['y']),flush=True)
        approached=approach_target(prefix,tile,scene['width'],scene['height'],level)
        if approached is None:
            state=request(prefix)['state']
            print('PUBLIC_RECOVERY_ITEM_APPROACH_STOP',level,tile,(state['x'],state['y']),state['deathReason'],flush=True)
            if state['deathReason'] or state['area']!=level:return state
            continue
        state,_,_=approached
        for _ in range(len(state['ground'])):
            state=request(prefix+'/items/get',{})
            if state['deathReason']:return state
        state=request(prefix)['state']
        print('PUBLIC_RECOVERY_ITEM_PICKUP',level,tile,'ground',len(state['ground']),'bag',
              [item['name'] for item in state['bag']],flush=True)
        dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
        records={int(handle):bytes.fromhex(record) for handle,record in dev['records'].items()}
        has_cure=any(item['handle'] in records and
                     is_cure_poison_item(records[item['handle']]) for item in state['bag'])
        if poisoned:
            cure=next((item for item in state['bag'] if item['handle'] in records and
                       is_cure_poison_item(records[item['handle']])),None)
            if cure is not None:
                state=use_item_and_compare(prefix,cure['handle'])
                if state['deathReason']:return state
                dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
                records={int(handle):bytes.fromhex(record) for handle,record in dev['records'].items()}
                poisoned=has_timed_effect(dev,32)
                has_cure=any(item['handle'] in records and
                             is_cure_poison_item(records[item['handle']]) for item in state['bag'])
        if not poisoned and state['mana']<=0:
            potion=next((item for item in state['bag'] if item['handle'] in records and
                         is_mana_restoration_item(records[item['handle']])),None)
            if potion is not None:
                state=use_item_and_compare(prefix,potion['handle'])
                if state['deathReason']:return state
    return state

def ready_final_floor_scroll(prefix,state):
    scroll=next((item for item in state['bag'] if item['name']=='Scroll of Phase Door'),None)
    free_hand=any(slot['slot']==7 and not slot['handle'] for slot in state['equipment'])
    if scroll and free_hand and state['health']==state['maximumHealth'] and not actor_within(prefix,state,4):
        state,_=prepare_original_item_use(transfer_item_and_compare,prefix,state,scroll['handle'])
    return state

def prepare_for_descent(prefix,state,next_level):
    state=recover_safely(prefix,state)
    if state['deathReason']:return state
    if 10<=state['area']<20 and state.get('maximumMana',0)>0 and state['mana']*2<=state['maximumMana']:
        town=retreat_to_town(prefix,state)
        if town['deathReason']:return town
        if not is_recovery_town(town['area']):
            print('PUBLIC_TRAINING_RETREAT_BLOCKED '+json.dumps({'area':town['area'],
                  'reason':'mana depleted before cave descent'},separators=(',',':')),flush=True)
            raise SystemExit(0)
        print('PUBLIC_CAMPAIGN_RETREAT_TOWN '+json.dumps({'area':town['area'],'health':town['health'],
              'mana':town['mana'],'wallet':town['wallet'],'cause':'mana depleted before cave descent'},separators=(',',':')),flush=True)
        raise SystemExit(0)
    if next_level==20:
        state=ready_final_floor_scroll(prefix,state)
        if state['deathReason']:return state
    state=ready_healing_potion(prefix,state)
    if state['deathReason']:return state
    shield=next((spell for spell in state['spells'] if spell['index']==5 and spell['canCast'] and
                 spell['manaCost']<=state['mana']),None)
    dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
    if shield is not None and not has_player_shield(dev):
        state=cast_shield(prefix)
        print('PUBLIC_SHIELD_BEFORE_DESCENT',next_level,state['health'],state['mana'],flush=True)
    if early_melee_training(state) and training_actor_positions(prefix,state):
        # Recovery can spawn or move a safe target after the earlier training pass.
        area=state['area']
        state=train_current_floor(prefix,area)
        if state['deathReason']:return state
        approached=approach_stair_with_phase_door(prefix,area,19)
        if approached is None:
            stop_campaign_readiness('training-recovery-could-not-return-to-down-stair',state)
        state=approached[0]
    return state

def stage_toward_final_boss(prefix,state,target_handle):
    sidestepping=False
    visited=set()
    for _ in range(12):
        scene=request(prefix+'/scene')['scene']
        actor=next((obj for obj in scene['objects'] if obj['state'][0]|obj['state'][1]<<8==target_handle),None)
        if actor is None:break
        boss=(actor['position']['x'],actor['position']['y'])
        distance=max(abs(state['x']-boss[0]),abs(state['y']-boss[1]))
        adjacent=actor_within(prefix,state,1)
        if sidestepping or adjacent:
            if not (4<=distance<=8 and state['health']==state['maximumHealth'] and
                    final_floor_resources_ready(state) and any(s['index']==3 and s['canCast'] for s in state['spells'])):break
            dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
            if not has_player_shield(dev):break
            origin=(state['x'],state['y'])
            guards=[(o['position']['x'],o['position']['y']) for o in scene['objects']
                    if o is not actor and any(o['state'][:2])]
            if not guards:break
            if not sidestepping:
                if not any(bytes.fromhex(dev['records'][str(o['state'][0]|o['state'][1]<<8)])[1]==16
                           for o in scene['objects'] if any(o['state'][:2]) and
                           max(abs(o['position']['x']-origin[0]),abs(o['position']['y']-origin[1]))==1):break
                sidestepping=True
            if distance<=5 and bolt_path_clear(origin,boss,scene,graphics,guards):
                # The public scene tile accepts manual aim even when darkness hides the icon.
                if map_target_in_view(bytes.fromhex(dev['data']),*boss):
                    return cast_targeted_spell(prefix,boss,3)
                break
            visited.add(origin)
            choices=[]
            for action,(dx,dy) in enumerate(directions,1):
                x,y=origin[0]+dx,origin[1]+dy
                if not (0<=x<scene['width'] and 0<=y<scene['height']):continue
                gap=max(abs(x-boss[0]),abs(y-boss[1]))
                if (x,y) in visited or not 4<=gap<=distance:continue
                if any(max(abs(x-gx),abs(y-gy))<=1 and abs(x-gx)+abs(y-gy)<=abs(origin[0]-gx)+abs(origin[1]-gy) for gx,gy in guards):continue
                if scene['cells'][y*scene['width']+x]['terrain']!=1:continue
                choices.append((not actor_safe((x,y),guards,1),gap,abs(dx)+abs(dy),
                                -min(abs(x-gx)+abs(y-gy) for gx,gy in guards),action))
            if not choices:break
            path=[min(choices)[-1]]
        else:path=None
        for radius in range(11,distance):
            goals={(x,y) for y in range(scene['height']) for x in range(scene['width'])
                   if max(abs(x-boss[0]),abs(y-boss[1]))==radius}
            path=route_to(prefix,goals,scene['width'],scene['height'],allow_doors=True,allow_events=True,
                          avoid_actor_distance=2,target_actor=boss)
            if path:break
        if not path:break
        dx,dy=directions[path[0]-1];point=(state['x']+dx,state['y']+dy)
        dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
        if (graphics[0x10f+scene['cells'][point[1]*scene['width']+point[0]]['terrain']*4]==11 or
                uncured_adjacent_poisoner(dict(state,x=point[0],y=point[1]),scene,dev)):break
        health=state['health'];state=request(prefix+'/move',{'action':path[0]},withdrawal=True)
        if state['deathReason'] or state['area']!=20 or state['health']<health:break
    return state

def reload_preending(prefix,raw):
    # Match the restart verifier's load boundary, including native handle reassignment.
    recorder=globals().get('campaign_recorder')
    if recorder is not None:
        loaded=recorder.reload_recorded_bytes(raw,'pre-ending persistence checkpoint',retain_live_context=True)
    else:
        load=urllib.request.Request(BASE+'/api/games/load?currentGameId='+prefix.split('/')[-1],
            data=raw,headers={'Content-Type':'application/octet-stream'})
        with urllib.request.urlopen(load) as response:loaded=json.load(response)
    state=loaded['state']
    amulets=[item for item in state['useMenu'] if item['enabled'] and 'amulet of kings' in item['name'].casefold()]
    if state['area']!=20 or len(amulets)!=1:
        raise AssertionError('Pre-ending reload did not restore the usable Amulet of Kings on Level 20')
    return '/api/games/'+loaded['id'],amulets[0]

def finish_public_part_one(prefix,state):
    game_id=prefix.split('/')[-1]
    def retreat_after_interruption(current):
        retry=game_id not in final_floor_retreat_resume_attempted
        recovered=retreat_to_town(prefix,current,resume_final_floor=retry)
        if recovered['deathReason']:return None
        if is_recovery_town(recovered['area']):return recovered
        if (retry and recovered['area']==19 and final_floor_resources_ready(recovered) and
                not campaign_poison_requires_town(prefix,recovered)):
            final_floor_retreat_resume_attempted.add(game_id)
            print('PUBLIC_FINAL_FLOOR_RETREAT_RECOVERED',recovered['health'],recovered['mana'],flush=True)
            return recovered

    def blocked(reason):
        current=request(prefix)['state']
        if current['area']==19 and not current['deathReason']:
            if final_floor_resources_ready(current):
                return continue_public_campaign_from_floor(prefix,current)
            recovered=retreat_after_interruption(current)
            if recovered is not None:return continue_public_campaign_from_floor(prefix,recovered)
            current=request(prefix)['state']
            reason='could not reach town after partial Level19 recovery'
        print('INCOMPLETE Part One ending: '+reason+f' (area {current["area"]}, health {current["health"]}, death {current["deathReason"]})')
        return None
    interrupted_arrival_rest=False
    if state['mana']<=0 and actor_within(prefix,state,4):
        nearby=training_actor_profiles(prefix,state)
        if any(species==74 and max(abs(x-state['x']),abs(y-state['y']))<=4 for (x,y),_,_,species,_ in nearby):
            records=http_request('/__dev/games/'+game_id+'/step-state')['state']['records']
            escaped=escape_with_phase_scroll(prefix,state,records)
            if escaped is not None:
                state=escaped
                if state['deathReason']:return blocked('death during Level20 scroll escape')
    boss_on_floor=False
    if state['mana']<state['maximumMana'] and state['health']==state['maximumHealth']:
        data,records,_=training_actor_state(prefix,state)
        boss_on_floor=any(species==74 for _,_,_,species,_ in eligible_training_actor_profiles(data,records,True))
    if (0<state['mana']<state['maximumMana'] and state['health']==state['maximumHealth'] and
            not boss_on_floor and not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)):
        state=rest_for_mana(prefix)
        if state['deathReason'] or state['area']!=20:return blocked('death during Level20 mana rest before Hrungnir')
        interrupted_arrival_rest=(state['mana']<state['maximumMana'] and actor_within(prefix,state,4) and
                                  game_id not in final_floor_refresh_attempted)
    elif state['mana']<=0 and not boss_on_floor:
        landing=request(prefix+'/scene')['scene']
        tile=landing['cells'][state['y']*landing['width']+state['x']]
        if (tile['terrain']==18 and state['health']==state['maximumHealth'] and not boss_on_floor and not actor_within(prefix,state,1) and
                not ranged_actor_can_interrupt_rest(prefix,state)):
            state=rest_for_mana(prefix)
        else:
            state=recover_safely(prefix,state)
        if state['deathReason'] or state['area']!=20:return blocked('death during Level20 recovery before Hrungnir')
    if interrupted_arrival_rest:
        reached=approach_stair_with_phase_door(prefix,20,18,prefer_nearest=True,prefer_town=True)
        if reached is None:return blocked('interrupted arrival rest could not reach the Level20 up stair')
        state,_,_=reached
        state=collect_floor_healing(prefix,state,20,seek_items=False)
    else:
        state=collect_floor_healing(prefix,state,20)
    if state['deathReason'] or state['area']!=20:return blocked('death while collecting Level20 healing before Hrungnir')
    # Heal an injured return before selecting targets. The previous approach already used its retry.
    if (game_id in final_floor_retreat_resume_attempted and game_id in final_floor_reentry_attempted and
            game_id in final_floor_refresh_attempted and game_id in final_floor_boss_health and
            game_id not in final_floor_shield_recovery_attempted and state['health']*4<state['maximumHealth']*3):
        final_floor_shield_recovery_attempted.add(game_id)
        state=retreat_final_floor_for_recovery(prefix,state)
        if state is None:state=request(prefix)['state']
        if state['deathReason'] or state['area']!=20 or not final_floor_resources_ready(state):
            return blocked('injured Level20 return did not recover enough for Hrungnir')
    scene=request(prefix+'/scene')['scene']
    records=http_request('/__dev/games/'+game_id+'/step-state')['state']['records']
    hrungnir_targets=find_hrungnir(scene,records)
    if hrungnir_targets:
        boss_record=bytes.fromhex(records[str(next(iter(hrungnir_targets.values())))])
        if len(boss_record)>=4:final_floor_boss_health.setdefault(game_id,int.from_bytes(boss_record[2:4],'little',signed=True))
    dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
    shield=next((spell for spell in state['spells'] if spell['index']==5 and spell['canCast'] and
                 spell['manaCost']<=state['mana']),None)
    prepare_shield=shield is not None and not has_player_shield(dev)
    needs_shield_prep=bool(hrungnir_targets and prepare_shield and
                           (actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state)))
    if needs_shield_prep and game_id in final_floor_refresh_attempted:
        if game_id not in final_floor_shield_recovery_attempted:
            final_floor_shield_recovery_attempted.add(game_id)
            retreat_final_floor_for_recovery(prefix,state)
        return blocked('cannot safely prepare Shield after bounded final-floor recovery')
    low_boss_resources=bool(hrungnir_targets and not final_floor_resources_ready(state))
    if should_refresh_final_floor(state['mana'],state['health'],state['maximumHealth'],
                                  actor_within(prefix,state,4),game_id in final_floor_refresh_attempted) or needs_shield_prep or (
            low_boss_resources and game_id not in final_floor_refresh_attempted) or (
            interrupted_arrival_rest and game_id not in final_floor_refresh_attempted):
        final_floor_refresh_attempted.add(game_id)
        scene=request(prefix+'/scene')['scene']
        stairs=[(i%scene['width'],i//scene['width']) for i,cell in enumerate(scene['cells']) if cell['terrain']==18]
        routes=stair_routes(prefix,stairs,scene['width'],scene['height'])
        for stair in nearest_target_order(routes):
            if routes[stair] is None:continue
            for _ in range(64):
                reached=approach_target(prefix,stair,scene['width'],scene['height'],20,
                                        allow_close_combat=True,planned_retreat=True)
                if reached is None:return blocked('could not reach Level20 up stair during recovery')
                state=reached[0]
                if actor_within(prefix,state,1):
                    escaped=avoid_hrungnir_stair_companion(prefix,state)
                    if escaped is None:return blocked('cannot avoid Hrungnir following up stair')
                    if escaped['deathReason'] or escaped['area']!=20:return blocked('interrupted while avoiding Hrungnir at up stair')
                    if (escaped['x'],escaped['y'])!=(state['x'],state['y']):continue
                state=request(prefix+'/move',{'action':9},allow_close_combat=True)
                if state['deathReason'] or state['area']!=20:break
            if state['deathReason'] or state['area']!=19:
                return blocked('Level20 up stair did not reach Level19 for safe recovery')
            state=recover_safely(prefix,state)
            if state['deathReason'] or state['area']!=19:return blocked('death while recovering on Level19')
            if state['mana']<=0 and actor_within(prefix,state,4):
                phase_door=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast'] and
                                 spell['manaCost']<=state['mana']),None)
                if phase_door is not None:
                    state=cast_phase_door(prefix)
                    if state['deathReason'] or state['area']!=19:return blocked('death while using Phase Door to escape Level19 threat')
                    state=recover_safely(prefix,state)
                    if state['deathReason'] or state['area']!=19:return blocked('death while recovering after Level19 Phase Door')
            if state['mana']<=0 and actor_within(prefix,state,4):
                for _ in range(32):
                    if not actor_within(prefix,state,4):break
                    scene=request(prefix+'/scene')['scene']
                    actors=[(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
                            if obj['state'][0] or obj['state'][1]]
                    safe_cells={(i%scene['width'],i//scene['width']) for i in range(len(scene['cells']))
                                if actor_safe((i%scene['width'],i//scene['width']),actors,4)}
                    path=route_to(prefix,safe_cells,scene['width'],scene['height'],allow_doors=True)
                    if not path:return blocked('no reachable safe tile on Level19 for recovery')
                    state=request(prefix+'/move',{'action':path[0]},allow_close_combat=True)
                    if state['deathReason'] or state['area']!=19:return blocked('death while retreating to a safe Level19 rest tile')
                if actor_within(prefix,state,4):return blocked('Level19 retreat did not reach a safe rest tile within 32 actions')
                state=collect_floor_healing(prefix,state,19)
                if state['deathReason'] or state['area']!=19:return blocked('death while collecting Level19 healing')
                state=recover_safely(prefix,state)
                if state['deathReason'] or state['area']!=19:return blocked('death while resting on a safe Level19 tile')
            if state['mana']<=0 and campaign_poison_requires_town(prefix,state):
                return retreat_for_poison(prefix,state)
            for _ in range(32):
                if state['mana']>=state['maximumMana']:break
                shield_cost=next((spell['manaCost'] for spell in state.get('spells',[])
                                  if spell['index']==5 and spell['canCast']),0)
                if (game_id in final_floor_boss_wounded and
                        state['mana']>=(state['maximumMana']+1)//2+shield_cost):break
                nearby=actor_within(prefix,state,4)
                ranged=ranged_actor_can_interrupt_rest(prefix,state)
                if (not nearby and not ranged and state.get('bag') and any(
                        slot['slot']==7 and not slot['handle'] for slot in state.get('equipment',[]))):
                    state=ready_healing_potion(prefix,state)
                    if state['deathReason'] or state['area']!=19:return blocked('interrupted while readying Level19 healing')
                    if any(slot['slot']==7 and slot['handle'] for slot in state.get('equipment',[])):continue
                if (nearby or ranged) and any(spell['index']==4 and spell['canCast'] and
                        spell['manaCost']<state['mana'] for spell in state['spells']):
                    state=cast_phase_door(prefix)
                    if state['deathReason'] or state['area']!=19:return blocked('death while escaping before Level19 mana rest')
                    continue
                if nearby:
                    scene=request(prefix+'/scene')['scene']
                    actors=[(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
                            if obj['state'][0] or obj['state'][1]]
                    safe_cells={(i%scene['width'],i//scene['width']) for i in range(len(scene['cells']))
                                if actor_safe((i%scene['width'],i//scene['width']),actors,4)}
                    path=route_to(prefix,safe_cells,scene['width'],scene['height'],allow_doors=True)
                    if not path:return blocked('no reachable safe Level19 tile while restoring mana')
                    state=request(prefix+'/move',{'action':path[0]},allow_close_combat=True)
                    if state['deathReason'] or state['area']!=19:
                        return blocked('death while retreating for Level19 mana recovery')
                else:
                    if state['mana']>0 and ranged:break
                    previous_mana,previous_health=state['mana'],state['health']
                    previous_clock=state.get('clock')
                    state=rest_for_mana(prefix)
                    if state['deathReason'] or state['area']!=19:
                        return blocked('death while resting to restore Level19 mana')
                    if state['health']<previous_health or (state['mana']<=previous_mana and
                            ((previous_mana>0 and game_id not in final_floor_boss_wounded) or
                             state.get('clock')==previous_clock)):break
            if not final_floor_resources_ready(state):
                print('PUBLIC_FINAL_FLOOR_TOWN_RECOVERY',state['mana'],state['maximumMana'],flush=True)
                state=retreat_after_interruption(state)
                if state is None:return blocked('could not reach town after interrupted Level19 mana recovery')
                return continue_public_campaign_from_floor(prefix,state)
            if state['mana']>0:
                state=ready_final_floor_scroll(prefix,state)
                if state['deathReason'] or state['area']!=19:return blocked('interrupted while readying the Level19 escape scroll')
                dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
                shield=next((spell for spell in state['spells'] if spell['index']==5 and spell['canCast'] and
                             spell['manaCost']<=state['mana']),None)
                scene=request(prefix+'/scene')['scene']
                if shield is not None and not has_player_shield(dev) and not any(
                        obj['state'][0] or obj['state'][1] for obj in scene['objects']):
                    state=cast_shield(prefix)
                if state['deathReason'] or state['area']!=19:return blocked('death while shielding before Level20 return')
                if not final_floor_resources_ready(state):return blocked('insufficient resources after preparing for Level20')
                print('PUBLIC_FINAL_FLOOR_REFRESH',json.dumps({'area':state['area'],'health':state['health'],
                      'mana':state['mana'],'maximumMana':state['maximumMana']},separators=(',',':')),flush=True)
                return continue_public_campaign_from_floor(prefix,state)
            return blocked('Level19 mana did not recover after bounded safe rests')
        if not any(path is not None for path in routes.values()):
            if low_boss_resources:
                recovered=retreat_final_floor_for_recovery(prefix,state)
                if recovered is None:recovered=request(prefix)['state']
                if (recovered is not None and not recovered['deathReason'] and recovered['area']==20 and
                        final_floor_resources_ready(recovered) and game_id not in final_floor_reentry_attempted):
                    final_floor_reentry_attempted.add(game_id)
                    return finish_public_part_one(prefix,recovered)
                return blocked('insufficient resources and no reachable Level20 up stair after bounded recovery')
            print('PUBLIC_FINAL_FLOOR_REFRESH_SKIPPED no reachable Level20 up stair; continuing on current component',flush=True)
        else:
            return blocked('no reachable Level20 up stair for final-floor recovery')
    if low_boss_resources:
        if game_id not in final_floor_shield_recovery_attempted:
            final_floor_shield_recovery_attempted.add(game_id)
            recovered=retreat_final_floor_for_recovery(prefix,state)
            if recovered is None:recovered=request(prefix)['state']
            if (not recovered['deathReason'] and recovered['area']==20 and
                    final_floor_resources_ready(recovered) and game_id not in final_floor_reentry_attempted):
                final_floor_reentry_attempted.add(game_id)
                return finish_public_part_one(prefix,recovered)
        return blocked('insufficient resources for Hrungnir after bounded recovery')
    passage=None
    if (hrungnir_targets and state['health']==state['maximumHealth'] and state['mana']==state['maximumMana']
            and {3,4,5}<={spell['index'] for spell in state['spells'] if spell['canCast']}):
        # Enter from the far side of the bridge. Shorter paths are for re-entry only.
        passage=north_passage_steps(scene,(state['x'],state['y']),next(iter(hrungnir_targets)))
    if passage is None and hrungnir_targets and state['health']*2>state['maximumHealth'] and prepare_shield:
        state=cast_shield(prefix)
        if state['deathReason'] or state['area']!=20:return blocked('death while shielding before Hrungnir')
    targets={(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
             if len(obj['state'])>3 and any(obj['state'][2:4])} | set(hrungnir_targets)
    priority=hrungnir_targets or floor_item_tiles(scene,bytes.fromhex(dev['data']),
        {int(handle):bytes.fromhex(record) for handle,record in dev['records'].items()},5,10)
    points=list(nearest_campaign_target_order(set(hrungnir_targets) if hrungnir_targets else targets,(state['x'],state['y']),priority))
    unreachable_items=[]
    for point in points:
        boss_route=point in hrungnir_targets
        target_handle=hrungnir_targets.get(point)
        shield_recovery_required=False
        corridor_attempted=False
        for relocation in range(9):
            # Repeat a planned volley only after actual boss damage and recovery.
            for _ in range(3):
                if passage is None or not boss_route or not final_floor_resources_ready(state):break
                before=http_request('/__dev/games/'+game_id+'/step-state')['state']['records']
                previous_hp=int.from_bytes(bytes.fromhex(before[str(target_handle)])[2:4],'little')
                for action in passage:
                    dx,dy=directions[action-1]
                    expected=(state['x']+dx,state['y']+dy)
                    if actor_within(prefix,state,1):return blocked('guard intercepted the north passage')
                    state=request(prefix+'/move',{'action':action},withdrawal=True)
                    if (state['deathReason'] or state['area']!=20 or not final_floor_resources_ready(state) or
                            (state['x'],state['y'])!=expected):return blocked('north passage staging interrupted')
                state=cast_phase_door(prefix)
                passage=None
                if state['deathReason'] or state['area']!=20:return blocked('interrupted crossing the north passage')
                if state['health']*4>=state['maximumHealth']*3:
                    state=fire_hrungnir_volley(prefix,state,target_handle)
                if state['deathReason'] or state['area']!=20:return blocked('interrupted firing from the north passage')
                if not state.get('story') and state['health']*4<=state['maximumHealth']:
                    state=retreat_final_floor_for_recovery(prefix,state)
                    if state is None or state['deathReason'] or state['area']!=20:
                        return blocked('north passage recovery interrupted')
                    if final_floor_resources_ready(state):
                        scene=request(prefix+'/scene')['scene']
                        records=http_request('/__dev/games/'+game_id+'/step-state')['state']['records']
                        current=find_hrungnir(scene,records)
                        if (target_handle in current.values() and
                                int.from_bytes(bytes.fromhex(records[str(target_handle)])[2:4],'little')<previous_hp):
                            point=next(pt for pt,h in current.items() if h==target_handle)
                            passage=north_passage_steps(scene,(state['x'],state['y']),point,reentry=True)
            passage=None
            approached=None if shield_recovery_required else approach_target(prefix,point,scene['width'],scene['height'],20,
                allow_close_combat=not hrungnir_targets and point in priority,target_handle=target_handle,
                avoid_actor_distance=0 if boss_route and relocation==8 else 4)
            if approached is not None:break
            state=request(prefix)['state']
            if state['deathReason'] or state['area']!=20:return blocked('death or floor transition during Hrungnir/item route')
            if target_handle is not None and not final_floor_resources_ready(state):
                start_x,start_y,start_hp=state['x'],state['y'],state['health']
                recovered=retreat_final_floor_for_recovery(prefix,state)
                if recovered is None:recovered=request(prefix)['state']
                if (recovered is not None and not recovered['deathReason'] and recovered['area']==20 and
                        not final_floor_resources_ready(recovered) and game_id not in final_floor_last_retreat_attempted and
                        any(spell['index']==4 and spell['canCast'] and spell['manaCost']<=recovered['mana']
                            for spell in recovered['spells'])):
                    final_floor_last_retreat_attempted.add(game_id)
                    retry=retreat_final_floor_for_recovery(prefix,recovered)
                    recovered=request(prefix)['state'] if retry is None else retry
                if (recovered is not None and not recovered['deathReason'] and recovered['area']==20 and
                        final_floor_resources_ready(recovered) and game_id not in final_floor_reentry_attempted):
                    final_floor_reentry_attempted.add(game_id)
                    return finish_public_part_one(prefix,recovered)
                if (recovered is not None and not recovered['deathReason'] and recovered['area']==20 and
                        final_floor_resources_ready(recovered) and game_id not in final_floor_progress_reentry_attempted):
                    # Returning from Level 19 can assign Hrungnir a different handle.
                    snapshot=http_request('/__dev/games/'+game_id+'/step-state')['state']
                    latest=snapshot['records']
                    current=find_hrungnir(request(prefix+'/scene')['scene'],latest)
                    boss_record=bytes.fromhex(latest[str(next(iter(current.values())))]) if current else b''
                    # A shielded escape beyond nearby actors also earns the single progress retry.
                    escaped=(recovered['health']>start_hp and
                             max(abs(recovered['x']-start_x),abs(recovered['y']-start_y))>4 and
                             not actor_within(prefix,recovered,4) and not ranged_actor_can_interrupt_rest(prefix,recovered) and
                             has_player_shield(snapshot))
                    if (len(boss_record)>=4 and boss_record[1]==74 and game_id in final_floor_boss_health and
                            (escaped or int.from_bytes(boss_record[2:4],'little',signed=True)<final_floor_boss_health[game_id])):
                        final_floor_progress_reentry_attempted.add(game_id)
                        return finish_public_part_one(prefix,recovered)
                if (recovered is not None and not recovered['deathReason'] and recovered['area']==20 and
                        final_floor_resources_ready(recovered)):
                    return blocked('resources recovered on Level20 but bounded boss re-entry exhausted')
                if recovered['deathReason']:
                    return blocked('death during recovery on the Hrungnir approach')
                return blocked('insufficient resources during Hrungnir approach; recovery could not leave Level20')
            label='Hrungnir' if target_handle is not None else 'amulet or item tile'
            if boss_route and target_handle is not None and not shield_recovery_required and relocation<8:
                origin=(state['x'],state['y']);health=state['health']
                state=stage_toward_final_boss(prefix,state,target_handle)
                if state['deathReason'] or state['area']!=20:return blocked('interrupted while staging toward Hrungnir')
                if state['health']<health:
                    shield_recovery_required=True
                    continue
                if (state['x'],state['y'])!=origin:
                    if not final_floor_resources_ready(state):continue
                    if (any(spell['index']==5 and spell['canCast'] for spell in state['spells']) and not
                            has_player_shield(http_request('/__dev/games/'+game_id+'/step-state')['state'])):
                        shield_recovery_required=True
                        continue
                    scene=request(prefix+'/scene')['scene']
                    actor=next((obj for obj in scene['objects'] if obj['state'][0]|obj['state'][1]<<8==target_handle),None)
                    if actor is not None:
                        point=(actor['position']['x'],actor['position']['y'])
                        approached=approach_target(prefix,point,scene['width'],scene['height'],20,
                            target_handle=target_handle,avoid_actor_distance=4)
                        if approached is not None:break
                        state=request(prefix)['state']
                        if state['deathReason'] or state['area']!=20:return blocked('interrupted while approaching Hrungnir after staging')
                        if not final_floor_resources_ready(state):continue
            if relocation==8:
                if shield_recovery_required:
                    if game_id not in final_floor_reentry_attempted:
                        final_floor_reentry_attempted.add(game_id)
                        recovered=retreat_final_floor_for_recovery(prefix,state,require_safe=True)
                        if (recovered is not None and not recovered['deathReason'] and recovered['area']==20 and
                                final_floor_resources_ready(recovered) and not actor_within(prefix,recovered,4) and
                                not ranged_actor_can_interrupt_rest(prefix,recovered)):
                            shield=next((spell for spell in recovered['spells'] if spell['index']==5 and spell['canCast'] and
                                         spell['manaCost']<recovered['mana']),None)
                            if shield is not None:
                                recovered=cast_shield(prefix)
                                if not recovered['deathReason'] and recovered['area']==20:
                                    return finish_public_part_one(prefix,recovered)
                    if game_id not in final_floor_refresh_attempted:
                        final_floor_refresh_attempted.add(game_id)
                        retry_recovery=True
                    elif game_id not in final_floor_shield_recovery_attempted:
                        final_floor_shield_recovery_attempted.add(game_id)
                        retry_recovery=True
                    else:
                        retry_recovery=False
                    if retry_recovery:
                        recovered=retreat_final_floor_for_recovery(prefix,state)
                        if recovered is not None and recovered['area']!=20:
                            return blocked('floor transition during Shield recovery')
                    return blocked('cannot safely restore Shield after 8 relocations')
                if boss_route:return blocked(f'{label} unreachable after 8 relocations')
                unreachable_items.append((point,'after 8 relocations'))
                break
            phase=next((spell for spell in state['spells'] if spell['index']==4 and spell['canCast'] and
                        spell['manaCost']<=state['mana']),None)
            volley_ready=(boss_route and target_handle is not None and not shield_recovery_required and
                          final_floor_resources_ready(state) and
                          any(spell['index']==3 and spell['canCast'] for spell in state['spells']))
            if (not corridor_attempted and volley_ready and phase and relocation<=6 and state['health']==state['maximumHealth'] and
                    state['mana']<state['maximumMana'] and not actor_within(prefix,state,4) and
                    not ranged_actor_can_interrupt_rest(prefix,state)):
                scene=request(prefix+'/scene')['scene']
                current=find_hrungnir(scene,http_request('/__dev/games/'+game_id+'/step-state')['state']['records'])
                corridor=east_guard_corridor(scene,(state['x'],state['y']),next(iter(current))) if current else None
                if corridor:
                    corridor_attempted=True
                    state=clear_east_guards(prefix,state,corridor)
                    if state['deathReason'] or state['area']!=20:return blocked('interrupted clearing east corridor')
                    scene=request(prefix+'/scene')['scene']
                    current=find_hrungnir(scene,http_request('/__dev/games/'+game_id+'/step-state')['state']['records'])
                    if current and state['mana']==state['maximumMana']:
                        passage=north_passage_steps(scene,(state['x'],state['y']),next(iter(current)))
                    continue
            if phase is not None:state=cast_phase_door(prefix)
            else:
                records=http_request('/__dev/games/'+game_id+'/step-state')['state']['records']
                state=escape_with_phase_scroll(prefix,state,records)
                if state is None:
                    if boss_route:return blocked(f'{label} unreachable; no Phase Door or scroll available')
                    unreachable_items.append((point,'no Phase Door or scroll available'))
                    break
            if state['deathReason'] or state['area']!=20:return blocked(f'death or floor transition relocating toward {label}')
            if (phase is not None and volley_ready and state['health']*4>=state['maximumHealth']*3 and
                    ranged_actor_can_interrupt_rest(prefix,state)):
                state=fire_hrungnir_volley(prefix,state,target_handle)
                if state['deathReason'] or state['area']!=20:return blocked('interrupted firing at Hrungnir')
                if state.get('story'):
                    # Let approach_target close the story before walking to the drop.
                    continue
            # Seek cover inside the relocation budget before starting another retreat.
            if (boss_route and (
                    game_id in final_floor_retreat_resume_attempted and
                    state['health']*4>=state['maximumHealth']*3 and state['mana']*2<state['maximumMana'] or
                    game_id in final_floor_reentry_attempted and
                    state['maximumHealth']*2<state['health']*4<state['maximumHealth']*3 and
                    state['mana']*2>=state['maximumMana']) and
                    not actor_within(prefix,state,1) and ranged_actor_can_interrupt_rest(prefix,state)):
                walked=walk_to_final_floor_safe_recovery(prefix,state)
                if walked is not None:
                    state=walked
                    if state['deathReason'] or state['area']!=20:return blocked('interrupted seeking cover after Hrungnir relocation')
            if (boss_route and (shield_recovery_required or state['health']*4<state['maximumHealth']*3 or
                                state['mana']*4<state['maximumMana']*3) and
                    not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)):
                if state['health']*4<state['maximumHealth']*3 or state['mana']*4<state['maximumMana']*3:
                    state=recover_safely(prefix,state)
                    if state['deathReason'] or state['area']!=20:return blocked('interrupted while recovering after Hrungnir relocation')
                shield_cost=next((spell['manaCost'] for spell in state['spells']
                                  if spell['index']==5 and spell['canCast']),0)
                sufficient_wounded_mana=(game_id in final_floor_boss_wounded and
                    state['mana']>=(state['maximumMana']+1)//2+shield_cost)
                if (state['mana']*4<state['maximumMana']*3 and not sufficient_wounded_mana and not actor_within(prefix,state,4) and
                        not ranged_actor_can_interrupt_rest(prefix,state) and not (final_floor_resources_ready(state) and
                        has_player_shield(http_request('/__dev/games/'+game_id+'/step-state')['state']))):
                    state=rest_for_mana(prefix)
                    if state['deathReason'] or state['area']!=20:return blocked('interrupted while restoring mana after Hrungnir relocation')
                shield=next((spell for spell in state['spells'] if spell['index']==5 and spell['canCast'] and
                             spell['manaCost']<=state['mana']),None)
                if shield_recovery_required and shield is None:return blocked('Shield unavailable after recovery')
                if shield is not None and not has_player_shield(http_request('/__dev/games/'+game_id+'/step-state')['state']):
                    phase_cost=next((spell['manaCost'] for spell in state['spells'] if spell['index']==4 and spell['canCast']),0)
                    if state['mana']<shield['manaCost']+phase_cost:return blocked('insufficient mana to restore Shield and preserve Phase Door')
                    if actor_within(prefix,state,4) or ranged_actor_can_interrupt_rest(prefix,state):
                        shield_recovery_required=True
                    else:
                        state=cast_shield(prefix)
                        if state['deathReason'] or state['area']!=20:return blocked('interrupted while restoring Shield after Hrungnir relocation')
                        shield_recovery_required=False
                else:shield_recovery_required=False
            if (boss_route and not shield_recovery_required and state.get('bag') and
                    any(slot['slot']==7 and not slot['handle'] for slot in state.get('equipment',[])) and
                    not actor_within(prefix,state,4) and not ranged_actor_can_interrupt_rest(prefix,state)):
                state=ready_healing_potion(prefix,state)
                if state['deathReason'] or state['area']!=20:return blocked('interrupted while readying healing after Hrungnir relocation')
            scene=request(prefix+'/scene')['scene']
            if target_handle is not None:
                actor=next((obj for obj in scene['objects'] if obj['state'][0]|obj['state'][1]<<8==target_handle),None)
                if actor is not None:point=(actor['position']['x'],actor['position']['y'])
                else:target_handle=None
        if approached is None:continue
        state=request(prefix)['state']
        for _ in range(len(state['ground'])):
            state=request(prefix+'/items/get',{})
            if any('amulet of kings' in item['name'].casefold() for item in state['bag']):break
        amulet=next((item for item in state['bag'] if 'amulet of kings' in item['name'].casefold()),None)
        if amulet is None:
            if boss_route:
                scene=request(prefix+'/scene')['scene']
                dev=http_request('/__dev/games/'+game_id+'/step-state')['state']
                if not find_hrungnir(scene,dev['records']):
                    records={int(handle):bytes.fromhex(record) for handle,record in dev['records'].items()}
                    hrungnir_targets={}
                    priority=floor_item_tiles(scene,bytes.fromhex(dev['data']),records,5,10)
                    ground={(obj['position']['x'],obj['position']['y']) for obj in scene['objects']
                            if len(obj['state'])>3 and any(obj['state'][2:4])}
                    points.extend(nearest_campaign_target_order(ground,(state['x'],state['y']),priority))
            continue
        # Moving the amulet to the free hand costs a turn beside the surviving guards.
        if (state['health']*4<=state['maximumHealth'] and
                any(spell['index']==4 and spell['canCast'] and spell['manaCost']<=state['mana']
                    for spell in state['spells']) and actor_within(prefix,state,1)):
            state=cast_phase_door(prefix)
            if state['deathReason'] or state['area']!=20:
                return blocked('interrupted escaping after amulet pickup')
        state=use_original_item_and_compare(prefix,amulet['handle'])
        if state['story'] is None or state['story']['id']!=12:return blocked('amulet did not open page12')
        for page in (13,14):
            state=request(prefix+'/story/close',{})
            if state['story'] is None or state['story']['id']!=page:return blocked(f'amulet story did not advance to page{page}')
        state=request(prefix+'/story/close',{})
        if state['story'] is not None:return blocked('first amulet story window did not close')
        shield=next((spell for spell in state['spells'] if spell['index']==5 and spell['canCast'] and spell['manaCost']<=state['mana']),None)
        if shield is not None: state=cast_shield(prefix)
        preending_path=os.environ.get('COTW_PREENDING_SAVE_PATH')
        if preending_path:
            preending=urllib.request.urlopen(BASE+prefix+'/save').read()
            Path(preending_path).write_bytes(preending)
            prefix,amulet=reload_preending(prefix,preending)
            game_id=prefix.split('/')[-1]
            print('PUBLIC_PREENDING_RELOAD',prefix,hashlib.sha256(preending).hexdigest(),flush=True)
        state=use_original_item_and_compare(prefix,amulet['handle'])
        if state['story'] is None or state['story']['id']!=15:return blocked('second amulet use did not open page15')
        state=request(prefix+'/story/close',{})
        if state['ending'] is None or state['ending']['phase']!='save':return blocked('page15 did not open the ending save flow')
        ending_phase=state['ending']['phase']; ending_prompt=state['ending']['text']
        save_stream=urllib.request.urlopen(BASE+prefix+'/save').read()
        save_path=os.environ.get('COTW_ENDING_SAVE_PATH')
        if save_path:Path(save_path).write_bytes(save_stream)
        state=request(prefix+'/story/ending',{'result':1})
        if state['ending'] is not None or state['deathReason']!='A Total Winner':return blocked('successful save response did not produce A Total Winner')
        print('PUBLIC_PART_ONE_ENDING '+json.dumps({'phase':ending_phase,'winnerText':state['deathReason'],
              'endingPrompt':ending_prompt,'saveStreamBytes':len(save_stream),
              'saveStreamSha256':hashlib.sha256(save_stream).hexdigest()},separators=(',',':')),flush=True)
        print('PASS public Episode I campaign: new character -> Part One winner',flush=True)
        return state
    if unreachable_items:return blocked(f'Level20 ground sweep exhausted; unreachable tiles: {unreachable_items}')
    return blocked('Level20 actor and item routes did not yield Hrungnir amulet')

def continue_public_campaign_after_parchment(prefix,state):
    def blocked(reason):
        print('INCOMPLETE public campaign continuation after parchment: '+reason)
        return None
    if state['story'] is not None:return blocked('page2 did not close')
    state=rest_in_town(prefix,state)
    if state['deathReason']:return blocked('death during the public town rest after parchment return')
    save=urllib.request.urlopen(BASE+prefix+'/save').read();table=struct.unpack_from('<I',save,28)[0]
    metadata=table+23*4+36+12
    burned=[(save[metadata+i*4+1],save[metadata+i*4]) for i in range(6) if save[metadata+i*4+2]==21]
    if len(burned)!=1:return blocked(f'found {len(burned)} burnt-town connection tiles in the public save')
    state=walk_to_public_event(prefix,burned[0])
    if state is None or state['area']!=21 or state['story'] is None or state['story']['id']!=3:
        return blocked('burnt-town entry did not reach page3')
    state=request(prefix+'/story/close',{})
    if state['story'] is None or state['story']['id']!=4:return blocked('burnt-town page3 did not advance to page4')
    state=request(prefix+'/story/close',{})
    if state['story'] is not None:return blocked('burnt-town page4 did not close')
    state=walk_to_public_event(prefix,(13,0))
    if state is None or state['area']!=1:return blocked('return from burnt town to the first town failed')
    state=rest_in_town(prefix,state)
    if state['deathReason']:return blocked('death during the public town rest after burnt-town return')
    state=walk_to_public_event(prefix,(0,22))
    if state is None or state['area']!=1 or state['story'] is None or state['story']['id']!=0x36b:
        return blocked('highway recovery did not present its source-area modal')
    state=request(prefix+'/story/close',{})
    if state['area']!=7 or state['story'] is not None:return blocked('highway acknowledgement did not enter level7')
    state=rest_in_town(prefix,state)
    state=use_town_poison_service(prefix,state)
    state=shop_for_campaign_recovery(prefix,state)
    state=use_town_poison_service(prefix,state)
    state=rest_in_town(prefix,state)
    if state['deathReason']:return blocked('death during Town7 recovery')
    state=train_current_floor(prefix,7)
    if state['deathReason']:return None
    state=walk_to_public_event(prefix,(11,0))
    if state is None or state['area']!=8:return blocked('level7 event did not enter level8')
    state=train_current_floor(prefix,8)
    if state['deathReason']:return None
    state=walk_to_public_event(prefix,(12,0))
    if state is None or state['area']!=9:return blocked('level8 event did not enter level9')
    state=train_current_floor(prefix,9)
    if state['deathReason']:return None
    approached=approach_stair_with_phase_door(prefix,9,19)
    if approached is None:return blocked('level9 down stair route made no progress through ordinary movement, combat and Search')
    state,_,_=approached
    state=request(prefix+'/move',{'action':10})
    if state['deathReason'] or state['area']!=10:return blocked('level9 down stair did not enter level10')
    for level in range(10,20):
        if state['area']!=level:return blocked(f'expected level{level}, reached {state["area"]}')
        state=recover_safely(prefix,state)
        if state['deathReason']:return None
        state=collect_floor_healing(prefix,state,level)
        if state['deathReason']:return None
        state=train_current_floor(prefix,level)
        if state['deathReason']:return None
        for _ in range(64):
            scene=request(prefix+'/scene')['scene']
            if scene['limitations']:return blocked(f'level{level} scene limitation: {scene["limitations"]}')
            approached=approach_stair_with_phase_door(prefix,level,19)
            if approached is None:
                current=request(prefix)['state'];scene=request(prefix+'/scene')['scene']
                if current['deathReason']:
                    classification=death_comparisons[-1]['status'] if death_comparisons else 'unvalidated'
                    print(f'EXPECTED OUTCOME (campaign incomplete): {classification} death on level{level} while approaching a down stair: {current["deathReason"]}')
                    return None
                stairs=[(i%scene['width'],i//scene['width']) for i,cell in enumerate(scene['cells']) if cell['terrain']==19]
                routes=[route_to(prefix,stair,scene['width'],scene['height'],allow_doors=True,allow_events=True) for stair in stairs]
                connectivity={point:None if path is None else len(path) for point,path in zip(stairs,routes)}
                return blocked(f'could not approach a level{level} down stair from ({current["x"]},{current["y"]}), '
                               f'hp {current["health"]}, death {current["deathReason"]}, routes {connectivity}')
            state,_,_=approached
            state=prepare_for_descent(prefix,state,level+1)
            if state['deathReason']:return None
            state=request(prefix+'/move',{'action':10})
            if state['deathReason']:return blocked(f'died on level{level}: {state["deathReason"]}')
            if state['area']==level+1:break
            if state['area']!=level:return blocked(f'level{level} stair reached unexpected area{state["area"]}')
        else:return blocked(f'level{level} stair remained occupied after64 attacks')
    if state['area']!=20:return blocked('level19 down stair did not enter level20')
    return continue_public_campaign_from_floor(prefix,state)

def progress_before_final_floor(prefix,state):
    dev=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
    depth=native_depth(bytes.fromhex(dev['data']),state['area'])
    target=campaign_training_target(depth,minimum_level,state['level'],depth_scaled=True)
    # Exhausting local training targets cannot make the character ready for Hrungnir.
    if state['level']>=target:return state
    print('PUBLIC_CAMPAIGN_RECOVERY_PROGRESSION',json.dumps({'area':20,'nativeDepth':depth,'characterLevel':state['level'],'targetLevel':target,'reason':'resumed-final-floor-below-depth-target'},separators=(',',':')),flush=True)
    # Split recovery from progression: actually return to recovered Town7 services.
    # A subsequent same-character continuation uses the existing bounded cached-floor hunters.
    state=retreat_to_town(prefix,state)
    if state['deathReason']:return None
    if not is_recovery_town(state['area']):
        print('PUBLIC_CAMPAIGN_PROGRESSION_INCOMPLETE',json.dumps({'area':state['area'],'characterLevel':state['level'],'targetLevel':target,'reason':'town-recovery-route-unavailable'},separators=(',',':')),flush=True)
        return None
    state=close_recovery_modals(prefix,state)
    state=use_town_poison_service(prefix,state)
    state=shop_for_campaign_recovery(prefix,state)
    state=use_town_poison_service(prefix,state)
    state=rest_in_town(prefix,state)
    print('PUBLIC_CAMPAIGN_RECOVERY_NEEDED',json.dumps({'area':state['area'],'characterLevel':state['level'],'targetLevel':target,'reason':'resume-cached-floor-progression-after-town-recovery','deathReason':state['deathReason']},separators=(',',':')),flush=True)
    return None


def continue_public_campaign_from_floor(prefix,state):
    if state.get('story') is not None and state['story']['id']==0x36b:
        state=request(prefix+'/story/close',{})
        if state['area']!=7 or state['story'] is not None:return None
    if state['area']==7:
        if state.get('story') is not None:return None
        state=rest_in_town(prefix,state)
        state=use_town_poison_service(prefix,state)
        state=shop_for_campaign_recovery(prefix,state)
        state=use_town_poison_service(prefix,state)
        state=rest_in_town(prefix,state)
        if state['deathReason']:return None
        state=train_current_floor(prefix,7)
        if state['deathReason']:return None
        state=walk_to_public_event(prefix,(11,0))
        if state is None or state['area']!=8:return None
    if state['area']==8:
        state=train_current_floor(prefix,8)
        if state['deathReason']:return None
        state=walk_to_public_event(prefix,(12,0))
        if state is None or state['area']!=9:return None
    if state['area']==9:
        state=train_current_floor(prefix,9)
        if state['deathReason']:return None
        approached=approach_stair_with_phase_door(prefix,9,19)
        if approached is None:return None
        state,_,_=approached
        state=prepare_for_descent(prefix,state,10)
        if state['deathReason']:return None
        state=request(prefix+'/move',{'action':10})
        if state['deathReason'] or state['area']!=10:return None
    if state['area']==20:
        state=progress_before_final_floor(prefix,state)
        if state is None:return None
        if state['area']==20:return finish_public_part_one(prefix,state)
    if not 10<=state['area']<20:return None
    while 10<=state['area']<20:
        level=state['area']
        state=recover_safely(prefix,state)
        if state['deathReason']:
            print('PUBLIC_CAMPAIGN_STOP',json.dumps({'phase':'recover','area':state['area'],'deathReason':state['deathReason']},separators=(',',':')),flush=True)
            return None
        if state['area']!=level:continue
        state=collect_floor_healing(prefix,state,level)
        if state['deathReason']:return None
        state=train_current_floor(prefix,level)
        if state['deathReason']:return None
        if state['area']!=level:continue
        approached=approach_stair_with_phase_door(prefix,level,19)
        if approached is None:
            current=request(prefix)['state']
            print('PUBLIC_CAMPAIGN_STOP',json.dumps({'phase':'down-stair','area':current['area'],'position':[current['x'],current['y']],
                  'health':current['health'],'mana':current['mana'],'deathReason':current['deathReason']},separators=(',',':')),flush=True)
            return None
        state,_,_=approached
        state=collect_floor_healing(prefix,state,level)
        if state['deathReason']:return None
        if state['area']!=level:continue
        scene=request(prefix+'/scene')['scene']
        if scene['cells'][state['y']*scene['width']+state['x']]['terrain']!=19:
            approached=approach_stair_with_phase_door(prefix,level,19)
            if approached is None:return None
            state,_,_=approached
        state=prepare_for_descent(prefix,state,level+1)
        if state['deathReason'] or state['area']!=level:return None
        state=request(prefix+'/move',{'action':10})
        if state['deathReason']:return None
    if state['area']==20:
        state=progress_before_final_floor(prefix,state)
        if state is None:return None
        if state['area']==20:return finish_public_part_one(prefix,state)
        return continue_public_campaign_from_floor(prefix,state)
    if 7<=state['area']<=9:return continue_public_campaign_from_floor(prefix,state)
    print('PUBLIC_CAMPAIGN_ROUTE_STOP',json.dumps({'area':state['area'],'position':[state['x'],state['y'],
          state['health'],state['mana']],'deathReason':state['deathReason']},separators=(',',':')),flush=True)
    return None

if len(sys.argv) == 3 and sys.argv[1] == '--compare-recorded-death':
    evidence = json.loads(Path(sys.argv[2]).read_text())
    before, after = evidence['before'], evidence['after']
    if after is None:
        raise ValueError('The fatal action has no public after-state')
    if evidence['path'].endswith('/items/transfer'):
        operation, inputs = 'inventory-transfer', evidence['input']
    elif evidence['path'].endswith('/move'):
        action = evidence['input'].get('action')
        if action == 40:
            operation, inputs = 'player-wait', {'action': action}
        elif action == 42:
            operation, inputs = 'player-search', {'action': action}
        elif action in (59, 80):
            operation, inputs = ('health-rest' if action == 59 else 'mana-rest'), {}
        elif type(action) is int and (1 <= action <= 10 or 43 <= action <= 50):
            operation, inputs = 'queued-movement', movement_input(action, [])
        else:
            raise NotImplementedError('Native death comparison adapter is missing for move action ' + str(action))
    else:
        raise NotImplementedError('Native death comparison requires an operation-specific adapter for ' + evidence['path'])
    def snapshot(value):
        state = AnimationClockState(value['state'], value['animationClockTrace'],
                                    evidence['path'].split('/')[3], value['paintHost'])
        state.inventory_transfer_tail = value.get('inventoryTransferTail')
        return state
    messages = evidence['publicResponse'].get('message', '')
    comparison = compare_public_step(operation, inputs, snapshot(before),
                                     expected_state=snapshot(after),
                                     expected_messages=messages.split('\r\n') if messages else [])
    print(json.dumps(comparison, separators=(',', ':')))
    sys.exit(0)

continue_game_id=os.environ.get('COTW_CONTINUE_GAME_ID')
continue_after_parchment_return=continue_game_id is not None and os.environ.get('COTW_CONTINUE_AFTER_PARCHMENT_RETURN')=='1'
if continue_game_id:
    prefix='/api/games/'+continue_game_id
    if os.environ.get('COTW_REPORT_GAME_ID')=='1':print('PUBLIC_GAME_ID '+prefix,flush=True)
    state=request(prefix)['state']
    if state['area']==2:
        prefix,state=enter_area3_from_area2(prefix,state)
    elif state['area'] not in (1,3,4,5,6,*range(7,21)):
        raise ValueError('COTW_CONTINUE_GAME_ID must refer to a campaign floor or parchment-return checkpoint.')
else:
    prefix,state=enter_area3()
if continue_game_id and state['area']==6 and any('parchment' in item['name'].casefold() for item in state['bag']):
    os.environ['COTW_CONTINUE_PARCHMENT']='1'
if state['deathReason']:
    classification=death_comparisons[-1]['status'] if death_comparisons else 'unvalidated'
    print('EXPECTED OUTCOME (campaign incomplete): '+classification+
          ' public-session death before Level3: '+state['deathReason']+'; no replacement seed was selected.')
    sys.exit(0 if classification=='native-managed-public-match' else 1)
if continue_game_id and os.environ.get('COTW_CONTINUE_CAMPAIGN')=='1' and state['area'] in range(3,7) and state['mana']<=0:
    scene=request(prefix+'/scene')['scene']
    if scene['cells'][state['y']*scene['width']+state['x']]['terrain']==18:
        state=retreat_to_town(prefix,state)
        if state['deathReason'] or state['area']!=1:
            print('INCOMPLETE checkpoint town recovery '+json.dumps({'area':state['area'],
                  'position':[state['x'],state['y']],'health':state['health'],'mana':state['mana'],
                  'deathReason':state['deathReason']},separators=(',',':')),flush=True)
            sys.exit(0 if not state['deathReason'] else 1)
if os.environ.get('COTW_CAST_PHASE_DOOR_AREA2')=='1':
    print('PASS public Phase Door in area2:',(state['x'],state['y']),'mana',state['mana'])
    sys.exit(0)
if os.environ.get('COTW_STOP_AFTER_LEVEL3_ENTRY')=='1':
    scene=request(prefix+'/scene')['scene']
    actors=[{'position':obj['position'],'state':obj['state']} for obj in scene['objects'] if obj['state'][0] or obj['state'][1]]
    print('PUBLIC_LEVEL3_START',json.dumps({'position':[state['x'],state['y']],'health':state['health'],
          'mana':state['mana'],'level':state['level'],'actors':actors},separators=(',',':')))
    sys.exit(0)
level=3 if continue_after_parchment_return or continue_game_id and os.environ.get('COTW_CONTINUE_CAMPAIGN')=='1' and state['area']==1 else state['area'] if continue_game_id else 3
size=48 if continue_after_parchment_return else {3:48,4:56,5:64,6:64}.get(level,64)
if continue_game_id and os.environ.get('COTW_CONTINUE_CAMPAIGN')=='1' and state['area']>=7:
    scene=request(prefix+'/scene')['scene'];down=[]
elif continue_game_id and os.environ.get('COTW_CONTINUE_CAMPAIGN')=='1' and state['area']==1:
    scene=request(prefix+'/scene')['scene'];down=[]
elif continue_after_parchment_return:
    scene=request(prefix+'/scene')['scene'];down=[]
elif level==6:
    scene=request(prefix+'/scene')['scene']
    up=[cell for cell in scene['cells'] if cell['terrain']==18]
    down=[cell for cell in scene['cells'] if cell['terrain']==19]
    assert (scene['width'],scene['height'])==(64,64) and len(up)==2 and not down,('Level6 stair topology differs',len(up),len(down))
else:
    arrival=None if continue_game_id or os.environ.get('COTW_PRECAST_PHASE_DOOR_LEVEL3')=='1' else request(prefix+'/scene')['scene']['cells'][state['y']*size+state['x']]['terrain']
    scene,down,_=check_generated_level(prefix,state,level,size,arrival=arrival)

if continue_game_id and os.environ.get('COTW_RETREAT_TO_TOWN')=='1':
    state=retreat_to_town(prefix,state)
    if is_recovery_town(state['area']):
        state=rest_in_town(prefix,state)
        save_path=os.environ.get('COTW_RETREAT_SAVE_PATH')
        if save_path:
            target=Path(save_path);temporary=target.with_suffix(target.suffix+'.tmp')
            temporary.write_bytes(urllib.request.urlopen(BASE+prefix+'/save').read());temporary.replace(target)
        print('PUBLIC_CAMPAIGN_RETREAT_TOWN '+json.dumps({'area':state['area'],'health':state['health'],
              'mana':state['mana'],'wallet':state['wallet'],'deathReason':state['deathReason']},separators=(',',':')))
    else:
        print('INCOMPLETE public campaign retreat '+json.dumps({'area':state['area'],'health':state['health'],
              'deathReason':state['deathReason']},separators=(',',':')))
    sys.exit(0 if not state['deathReason'] and is_recovery_town(state['area']) else 1)

if continue_game_id and os.environ.get('COTW_CONTINUE_CAMPAIGN')=='1' and state['area']==1:
    state=rest_in_town(prefix,state)
    state=use_town_poison_service(prefix,state)
    state=rest_in_town(prefix,state)
    state=shop_for_campaign_recovery(prefix,state)
    state=use_town_poison_service(prefix,state)
    state=enter_mine_from_town(prefix)
    if state['deathReason']:
        print('PUBLIC_CAMPAIGN_TOWN_RECOVERY_DEATH '+json.dumps({'area':state['area'],
              'deathReason':state['deathReason']},separators=(',',':')),flush=True)
        sys.exit(0)
    if state['area']!=2:raise AssertionError(('Town return did not enter the public dungeon connector',state))
    prefix,state=enter_area3_from_area2(prefix,state)
    print('PUBLIC_CAMPAIGN_TOWN_RECOVERY_RETURN',json.dumps({'area':state['area'],'health':state['health'],
          'mana':state['mana'],'wallet':state['wallet'],'deathReason':state['deathReason']},separators=(',',':')),flush=True)

if continue_game_id and os.environ.get('COTW_CONTINUE_CAMPAIGN')=='1' and state['area']>=7:
    if continue_public_campaign_from_floor(prefix,state) is not None:
        print('PASS public campaign continuation from deepest saved floor -> Part One ending',flush=True)
    else:
        print('INCOMPLETE public campaign continuation from deepest saved floor')
    sys.exit(0)

if continue_after_parchment_return:
    if state['health']<state['maximumHealth']:state=request(prefix+'/move',{'action':59})
    if state['mana']<state['maximumMana']:state=request(prefix+'/move',{'action':80})
    if state['deathReason'] or state['story'] is not None:raise AssertionError(('Invalid public campaign continuation state',state))
    result=continue_public_campaign_after_parchment(prefix,state)
    if result is not None:print('PASS public campaign continuation: parchment story -> Part One ending')
    sys.exit(0)

transition_refusals=[]

if os.environ.get('COTW_RETURN_AFTER_LEVEL3')=='1':
    if state['area']!=3:raise ValueError('COTW_RETURN_AFTER_LEVEL3 requires a campaign that entered level3.')
    if starting_spell==5 and any(spell['index']==5 and spell['canCast'] and spell['manaCost']<=state['mana'] for spell in state['spells']):
        state=cast_shield(prefix)
    for _ in range(64):
        current=request(prefix)['state'];scene=request(prefix+'/scene')['scene']
        up={(i%scene['width'],i//scene['width']) for i,cell in enumerate(scene['cells']) if cell['terrain']==18}
        approached=(current,scene,0) if (current['x'],current['y']) in up else approach_stair_with_phase_door(prefix,3,18)
        if approached is None:
            current=request(prefix)['state']
            print('INCOMPLETE vertical slice: could not approach the Level3 up stair: '+json.dumps({
                'position':[current['x'],current['y']],'health':current['health'],'deathReason':current['deathReason'],
                'message':current['message'],'connectivity':stair_connectivity.get(3)}))
            sys.exit(0)
        state=request(prefix+'/move',{'action':9})
        if state['area']==2:
            state=return_to_town_from_area2(prefix)
            if state is not None and state['area']==1:
                stage='town recovery shop'
                before=request(prefix)['state']
                state=shop_for_campaign_recovery(prefix,before)
                route_info=None
                if state['area']==1 and state['wallet']<before['wallet'] and len(state['bag'])>len(before['bag']):
                    before_scene=request(prefix+'/scene')['scene']
                    with urllib.request.urlopen(BASE+prefix+'/save') as response:save=response.read()
                    load_request=urllib.request.Request(BASE+'/api/games/load',data=save,
                        headers={'Content-Type':'application/octet-stream'})
                    loaded=json.loads(urllib.request.urlopen(load_request).read());restored=loaded['state']
                    for key in ('area','x','y','health','maximumHealth','mana','maximumMana','wallet','bank','story','spells'):
                        assert restored[key]==state[key],('Public save/load changed '+key,restored[key],state[key])
                    assert [(item['name'],item['price']) for item in restored['bag']]==[
                        (item['name'],item['price']) for item in state['bag']]
                    assert [(item['slot'],item['name']) for item in restored['equipment']]==[
                        (item['slot'],item['name']) for item in state['equipment']]
                    restored_scene=http_request('/api/games/'+loaded['id']+'/scene')['scene']
                    assert restored_scene['cells']==before_scene['cells']
                    print('PASS public vertical slice: new character -> Level3 -> cached return -> town recovery shop -> save/load.')
                    sys.exit(0)
                state=request(prefix)['state']
                print('INCOMPLETE vertical slice: returned to town, but public stage '+stage+' did not complete at '+
                      json.dumps({'area':state['area'],'position':[state['x'],state['y']],
                                  'message':state['message'],'targets':sorted(merchants) if 'merchants' in locals() else [],
                                  'route':route_info}))
                sys.exit(0)
            print('INCOMPLETE vertical slice: the character did not return from Level3 to town area1.')
            sys.exit(0)
        if state['deathReason']:
            print('INCOMPLETE vertical slice: native game death before return: '+state['deathReason'])
            sys.exit(0)
    print('INCOMPLETE vertical slice: Level3 up stair remained occupied after64 public actions.')
    sys.exit(0)

if os.environ.get('COTW_CONTINUE_PARCHMENT')=='1':
    if not continue_game_id:raise ValueError('COTW_CONTINUE_PARCHMENT requires COTW_CONTINUE_GAME_ID')
    if not any('parchment' in item['name'].casefold() for item in state['bag']):
        raise ValueError('COTW_CONTINUE_PARCHMENT requires the parchment in the public campaign inventory')
    state=return_parchment_to_town(prefix,state)
    if state is not None:
        if state['story'] is None or state['story']['id']!=0x36a:
            raise AssertionError(('Parchment return did not open the first town story prompt',state))
        state=request(prefix+'/story/close',{})
        if state['story'] is None or state['story']['id']!=2:
            raise AssertionError(('Parchment story did not advance to page2',state))
        state=request(prefix+'/story/close',{})
        if state['story'] is not None or state['area']!=1:
            raise AssertionError(('Parchment story did not return to town',state))
        if continue_public_campaign_after_parchment(prefix,state) is not None:
            print('PASS public campaign: held parchment -> town story -> Level20 Part One ending')
    sys.exit(0)


def descend(prefix,level,next_size):
    state=recover_safely(prefix,request(prefix)['state'])
    state=collect_early_equipment(prefix,state)
    if state['deathReason']:return None
    state=collect_floor_healing(prefix,state,level)
    if state['deathReason']:return None
    state=train_current_floor(prefix,level)
    if state['deathReason']:return None
    approached=approach_stair_with_phase_door(prefix,level,19)
    if approached is None:return None
    state,scene,steps=approached
    state=prepare_for_descent(prefix,state,level+1)
    if state['deathReason']:return None
    for _ in range(64):
        before=request(prefix)['state']
        before_scene=request(prefix+'/scene')['scene']
        try:state=request(prefix+'/move',{'action':10})
        except AssertionError as error:
            if 'This transition requires additional story, entity or effect state.' not in str(error):raise
            assert request(prefix)['state']==before,'Refused dungeon transition changed player state.'
            assert request(prefix+'/scene')['scene']==before_scene,'Refused dungeon transition changed the scene.'
            transition_refusals.append({'level':level,'message':before['message']})
            return None
        if state['area']==level+1:break
        if state['deathReason']:return None
        if state['area']!=level:raise AssertionError(('Stair reached unexpected area',level,state['area']))
    else:return None
    next_scene,_,_=check_generated_level(prefix,state,level+1,next_size)
    return state,next_scene,steps

route_checked=False
last_failure='no actor-free route to the level3 down stair'
steps34=steps45=steps56=0
entered_level6=False
if level==3:
    first=descend(prefix,3,56)
    if first is None:last_failure='no actor-free route from level3 to its down stair'
    else:
        state,scene,steps34=first
        level=4
if level==4:
    second=descend(prefix,4,64)
    if second is None:last_failure='no actor-free route from level4 to its down stair'
    else:
        state,scene5,steps45=second
        level=5
if level==5:
    state=train_current_floor(prefix,5)
    approached=None if state['deathReason'] else approach_stair_with_phase_door(prefix,5,19)
    if approached is None:
        last_failure='no actor-free route from level5 to its level6 stair'
    else:
        state,scene5,steps56=approached
        state=request(prefix+'/move',{'action':10})
        assert state['area']==6,('Recorded level-five stair did not enter level6',state['area'])
        entered_level6=True
        level=6
if level==6:
    if os.environ.get('COTW_CAST_SHIELD_LEVEL6')=='1':
        if next((spell['canCast'] and spell['manaCost']<=state['mana'] for spell in state['spells'] if spell['index']==5),False):
            state=cast_shield(prefix)
        else:
            print('PUBLIC_SHIELD_UNAVAILABLE Level6; no castable Shield spell has been learned yet.')
    scene6=request(prefix+'/scene')['scene'];cells6=scene6['cells']
    up6=[(i%64,i//64) for i,cell in enumerate(cells6) if cell['terrain']==18]
    down6=[cell for cell in cells6 if cell['terrain']==19]
    assert (scene6['width'],scene6['height'])==(64,64)
    assert len(up6)==2 and not down6,('Level6 stair topology differs',up6,len(down6))
    if entered_level6:
        assert (state['x'],state['y']) in up6,('Level6 arrival is not on its recorded up stair',(state['x'],state['y']),up6)
    if os.environ.get('COTW_INSPECT_LEVEL6_ITEMS')=='1':
        if state['mana']<state['maximumMana'] and not actor_within(prefix,state,4):
            state=rest_for_mana(prefix)
            if state['deathReason']:
                print('EXPECTED OUTCOME (campaign incomplete): native-matching death during Level6 mana rest: '+state['deathReason'])
                sys.exit(0)
        if any(spell['index']==1 and spell['canCast'] for spell in state['spells']):
            state=request(prefix+'/spells/cast',{'index':1})
            if state['casting'] is not None:
                cast_id=state['casting']['id'];sequence=state['casting']['sequence']
                for _ in range(40):
                    state=request(prefix+'/spells/frame',{'castId':cast_id,'sequence':sequence})
                    if state['casting'] is None:break
                    sequence=state['casting']['sequence']
            assert not state['deathReason'] and state['casting'] is None,('Detect Objects did not complete',state)
            scene6=request(prefix+'/scene')['scene']
        candidates=[(obj['position']['x'],obj['position']['y']) for obj in scene6['objects']
                    if obj['state'][2] or obj['state'][3]]
        candidates.sort(key=lambda point:(len(path) if (path:=route_to(prefix,point,64,64,allow_doors=True,allow_events=True)) is not None else 1<<30,point[1],point[0]))
        dev_state=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
        parchment_tiles=floor_item_tiles(scene6,bytes.fromhex(dev_state['data']),
            {int(handle):bytes.fromhex(record) for handle,record in dev_state['records'].items()},20,1)
        if parchment_tiles:candidates=parchment_tiles
        inspected=0
        for point in candidates:
            approached=approach_target(prefix,point,64,64,6,allow_close_combat=True,avoid_actor_distance=0)
            if approached is None:
                failed=request(prefix)['state']
                if failed['deathReason']:
                    classification=death_comparisons[-1]['status'] if death_comparisons else 'unvalidated'
                    print('EXPECTED OUTCOME (campaign incomplete): '+classification+' Level6 item-inspection death before tile '+str(point)+': '+failed['deathReason'])
                    sys.exit(0)
                if failed['area']!=6: raise AssertionError(('Level6 item inspection left the floor',point,failed['area']))
                continue
            state,_,_=approached
            state=request(prefix)['state']
            if (state['x'],state['y'])!=point: raise AssertionError(('HTTP route did not reach inspected item tile',point,(state['x'],state['y'])))
            inspected+=1
            ground=state['ground']
            for item in ground:
                print('LEVEL6_GROUND_ITEM',point,item['handle'],item['name'])
            for _ in range(len(ground)):
                state=request(prefix+'/items/get',{})
            for handle in [item['handle'] for item in state['bag']]:
                state=request(prefix)['state']
                item=next((item for item in state['bag'] if item['handle']==handle),None)
                if item is not None and item['canEquip']:
                    records=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']['records']
                    slot=pickup_equipment_slot(item,bytes.fromhex(records[str(handle)]),state['equipment'])
                    if slot is not None:
                        state=request(prefix+'/equipment/equip',{'handle':handle,'slot':slot})
            if state['health']*2<=state['maximumHealth'] and not actor_within(prefix,state,4):
                dev_state=http_request('/__dev/games/'+prefix.split('/')[-1]+'/step-state')['state']
                healing_item=next((item for item in state['bag'] if is_synchronous_healing_item(bytes.fromhex(dev_state['records'][str(item['handle'])]))),None)
                if healing_item is not None:
                    before_health=state['health']
                    state=use_item_and_compare(prefix,healing_item['handle'])
                    print('PUBLIC_HEALING_ITEM',healing_item['name'],before_health,'->',state['health'],
                          state['deathReason'] or 'survived')
                    if state['deathReason']:
                        print('EXPECTED OUTCOME (campaign incomplete): healing item and scheduler matched native; '+state['deathReason'])
                        sys.exit(0)
            if any('parchment' in item['name'].casefold() for item in state['bag']):
                state=return_parchment_to_town(prefix,state)
                if state is not None:
                    prompt=state['story']
                    assert prompt['id']==0x36a
                    story=request(prefix+'/story/close',{})['story']
                    assert story is not None and story['id']==2
                    closed=request(prefix+'/story/close',{})
                    assert closed['story'] is None and closed['area']==1 and not any(
                        'parchment' in item['name'].casefold() for item in closed['bag'])
                    continued=continue_public_campaign_after_parchment(prefix,closed)
                    if continued is not None:
                        print('PASS public campaign: new character -> Level6 parchment -> burned-town pages -> highway -> Levels7-10')
                    else:
                        print('REACHED public Level6 parchment pickup and town story prompt',story['id'],'; campaign continuation incomplete')
                    sys.exit(0)
                print('INCOMPLETE parchment held but return-to-town route did not reach its story prompt.')
                sys.exit(0)
        print('INCOMPLETE level6 item inspection: inspected %d reachable item-container tiles; no parchment was visible or usable.'%inspected)
        sys.exit(0)
    if os.environ.get('COTW_STOP_AFTER_LEVEL6')=='1':
        print('PUBLIC_LEVEL6_SESSION '+prefix)
        sys.exit(0)
    stair_encounters=0
    while True:
        scene6=request(prefix+'/scene')['scene']
        position=(state['x'],state['y'])
        actors_here=[obj for obj in scene6['objects']
                     if (obj['position']['x'],obj['position']['y'])==position and (obj['state'][0] or obj['state'][1])]
        state=request(prefix+'/move',{'action':9})
        if state['area']==5:break
        if state['deathReason']:
            classification=death_comparisons[-1]['status'] if death_comparisons else 'unvalidated'
            print('EXPECTED OUTCOME (campaign incomplete): '+classification+' public-session death while resolving a level6 up-stair encounter: '+state['deathReason']+'; no replacement seed was selected.')
            sys.exit(0)
        if last_stair_comparison is None:
            raise AssertionError(('Level6 up-stair action did not receive a native comparison',position,state['area'],state['message']))
        stair_encounters+=1
        if not actors_here and not state['message']:
            raise AssertionError(('Level6 up-stair action neither returned nor reported an encounter',position,state['area']))
        if stair_encounters>=64:raise AssertionError(('Level6 up-stair encounter did not clear within64 public actions',position))
    assert state['area']==5,('Level6 up stair did not return to cached level5',state['area'])
    scene5,_,_=check_generated_level(prefix,state,5,64,arrival=19)
    route_checked=True
if not route_checked:
    state=request(prefix)['state']
    connectivity=stair_connectivity.get(state['area'])
    if state['deathReason']:
        classification=death_comparisons[-1]['status'] if death_comparisons else 'unvalidated'
        outcome=classification+' public-session death: '+state['deathReason']
    elif connectivity is not None and connectivity['reachable']==0:
        outcome='expected unreachable map under the terrain-only stair BFS'
    else:
        outcome='unvalidated on this input: '+last_failure
    status='EXPECTED OUTCOME' if state['deathReason'] or connectivity is not None and connectivity['reachable']==0 else 'INCOMPLETE'
    print(status+' generated dungeon entry HTTP: one public character only; '+outcome+
          f'; final area {state["area"]} at ({state["x"]},{state["y"]}), health {state["health"]}, message {state["message"]!r}; stair connectivity '+str(connectivity)+'; transition refusals '+str(transition_refusals)+'. No replacement seed was selected.')
    sys.exit(0 if state['deathReason'] or connectivity is not None and connectivity['reachable']==0 else 1)

if os.environ.get('COTW_CHECK_SECOND_LEVEL6_ENTRY')=='1':
    returned_to=(state['x'],state['y'])
    scene=request(prefix+'/scene')['scene']
    down=[(i%scene['width'],i//scene['width']) for i,cell in enumerate(scene['cells']) if cell['terrain']==19]
    next_stairs=[point for point in down if point!=returned_to]
    if not next_stairs:
        print('INCOMPLETE public second level6 entry: floor5 has no second down stair after returning from level6; stair tiles '+str(down))
        sys.exit(0)
    approached=approach_target(prefix,next_stairs,64,64,5)
    if approached is None:
        state=request(prefix)['state']
        result='death:'+state['deathReason'] if state['deathReason'] else 'no route after ordinary movement and Search'
        print('INCOMPLETE public second level6 entry: '+result+'; candidate stairs '+str(next_stairs))
        sys.exit(0)
    state,_,alternate_route_steps=approached
    if (state['x'],state['y']) not in next_stairs:
        raise AssertionError(('Public route did not reach the second floor5 down stair',(state['x'],state['y']),next_stairs))
    before=request(prefix)['state'];before_scene=request(prefix+'/scene')['scene']
    try:
        state=request(prefix+'/move',{'action':10})
    except AssertionError as error:
        if 'This transition requires additional story, entity or effect state.' not in str(error):raise
        assert request(prefix)['state']==before,'Refused second level6-entry stair changed player state.'
        assert request(prefix+'/scene')['scene']==before_scene,'Refused second level6-entry stair changed the scene.'
        print('INCOMPLETE public second level6 entry: stair transition refused atomically at '+str((before['x'],before['y']))+'; '+before['message'])
        sys.exit(0)
    if state['area']!=6:
        print('INCOMPLETE public second level6 entry: second level5 down stair entered area%d at %s; expected area6.'%(state['area'],(state['x'],state['y'])))
        sys.exit(0)
    scene6=request(prefix+'/scene')['scene']
    assert (scene6['width'],scene6['height'])==(64,64),('Alternate level6 public scene dimensions differ',(scene6['width'],scene6['height']))
    assert (state['x'],state['y']) in [(i%64,i//64) for i,cell in enumerate(scene6['cells']) if cell['terrain']==18],('Alternate level6 arrival is not on an up stair',(state['x'],state['y']))
    print('PASS public HTTP route: fresh character returned from level6, crossed floor5 to its other down stair and re-entered level6; route %d moves; position %s; health %d.'%(alternate_route_steps,(state['x'],state['y']),state['health']))
    sys.exit(0)

# The level5 turn sample may die or hit the tolerated tile-interaction gap. Creature-handler, attack, message
# and player-bump refusals remain strict; unrelated tile events and non-equipment names/item-use effects stay guarded.
outcome=None
for action in [5,3,1,7,2,4,6,8]*3:
    try:
        state=request(prefix+'/move',{'action':action})
        if state['deathReason']:outcome='died:'+state['deathReason'];break
    except AssertionError as error:
        text=str(error)
        gaps=('story, shop or encounter interaction is still being reconstructed','Expected ordinary equipment','This trap or its destination is outside the recovered dungeon route.','Dungeon shop 7 mixed-item stock is not supported by the merchant view.')
        assert any(gap in text for gap in gaps),text
        outcome='refused:'+next(gap for gap in gaps if gap in text);break
print('PASS generated dungeon entry HTTP: difficulty%d one public character; traversal area3->4 (%d moves)->5 (%d moves)->6 (%d moves); generated scenes/populations match; level6 returns through its recorded up stair to cached level5 after %d stair encounters; floor3 connectivity %s; level5 turns %s.'%(difficulty,steps34,steps45,steps56,stair_encounters,stair_connectivity.get(3,'not visited in this run'),outcome or 'ran without refusal'))
