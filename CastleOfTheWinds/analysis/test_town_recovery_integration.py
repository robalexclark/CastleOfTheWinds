"""Controller integration only: no HTTP game actions or captures."""
import ast
from collections import deque
import contextlib
import copy
import gzip
import io
import json
import struct
import subprocess
from unittest.mock import patch
from campaign_route_rules import choose_empty_protection_upgrade, preferred_equipment_slots, pickup_equipment_slot, DIRECTIONS, native_depth, AnimationClockState, campaign_training_complete
from pathlib import Path
import unittest
import campaign_route_rules as rules
from campaign_route_rules import campaign_recovery_sale_candidate, is_synchronous_healing_item, is_mana_restoration_item, is_cure_poison_item, campaign_church_service, campaign_training_target, is_recovery_town, town_service_events

SOURCE=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
FUNCTIONS={node.name:node for node in ast.parse(SOURCE).body if isinstance(node,ast.FunctionDef)}
def actual(name, **namespace):
    namespace.setdefault('bolt_path_clear',rules.bolt_path_clear)
    namespace.setdefault('final_floor_resources_ready',rules.final_floor_resources_ready)
    namespace.setdefault('final_floor_boss_wounded',set())
    if name=='retreat_final_floor_for_recovery':
        namespace.setdefault('avoid_hrungnir_stair_companion',lambda prefix,state:state)
        namespace.setdefault('recover_before_hrungnir_locally',lambda prefix,state:state)
        namespace.setdefault('recover_safely',lambda prefix,state:state)
        namespace.setdefault('walk_to_final_floor_safe_recovery',lambda *a,**k:None)
        namespace.setdefault('training_actor_state',lambda *a:(None,None,None))
        namespace.setdefault('eligible_training_actor_profiles',lambda *a:[])
    if name=='finish_public_part_one':
        namespace.setdefault('find_hrungnir',rules.find_hrungnir)
        namespace.setdefault('north_passage_steps',rules.north_passage_steps)
        namespace.setdefault('final_floor_retreat_resume_attempted',set())
        namespace.setdefault('stage_toward_final_boss',lambda prefix,state,handle:state)
        namespace.setdefault('final_floor_reentry_attempted',{'test'})
        namespace.setdefault('final_floor_last_retreat_attempted',{'test'})
        namespace.setdefault('final_floor_boss_health',{})
        namespace.setdefault('final_floor_progress_reentry_attempted',{'test'})
        namespace.setdefault('ranged_actor_can_interrupt_rest',lambda *a:False)
        namespace.setdefault('training_actor_state',lambda *a:(None,None,None))
        namespace.setdefault('eligible_training_actor_profiles',lambda *a:[])
    if name=='approach_target':
        namespace.setdefault('actor_safe',rules.actor_safe)
        namespace.setdefault('http_request',lambda *a:{'state':{'records':{}}})
        namespace.setdefault('uncured_adjacent_poisoner',lambda *a:False)
    if name=='fight_route_blocker':
        namespace.setdefault('http_request',lambda *a:{'state':{'records':{}}})
        namespace.setdefault('uncured_adjacent_poisoner',lambda *a:False)
        namespace.setdefault('directions',DIRECTIONS)
    if name=='enter_area3_from_area2':namespace.setdefault('collect_early_equipment',lambda prefix,state:state)
    namespace.setdefault('early_melee_training',rules.early_melee_training)
    namespace.setdefault('campaign_training_profiles',rules.campaign_training_profiles)
    if name=='request':
        namespace.setdefault('uncured_adjacent_poisoner',rules.uncured_adjacent_poisoner)
        namespace.setdefault('melee_immune_target',rules.melee_immune_target)
    if name=='shop_at_open_campaign_merchant':namespace.setdefault('choose_weapon_upgrade',rules.choose_weapon_upgrade)
    if name=='shop_at_open_campaign_merchant':namespace.setdefault('prepare_early_melee_equipment',lambda prefix,state:(state,[]))
    if name=='progress_before_final_floor':
        data=bytearray(65536);struct.pack_into('<H',data,0x3d88+20*36,8)
        namespace.setdefault('http_request',lambda path:{'state':{'data':data.hex()}})
        namespace.setdefault('native_depth',native_depth)
        namespace.setdefault('campaign_training_complete',campaign_training_complete)
    exec(compile(ast.Module(body=[FUNCTIONS[name]],type_ignores=[]),'<actual-controller>','exec'),namespace)
    return namespace[name]

def recorded_scene(data,records):
    cells=[];objects=[]
    for i in range(4096):
        offset=0xce2+3*i;terrain,flags,obj=data[offset:offset+3]
        cells.append(dict(terrain=terrain,flags=flags,objectIndex=obj))
        if obj:
            handle=int.from_bytes(data[0x4960+obj*2:0x4962+obj*2],'little');record=records.get(handle)
            if record and len(record)==8:
                objects.append(dict(index=obj,position=dict(x=i%64,y=i//64),state=list(record)))
    return dict(width=64,height=64,cells=cells,objects=objects)

def graphics():
    result=bytearray(0x600);result[0x10e+4]=0x80;result[0x10f+4]=7
    result[0x10e+8]=0x80;result[0x10f+8]=11
    return result

def scene():
    def obj(index,event,x,y):return {'index':index,'state':[0,0,0,0,0,event<<2,0,0],'position':{'x':x,'y':y}}
    result={'width':31,'height':27,'objects':[obj(1,17,2,4),obj(2,16,6,8),obj(3,18,9,10),obj(4,5,13,15),obj(5,2,17,19),obj(6,8,22,10)]}
    result['cells']=[{'terrain':1,'flags':0,'objectIndex':0} for _ in range(31*27)]
    for item in result['objects']:result['cells'][item['position']['y']*31+item['position']['x']]={'terrain':1,'flags':1,'objectIndex':item['index']}
    return result

class TownRecoveryIntegrationTest(unittest.TestCase):
    def test_recorded_stair_ignores_unused_container_slots_but_stays_strict(self):
        with gzip.open(Path(__file__).parent/'recovery/episode-1-area17-to16-empty-container.json.gz','rt') as f:
            fixture=json.load(f)
        namespace=dict(vars(rules),json=json,struct=struct,subprocess=subprocess,
            ANALYSIS=Path(__file__).parent,test_now='1993-08-08T14:22:09Z',step_comparison_diagnostic={},
            prepare_target_comparison_state=lambda operation,inputs,state:state)
        exec(compile(ast.Module(body=[FUNCTIONS['_compare_public_step']],type_ignores=[]),
                     '<actual-public-comparator>','exec'),namespace)
        before=rules.PaintHostState(fixture['state'],fixture['beforePaintHost'])
        def replay(native):
            responses=[subprocess.CompletedProcess([],0,json.dumps(x),'') for x in (native,fixture['managed'])]
            with patch.object(subprocess,'run',side_effect=responses):
                return namespace['_compare_public_step']('queued-movement',fixture['input'],before)
        self.assertEqual(replay(fixture['native'])['status'],'native-managed-match')
        changed=copy.deepcopy(fixture['native']);data=bytearray.fromhex(changed['state']['data'])
        data[0x4d14]^=1;changed['state']['data']=data.hex()
        with self.assertRaisesRegex(AssertionError,'gameplay-data mismatch'):replay(changed)
        changed=copy.deepcopy(fixture['native']);records=changed['state']['records']
        record=bytearray.fromhex(records['24604']);record[0]^=1;records['24604']=record.hex()
        with self.assertRaisesRegex(AssertionError,'logical-(record|container) mismatch'):replay(changed)

    def test_recorded_landing_keeps_shield_instead_of_topping_up_mana(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-active-shield-mana-rest.json.gz','rt') as f:
            fixture=json.load(f)
        landing,dev=fixture['state'],fixture['dev'];player=dict(landing,mana=21);calls=[]
        handle,raw=next((int(h),bytes.fromhex(r)) for h,r in dev['records'].items()
                        if len(bytes.fromhex(r))>34 and bytes.fromhex(r)[1]==74)
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=raw[23],y=raw[22]),
                  state=[handle&255,handle>>8,0,0])])
        def approach(*args,**kwargs):
            calls.append('approach')
            if len(calls)>1:raise StopIteration('retried with Shield')
            return None
        def phase(prefix):player.update(landing);return player
        finish=actual('finish_public_part_one',
            request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            collect_floor_healing=lambda prefix,state,level:state,http_request=lambda path:dict(state=dev),
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),nearest_campaign_target_order=lambda targets,*a:list(targets),
            approach_target=approach,cast_phase_door=phase,recover_safely=lambda prefix,state:state,
            rest_for_mana=lambda *a:self.fail('Rest expired an active Shield'))
        with self.assertRaisesRegex(StopIteration,'retried with Shield'):finish('/api/games/test',player)
        self.assertEqual(player['mana'],15)

    def test_unreachable_boss_stages_before_phase_door(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        calls=[]
        def stage(prefix,state,handle):
            calls.append('stage');state['x']=49;return state
        def approach(*args,**kwargs):
            calls.append('approach')
            if len(calls)>1:raise StopIteration('retry after staging')
            return None
        finish=actual('finish_public_part_one',
            request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            actor_within=lambda *a:False,collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda *a:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),nearest_campaign_target_order=lambda targets,*a:list(targets),
            approach_target=approach,stage_toward_final_boss=stage,
            cast_phase_door=lambda *a:self.fail('Relocated before staging'))
        with self.assertRaisesRegex(StopIteration,'retry after staging'):finish('/api/games/test',player)
        self.assertEqual(calls,['approach','stage','approach'])

    def test_shielded_ogre_landing_reaches_clear_opening_shot(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-ogre-opening.json.gz','rt') as f:
            fixture=json.load(f)
        player=fixture['player']
        frames=iter(fixture['frames'])
        actions=[]
        def advance():
            nonlocal dev,view
            dev=next(frames)
            data=bytes.fromhex(dev['data'])
            player.update(x=data[0x4d1d],y=data[0x4d1c],health=data[0x4cfc])
            view=recorded_scene(data,{int(k):bytes.fromhex(v) for k,v in dev['records'].items()})
            return player
        dev=view=None
        advance()
        def read(path,body=None,**kwargs):
            if body is None:return dict(scene=view)
            self.assertTrue(kwargs['withdrawal'])
            actions.append(body['action'])
            self.assertEqual(actions,[6,7,7,7,7][:len(actions)])
            return advance()
        def nearby(prefix,state,radius):
            return not rules.actor_safe((state['x'],state['y']),[(o['position']['x'],o['position']['y'])
                for o in view['objects'] if any(o['state'][:2])],radius)
        shots=[]
        def cast(prefix,point,index):
            shots.append((point,index))
            return player
        stage=actual('stage_toward_final_boss',request=read,actor_within=nearby,directions=DIRECTIONS,
            http_request=lambda *a:dict(state=dev),graphics=graphics(),has_player_shield=rules.has_player_shield,
            uncured_adjacent_poisoner=rules.uncured_adjacent_poisoner,
            actor_safe=rules.actor_safe,map_target_in_view=rules.map_target_in_view,cast_targeted_spell=cast)
        for change in (dict(mana=1),dict(spells=[]),dict(health=35)):
            stage('/game',dict(player,**change),24636)
            self.assertEqual((actions,shots),([],[]))
        stage('/game',player,24636)
        self.assertEqual(shots,[((35,36),3)])
        self.assertEqual(actions,[6,7,7,7,7])
        self.assertEqual((player['x'],player['y'],player['health']),(38,41,36))

    def test_original_checkpoint_stages_toward_hrungnir_before_relocating(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-original-shield-staging.json.gz','rt') as f:
            fixture=json.load(f)
        player,scene,dev=fixture['state'],fixture['scene'],fixture['dev']
        records={int(h):bytes.fromhex(v) for h,v in dev['records'].items()}
        boss=next(h for h,v in records.items() if len(v)>34 and v[1]==74 and int.from_bytes(v[28:30],'little')==h)
        moves=[];injured=[];initial=dict(player)
        def request(path,body=None,**kwargs):
            if body is None:return dict(scene=scene) if path.endswith('/scene') else dict(state=player)
            dx,dy=DIRECTIONS[body['action']-1];player['x']+=dx;player['y']+=dy;moves.append(body['action'])
            if injured:player['health']-=1
            return player
        route=actual('route_to',request=request,deque=deque,directions=DIRECTIONS,actor_safe=rules.actor_safe,
                     graphics=bytes.fromhex(fixture['graphics']),is_recovery_town=rules.is_recovery_town)
        route.__globals__['route_to']=route
        stage=actual('stage_toward_final_boss',request=request,route_to=route,directions=DIRECTIONS,
                     actor_within=lambda *a:False,uncured_adjacent_poisoner=lambda *a:False,
                     http_request=lambda *a:dict(state=dev),graphics=bytes.fromhex(fixture['graphics']))
        result=stage('/api/games/test',player,boss)
        self.assertEqual((result['x'],result['y'],result['health'],result['mana']),(42,9,36,20))
        self.assertEqual(len(moves),12)
        player.update(initial);moves.clear();injured.append(True)
        self.assertEqual(stage('/api/games/test',player,boss)['health'],35)
        self.assertEqual(len(moves),1)

    def test_hrungnir_uses_mana_efficient_arrow_without_changing_other_targets(self):
        spells=[dict(index=0,canCast=True,manaCost=1),dict(index=3,canCast=True,manaCost=1),
                dict(index=4,canCast=True,manaCost=1),dict(index=7,canCast=True,manaCost=2)]
        player=dict(spells=spells,mana=17)
        cast=actual('cast_training_bolt',http_request=lambda *a:dict(state=player),
            training_bolt_index=rules.training_bolt_index,cast_targeted_spell=lambda prefix,target,index:index)
        self.assertEqual(cast('/api/games/test',(9,42),True),3)
        self.assertEqual(cast('/api/games/test',(9,42)),7)
        spells[1]['canCast']=False
        self.assertEqual(cast('/api/games/test',(9,42),True),7)

    def test_recorded_viper_withdrawal_moves_only_when_separation_increases(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-viper-safe-withdrawal.json.gz','rt') as f:
            fixture=json.load(f)
        state,scene,dev=fixture['state'],fixture['scene'],fixture['dev']
        actors=[(o['position']['x'],o['position']['y']) for o in scene['objects'] if any(o['state'][:2])]
        profiles=(bytes.fromhex(dev['data']),{int(h):bytes.fromhex(r) for h,r in dev['records'].items()},True)
        for action,expected in ((2,True),(7,False)):
            with self.subTest(action=action):
                moves=[]
                def read(path,body=None,**kwargs):
                    if body is None:return dict(scene=scene)
                    moves.append(body['action'])
                    return dict(state,area=19)
                walk=actual('walk_to_final_floor_safe_recovery',request=read,
                    actor_within=lambda prefix,s,radius:not rules.actor_safe((s['x'],s['y']),actors,radius),
                    ranged_actor_can_interrupt_rest=lambda *a:False,training_actor_state=lambda *a:profiles,
                    eligible_training_actor_profiles=rules.training_actor_profiles,actor_safe=rules.actor_safe,
                    route_to=lambda *a,**k:[action],directions=DIRECTIONS,graphics=graphics())
                result=walk('/api/games/test',state)
                self.assertEqual(bool(moves),expected)
                self.assertEqual(result['area'] if result else None,19 if expected else None)

    def test_recorded_low_mana_landing_walks_before_another_relocation(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-before-viper-relocation.json.gz','rt') as f:
            fixture=json.load(f)
        state=fixture['state'];events=[]
        def walk(prefix,current):
            events.append('walk')
            return dict(current,x=13,y=54)
        def rest(prefix,**kwargs):
            events.append('rest')
            return dict(state,x=13,y=54,mana=12)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=64,height=64,cells=[])),
            actor_within=lambda prefix,current,radius:(current['x'],current['y'])==(12,54) and radius>=4,
            ranged_actor_can_interrupt_rest=lambda *a:False,walk_to_final_floor_safe_recovery=walk,
            rest_for_mana=rest,route_to=lambda *a,**k:None,
            cast_phase_door=lambda *a:self.fail('Relocated before using the recorded safe step'))
        result=retreat('/api/games/test',state)
        self.assertEqual((events,result['mana']),(['walk','rest'],12))

    def test_wounded_boss_recovery_stops_after_shield_and_escape_reserve(self):
        state=dict(area=19,x=14,y=35,health=36,maximumHealth=36,mana=8,maximumMana=21,
                   deathReason=None,bag=[],equipment=[],clock=1,
                   spells=[dict(index=4,canCast=True,manaCost=1),dict(index=5,canCast=True,manaCost=1)])
        rests=[]
        def rest(prefix,*,partial=False):
            self.assertTrue(partial,'A full mana rest erases the recorded boss damage')
            rests.append(state['mana']);state['mana']+=2;state['clock']+=13200
            return state
        recover=actual('recover_safely',http_request=lambda *a:dict(state=dict(records={})),
            has_timed_effect=lambda *a:False,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,has_player_shield=lambda *a:False,
            rest_for_health=lambda *a:self.fail('Health is already full'),rest_for_mana=rest,
            final_floor_boss_wounded={'test'})
        self.assertEqual(recover('/api/games/test',state)['mana'],12)
        self.assertEqual(rests,[8,10])

        state.update(mana=8,clock=1);rests.clear()
        def full_rest(prefix,*,partial=False):
            self.assertFalse(partial)
            rests.append(state['mana']);state.update(mana=21,clock=240001)
            return state
        recover=actual('recover_safely',http_request=lambda *a:dict(state=dict(records={})),
            has_timed_effect=lambda *a:False,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,has_player_shield=lambda *a:False,
            rest_for_health=lambda *a:self.fail('Health is already full'),rest_for_mana=full_rest)
        self.assertEqual(recover('/api/games/test',state)['mana'],21)
        self.assertEqual(rests,[8])

    def test_recorded_retreat_remembers_wounded_boss_before_changing_floor(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-wounded-boss-before-retreat.json.gz','rt') as f:
            fixture=json.load(f)
        player=fixture['state'];dev=fixture['dev'];wounded=set()
        actors=(bytes.fromhex(dev['data']),{int(h):bytes.fromhex(r) for h,r in dev['records'].items()},True)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=64,height=64,cells=[])),
            training_actor_state=lambda *a:actors,eligible_training_actor_profiles=rules.training_actor_profiles,
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            route_to=lambda *a,**k:(_ for _ in ()).throw(StopIteration('route')),
            final_floor_boss_wounded=wounded)
        with self.assertRaisesRegex(StopIteration,'route'):
            retreat('/api/games/test',player)
        self.assertEqual(wounded,{'test'})

    def test_wounded_boss_level20_recovery_avoids_full_mana_rest(self):
        state=dict(area=20,x=14,y=27,health=36,maximumHealth=36,mana=8,maximumMana=21,
                   deathReason=None,bag=[],equipment=[],clock=1,
                   spells=[dict(index=4,canCast=True,manaCost=1),dict(index=5,canCast=True,manaCost=1)])
        calls=[]
        def rest(prefix,*,partial=False):
            self.assertTrue(partial,'Full Level 20 rest lets Hrungnir heal')
            calls.append(state['mana']);state['mana']+=2;state['clock']+=13200
            return state
        recover=actual('recover_safely',http_request=lambda *a:dict(state=dict(records={})),
            has_timed_effect=lambda *a:False,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,has_player_shield=lambda *a:False,
            rest_for_health=lambda *a:self.fail('Health is already full'),rest_for_mana=rest,
            final_floor_boss_wounded={'test'})
        self.assertEqual(recover('/api/games/test',state)['mana'],12)
        self.assertEqual(calls,[8,10])

    def test_wounded_boss_interrupted_rest_retries_once_on_clear_stair_route(self):
        # area19-stair-02a0d16d POST 355, 423 and 430
        for wounded,progress in ((True,True),(True,False),(False,False)):
            player=dict(area=20,x=51,y=44,health=36,maximumHealth=36,mana=9,maximumMana=21,
                        spells=[dict(index=4,manaCost=1,canCast=True)],deathReason=None)
            view=dict(width=64,height=64,cells=[])
            calls=[]
            def read(path,body=None,**kwargs):
                if body is None:return dict(scene=view)
                player['y']-=1
                if player['y']<22:raise StopIteration('continued')
                return player
            def phase(prefix):
                player.update(x=42,y=30,mana=8)
                return player
            def rest(prefix,**kw):
                calls.append((player['y'],kw))
                if progress:player['mana']=11
                return player
            retreat=actual('retreat_final_floor_for_recovery',request=read,
                route_to=lambda *a,**k:None if player['x']==51 else [1],
                actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda p,s:24<=s['y']<=30,
                final_floor_boss_wounded={'test'} if wounded else set(),cast_phase_door=phase,
                recover_before_hrungnir_locally=lambda p,s:s,rest_for_mana=rest)
            if progress:self.assertEqual(retreat('/game/test',player)['mana'],11)
            else:
                with self.assertRaises(StopIteration):retreat('/game/test',player)
            self.assertEqual(calls,[(23,dict(partial=True))] if wounded else [])

    def test_recorded_shield_recovery_must_escape_nearby_monster(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-shield-unsafe-recovery.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];view=fixture['scene'];moves=[]
        actors=[(obj['position']['x'],obj['position']['y']) for obj in view['objects'] if any(obj['state'][:2])]
        def nearby(prefix,state,radius):return not rules.actor_safe((state['x'],state['y']),actors,radius)
        def phase(prefix):
            moves.append('phase');player.update(x=2,y=20,mana=player['mana']-1);return player
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=view),route_to=lambda *a,**k:None,
            actor_within=nearby,ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase)
        result=retreat('/api/games/test',player,require_safe=True)
        self.assertEqual(moves,['phase'])
        self.assertEqual((result['x'],result['y']),(2,20))

    def test_shield_safe_recovery_stops_after_bounded_failed_escapes(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-shield-unsafe-recovery.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];moves=[]
        def phase(prefix):moves.append('phase');return player
        retreat=actual('retreat_final_floor_for_recovery',request=lambda path:dict(scene=fixture['scene']),
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase)
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertIsNone(retreat('/api/games/test',player,require_safe=True))
        self.assertEqual(len(moves),7)

    def test_recorded_safe_low_mana_stop_rests_after_last_relocation(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-safe-low-mana-stop.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];view=fixture['scene'];events=[]
        actors=[(obj['position']['x'],obj['position']['y']) for obj in view['objects'] if any(obj['state'][:2])]
        def nearby(prefix,state,radius):return not rules.actor_safe((state['x'],state['y']),actors,radius)
        def rest(prefix):events.append('rest');player['mana']=15;return player
        branch=next(node for node in ast.walk(FUNCTIONS['retreat_final_floor_for_recovery'])
                    if isinstance(node,ast.If) and ast.unparse(node.test)=='relocations >= 7' and
                    any(isinstance(child,ast.Assign) and any(isinstance(target,ast.Name) and target.id=='safe'
                        for target in child.targets) for child in node.body))
        function=ast.parse('def check(prefix,state,relocations,require_safe):\n pass').body[0]
        function.body=[branch]
        scope=dict(final_floor_resources_ready=rules.final_floor_resources_ready,actor_within=nearby,
                   ranged_actor_can_interrupt_rest=lambda *a:False,rest_for_mana=rest)
        exec(compile(ast.fix_missing_locations(ast.Module(body=[function],type_ignores=[])),'<recovery-bound>','exec'),scope)
        with contextlib.redirect_stdout(io.StringIO()):result=scope['check']('/api/games/test',player,7,False)
        self.assertIs(result,player)
        self.assertEqual(events,['rest'])

    def test_recorded_manticore_landing_escapes_before_walking(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-manticore-recovery-landing.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];dev=fixture['dev'];calls=[]
        actor_state=(bytes.fromhex(dev['data']),{int(h):bytes.fromhex(r) for h,r in dev['records'].items()},True)
        ranged=actual('ranged_actor_can_interrupt_rest',training_actor_state=lambda *a:actor_state,
                      eligible_training_actor_profiles=rules.training_actor_profiles)
        def phase(prefix):
            calls.append('phase');player['health']=19
            if len(calls)==2:player['area']=19
            return player
        def request(path,*args,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=64,height=64,cells=[]))
            self.fail('Walked while wounded under Manticore threat')
        retreat=actual('retreat_final_floor_for_recovery',request=request,route_to=lambda *a,**k:[3],
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=ranged,cast_phase_door=phase)
        result=retreat('/api/games/test',player)
        self.assertEqual((calls,result['area']),(['phase','phase'],19))

    def test_recorded_critical_scroll_landing_escapes_before_healing(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-critical-healing-scroll.json.gz','rt') as source:
            fixture=json.load(source)
        initial=fixture['247']['state'];landing=fixture['280']['state'];calls=[]
        def phase(prefix):
            calls.append('phase')
            return landing if len(calls)==1 else dict(landing,area=19)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=64,height=64,cells=[])),
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,cast_phase_door=phase,
            http_request=lambda path:dict(state=fixture['280']['dev']),is_synchronous_healing_item=is_synchronous_healing_item,
            use_item_and_compare=lambda *a:self.fail('Used slow healing scroll under direct ranged threat'))
        result=retreat('/api/games/test',initial)
        self.assertEqual((calls,result['area']),(['phase','phase'],19))

    def test_critical_scroll_recovery_stops_if_escape_is_unavailable(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-critical-healing-scroll.json.gz','rt') as source:
            fixture=json.load(source)['280']
        player=fixture['state']
        for spell in player['spells']:
            if spell['index']==4:spell['canCast']=False
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=64,height=64,cells=[])),
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,
            http_request=lambda path:dict(state=fixture['dev']),is_synchronous_healing_item=is_synchronous_healing_item,
            use_item_and_compare=lambda *a:self.fail('Used slow healing scroll under direct ranged threat'))
        self.assertIsNone(retreat('/api/games/test',player))

    def test_recorded_boss_guard_blocks_unsafe_approach(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-boss-guard-approach.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];view=fixture['scene'];routes=[]
        def read(path,body=None,**kwargs):
            if body is not None:self.fail('Approached Hrungnir through the adjacent Ogre')
            return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        def route(prefix,target,*args,**kwargs):
            routes.append(kwargs.get('excluded_positions',()))
            return None if kwargs.get('excluded_positions') else [5]
        approach=actual('approach_target',request=read,route_to=route,actor_within=lambda *a:True,
            ranged_actor_can_interrupt_rest=lambda *a:True,boss_withdrawal_step=lambda *a:None,graphics=graphics(),
            should_cast_campaign_phase_door=lambda *a:False,directions=DIRECTIONS)
        self.assertIsNone(approach('/api/games/test',(8,42),64,64,20,target_handle=24638))
        self.assertTrue(routes and (8,38) in routes[0])

    def test_recorded_boss_guard_escape_precedes_stair_walk(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-boss-guard-approach.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];calls=[]
        def phase(prefix):calls.append('phase');return dict(player,area=19)
        retreat=actual('retreat_final_floor_for_recovery',request=lambda path:dict(scene=fixture['scene']),
            actor_within=lambda prefix,state,radius:radius==1,ranged_actor_can_interrupt_rest=lambda *a:True,
            route_to=lambda *a,**k:self.fail('Walked under the nearby boss and Ogre threat'),cast_phase_door=phase)
        result=retreat('/api/games/test',player)
        self.assertEqual((calls,result['area']),(['phase'],19))

    def test_full_health_boss_approach_can_engage_guard(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-boss-guard-approach.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];player['health']=player['maximumHealth'];view=fixture['scene']
        def read(path,body=None,**kwargs):
            if body is not None:raise StopIteration('engage')
            return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        approach=actual('approach_target',request=read,route_to=lambda *a,**kw:None if kw.get('excluded_positions') else [5],actor_within=lambda *a:True,
            ranged_actor_can_interrupt_rest=lambda *a:True,boss_withdrawal_step=lambda *a:None,graphics=graphics(),
            should_cast_campaign_phase_door=lambda *a:False,directions=DIRECTIONS)
        with self.assertRaisesRegex(StopIteration,'engage'):
            approach('/api/games/test',(8,42),64,64,20,target_handle=24638)

    def test_final_boss_relocation_can_try_guard_when_wounded(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-boss-guard-approach.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];view=fixture['scene']
        def read(path,body=None,**kwargs):
            if body is not None:raise StopIteration('last attempt')
            return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        approach=actual('approach_target',request=read,route_to=lambda *a,**kw:None if kw.get('excluded_positions') else [5],
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,
            boss_withdrawal_step=lambda *a:None,graphics=graphics(),should_cast_campaign_phase_door=lambda *a:False,
            directions=DIRECTIONS)
        with self.assertRaisesRegex(StopIteration,'last attempt'):
            approach('/api/games/test',(8,42),64,64,20,avoid_actor_distance=0,target_handle=24638)

    def test_recorded_progressing_mana_rest_allows_one_bounded_escape(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-interrupted-last-rest.json.gz','rt') as source:
            fixture=json.load(source)
        snapshots={tuple(entry['state'][key] for key in ('x','y','health','mana')):entry for entry in fixture.values()}
        phases=['586','619','652','685','718','751','784'];events=[]
        def nearby(prefix,state,radius):
            entry=snapshots.get(tuple(state[key] for key in ('x','y','health','mana')))
            if entry is None:return False
            dev=entry['dev'];actors=rules.training_actor_profiles(bytes.fromhex(dev['data']),
                {int(h):bytes.fromhex(r) for h,r in dev['records'].items()},True)
            return any(max(abs(point[0]-state['x']),abs(point[1]-state['y']))<=radius for point,*_ in actors)
        def ranged(prefix,state):
            entry=snapshots.get(tuple(state[key] for key in ('x','y','health','mana')))
            if entry is None:return False
            dev=entry['dev'];actors=rules.training_actor_profiles(bytes.fromhex(dev['data']),
                {int(h):bytes.fromhex(r) for h,r in dev['records'].items()},True)
            return any(species in (1,55,74) and max(abs(point[0]-state['x']),abs(point[1]-state['y']))<=10
                       for point,_,_,species,_ in actors)
        def phase(prefix):
            events.append('phase')
            return fixture[phases.pop(0)]['state'] if phases else dict(fixture['785']['state'],x=2,y=20,mana=5)
        def rest(prefix):
            events.append('rest')
            return fixture['785']['state'] if events.count('rest')==1 else dict(fixture['785']['state'],x=2,y=20,mana=15)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=64,height=64,cells=[])),route_to=lambda *a,**k:None,
            actor_within=nearby,ranged_actor_can_interrupt_rest=ranged,cast_phase_door=phase,rest_for_mana=rest)
        result=retreat('/api/games/test',fixture['553']['state'])
        self.assertEqual((result['mana'],events.count('phase'),events.count('rest')),(15,8,2))

    def test_recorded_manticore_landing_walks_away_to_safe_rest_tile(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-manticore-safe-walk.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];view=fixture['scene'];dev=fixture['dev'];moves=[]
        actors=[(obj['position']['x'],obj['position']['y']) for obj in view['objects'] if any(obj['state'][:2])]
        actor_state=(bytes.fromhex(dev['data']),{int(h):bytes.fromhex(r) for h,r in dev['records'].items()},True)
        def nearby(prefix,state,radius):return not rules.actor_safe((state['x'],state['y']),actors,radius)
        ranged=actual('ranged_actor_can_interrupt_rest',training_actor_state=lambda *a:actor_state,
                      eligible_training_actor_profiles=rules.training_actor_profiles)
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=view)
            self.assertTrue(kwargs['withdrawal']);self.assertEqual(body['action'],3)
            moves.append(3);player['x']+=1;return player
        def route(prefix,targets,*args,**kwargs):
            self.assertIn((30,20),targets);return [3]
        walk=actual('walk_to_final_floor_safe_recovery',request=read,route_to=route,
            training_actor_state=lambda *a:actor_state,eligible_training_actor_profiles=rules.training_actor_profiles,
            actor_within=nearby,ranged_actor_can_interrupt_rest=ranged,actor_safe=rules.actor_safe,
            directions=DIRECTIONS,graphics=graphics())
        result=walk('/api/games/test',player)
        self.assertEqual((result['x'],result['y'],len(moves)),(30,20,6))

    def test_recorded_final_floor_recovery_allows_plateau_only_when_moving_away(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-ranged-recovery-plateau.json.gz','rt') as source:
            fixture=json.load(source)
        dev=fixture['dev'];view=fixture['scene']
        actor_state=(bytes.fromhex(dev['data']),{int(h):bytes.fromhex(r) for h,r in dev['records'].items()},True)
        for action,expected in ((7,True),(3,False)):
            with self.subTest(action=action):
                player=dict(fixture['state']);moves=[]
                def read(path,body=None,**kwargs):
                    if path.endswith('/scene'):return dict(scene=view)
                    moves.append(body['action']);return dict(player,x=player['x']+DIRECTIONS[action-1][0])
                walk=actual('walk_to_final_floor_safe_recovery',request=read,route_to=lambda *a,**k:[action],
                    training_actor_state=lambda *a:actor_state,eligible_training_actor_profiles=rules.training_actor_profiles,
                    actor_within=lambda p,s,r:r==4 and s['x']==35,
                    ranged_actor_can_interrupt_rest=lambda p,s:s['x']==35,actor_safe=rules.actor_safe,
                    directions=DIRECTIONS,graphics=graphics())
                result=walk('/api/games/test',player)
                self.assertEqual(bool(moves),expected)
                self.assertEqual(None if result is None else result['x'],34 if expected else None)

    def test_recorded_final_floor_ranged_recovery_replays_to_safe_tile(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-ranged-recovery-replay.json.gz','rt') as source:
            fixture=json.load(source)
        self.replay_cover(fixture['frames'],fixture['actions'])

    def test_wounded_boss_retreat_rechecks_cover_after_stair_progress(self):
        # area20-return-cover-16c77284, POSTs 3691–3696. Assert the replacement move only.
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-stair-cover.json.gz','rt') as source:
            self.replay_cover(json.load(source),[3,6,2,3,3,6],retreat=True)

    def test_manticore_junction_breaks_line_of_fire_before_rest(self):
        # Recorded POST 1366 followed by matched CASTLE1 steps around the corner.
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-manticore-junction.json.gz','rt') as source:
            self.replay_cover(json.load(source),[3]*14,junction=True)

    def test_covered_boss_recovery_before_fatal_phase(self):
        # area20-opening-8cca4aa2 POST 7602 and seven CASTLE1-matched moves.
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-covered-boss.json.gz','rt') as source:
            self.replay_cover(json.load(source),[8,1,1,2,3,3,3],boss=True)

    def replay_cover(self,frames,actions,retreat=False,junction=False,boss=False):
        index=0
        def actor_state(*args):
            frame=frames[index]
            return bytes.fromhex(frame['data']),{int(h):bytes.fromhex(r) for h,r in frame['records'].items()},True
        def scene():return recorded_scene(*actor_state()[:2])
        def player():
            data,_,_=actor_state()
            if boss:
                return dict(area=20,x=data[0x4d1d],y=data[0x4d1c],health=data[0x4cfc],maximumHealth=45,
                            mana=18,maximumMana=26,deathReason=None)
            return dict(area=20,x=data[0x4d1d],y=data[0x4d1c],health=27 if junction else 21 if retreat else 24,deathReason=None,
                        maximumHealth=36,mana=3 if junction else 7,maximumMana=21,spells=[dict(index=4,canCast=True,manaCost=1)])
        def read(path,body=None,**kwargs):
            nonlocal index
            if path.endswith('/scene'):return dict(scene=scene())
            if body is not None:
                self.assertTrue(kwargs['withdrawal']);self.assertEqual(body['action'],actions[index],index);index+=1
                if index==len(frames):raise StopIteration('replacement move')
                return player()
            return dict(state=player())
        def nearby(prefix,state,radius):
            actors=rules.training_actor_profiles(*actor_state()[:2],True)
            return any(max(abs(point[0]-state['x']),abs(point[1]-state['y']))<=radius for point,*_ in actors)
        ranged=actual('ranged_actor_can_interrupt_rest',training_actor_state=actor_state,
                      eligible_training_actor_profiles=rules.training_actor_profiles)
        tiles=graphics()
        tiles[0x10e]=0x40  # Solid rock blocks the projectile path.
        if junction or boss:
            for tile in (16,25,38,39,40,41):tiles[0x10e+4*tile]=0x40
            tiles[0x10f+8]=0
        tiles[0x10e+17*4]=tiles[0x10e+18*4]=0x80  # Open door and up stair.
        route=actual('route_to',request=read,deque=deque,directions=DIRECTIONS,graphics=tiles,
                     actor_safe=rules.actor_safe,is_recovery_town=rules.is_recovery_town)
        route.__globals__['route_to']=route
        walk=actual('walk_to_final_floor_safe_recovery',request=read,route_to=route,
            training_actor_state=actor_state,eligible_training_actor_profiles=rules.training_actor_profiles,
            actor_within=nearby,ranged_actor_can_interrupt_rest=ranged,actor_safe=rules.actor_safe,
            directions=DIRECTIONS,graphics=tiles,bolt_path_clear=rules.bolt_path_clear)
        if retreat:
            casts=[]
            def phase(prefix):
                self.assertFalse(casts,'Recast Phase Door instead of stepping southwest')
                casts.append(1)
                return player()
            recover=actual('retreat_final_floor_for_recovery',request=read,actor_within=nearby,
                training_actor_state=actor_state,eligible_training_actor_profiles=rules.training_actor_profiles,
                ranged_actor_can_interrupt_rest=ranged,cast_phase_door=phase,walk_to_final_floor_safe_recovery=walk,
                route_to=route)
            with self.assertRaisesRegex(StopIteration,'replacement move'):
                recover('/api/games/test',dict(player(),x=17,y=12))
            self.assertEqual(index,len(actions))
            return
        result=walk('/api/games/test',player())
        self.assertIsNotNone(result)
        self.assertEqual((result['x'],result['y'],index),(52,28,7) if boss else (26,29,14) if junction else (16,25,19))

    def test_critical_walk_uses_intermediate_cover_but_does_not_rest_there(self):
        player=dict(area=20,x=5,y=5,health=17,maximumHealth=36,deathReason=None)
        view=dict(width=10,height=10,cells=[dict(terrain=0)]*100,
                  objects=[dict(position=dict(x=0,y=0),state=[1,0])])
        moves=[]
        def read(path,body=None,**kwargs):
            if body is None:return dict(scene=view)
            moves.append(body['action'])
            return dict(player,x=6,y=6)
        def route(prefix,goals,*args,**kwargs):
            return [4] if (8,8) in goals and not moves else None
        walk=actual('walk_to_final_floor_safe_recovery',request=read,route_to=route,
            training_actor_state=lambda *a:(None,None,True),
            eligible_training_actor_profiles=lambda *a:[((0,0),90,90,74,False)],
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:True,
            actor_safe=rules.actor_safe,directions=DIRECTIONS,graphics=bytes(300))
        result=walk('/api/games/test',player)
        self.assertEqual(moves,[4])
        self.assertEqual((result['x'],result['y']),(6,6))

    def test_final_floor_safe_walk_stops_after_damage(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-manticore-safe-walk.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];view=fixture['scene'];dev=fixture['dev'];moves=[]
        actor_state=(bytes.fromhex(dev['data']),{int(h):bytes.fromhex(r) for h,r in dev['records'].items()},True)
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=view)
            moves.append(body['action']);return dict(player,x=25,health=29)
        walk=actual('walk_to_final_floor_safe_recovery',request=read,route_to=lambda *a,**k:[3],
            training_actor_state=lambda *a:actor_state,eligible_training_actor_profiles=rules.training_actor_profiles,
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:True,actor_safe=rules.actor_safe,
            directions=DIRECTIONS,graphics=graphics())
        interrupted=walk('/api/games/test',player)
        self.assertEqual((interrupted['x'],interrupted['health']),(25,29))
        self.assertEqual(moves,[3])

    def test_recorded_crowded_final_floor_escapes_before_second_hit(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-crowded-boss-approach.json.gz','rt') as source:
            fixture=json.load(source)
        branch=next(node for node in ast.walk(FUNCTIONS['request']) if isinstance(node,ast.If) and
                    any(isinstance(n,ast.Expr) and isinstance(n.value,ast.Call) and n.value.args and
                        isinstance(n.value.args[0],ast.Constant) and n.value.args[0].value=='PUBLIC_CROWDED_ATTACK_ESCAPE'
                        for n in node.body))
        function=ast.parse('def check(body,player,scene):\n pass').body[0];function.body=[branch]
        scope=dict(auto_phase_door=True,phase_door_positions=None,prefix='/api/games/test',
                   should_cast_campaign_phase_door=rules.should_cast_campaign_phase_door,
                   cast_phase_door=lambda prefix:'phase')
        exec(compile(ast.fix_missing_locations(ast.Module(body=[function],type_ignores=[])),'<crowd-policy>','exec'),scope)
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(scope['check']({'action':5},fixture['state'],fixture['scene']),'phase')
            self.assertIsNone(scope['check']({'action':5},dict(fixture['state'],area=19),fixture['scene']))

    def test_recorded_final_floor_carrion_creeper_is_escaped_before_bolt(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-carrion-before-bolt.json.gz','rt') as source:
            fixture=json.load(source)
        branch=next(node for node in ast.walk(FUNCTIONS['request']) if isinstance(node,ast.If) and
                    any(isinstance(n,ast.Expr) and isinstance(n.value,ast.Call) and n.value.args and
                        isinstance(n.value.args[0],ast.Constant) and n.value.args[0].value=='PUBLIC_ADJACENT_HIGH_DAMAGE_ESCAPE'
                        for n in node.body))
        function=ast.parse('def check(body,player,scene,dev_state):\n pass').body[0];function.body=[branch]
        scope=dict(prefix='/api/games/test',cast_phase_door=lambda prefix:'phase')
        exec(compile(ast.fix_missing_locations(ast.Module(body=[function],type_ignores=[])),'<actor-policy>','exec'),scope)
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(scope['check']({'action':6},fixture['state'],fixture['scene'],fixture['dev']),'phase')
            self.assertIsNone(scope['check']({'action':6},dict(fixture['state'],area=19),fixture['scene'],fixture['dev']))
            low=dict(fixture['state'],area=19,mana=5,maximumMana=21)
            self.assertEqual(scope['check']({'action':5},low,fixture['scene'],fixture['dev']),'phase')
            for change in (dict(area=18),dict(mana=6),dict(mana=0),dict(spells=[])):
                self.assertIsNone(scope['check']({'action':5},dict(low,**change),fixture['scene'],fixture['dev']))

    def test_boss_approach_enables_crowded_escape_at_request_boundary(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-crowded-boss-approach.json.gz','rt') as source:
            fixture=json.load(source)
        player=fixture['state'];view=fixture['scene'];view.update(width=64,height=64,cells=[])
        view['objects'].append(dict(position=dict(x=14,y=57),state=[62,96,0,0]))
        def read(path,body=None,**kwargs):
            if body is not None:
                self.assertTrue(kwargs['auto_phase_door']);raise StopIteration('escape enabled')
            return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        approach=actual('approach_target',request=read,route_to=lambda *a,**kw:[5],actor_within=lambda *a:True,
            ranged_actor_can_interrupt_rest=lambda *a:True,boss_withdrawal_step=lambda *a:None,graphics=graphics(),
            should_cast_campaign_phase_door=lambda *a:False,directions=DIRECTIONS)
        with self.assertRaisesRegex(StopIteration,'escape enabled'):
            approach('/api/games/test',(14,57),64,64,20,target_handle=24638)

    def test_final_floor_recovery_routes_through_closed_doors(self):
        player=dict(area=19,x=0,y=0)
        view=dict(width=3,height=1,objects=[],cells=[dict(terrain=t,objectIndex=0) for t in (1,16,1)])
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        route=actual('route_to',request=read,deque=deque,directions=DIRECTIONS,graphics=graphics(),
                     is_recovery_town=is_recovery_town)
        assignments=[node for node in ast.walk(FUNCTIONS['finish_public_part_one'])
                     if isinstance(node,ast.Assign) and isinstance(node.value,ast.Call)
                     and isinstance(node.value.func,ast.Name) and node.value.func.id=='route_to'
                     and len(node.value.args)>1 and ast.unparse(node.value.args[1])=='safe_cells']
        self.assertEqual(len(assignments),2)
        for assignment in assignments:
            with self.subTest(line=assignment.lineno):
                scope=dict(route_to=route,prefix='/api/games/test',safe_cells={(2,0)},scene=view)
                exec(compile(ast.Module(body=[assignment],type_ignores=[]),'<actual-recovery-route>','exec'),scope)
                self.assertEqual(scope['path'],[3,3])

    def test_forest_entry_collects_existing_safe_loot_before_training_and_descent(self):
        from types import SimpleNamespace
        player=dict(area=2,x=29,y=3,health=16,mana=8,wallet=23,spells=[],deathReason=None)
        calls=[]
        def collect(prefix,state):
            calls.append('collect');state['wallet']=144;return state
        def train(prefix,level):
            calls.append('train');self.assertEqual((level,player['wallet']),(2,144));return player
        def request(path,body=None):
            if path.endswith('/scene'):
                cells=[dict(terrain=1) for _ in range(48*40)];cells[3*48+29]['terrain']=19
                return dict(scene=dict(cells=cells))
            if body is None:return dict(state=player)
            if body['action']==9:return dict(player,message='No stairs up here')
            self.assertEqual(body['action'],10);player['area']=3;calls.append('descend');return player
        enter=actual('enter_area3_from_area2',request=request,collect_early_equipment=collect,
            train_current_floor=train,route_to=lambda *a:[],http_request=lambda *a:dict(state={}),
            os=SimpleNamespace(environ={}))
        self.assertEqual(enter('/api/games/test',player)[1]['area'],3)
        self.assertEqual(calls,['collect','train','descend'])

    def test_retreat_replans_up_stair_after_phase_door_moves_off_it(self):
        state=dict(area=4,x=0,y=0,health=10,mana=4,deathReason=None)
        moves=[];approaches=[]
        def request(path,body=None):
            if path.endswith('/scene'):
                return dict(scene=dict(width=2,cells=[dict(terrain=18),dict(terrain=1)],
                    objects=[dict(state=[1,0],position=dict(x=0,y=0))]))
            if body is None:return dict(state=state)
            self.assertEqual((body['action'],state['x'],state['y']),(9,0,0))
            moves.append(body['action'])
            if len(moves)==1:state['x']=1
            else:state['area']=1
            return state
        def approach(*args,**kwargs):
            approaches.append((state['x'],state['y']))
            state['x']=0
            return state
        retreat=actual('retreat_to_town',request=request,is_recovery_town=rules.is_recovery_town,
            collect_floor_healing=lambda prefix,current,*a,**k:current,
            ready_healing_potion=lambda prefix,current:current,approach_stair_with_phase_door=approach)
        self.assertEqual(retreat('/api/games/test',state)['area'],1)
        self.assertEqual(approaches,[(1,0)])
        self.assertEqual(moves,[9,9])

    def test_level_four_cold_bolt_training_precedes_late_cave_descent(self):
        from types import SimpleNamespace
        class TrainingTarget(Exception):pass
        for area,level,spell,train in ((10,4,7,True),(17,4,7,True),(18,4,7,False),
                (10,5,7,False),(10,4,3,False)):
            with self.subTest(area=area,level=level,spell=spell):
                state=dict(area=area,level=level,deathReason=None,spells=[dict(index=spell,canCast=True,manaCost=2)],mana=17)
                def request(path,body=None):
                    return dict(scene=dict(objects=[])) if path.endswith('/scene') else dict(state=state)
                def hunt(prefix,floor,target):
                    self.assertEqual((floor,target),(area,5))
                    raise TrainingTarget()
                training=actual('train_current_floor',request=request,
                    http_request=lambda *a:dict(state=dict(data='')),native_depth=lambda *a:3,
                    os=SimpleNamespace(environ={'COTW_DEPTH_SCALED_TRAINING':'1'}),minimum_level=1,
                    campaign_training_target=rules.campaign_training_target,
                    campaign_poison_requires_town=lambda *a:False,has_player_shield=lambda *a:False,
                    should_cast_campaign_shield=lambda *a:False,hunt_until_level=hunt)
                if train:
                    with self.assertRaises(TrainingTarget):training('/api/games/test',area)
                else:self.assertIs(training('/api/games/test',area),state)

    def test_parchment_return_uses_townward_retreat_on_every_up_stair(self):
        for start in (3,6):
            with self.subTest(start=start):
                state=dict(area=start,deathReason=None,story=None,message='')
                approaches=[]
                def approach(prefix,level,terrain,**kwargs):
                    self.assertEqual(level,state['area'])
                    self.assertEqual(terrain,18)
                    self.assertTrue(kwargs.get('prefer_town',False))
                    approaches.append(level)
                    return True
                def request(path,body=None):
                    if body is not None:
                        self.assertEqual(body,dict(action=9))
                        state['area']-=1
                        return dict(state)
                    return dict(state=dict(state))
                returned=dict(state,area=1,story=dict(id=0x36a))
                route=actual('return_parchment_to_town',request=request,
                    recover_safely=lambda prefix,current:current,
                    approach_stair_with_phase_door=approach,
                    return_to_town_from_area2=lambda prefix:returned)
                self.assertIs(route('/api/games/test',dict(state)),returned)
                self.assertEqual(approaches,list(range(start,2,-1)))

    def test_cave_entry_allows_a_long_blocker_approach_and_stops_on_death(self):
        from types import SimpleNamespace
        for death_after in (None,3):
            with self.subTest(death_after=death_after):
                state=dict(area=2,x=24,y=39,health=16,mana=8,spells=[],deathReason=None)
                approaches=[];moves=[]
                def blocker(*args):
                    approaches.append((state['x'],state['y']))
                    state['y']-=1
                    if len(approaches)==25:state.update(x=29,y=3)
                    if len(approaches)==death_after:state['deathReason']='Killed by a Giant Rat'
                    return True
                cells=[dict(terrain=0) for _ in range(48*40)];cells[3*48+29]['terrain']=19
                def request(path,body=None):
                    if path.endswith('/scene'):return dict(scene=dict(cells=cells))
                    if body is None:return dict(state=state)
                    moves.append(body['action'])
                    if body['action']==9:return dict(state,message='No stairs up here')
                    self.assertEqual(body['action'],10);state['area']=3;return state
                enter=actual('enter_area3_from_area2',train_current_floor=lambda *a:state,
                    request=request,route_to=lambda *a:[] if len(approaches)>=25 else None,
                    fight_route_blocker=blocker,training_actor_positions=lambda *a:{(29,3)},
                    http_request=lambda *a:dict(state={}),os=SimpleNamespace(environ={}))
                prefix,result=enter('/game',state)
                self.assertEqual(prefix,'/game')
                self.assertEqual(len(approaches),death_after or 25)
                self.assertEqual(result['area'],2 if death_after else 3)
                self.assertEqual(moves,[] if death_after else [9,10])

    def test_shop_upgrades_known_weapon_and_never_downgrades_a_sword_to_a_hammer(self):
        hammer='0603900100000000830111000d0c0000000001000400'
        staff='0605580200000000830111000d0c0000000001000500'
        sword='0607780500000000830111000d0c0000000001000600'
        for current_name,current_raw,offer_name,offer_raw,price,health,poisoned,upgrade in (
                ('Normal Hammer',hammer,'Normal Quarter Staff',staff,630,16,False,True),
                ('Normal Short Sword',sword,'Normal Hammer',hammer,420,16,False,False),
                ('Normal Hammer',hammer,'Normal Quarter Staff',staff,630,15,False,False),
                ('Normal Hammer',hammer,'Normal Quarter Staff',staff,630,16,True,False)):
            with self.subTest(current=current_name,offer=offer_name):
                old=dict(handle=5,slot=2,name=current_name,canRemove=True)
                offer=dict(handle=100,name=offer_name,price=price)
                state=dict(area=0,wallet=656,bank=0,health=health,maximumHealth=16,deathReason=None,
                           equipment=[old],bag=[],merchant=dict(stock=[offer]))
                records={'5':current_raw,'100':offer_raw};calls=[]
                def request(path,body=None):
                    if path.endswith('/merchant/buy'):
                        self.assertTrue(upgrade,'Shop tried to downgrade the equipped sword.')
                        calls.append('buy');state['purchase']={}
                    elif path.endswith('/merchant/buy/resolve'):
                        state.update(wallet=656-price,purchase=None,bag=[offer],merchant=dict(stock=[]))
                    elif path.endswith('/merchant/close'):state['merchant']=None
                    else:self.fail(path)
                    return state
                def transfer(path,body):
                    self.assertEqual(path,'/game/items/transfer');calls.append(body)
                    if body['destination']=='bag':
                        state['equipment']=[];state['bag'].append(old)
                    else:
                        state['bag']=[i for i in state['bag'] if i['handle']!=100]
                        state['equipment']=[dict(offer,slot=2)]
                    return state
                swap=actual('equip_replacement_item',transfer_item_and_compare=transfer)
                shop=actual('shop_at_open_campaign_merchant',http_request=lambda *a:dict(state=dict(records=records)),
                    has_timed_effect=lambda *a:poisoned,campaign_recovery_funding_target=lambda *a:None,
                    is_cure_poison_item=lambda *a:False,is_synchronous_healing_item=lambda *a:False,
                    choose_armor_upgrade=lambda *a:None,choose_empty_protection_upgrade=lambda *a:None,
                    armor_protection_bonus=lambda *a:0,request=request,equip_replacement_item=swap)
                result,bought=shop('/game',state)
                self.assertEqual(result['equipment'][0]['name'],offer_name if upgrade else current_name)
                self.assertEqual(bought,['weapon:'+offer_name] if upgrade else [])
                self.assertEqual(result['wallet'],26 if upgrade else 656)
                self.assertEqual(calls,['buy',dict(handle=5,destination='bag'),
                    dict(handle=100,destination='equipment',slot=2)] if upgrade else [])

    def test_known_starting_spare_funds_protection_only_when_its_offer_is_enough(self):
        for weapon,offer,known,health,poisoned,sell in (
                ('Normal Hammer',240,True,16,False,True),('Normal Hammer',10,True,16,False,False),
                ('Normal Club',240,True,16,False,False),('Normal Hammer',240,False,16,False,False),
                ('Normal Hammer',240,True,15,False,False),('Normal Hammer',240,True,16,True,False)):
            with self.subTest(weapon=weapon,offer=offer,known=known,health=health,poisoned=poisoned):
                spare=dict(handle=7,name='Normal Dagger',price=offer,canSell=True)
                helmet=dict(handle=100,name='Normal Leather Helmet',price=525)
                raw=bytearray.fromhex('0600900100000000800111000d0c0000000001000400')
                if not known:raw[9]=0
                records={'7':raw.hex(),'100':'0901f4010000000083011100380c0000030000000000'}
                state=dict(area=0,wallet=508,bank=0,health=health,maximumHealth=16,deathReason=None,
                           equipment=[dict(slot=2,handle=1,name=weapon)],bag=[spare],merchant=dict(stock=[helmet]))
                calls=[]
                def sale(prefix,handle):
                    self.assertEqual(handle,7);calls.append('sale');state.update(wallet=748,bag=[]);return state
                def request(path,body=None):
                    if path.endswith('/merchant/buy'):calls.append('buy');state['purchase']={}
                    elif path.endswith('/merchant/buy/resolve'):
                        state.update(wallet=223,purchase=None,bag=[helmet],merchant=dict(stock=[]))
                    elif path.endswith('/merchant/close'):state['merchant']=None
                    else:self.fail(path)
                    return state
                def transfer(path,body):
                    state['equipment'].append(dict(handle=100,slot=12));state['bag']=[];return state
                shop=actual('shop_at_open_campaign_merchant',http_request=lambda *a:dict(state=dict(records=records)),
                    has_timed_effect=lambda *a:poisoned,campaign_recovery_funding_target=lambda *a:None,
                    campaign_recovery_sale_candidate=campaign_recovery_sale_candidate,sell_carried_item=sale,
                    is_cure_poison_item=lambda *a:False,is_synchronous_healing_item=lambda *a:False,
                    choose_armor_upgrade=lambda *a:None,choose_empty_protection_upgrade=choose_empty_protection_upgrade,
                    request=request,transfer_item_and_compare=transfer)
                with contextlib.redirect_stdout(io.StringIO()):result,bought=shop('/game',state)
                self.assertEqual(calls,['sale','buy'] if sell else [])
                self.assertEqual(result['wallet'],223 if sell else 508)
                self.assertEqual(bought,['protection:Normal Leather Helmet'] if sell else [])

    def test_stair_death_emits_its_existing_comparison_once_for_acceptance(self):
        from accept_episode_one_ending import has_native_matched_death
        player=dict(area=4,x=0,y=0,health=3,maximumHealth=17,mana=1,spells=[],bag=[],equipment=[],message='',deathReason=None)
        dead=dict(player,health=0,deathReason='Killed by a Giant Red Ant',church=None)
        raw=bytearray(65536);struct.pack_into('<H',raw,0x96,4)
        dev=dict(data=raw.hex(),records={});calls=[];proofs=[]
        view=dict(width=1,height=1,cells=[dict(terrain=18)],objects=[])
        def read(path,body=None,expected=200):
            if path.endswith('/move'):return dead
            if path.endswith('/scene'):return {'scene':view}
            return {'state':dev if path.startswith('/__dev/') else player}
        comparison=dict(status='native-managed-public-match',randomDraws=7)
        def compare(*args,**kwargs):calls.append(args);return comparison
        request=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
            has_timed_effect=lambda *a:False,has_player_shield=lambda *a:True,native_depth=lambda *a:2,
            should_cast_campaign_shield=lambda *a:False,should_cast_campaign_heal=lambda *a:False,
            actor_within=lambda *a:True,cast_magic_arrow_at_adjacent_actor=lambda prefix,current,*a:current,
            os=type('Environment',(),{'environ':{}}),compare_public_step=compare,
            movement_input=lambda action,choices:dict(action=action),death_comparisons=proofs,json=json)
        output=io.StringIO()
        with contextlib.redirect_stdout(output):
            self.assertIs(request('/api/games/test/move',{'action':9},auto_phase_door=False),dead)
        self.assertTrue(has_native_matched_death(output.getvalue(),[]))
        self.assertEqual((len(calls),proofs),(1,[comparison]))
        self.assertEqual(output.getvalue().count('PUBLIC_DEATH_CLASSIFICATION '),1)

    def test_adjacent_berserker_escapes_before_optional_bolt(self):
        class OptionalBolt(Exception):pass
        for species,distance,mana,area,escape in ((3,1,20,19,True),(3,1,1,19,True),
                (3,2,20,19,False),(3,1,0,19,False),(2,1,20,19,False),
                (3,1,20,7,False),(36,1,20,19,True)):
            with self.subTest(species=species,distance=distance,mana=mana,area=area):
                player=dict(area=area,x=0,y=0,health=36,maximumHealth=36,mana=mana,
                    spells=[dict(index=4,canCast=True,manaCost=1)],bag=[])
                view=dict(objects=[dict(state=[1,0],position=dict(x=distance,y=0))])
                raw=dict(records={'1':bytes([0,species]).hex()})
                def read(path,body=None,expected=200):
                    if path.endswith('/scene'):return dict(scene=view)
                    return dict(state=raw if path.startswith('/__dev/') else player)
                def optional(*args):raise OptionalBolt()
                escaped=dict(player,x=6,mana=mana-1)
                request=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
                    has_timed_effect=lambda *a:False,has_player_shield=lambda *a:True,
                    uncured_adjacent_poisoner=lambda *a:False,melee_immune_target=lambda *a:False,
                    creature_definitions=b'',can_cast_training_bolt=optional,cast_phase_door=lambda *a:escaped)
                with contextlib.redirect_stdout(io.StringIO()):
                    if escape:self.assertEqual(request('/api/games/test/move',dict(action=3)),escaped)
                    else:
                        with self.assertRaises(OptionalBolt):request('/api/games/test/move',dict(action=3))

    def test_occupied_arrival_stair_escapes_before_optional_adjacent_attack(self):
        from types import SimpleNamespace
        class OptionalAction(Exception):pass
        for health,mana,attempted,escape in ((22,11,set(),True),(25,11,set(),False),
                (22,0,set(),False),(22,11,{(0,0)},False)):
            with self.subTest(health=health,mana=mana,attempted=attempted):
                player=dict(area=18,x=0,y=0,health=health,maximumHealth=33,mana=mana,
                    spells=[dict(index=4,canCast=True,manaCost=1)],bag=[],useMenu=[],deathReason=None)
                view=dict(width=1,height=1,cells=[dict(terrain=18)],
                    objects=[dict(state=[1,0],position=dict(x=0,y=0))])
                def read(path,body=None,expected=200):
                    if path.endswith('/scene'):return dict(scene=view)
                    return dict(state=dict(data='',records={}) if path.startswith('/__dev/') else player)
                def optional(*args):raise OptionalAction()
                escaped=dict(player,x=6,mana=mana-1)
                request=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
                    has_timed_effect=lambda *a:False,has_player_shield=lambda *a:True,
                    native_depth=lambda *a:5,can_cast_training_bolt=lambda *a:False,
                    should_cast_campaign_shield=lambda *a:False,should_cast_campaign_heal=lambda *a:False,
                    should_cast_campaign_phase_door=rules.should_cast_campaign_phase_door,
                    actor_within=lambda *a:True,cast_magic_arrow_at_adjacent_actor=optional,
                    cast_phase_door=lambda *a:escaped,
                    os=SimpleNamespace(environ={'COTW_DEPTH_SCALED_TRAINING':'0'}))
                if escape:
                    self.assertEqual(request('/api/games/test/move',dict(action=9),phase_door_positions=attempted),escaped)
                    self.assertIn((0,0),attempted)
                else:
                    with self.assertRaises(OptionalAction):
                        request('/api/games/test/move',dict(action=9),phase_door_positions=attempted)

    def test_safe_up_stair_prepares_shield_before_destination_scheduler(self):
        from types import SimpleNamespace
        class Decision(Exception):pass
        for area,action,terrain,mana,nearby,ranged,poison,expected in (
                (14,9,18,7,False,False,False,True),
                (14,9,18,1,False,False,False,False),
                (14,9,18,7,True,False,False,False),
                (14,9,18,7,False,True,False,False),
                (14,9,18,7,False,False,True,False),
                (9,9,18,7,False,False,False,False),
                (14,10,19,7,False,False,False,False),
                (14,9,1,7,False,False,False,False)):
            with self.subTest(area=area,action=action,terrain=terrain,mana=mana,nearby=nearby,ranged=ranged,poison=poison):
                player=dict(area=area,x=0,y=0,health=38,maximumHealth=38,mana=mana,
                    spells=[dict(index=5,canCast=True,manaCost=1)],bag=[],deathReason=None,church=None,story=None)
                view=dict(width=1,cells=[dict(terrain=terrain)],objects=[])
                data=bytearray(65536);struct.pack_into('<H',data,0x96,area)
                def read(path,body=None,expected=200):
                    if path.endswith('/scene'):return dict(scene=view)
                    return dict(state=dict(data=data.hex(),records={}) if path.startswith('/__dev/') else player)
                decisions=[]
                def decision(available,active,threatened):
                    decisions.append((available,active,threatened));raise Decision()
                request=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
                    has_timed_effect=lambda *a:poison,has_player_shield=lambda *a:False,
                    campaign_poison_requires_town=lambda *a:False,
                    can_neutralize_poison=lambda *a:False,native_depth=lambda *a:5,
                    actor_within=lambda *a:nearby,ranged_actor_can_interrupt_rest=lambda *a:ranged,
                    should_cast_campaign_shield=decision,
                    os=SimpleNamespace(environ={'COTW_DEPTH_SCALED_TRAINING':'0'}))
                with self.assertRaises(Decision):request('/api/games/test/move',dict(action=action))
                self.assertEqual(decisions,[(mana>=1,False,expected)])

    def test_requested_up_stair_precedes_optional_healing_and_adjacent_attack(self):
        from types import SimpleNamespace
        class OptionalAction(Exception):pass
        for action,terrain,healing,potion,occupied,leave in (
                (9,18,True,False,False,True),(9,18,False,True,False,True),
                (9,18,False,False,False,True),(9,1,True,False,False,False),
                (10,19,True,False,False,False),(9,18,True,False,True,False)):
            with self.subTest(action=action,terrain=terrain,healing=healing,potion=potion,occupied=occupied):
                player=dict(area=17,x=0,y=0,health=14,maximumHealth=32,mana=14,
                    spells=[dict(index=0,canCast=True,manaCost=1)] if healing else [],
                    bag=[],useMenu=[dict(handle=300,enabled=True)] if potion else [],
                    deathReason=None,story=None,spellChoice=None,church=None,message='')
                view=dict(width=1,height=1,cells=[dict(terrain=terrain)],objects=
                    [dict(state=[1,0],position=dict(x=0,y=0))] if occupied else [])
                moves=[];proofs=[]
                def read(path,body=None,expected=200):
                    if path.endswith('/spells/cast'):raise OptionalAction('heal')
                    if path.endswith('/scene'):return dict(scene=view)
                    if path.endswith('/move'):
                        moves.append(body['action']);player['area']=16;return dict(player)
                    data=bytearray(65536);struct.pack_into('<H',data,0x96,player['area'])
                    return dict(state=dict(data=data.hex(),records={'300':''}) if path.startswith('/__dev/') else dict(player))
                def optional(*args):raise OptionalAction('potion or adjacent attack')
                request=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
                    has_timed_effect=lambda *a:False,has_player_shield=lambda *a:True,
                    native_depth=lambda *a:5,can_cast_training_bolt=lambda *a:False,
                    should_cast_campaign_shield=lambda *a:False,
                    should_cast_campaign_heal=lambda *a:healing,actor_within=lambda *a:True,
                    cast_magic_arrow_at_adjacent_actor=optional,use_item_and_compare=optional,
                    is_synchronous_healing_item=lambda *a:True,
                    select_pending_spells=lambda game,state:(state,[]),
                    compare_public_step=lambda operation,inputs,*a,**k:proofs.append((operation,inputs['action'])) or {},
                    movement_input=lambda action,choices:dict(action=action),
                    checkpoint_floor=lambda *a:None,death_comparisons=[],
                    os=SimpleNamespace(environ={'COTW_DEPTH_SCALED_TRAINING':'0'}),json=json)
                if leave:
                    try:result=request('/api/games/test/move',dict(action=action))
                    except OptionalAction as error:self.fail(str(error))
                    self.assertEqual(result['area'],16)
                    self.assertEqual(moves,[9]);self.assertEqual(proofs,[('queued-movement',9)])
                else:
                    with self.assertRaises(OptionalAction):request('/api/games/test/move',dict(action=action))
                    self.assertEqual(moves,[])

    def test_wounded_down_stair_approach_returns_to_town_before_more_route_commands(self):
        for level,terrain,planned,health,recover in (
                (3,19,False,6,True),(3,18,False,6,False),
                (3,19,True,6,False),(3,19,False,17,False),
                (10,19,False,6,True),(17,19,False,6,True),(19,19,False,6,True),
                (9,19,False,6,False),(20,19,False,6,False),(17,18,False,6,False),
                (17,19,True,6,False),(17,19,False,17,False)):
            with self.subTest(level=level,terrain=terrain,planned=planned,health=health):
                state=dict(area=level,x=0,y=0,health=health,maximumHealth=17,mana=8,maximumMana=9,
                           deathReason=None,story=None)
                view=dict(width=1,height=1,cells=[dict(terrain=terrain)],objects=[])
                calls=[]
                def request(path,body=None):
                    self.assertIsNone(body)
                    return {'scene':view} if path.endswith('/scene') else {'state':state}
                def retreat(prefix,current):
                    calls.append(current['health']);return dict(area=1,health=17,mana=7,wallet=209,deathReason=None)
                approach=actual('approach_target',request=request,actor_within=lambda *a:True,
                                retreat_to_town=retreat,is_recovery_town=is_recovery_town,
                                json=json,route_to=lambda *a,**k:[])
                with contextlib.redirect_stdout(io.StringIO()):
                    if recover:
                        with self.assertRaises(SystemExit) as stopped:approach('/game',(0,0),1,1,level)
                        self.assertEqual(stopped.exception.code,0)
                    else:approach('/game',(0,0),1,1,level,planned_retreat=planned)
                self.assertEqual(calls,[6] if recover else [])

    def test_early_town_recovery_uses_all_merchant_flow_before_returning(self):
        state={'area':1,'deathReason':None,'merchant':None};calls=[]
        exit_scene={'width':1,'height':1,'objects':[{'state':[0,0,0,0,0,7<<2],'position':{'x':0,'y':0}}]}
        def request(path,body=None):
            if path.endswith('/scene'):return {'scene':exit_scene}
            state['area']=0 if state['area']==1 else 1;calls.append(('move',body['action']));return state
        def shops(prefix,current):
            self.assertEqual(current['area'],0);calls.append(('all-merchants',0));return current
        shop=actual('shop_for_campaign_recovery',is_recovery_town=is_recovery_town,
                    close_recovery_modals=lambda prefix,current:current,approach_target=lambda *args:True,
                    request=request,shop_in_recovery_town=shops,route_to=lambda *args,**kwargs:[1])
        self.assertEqual(shop('/game',state)['area'],1)
        self.assertEqual(calls,[('move',5),('all-merchants',0),('move',1)])

    def test_protection_upgrade_replaces_known_effect_free_bracers_only(self):
        item=dict(handle=100,name='Normal Bracers',price=105)
        records={'100':'0a0164000000000083011100380c0000030000000000',
                 '5':'0a000000000000008001000000000000000000000000'}
        gear=[dict(handle=5,slot=1,canRemove=True)]
        self.assertEqual(choose_empty_protection_upgrade([item],records,gear,314),(item,1))
        self.assertIsNone(choose_empty_protection_upgrade([item],records,[dict(handle=5,slot=1,canRemove=False)],314))
        for raw in ('0a000000000000008000000000000000000000000000',
                    '0a0164000000000083011100380c0000030000000000'):
            with self.subTest(raw=raw):
                self.assertIsNone(choose_empty_protection_upgrade([item],records|{'5':raw},gear,314))

    def test_full_pack_stops_protection_purchase_if_old_gear_cannot_be_removed(self):
        item=dict(handle=100,name='Normal Bracers',price=105)
        records={'100':'0a0164000000000083011100380c0000030000000000',
                 '5':'0a000000000000008001000000000000000000000000'}
        state=dict(area=0,wallet=314,bank=0,health=17,maximumHealth=17,deathReason=None,
                   equipment=[dict(handle=5,slot=1,canRemove=True)],bag=[],merchant=dict(stock=[item]))
        calls=[]
        def request(path,body=None):
            self.assertTrue(path.endswith('/merchant/close'),path);state['merchant']=None;return state
        def transfer(path,body):calls.append(body);return state
        shop=actual('shop_at_open_campaign_merchant',http_request=lambda *a:dict(state=dict(records=records)),
            has_timed_effect=lambda *a:False,campaign_recovery_funding_target=lambda *a:None,
            is_cure_poison_item=lambda *a:False,is_synchronous_healing_item=lambda *a:False,
            choose_armor_upgrade=lambda *a:None,choose_empty_protection_upgrade=choose_empty_protection_upgrade,
            request=request,transfer_item_and_compare=transfer)
        result,bought=shop('/game',state)
        self.assertEqual(calls,[dict(handle=5,destination='bag')])
        self.assertEqual((result['wallet'],bought),(314,[]))

    def test_early_equipment_collects_an_open_slot_and_leaves_occupied_slots(self):
        record=bytes([8,1])
        state={'area':4,'deathReason':None,'x':2,'y':3,'equipment':[{'slot':5,'handle':0},
               {'slot':2,'handle':8}],'ground':[{'handle':7}],'bag':[]}
        def request(path,body=None):
            if path.endswith('/scene'):return {'scene':{}}
            self.assertEqual(path,'/game/items/get')
            return dict(state,ground=[],bag=[{'handle':7,'equipmentSlots':[5]}])
        def route(prefix,targets,**options):
            self.assertEqual(targets,{(2,3)})
            self.assertEqual(options['avoid_actor_distance'],4)
            return []
        def equip(path,body):
            self.assertEqual(body,{'handle':7,'destination':'equipment','slot':5})
            return dict(state,ground=[],equipment=[{'slot':5,'handle':7},{'slot':2,'handle':8}])
        collect=actual('collect_early_equipment',request=request,actor_within=lambda *args:False,
                       training_actor_state=lambda *args:(b'',{7:record},False),
                       floor_items=lambda *args:[((2,3),record),((6,7),bytes([6,0]))],
                       route_to=route,pickup_equipment_slot=pickup_equipment_slot,
                       preferred_equipment_slots=preferred_equipment_slots,transfer_item_and_compare=equip)
        self.assertEqual(collect('/game',state)['equipment'][0]['handle'],7)

    def test_training_route_keeps_hostile_clearance_on_trap_fallback(self):
        state={'area':10,'x':0,'y':0}
        scene={'width':3,'height':1,'objects':[],'cells':[{'terrain':1,'objectIndex':0}]*3}
        def request(path):
            return {'scene':scene} if path.endswith('/scene') else {'state':state}
        route=actual('route_to',request=request,directions=DIRECTIONS,graphics=graphics(),
                     deque=deque,is_recovery_town=is_recovery_town)
        self.assertEqual(route('/game',(2,0)),[3,3])
        self.assertIsNone(route('/game',(2,0),excluded_positions={(1,0)}))

    def test_boss_route_can_end_on_hrungnir_while_other_creatures_block_steps(self):
        state={'area':20,'x':0,'y':0}
        actor=lambda x:{'position':{'x':x,'y':0},'index':x,'state':[x,96]}
        scene={'width':3,'height':1,'objects':[actor(2)],'cells':[{'terrain':1,'objectIndex':0}]*3}
        route=actual('route_to',request=lambda path:{'scene':scene} if path.endswith('/scene') else {'state':state},
                     directions=DIRECTIONS,graphics=graphics(),deque=deque,is_recovery_town=is_recovery_town)
        self.assertIsNone(route('/game',(2,0)))
        self.assertEqual(route('/game',(2,0),target_actor=(2,0)),[3,3])
        scene['objects'].append(actor(1))
        self.assertIsNone(route('/game',(2,0),target_actor=(2,0)))

    def test_full_pack_equipment_swap_uses_free_hand(self):
        for slot in (0,2):
            self.check_full_pack_equipment_swap(slot)

    def check_full_pack_equipment_swap(self,slot):
        def snapshot(body,hand):
            return {'deathReason':None,'equipment':[{'slot':slot,'handle':body},{'slot':7,'handle':hand}]}
        for hand in (0,3):
            with self.subTest(hand=hand):
                before=snapshot(1,hand)
                steps=[({'handle':1,'destination':'bag'},before)]
                if not hand:
                    steps.extend([({'handle':1,'destination':'hand'},snapshot(0,1)),
                                  ({'handle':2,'destination':'equipment','slot':slot},snapshot(2,1)),
                                  ({'handle':1,'destination':'bag'},snapshot(2,0))])
                def transfer(path,body):
                    expected,result=steps.pop(0)
                    self.assertEqual((path,body),('/game/items/transfer',expected))
                    return result
                swap=actual('equip_replacement_item',transfer_item_and_compare=transfer)
                self.assertEqual(swap('/game',before,1,2,slot),before if hand else snapshot(2,0))
                self.assertFalse(steps)


    def test_retreat_avoids_uncured_poisoner_when_an_alternative_route_exists(self):
        for retreat,cure,alternative,actors,expected in (
                (True,False,True,True,5),(True,False,False,True,1),
                (True,True,True,True,1),(False,False,True,True,1),
                (True,False,True,False,1)):
            with self.subTest(retreat=retreat,cure=cure,alternative=alternative,actors=actors):
                state=dict(x=2,y=1,area=14,health=10,maximumHealth=10,mana=0,
                           spells=[dict(index=12,canCast=True,manaCost=0)] if cure else [],
                           bag=[],deathReason=None,story=None)
                scene=dict(objects=[dict(state=[1,0],position=dict(x=1,y=0))] if actors else [],
                           cells=[dict(terrain=1) for _ in range(25)])
                entity=bytearray(38);entity[18]=1;entity[35]=10
                raw=dict(records={'1':entity.hex()});moves=[]
                class Moved(Exception):pass
                def request(path,body=None,**kwargs):
                    if path.endswith('/scene'):return {'scene':scene}
                    if body is None:return {'state':state}
                    moves.append(body['action']);raise Moved()
                def route(*args,**kwargs):
                    if 'excluded_positions' in kwargs:
                        self.assertIn((2,0),kwargs['excluded_positions'])
                        self.assertNotIn((2,2),kwargs['excluded_positions'])
                        return [5] if alternative else None
                    return [1]
                approach=actual('approach_target',request=request,route_to=route,
                    http_request=lambda path:{'state':raw},uncured_adjacent_poisoner=rules.uncured_adjacent_poisoner,
                    actor_within=lambda *args:True,ranged_actor_can_interrupt_rest=lambda *args:False,
                    should_cast_campaign_phase_door=lambda *args:False,directions=DIRECTIONS)
                with self.assertRaises(Moved):
                    approach('/api/games/test',(2,4),5,5,14,planned_retreat=retreat)
                self.assertEqual(moves,[expected])

    def test_boss_approach_avoids_stepping_next_to_uncured_poisoner(self):
        for alternative in (True,False):
            with self.subTest(alternative=alternative):
                state=dict(x=2,y=1,area=20,health=36,maximumHealth=36,mana=19,
                           spells=[],bag=[],deathReason=None,story=None)
                scene=dict(objects=[dict(state=[1,0],position=dict(x=1,y=0)),
                                    dict(state=[2,0],position=dict(x=4,y=4))],
                           cells=[dict(terrain=1) for _ in range(25)])
                poisoner=bytearray(38);poisoner[18]=1;poisoner[35]=10
                raw=dict(records={'1':poisoner.hex(),'2':bytes(38).hex()});moves=[]
                class Moved(Exception):pass
                def request(path,body=None,**kwargs):
                    if path.endswith('/scene'):return {'scene':scene}
                    if body is None:return {'state':state}
                    moves.append(body['action']);raise Moved()
                def route(*args,**kwargs):
                    if 'excluded_positions' in kwargs:return [5] if alternative else None
                    return [1]
                approach=actual('approach_target',request=request,route_to=route,
                    http_request=lambda path:{'state':raw},uncured_adjacent_poisoner=rules.uncured_adjacent_poisoner,
                    actor_within=lambda *args:False,ranged_actor_can_interrupt_rest=lambda *args:False,
                    should_cast_campaign_phase_door=lambda *args:False,directions=DIRECTIONS)
                if alternative:
                    with self.assertRaises(Moved):approach('/api/games/test',(4,4),5,5,20,target_handle=2)
                    self.assertEqual(moves,[5])
                else:self.assertIsNone(approach('/api/games/test',(4,4),5,5,20,target_handle=2))

    def test_final_floor_retreat_relocates_when_poisoner_blocks_safe_route(self):
        state=dict(x=2,y=1,area=20,health=36,maximumHealth=36,mana=19,
                   spells=[],bag=[],deathReason=None,story=None)
        scene=dict(objects=[dict(state=[1,0],position=dict(x=1,y=0))],
                   cells=[dict(terrain=1) for _ in range(25)])
        poisoner=bytearray(38);poisoner[18]=1;poisoner[35]=10
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':state}
            self.fail('Moved next to an uncured poisoner')
        def route(*args,**kwargs):return None if 'excluded_positions' in kwargs else [1]
        approach=actual('approach_target',request=request,route_to=route,
            http_request=lambda path:{'state':{'records':{'1':poisoner.hex()}}},
            uncured_adjacent_poisoner=rules.uncured_adjacent_poisoner,
            actor_within=lambda *args:False,ranged_actor_can_interrupt_rest=lambda *args:False,
            should_cast_campaign_phase_door=lambda *args:False,directions=DIRECTIONS)
        self.assertIsNone(approach('/api/games/test',(2,4),5,5,20,planned_retreat=True))

    def test_recorded_blocker_approach_does_not_step_next_to_viper(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-viper-blocker-before.json.gz','rt') as f:
            capture=json.load(f)
        state=capture['state'];dev=capture['dev']
        viper=next(int(k) for k,v in dev['records'].items() if len(bytes.fromhex(v))>1 and bytes.fromhex(v)[1]==21)
        scene=dict(objects=[dict(state=[viper&255,viper>>8],position=dict(x=8,y=33))])
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':state}
            self.fail('Moved into Viper attack range')
        fight=actual('fight_route_blocker',request=request,route_to=lambda *a,**k:[6,6],
            route_prefix_to_actor=lambda *a:([6],(8,33)),
            should_cast_campaign_phase_door=lambda *a:False,actor_within=lambda *a:False,
            http_request=lambda *a:{'state':dev},uncured_adjacent_poisoner=rules.uncured_adjacent_poisoner,
            directions=DIRECTIONS)
        self.assertFalse(fight('/api/games/test',(8,33),64,64,20))

    def test_area2_retreat_keeps_planned_move_after_clearance_fallback(self):
        state = {'x': 0, 'y': 0, 'area': 2, 'health': 4, 'maximumHealth': 11,
                 'mana': 1, 'spells': [], 'deathReason': None, 'story': None}
        calls = []
        def request(path, body=None, **kwargs):
            if path.endswith('/scene'): return {'scene': {}}
            if path.endswith('/move'):
                calls.append(kwargs)
                self.assertFalse(kwargs['auto_phase_door'])
                state['x'] = 1
                return dict(state)
            return {'state': dict(state)}
        def route(prefix, target, width, height, **kwargs):
            if state['x'] == 1:
                self.assertEqual(kwargs['avoid_actor_distance'], 4)
                return []
            return [3] if kwargs['avoid_actor_distance'] <= 1 else None
        approach = actual('approach_target', request=request, route_to=route,
                          actor_within=lambda *args: True, directions=DIRECTIONS,
                          should_cast_campaign_phase_door=lambda *args: True)
        result = approach('/api/games/a', (1, 0), 2, 1, 2, planned_retreat=True)
        self.assertEqual((result[0]['x'], result[0]['y']), (1, 0))
        self.assertEqual(len(calls), 1)

    def test_blocker_approach_returns_to_route_planner_after_phase_door(self):
        state={'area':11,'x':49,'y':10,'clock':1,'health':5,'maximumHealth':11,'mana':4,'spells':[]}
        scene={'objects':[{'position':{'x':52,'y':10},'state':[1,0]}]}
        commands=[]
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':state}
            commands.append(body['action'])
            return dict(state,x=44,y=3,deathReason=None,story=None)
        fight=actual('fight_route_blocker',request=request,directions=DIRECTIONS,
                     route_to=lambda *a,**k:[3,3,3],route_prefix_to_actor=lambda *a:([3,3],(52,10)),
                     should_cast_campaign_phase_door=lambda *a:False,actor_within=lambda *a:True)
        self.assertTrue(fight('/api/games/test',(44,3),64,64,11))
        self.assertEqual(commands,[3])

    def test_blocker_approach_returns_to_route_planner_after_an_ordinary_step(self):
        state={'area':11,'x':49,'y':10,'clock':1,'health':5,'maximumHealth':11,'mana':4,'spells':[]}
        scene={'objects':[{'position':{'x':52,'y':10},'state':[1,0]}]}
        commands=[]
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':state}
            commands.append(body['action'])
            return dict(state,x=50,y=10,deathReason=None,story=None)
        fight=actual('fight_route_blocker',request=request,directions=DIRECTIONS,
                     route_to=lambda *a,**k:[3,3,3],route_prefix_to_actor=lambda *a:([3,3],(52,10)),
                     should_cast_campaign_phase_door=lambda *a:False,actor_within=lambda *a:True)
        self.assertTrue(fight('/api/games/test',(44,3),64,64,11))
        self.assertEqual(commands,[3])

    def test_adjacent_arrow_uses_native_view_before_selecting_a_target(self):
        for targets,expected in (([(13,46)],None),([(14,47)],None),
                ([(14,45)],[14,45]),([(15,46)],[15,46]),
                ([(13,45),(15,46)],[15,46])):
            with self.subTest(targets=targets):
                state=dict(x=14,y=46,health=20,maximumHealth=32,mana=3,
                    spells=[dict(index=index,manaCost=1,canCast=True) for index in (3,4)])
                data=bytearray(65536);struct.pack_into('<H',data,0x3d84,14)
                struct.pack_into('<H',data,0x4be8,19);struct.pack_into('<HH',data,0x412c,864,896)
                view=dict(objects=[dict(state=[index+1,0],position=dict(x=x,y=y))
                    for index,(x,y) in enumerate(targets)])
                casts=[];proofs=[];result=dict(state,casting=None,deathReason=None,message='')
                def read(path):
                    if path.endswith('/scene'):return dict(scene=view)
                    self.assertTrue(path.endswith('/step-state'));return dict(state=dict(data=data.hex()))
                def request(path,body):
                    self.assertTrue(path.endswith('/spells/cast'))
                    casts.append(body['index']);return result
                cast=actual('cast_magic_arrow_at_adjacent_actor',http_request=read,request=request,
                    map_target_in_view=rules.map_target_in_view,
                    compare_public_step=lambda operation,inputs,*a,**k:proofs.append(inputs['target']) or {})
                observed=cast('/api/games/test',state)
                if expected is None:
                    self.assertIs(observed,state);self.assertEqual(casts,[]);self.assertEqual(proofs,[])
                else:
                    self.assertIs(observed,result);self.assertEqual(casts,[3]);self.assertEqual(proofs,[expected])

    def test_adjacent_arrow_keeps_escape_mana(self):
        for mana,reads in ((1,[]),(2,['/api/games/test/scene'])):
            state=dict(health=12,maximumHealth=20,mana=mana,
                spells=[dict(index=index,manaCost=1,canCast=True) for index in (3,4)])
            calls=[]
            def read(path):calls.append(path);return dict(scene=dict(objects=[]))
            cast=actual('cast_magic_arrow_at_adjacent_actor',http_request=read)
            self.assertIs(cast('/api/games/test',state),state)
            self.assertEqual(calls,reads)

    def test_targeted_spell_death_emits_its_bound_native_classification(self):
        from accept_episode_one_ending import native_matched_death_details
        for index in (2,3,7):
            for dead in (False,True):
                with self.subTest(index=index,dead=dead):
                    state=dict(casting=None,deathReason='Killed by a Gray Wolf' if dead else None,message='spell')
                    proof=dict(status='native-managed-public-match',randomDraws=3);deaths=[]
                    cast=actual('cast_targeted_spell',http_request=lambda path,body=None:state if body is not None else {'state':{}},
                        select_pending_spells=lambda game,current:(current,[]),test_now='fixed',json=json,
                        compare_public_step=lambda *a,**k:proof,death_comparisons=deaths)
                    with contextlib.redirect_stdout(io.StringIO()) as output:
                        self.assertIs(cast('/api/games/test',(1,2),index),state)
                    self.assertEqual(native_matched_death_details(output.getvalue()) is not None,dead)
                    self.assertEqual(deaths,[proof] if dead else [])

    def test_training_cast_uses_shared_affordable_spell_selection(self):
        spells=[dict(index=index,manaCost=cost,canCast=True) for index,cost in ((7,2),(3,1),(4,1))]
        for mana,index in ((2,3),(3,7)):
            cast=actual('cast_training_bolt',http_request=lambda *a:dict(state=dict(spells=spells,mana=mana)),
                training_bolt_index=rules.training_bolt_index,cast_targeted_spell=lambda prefix,target,index:index)
            self.assertEqual(cast('/api/games/test',(3,2)),index)
        cast=actual('cast_training_bolt',http_request=lambda *a:dict(state=dict(spells=spells,mana=1)),
            training_bolt_index=rules.training_bolt_index,cast_targeted_spell=lambda *a:self.fail('Spent escape reserve'))
        with self.assertRaisesRegex(ValueError,'mana for recovery'):cast('/api/games/test',(3,2))

    def test_spell_learning_retains_preference_then_uses_offered_attack_fallback(self):
        for preferred,offers,expected in ((5,[0,3],3),(5,[0,7],7),(5,[3,5],5),(0,[0,3],0),(5,[0,1],0)):
            chosen=[]
            def learn(path,body):
                chosen.append(body['index']);return dict(spellChoice=None)
            select=actual('select_pending_spells',preferred_spell=preferred,http_request=learn)
            state,choices=select('test',dict(spellChoice=dict(choices=[dict(index=i) for i in offers])))
            self.assertEqual(chosen,[expected]);self.assertEqual(choices,[expected])

    def test_early_descent_retrains_after_recovery_exposes_a_safe_target(self):
        initial=dict(area=3,level=2,health=9,maximumHealth=11,mana=3,maximumMana=5,spells=[],deathReason=None)
        recovered=dict(initial,health=11,mana=5)
        trained=dict(recovered,x=46,y=42)
        returned=dict(trained,x=27,y=38)
        for targets in ([],[(46,42)]):
            with self.subTest(targets=targets):
                calls=[]
                def train(prefix,area):calls.append(('train',area));return trained
                def approach(prefix,area,terrain):calls.append(('approach',area,terrain));return returned,{},4
                def positions(prefix,state):
                    self.assertIs(state,recovered)
                    return targets
                prepare=actual('prepare_for_descent',recover_safely=lambda prefix,state:recovered,
                    ready_healing_potion=lambda prefix,state:state,http_request=lambda path:{'state':{}},
                    training_actor_positions=positions,train_current_floor=train,
                    approach_stair_with_phase_door=approach)
                result=prepare('/api/games/test',initial,4)
                self.assertIs(result,returned if targets else recovered)
                self.assertEqual([('train',3),('approach',3,19)] if targets else [],calls)

    def test_cave_descent_banks_depleted_mana_in_town_before_more_exploration(self):
        state=dict(area=16,health=21,mana=5,maximumMana=11,deathReason=None)
        town=dict(area=7,health=21,mana=5,wallet=79,deathReason=None)
        descend=actual('prepare_for_descent',recover_safely=lambda *a:state,
            retreat_to_town=lambda *a:town,is_recovery_town=rules.is_recovery_town,json=json)
        with contextlib.redirect_stdout(io.StringIO()) as output:
            with self.assertRaises(SystemExit):descend('/api/games/test',state,17)
        self.assertIn('PUBLIC_CAMPAIGN_RETREAT_TOWN',output.getvalue())
        failed=dict(town,area=16)
        descend=actual('prepare_for_descent',recover_safely=lambda *a:state,
            retreat_to_town=lambda *a:failed,is_recovery_town=rules.is_recovery_town,json=json)
        with contextlib.redirect_stdout(io.StringIO()) as output:
            with self.assertRaises(SystemExit):descend('/api/games/test',state,17)
        self.assertIn('PUBLIC_TRAINING_RETREAT_BLOCKED',output.getvalue())

    def test_prepares_identified_escape_scroll_before_boss_descent(self):
        state=dict(bag=[dict(name='Scroll of Phase Door',handle=71)],equipment=[dict(slot=7,handle=0)],
                   health=39,maximumHealth=39,spells=[],deathReason=None,area=18,mana=16,maximumMana=20)
        held=[]
        def prepare(transfer,prefix,player,handle):
            held.append(handle)
            return player,7
        ready=actual('ready_final_floor_scroll',actor_within=lambda *a:False,prepare_original_item_use=prepare,
                     transfer_item_and_compare=None)
        descend=actual('prepare_for_descent',recover_safely=lambda prefix,s:s,ready_final_floor_scroll=ready,
                       http_request=lambda path:{'state':{}},ready_healing_potion=lambda prefix,s:s)
        for level in (19,20):self.assertIs(descend('/api/games/test',state,level),state)
        self.assertEqual(held,[71])

    def test_recorded_area20_boss_takes_priority_over_distant_healing(self):
        import gzip
        # Captured from the earned area-20 checkpoint in the verified 5bbd15dc host.
        fixture_path=Path(__file__).with_name('fixtures')/'area20_boss_priority.json.gz'
        with gzip.open(fixture_path,'rt') as source:fixture=json.load(source)
        player,view,dev=fixture['player'],fixture['scene'],fixture['dev']
        def route(prefix,target,*args,**kwargs):
            self.assertEqual(target,(30,47))
            self.fail('Recorded boss floor pursued distant healing before Hrungnir')
        collect=actual('collect_floor_healing',http_request=lambda path:dict(state=dev),
            has_timed_effect=rules.has_timed_effect,is_cure_poison_item=rules.is_cure_poison_item,
            is_mana_restoration_item=rules.is_mana_restoration_item,
            is_synchronous_healing_item=rules.is_synchronous_healing_item,
            can_neutralize_poison=actual('can_neutralize_poison'),actor_within=lambda *a:False,
            request=lambda path:dict(scene=view),campaign_recovery_item_types=rules.campaign_recovery_item_types,
            floor_item_tiles=rules.floor_item_tiles,route_to=route)
        self.assertIs(collect('/api/games/test',player,20),player)

    def test_final_floor_casts_shield_before_boss_approach_with_bolts_available(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=5,canCast=True,manaCost=1)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        finish=actual('finish_public_part_one',actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,
            collect_floor_healing=lambda prefix,state,level:state,request=lambda path:dict(scene=view),
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:False,can_cast_training_bolt=lambda *a:True,
            should_refresh_final_floor=lambda *a:False,final_floor_refresh_attempted=set(),
            cast_shield=lambda prefix:(_ for _ in ()).throw(StopIteration('shielded')),
            nearest_campaign_target_order=lambda *a:self.fail('Approached boss without shield'))
        with self.assertRaisesRegex(StopIteration,'shielded'):finish('/api/games/test',player)

    def test_final_floor_does_not_cast_shield_under_ranged_threat(self):
        player=dict(area=20,x=0,y=0,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=5,canCast=True,manaCost=1)])
        view=dict(width=1,height=1,cells=[dict(terrain=18)],objects=[dict(position=dict(x=0,y=0),state=[60,96,0,0])])
        def retreat(*args,**kwargs):raise StopIteration('retreat to prepare Shield')
        finish=actual('finish_public_part_one',actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:True,collect_floor_healing=lambda prefix,state,level:state,
            request=lambda path:dict(scene=view),http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'})),
            has_player_shield=lambda *a:False,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),stair_routes=lambda *a:{(0,0):[]},nearest_target_order=list,
            approach_target=retreat,cast_shield=lambda *a:self.fail('Cast Shield under ranged threat'))
        with self.assertRaisesRegex(StopIteration,'retreat to prepare Shield'):finish('/api/games/test',player)

    def test_final_floor_low_mana_recovers_before_boss_engagement(self):
        player=dict(area=20,x=50,y=5,mana=5,maximumMana=21,health=36,
                    maximumHealth=36,deathReason=None,spells=[])
        view=dict(width=1,height=1,cells=[dict(terrain=18)],objects=[
            dict(position=dict(x=0,y=0),state=[60,96,0,0])])
        records={'24636':'104a5a005a00'}
        def approach(*args,**kwargs):raise StopIteration('recover before engaging')
        finish=actual('finish_public_part_one',actor_within=lambda *a:True,
            collect_floor_healing=lambda prefix,state,level:state,
            request=lambda path:dict(scene=view),http_request=lambda path:dict(state=dict(records=records)),
            has_player_shield=lambda *a:False,can_cast_training_bolt=lambda *a:False,
            should_refresh_final_floor=lambda *a:False,final_floor_refresh_attempted=set(),
            stair_routes=lambda *a:{(0,0):[]},nearest_target_order=list,approach_target=approach,
            nearest_campaign_target_order=lambda *a:self.fail('engaged boss before recovery'))
        with self.assertRaisesRegex(StopIteration,'recover before engaging'):
            finish('/api/games/test',player)

    def test_boss_approach_keeps_a_half_mana_reserve_available(self):
        player=dict(area=20,x=50,y=5,mana=11,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,story=None,spells=[])
        view=dict(objects=[dict(position=dict(x=38,y=36),state=[60,96])])
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        approach=actual('approach_target',request=read,route_to=lambda *a,**k:[],
            retreat_final_floor_for_recovery=lambda *a:self.fail('Retreated with more than half mana'))
        self.assertIs(approach('/api/games/test',(38,36),64,64,20,target_handle=24636)[0],player)
        costly=dict(player,spells=[dict(index=4,canCast=True,manaCost=7),dict(index=5,canCast=True,manaCost=6)])
        self.assertFalse(rules.final_floor_resources_ready(costly))

    def test_boss_approach_leaves_low_mana_recovery_to_caller(self):
        player=dict(area=20,x=50,y=5,mana=5,maximumMana=21,health=36,
                    maximumHealth=36,deathReason=None,story=None,spells=[])
        view=dict(objects=[dict(position=dict(x=38,y=36),state=[60,96])])
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        approach=actual('approach_target',request=read,
            retreat_final_floor_for_recovery=lambda *a:self.fail('Recovery would be repeated by caller'),
            actor_within=lambda *a:True,route_to=lambda *a,**k:self.fail('continued boss approach on low mana'))
        self.assertIsNone(approach('/api/games/test',(38,36),64,64,20,target_handle=24636))

    def test_recorded_low_resource_boss_stop_attempts_recovery(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-145eb369-terminal.json.gz','rt') as f:
            capture=json.load(f)
        terminal=capture['state'];view=capture['scene'];handle=capture['nearbyActorHandle']
        # The nearby recorded actor stands in for the boss; the route branch is driven by its handle.
        for outcome in ('recovered','blocked','death'):
            with self.subTest(outcome=outcome):
                player=dict(terminal,health=36,mana=21);calls=[]
                def read(path,body=None,**kwargs):
                    return dict(scene=view) if path.endswith('/scene') else dict(state=dict(player))
                def approach(*args,**kwargs):
                    player.update(terminal);return None
                def retreat(prefix,state):
                    calls.append((state['area'],state['health'],state['mana']))
                    if outcome=='death':
                        player.update(health=-11,mana=9,deathReason='Killed by Hrungnir, The Hill Giant Lord')
                        return dict(player)
                    if outcome=='blocked':return None
                    player.update(area=19,health=36,mana=21);return dict(player)
                finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
                    collect_floor_healing=lambda prefix,state,level:state,
                    http_request=lambda path:dict(state=dict(records={str(handle):'104a5a005a00'},data='00')),
                    has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
                    final_floor_refresh_attempted=set(),nearest_campaign_target_order=lambda targets,*a:list(targets),
                    approach_target=approach,retreat_final_floor_for_recovery=retreat,
                    continue_public_campaign_from_floor=lambda prefix,state:('resumed',state['area']))
                output=io.StringIO()
                with contextlib.redirect_stdout(output):result=finish('/api/games/test',player)
                self.assertEqual(calls,[(20,22,13)])
                if outcome=='death':
                    self.assertIsNone(result)
                    self.assertIn('death during recovery on the Hrungnir approach',output.getvalue())
                    self.assertIn(player['deathReason'],output.getvalue())
                    self.assertNotIn('could not leave Level20',output.getvalue())
                elif outcome=='recovered':self.assertEqual(result,('resumed',19))
                else:
                    self.assertIsNone(result)
                    self.assertIn('recovery could not leave Level20',output.getvalue())

    def test_recoverable_boss_stop_gets_one_final_bounded_retreat(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-recoverable-terminal.json.gz','rt') as f:
            terminal=json.load(f)
        player=dict(terminal,health=36,mana=21);calls=[]
        view=dict(width=64,height=64,cells=[dict(terrain=1) for _ in range(4096)],
                  objects=[dict(position=dict(x=19,y=29),state=[60,96,0,0])])
        def read(path,body=None,**kwargs):
            return dict(scene=view) if path.endswith('/scene') else dict(state=dict(player))
        def approach(*args,**kwargs):player.update(terminal);return None
        def retreat(prefix,state):
            calls.append(state['area'])
            if len(calls)==1:return None
            player.update(area=19,health=36,mana=13);return dict(player)
        finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
            collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),final_floor_last_retreat_attempted=set(),
            nearest_campaign_target_order=lambda targets,*a:list(targets),approach_target=approach,
            retreat_final_floor_for_recovery=retreat,
            continue_public_campaign_from_floor=lambda prefix,state:('resumed',state['area']))
        self.assertEqual(finish('/api/games/test',player),('resumed',19))
        self.assertEqual(calls,[20,20])

    def test_ready_boss_reentry_requires_progress_and_is_bounded(self):
        # 93a45614 recovered from 23 HP at (8,36) to 32 HP at (8,30) with 18 mana.
        for boss_health,handle,escape in ((83,24636,False),(90,24636,False),(83,25562,False),
                                          (90,25562,False),(90,25562,'clear'),(90,25562,'threat')):
            with self.subTest(boss_health=boss_health,handle=handle,escape=escape):
                with gzip.open(Path(__file__).with_name('fixtures')/'area20-recoverable-terminal.json.gz','rt') as f:
                    terminal=json.load(f)
                player=dict(terminal,health=36,mana=21);calls=[];progress_used=set()
                view=dict(width=64,height=64,cells=[dict(terrain=1) for _ in range(4096)],
                          objects=[dict(position=dict(x=19,y=29),state=[60,96,0,0])])
                def read(path,body=None,**kwargs):
                    return dict(scene=view) if path.endswith('/scene') else dict(state=dict(player))
                def approach(*args,**kwargs):
                    calls.append('approach')
                    self.assertLessEqual(len(calls),2)
                    player.update(terminal)
                    if escape:player.update(x=8,y=36,health=23,mana=18)
                    return None
                def retreat(prefix,state):
                    view['objects'][0]['state'][:2]=handle.to_bytes(2,'little')
                    player.update(health=36,mana=21)
                    if escape:player.update(x=8,y=30,health=32,mana=18)
                    return dict(player)
                def dev(path):
                    records={'24636':'104a5a005a00'}
                    if calls:
                        records['24636']='104901005a00'
                        records[str(handle)]=bytes([0x10,74,boss_health,0,90,0]).hex()
                    return dict(state=dict(records=records,data='00'))
                finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
                    ranged_actor_can_interrupt_rest=lambda *a:escape=='threat',
                    collect_floor_healing=lambda prefix,state,level:state,http_request=dev,
                    has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
                    final_floor_refresh_attempted=set(),final_floor_reentry_attempted={'test'},
                    final_floor_last_retreat_attempted={'test'},final_floor_boss_health={'test':90},
                    final_floor_progress_reentry_attempted=progress_used,
                    nearest_campaign_target_order=lambda targets,*a:list(targets),
                    approach_target=approach,retreat_final_floor_for_recovery=retreat)
                output=io.StringIO()
                with contextlib.redirect_stdout(output):
                    self.assertIsNone(finish('/api/games/test',player))
                retry=boss_health<90 or escape=='clear'
                self.assertEqual(len(calls),2 if retry else 1)
                self.assertEqual(progress_used,{'test'} if retry else set())
                self.assertIn('resources recovered on Level20 but bounded boss re-entry exhausted',output.getvalue())

    def test_recorded_low_resource_unreachable_stair_attempts_relocation(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-unreachable-stair-reload.json.gz','rt') as f:
            capture=json.load(f)
        player=capture['state'];view=capture['scene'];dev=capture['dev']
        def recover(prefix,state):raise StopIteration('bounded relocation')
        finish=actual('finish_public_part_one',request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            http_request=lambda path:dict(state=dev),collect_floor_healing=lambda prefix,state,level:state,
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),final_floor_reentry_attempted=set(),stair_routes=lambda *a:{(36,9):None},
            nearest_target_order=list,retreat_final_floor_for_recovery=recover,
            rest_for_mana=lambda prefix:dict(player,mana=21))
        with self.assertRaisesRegex(StopIteration,'bounded relocation'):
            finish('/api/games/test',player)

    def test_recorded_unreachable_stair_resumes_after_resources_recover(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-unreachable-stair-reload.json.gz','rt') as f:
            capture=json.load(f)
        player=capture['state'];view=capture['scene'];dev=capture['dev'];calls=[];used=set()
        def collect(prefix,state,level):
            calls.append(state['health'])
            if len(calls)==2:raise StopIteration('resumed on Level20')
            return state
        def recover(prefix,state):return dict(state,health=31,mana=12)
        finish=actual('finish_public_part_one',request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            http_request=lambda path:dict(state=dev),collect_floor_healing=collect,
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),final_floor_reentry_attempted=used,stair_routes=lambda *a:{(36,9):None},
            nearest_target_order=list,retreat_final_floor_for_recovery=recover)
        with self.assertRaisesRegex(StopIteration,'resumed on Level20'):finish('/api/games/test',player)
        self.assertEqual(calls,[23,31])
        self.assertEqual(used,{'test'})

    def test_unreachable_stair_rechecks_live_state_after_interrupted_recovery(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-unreachable-stair-reload.json.gz','rt') as f:
            capture=json.load(f)
        player=dict(capture['state']);view=capture['scene'];dev=capture['dev'];calls=[]
        def collect(prefix,state,level):
            calls.append(state['health'])
            if len(calls)==2:raise StopIteration('resumed ready state')
            return state
        def recover(prefix,state):player.update(health=36,mana=17);return None
        finish=actual('finish_public_part_one',request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            http_request=lambda path:dict(state=dev),collect_floor_healing=collect,
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),final_floor_reentry_attempted=set(),stair_routes=lambda *a:{(36,9):None},
            nearest_target_order=list,retreat_final_floor_for_recovery=recover,
            rest_for_mana=lambda prefix:dict(player,mana=21))
        with self.assertRaisesRegex(StopIteration,'resumed ready state'):finish('/api/games/test',player)
        self.assertEqual(calls,[23,36])

    def test_interrupted_return_to_boss_floor_attempts_bounded_recovery(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-interrupted-arrival-recovery.json.gz','rt') as f:
            capture=json.load(f)
        player=capture['state'];view=capture['scene'];dev=capture['dev']
        finish=actual('finish_public_part_one',request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            http_request=lambda path:dict(state=dev),collect_floor_healing=lambda prefix,state,level:state,
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted={'test'},final_floor_shield_recovery_attempted=set(),
            retreat_final_floor_for_recovery=lambda *a:(_ for _ in ()).throw(StopIteration('recover again')))
        with self.assertRaisesRegex(StopIteration,'recover again'):finish('/api/games/test',player)

    def test_interrupted_return_does_not_repeat_extra_recovery(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-interrupted-arrival-recovery.json.gz','rt') as f:
            capture=json.load(f)
        player=capture['state'];view=capture['scene'];dev=capture['dev'];calls=[];used=set()
        finish=actual('finish_public_part_one',request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            http_request=lambda path:dict(state=dev),collect_floor_healing=lambda prefix,state,level:state,
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted={'test'},final_floor_shield_recovery_attempted=used,
            retreat_final_floor_for_recovery=lambda *a:calls.append('recover'))
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertIsNone(finish('/api/games/test',player))
            self.assertIsNone(finish('/api/games/test',player))
        self.assertEqual((calls,used),(['recover'],{'test'}))

        # area20-volley-escape POST 1442. Both returns were used before the injured landing.
        player=dict(player,health=21,maximumHealth=36,mana=14,maximumMana=21)
        used.clear();calls.clear()
        def heal(prefix,state):
            calls.append('heal')
            player.update(x=43,y=27,health=36,mana=12)
            return player
        def approach(prefix,point,*args,**kwargs):
            self.assertEqual((player['health'],player['mana']),(36,12))
            self.assertEqual(point,(32,40))
            raise StopIteration('engage')
        def scene(path):
            if not path.endswith('/scene'):return dict(state=player)
            return dict(scene=dict(width=64,height=64,objects=[
                dict(position=dict(x=32 if calls else 38,y=40),state=[60,96,0,0])]))
        finish.__globals__.update(request=scene,retreat_final_floor_for_recovery=heal,
            final_floor_retreat_resume_attempted={'test'},final_floor_boss_health={'test':90},
            http_request=lambda *a:dict(state=dict(records={'24636':'104a5a005a00'})),
            nearest_campaign_target_order=lambda points,*a:list(points),approach_target=approach)
        with self.assertRaisesRegex(StopIteration,'engage'):finish('/api/games/test',player)
        self.assertEqual((calls,used),(['heal'],{'test'}))

    def test_recorded_unshielded_boss_stop_has_one_bounded_recovery(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-shield-recovery-stop.json.gz','rt') as f:
            capture=json.load(f)
        original=capture['state'];player=dict(original);handle=capture['bossHandle'];x,y=capture['bossPosition']
        scene=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=x,y=y),
            state=[handle&255,handle>>8,0,0])]);recoveries=[];used=set()
        def request(path,body=None,**kwargs):
            return dict(scene=scene) if path.endswith('/scene') else dict(state=dict(player))
        def retreat(prefix,state):
            recoveries.append((state['area'],state['health'],state['mana']))
            player.update(area=19,health=36,mana=21);return dict(player)
        finish=actual('finish_public_part_one',request=request,actor_within=lambda *a:True,
            ranged_actor_can_interrupt_rest=lambda *a:True,collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda *a:dict(state=capture['dev']),has_player_shield=rules.has_player_shield,
            final_floor_refresh_attempted={'test'},final_floor_shield_recovery_attempted=used,
            should_refresh_final_floor=rules.should_refresh_final_floor,
            retreat_final_floor_for_recovery=retreat,continue_public_campaign_from_floor=lambda prefix,state:'continued')
        with contextlib.redirect_stdout(io.StringIO()):result=finish('/api/games/test',player)
        self.assertEqual((result,recoveries),('continued',[(20,28,11)]))
        player.update(original)
        with contextlib.redirect_stdout(io.StringIO()) as output:result=finish('/api/games/test',player)
        self.assertIsNone(result)
        self.assertEqual(len(recoveries),1)
        self.assertIn('cannot safely prepare Shield after bounded final-floor recovery',output.getvalue())

    def test_recorded_boss_hit_escapes_before_stair_withdrawal(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-145eb369-terminal.json.gz','rt') as f:
            capture=json.load(f)
        player=capture['state'];calls=[]
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=capture['scene'])
            self.fail('Moved before escaping the nearby threat')
        def phase(prefix):calls.append('phase');return dict(player,area=19)
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,
            cast_phase_door=phase,route_to=lambda *a,**k:self.fail('Planned a walking route before escape'))
        result=retreat('/api/games/test',player)
        self.assertEqual((calls,result['area']),(['phase'],19))

    def test_boss_approach_partial_level19_recovery_returns_to_town(self):
        initial=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,
                     maximumHealth=36,deathReason=None,spells=[])
        recovered=dict(initial,area=19,mana=10)
        town=dict(recovered,area=7,mana=21)
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        calls=[]
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=recovered)
        recover_on_way=False
        def to_town(prefix,state,*,resume_final_floor):
            calls.append(resume_final_floor)
            return dict(state,mana=20) if recover_on_way and resume_final_floor else town
        finish=actual('finish_public_part_one',actor_within=lambda *a:False,
            collect_floor_healing=lambda prefix,state,level:state,request=read,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:False,can_cast_training_bolt=lambda *a:False,
            should_refresh_final_floor=lambda *a:False,final_floor_refresh_attempted=set(),
            nearest_campaign_target_order=lambda targets,*a:list(targets),approach_target=lambda *a,**k:None,
            retreat_to_town=to_town,is_recovery_town=lambda area:area==7,campaign_poison_requires_town=lambda *a:False,
            continue_public_campaign_from_floor=lambda prefix,state:('resumed',state['area']))
        with contextlib.redirect_stdout(io.StringIO()):result=finish('/api/games/test',initial)
        self.assertEqual((result,calls),(('resumed',7),[True]))
        recover_on_way=True;calls.clear()
        with contextlib.redirect_stdout(io.StringIO()):result=finish('/api/games/test',initial)
        self.assertEqual((result,calls),(('resumed',19),[True]))
        with contextlib.redirect_stdout(io.StringIO()):result=finish('/api/games/test',initial)
        self.assertEqual((result,calls),(('resumed',7),[True,False]))
        recovered['mana']=19;calls.clear()
        with contextlib.redirect_stdout(io.StringIO()):result=finish('/api/games/test',initial)
        self.assertEqual((result,calls),(('resumed',19),[]))

    def test_hrungnir_volley_breaks_off_when_wounded_and_surrounded(self):
        player=dict(area=20,x=32,y=36,health=21,maximumHealth=36,mana=13,deathReason=None,
                    spells=[dict(index=i,canCast=True,manaCost=1) for i in (3,4)])
        objects=[dict(position=dict(x=x,y=y),state=list(handle.to_bytes(2,'little')))
                 for x,y,handle in [(34,37,25042),(32,37,25166),(33,36,25064)]]
        fire=actual('fire_hrungnir_volley',request=lambda path:dict(scene=dict(objects=objects)),
            find_hrungnir=rules.find_hrungnir,actor_safe=rules.actor_safe,
            http_request=lambda path:dict(state=dict(data='',records={'25042':'104a4800'})),
            map_target_in_view=lambda *a:True,bolt_path_clear=lambda *a:True,
            graphics=graphics(),cast_training_bolt=lambda *a:self.fail('fatal fourth arrow'))
        self.assertIs(fire('/api/games/test',player,25042),player)

    def test_hrungnir_volley_retargets_then_preserves_escape_mana(self):
        for mana,hp,clear,expected in [(4,12,True,1),(4,6,True,2),(2,6,True,1),(4,6,False,0)]:
            shots=[]
            player=dict(area=20,x=39,y=36,health=28,maximumHealth=36,mana=mana,
                        spells=[dict(index=i,canCast=True,manaCost=1) for i in (3,4)],deathReason=None)
            def read(path):
                actor=dict(position=dict(x=38+len(shots),y=39),state=[60,96])
                return dict(scene=dict(objects=[actor]))
            def cast(prefix,target,boss):
                shots.append(target)
                return dict(player,health=7,mana=mana-len(shots),message='The Magic Arrow hit Hrungnir!',
                            story=dict(id=10) if len(shots)==2 else None)
            fire=actual('fire_hrungnir_volley',request=read,find_hrungnir=rules.find_hrungnir,
                http_request=lambda path:dict(state=dict(data='',records={'24636':f'104a{hp:02x}00'})),
                map_target_in_view=lambda *a:True,bolt_path_clear=lambda *a:clear,
                graphics=graphics(),cast_training_bolt=cast)
            fire('/api/games/test',player,24636)
            self.assertEqual(shots,[(38,39),(39,39)][:expected])

    def test_east_guard_recovery_stops_on_interruption_or_wrong_landing(self):
        for danger in (True,False):
            player=dict(area=20,x=20,y=6,mana=15,maximumMana=21,health=36,maximumHealth=36,deathReason=None)
            actions=[]
            def act(name,**changes):
                actions.append(name)
                player.update(changes)
                return player
            clear=actual('clear_east_guards',rest_for_mana=lambda prefix:act('rest',mana=21),
                actor_within=lambda *a:danger,cast_shield=lambda prefix:act('shield',mana=20),
                request=lambda *a,**kw:act('move',x=player['x']+1),
                cast_phase_door=lambda prefix:act('phase',x=18,y=14,mana=19))
            clear('/game',player,(19,14,29))
            self.assertEqual(actions,['rest'] if danger else ['rest','shield','move','move','phase'])

    def test_east_guard_corridor_requires_cover_and_clear_exit(self):
        view=dict(width=40,height=24,cells=[dict(terrain=0) for _ in range(960)])
        for y,start,end in [(6,18,23),(14,10,30)]:
            for x in range(start,end):view['cells'][y*40+x]['terrain']=1
        self.assertEqual(rules.east_guard_corridor(view,(20,6),(9,12)),(19,14,29))
        self.assertIsNone(rules.east_guard_corridor(view,(20,6),(13,12)))
        view['cells'][14*40+24]['terrain']=0
        self.assertIsNone(rules.east_guard_corridor(view,(20,6),(9,12)))

    def test_north_passage_staging_uses_terrain_and_stops_before_wall(self):
        scene=dict(width=48,height=32,cells=[dict(terrain=0) for _ in range(1536)])
        for y,left,right in [(8,21,38),(9,4,20),(9,23,28),(9,34,38),(10,23,28),(10,34,38),(11,23,28),(17,12,26)]:
            for x in range(left,right+1):scene['cells'][y*48+x]['terrain']=1
        self.assertEqual(rules.north_passage_steps(scene,(38,10),(18,17)),[8,8]+[7]*11+[6,6])
        self.assertIsNone(rules.north_passage_steps(scene,(12,9),(18,17)))
        self.assertEqual(rules.north_passage_steps(scene,(12,9),(18,17),reentry=True),[3]*7)
        self.assertEqual(rules.north_passage_steps(scene,(25,10),(24,17),reentry=True),[])
        scene['cells'][8*48+30]['terrain']=0
        self.assertIsNone(rules.north_passage_steps(scene,(38,10),(18,17)))

    def test_critical_amulet_route_draws_adjacent_guard_past_drop(self):
        self.assertEqual(rules.amulet_detour((32,39),(35,39),[(32,38)]),
                         [(1,1)]*2+[(1,0)]*4+[(0,-1)]*2)
        self.assertEqual(rules.amulet_detour((10,10),(10,7),[(11,10)]),
                         [(-1,-1)]*2+[(0,-1)]*4+[(1,0)]*2)
        self.assertEqual(rules.amulet_detour((32,39),(35,39),[(32,37)]),[])
        self.assertEqual(rules.amulet_detour((32,39),(35,39),[(33,39)]),[])

    def test_amulet_detour_stops_when_guard_moves_into_next_step(self):
        player=dict(x=2,y=2,area=20,deathReason=None)
        view=dict(width=8,height=8,cells=[dict(terrain=1)]*64,objects=[])
        tiles=bytearray(0x200)
        tiles[0x112]=128
        moves=[]
        def send(path,body=None,**options):
            if path.endswith('/scene'):
                return dict(scene=dict(view,objects=[dict(position=dict(x=4,y=4),state=[1,0])]))
            self.assertTrue(options['withdrawal'])
            moves.append(body['action'])
            return dict(player,x=3,y=3)
        approach=actual('approach_amulet_drop',graphics=tiles,directions=DIRECTIONS,request=send)
        detour=rules.amulet_detour((2,2),(5,2),[(2,1)])
        self.assertIsNone(approach('/game',player,view,(5,2),detour))
        self.assertEqual(moves,[])  # Turn would leave the eight-column map.
        self.assertIsNone(approach('/game',player,view,(4,2),rules.amulet_detour((2,2),(4,2),[(2,1)])))
        self.assertEqual(moves,[4])

    def test_ogre_flank_keeps_a_clear_shot_and_increases_boss_distance(self):
        tiles=bytearray(0x200)
        tiles[0x112]=128
        view=dict(width=64,height=64,cells=[dict(terrain=1)]*4096)
        view['cells'][35*64+34]=dict(terrain=0)
        for origin,boss in [((35,36),(41,36)),((34,37),(40,36)),((33,38),(40,36))]:
            self.assertEqual(rules.volley_retreat_step(origin,boss,[(34,36)],view,tiles),6)
        self.assertIsNone(rules.volley_retreat_step((35,36),(41,36),[(34,36),(34,37)],view,tiles))

    def test_wounded_boss_escape_uses_ready_elixir_first_and_rechecks_danger(self):
        raw='010a2003000000005402110064100000280010000000'
        for hp,mana,hand,nearby,expected in (
                (7,16,True,False,[24588,24598]),(9,11,False,False,[24598,24600]),
                (7,16,True,True,[24588])):
            with self.subTest(hp=hp,nearby=nearby):
                state=dict(area=20,health=hp,maximumHealth=36,mana=mana,deathReason=None,
                           useMenu=[dict(handle=24588,enabled=True)] if hand else [],
                           bag=[dict(handle=h) for h in (24598,24600,24602)])
                used=[]
                def use(prefix,handle,*,first_frame_delay):
                    self.assertEqual(first_frame_delay,1.02)
                    used.append(handle)
                    return dict(state,health=min(36,hp+16*len(used)))
                heal=actual('heal_between_volleys',actor_within=lambda *a:nearby and bool(used),
                    http_request=lambda *a:dict(state=dict(records={str(h):raw for h in (24588,24598,24600,24602)})),
                    is_synchronous_healing_item=is_synchronous_healing_item,use_original_item_and_compare=use)
                result=heal('/api/games/test',state)
                self.assertEqual(used,expected)
                self.assertEqual(result['mana'],mana)

    def test_preending_reload_uses_recorded_bytes_and_restored_amulet(self):
        from unittest.mock import Mock
        recorder=Mock()
        amulet=dict(name='Enchanted Amulet of Kings',handle=24588,enabled=True)
        recorder.reload_recorded_bytes.return_value=dict(id='loaded',state=dict(area=20,useMenu=[amulet]))
        restore=actual('reload_preending',campaign_recorder=recorder)
        self.assertEqual(restore('/api/games/test',b'earned'),('/api/games/loaded',amulet))
        recorder.reload_recorded_bytes.assert_called_once_with(
            b'earned','pre-ending persistence checkpoint',retain_live_context=True)
        recorder.reload_recorded_bytes.side_effect=RuntimeError('Total reload budget exhausted')
        with self.assertRaisesRegex(RuntimeError,'budget exhausted'):
            restore('/api/games/test',b'earned')

    def test_boss_defeat_sweeps_amulet_dropped_on_another_tile(self):
        player=dict(area=20,x=1,y=1,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[],ground=[],bag=[])
        view=dict(width=4,height=4,cells=[],objects=[dict(position=dict(x=2,y=1),state=[60,96,0,0])])
        routes=[]
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=view)
            if body is None:return dict(state=player)
            if path.endswith('/items/get'):
                player.update(bag=[dict(handle=17,name='Amulet of Kings')],health=3,mana=1,
                              spells=[dict(index=4,canCast=True,manaCost=1)])
            return player
        def approach(prefix,point,*args,**kwargs):
            routes.append(point)
            if len(routes)==1:
                view['objects']=[dict(position=dict(x=3,y=3),state=[0,0,100,0])]
            else:player['ground']=[{}]
            return player,view,0
        def escape(prefix):
            routes.append('phase')
            player.update(mana=0,x=30,y=40)
            return player
        def use(prefix,handle):
            self.assertEqual((player['mana'],handle),(0,17))
            raise StopIteration('found amulet')
        finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:bool(player['bag']),cast_phase_door=escape,
            collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:False,can_cast_training_bolt=lambda *a:False,
            should_refresh_final_floor=lambda *a:False,final_floor_refresh_attempted=set(),
            floor_item_tiles=lambda *a:{(3,3)},nearest_campaign_target_order=lambda targets,*a:sorted(targets),
            approach_target=approach,use_original_item_and_compare=use)
        with self.assertRaisesRegex(StopIteration,'found amulet'):
            finish('/api/games/test',player)
        self.assertEqual(routes,[(2,1),(3,3),'phase'])

    def test_ground_sweep_continues_past_unreachable_item(self):
        player=dict(area=20,x=1,y=1,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[],ground=[],bag=[])
        view=dict(width=4,height=4,cells=[],objects=[
            dict(position=dict(x=2,y=1),state=[0,0,100,0]),
            dict(position=dict(x=3,y=3),state=[0,0,102,0])])
        routes=[]
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=view)
            if body is None:return dict(state=player)
            if path.endswith('/items/get'):player['bag']=[dict(handle=17,name='Amulet of Kings')]
            return player
        def approach(prefix,point,*args,**kwargs):
            routes.append(point)
            if point==(2,1):return None
            player['ground']=[{}];return player,view,0
        def use(prefix,handle):raise StopIteration('found amulet')
        finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
            collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={},data='00')),
            has_player_shield=lambda *a:False,can_cast_training_bolt=lambda *a:False,
            should_refresh_final_floor=lambda *a:False,final_floor_refresh_attempted=set(),
            floor_item_tiles=lambda *a:set(),nearest_campaign_target_order=lambda targets,*a:sorted(targets),
            approach_target=approach,escape_with_phase_scroll=lambda *a:None,use_original_item_and_compare=use)
        with self.assertRaisesRegex(StopIteration,'found amulet'):
            finish('/api/games/test',player)
        self.assertEqual(routes,[(2,1),(3,3)])

    def test_ending_sequence_requires_total_winner(self):
        from types import SimpleNamespace
        import hashlib
        for outcome in ('A Total Winner','Killed by Hrungnir'):
            with self.subTest(outcome=outcome):
                state=dict(area=20,x=1,y=1,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[],ground=[{}],bag=[],story=None,ending=None)
                view=dict(width=2,height=2,cells=[],objects=[dict(position=dict(x=1,y=1),state=[0,0,1,0])])
                events=[]
                def read(path,body=None,**kwargs):
                    if path.endswith('/scene'):return dict(scene=view)
                    if body is None:return dict(state=state)
                    if path.endswith('/items/get'):state['bag']=[dict(handle=9,name='An Amulet'),dict(handle=10,name='Amulet of Kings')];events.append('get')
                    elif path.endswith('/story/close'):
                        page=state['story']['id'];events.append(page)
                        state['story']=dict(id=page+1) if page in (12,13) else None
                        if page==15:state['ending']=dict(phase='save',text='save')
                    elif path.endswith('/story/ending'):state.update(ending=None,deathReason=outcome);events.append('save')
                    return state
                def use(prefix,handle):
                    self.assertEqual(handle,10);events.append('use');state['story']=dict(id=12 if events.count('use')==1 else 15);return state
                finish=actual('finish_public_part_one',actor_within=lambda *a:False,
                    collect_floor_healing=lambda prefix,state,level:state,request=read,
                    http_request=lambda path:dict(state=dict(records={},data='00')),
                    has_player_shield=lambda *a:False,can_cast_training_bolt=lambda *a:False,
                    should_refresh_final_floor=lambda *a:False,final_floor_refresh_attempted=set(),
                    floor_item_tiles=lambda *a:{(1,1)},nearest_campaign_target_order=lambda targets,*a:list(targets),
                    approach_target=lambda *a,**k:(state,view,0),use_original_item_and_compare=use,
                    urllib=SimpleNamespace(request=SimpleNamespace(urlopen=lambda url:SimpleNamespace(read=lambda:b'save'))),
                    BASE='',os=SimpleNamespace(environ={}),hashlib=hashlib,json=json)
                output=io.StringIO()
                with contextlib.redirect_stdout(output):result=finish('/api/games/test',state)
                self.assertEqual(events,['get','use',12,13,14,'use',15,'save'])
                if outcome=='A Total Winner':self.assertIs(result,state)
                else:self.assertIsNone(result)

    def test_boss_route_allows_guard_near_boss_but_avoids_distant_blocker(self):
        player=dict(area=20,x=0,y=3)
        view=dict(width=9,height=7,cells=[dict(terrain=1,flags=0,objectIndex=0) for _ in range(63)],objects=[
            dict(index=1,position=dict(x=8,y=3),state=[1,0,0,0]),
            dict(index=2,position=dict(x=8,y=4),state=[2,0,0,0]),
            dict(index=3,position=dict(x=4,y=3),state=[3,0,0,0])])
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        route=actual('route_to',request=read,deque=deque,directions=DIRECTIONS,graphics=graphics(),
                     actor_safe=rules.actor_safe,is_recovery_town=rules.is_recovery_town)
        path=route('/game',(8,3),avoid_actor_distance=1,target_actor=(8,3))
        self.assertIsNotNone(path,'Boss guard must not make the destination unreachable')
        x,y=0,3
        for action in path:
            dx,dy=DIRECTIONS[action-1];x+=dx;y+=dy
            self.assertGreater(max(abs(x-4),abs(y-3)),1,'Approached the distant blocker')
        self.assertEqual((x,y),(8,3))

    def test_boss_approach_uses_actor_clear_path_from_safe_landing(self):
        player=dict(area=20,x=45,y=15,mana=20,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,story=None,spells=[])
        view=dict(objects=[dict(position=dict(x=35,y=40),state=[60,96])]);clearances=[]
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        def route(*args,**kwargs):
            clearance=kwargs['avoid_actor_distance'];clearances.append(clearance)
            return [] if clearance==0 else None
        approach=actual('approach_target',request=read,route_to=route,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,
            search_secret_route=lambda *a,**k:False,fight_route_blocker=lambda *a,**k:False)
        self.assertIsNotNone(approach('/api/games/test',(35,40),64,64,20,target_handle=24636))
        self.assertIn(0,clearances)

    def test_boss_approach_preserves_safe_clearance_for_relocation(self):
        player=dict(area=20,x=39,y=8,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,story=None,spells=[])
        view=dict(objects=[dict(position=dict(x=38,y=36),state=[60,96])])
        clearances=[]
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        def route(*args,**kwargs):clearances.append(kwargs['avoid_actor_distance']);return None
        approach=actual('approach_target',request=read,route_to=route,actor_within=lambda *a:True,
            search_secret_route=lambda *a,**k:False,fight_route_blocker=lambda *a,**k:False)
        self.assertIsNone(approach('/api/games/test',(38,36),64,64,20,target_handle=24636))
        self.assertEqual(clearances,[4])
        clearances.clear()
        approach=actual('approach_target',request=read,route_to=route,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:True)
        self.assertIsNone(approach('/api/games/test',(38,36),64,64,20,target_handle=24636))
        self.assertEqual(clearances,[4])

        # area20-injured-cover-cc7ca97a-route POST 942. The guard blocks the boss path.
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-post942.json.gz','rt') as f:
            frame=json.load(f)
        player,view=frame['player'],frame['scene']
        tiles=graphics()
        tiles[0x10e+42*4]=0x80
        tiles[0x10e]=64
        def recorded(path,body=None,**kwargs):
            if body is None:return read(path)
            self.assertEqual(body,{'action':3})
            raise StopIteration('east to firing position')
        route=actual('route_to',request=recorded,deque=deque,directions=DIRECTIONS,graphics=tiles,
                     actor_safe=rules.actor_safe,is_recovery_town=rules.is_recovery_town)
        route.__globals__['route_to']=route
        for shield in (False,True):
            approach=actual('approach_target',request=recorded,route_to=route,actor_within=lambda *a:False,
                ranged_actor_can_interrupt_rest=lambda *a:True,has_player_shield=lambda *a:shield,
                http_request=lambda *a:dict(state=dict(records={'24636':frame['boss']})),
                boss_withdrawal_step=rules.boss_withdrawal_step,can_cast_training_bolt=rules.can_cast_training_bolt,
                bolt_path_clear=rules.bolt_path_clear,graphics=tiles,directions=DIRECTIONS)
            if shield:
                with self.assertRaisesRegex(StopIteration,'east to firing position'):
                    approach('/game',(35,36),64,64,20,target_handle=24636)
            else:self.assertIsNone(approach('/game',(35,36),64,64,20,target_handle=24636))
        player.update(x=31,y=40)
        def cast(prefix,target,boss):
            self.assertEqual((target,boss),((35,36),True))
            raise StopIteration('visible shot')
        approach.__globals__.update(visible_bolt_target=lambda *a,**k:(35,36),creature_definitions=b'',cast_training_bolt=cast)
        with self.assertRaisesRegex(StopIteration,'visible shot'):
            approach('/game',(35,36),64,64,20,target_handle=24636)

        # POST 1379. Phasing from 11 mana forces a rest that expires Shield.
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-post1379.json.gz','rt') as f:
            frame=json.load(f)
        player,view=frame['player'],frame['scene']
        def west(path,body=None,**kwargs):
            if body is None:return read(path)
            self.assertEqual(body,{'action':7})
            raise StopIteration('west')
        approach.__globals__.update(request=west,http_request=lambda *a:dict(state=dict(records={'25118':frame['boss']})),
            should_cast_campaign_phase_door=rules.should_cast_campaign_phase_door,
            actor_within=lambda prefix,state,radius:radius>=4)
        with self.assertRaisesRegex(StopIteration,'west'):
            approach('/game',(29,54),64,64,20,target_handle=25118)
        approach.__globals__['actor_within']=lambda prefix,state,radius:radius>=2
        with self.assertRaisesRegex(StopIteration,'west'):
            approach('/game',(29,54),64,64,20,target_handle=25118)
        approach.__globals__['actor_within']=lambda prefix,state,radius:radius>=4
        player['mana']=12
        self.assertIsNone(approach('/game',(29,54),64,64,20,target_handle=25118))

    def test_boss_relocation_readies_carried_potion_at_safe_landing(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)],
                    bag=[dict(handle=17,name='Elixir of Heal Medium Wounds')],
                    equipment=[dict(slot=7,handle=0)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        attempts=[]
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        def approach(*args,**kwargs):
            attempts.append(1)
            if len(attempts)==1:return None
            self.fail('Retried the boss route without readying a carried potion')
        def phase(prefix):player.update(x=40,y=15,mana=20);return player
        def ready(prefix,state):raise StopIteration('readied potion')
        finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),nearest_campaign_target_order=lambda targets,*a:list(targets),
            approach_target=approach,cast_phase_door=phase,ready_healing_potion=ready)
        with self.assertRaisesRegex(StopIteration,'readied potion'):finish('/api/games/test',player)

    def test_boss_relocation_does_not_ready_potion_under_ranged_threat(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)],
                    bag=[dict(handle=17,name='Elixir of Heal Medium Wounds')],equipment=[dict(slot=7,handle=0)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])]);attempts=[]
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        def approach(*args,**kwargs):
            attempts.append(1)
            if len(attempts)==1:return None
            raise StopIteration('retried without inventory transfer')
        def phase(prefix):player.update(x=40,y=15,mana=20);return player
        finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda prefix,state:state['x']==40,
            collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),nearest_campaign_target_order=lambda targets,*a:list(targets),
            approach_target=approach,cast_phase_door=phase,
            ready_healing_potion=lambda *a:self.fail('Readied potion under ranged threat'))
        with self.assertRaisesRegex(StopIteration,'retried without inventory transfer'):finish('/api/games/test',player)

    def test_boss_relocation_tops_up_resources_when_landing_is_safe(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1),dict(index=5,canCast=True,manaCost=1)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        calls=[]
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        def approach(*args,**kwargs):
            calls.append('approach')
            if len(calls)==1:return None
            self.assertEqual((player['health'],player['mana']),(36,20))
            raise StopIteration('recovered before retry')
        def phase(prefix):player.update(x=42,y=23,health=29,mana=12);return player
        def recover(prefix,state):calls.append('health');player['health']=36;return player
        def mana(prefix):calls.append('mana');player['mana']=21;return player
        def shield(prefix):calls.append('shield');player['mana']=20;return player
        finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:(player['x'],player['y'])==(50,5) or 'shield' in calls,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),nearest_campaign_target_order=lambda targets,*a:list(targets),
            approach_target=approach,cast_phase_door=phase,recover_safely=recover,rest_for_mana=mana,cast_shield=shield)
        with self.assertRaisesRegex(StopIteration,'recovered before retry'):finish('/api/games/test',player)
        self.assertEqual(calls,['approach','health','mana','shield','approach'])

    def test_recorded_manticore_landing_recovers_inside_relocation_budget(self):
        self.check_manticore_landing(36,9,11,37,16,36,10)
        # area20-stair-cover-ff3c3c9c, POST 1702. Recover without another boss entry.
        self.check_manticore_landing(42,9,20,37,8,23,19)

    def check_manticore_landing(self,x,y,mana,land_x,land_y,hp,remaining):
        player=dict(area=20,x=x,y=y,mana=mana,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=i,canCast=True,manaCost=1) for i in (4,5)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=23,y=40),state=[134,99,0,0])])
        calls=[]
        def approach(*args,**kwargs):
            calls.append(('approach',player['mana']))
            if len(calls)>1:raise StopIteration('retry')
        def phase(prefix):
            player.update(x=land_x,y=land_y,health=hp,mana=remaining)
            return player
        def cover(prefix,state):
            calls.append('cover')
            player.update(x=40,y=19)
            return player
        def recover(prefix,state):
            calls.append('rest')
            player.update(health=36,mana=21)
            return player
        def shield(prefix):
            calls.append('shield')
            player.update(mana=20)
            return player
        finish=actual('finish_public_part_one',
            request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda p,s:s['x']!=40,
            collect_floor_healing=lambda p,s,l:s,http_request=lambda path:dict(state=dict(records={'25478':'104a5a005a00'})),
            has_player_shield=lambda *a:'rest' not in calls,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted={'test'},final_floor_retreat_resume_attempted={'test'},
            nearest_campaign_target_order=lambda targets,*a:list(targets),approach_target=approach,
            cast_phase_door=phase,walk_to_final_floor_safe_recovery=cover,recover_safely=recover,cast_shield=shield)
        with self.assertRaisesRegex(StopIteration,'retry'):finish('/api/games/test',player)
        self.assertEqual(calls,[('approach',mana),'cover','rest','shield',('approach',20)])

    def test_recorded_safe_landing_shields_before_unnecessary_mana_rest(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-safe-shield-before-interruption.json.gz','rt') as f:
            fixture=json.load(f)
        landing,dev=fixture['state'],fixture['dev'];player=dict(landing,mana=21);calls=[]
        boss=next((int(h),bytes.fromhex(r)) for h,r in dev['records'].items()
                  if len(bytes.fromhex(r))>23 and bytes.fromhex(r)[1]==74)
        handle,raw=boss
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=raw[23],y=raw[22]),
                  state=[handle&255,handle>>8,0,0])])
        def approach(*args,**kwargs):
            calls.append('approach')
            if len(calls)>1:raise StopIteration('retried')
            return None
        def phase(prefix):player.update(landing);return player
        def shield(prefix):calls.append('shield');player['mana']-=1;return player
        finish=actual('finish_public_part_one',
            request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            collect_floor_healing=lambda prefix,state,level:state,http_request=lambda path:dict(state=dev),
            has_player_shield=lambda *a:player['mana']==21,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),final_floor_boss_wounded={'test'},
            nearest_campaign_target_order=lambda targets,*a:list(targets),approach_target=approach,
            cast_phase_door=phase,recover_safely=lambda prefix,state:state,
            rest_for_mana=lambda *a:self.fail('Rested before safely restoring Shield'),cast_shield=shield)
        with self.assertRaisesRegex(StopIteration,'retried'):
            finish('/api/games/test',player)
        self.assertEqual(calls,['approach','shield','approach'])
        self.assertEqual(player['mana'],13)

    def test_shield_expiry_during_rest_does_not_cast_under_new_threat(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1),dict(index=5,canCast=True,manaCost=1)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        events=[]
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        def phase(prefix):
            if events:raise StopIteration('escaped before recasting Shield')
            player.update(x=42,y=23,health=29,mana=10);return player
        def recover(prefix,state):player['health']=36;return player
        def mana(prefix):events.append('rest');player['mana']=21;return player
        finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:bool(events),collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:not events,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),nearest_campaign_target_order=lambda targets,*a:list(targets),
            approach_target=lambda *a,**k:None,cast_phase_door=phase,recover_safely=recover,rest_for_mana=mana,
            cast_shield=lambda *a:self.fail('Cast Shield under a new ranged threat'))
        with self.assertRaisesRegex(StopIteration,'escaped before recasting Shield'):
            finish('/api/games/test',player)

    def test_shield_recovery_uses_only_bounded_relocations_under_persistent_threat(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1),dict(index=5,canCast=True,manaCost=1)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        events=[];phases=[];approaches=[]
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        def phase(prefix):
            phases.append(1)
            if len(phases)==1:player.update(x=42,y=23,health=29,mana=10)
            return player
        def recover(prefix,state):player['health']=36;return player
        def mana(prefix):events.append('rest');player['mana']=21;return player
        def approach(*a,**k):approaches.append(1);return None
        finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:bool(events),collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:not events,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),nearest_campaign_target_order=lambda targets,*a:list(targets),
            approach_target=approach,cast_phase_door=phase,recover_safely=recover,rest_for_mana=mana,
            retreat_final_floor_for_recovery=lambda *a:None,
            cast_shield=lambda *a:self.fail('Cast Shield under a persistent ranged threat'))
        output=io.StringIO()
        with contextlib.redirect_stdout(output):self.assertIsNone(finish('/api/games/test',player))
        self.assertEqual((len(phases),len(approaches)),(8,1))
        self.assertIn('cannot safely restore Shield after 8 relocations',output.getvalue())

    def test_shield_relocation_exhaustion_retries_after_safe_recovery(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1),dict(index=5,canCast=True,manaCost=1)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        events=[];phases=[];used=set()
        def phase(prefix):
            phases.append(1)
            if len(phases)==1:player.update(x=42,y=23,health=29,mana=10)
            return player
        def mana(prefix):events.append('rest');player['mana']=21;return player
        def retreat(prefix,state,require_safe=False):
            self.assertTrue(require_safe);events.append('safe');return player
        def shield(prefix):events.append('shield');return player
        finish=actual('finish_public_part_one',request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:'rest' in events and 'safe' not in events,
            collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:'rest' not in events,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted={'test'},final_floor_reentry_attempted=used,
            nearest_campaign_target_order=lambda targets,*a:list(targets),approach_target=lambda *a,**k:None,
            cast_phase_door=phase,recover_safely=lambda prefix,state:dict(state,health=36),rest_for_mana=mana,
            retreat_final_floor_for_recovery=retreat,cast_shield=shield)
        finish.__globals__['finish_public_part_one']=lambda prefix,state:'retried'
        self.assertEqual(finish('/api/games/test',player),'retried')
        self.assertEqual((len(phases),events,used),(8,['rest','safe','shield'],{'test'}))

    def test_shield_relocation_exhaustion_uses_one_extra_recovery(self):
        for already_used in (False,True):
            with self.subTest(already_used=already_used):
                player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                            deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1),dict(index=5,canCast=True,manaCost=1)])
                view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
                events=[];phases=[];extra={'test'} if already_used else set()
                def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
                def phase(prefix):
                    phases.append(1)
                    if len(phases)==1:player.update(x=42,y=23,health=29,mana=10)
                    return player
                def recover(prefix,state):player['health']=36;return player
                def mana(prefix):events.append('rest');player['mana']=21;return player
                def retreat(prefix,state):events.append('retreat');player['area']=19;return player
                finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
                    ranged_actor_can_interrupt_rest=lambda *a:'rest' in events,collect_floor_healing=lambda prefix,state,level:state,
                    http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
                    has_player_shield=lambda *a:'rest' not in events,should_refresh_final_floor=lambda *a:False,
                    final_floor_refresh_attempted={'test'},final_floor_shield_recovery_attempted=extra,
                    nearest_campaign_target_order=lambda targets,*a:list(targets),
                    approach_target=lambda *a,**k:None,cast_phase_door=phase,recover_safely=recover,rest_for_mana=mana,
                    retreat_final_floor_for_recovery=retreat,continue_public_campaign_from_floor=lambda prefix,state:'resumed',
                    cast_shield=lambda *a:self.fail('Cast Shield under a persistent ranged threat'))
                with contextlib.redirect_stdout(io.StringIO()):result=finish('/api/games/test',player)
                self.assertEqual(len(phases),8)
                self.assertEqual(result,None if already_used else 'resumed')
                self.assertEqual(events,['rest'] if already_used else ['rest','retreat'])
                self.assertIn('test',extra)

    def test_shield_recovery_exhaustion_uses_level19_recovery(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1),dict(index=5,canCast=True,manaCost=1)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        events=[];phases=[]
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        def phase(prefix):
            phases.append(1)
            if len(phases)==1:player.update(x=42,y=23,health=29,mana=10)
            return player
        def recover(prefix,state):player['health']=36;return player
        def mana(prefix):events.append('rest');player['mana']=21;return player
        def retreat(prefix,state):events.append('retreat');player['area']=19;return player
        finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:'rest' in events,collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:'rest' not in events,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),nearest_campaign_target_order=lambda targets,*a:list(targets),
            approach_target=lambda *a,**k:None,cast_phase_door=phase,recover_safely=recover,rest_for_mana=mana,
            retreat_final_floor_for_recovery=retreat,continue_public_campaign_from_floor=lambda prefix,state:'resumed',
            cast_shield=lambda *a:self.fail('Cast Shield under a persistent ranged threat'))
        with contextlib.redirect_stdout(io.StringIO()):result=finish('/api/games/test',player)
        self.assertEqual((result,len(phases),events),('resumed',8,['rest','retreat']))

    def test_boss_relocation_does_not_rest_under_ranged_threat(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,maximumHealth=36,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        attempts=[]
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        def approach(*args,**kwargs):
            attempts.append(1)
            if len(attempts)==1:return None
            raise StopIteration('retried without rest')
        def phase(prefix):player.update(x=42,y=23,health=29,mana=12);return player
        finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda prefix,state:state['x']==42,
            collect_floor_healing=lambda prefix,state,level:state,
            http_request=lambda path:dict(state=dict(records={'24636':'104a5a005a00'},data='00')),
            has_player_shield=lambda *a:True,should_refresh_final_floor=lambda *a:False,
            final_floor_refresh_attempted=set(),nearest_campaign_target_order=lambda targets,*a:list(targets),
            approach_target=approach,cast_phase_door=phase,
            recover_safely=lambda *a:self.fail('Rested under ranged threat'))
        with self.assertRaisesRegex(StopIteration,'retried without rest'):finish('/api/games/test',player)

    def test_unreachable_hrungnir_has_bounded_relocation(self):
        player=dict(area=20,x=50,y=5,mana=21,maximumMana=21,health=36,
                    maximumHealth=36,deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        view=dict(width=64,height=64,cells=[],objects=[dict(position=dict(x=38,y=36),state=[60,96,0,0])])
        records={'24636':'104a5a005a00'}; attempts=[]; relocations=[]
        def approach(*args,**kwargs):attempts.append((args[1],kwargs.get('avoid_actor_distance',4)));return None
        def relocate(prefix):relocations.append(1);return player
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        finish=actual('finish_public_part_one',actor_within=lambda *a:False,
            collect_floor_healing=lambda prefix,state,level:state,request=read,
            http_request=lambda path:dict(state=dict(records=records,data='00')),
            has_player_shield=lambda *a:False,can_cast_training_bolt=lambda *a:False,
            should_refresh_final_floor=lambda *a:False,final_floor_refresh_attempted=set(),
            nearest_campaign_target_order=lambda targets,*a:list(targets),approach_target=approach,
            cast_phase_door=relocate)
        output=io.StringIO()
        with contextlib.redirect_stdout(output):self.assertIsNone(finish('/api/games/test',player))
        self.assertEqual((len(attempts),len(relocations)),(9,8))
        self.assertEqual([clearance for _,clearance in attempts],[4]*8+[0])
        self.assertIn('Hrungnir unreachable after 8 relocations',output.getvalue())

    def test_depleted_final_floor_arrival_recovers_before_exploring(self):
        initial=dict(area=20,x=0,y=0,mana=0,health=39,maximumHealth=39,deathReason=None)
        events=[]
        def recover(prefix,state):
            events.append('rest')
            return dict(state,mana=20)
        def collect(prefix,state,level):
            events.append(('collect',state['mana']))
            raise StopIteration
        finish=actual('finish_public_part_one',request=lambda path:{'scene':{'width':1,'cells':[{'terrain':18}]}},
                      actor_within=lambda *args:False,rest_for_mana=lambda prefix:recover(prefix,initial),
                      collect_floor_healing=collect)
        for mana in (0,15,20):
            with self.subTest(mana=mana):
                events.clear()
                initial.update(mana=mana,maximumMana=20)
                with self.assertRaises(StopIteration):finish('/api/games/game',initial)
                self.assertEqual(events,(['rest'] if mana<20 else [])+[('collect',20)])

    def test_interrupted_final_floor_arrival_refreshes_before_seeking_loot(self):
        initial=dict(area=20,x=0,y=0,mana=7,maximumMana=19,health=32,maximumHealth=32,
                     deathReason=None,spells=[])
        rested=dict(initial,clock=100)
        scene=dict(width=1,height=1,cells=[dict(terrain=18)],objects=[])
        events=[]
        def collect(prefix,state,level,seek_items=True):
            events.append(('collect',seek_items))
            return state
        def approach(*args,**kwargs):
            events.append('up-stair')
            raise StopIteration
        def escape(prefix,level,terrain,**kwargs):
            self.assertEqual((level,terrain),(20,18))
            self.assertEqual(kwargs,dict(prefer_nearest=True,prefer_town=True))
            events.append('escape-to-up-stair')
            return rested,scene,0
        finish=actual('finish_public_part_one',
            actor_within=lambda prefix,state,distance:state is rested,
            rest_for_mana=lambda prefix:rested,collect_floor_healing=collect,
            approach_stair_with_phase_door=escape,
            request=lambda path:dict(scene=scene),http_request=lambda path:dict(state=dict(records={},data='')),
            floor_item_tiles=lambda *args:self.fail('Sought loot before interrupted-arrival recovery'),
            final_floor_refresh_attempted=set(),has_player_shield=lambda dev:False,
            should_refresh_final_floor=rules.should_refresh_final_floor,
            stair_routes=lambda *args:{(0,0):[]},nearest_target_order=list,approach_target=approach)
        with self.assertRaises(StopIteration):finish('/api/games/test',initial)
        self.assertEqual(events,['escape-to-up-stair',('collect',False),'up-stair'])

    def test_interrupted_arrival_keeps_the_existing_one_refresh_limit(self):
        initial=dict(area=20,mana=7,maximumMana=19,health=32,maximumHealth=32,deathReason=None)
        rested=dict(initial,clock=100)
        def collect(prefix,state,level,seek_items=True):
            self.assertTrue(seek_items)
            raise StopIteration
        def escape(*args,**kwargs):self.fail('Repeated the already-used arrival refresh')
        finish=actual('finish_public_part_one',
            actor_within=lambda prefix,state,distance:state is rested,
            rest_for_mana=lambda prefix:rested,collect_floor_healing=collect,
            final_floor_refresh_attempted={'test'},approach_stair_with_phase_door=escape)
        with self.assertRaises(StopIteration):finish('/api/games/test',initial)

    def test_depleted_return_with_hrungnir_nearby_uses_scroll_before_moving(self):
        state=dict(area=20,x=34,y=7,mana=0,maximumMana=20,health=39,maximumHealth=39,deathReason=None)
        recovered=dict(state,x=42,y=5,mana=12,health=24)
        def collect(prefix,player,level):
            self.assertIs(player,recovered)
            raise StopIteration
        finish=actual('finish_public_part_one',actor_within=lambda *args:True,
            training_actor_profiles=lambda *args:[((31,10),10,90,74,False)],
            http_request=lambda path:{'state':{'records':{}}},
            escape_with_phase_scroll=lambda *args:recovered,collect_floor_healing=collect)
        with self.assertRaises(StopIteration):finish('/api/games/game',state)

    def test_final_recovery_rechecks_stair_after_a_turn_consumed_by_a_spell(self):
        player=dict(area=20,x=0,y=0,health=12,maximumHealth=39,mana=1,maximumMana=20,
                    spells=[],deathReason=None)
        scene=dict(width=2,height=1,cells=[{'terrain':1},{'terrain':18}],objects=[])
        approaches=[];attempts=[]
        def request(path,body=None,**kwargs):
            if body is None:return {'scene':scene}
            self.assertEqual(body,{'action':9})
            attempts.append(body)
            return dict(player,area=19 if len(attempts)==2 else 20)
        def approach(prefix,stair,width,height,level,**kwargs):
            approaches.append(stair)
            return dict(player,x=1),scene,1
        def recover(prefix,state):
            self.assertEqual(state['area'],19)
            raise StopIteration
        finish=actual('finish_public_part_one',request=request,http_request=lambda path:{'state':{'records':{}}},
            collect_floor_healing=lambda prefix,state,level:state,actor_within=lambda *args:False,
            final_floor_refresh_attempted=set(),should_refresh_final_floor=lambda *args:True,
            stair_routes=lambda *args:{(1,0):[3]},nearest_target_order=list,approach_target=approach,
            recover_safely=recover)
        with self.assertRaises(StopIteration):finish('/api/games/game',player)
        self.assertEqual(approaches,[(1,0),(1,0)])

    def test_final_floor_refresh_checks_boss_before_up_stair(self):
        player=dict(area=20,x=0,y=0,health=12,maximumHealth=39,mana=1,maximumMana=20,
                    spells=[],deathReason=None)
        view=dict(width=2,height=1,cells=[dict(terrain=1),dict(terrain=18)],objects=[])
        def read(path,body=None,**kwargs):
            if body is None:return dict(scene=view)
            self.fail('Used up stair before checking for Hrungnir')
        def avoid(prefix,state):raise StopIteration('checked stair follower')
        finish=actual('finish_public_part_one',request=read,http_request=lambda path:dict(state=dict(records={})),
            collect_floor_healing=lambda prefix,state,level:state,
            actor_within=lambda prefix,state,radius:radius==1 and state['x']==1,
            final_floor_refresh_attempted=set(),should_refresh_final_floor=lambda *a:True,
            stair_routes=lambda *a:{(1,0):[3]},nearest_target_order=list,
            approach_target=lambda *a,**k:(dict(player,x=1),view,1),avoid_hrungnir_stair_companion=avoid)
        with self.assertRaisesRegex(StopIteration,'checked stair follower'):finish('/api/games/test',player)

    def test_recorded_level19_recovery_before_ascent(self):
        # area20-early-1512a174, POSTs 458–465. Shield costs one mana after the rest.
        for resume,poison,mana,expected in ((True,False,20,19),(False,False,20,7),
                                            (True,True,20,7),(True,False,5,7)):
            with self.subTest(resume=resume,poison=poison,mana=mana):
                initial=dict(area=19,x=14,y=37,health=36,maximumHealth=36,mana=5,
                             maximumMana=21,deathReason=None,spells=[])
                recovered=dict(initial,y=40,mana=mana)
                cells=[dict(terrain=1)]*(64*41)
                cells[40*64+14]=dict(terrain=18)
                scene=dict(width=64,cells=cells,objects=[])
                def request(path,body=None):
                    if path.endswith('/scene'):return dict(scene=scene)
                    self.assertEqual(body,{'action':9})
                    return dict(recovered,area=7)
                retreat=actual('retreat_to_town',request=request,is_recovery_town=is_recovery_town,
                    collect_floor_healing=lambda prefix,current,*a,**k:current,
                    ready_healing_potion=lambda prefix,current:current,
                    campaign_poison_requires_town=lambda *a:poison,
                    approach_stair_with_phase_door=lambda *a,**k:(recovered,scene,3))
                with contextlib.redirect_stdout(io.StringIO()):
                    result=retreat('/api/games/test',initial,resume_final_floor=resume)
                self.assertEqual(result['area'],expected)

    def test_interrupted_final_floor_mana_refresh_returns_to_town_before_resuming(self):
        for mana,destination,expected in ((3,7,7),(15,7,19),(3,18,None)):
            with self.subTest(mana=mana,destination=destination):
                initial=dict(area=20,x=0,y=0,health=12,maximumHealth=33,mana=3,
                             maximumMana=15,spells=[],deathReason=None)
                current=dict(initial)
                scene=dict(width=1,height=1,cells=[dict(terrain=18)],objects=[])
                calls=[]
                def request(path,body=None,**kwargs):
                    if path.endswith('/scene'):return dict(scene=scene)
                    if body is not None:current.update(area=19,health=33,mana=mana)
                    return dict(current) if body is not None else dict(state=dict(current))
                def retreat(prefix,state,*,resume_final_floor):
                    self.assertEqual(state['area'],19)
                    calls.append('town')
                    current.update(area=destination)
                    return dict(current)
                def resume(prefix,state):
                    calls.append(('resume',state['area']))
                    return state
                finish=actual('finish_public_part_one',request=request,
                    http_request=lambda *a:dict(state=dict(records={})),
                    collect_floor_healing=lambda prefix,state,level:state,
                    actor_within=lambda *a:False,final_floor_refresh_attempted=set(),
                    should_refresh_final_floor=lambda *a:True,stair_routes=lambda *a:{(0,0):[]},
                    nearest_target_order=list,approach_target=lambda *a,**k:(dict(current),scene,0),
                    recover_safely=lambda prefix,state:state,
                    ranged_actor_can_interrupt_rest=lambda *a:False,
                    rest_for_mana=lambda *a:dict(current),retreat_to_town=retreat,
                    is_recovery_town=rules.is_recovery_town,
                    ready_final_floor_scroll=lambda prefix,state:state,
                    continue_public_campaign_from_floor=resume,json=json)
                with contextlib.redirect_stdout(io.StringIO()):result=finish('/api/games/test',initial)
                self.assertEqual(None if result is None else result['area'],expected)
                self.assertEqual(calls,(['town'] if mana<15 else [])+
                                 ([] if expected is None else [('resume',expected)]))

    def test_final_floor_recovery_accepts_recorded_fifteen_mana(self):
        initial=dict(area=20,x=0,y=0,health=12,maximumHealth=36,mana=3,
                     maximumMana=21,spells=[],deathReason=None)
        current=dict(initial);scene=dict(width=1,height=1,cells=[dict(terrain=18)],objects=[]);calls=[]
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=scene)
            if body is not None:current.update(area=19,health=36,mana=15)
            return dict(current) if body is not None else dict(state=dict(current))
        def retreat(prefix,state,*,resume_final_floor):calls.append('town');return dict(state,area=7)
        finish=actual('finish_public_part_one',request=request,
            http_request=lambda *a:dict(state=dict(records={})),
            collect_floor_healing=lambda prefix,state,level:state,
            actor_within=lambda *a:False,final_floor_refresh_attempted=set(),
            should_refresh_final_floor=lambda *a:True,stair_routes=lambda *a:{(0,0):[]},
            nearest_target_order=list,approach_target=lambda *a,**k:(dict(current),scene,0),
            recover_safely=lambda prefix,state:state,ranged_actor_can_interrupt_rest=lambda *a:False,
            rest_for_mana=lambda *a:dict(current),retreat_to_town=retreat,
            is_recovery_town=rules.is_recovery_town,ready_final_floor_scroll=lambda prefix,state:state,
            continue_public_campaign_from_floor=lambda prefix,state:state,json=json)
        with contextlib.redirect_stdout(io.StringIO()):result=finish('/api/games/test',initial)
        self.assertEqual((result['area'],result['health'],result['mana'],calls),(19,36,15,[]))

    def test_final_floor_recovery_checks_resources_after_shield(self):
        for mana,expected in ((15,19),(11,7)):
            with self.subTest(mana=mana):
                spells=[dict(index=4,canCast=True,manaCost=1),dict(index=5,canCast=True,manaCost=1)]
                initial=dict(area=20,x=0,y=0,health=12,maximumHealth=36,mana=3,
                             maximumMana=21,spells=spells,deathReason=None)
                current=dict(initial);scene=dict(width=1,height=1,cells=[dict(terrain=18)],objects=[]);calls=[]
                def request(path,body=None,**kwargs):
                    if path.endswith('/scene'):return dict(scene=scene)
                    if body is not None:current.update(area=19,health=36,mana=mana)
                    return dict(current) if body is not None else dict(state=dict(current))
                def shield(prefix):calls.append('shield');current['mana']-=1;return dict(current)
                def retreat(prefix,state,*,resume_final_floor):calls.append('town');current['area']=7;return dict(current)
                finish=actual('finish_public_part_one',request=request,
                    http_request=lambda *a:dict(state=dict(records={})),
                    collect_floor_healing=lambda prefix,state,level:state,
                    actor_within=lambda *a:False,final_floor_refresh_attempted=set(),
                    should_refresh_final_floor=lambda *a:True,stair_routes=lambda *a:{(0,0):[]},
                    nearest_target_order=list,approach_target=lambda *a,**k:(dict(current),scene,0),
                    recover_safely=lambda prefix,state:state,ranged_actor_can_interrupt_rest=lambda *a:False,
                    rest_for_mana=lambda *a:dict(current),retreat_to_town=retreat,
                    is_recovery_town=rules.is_recovery_town,ready_final_floor_scroll=lambda prefix,state:state,
                    has_player_shield=lambda *a:False,cast_shield=shield,
                    continue_public_campaign_from_floor=lambda prefix,state:state,json=json)
                with contextlib.redirect_stdout(io.StringIO()):result=finish('/api/games/test',initial)
                self.assertEqual(result['area'],expected)
                self.assertEqual(calls,['shield']+(['town'] if expected==7 else []))

    def test_level19_recover_safely_readies_next_potion_after_healing(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area19-145eb369-after-potion.json.gz','rt') as f:
            captured=json.load(f)
        for ranged in (False,True):
            with self.subTest(ranged=ranged):
                calls=[]
                def ready(prefix,state):calls.append('ready');raise StopIteration('ready')
                def rest(prefix):calls.append('rest');raise StopIteration('rest')
                recover=actual('recover_safely',http_request=lambda *a:dict(state=dict(records={})),
                    has_timed_effect=lambda *a:False,actor_within=lambda *a:False,
                    ranged_actor_can_interrupt_rest=lambda *a:ranged,ready_healing_potion=ready,
                    rest_for_health=lambda *a:self.fail('Health already full'),rest_for_mana=rest,
                    has_player_shield=lambda *a:False)
                with self.assertRaises(StopIteration):recover('/api/games/test',dict(captured))
                self.assertEqual(calls,['rest'] if ranged else ['ready'])

    def test_level19_recovery_rechecks_ranged_threat_after_readying(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area19-145eb369-after-potion.json.gz','rt') as f:
            captured=json.load(f)
        checks=[]
        def ranged(*args):checks.append(1);return len(checks)>1
        def ready(prefix,state):
            player=copy.deepcopy(state)
            next(slot for slot in player['equipment'] if slot['slot']==7)['handle']=17
            return player
        recover=actual('recover_safely',http_request=lambda *a:dict(state=dict(records={})),
            has_timed_effect=lambda *a:False,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=ranged,ready_healing_potion=ready,
            rest_for_health=lambda *a:self.fail('Unexpected health rest'),
            rest_for_mana=lambda *a:self.fail('Rested after a ranged threat appeared'))
        result=recover('/api/games/test',captured)
        self.assertEqual(len(checks),2)
        self.assertEqual(next(slot for slot in result['equipment'] if slot['slot']==7)['handle'],17)

    def test_level19_recovery_readies_potion_before_a_safe_mana_rest(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area19-145eb369-after-potion.json.gz','rt') as f:
            captured=json.load(f)
        for threatened in (False,True):
            with self.subTest(threatened=threatened):
                initial=dict(area=20,x=0,y=0,health=36,maximumHealth=36,mana=21,
                             maximumMana=21,spells=[],deathReason=None)
                current=dict(initial);scene=dict(width=1,height=1,cells=[dict(terrain=18)],objects=[]);calls=[]
                def request(path,body=None,**kwargs):
                    if path.endswith('/scene'):return dict(scene=scene)
                    if body is not None:current.update(captured)
                    return dict(current) if body is not None else dict(state=dict(current))
                def ready(prefix,state):calls.append('ready');raise StopIteration('ready')
                def phase(prefix):calls.append('phase');raise StopIteration('phase')
                finish=actual('finish_public_part_one',request=request,
                    http_request=lambda *a:dict(state=dict(records={},data='00')),
                    collect_floor_healing=lambda prefix,state,level:state,
                    actor_within=lambda prefix,state,distance:threatened and state['area']==19,
                    ranged_actor_can_interrupt_rest=lambda prefix,state:threatened and state['area']==19,
                    final_floor_refresh_attempted=set(),should_refresh_final_floor=lambda *a:True,
                    stair_routes=lambda *a:{(0,0):[]},nearest_target_order=list,
                    approach_target=lambda *a,**k:(dict(current),scene,0),
                    recover_safely=lambda prefix,state:state,ready_healing_potion=ready,cast_phase_door=phase,
                    rest_for_mana=lambda *a:self.fail('Rested before readying a potion'))
                with contextlib.redirect_stdout(io.StringIO()),self.assertRaises(StopIteration):
                    finish('/api/games/test',initial)
                self.assertEqual(calls,['phase'] if threatened else ['ready'])

    def test_level19_retreat_readies_healing_only_when_safe(self):
        for threatened in (False, True):
            with self.subTest(threatened=threatened):
                state=dict(x=2,y=2,area=19,health=32,maximumHealth=36,mana=0,maximumMana=21,
                           deathReason=None,story=None,bag=[{'handle':42}],equipment=[{'slot':7,'handle':0}])
                view={'objects':[],'cells':[{'terrain':18} for _ in range(25)]}
                calls=[]
                def read(path,body=None,**kwargs):
                    return {'scene':view} if path.endswith('/scene') else {'state':state}
                def ready(prefix,current):
                    calls.append('ready');current['equipment'][0]['handle']=42
                    return current
                approach=actual('approach_target',request=read,ready_healing_potion=ready,
                    actor_within=lambda *a:threatened,ranged_actor_can_interrupt_rest=lambda *a:False,
                    route_to=lambda *a,**kw:[],directions=DIRECTIONS)
                approach('/api/games/test',(2,2),5,5,19,planned_retreat=True)
                self.assertEqual(calls,[] if threatened else ['ready'])

    def test_final_floor_approach_tracks_a_moving_creature_then_its_drop_tile(self):
        scene={'objects':[{'position':{'x':4,'y':2},'state':[1,96]}]}
        state=dict(x=1,y=2,area=20,health=27,maximumHealth=27,deathReason=None,story=None)
        targets=[]
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':state}
            if scene['objects']:
                self.assertEqual(kwargs['training_target_positions'],{(2,2),(4,2)})
            state['x']+=1
            scene['objects'].clear()
            return state
        def route(prefix,target,*args,**kwargs):
            targets.append(target)
            return [] if state['x']==target[0] else [3]
        approach=actual('approach_target',request=request,route_to=route,actor_within=lambda *args:False,directions=DIRECTIONS)
        result=approach('/api/games/test',(3,2),8,8,20,target_handle=0x6001)
        self.assertEqual(targets,[(4,2)]*4)
        self.assertEqual(result[0]['x'],4)

    def test_boss_approach_recovers_mana_after_reaching_safety(self):
        state=dict(x=4,y=4,area=20,health=30,maximumHealth=39,mana=2,maximumMana=20,deathReason=None,story=None)
        scene={'objects':[{'position':{'x':17,'y':17},'state':[1,96]}]}
        calls=[]
        def rest(prefix):
            calls.append(prefix)
            return dict(state,mana=20)
        def read(path):
            if path.endswith('/scene'):return {'scene':scene}
            return {'state':dict(state,mana=20) if calls else state}
        approach=actual('approach_target',request=read,actor_within=lambda *args:False,
                        ranged_actor_can_interrupt_rest=lambda *args:False,rest_for_mana=rest,
                        route_to=lambda *args,**kwargs:[])
        result=approach('/game',(17,17),64,64,20,target_handle=0x6001)
        self.assertEqual((calls,result[0]['mana']),(['/game'],20))

    def test_tracked_boss_withdraws_around_corner_before_routing_back(self):
        state=dict(x=9,y=32,area=20,health=39,mana=14,deathReason=None,story=None,
                   spells=[dict(index=7,canCast=True,manaCost=2)])
        scene={'objects':[{'position':{'x':8,'y':35},'state':[1,96]}]}
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':state}
            self.assertEqual((body,kwargs),({'action':2},{'withdrawal':True}))
            return dict(state,area=19)
        approach=actual('approach_target',request=request,graphics=graphics(),
                        boss_withdrawal_step=lambda state,target,scene,graphics:2)
        self.assertIsNone(approach('/game',(8,35),64,64,20,target_handle=0x6001))

    def test_dark_corridor_uses_visible_boss_shot_before_withdrawal(self):
        player=dict(x=19,y=40,area=20,health=30,maximumHealth=36,mana=16,maximumMana=21,
                    deathReason=None,story=None,spells=[dict(index=3,canCast=True,manaCost=1)])
        scene=dict(width=64,height=64,cells=[dict(terrain=0,flags=0) for _ in range(4096)],
                   objects=[dict(position=dict(x=16,y=41),state=[116,208])])
        for x,y in [(16,41),(17,41),(18,40),(19,40),(20,40)]:
            scene['cells'][64*y+x]=dict(terrain=1,flags=2)
        data=bytearray(65536)
        struct.pack_into('<hh',data,0x412c,640,480)
        struct.pack_into('<H',data,0x4be8,32)
        definitions=bytearray(0x800)
        definitions[0xc2+74*18]=3
        struct.pack_into('<H',definitions,0x670+2*74,47)
        dev=dict(data=data.hex(),records={'53364':'104a'})
        def read(path,body=None,**kwargs):
            if body is not None:raise StopIteration('withdraw')
            return dict(scene=scene,operations=operations) if path.endswith('/scene') else dict(state=player)
        def shoot(prefix,target,boss):
            self.assertEqual((target,boss),((16,41),True))
            raise StopIteration('shoot')
        approach=actual('approach_target',request=read,graphics=graphics(),http_request=lambda path:dict(state=dev),
            boss_withdrawal_step=rules.boss_withdrawal_step,can_cast_training_bolt=rules.can_cast_training_bolt,
            visible_bolt_target=rules.visible_bolt_target,creature_definitions=definitions,cast_training_bolt=shoot)
        icon=dict(kind=2,x=16*32,y=41*32,resourceId=47)
        for operations,flags,x,action in [([icon],2,19,'shoot'),([],2,19,'withdraw'),
                                          ([icon],6,19,'withdraw'),([icon],2,18,'withdraw')]:
            player['x']=x
            scene['cells'][41*64+16]['flags']=flags
            with self.assertRaisesRegex(StopIteration,action):
                approach('/game',(16,41),64,64,20,target_handle=53364)

    def test_wounded_hrungnir_after_phase_door_has_clear_followup(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-phase-volley.json.gz','rt') as f:
            fixture=json.load(f)
        player,dev=fixture['player'],fixture['dev']
        view=recorded_scene(bytes.fromhex(dev['data']),{int(k):bytes.fromhex(v) for k,v in dev['records'].items()})
        actor=next(o for o in view['objects'] if o['state'][:2]==[60,96])
        guard=next(o for o in view['objects'] if o['position']==dict(x=40,y=38))
        shots=[]
        def cast(prefix,target,boss):
            shots.append((target,boss))
            self.assertLessEqual(len(shots),2,'Stayed within boulder range beside a guard')
            actor['position']=dict(x=target[0]+1,y=target[1]-1)
            guard['position']=dict(x=39,y=38)
            player['mana']-=1
            return player
        def phase(prefix):
            self.assertEqual(player['mana'],10)
            raise StopIteration('escaped')
        approach=actual('approach_target',request=lambda path:dict(scene=view,state=player),
            http_request=lambda *a:dict(state=dev),actor_within=lambda *a:True,
            has_player_shield=rules.has_player_shield,map_target_in_view=rules.map_target_in_view,
            visible_bolt_target=lambda *a,**k:(39,36),creature_definitions=b'',cast_phase_door=phase,
            graphics=graphics(),cast_training_bolt=cast,boss_withdrawal_step=lambda *a:None,
            route_to=lambda *a,**kw:self.fail('Walked toward the guards before shooting'))
        with self.assertRaisesRegex(StopIteration,'escaped'):
            approach('/game',(37,38),64,64,20,target_handle=24636)
        self.assertEqual(shots,[((37,38),True),((38,37),True)])

    def test_shielded_clear_opening_after_hrungnir_heals(self):
        player=dict(area=20,x=8,y=33,health=36,maximumHealth=36,mana=20,maximumMana=21,
                    deathReason=None,story=None,spells=[dict(index=i,canCast=True,manaCost=1) for i in (3,4,5)])
        for shield,guard_y,in_view,expected in [(True,28,True,'shot'),(False,28,True,'walk'),
                                                (True,30,True,'walk'),(True,28,False,'walk')]:
            view=dict(width=64,cells=[dict(terrain=1)]*4096,objects=[
                dict(position=dict(x=8,y=37),state=[60,96]),dict(position=dict(x=8,y=guard_y),state=[62,96])])
            def shoot(prefix,target,boss):
                self.assertEqual((target,boss),((8,37),True))
                raise StopIteration('shot')
            def walk(*args,**kwargs):raise StopIteration('walk')
            approach=actual('approach_target',request=lambda path:dict(scene=view,state=player),
                http_request=lambda path:dict(state=dict(data='',records={'24636':'104a5a005a00'})),
                has_player_shield=lambda dev:shield,map_target_in_view=lambda *a:in_view,
                graphics=bytes(2048),cast_training_bolt=shoot,boss_withdrawal_step=walk)
            with self.assertRaisesRegex(StopIteration,expected):
                approach('/api/games/test',(8,37),64,64,20,target_handle=24636)

    def test_post_6910_keeps_shooting_visible_wounded_boss_only_with_reserves(self):
        spells=[dict(index=i,canCast=True,manaCost=1) for i in (3,4,5)]
        for hp,mana,shield,visible,wounded,expected in [
                (27,10,True,True,True,2),(26,10,True,True,True,1),(27,2,True,True,True,1),
                (27,10,False,True,True,1),(27,10,True,False,True,1),(27,10,True,True,False,1)]:
            player=dict(area=20,x=44,y=38,health=27,maximumHealth=36,mana=11,maximumMana=21,
                        deathReason=None,story=None,spells=spells)
            actor=dict(position=dict(x=41,y=39),state=[98,204])
            view=dict(objects=[actor],cells=[dict(flags=34)]*4096)
            shots=[]
            def cast(prefix,target,boss):
                shots.append(target)
                actor['position']=dict(x=42,y=38)
                player.update(health=hp if len(shots)==1 else 15,mana=mana)
                return player
            approach=actual('approach_target',request=lambda path:dict(scene=view,state=player),
                boss_withdrawal_step=lambda *a:3,can_cast_training_bolt=rules.can_cast_training_bolt,
                visible_bolt_target=lambda *a,**k:None if shots and not visible else (1,1),
                http_request=lambda *a:dict(state=dict(records={'52322':'104a54005a00' if wounded else '104a5a005a00'})),
                has_player_shield=lambda *a:shield,actor_within=lambda *a:True,
                graphics=graphics(),creature_definitions=bytes([3])*2048,cast_training_bolt=cast)
            self.assertIsNone(approach('/game',(41,39),64,64,20,target_handle=52322))
            self.assertEqual(shots,[(41,39),(42,38)][:expected])

        player=dict(area=20,maximumHealth=36,maximumMana=21,deathReason=None,story=None,spells=spells)
        actor=dict(state=[98,204]);view=dict(objects=[actor])
        # POST 952 in area20-firing-ec8e619d. A second shot exposed the player
        # to both Hrungnir and the Giant Bat. Walking west still costs 19 HP.
        player.update(x=31,y=40,health=36,mana=12)
        actor['position']=dict(x=35,y=38)
        bat=dict(position=dict(x=33,y=41),state=[62,96])
        def read(path,body=None,**kwargs):
            if body is None:return dict(scene=view,state=player)
            if len(view['objects'])==1:
                actor['position']=dict(x=33,y=39)
                view['objects'].append(bat)
                player.update(mana=11,message='The Magic Arrow hit Hrungnir!')
                return player
            self.fail('Walked into a boulder')
        def phase(prefix):raise StopIteration('escape')
        approach=actual('approach_target',request=read,route_to=lambda *a,**k:[3],directions=DIRECTIONS,
            cast_phase_door=phase,boss_withdrawal_step=lambda *a:None,
            actor_within=lambda *a:True,should_cast_campaign_phase_door=lambda *a:False,
            visible_bolt_target=lambda *a,**k:(33,39),has_player_shield=lambda *a:True,
            http_request=lambda *a:dict(state=dict(records={'52322':'104a4f005a00'})),
            graphics=graphics(),creature_definitions=bytes([3])*2048,
            cast_training_bolt=lambda *a:self.fail('Ignored simultaneous bat and boss threat'))
        with self.assertRaisesRegex(StopIteration,'escape'):
            approach('/game',(35,38),64,64,20,target_handle=52322)

    def test_shielded_volley_opens_distance_before_next_boulder(self):
        # area20-kobold-f53e0218 POSTs 6462, 6467, 6471 and CASTLE1-matched moves and shots.
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-shielded-withdrawal.json.gz','rt') as source:
            frames=json.load(source)
        actions=[3,3,2,2,2,3]+[2,2,3]*7+[2,2]
        index=0
        def player():
            data=bytes.fromhex(frames[index]['data'])
            return dict(area=20,x=data[0x4d1d],y=data[0x4d1c],health=data[0x4cfc],maximumHealth=36,
                        mana=data[0x4d00],maximumMana=21,deathReason=None,story=None,
                        spells=[dict(index=i,canCast=True,manaCost=1) for i in (3,4,5)])
        def advance(action):
            nonlocal index
            self.assertEqual(action,actions[index],index)
            index+=1
            return player()
        def read(path,body=None,**kwargs):
            if body:
                self.assertTrue(kwargs['withdrawal'])
                return advance(body['action'])
            frame=frames[index]
            if path.endswith('/scene'):
                return dict(scene=recorded_scene(bytes.fromhex(frame['data']),
                    {int(k):bytes.fromhex(v) for k,v in frame['records'].items()}),operations=[])
            return dict(state=player())
        def cast(prefix,target,tracked):
            boss=bytes.fromhex(frames[index]['records']['48446'])
            self.assertEqual(target,(boss[23],boss[22]))
            self.assertTrue(rules.map_target_in_view(bytes.fromhex(frames[index]['data']),*target))
            return advance(3)
        tiles=graphics()
        for tile in (0,16,25,38,39,40,41):tiles[0x10e+4*tile]=0x40
        approach=actual('approach_target',request=read,actor_within=lambda *a:True,
            boss_withdrawal_step=rules.boss_withdrawal_step,has_player_shield=rules.has_player_shield,
            map_target_in_view=rules.map_target_in_view,visible_bolt_target=lambda *a,**k:((9,32),(10,31))[index-1] if index in (1,2) else None,
            graphics=tiles,creature_definitions=b'',http_request=lambda *a:dict(state=frames[index]),
            cast_training_bolt=cast)
        self.assertIsNone(approach('/game',(8,33),64,64,20,target_handle=48446))
        self.assertEqual((index,player()['health'],player()['mana']),(len(actions),36,4))
        self.assertEqual(bytes.fromhex(frames[index]['records']['48446'])[2],19)

    def test_recorded_move_intercept_keeps_shielded_boss_volley(self):
        # POST 855. The route requested movement but the movement handler fired instead.
        for health,hit,expected in [(27,True,1),(24,True,0),(27,False,0)]:
            player=dict(area=20,x=36,y=36,health=36,maximumHealth=36,mana=14,maximumMana=21,
                        deathReason=None,story=None,spells=[dict(index=i,canCast=True,manaCost=1) for i in (3,4,5)])
            view=dict(objects=[dict(position=dict(x=38,y=39),state=[60,96])])
            shots=[]
            def read(path,body=None,**kwargs):
                if path.endswith('/scene'):return dict(scene=view)
                if body is None:return dict(state=player)
                player.update(health=health,mana=10 if health==27 else 13,message='The Magic Arrow hit Hrungnir!\r\nHrungnir throws a boulder at you and hits!' if hit else '')
                return player
            def cast(prefix,target,boss):
                shots.append(target)
                player.update(health=12,mana=12)
                return player
            approach=actual('approach_target',request=read,route_to=lambda *a,**k:[8],directions=DIRECTIONS,
                should_cast_campaign_phase_door=lambda *a:False,boss_withdrawal_step=lambda *a:None,
                visible_bolt_target=lambda *a,**k:(38,39),has_player_shield=lambda *a:True,actor_within=lambda *a:True,
                http_request=lambda *a:dict(state=dict(records={'24636':'104a54005a00'})),
                graphics=graphics(),creature_definitions=b'',cast_training_bolt=cast)
            self.assertIsNone(approach('/game',(38,39),64,64,20,target_handle=24636))
            self.assertEqual(shots,[(38,39)]*expected)

    def test_recorded_boss_approach_does_not_walk_back_into_withdrawal(self):
        # Replay positions immediately after the first recorded boulder hit.
        state=dict(x=40,y=6,area=20,health=27,maximumHealth=36,mana=18,maximumMana=21,
                   deathReason=None,story=None,spells=[dict(index=7,canCast=True,manaCost=2)])
        view=dict(width=64,height=64,objects=[dict(position=dict(x=43,y=4),state=[1,96])],
                  cells=[dict(terrain=1) for _ in range(64*64)])
        moves=[]
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=view,operations=[])
            if body is None:return dict(state=state)
            moves.append(body['action'])
            if len(moves)>1:self.fail('Walked back into Hrungnir after withdrawing')
            state.update(x=39,y=7)
            return state
        def visible(player,rendered,*args,**kwargs):
            self.assertIn('operations',rendered)
            return None
        approach=actual('approach_target',request=read,route_to=lambda *a,**k:[2],
                        actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,
                        boss_withdrawal_step=lambda player,*a:6 if (player['x'],player['y'])==(40,6) else None,
                        visible_bolt_target=visible,creature_definitions=b'',
                        should_cast_campaign_phase_door=lambda *a:False,graphics=graphics(),directions=DIRECTIONS)
        self.assertIsNone(approach('/game',(43,4),64,64,20,target_handle=0x6001))
        self.assertEqual(moves,[6])

        state.update(x=40,y=6);moves.clear()
        def engage(path,body=None,**kwargs):
            if body is not None and moves:raise StopIteration('targetable boss')
            return read(path,body,**kwargs)
        approach=actual('approach_target',request=engage,route_to=lambda *a,**k:[2],
                        actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,
                        boss_withdrawal_step=lambda player,*a:6 if (player['x'],player['y'])==(40,6) else None,
                        visible_bolt_target=lambda *a,**k:(43,4),creature_definitions=b'',
                        should_cast_campaign_phase_door=lambda *a:False,graphics=graphics(),directions=DIRECTIONS)
        with self.assertRaisesRegex(StopIteration,'targetable boss'):
            approach('/game',(43,4),64,64,20,target_handle=0x6001)

    def test_automatic_arrow_yields_to_story_before_planned_movement(self):
        import os
        player=dict(area=20,x=50,y=5,health=21,maximumHealth=21,mana=10,
                    level=3,spells=[],bag=[],equipment=[],deathReason=None,story=None)
        opened=dict(player,story=dict(id=10))
        def read(path,body=None,expected=200):
            self.assertIsNone(body,'Movement must yield after the automatic spell opens a story.')
            if path.endswith('/scene'):return dict(scene=dict(objects=[]))
            return dict(state=dict(data=bytes(65536).hex(),records={}) if path.startswith('/__dev/') else player)
        move=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
            has_timed_effect=lambda *a:False,has_player_shield=lambda *a:True,
            visible_bolt_target=lambda *a,**k:None,can_cast_training_bolt=lambda *a:False,
            native_depth=lambda *a:8,creature_definitions=b'',graphics=b'',
            should_cast_campaign_shield=lambda *a:False,should_cast_campaign_heal=lambda *a:False,
            cast_magic_arrow_at_adjacent_actor=lambda *a:opened,os=os,adjacent_actor_action=lambda *a:None,
            compare_public_step=lambda *a,**k:{},movement_input=lambda *a:{},json=json)
        self.assertIs(move('/api/games/test/move',dict(action=3),auto_phase_door=False),opened)

    def test_tracked_boss_approach_continues_after_stationary_bolt_opens_story(self):
        state=dict(x=1,y=2,area=20,health=5,maximumHealth=27,mana=2,spells=[],deathReason=None,story=None)
        scene={'objects':[{'position':{'x':2,'y':2},'state':[1,96]}]}
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':state}
            if path.endswith('/story/close'):state['story']=None
            elif scene['objects']:
                scene['objects'].clear()
                state['story']={'id':10}
            else:state['x']=2
            return state
        approach=actual('approach_target',request=request,directions=DIRECTIONS,actor_within=lambda *args:True,
            should_cast_campaign_phase_door=lambda *args:False,route_to=lambda *a,**k:[3] if state['x']==1 else [])
        result=approach('/api/games/test',(2,2),4,4,20,target_handle=0x6001)
        self.assertEqual((result[0]['x'],result[0]['story']),(2,None))

    def test_retreat_replans_when_an_actor_approaches_during_rest(self):
        prefix='/api/games/test'
        player=dict(area=3,health=6,maximumHealth=11,mana=1,spells=[],deathReason=None)
        interrupted=dict(player,health=7,message='You are interrupted!')
        def read(path):
            if path==prefix:return {'state':player}
            if path==prefix+'/scene':return {'scene':{'objects':[]}}
            if path.startswith('/__dev/'):return {'state':{'data':''}}
            self.fail('Unexpected request after rest: '+path)
        move=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
                    has_timed_effect=lambda *a:False,has_player_shield=lambda *a:False,
                    can_cast_training_bolt=lambda *a:False,native_depth=lambda *a:1,
                    should_cast_campaign_shield=lambda *a:False,should_cast_campaign_heal=lambda *a:False,
                    cast_magic_arrow_at_adjacent_actor=lambda prefix,state,targets:state,
                    actor_within=lambda prefix,state,radius:state is interrupted,
                    ranged_actor_can_interrupt_rest=lambda *a:False,rest_for_health=lambda prefix:interrupted)
        self.assertIs(move(prefix+'/move',{'action':1},replan_after_rest=True),interrupted)

    def test_final_retreat_spends_bolts_only_on_the_next_step(self):
        state=dict(x=4,y=2,area=20,health=21,maximumHealth=27,deathReason=None,story=None)
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':{'objects':[]}}
            if body is None:return {'state':state}
            self.assertEqual(kwargs['training_target_positions'],{(5,2)})
            state['x']=5
            return state
        approach=actual('approach_target',request=request,directions=DIRECTIONS,
            route_to=lambda *args,**kwargs:[] if state['x']==5 else [3])
        result=approach('/api/games/test',(5,2),8,8,20,allow_close_combat=True,planned_retreat=True)
        self.assertEqual(result[0]['x'],5)

    def test_boss_approach_shoots_a_closer_rendered_ogre(self):
        prefix='/api/games/test'
        player=dict(x=10,y=10,area=20,health=39,maximumHealth=39,mana=12,spells=[])
        def read(path):
            if path==prefix:return {'state':player}
            if path.endswith('/scene'):return {'scene':{}}
            return {'state':{}}
        def target(*args,species_filter,**kwargs):
            return (13,10) if species_filter==16 else (15,10)
        move=actual('request',http_request=read,reset_church_visit_session=lambda *args:None,
                    has_timed_effect=lambda *args:False,has_player_shield=lambda *args:False,
                    visible_bolt_target=target,can_cast_training_bolt=lambda *args:True,
                    creature_definitions=b'',graphics=b'',cast_training_bolt=lambda prefix,target:target)
        self.assertEqual(move(prefix+'/move',{'action':3},training_target_positions={(15,10)}),(13,10))

    def test_visible_hrungnir_uses_boss_spell_priority(self):
        prefix='/api/games/test'
        player=dict(x=10,y=10,area=20,health=36,maximumHealth=36,mana=17,bag=[],
                    spells=[dict(index=3,canCast=True,manaCost=1)])
        def read(path):
            if path==prefix:return dict(state=player)
            if path.endswith('/scene'):return dict(scene=dict(objects=[]))
            return dict(state=dict(records={}))
        move=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
            has_timed_effect=lambda *a:False,has_player_shield=lambda *a:True,
            visible_bolt_target=lambda *a,species_filter=None,**k:(15,10) if species_filter==74 else None,
            creature_definitions=b'',graphics=b'',can_cast_training_bolt=lambda *a:True,
            boss_withdrawal_step=lambda *a:None,cast_training_bolt=lambda prefix,target,boss:(target,boss))
        self.assertEqual(move(prefix+'/move',dict(action=3)),((15,10),True))

    def test_level19_critical_retreat_with_no_mana_withdraws_before_attack(self):
        player=dict(area=19,x=15,y=19,health=6,maximumHealth=36,mana=0,maximumMana=21,
                    deathReason=None,story=None,spells=[],equipment=[],bag=[])
        view=dict(width=64,height=64,cells=[],objects=[])
        def read(path):return dict(scene=view) if path.endswith('/scene') else dict(state=player)
        approach=actual('approach_target',request=read,actor_within=lambda *a:True,
            withdraw_for_recovery=lambda *a:(_ for _ in ()).throw(StopIteration('withdrew')),
            route_to=lambda *a,**k:self.fail('Continued toward attacker with critical health'))
        with self.assertRaisesRegex(StopIteration,'withdrew'):
            approach('/api/games/test',(14,40),64,64,19,planned_retreat=True)

    def test_level19_withdrawal_landing_on_up_stairs_finishes_approach(self):
        # area20-escape-643ed233 POST 4042. Another withdrawal walked off the stairs.
        player=dict(area=19,x=14,y=39,health=10,maximumHealth=36,mana=0,deathReason=None,story=None)
        view=dict(width=64,height=64,cells=[dict(terrain=1)]*4096,objects=[])
        view['cells'][40*64+14]=dict(terrain=18)
        def withdraw(prefix,state):
            self.assertEqual(state['y'],39)
            player['y']=40
            return player
        approach=actual('approach_target',request=lambda path:dict(scene=view,state=player),
            actor_within=lambda *a:True,withdraw_for_recovery=withdraw)
        for y in (39,40):
            player['y']=y
            result=approach('/game',(14,40),64,64,19,planned_retreat=True)
            self.assertIsNotNone(result)
            self.assertEqual(result[0]['y'],40)

    def test_recovery_withdrawal_replans_until_both_threats_are_clear(self):
        player=dict(area=20,x=0,y=0,health=26,mana=17,deathReason=None)
        moves=[];rests=[]
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):
                return dict(scene=dict(width=7,height=1,cells=[dict(terrain=1)]*7,
                    objects=[dict(state=[1,0],position=dict(x=1 if player['x']>=2 else 0,y=0))]))
            if body is None:return dict(state=player)
            self.assertEqual(body,dict(action=3));self.assertTrue(kwargs['withdrawal'])
            moves.append(player['x']);player['x']+=1;return player
        def route(prefix,targets,*args,**kwargs):
            self.assertTrue(kwargs['allow_doors']);self.assertEqual(targets,{(6,0)} if player['x']>=2 else {(5,0),(6,0)})
            return [3]*(min(targets)[0]-player['x'])
        def rest(prefix,state):rests.append(state['x']);return dict(state,health=36,mana=21)
        withdraw=actual('withdraw_for_recovery',request=read,actor_safe=rules.actor_safe,
            actor_within=lambda prefix,state,radius:state['x']<6,
            ranged_actor_can_interrupt_rest=lambda prefix,state,*a:state['x']<5,
            training_actor_state=lambda *a:None,route_to=route,recover_safely=rest)
        result=withdraw('/api/games/test',player)
        self.assertEqual(moves,list(range(6)));self.assertEqual(rests,[6])
        self.assertEqual((result['health'],result['mana']),(36,21))

    def test_safe_landing_433_recovers_before_unwounded_hrungnir(self):
        state=dict(area=20,x=48,y=30,health=20,maximumHealth=36,mana=9,maximumMana=21,
                   deathReason=None,spells=[],useMenu=[dict(handle=24588,enabled=True)])
        actors=[((40,37),25,25,72,False),((33,40),90,90,74,False)]
        local=actual('recover_before_hrungnir_locally',training_actor_state=lambda *a:(None,None,False),
            eligible_training_actor_profiles=lambda *a:actors,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,
            recover_safely=lambda prefix,state:dict(state,health=36,mana=21))
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            recover_before_hrungnir_locally=local,route_to=lambda *a,**k:self.fail('Skipped safe recovery'))
        self.assertTrue(rules.final_floor_resources_ready(retreat('/api/games/test',state)))

    def test_wounded_hrungnir_prefers_safe_same_floor_recovery(self):
        player=dict(area=20,x=30,y=30,health=22,maximumHealth=36,mana=16,maximumMana=21,deathReason=None)
        actors=[((9,32),66,90,74,False)]
        calls=[]
        def recover(prefix,state):calls.append('rest');return dict(state,health=36,mana=21)
        local=actual('recover_before_hrungnir_locally',training_actor_state=lambda *a:(None,None,False),
            eligible_training_actor_profiles=lambda *a:actors,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,recover_safely=recover)
        result=local('/api/games/test',player)
        self.assertEqual((result['health'],result['mana'],calls),(36,21,['rest']))
        actors[:]=[((9,32),90,90,74,False)]
        self.assertEqual(local('/api/games/test',player)['health'],36)
        self.assertEqual(calls,['rest','rest'])
        threatened=actual('recover_before_hrungnir_locally',actor_within=lambda *a:True,
                          ranged_actor_can_interrupt_rest=lambda *a:False,
                          training_actor_state=lambda *a:self.fail('Inspected boss during nearby threat'))
        self.assertIs(threatened('/api/games/test',player),player)

    def test_final_floor_retreat_uses_ready_local_recovery_before_stair(self):
        player=dict(area=20,x=30,y=30,health=22,maximumHealth=36,mana=16,maximumMana=21,
                    deathReason=None,spells=[])
        calls=[]
        def local(prefix,state):calls.append('recover');return dict(state,health=36,mana=21)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            recover_before_hrungnir_locally=local,route_to=lambda *a,**k:self.fail('Moved before local recovery'))
        result=retreat('/api/games/test',player)
        self.assertEqual((result['area'],result['health'],calls),(20,36,['recover']))

    def test_final_floor_retreat_escapes_critical_ranged_threat_before_walking(self):
        player=dict(area=20,x=35,y=8,health=6,maximumHealth=36,mana=15,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        def phase(prefix):raise StopIteration('emergency Phase Door')
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:self.fail('Walked into ranged threat at critical health'),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:True,
            cast_phase_door=phase)
        with self.assertRaisesRegex(StopIteration,'emergency Phase Door'):retreat('/api/games/test',player)

    def test_up_stair_escapes_adjacent_hrungnir_before_he_can_follow(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-hrungnir-up-stair.json.gz','rt') as f:
            capture=json.load(f)
        player=capture['state'];dev=capture['dev']
        data=bytes.fromhex(dev['data']);records={int(k):bytes.fromhex(v) for k,v in dev['records'].items()}
        profiles=rules.training_actor_profiles(data,records,True)
        self.assertTrue(any(profile[0]==(37,8) and profile[3]==74 for profile in profiles))
        escape=actual('avoid_hrungnir_stair_companion',training_actor_state=lambda *a:(data,records,False),
                      eligible_training_actor_profiles=rules.training_actor_profiles,
                      cast_phase_door=lambda prefix:dict(player,x=12,y=42,mana=18))
        result=escape('/api/games/test',player)
        self.assertEqual((result['x'],result['y'],result['mana']),(12,42,18))
        no_move=actual('avoid_hrungnir_stair_companion',training_actor_state=lambda *a:(None,None,False),
                       eligible_training_actor_profiles=lambda *a:profiles,cast_phase_door=lambda prefix:dict(player))
        self.assertIsNone(no_move('/api/games/test',player))
        no_escape=actual('avoid_hrungnir_stair_companion',training_actor_state=lambda *a:(None,None,False),
                         eligible_training_actor_profiles=lambda *a:profiles,
                         http_request=lambda *a:dict(state=dict(records={})),escape_with_phase_scroll=lambda *a:None)
        self.assertIsNone(no_escape('/api/games/test',dict(player,mana=0)))
        clear=actual('avoid_hrungnir_stair_companion',training_actor_state=lambda *a:(None,None,False),
                     eligible_training_actor_profiles=lambda *a:[])
        self.assertIs(clear('/api/games/test',player),player)

    def test_final_floor_retreat_rechecks_threat_after_walking_injury(self):
        player=dict(area=20,x=37,y=7,health=24,maximumHealth=41,mana=19,maximumMana=24,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        events=[]
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=64,height=64,cells=[dict(terrain=18)]))
            events.append('move');player.update(x=36,y=8,health=13);return player
        def phase(prefix):events.append('phase');raise StopIteration('escaped')
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            route_to=lambda *a,**k:[6],actor_within=lambda prefix,state,radius:state['health']<24,
            ranged_actor_can_interrupt_rest=lambda prefix,state:state['health']<24,cast_phase_door=phase)
        with self.assertRaisesRegex(StopIteration,'escaped'):retreat('/api/games/test',player)
        self.assertEqual(events,['move','phase'])

    def test_final_floor_retreat_escapes_new_ranged_threat_at_low_health(self):
        player=dict(area=20,x=30,y=11,health=2,maximumHealth=36,mana=17,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        calls=[]
        def phase(prefix):
            calls.append('phase')
            if len(calls)==3:raise StopIteration('escaped new threat')
            return dict(player,x=24,y=17,mana=16)
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            calls.append('move');return dict(player,x=25,y=16,mana=16)
        retreat=actual('retreat_final_floor_for_recovery',request=read,route_to=lambda *a,**k:[2],
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda prefix,state:state['x']!=24,
            cast_phase_door=phase)
        with self.assertRaisesRegex(StopIteration,'escaped new threat'):retreat('/api/games/test',player)
        self.assertEqual(calls,['phase','move','phase'])

    def test_final_floor_retreat_stops_at_critical_health_without_ranged_escape(self):
        player=dict(area=20,x=30,y=11,health=2,maximumHealth=36,mana=0,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:self.fail('Walked under ranged threat without an escape'),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:True)
        self.assertIsNone(retreat('/api/games/test',player))

    def test_final_floor_retreat_escapes_walking_injury_after_three_relocations(self):
        player=dict(area=20,x=38,y=4,health=31,maximumHealth=36,mana=13,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        calls=[]
        def phase(prefix):
            calls.append('phase');player['mana']-=1
            if calls.count('phase')==4:raise StopIteration('emergency escape')
            return dict(player)
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            calls.append('move');player.update(health=5);return dict(player)
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            route_to=lambda *a,**k:[6] if calls.count('phase')>=3 else None,
            actor_within=lambda prefix,state,radius:state['health']<10,
            ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase)
        with self.assertRaisesRegex(StopIteration,'emergency escape'):retreat('/api/games/test',dict(player))
        self.assertEqual(calls,['phase','phase','phase','move','phase'])

    def test_town_retreat_checks_hrungnir_before_level20_up_stair(self):
        player=dict(area=20,x=0,y=0,health=13,mana=19,deathReason=None)
        view=dict(width=1,height=1,cells=[dict(terrain=18)])
        def avoid(prefix,state):raise StopIteration('checked boss before stair')
        retreat=actual('retreat_to_town',is_recovery_town=is_recovery_town,
            request=lambda path,body=None,**kw:dict(scene=view) if body is None else self.fail('Used stair before boss check'),
            ready_healing_potion=lambda prefix,state:state,actor_within=lambda *a:True,
            avoid_hrungnir_stair_companion=avoid)
        with self.assertRaisesRegex(StopIteration,'checked boss before stair'):retreat('/api/games/test',player)

    def test_final_floor_retreat_replans_after_avoiding_stair_follower(self):
        player=dict(area=20,x=36,y=9,health=36,maximumHealth=36,mana=20,maximumMana=21,
                    deathReason=None,spells=[])
        calls=[]
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            calls.append('up');return dict(player,area=19)
        def avoid(prefix,state):calls.append('escape');return dict(state,x=20,y=20)
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            route_to=lambda *a,**k:[],actor_within=lambda prefix,state,distance:state['x']==36,
            ranged_actor_can_interrupt_rest=lambda *a:False,avoid_hrungnir_stair_companion=avoid)
        self.assertEqual(retreat('/api/games/test',player)['area'],19)
        self.assertEqual(calls,['escape','up'])

    def test_final_floor_retreat_uses_ready_potion_after_relocation_injury(self):
        player=dict(area=20,x=19,y=46,health=15,maximumHealth=36,mana=12,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)],
                    useMenu=[dict(handle=24608,enabled=True)])
        events=[]
        def phase(prefix):events.append('phase');return dict(player,x=16,y=41,health=11)
        def use(prefix,handle):events.append(('potion',handle));raise StopIteration('healed')
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:self.fail('Walked before using ready healing potion'),
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,
            cast_phase_door=phase,http_request=lambda path:dict(state=dict(records={'24608':'010a2003000000005402110064100000280010000000'})),
            is_synchronous_healing_item=is_synchronous_healing_item,use_item_and_compare=use)
        with self.assertRaisesRegex(StopIteration,'healed'):retreat('/api/games/test',player)
        self.assertEqual(events,['phase',('potion',24608)])

    def test_final_floor_retreat_readies_potion_when_safe_at_critical_health(self):
        player=dict(area=20,x=25,y=20,health=6,maximumHealth=36,mana=13,maximumMana=21,
                    deathReason=None,spells=[],useMenu=[],bag=[dict(handle=24604)],
                    equipment=[dict(slot=7,handle=0)])
        def ready(prefix,state):raise StopIteration('ready potion')
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:self.fail('Walked before readying potion'),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            ready_healing_potion=ready)
        with self.assertRaisesRegex(StopIteration,'ready potion'):retreat('/api/games/test',player)

    def test_final_floor_retreat_allows_a_long_reachable_stair_route(self):
        player=dict(area=20,x=0,y=0,health=36,maximumHealth=36,mana=21,maximumMana=21,
                    deathReason=None,spells=[])
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            if body['action']==9:return dict(player,area=19)
            player['x']+=1;return player
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            route_to=lambda *a,**k:[3] if player['x']<65 else [],
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False)
        self.assertEqual(retreat('/api/games/test',player)['area'],19)
        self.assertEqual(player['x'],65)

    def test_final_floor_retreat_relocates_when_up_stair_is_unreachable(self):
        player=dict(area=20,x=34,y=37,health=15,maximumHealth=36,mana=16,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        moves=[];relocations=[]
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            moves.append(body['action']);return dict(player,area=19,health=36,mana=21)
        def route(*args,**kwargs):return None if not relocations else []
        def phase(prefix):relocations.append(1);return dict(player,x=5,y=5,mana=15)
        retreat=actual('retreat_final_floor_for_recovery',request=read,route_to=route,
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase)
        result=retreat('/api/games/test',player)
        self.assertIsNotNone(result,'Unreachable up stair did not trigger relocation')
        self.assertEqual((result['area'],len(relocations),moves),(19,1,[9]))

    def test_final_floor_retreat_returns_ready_state_when_stair_is_still_blocked(self):
        player=dict(area=20,x=24,y=17,health=31,maximumHealth=36,mana=15,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        phases=[]
        def phase(prefix):phases.append(1);player['mana']-=1;return dict(player)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:None,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase)
        result=retreat('/api/games/test',dict(player))
        self.assertEqual((result['health'],result['mana'],len(phases)),(31,12,3))

    def test_final_floor_retreat_replenishes_mana_after_blocked_stair_relocations(self):
        player=dict(area=20,x=50,y=50,health=36,maximumHealth=36,mana=10,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        calls=[]
        def phase(prefix):calls.append('phase');player['mana']-=1;player['x']-=1;return dict(player)
        def rest(prefix):calls.append('rest');player['mana']=21;return dict(player)
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            calls.append('up');return dict(player,area=19)
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            route_to=lambda *a,**k:[] if 'rest' in calls else None,
            actor_within=lambda *a:len(calls)==3,ranged_actor_can_interrupt_rest=lambda *a:False,
            cast_phase_door=phase,rest_for_mana=rest)
        result=retreat('/api/games/test',dict(player))
        self.assertEqual(result['area'],19)
        self.assertEqual(calls,['phase','phase','phase','phase','rest','up'])

    def test_final_floor_retreat_escapes_interrupted_mana_rest(self):
        player=dict(area=20,x=33,y=38,health=25,maximumHealth=36,mana=12,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)],
                    useMenu=[dict(handle=24600,enabled=True)])
        calls=[]
        def phase(prefix):calls.append('phase');player['mana']-=1;return dict(player)
        def use(prefix,handle):calls.append('heal');player['health']=36;return dict(player,useMenu=[])
        def rest(prefix):
            calls.append('rest')
            if calls.count('rest')==2:player['mana']=15
            return dict(player)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:None,
            actor_within=lambda *a:calls.count('rest')==1 and calls[-1]=='rest',
            ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase,
            use_item_and_compare=use,is_synchronous_healing_item=lambda *a:True,
            http_request=lambda path:dict(state=dict(records={'24600':'0100'})),rest_for_mana=rest)
        result=retreat('/api/games/test',dict(player))
        self.assertIsNotNone(result)
        self.assertGreaterEqual(result['mana'],11)
        self.assertEqual(calls[:5],['phase','phase','phase','heal','rest'])
        self.assertLessEqual(calls.count('phase'),7)

    def test_ranged_retreat_rechecks_cover_after_a_blocked_landing(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-ranged-recovery-terminal.json.gz','rt') as f:
            player=dict(json.load(f),health=21,maximumHealth=36,mana=8,bag=[],useMenu=[])
        landings=[(34,40,7),(43,46,6)]
        walks=[]
        def phase(prefix):
            self.assertTrue(landings,"Cast again despite a path to cover")
            x,y,mana=landings.pop(0)
            return dict(player,x=x,y=y,mana=mana)
        def walk(prefix,state):
            walks.append((state['x'],state['y']))
            if state['x']==43:return dict(state,x=48)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            eligible_training_actor_profiles=lambda *a:[((35,41),90,90,74,0)],
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda prefix,state:state['x']!=48,
            cast_phase_door=phase,walk_to_final_floor_safe_recovery=walk,
            final_floor_resources_ready=lambda state:state['x']==48)
        result=retreat('/api/games/test',dict(player,x=40,y=36),require_safe=True)
        self.assertEqual(walks,[(34,40),(43,46)])
        self.assertEqual(result['mana'],6)

    def test_recorded_ranged_recovery_walks_to_safety_after_relocation_bound(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-ranged-recovery-terminal.json.gz','rt') as f:
            player=json.load(f)
        player.update(bag=[],useMenu=[])
        calls=[]
        def phase(prefix):calls.append('phase');return dict(player)
        def walk(prefix,state):calls.append('walk');return dict(state,x=39,y=17)
        def heal(prefix,state):calls.append('heal');return dict(state,health=36)
        def rest(prefix):calls.append('rest');return dict(player,x=39,y=17,health=36,mana=15)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:None,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda prefix,state:state['x']!=39,
            cast_phase_door=phase,walk_to_final_floor_safe_recovery=walk,
            recover_safely=heal,rest_for_mana=rest)
        result=retreat('/api/games/test',player)
        self.assertEqual((result['health'],result['mana']),(36,15))
        self.assertEqual(calls,['phase']*7+['walk','heal','rest'])

    def test_interrupted_safe_walk_recovery_keeps_one_bounded_escape(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-interrupted-final-recovery.json.gz','rt') as f:
            player=json.load(f)
        calls=[]
        def phase(prefix):
            calls.append('phase')
            return dict(player,x=39 if calls.count('phase')==8 else 28)
        def walk(prefix,state):calls.append('walk');return dict(state,x=39)
        def heal(prefix,state):
            calls.append('heal')
            return dict(state,x=38,health=23) if calls.count('heal')==1 else dict(state,health=36,mana=15)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:None,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda prefix,state:state['x']!=39,
            cast_phase_door=phase,walk_to_final_floor_safe_recovery=walk,recover_safely=heal)
        result=retreat('/api/games/test',dict(player,health=22,bag=[],useMenu=[]))
        self.assertEqual((result['health'],result['mana']),(36,15))
        self.assertEqual(calls,['phase']*7+['walk','heal','phase','heal'])

    def test_recorded_critical_low_mana_walks_to_safety_before_escape(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-low-mana-ranged-stop.json.gz','rt') as f:
            player=json.load(f)
        calls=[]
        def walk(prefix,state):calls.append('walk');return dict(state,x=42,y=26)
        def recover(prefix,state):calls.append('recover');return dict(state,health=36,mana=21)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda prefix,state:state['y']>=30,
            cast_phase_door=lambda *a:self.fail('Spent the remaining escape mana before trying a safe walk'),
            walk_to_final_floor_safe_recovery=walk,recover_before_hrungnir_locally=recover)
        result=retreat('/api/games/test',player)
        self.assertEqual((result['health'],result['mana']),(36,21))
        self.assertEqual(calls,['walk','recover'])

    def test_recorded_boulder_landing_walks_to_safety_before_another_phase(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-boulder-first-landing.json.gz','rt') as f:
            capture=json.load(f)
        dev=capture['dev'];data=bytes.fromhex(dev['data']);records={int(k):bytes.fromhex(v) for k,v in dev['records'].items()}
        calls=[]
        def phase(prefix):
            calls.append('phase')
            if calls.count('phase')>1:self.fail('Repeated Phase Door before trying the safe walk')
            return capture['landing']
        def walk(prefix,state):calls.append('walk');return dict(state,x=14,y=27)
        def recover(prefix,state):calls.append('recover');return dict(state,health=36,mana=21)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda prefix,state:state['x']!=14,
            training_actor_state=lambda *a:(data,records,True),eligible_training_actor_profiles=rules.training_actor_profiles,
            cast_phase_door=phase,walk_to_final_floor_safe_recovery=walk,recover_before_hrungnir_locally=recover)
        result=retreat('/api/games/test',capture['before'])
        self.assertEqual((result['health'],result['mana']),(36,21))
        self.assertEqual(calls,['phase','walk','recover'])

    def test_critical_relocation_rechecks_walk_at_shield_and_phase_reserve(self):
        player=dict(area=20,x=43,y=45,health=17,maximumHealth=36,mana=4,maximumMana=21,
                    spells=[dict(index=i,canCast=True,manaCost=1) for i in (4,5)],deathReason=None)
        landings=iter([(52,49,3),(44,39,2)])
        walks=[]
        def phase(prefix):
            x,y,mana=next(landings,(None,None,None))
            self.assertIsNotNone(x,'Spent Shield and escape reserve before retrying the walk')
            return dict(player,x=x,y=y,mana=mana)
        def walk(prefix,state):
            walks.append((state['x'],state['y']))
            if state['mana']==2:return dict(state,y=28)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda prefix,state:state['y']>28,
            cast_phase_door=phase,walk_to_final_floor_safe_recovery=walk,
            recover_before_hrungnir_locally=lambda prefix,state:dict(state,health=36,mana=21))
        self.assertEqual(retreat('/api/games/test',player)['mana'],21)
        self.assertEqual(walks,[(52,49),(44,39)])

    def test_recorded_critical_landing_tries_safe_walk_before_third_phase(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-critical-phase-landings.json.gz','rt') as f:
            capture=json.load(f)
        calls=[]
        def phase(prefix):
            calls.append('phase')
            if len(calls)>2:self.fail('Repeated Phase Door before trying a safe walk')
            return capture['3832' if len(calls)==1 else '3865']
        def walk(prefix,state):calls.append('walk');raise StopIteration('safe walk attempted')
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            actor_within=lambda prefix,state,distance:distance==2 and state['y']==45,
            ranged_actor_can_interrupt_rest=lambda *a:True,
            cast_phase_door=phase,walk_to_final_floor_safe_recovery=walk)
        with self.assertRaisesRegex(StopIteration,'safe walk attempted'):
            retreat('/api/games/test',capture['3799'])
        self.assertEqual(calls,['phase','phase','walk'])

    def test_recorded_final_floor_arrival_does_not_rest_under_hrungnir_fire(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-hrungnir-ranged-arrival.json.gz','rt') as f:
            capture=json.load(f)
        player=capture['state'];dev=capture['dev']
        data=bytes.fromhex(dev['data']);records={int(k):bytes.fromhex(v) for k,v in dev['records'].items()}
        bosses=[p for p in rules.training_actor_profiles(data,records,True) if p[3]==74]
        self.assertEqual(max(abs(bosses[0][0][0]-player['x']),abs(bosses[0][0][1]-player['y'])),12)
        finish=actual('finish_public_part_one',actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,
            training_actor_state=lambda *a:(data,records,True),
            eligible_training_actor_profiles=rules.training_actor_profiles,
            rest_for_mana=lambda *a:self.fail('Rested under Hrungnir fire'),
            collect_floor_healing=lambda *a,**k:(_ for _ in ()).throw(StopIteration('arrival checked')))
        with self.assertRaisesRegex(StopIteration,'arrival checked'):
            finish('/api/games/test',player)

    def test_recorded_critical_potion_escapes_hrungnir_before_use(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-hrungnir-potion-threat.json.gz','rt') as f:
            capture=json.load(f)
        player=capture['state'];dev=capture['dev'];phases=[]
        data=bytes.fromhex(dev['data']);records={int(k):bytes.fromhex(v) for k,v in dev['records'].items()}
        def phase(*args):
            phases.append(1)
            if len(phases)==1:return player
            raise StopIteration('escaped')
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,
            training_actor_state=lambda *a:(data,records,True),eligible_training_actor_profiles=rules.training_actor_profiles,
            http_request=lambda *a:dict(state=dev),is_synchronous_healing_item=rules.is_synchronous_healing_item,
            cast_phase_door=phase,
            use_item_and_compare=lambda *a:self.fail('Used potion under Hrungnir fire'))
        with self.assertRaisesRegex(StopIteration,'escaped'):
            retreat('/api/games/test',dict(player,health=25))

    def test_final_floor_retreat_heals_after_relocation_limit_when_potion_ready(self):
        player=dict(area=20,x=23,y=21,health=25,maximumHealth=36,mana=16,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)],
                    useMenu=[dict(handle=24600,enabled=True)])
        calls=[]
        def phase(prefix):calls.append('phase');player['mana']-=1;player['x']-=1;return dict(player)
        def use(prefix,handle):calls.append('heal');player['health']=36;return dict(player,useMenu=[])
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            calls.append('up');return dict(player,area=19)
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            route_to=lambda *a,**k:[] if 'heal' in calls else None,
            actor_within=lambda *a:len(calls)==3,ranged_actor_can_interrupt_rest=lambda *a:False,
            cast_phase_door=phase,use_item_and_compare=use,is_synchronous_healing_item=lambda *a:True,
            http_request=lambda path:dict(state=dict(records={'24600':'0100'})))
        self.assertEqual(retreat('/api/games/test',dict(player))['area'],19)
        self.assertEqual(calls,['phase','phase','phase','phase','heal','up'])

    def test_final_floor_retreat_readies_bag_potion_after_escape_at_relocation_limit(self):
        player=dict(area=20,x=38,y=7,health=20,maximumHealth=36,mana=15,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)],
                    useMenu=[],equipment=[dict(slot=7,handle=0)],bag=[dict(handle=24598)])
        calls=[]
        def phase(prefix):calls.append('phase');player['mana']-=1;player['x']-=1;return dict(player)
        def ready(prefix,state):calls.append('ready');return dict(state,useMenu=[dict(handle=24598,enabled=True)])
        def use(prefix,handle):calls.append('heal');player['health']=36;return dict(player,useMenu=[])
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            calls.append('up');return dict(player,area=19)
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            route_to=lambda *a,**k:[] if 'heal' in calls else None,
            actor_within=lambda prefix,state,distance:len(calls) in (0,1,2,3),
            ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase,
            ready_healing_potion=ready,use_item_and_compare=use,is_synchronous_healing_item=lambda *a:True,
            http_request=lambda path:dict(state=dict(records={'24598':'0100'})))
        self.assertEqual(retreat('/api/games/test',dict(player))['area'],19)
        self.assertEqual(calls,['phase','phase','phase','phase','ready','heal','up'])

    def test_final_floor_rechecks_escape_when_potion_brings_manticore_into_range(self):
        # area20-retreat-760dc248 POST 1976. Healing finished with 36 HP and seven mana.
        player=dict(area=20,x=19,y=56,health=24,maximumHealth=36,mana=10,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)],
                    useMenu=[dict(handle=24604,enabled=True)])
        calls=[]
        def phase(prefix):
            calls.append('phase')
            player['mana']-=1
            player['x']-=1
            return dict(player)
        def use(prefix,handle):
            calls.append('heal')
            player.update(health=36,useMenu=[])
            return dict(player)
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            self.assertEqual(body,dict(action=9))
            calls.append('up')
            return dict(player,area=19)
        def rest(prefix):
            self.assertEqual(calls[-1],'up')
            return dict(player,area=19,mana=21)
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            route_to=lambda *a,**k:[] if player['x']==15 else None,
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:calls[-1:]==['heal'],
            cast_phase_door=phase,use_item_and_compare=use,is_synchronous_healing_item=lambda *a:True,
            rest_for_mana=rest,
            http_request=lambda path:dict(state=dict(records={'24604':'0100'})))
        result=retreat('/api/games/test',dict(player))
        self.assertIsNotNone(result)
        self.assertEqual((result['area'],calls),(19,['phase']*3+['heal','phase','up']))

    def test_final_floor_retreat_returns_ready_state_after_bounded_recovery(self):
        player=dict(area=20,x=23,y=21,health=25,maximumHealth=36,mana=20,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)],
                    useMenu=[dict(handle=24600,enabled=True)])
        phases=[]
        def phase(prefix):phases.append(1);player['mana']-=1;return dict(player)
        def use(prefix,handle):player['health']=36;return dict(player,useMenu=[])
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:None,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase,
            use_item_and_compare=use,is_synchronous_healing_item=lambda *a:True,
            http_request=lambda path:dict(state=dict(records={'24600':'0100'})))
        result=retreat('/api/games/test',dict(player))
        self.assertEqual((result['health'],result['mana'],len(phases)),(36,13,7))

    def test_final_floor_retreat_retries_threatened_relocation_before_healing(self):
        player=dict(area=20,x=38,y=7,health=20,maximumHealth=36,mana=15,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)],
                    useMenu=[],equipment=[dict(slot=7,handle=0)],bag=[dict(handle=24598)])
        calls=[]
        def phase(prefix):calls.append('phase');player['mana']-=1;return dict(player)
        def ready(prefix,state):calls.append('ready');return dict(state,useMenu=[dict(handle=24598,enabled=True)])
        def use(prefix,handle):calls.append('heal');player['health']=36;return dict(player,useMenu=[])
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            calls.append('up');return dict(player,area=19,mana=21)
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            route_to=lambda *a,**k:[] if 'heal' in calls else None,
            actor_within=lambda *a:calls.count('phase')<5,ranged_actor_can_interrupt_rest=lambda *a:False,
            cast_phase_door=phase,ready_healing_potion=ready,use_item_and_compare=use,
            is_synchronous_healing_item=lambda *a:True,http_request=lambda path:dict(state=dict(records={'24598':'0100'})))
        self.assertEqual(retreat('/api/games/test',dict(player))['area'],19)
        self.assertEqual(calls,['phase']*5+['ready','heal','up'])

    def test_final_floor_retreat_heals_without_potion_after_reaching_safety(self):
        player=dict(area=20,x=33,y=11,health=2,maximumHealth=36,mana=20,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)],useMenu=[],bag=[])
        calls=[]
        def phase(prefix):calls.append('phase');player['mana']-=1;return dict(player)
        def rest(prefix,state):calls.append('health');player['health']=36;return dict(player)
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            calls.append('up');return dict(player,area=19)
        retreat=actual('retreat_final_floor_for_recovery',request=read,
            route_to=lambda *a,**k:[] if 'health' in calls else None,
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:calls.count('phase')<4,
            cast_phase_door=phase,recover_safely=rest)
        self.assertEqual(retreat('/api/games/test',dict(player))['area'],19)
        self.assertEqual(calls,['phase']*4+['health','up'])

    def test_final_floor_retreat_does_not_rest_under_persistent_threat(self):
        player=dict(area=20,x=50,y=50,health=36,maximumHealth=36,mana=10,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        phases=[]
        def phase(prefix):phases.append(1);player['mana']-=1;return dict(player)
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:None,actor_within=lambda *a:len(phases)>=3,
            ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase,
            rest_for_mana=lambda *a:self.fail('Rested while threatened'))
        self.assertIsNone(retreat('/api/games/test',player))
        self.assertEqual(len(phases),7)

    def test_final_floor_retreat_limits_unreachable_stair_relocations(self):
        player=dict(area=20,x=34,y=37,health=15,maximumHealth=36,mana=16,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        phases=[]
        def phase(prefix):phases.append(1);return player
        retreat=actual('retreat_final_floor_for_recovery',
            request=lambda path:dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)])),
            route_to=lambda *a,**k:None,actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase)
        output=io.StringIO()
        with contextlib.redirect_stdout(output):self.assertIsNone(retreat('/api/games/test',player))
        self.assertEqual(len(phases),3)
        self.assertIn('health did not recover after 3 relocations',output.getvalue())

    def test_final_floor_retreat_limits_level19_escape_casts(self):
        player=dict(area=20,x=0,y=0,health=15,maximumHealth=36,mana=20,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            return dict(player,area=19)
        calls=[]
        def phase(prefix):
            calls.append(1)
            if len(calls)>3:self.fail('Level19 recovery exhausted mana on repeated escapes')
            return dict(player,area=19,mana=20-len(calls))
        retreat=actual('retreat_final_floor_for_recovery',request=read,route_to=lambda *a,**k:[],
            actor_within=lambda prefix,state,distance:state['area']==19,
            ranged_actor_can_interrupt_rest=lambda *a:False,cast_phase_door=phase)
        result=retreat('/api/games/test',player)
        self.assertEqual((result['area'],result['mana'],len(calls)),(19,17,3))

    def test_level19_stair_arrival_walks_to_cover_before_spending_mana(self):
        player=dict(area=20,x=0,y=0,health=36,maximumHealth=36,mana=9,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        arrival=dict(player,area=19,x=14,y=35)
        cover=dict(arrival,x=15,y=36)
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            self.assertEqual(body,dict(action=9))
            return arrival
        def walk(prefix,state,*,steps):
            self.assertEqual(steps,1)
            self.assertEqual(state,arrival)
            return cover
        retreat=actual('retreat_final_floor_for_recovery',request=read,route_to=lambda *a,**k:[],
            actor_within=lambda prefix,state,distance:state==arrival and distance>=4,
            ranged_actor_can_interrupt_rest=lambda *a:False,walk_to_final_floor_safe_recovery=walk,
            cast_phase_door=lambda *a:self.fail('Spent mana with cover one step away'),
            rest_for_mana=lambda prefix:dict(cover,mana=21))
        self.assertEqual(retreat('/api/games/test',player),dict(cover,mana=21))

    def test_final_floor_level19_recovery_prioritizes_mana_when_health_is_safe(self):
        player=dict(area=20,x=0,y=0,health=35,maximumHealth=36,mana=7,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            return dict(player,area=19)
        def mana(prefix):raise StopIteration('restored mana before one hit point')
        retreat=actual('retreat_final_floor_for_recovery',request=read,route_to=lambda *a,**k:[],
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            rest_for_mana=mana,recover_safely=lambda *a:self.fail('Spent the safe rest on one hit point'))
        with self.assertRaisesRegex(StopIteration,'restored mana before one hit point'):
            retreat('/api/games/test',player)

    def test_final_floor_level19_recovery_still_prioritizes_critical_health(self):
        player=dict(area=20,x=0,y=0,health=20,maximumHealth=36,mana=7,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            return dict(player,area=19)
        def recover(prefix,state):raise StopIteration('recover health first')
        retreat=actual('retreat_final_floor_for_recovery',request=read,route_to=lambda *a,**k:[],
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            rest_for_mana=lambda *a:self.fail('Ignored low health'),recover_safely=recover)
        with self.assertRaisesRegex(StopIteration,'recover health first'):retreat('/api/games/test',player)

    def test_final_floor_retreat_stops_restoring_once_engagement_resources_are_met(self):
        player=dict(area=20,x=0,y=0,health=26,maximumHealth=36,mana=21,maximumMana=21,
                    deathReason=None,spells=[dict(index=4,canCast=True,manaCost=1)])
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):return dict(scene=dict(width=1,height=1,cells=[dict(terrain=18)]))
            self.assertEqual(body,dict(action=9));return dict(player,area=19)
        calls=[]
        def phase(prefix):
            calls.append('phase')
            if len(calls)>1:self.fail('Kept casting after recovery threshold was met')
            return dict(player,area=19,health=36,mana=19)
        retreat=actual('retreat_final_floor_for_recovery',request=read,route_to=lambda *a,**k:[],
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:False,
            cast_phase_door=phase,recover_safely=lambda *a:self.fail('Unexpected rest'))
        result=retreat('/api/games/test',player)
        self.assertEqual((result['area'],result['health'],result['mana'],calls),(19,36,19,['phase']))

    def test_final_floor_stair_retreat_recovers_on_the_previous_floor(self):
        player=dict(area=20,x=0,y=0,health=14,maximumHealth=36,mana=0,maximumMana=21,deathReason=None,
                    spells=[dict(index=4,canCast=True,manaCost=1)])
        moves=[];phases=[];rests=[]
        def read(path,body=None,**kwargs):
            if path.endswith('/scene'):
                return dict(scene=dict(width=3,height=1,cells=[dict(terrain=1),dict(terrain=1),dict(terrain=18)]))
            self.assertTrue(kwargs['withdrawal']);moves.append(body['action'])
            if body['action']==9:player.update(area=19,health=30,mana=6)
            else:player['x']+=1
            return dict(player)
        def route(prefix,targets,*args,**kwargs):
            self.assertEqual(targets,{(2,0)});self.assertTrue(kwargs['allow_doors']);self.assertTrue(kwargs['allow_events'])
            return [3]*(2-player['x'])
        def phase(prefix):
            phases.append(1);player['mana']-=1;return dict(player)
        def recover(prefix,state):
            self.assertEqual(state['area'],19);rests.append(1)
            return dict(state,health=36,mana=21)
        retreat=actual('retreat_final_floor_for_recovery',request=read,route_to=route,
            actor_within=lambda *a:len(phases)<2,ranged_actor_can_interrupt_rest=lambda *a:False,
            cast_phase_door=phase,recover_safely=recover,rest_for_mana=lambda prefix:recover(prefix,dict(player,area=19)))
        result=retreat('/api/games/test',dict(player))
        self.assertEqual(moves,[3,3,9]);self.assertEqual((len(phases),len(rests)),(2,1))
        self.assertEqual((result['area'],result['health'],result['mana']),(19,36,21))

    def test_low_mana_final_floor_threat_retreats_before_optional_bolts(self):
        for mana,ranged,expected in ((0,True,'escaped'),(5,True,'escaped'),(6,True,'bolt'),(5,False,'bolt')):
            with self.subTest(mana=mana,ranged=ranged):
                player=dict(area=20,x=8,y=37,health=36,maximumHealth=36,mana=mana,maximumMana=21,spells=[],bag=[])
                def read(path):
                    if path.endswith('/scene'):return dict(scene=dict(objects=[]))
                    return dict(state=dict(records={}) if path.startswith('/__dev/') else player)
                move=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
                    has_timed_effect=lambda *a:False,has_player_shield=lambda *a:False,
                    visible_bolt_target=lambda *a,species_filter,**kw:(8,39) if species_filter==16 else None,
                    ranged_actor_can_interrupt_rest=lambda *a:ranged,retreat_final_floor_for_recovery=lambda *a:'escaped',
                    creature_definitions=b'',graphics=b'',can_cast_training_bolt=lambda *a:True,
                    cast_training_bolt=lambda *a:'bolt')
                self.assertEqual(move('/api/games/test/move',dict(action=3),training_target_positions={(8,40)}),expected)

    def test_blocked_actor_approach_propagates_final_floor_recovery_to_campaign(self):
        initial=dict(area=20,x=13,y=28,clock=1,health=36,maximumHealth=36,
                     mana=21,maximumMana=21,spells=[],deathReason=None,story=None,message='')
        for steps,destination,expected in (([3],19,'continued'),([],19,'continued'),
                                            ([3],18,'rejected'),([],18,'rejected')):
            with self.subTest(approach=steps,destination=destination):
                player=dict(initial)
                view=dict(objects=[dict(position=dict(x=15,y=28),state=[1,0])])
                def read(path,body=None,**kwargs):
                    if path.endswith('/scene'):return dict(scene=view)
                    if body is not None:player.update(area=destination,health=36,mana=21)
                    return dict(player) if body is not None else dict(state=dict(player))
                fight=actual('fight_route_blocker',request=read,route_to=lambda *a,**kw:[3,3],
                    route_prefix_to_actor=lambda *a:(steps,(15,28)),
                    should_cast_campaign_phase_door=lambda *a:False,actor_within=lambda *a:False)
                approach=actual('approach_target',request=read,route_to=lambda *a,**kw:None,
                    search_secret_route=lambda *a,**kw:False,fight_route_blocker=fight)
                def collect(prefix,state,level):
                    self.assertIsNone(approach(prefix,(15,28),64,64,level))
                    return dict(player)
                finish=actual('finish_public_part_one',request=read,actor_within=lambda *a:False,
                    collect_floor_healing=collect,continue_public_campaign_from_floor=lambda *a:'continued')
                if expected=='rejected':
                    with self.assertRaisesRegex(AssertionError,'(Actor approach|Player bump) left the floor'):
                        finish('/api/games/test',initial)
                else:self.assertEqual(finish('/api/games/test',initial),expected)

    def test_final_floor_recovery_transition_resumes_campaign(self):
        initial=dict(area=20,x=0,y=0,health=36,maximumHealth=36,mana=21,maximumMana=21,deathReason=None)
        recovered=dict(initial,area=19)
        finish=actual('finish_public_part_one',actor_within=lambda *a:False,
            collect_floor_healing=lambda *a:recovered,request=lambda *a:dict(state=recovered),
            continue_public_campaign_from_floor=lambda prefix,state:'continued' if state==recovered else self.fail())
        self.assertEqual(finish('/api/games/test',initial),'continued')

    def test_adjacent_ogre_and_hrungnir_escape_before_the_observed_lethal_bolt(self):
        for health,distance,boss,ranged,expected in ((26,1,True,True,'phase'),(27,1,True,True,'phase'),
                (28,1,True,True,'bolt'),(26,2,True,True,'bolt'),
                (26,1,False,True,'phase'),(26,1,False,False,'bolt'),
                (26,1,False,True,'withdraw')):
            with self.subTest(health=health,distance=distance,boss=boss):
                player=dict(area=20,x=8,y=37,health=health,maximumHealth=36,mana=17,
                    message='The Cold Bolt hit the Huge Ogre!\r\nThe Huge Ogre hits you!',
                    spells=[dict(index=4,canCast=True,manaCost=1)],bag=[])
                view=dict(objects=[dict(state=[1,0],position=dict(x=8,y=37+distance))])
                def read(path):
                    if path.endswith('/scene'):return dict(scene=view)
                    return dict(state=dict(records={'1':'0010'}) if path.startswith('/__dev/') else player)
                def visible(*args,species_filter,**kwargs):
                    return (8,40) if species_filter==74 and boss else (8,37+distance) if species_filter==16 else None
                move=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
                    has_timed_effect=lambda *a:False,has_player_shield=lambda *a:False,
                    uncured_adjacent_poisoner=lambda *a:False,melee_immune_target=lambda *a:False,
                    visible_bolt_target=visible,creature_definitions=b'',graphics=b'',
                    can_cast_training_bolt=lambda *a:True,cast_training_bolt=lambda *a:'bolt',
                    cast_phase_door=lambda *a:'phase',escape_with_phase_scroll=lambda *a:None,
                    ranged_actor_can_interrupt_rest=lambda *a:ranged,
                    withdraw_for_recovery=lambda *a:'withdraw' if expected=='withdraw' else None)
                with contextlib.redirect_stdout(io.StringIO()):
                    self.assertEqual(move('/api/games/test/move',dict(action=3),
                        training_target_positions={(8,40)}),expected)

    def test_recorded_wolf_between_player_and_hrungnir_prompts_escape(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'area20-wolf-boss-crowd.json.gz','rt') as f:
            fixture=json.load(f)
        player,view,dev=fixture['state'],fixture['scene'],fixture['dev']
        def read(path):
            if path.endswith('/scene'):return dict(scene=view)
            return dict(state=dev if path.startswith('/__dev/') else player)
        def visible(*args,species_filter=None,**kwargs):
            return (8,37) if species_filter is None else None
        move=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
            has_timed_effect=lambda *a:False,has_player_shield=lambda *a:True,
            uncured_adjacent_poisoner=lambda *a:False,melee_immune_target=lambda *a:False,
            visible_bolt_target=visible,creature_definitions=b'',graphics=b'',
            can_cast_training_bolt=lambda *a:True,cast_training_bolt=lambda *a:'bolt',
            cast_phase_door=lambda *a:'phase',ranged_actor_can_interrupt_rest=lambda *a:True)
        self.assertEqual(move('/api/games/test/move',dict(action=5)),'phase')
        view['objects']=[obj for obj in view['objects'] if obj['position']!=dict(x=8,y=39)]
        self.assertEqual(move('/api/games/test/move',dict(action=5)),'bolt')

    def test_boulder_hit_prompts_escape_before_another_bolt(self):
        prefix='/api/games/test'
        player=dict(area=20,x=0,y=0,health=14,maximumHealth=39,mana=8,spells=[],
                    message='The Cold Bolt hit Hrungnir!\r\nHrungnir throws a boulder at you and hits!')
        def read(path):
            if path==prefix:return {'state':player}
            if path.endswith('/scene'):return {'scene':{}}
            return {'state':{'records':{}}}
        move=actual('request',http_request=read,reset_church_visit_session=lambda *args:None,
                    has_timed_effect=lambda *args:False,has_player_shield=lambda *args:False,
                    visible_bolt_target=lambda *args,**kwargs:(46,47),creature_definitions=b'',graphics=b'',
                    escape_with_phase_scroll=lambda *args:'escaped')
        self.assertEqual(move(prefix+'/move',{'action':3}),'escaped')

    def test_offscreen_boulder_hit_prompts_escape_before_moving(self):
        prefix='/api/games/test'
        player=dict(area=20,x=24,y=17,health=18,maximumHealth=36,mana=6,
                    spells=[dict(index=4,canCast=True,manaCost=1)],
                    message='Hrungnir throws a boulder at you and hits!')
        def read(path,body=None,**kwargs):
            if body is not None:self.fail('Moved after an off-screen boulder hit')
            if path==prefix:return {'state':player}
            if path.endswith('/scene'):return {'scene':{'objects':[]}}
            return {'state':{'records':{},'data':''}}
        move=actual('request',http_request=read,reset_church_visit_session=lambda *args:None,
                    has_timed_effect=lambda *args:False,has_player_shield=lambda *args:False,
                    uncured_adjacent_poisoner=lambda *args:False,melee_immune_target=lambda *args:False,
                    visible_bolt_target=lambda *args,**kwargs:None,creature_definitions=b'',graphics=b'',
                    can_cast_training_bolt=lambda *args:False,
                    native_depth=lambda *args:self.fail('Continued toward the off-screen attacker'),
                    escape_with_phase_scroll=lambda *args:None,cast_phase_door=lambda *args:'escaped')
        self.assertEqual(move(prefix+'/move',{'action':3}),'escaped')

    def test_escape_before_transferring_a_poison_cure_beside_an_attacker(self):
        prefix='/api/games/test'
        player=dict(bag=[{'handle':7}],mana=1,spells=[dict(index=4,canCast=True,manaCost=1)])
        def read(path):
            return {'state':player if path==prefix else {'records':{'7':'01'}}}
        move=actual('request',http_request=read,reset_church_visit_session=lambda *args:None,
                    has_timed_effect=lambda *args:True,is_cure_poison_item=lambda raw:True,
                    actor_within=lambda prefix,player,radius:radius==1,cast_phase_door=lambda prefix:'escaped',
                    use_item_and_compare=lambda *args:self.fail('Transferred cure beside attacker'))
        self.assertEqual(move(prefix+'/move',{'action':5}),'escaped')

    def test_blocker_attack_targets_the_route_when_two_creatures_are_adjacent(self):
        state=dict(area=20,x=9,y=38,clock=1,health=18,maximumHealth=27,mana=9,spells=[],story=None,deathReason=None)
        scene={'objects':[{'position':{'x':x,'y':y},'state':[1,0]} for x,y in ((8,38),(9,39))]}
        commands=[]
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':state}
            commands.append(body['action'])
            return dict(state,message='hit')
        fight=actual('fight_route_blocker',request=request,route_to=lambda *a,**kw:[5],
                     route_prefix_to_actor=lambda *a:([],(9,39)),actor_within=lambda *a:True,
                     should_cast_campaign_phase_door=lambda *a:False)
        self.assertTrue(fight('/api/games/test',(8,42),64,64,20))
        self.assertEqual(commands,[5])

    def test_clear_adjacent_actors_returns_after_attack_is_replaced_by_teleport(self):
        state={'area':15,'x':2,'y':3,'deathReason':None}
        scene={'objects':[{'position':{'x':1,'y':3},'state':[1,0]}]}
        commands=[]
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':dict(state)}
            commands.append(body['action'])
            return dict(state,x=10,y=10)
        clear=actual('clear_adjacent_actors',request=request,adjacent_actor_action=lambda *_:7)
        self.assertFalse(clear('/api/games/rehearsal',15))
        self.assertEqual(commands,[7])

    def test_level17_interrupted_retreat_rest_clears_lone_kobold_once(self):
        # area20-potion-29879c9f POST 1833. Walking west brings the Kobold to the Bandit fight.
        player=dict(area=17,x=29,y=46,health=33,maximumHealth=36,mana=0,maximumMana=21,
                    deathReason=None,story=None,clock=8870176)
        calls=[]
        def rest(prefix):
            calls.append('rest')
            player.update(clock=player['clock']+150,message='You are interrupted!')
            return dict(player)
        def read(path,body=None,**kwargs):
            if body:
                self.assertEqual(body,dict(action=3))
                calls.append('attack')
                if calls.count('attack')==2:actors.clear()
                return dict(player)
            objects=[dict(position=dict(x=x,y=y),state=[1,0]) for (x,y),*_ in actors]
            return dict(state=dict(player),scene=dict(objects=objects))
        def route(*a,**kw):raise StopIteration('resume')
        approach=actual('approach_target',request=read,
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            training_actor_state=lambda *a:(None,None,True),eligible_training_actor_profiles=lambda *a:actors,
            early_isolated_adjacent_action=rules.early_isolated_adjacent_action,
            rest_for_mana=rest,route_to=route)
        kobold=((30,46),5,5,7,False)
        for actors,expected in [([kobold],['rest','attack','attack','rest']),([kobold,((27,46),25,25,1,True)],['rest']),
                                ([((30,46),25,25,1,True)],['rest'])]:
            calls.clear()
            with self.assertRaisesRegex(StopIteration,'resume'):
                approach('/game',(31,15),64,64,17,planned_retreat=True)
            self.assertEqual(calls,expected)

    def test_level17_secret_retreat_rechecks_mana_at_first_clear_tile(self):
        # area20-cover-bcb71cb9 POSTs 939–943. Bandit at (18,57) falls out of range.
        view=dict(cells=[dict(terrain=25)],objects=[])
        def read(path,body=None,**kwargs):
            if body is None:return dict(state=dict(player),scene=view)
            steps.append(body['action'])
            dx,dy=DIRECTIONS[body['action']-1]
            player['x']+=dx
            player['y']+=dy
            return dict(player)
        search=actual('search_secret_route',request=read,directions=DIRECTIONS,
            route_to=lambda *a,**kw:[4,3,3,2,2],choose_secret_route=lambda _: (10,5,(0,0),(30,55)),
            secret_door_search_positions=lambda *a:[(30,55)],actor_within=lambda *a:False,
            ranged_actor_can_interrupt_rest=lambda prefix,state:state['x']-18<=10,
            clear_adjacent_actors=lambda *a,**kw:False,adjacent_actor_action=lambda *a:1)
        for rests,expected in [(set(),[4,3,3,2]),({(29,56)},[4,3,3,2,2]),(None,[4,3,3,2,2])]:
            player=dict(area=17,x=25,y=56,mana=1,maximumMana=21,deathReason=None)
            steps=[]
            self.assertTrue(search('/game',(31,15),64,64,17,set(),view,retreat_rests=rests))
            self.assertEqual(steps,expected)

    def test_secret_door_approach_replans_after_first_step_relocates_player(self):
        state={'area':15,'x':0,'y':0,'deathReason':None}
        scene={'cells':[{'terrain':25}],'objects':[]}
        commands=[]
        def request(path,body=None,**kwargs):
            if body is None:return {'state':dict(state)}
            commands.append(body['action'])
            return dict(state,x=5,y=4)
        search=actual('search_secret_route',request=request,directions=DIRECTIONS,
                      route_to=lambda *args,**kwargs:[3,3],
                      choose_secret_route=lambda candidates:(4,2,(0,0),(2,0)),
                      secret_door_search_positions=lambda *args:[(2,0)])
        self.assertTrue(search('/api/games/rehearsal',(3,0),8,8,15,set(),scene))
        self.assertEqual(commands,[3])

    def test_resume_reports_game_id_before_area2_entry_can_stop(self):
        startup = SOURCE.split("continue_game_id=os.environ.get('COTW_CONTINUE_GAME_ID')", 1)[1]
        self.assertLess(startup.index("print('PUBLIC_GAME_ID '+prefix"), startup.index('enter_area3_from_area2(prefix,state)'))

    def test_route_uses_actual_scene_dimensions_when_omitted(self):
        for width,height,origin,target in ((64,64,(45,24),(57,41)),(24,24,(0,0),(23,23))):
            with self.subTest(width=width,height=height):
                current={'width':width,'height':height,'objects':[],
                         'cells':[{'terrain':1,'flags':0,'objectIndex':0} for _ in range(width*height)]}
                before=copy.deepcopy(current)
                request=lambda path:{'scene':current} if path.endswith('/scene') else {'state':{'area':19,'x':origin[0],'y':origin[1]}}
                route=actual('route_to',request=request,deque=deque,directions=DIRECTIONS,
                             graphics=graphics(),is_recovery_town=is_recovery_town)
                path=route('/api/games/same',target)
                self.assertIsNotNone(path)
                self.assertEqual(len(path),max(abs(target[0]-origin[0]),abs(target[1]-origin[1])))
                point=origin
                for action in path:
                    dx,dy=DIRECTIONS[action-1];point=(point[0]+dx,point[1]+dy)
                self.assertEqual(point,target)
                self.assertEqual(route('/api/games/same',target,width,height),path)
                self.assertEqual(current,before)

    def test_services_come_from_current_native_records_not_old_town_coordinates(self):
        result=town_service_events(scene(),graphics())
        self.assertEqual(result,{'church':[(13,15)],'bank':[(17,19)],'merchants':[(5,(6,8)),(6,(2,4)),(7,(9,10))]})
        changed=scene();changed['objects'][0]['position']={'x':25,'y':26}
        changed['cells'][26*31+25]={'terrain':1,'flags':1,'objectIndex':1}
        self.assertIn((6,(25,26)),town_service_events(changed,graphics())['merchants'])
        self.assertNotIn((22,10),result['church']+result['bank'])

    def test_actor_trap_missing_event_flag_and_stale_cell_are_not_services(self):
        for defect in ('actor','trap12','flag','index'):
            with self.subTest(defect=defect):
                current=scene();church=current['objects'][3];cell=current['cells'][15*31+13]
                if defect=='actor':church['state'][0]=1
                if defect=='trap12':cell['terrain']=2;church['state'][4]=12
                if defect=='flag':cell['flags']=0
                if defect=='index':cell['objectIndex']=99
                self.assertEqual(town_service_events(current,graphics())['church'],[])
        self.assertEqual(town_service_events(scene(),graphics())['church'],[(13,15)])

    def test_town7_route_avoids_non_target_bank_event(self):
        current={'width':3,'height':2,'cells':[{'terrain':1,'flags':0,'objectIndex':0} for _ in range(6)],
                 'objects':[{'index':1,'position':{'x':1,'y':0},'state':[0,0,0,0,0,8,0,0]}]}
        current['cells'][1]={'terrain':1,'flags':1,'objectIndex':1}
        def request(path):return {'scene':current} if path.endswith('/scene') else {'state':{'area':7,'x':0,'y':0}}
        route=actual('route_to',request=request,deque=deque,directions=DIRECTIONS,graphics=graphics(),is_recovery_town=is_recovery_town)
        path=route('/api/games/same',(2,0),3,2,allow_events=True);point=(0,0)
        for action in path:
            dx,dy=DIRECTIONS[action-1];point=(point[0]+dx,point[1]+dy);self.assertNotEqual(point,(1,0))
        self.assertEqual(point,(2,0))

    def test_pending_bank_and_church_close_before_rest_without_movement(self):
        for modal in ('question','receipt','church'):
            with self.subTest(modal=modal):
                state={'area':7,'health':20,'maximumHealth':20,'mana':2,'maximumMana':2,'deathReason':None,
                       'bankDeposit':None,'church':None,'merchant':None};calls=[]
                if modal=='church':state['church']={'selectingRemoveCurseTarget':True}
                else:state['bankDeposit']={'deposited':modal=='receipt'}
                def request(path,body):
                    calls.append((path,body))
                    if '/bank/' in path:state['bankDeposit']=None
                    elif path.endswith('/target'):state['church']['selectingRemoveCurseTarget']=False
                    elif path.endswith('/church/close'):state['church']=None
                    else:self.fail('Pending modal caused an ordinary move before closure.')
                    return dict(state)
                close=actual('close_recovery_modals',request=request)
                rest=actual('rest_in_town',request=request,close_recovery_modals=close,is_recovery_town=is_recovery_town)
                with contextlib.redirect_stdout(io.StringIO()):rest('/api/games/same',state)
                expected=['/church/service/target','/church/close'] if modal=='church' else ['/bank/close' if modal=='receipt' else '/bank/resolve']
                self.assertEqual([path.removeprefix('/api/games/same') for path,_ in calls],expected)
                if modal=='question':self.assertEqual(calls[0][1],{'proceed':False})

    def test_unexpected_open_modal_stops_event_walk_before_another_move(self):
        state={'area':7,'merchant':None,'church':None,'bankDeposit':{'deposited':False}}
        def request(path,body=None):self.assertIsNone(body);return {'state':state}
        walk=actual('walk_to_public_event',request=request)
        self.assertIs(walk('/api/games/same',(22,10)),state)

    def test_event_walk_stops_immediately_if_one_move_opens_unexpected_bank(self):
        state={'area':7,'x':0,'y':0,'health':20,'maximumHealth':20,'deathReason':None,'merchant':None,'church':None,'bankDeposit':None};moves=[]
        current={'width':4,'height':4,'cells':[{'terrain':1,'flags':0,'objectIndex':0} for _ in range(16)],'objects':[]}
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':current}
            if body is not None:self.assertEqual(kwargs,dict(allow_close_combat=True,auto_phase_door=False))
            if body is not None:moves.append(body['action']);state.update(x=1,bankDeposit={'deposited':False});return dict(state)
            return {'state':dict(state)}
        walk=actual('walk_to_public_event',request=request,directions=DIRECTIONS,graphics=graphics(),route_to=lambda *args,**kwargs:[3])
        result=walk('/api/games/same',(2,2),planned_retreat=True);self.assertEqual(moves,[3]);self.assertIsNotNone(result['bankDeposit'])

    def test_ranged_escape_still_returns_to_town_after_one_hit_point_recovers(self):
        state=dict(area=9,level=2,health=9,maximumHealth=17,deathReason=None,spells=[])
        visited=[]
        def retreat(prefix,player):
            visited.append(player)
            return dict(player,area=7,mana=8,wallet=30)
        train=actual('train_current_floor',request=lambda path:({'scene':{'objects':[]}} if path.endswith('/scene') else {'state':state}),
                     http_request=lambda path:{'state':{'data':''}},native_depth=lambda *args:3,os=__import__('os'),
                     campaign_training_target=lambda *args,**kw:3,minimum_level=1,has_player_shield=lambda dev:False,
                     should_cast_campaign_shield=lambda *args:False,campaign_poison_requires_town=lambda *args:False,
                     hunt_until_level=lambda *args:(state,6,True),retreat_to_town=retreat,
                     is_recovery_town=is_recovery_town,json=json)
        with self.assertRaises(SystemExit):train('/api/games/test',9,3)
        self.assertEqual(visited,[state])

    def test_area_two_return_walks_saved_connectors_until_town_entry(self):
        from types import SimpleNamespace
        state=dict(area=2,deathReason=None)
        town=dict(area=1,deathReason=None)
        visited=[]
        def walk(prefix,target,planned_retreat):
            self.assertTrue(planned_retreat)
            visited.append(target)
            return state if len(visited)==1 else town
        opener=SimpleNamespace(urlopen=lambda url:io.BytesIO(b'save'))
        back=actual('return_to_town_from_area2',BASE='',urllib=SimpleNamespace(request=opener),
                    town_return_connectors=lambda save:[(12,11),(24,39)],request=lambda path:{'state':state},
                    walk_to_public_event=walk)
        self.assertIs(back('/api/games/test'),town)
        self.assertEqual(visited,[(12,11),(24,39)])

    def test_retreat_from_connector_steps_off_without_casting_phase_door(self):
        state=dict(area=9,x=0,y=0,health=5,maximumHealth=17,deathReason=None)
        scene=dict(width=2,height=1,cells=[{'terrain':2},{'terrain':1}],objects=[])
        def request(path,body=None,**options):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':state}
            self.assertFalse(options['auto_phase_door'])
            self.assertTrue(options['replan_after_rest'])
            self.assertEqual(body,{'action':3})
            return dict(state,area=8)
        walk=actual('walk_to_public_event',request=request,directions=DIRECTIONS,graphics=graphics())
        self.assertEqual(walk('/api/games/test',(0,0),planned_retreat=True)['area'],8)

    def test_road_exit_with_only_a_wounded_blocker(self):
        state=dict(area=2,x=0,y=0,health=3,maximumHealth=11,deathReason=None)
        actor=dict(position=dict(x=1,y=0),state=[1,0])
        scene=dict(width=2,height=1,cells=[{'terrain':2},{'terrain':1}],objects=[actor])
        attacks=[]
        def request(path,body=None,**opts):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':state}
            attacks.append(body['action'])
            self.assertTrue(opts['allow_close_combat'])
            return dict(state,deathReason='terminal')
        for hp in (2,1):
            walk=actual('walk_to_public_event',request=request,directions=DIRECTIONS,graphics=graphics(),
                        training_actor_profiles=lambda *args:[((1,0),hp,7,8,False)])
            walk('/api/games/test',(0,0),planned_retreat=True)
            self.assertEqual(attacks,[3] if hp==1 else [])

    def test_occupied_road_exit_uses_affordable_phase_door_once_before_replanning(self):
        for mana in (1,5):
            with self.subTest(mana=mana):
                state=dict(area=2,x=0,y=0,health=4,maximumHealth=11,deathReason=None,
                           mana=mana,spells=[dict(index=4,canCast=True,manaCost=2)])
                view=dict(width=2,height=1,cells=[dict(terrain=2),dict(terrain=1)],
                          objects=[dict(position=dict(x=1,y=0),state=[1,0])])
                casts=[]
                def cast(prefix):
                    casts.append(prefix)
                    return dict(state)  # A repeated landing must not loop or spend more mana.
                walk=actual('walk_to_public_event',
                    request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=state),
                    directions=DIRECTIONS,graphics=graphics(),
                    training_actor_profiles=lambda *args:[((1,0),7,7,8,False)],cast_phase_door=cast)
                self.assertIsNone(walk('/api/games/test',(0,0),planned_retreat=True))
                self.assertEqual(casts,['/api/games/test'] if mana==5 else [])

    def test_event_walk_uses_carried_levitation_before_lethal_pit(self):
        state={'area':8,'x':0,'y':0,'health':3,'maximumHealth':11,'deathReason':None,
               'bag':[{'name':'Potion of Levitation','handle':48}]}
        terrain=graphics()
        terrain[0x10f+8]=11
        scene={'width':4,'height':1,'cells':[{'terrain':1,'objectIndex':0} for _ in range(4)],
               'objects':[{'index':1,'position':{'x':1,'y':0},'state':[0,0,0,0,129,0,0,0]}]}
        scene['cells'][1]={'terrain':2,'objectIndex':1}
        calls=[]
        def request(path,body=None,**kwargs):
            if path.endswith('/scene'):return {'scene':scene}
            if body is None:return {'state':dict(state)}
            calls.append(body['action'])
            state.update(area=7)
            return dict(state)
        def use(prefix,handle):
            calls.append(('use',handle))
            state['bag']=[]
            return dict(state)
        snapshot={'data':bytes(65536).hex(),'records':{'48':'0101'}}
        walk=actual('walk_to_public_event',request=request,directions=DIRECTIONS,graphics=terrain,
                    route_to=lambda *args,**kwargs:[3],struct=struct,
                    http_request=lambda _:dict(state=snapshot),use_original_item_and_compare=use,
                    actor_within=lambda *args:True)
        self.assertEqual(walk('/api/games/rehearsal',(3,0))['area'],7)
        self.assertEqual(calls,[('use',48),3])

    def test_arrival_at_town7_stops_before_any_old_town_transition_or_game_action(self):
        state={'area':7,'x':22,'y':10,'deathReason':None}
        def forbidden(*args,**kwargs):self.fail('Already arrived Town7 must not attempt an action or old-town activation.')
        retreat=actual('retreat_to_town',is_recovery_town=is_recovery_town,request=forbidden)
        with contextlib.redirect_stdout(io.StringIO()) as output:self.assertIs(retreat('/api/games/same',state),state)
        self.assertIn('PUBLIC_RECOVERY_TOWN_ARRIVAL 7',output.getvalue())
        self.assertNotIn('unknown activation',output.getvalue())

    def test_town7_rest_reuses_existing_rest_inputs(self):
        state={'area':7,'health':10,'maximumHealth':20,'mana':0,'maximumMana':2,'deathReason':None}
        actions=[]
        def request(path,body):
            actions.append(body['action']);state['health']=20 if body['action']==59 else state['health'];state['mana']=2 if body['action']==80 else state['mana'];return dict(state)
        rest=actual('rest_in_town',is_recovery_town=is_recovery_town,request=request,close_recovery_modals=lambda prefix,current:current)
        with contextlib.redirect_stdout(io.StringIO()):result=rest('/api/games/same',state)
        self.assertEqual(actions,[59,80]);self.assertEqual((result['health'],result['mana']),(20,2))

    def test_town7_church_uses_actual_event_and_existing_service_endpoints(self):
        state={'area':7,'health':20,'mana':2,'deathReason':None,'wallet':30,'bank':2000,'church':None};calls=[]
        def request(path,body=None):
            calls.append((path,body))
            if path.endswith('/scene'):return {'scene':scene()}
            if path.endswith('/church/close'):state['church']=None
            return dict(state)
        def walk(prefix,target):
            self.assertEqual(target,(13,15));state['church']={'services':[{'id':0xd1,'price':1800,'enabled':True}]};return dict(state)
        church=actual('use_town_poison_service',is_recovery_town=is_recovery_town,town_service_events=town_service_events,graphics=graphics(),close_recovery_modals=lambda prefix,current:current,
            request=request,http_request=lambda path:{'state':{}},has_timed_effect=lambda *args:True,walk_to_public_event=walk,campaign_church_service=campaign_church_service,finish_church_service_animation=lambda prefix,current:current)
        church('/api/games/same',state)
        self.assertIn(('/api/games/same/church/service',{'id':0xd1}),calls)
        self.assertIn(('/api/games/same/church/close',{}),calls)

    def test_original_church_visit_prefix_service_exit_and_session_lifetime(self):
        calls=[];proofs=[];stage=['before'];prefix='/api/games/one'
        raw={'data':'original','records':{'1':'untouched'},'nextHandle':2}
        before=AnimationClockState(raw,{'start':0,'end':0,'samples':[]},'one')
        original=copy.deepcopy(before)
        def transport(path,body=None,expected=200):
            calls.append((path,body))
            if path.startswith('/__dev/'):
                samples=[] if stage[0] in ('before','entry') else [10,20]
                return {'state':AnimationClockState(dict(raw),{'start':0,'end':len(samples),'samples':samples},'one')}
            if path==prefix:return {'state':{'church':None,'message':'Known BEFORE line'}}
            if path.endswith('/move'):stage[0]='entry';return {'church':{},'message':'','deathReason':None}
            if path.endswith('/church/service'):
                stage[0]='service';return {'church':{},'casting':{'phase':'animation','id':'paid','sequence':0},'message':''}
            if path.endswith('/spells/frame'):
                stage[0]='finished';return {'church':{},'casting':None,'message':'Healed','deathReason':None}
            if path.endswith('/church/close'):
                stage[0]='closed';return {'church':None,'casting':None,'message':'A guard hits you!','deathReason':'guard'}
            if path=='/api/games/two':return {'state':{'church':None}}
            self.fail(path)
        def compare(operation,inputs,state,expected_state,expected_messages):
            self.assertEqual(operation,'church-visit');self.assertEqual(state,original)
            self.assertEqual(state.animation_clock_samples_to(expected_state),[] if stage[0]=='entry' else [10,20])
            proofs.append((copy.deepcopy(inputs),list(expected_messages)))
            return {'status':'native-managed-public-match','randomDraws':2}
        class Clock:
            @staticmethod
            def sleep(value):self.assertEqual(value,1/60)
        namespace=dict(church_visits={},church_visit_session=None,http_request=transport,request=transport,AnimationClockState=AnimationClockState,
                       compare_public_step=compare,death_comparisons=[],time=Clock)
        for name in ('reset_church_visit_session','compare_church_visit','begin_church_visit','church_visit','finish_church_service_animation'):
            exec(compile(ast.Module(body=[FUNCTIONS[name]],type_ignores=[]),'<actual-church-client>','exec'),namespace)
        visit=namespace['church_visit']
        request=actual('request',**{**namespace,'last_stair_comparison':None})
        namespace['request']=request
        with contextlib.redirect_stdout(io.StringIO()):
            visit(prefix,action=5);stored=namespace['church_visits'][prefix]
            self.assertEqual(stored['beforeMessage'],'Known BEFORE line')
            request(prefix+'/church/service',{'id':0xcc});result=request(prefix+'/church/close',{})
        self.assertEqual(proofs,[({'action':5,'services':[],'close':False,'confirmations':[]},[]),
                                ({'action':5,'services':[0xcc],'close':False,'confirmations':[]},['Healed']),
                                ({'action':5,'services':[0xcc],'close':True,'confirmations':[]},['Healed','A guard hits you!'])])
        self.assertEqual(len(namespace['death_comparisons']),1);self.assertNotIn(prefix,namespace['church_visits'])
        self.assertEqual(before,original);self.assertEqual(result['deathReason'],'guard')
        count=len(calls)
        with self.assertRaisesRegex(RuntimeError,'PREENTRY'):visit(prefix,close=True)
        self.assertEqual(len(calls),count)
        namespace['church_visits'][prefix]=stored
        request('/api/games/two')
        self.assertEqual(namespace['church_visits'],{})
        self.assertEqual(len(proofs),3)

    def test_church_confirmation_records_explicit_decisions_and_original_prompt(self):
        prefix='/api/games/one';proofs=[];calls=[]
        before=AnimationClockState({'data':'original','records':{}},{'start':0,'end':0,'samples':[]},'one')
        def transport(path,body=None):
            calls.append((path,body))
            if path.startswith('/__dev/'):return {'state':before}
            if path.endswith('/confirm'):return {'church':{'confirmation':None},'message':''}
            return {'church':{'confirmation':{'text':'Original question'}},'message':''}
        def compare(operation,inputs,state,expected_state,expected_messages):
            self.assertEqual(state,before);proofs.append((copy.deepcopy(inputs),list(expected_messages)))
            return {'status':'native-managed-public-match','randomDraws':0}
        namespace=dict(church_visits={prefix:{'before':before,'action':5,'services':[],'confirmations':[],'messages':[]}},
            church_visit_session=prefix,http_request=transport,AnimationClockState=AnimationClockState,
            compare_public_step=compare,death_comparisons=[],finish_church_service_animation=lambda prefix,result:result)
        for name in ('reset_church_visit_session','compare_church_visit','church_visit'):
            exec(compile(ast.Module(body=[FUNCTIONS[name]],type_ignores=[]),'<actual-church-client>','exec'),namespace)
        request=actual('request',**{**namespace,'last_stair_comparison':None})
        with contextlib.redirect_stdout(io.StringIO()):
            for proceed in (False,True):
                request(prefix+'/church/service',{'id':0xd4})
                request(prefix+'/church/service/confirm',{'proceed':proceed})
        self.assertEqual(proofs[-1],({'action':5,'services':[0xd4,0xd4],'close':False,'confirmations':[False,True]},
                                    ['Original question','Original question']))
        self.assertEqual([body for path,body in calls if path.endswith('/confirm')],[{'proceed':False},{'proceed':True}])

    def test_church_remove_curse_records_index_or_explicit_cancel(self):
        prefix='/api/games/one';proofs=[];calls=[]
        before=AnimationClockState({'data':'original','records':{}},{'start':0,'end':0,'samples':[]},'one')
        pending={'selectingRemoveCurseTarget':True,'removeCurseTargets':[{'handle':42},{'handle':77}]}
        def transport(path,body=None):
            calls.append((path,body))
            if path.startswith('/__dev/'):return {'state':before}
            if path==prefix:return {'state':{'church':pending}}
            return {'church':pending if path.endswith('/service') else {},'message':''}
        def compare(operation,inputs,state,expected_state,expected_messages):
            self.assertIs(state,before);proofs.append(copy.deepcopy(inputs))
            return {'status':'native-managed-public-match','randomDraws':0}
        namespace=dict(church_visits={prefix:{'before':before,'action':5,'services':[],'confirmations':[],'messages':[]}},
            church_visit_session=prefix,http_request=transport,AnimationClockState=AnimationClockState,
            compare_public_step=compare,death_comparisons=[],finish_church_service_animation=lambda prefix,result:result)
        for name in ('reset_church_visit_session','compare_church_visit','church_visit'):
            exec(compile(ast.Module(body=[FUNCTIONS[name]],type_ignores=[]),'<actual-church-client>','exec'),namespace)
        request=actual('request',**{**namespace,'last_stair_comparison':None})
        with contextlib.redirect_stdout(io.StringIO()):
            for handle in (77,None):
                request(prefix+'/church/service',{'id':0xd0})
                request(prefix+'/church/service/target',{'handle':handle})
        self.assertEqual(proofs[-1]['removeCurseSelections'],[1,None])
        self.assertEqual(proofs[-1]['services'],[0xd0,0xd0])
        count=len(calls)
        with self.assertRaisesRegex(ValueError,'eligible'):
            request(prefix+'/church/service/target',{'handle':99})
        self.assertEqual(calls[count:],[(prefix,None)])
        self.assertEqual(proofs[-1]['removeCurseSelections'],[1,None])

    def test_unexpected_public_temple_entry_message_is_compared_not_discarded(self):
        raw={'data':'original','records':{'1':'unchanged'}}
        before=AnimationClockState(raw,{'start':0,'end':0,'samples':[]},'one')
        original=copy.deepcopy(before);observed=[]
        def compare(operation,inputs,state,expected_state,expected_messages):
            observed.append(expected_messages)
            self.assertEqual(state,original)
            if expected_messages:raise AssertionError('Native/public message mismatch')
            return {'status':'native-managed-public-match','randomDraws':0}
        namespace=dict(church_visits={},church_visit_session=None,AnimationClockState=AnimationClockState,
                       http_request=lambda path:{'state':before},compare_public_step=compare,death_comparisons=[])
        for name in ('reset_church_visit_session','compare_church_visit','begin_church_visit'):
            exec(compile(ast.Module(body=[FUNCTIONS[name]],type_ignores=[]),'<actual-church-message>','exec'),namespace)
        with self.assertRaisesRegex(AssertionError,'message mismatch'):
            namespace['begin_church_visit']('/api/games/one',before,5,'Known BEFORE line',
                                            {'church':{},'message':'Unexpected public entry line'})
        self.assertEqual(observed,[['Unexpected public entry line']])
        self.assertEqual(before,original)

    def test_church_missing_observed_clock_refuses_before_entry_or_native_claim(self):
        calls=[]
        def transport(path,body=None):
            calls.append((path,body))
            return {'state':{'church':None,'message':''}}
        visit=actual('church_visit',reset_church_visit_session=lambda prefix:None,
                     http_request=transport,AnimationClockState=AnimationClockState)
        with self.assertRaisesRegex(NotImplementedError,'Native2470.*actual observed'):
            visit('/api/games/one',action=5)
        self.assertTrue(all(body is None for _,body in calls))
        compare=actual('_compare_public_step',AnimationClockState=AnimationClockState,step_comparison_diagnostic={})
        with self.assertRaisesRegex(NotImplementedError,'Native2470.*actual observed'):
            compare('church-visit',{'action':5,'services':[204],'close':False},{'data':'00'})

    def test_church_service_frames_finish_before_close_without_synthetic_clock(self):
        calls=[]
        class Clock:
            @staticmethod
            def sleep(value):calls.append(('sleep',value))
        def request(path,body):
            calls.append((path,body))
            return {'church':{},'casting':({'phase':'animation','id':'paid','sequence':1} if body['sequence']==0 else None)}
        finish=actual('finish_church_service_animation',request=request,time=Clock)
        result=finish('/api/games/same',{'church':{},'casting':{'phase':'animation','id':'paid','sequence':0}})
        self.assertIsNone(result['casting'])
        self.assertEqual(calls,[('sleep',1/60),('/api/games/same/spells/frame',{'castId':'paid','sequence':0}),('sleep',1/60),('/api/games/same/spells/frame',{'castId':'paid','sequence':1})])
        self.assertEqual(finish('/api/games/same',{'casting':None}),{'casting':None})

    def test_book_purchase_uses_only_the_sales_needed_then_reads_the_book(self):
        book=dict(handle=91,name='Spell Book: Cold Bolt',price=120)
        state=dict(wallet=90,bank=0,merchant={'stock':[book]},bag=[dict(handle=h,canSell=True,name='Wand') for h in (4,5)])
        calls=[]
        def sell(prefix,handle):
            calls.append(('sell',handle))
            state['wallet']+=40
            return state
        def request(path,body):
            calls.append((path,body))
            if path.endswith('/buy'):state['purchase']={'handle':91}
            if path.endswith('/resolve'):state['bag'].append(book);state['wallet']-=120
            return state
        buy=actual('buy_cold_bolt_book',sell_carried_item=sell,request=request,
                   use_original_item_and_compare=lambda prefix,handle:calls.append(('use',handle)) or state)
        self.assertIs(buy('/g',state,120,[4,5]),state)
        self.assertEqual([c for c in calls if c[0] in ('sell','use')],[('sell',4),('use',91)])
        self.assertEqual(state['wallet'],10)

    def test_town7_shops_use_discovered_positions_and_shared_transaction_body(self):
        state={'area':7,'wallet':30,'deathReason':None,'merchant':None};visited=[];transactions=[]
        def walk(prefix,target):visited.append(target);state['merchant']={'type':dict((point,shop) for shop,point in town_service_events(scene(),graphics())['merchants'])[target]};return dict(state)
        def trade(prefix,current):transactions.append(current['merchant']['type']);state['merchant']=None;return dict(state),[]
        shop=actual('shop_in_recovery_town',request=lambda path:{'scene':scene()},town_service_events=town_service_events,graphics=graphics(),close_recovery_modals=lambda prefix,current:current,
                    walk_to_public_event=walk,shop_at_open_campaign_merchant=trade,json=json)
        with contextlib.redirect_stdout(io.StringIO()):shop('/api/games/same',state)
        self.assertEqual(transactions,[6,5,7]);self.assertEqual(visited,[(2,4),(6,8),(9,10)])

    def test_town7_already_open_shop6_is_processed_before_any_movement(self):
        state={'area':7,'wallet':30,'deathReason':None,'merchant':{'type':6}};visited=[];transactions=[]
        def walk(prefix,target):
            self.assertIsNone(state['merchant']);visited.append(target);state['merchant']={'type':5 if target==(6,8) else 7};return dict(state)
        def trade(prefix,current):transactions.append(current['merchant']['type']);state['merchant']=None;return dict(state),[]
        shop=actual('shop_in_recovery_town',request=lambda path:{'scene':scene()},town_service_events=town_service_events,graphics=graphics(),close_recovery_modals=lambda prefix,current:current,
            walk_to_public_event=walk,shop_at_open_campaign_merchant=trade,json=json)
        with contextlib.redirect_stdout(io.StringIO()):shop('/api/games/same',state)
        self.assertEqual(transactions,[6,5,7]);self.assertEqual(visited,[(6,8),(9,10)])

    def test_resumed_undertrained20_reaches_town_services_without_entering_boss_flow(self):
        state={'area':20,'level':2,'deathReason':None};calls=[]
        def retreat(prefix,current):calls.append('retreat');return dict(current,area=7)
        def service(name):return lambda prefix,current:calls.append(name) or current
        progression=actual('progress_before_final_floor',campaign_training_target=campaign_training_target,minimum_level=1,json=json,
            training_actor_positions=lambda *args:[(4,5)],
            retreat_to_town=retreat,is_recovery_town=is_recovery_town,close_recovery_modals=service('close'),
            use_town_poison_service=service('church'),shop_for_campaign_recovery=service('shop'),rest_in_town=service('rest'))
        with contextlib.redirect_stdout(io.StringIO()) as output:self.assertIsNone(progression('/api/games/same',state))
        self.assertEqual(calls,['retreat','close','church','shop','church','rest'])
        self.assertIn('resume-cached-floor-progression-after-town-recovery',output.getvalue())

    def test_final_area_level3_meets_native_depth8_target_without_retreat(self):
        state={'area':20,'level':3,'deathReason':None}
        progression=actual('progress_before_final_floor',campaign_training_target=campaign_training_target,
            minimum_level=1,retreat_to_town=lambda *args:self.fail('Area ID must not demand level7'))
        self.assertIs(progression('/api/games/same',state),state)

    def test_level_one_with_no_safe_final_floor_targets_retreats(self):
        state={'area':20,'level':1,'deathReason':None}
        retreats=[]
        def retreat(prefix,current):
            retreats.append(current)
            return dict(current,area=19)
        progression=actual('progress_before_final_floor',campaign_training_target=campaign_training_target,
            minimum_level=1,json=json,training_actor_positions=lambda *args:[],
            retreat_to_town=retreat,is_recovery_town=is_recovery_town)
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertIsNone(progression('/api/games/same',state))
        self.assertEqual(retreats,[state])

    def test_resumed7_refuses_unrelated_story_before_recovery(self):
        state={'area':7,'story':{'id':2},'deathReason':None}
        continuation=actual('continue_public_campaign_from_floor')
        self.assertIsNone(continuation('/api/games/same',state))

    def test_resumed20_never_calls_boss_flow_below_depth_target(self):
        state={'area':20,'level':2,'deathReason':None}
        calls=[]
        continuation=actual('continue_public_campaign_from_floor',progress_before_final_floor=lambda prefix,current:calls.append('progression'),
            finish_public_part_one=lambda *args:self.fail('Under-target resumed state entered the boss flow.'))
        self.assertIsNone(continuation('/api/games/same',state));self.assertEqual(calls,['progression'])

    def test_recovery_outcome_never_trains_boss_cluster_or_invents_old_town_exit(self):
        state={'area':20,'level':2,'deathReason':None}
        progression=actual('progress_before_final_floor',campaign_training_target=campaign_training_target,minimum_level=1,json=json,
            training_actor_positions=lambda *args:[(4,5)],
            retreat_to_town=lambda prefix,current:dict(current,area=8),is_recovery_town=is_recovery_town)
        with contextlib.redirect_stdout(io.StringIO()) as output:self.assertIsNone(progression('/api/games/same',state))
        self.assertIn('town-recovery-route-unavailable',output.getvalue())

    def test_safe_cave_recovery_preserves_active_shield_above_half_mana(self):
        for area,mana,shield,health,skip in ((17,20,True,35,True),(10,11,True,35,True),
                (20,11,True,35,True),(17,10,True,35,False),(17,1,True,35,False),
                (17,20,False,35,False),(7,20,True,35,False),(17,20,True,30,False)):
            with self.subTest(area=area,mana=mana,shield=shield,health=health):
                state=dict(area=area,health=health,maximumHealth=35,mana=mana,maximumMana=21,
                           bag=[],deathReason=None,clock=1)
                active=[shield];rests=[]
                def health_rest(prefix):
                    active[0]=False
                    return dict(state,health=35,clock=2)
                def mana_rest(prefix):
                    rests.append(prefix)
                    return dict(state,health=35,mana=21,clock=3)
                recover=actual('recover_safely',http_request=lambda path:dict(state=dict(shield=active[0])),
                    has_timed_effect=lambda *a:False,has_player_shield=lambda dev:dev['shield'],
                    actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
                    rest_for_health=health_rest,rest_for_mana=mana_rest)
                result=recover('/api/games/test',state)
                self.assertEqual(len(rests),0 if skip else 1)
                self.assertEqual(result['mana'],mana if skip else 21)

    def test_bag_can_use_false_does_not_hide_property_proven_healing(self):
        raw=bytearray(22);raw[0]=1;raw[1]=2;raw[8]=0x54;raw[9]=3;raw[10]=0x11
        struct.pack_into('<HHHHH',raw,12,0x1064,0,20,8,0)
        item={'handle':100,'canUse':False};state={'area':16,'health':5,'maximumHealth':20,'mana':2,'maximumMana':2,'deathReason':None,'bag':[item]};used=[]
        def use(prefix,handle):used.append(handle);state['health']=20;return dict(state)
        recover=actual('recover_safely',http_request=lambda path:{'state':{'records':{'100':raw.hex()}}},
            has_timed_effect=lambda *args:False,actor_within=lambda *args:False,is_synchronous_healing_item=is_synchronous_healing_item,
            use_item_and_compare=use,rest_for_health=lambda *args:self.fail('Healing was ignored.'),rest_for_mana=lambda *args:self.fail('Mana is already full.'))
        self.assertEqual(recover('/api/games/same',state)['health'],20);self.assertEqual(used,[100])
        raw[16]=0xff;self.assertFalse(is_synchronous_healing_item(raw))

    def test_low_health_recovery_avoids_ranged_attackers_eight_tiles_away(self):
        state=dict(area=14,x=44,y=20,health=5,maximumHealth=18,mana=4,maximumMana=8,bag=[],deathReason=None)
        actors=[((48,12),12,12,55,False)]
        exposed=actual('ranged_actor_can_interrupt_rest',training_actor_state=lambda *args:(None,None,None),
                       eligible_training_actor_profiles=lambda *args:actors)
        recover=actual('recover_safely',http_request=lambda path:{'state':{}},has_timed_effect=lambda *args:False,
                       actor_within=lambda *args:False,ranged_actor_can_interrupt_rest=exposed,
                       rest_for_health=lambda *args:self.fail('Lethal health rest'),rest_for_mana=lambda *args:self.fail('Lethal mana rest'))
        for species in (55,1,74):
            actors[0]=((48,12),12,12,species,False)
            self.assertIs(recover('/api/games/test',state),state)
        actors[0]=((12,13),27,27,1,True)
        at_exit=dict(state,x=12,y=23)
        self.assertIs(recover('/api/games/test',at_exit),at_exit)
        self.assertFalse(exposed('/api/games/test',dict(state,x=34,y=18)))

    def test_health_lost_to_ranged_attack_ends_recovery_before_mana_rest(self):
        state=dict(area=9,health=6,maximumHealth=18,mana=3,maximumMana=8,bag=[],deathReason=None)
        recover=actual('recover_safely',http_request=lambda path:{'state':{}},
            has_timed_effect=lambda *args:False,actor_within=lambda *args:False,
            ranged_actor_can_interrupt_rest=lambda *args:False,
            rest_for_health=lambda prefix:dict(state,health=after_health),
            rest_for_mana=lambda prefix:self.fail('The attacker can still reach the player.'))
        for after_health in (4,6):
            with self.subTest(after_health=after_health):
                self.assertEqual(recover('/api/games/test',state)['health'],after_health)

    def test_final_floor_uses_held_healing_and_learned_poison_cure_before_seeking_loot(self):
        state=dict(mana=20,bag=[],useMenu=[dict(handle=22)],spells=[dict(index=12,canCast=True,manaCost=3)])
        collect=actual('collect_floor_healing',http_request=lambda path:{'state':{'records':{'22':'010a'}}},
                      has_timed_effect=lambda *args:False,can_neutralize_poison=actual('can_neutralize_poison'),
                      is_synchronous_healing_item=lambda record:record==bytes((1,10)))
        self.assertIs(collect('/api/games/test',state,20),state)

    def test_rearmed_healthy_character_uses_known_healing_before_detouring(self):
        state=dict(health=39,maximumHealth=39,mana=20,bag=[],useMenu=[dict(handle=22,name='Scroll of Phase Door',enabled=True)],
                   spells=[dict(index=12,canCast=True,manaCost=3),dict(index=0,canCast=True,manaCost=1)])
        collect=actual('collect_floor_healing',http_request=lambda path:{'state':{'records':{'22':'0206'}}},
                       has_timed_effect=lambda *args:False,can_neutralize_poison=actual('can_neutralize_poison'),
                       is_synchronous_healing_item=lambda record:False)
        self.assertIs(collect('/api/games/test',state,20),state)

    def test_training_reachability_uses_the_hunters_filtered_targets_and_clearance(self):
        scene=dict(width=8,height=8,objects=[dict(state=[1,0],position=dict(x=x,y=y))
                                           for x,y in ((2,2),(6,6))])
        calls=[]
        def route(prefix,goals,*args,**kwargs):
            calls.append(kwargs)
            return [] if (1,2) in goals else None
        reachable=actual('has_reachable_training_target',request=lambda *a:dict(scene=scene),
            training_actor_positions=lambda *a:[(2,2)],directions=DIRECTIONS,route_to=route)
        self.assertFalse(reachable('/api/games/g',{},[(6,6)],{(3,3)}))
        self.assertEqual(calls[0]['excluded_positions'],{(3,3)})
        self.assertFalse(reachable('/api/games/g',{},[]))
        self.assertTrue(reachable('/api/games/g',{}))

    def test_generic_bolt_yields_to_recovery_at_half_health(self):
        branch=next(node for node in ast.walk(FUNCTIONS['request']) if isinstance(node,ast.If)
                    and ast.unparse(node.test).startswith("body['action'] in range(1, 9) and can_cast_training_bolt"))
        source='def attack():\n'+''.join('    '+line+'\n' for line in ast.unparse(branch).splitlines())
        casts=[];player=dict(health=4,maximumHealth=39,mana=3,spells=[])
        namespace=dict(body={'action':1},player=player,rendered={},dev_state={},creature_definitions=b'',
            training_target_positions=None,graphics=b'',prefix='/api/games/test',
            can_cast_training_bolt=lambda *a:True,visible_bolt_target=lambda *a,**k:(1,2),
            cast_training_bolt=lambda *a:casts.append(a) or 'cast')
        exec(source,namespace)
        self.assertIsNone(namespace['attack']())
        player['health']=19
        self.assertIsNone(namespace['attack']())
        player['health']=20
        self.assertEqual(namespace['attack'](),'cast')
        self.assertEqual(len(casts),1)

    def test_revisited_wounded_adjacent_attacker_gets_one_emergency_escape_before_healing(self):
        from types import SimpleNamespace
        player=dict(area=19,x=9,y=30,health=15,maximumHealth=36,mana=11,
            spells=[dict(index=i,canCast=True,manaCost=1) for i in (0,4)],bag=[],useMenu=[],deathReason=None)
        view=dict(objects=[dict(state=[1,0],position=dict(x=10,y=31))])
        def read(path,body=None,expected=200):
            if path.endswith('/spells/cast'):self.fail('Revisited wounded retreat fell through to another heal beside the attacker')
            if path.endswith('/scene'):return dict(scene=view)
            return dict(state=dict(data='',records={'1':'0000'}) if path.startswith('/__dev/') else player)
        escaped=dict(player,x=14,y=29,mana=10)
        move=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
            has_timed_effect=lambda *a:False,has_player_shield=lambda *a:True,
            uncured_adjacent_poisoner=lambda *a:False,melee_immune_target=lambda *a:False,
            native_depth=lambda *a:8,creature_definitions=b'',can_cast_training_bolt=lambda *a:False,
            should_cast_campaign_shield=lambda *a:False,should_cast_campaign_heal=rules.should_cast_campaign_heal,
            should_cast_campaign_phase_door=rules.should_cast_campaign_phase_door,
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:False,
            cast_phase_door=lambda *a:escaped,
            os=SimpleNamespace(environ={'COTW_DEPTH_SCALED_TRAINING':'0'}))
        attempted={(9,30)}
        self.assertEqual(move('/api/games/test/move',dict(action=4),phase_door_positions=attempted),escaped)
        self.assertIn((9,30,'wounded'),attempted)
        with self.assertRaisesRegex(AssertionError,'fell through to another heal'):
            move('/api/games/test/move',dict(action=4),phase_door_positions=attempted)

    def test_emergency_escape_does_not_repeat_at_an_already_attempted_position(self):
        branch=next(node for node in ast.walk(FUNCTIONS['request']) if isinstance(node,ast.If)
                    and {'auto_phase_door','on_requested_stair'} <= {
                        name.id for name in ast.walk(node.test) if isinstance(name,ast.Name)}
                    and not {'leaving_up_stair','body'} & {
                        name.id for name in ast.walk(node.test) if isinstance(name,ast.Name)})
        source='def escape():\n'+''.join('    '+line+'\n' for line in ast.unparse(branch).splitlines())
        attempted=set();casts=[]
        player=dict(area=16,x=7,y=28,health=8,maximumHealth=39,mana=3,spells=[])
        namespace=dict(auto_phase_door=True,on_requested_stair=False,phase_door={},player=player,
            phase_door_positions=attempted,game_id='test',prefix='/api/games/test',
            scene={'objects':[]},dev_state={},should_cast_campaign_phase_door=lambda *a:True,
            actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:True,
            can_rest_for_health=lambda *a:False,
            cast_phase_door=lambda *a:casts.append((player['x'],player['y'])) or
                dict(player,deathReason=None))
        exec(source,namespace)
        self.assertIsNotNone(namespace['escape']())
        self.assertIsNone(namespace['escape']())
        player['x']=15
        self.assertIsNotNone(namespace['escape']())
        player['x']=7
        self.assertIsNone(namespace['escape']())
        self.assertEqual(casts,[(7,28),(15,28)])

    def test_nearby_or_ranged_enemy_prevents_bag_potion_transfer_on_every_floor(self):
        assignment=next(node for node in ast.walk(FUNCTIONS['request'])
                        if isinstance(node,ast.Assign) and any(
                            isinstance(target,ast.Name) and target.id=='available' for target in node.targets))
        code=compile(ast.Module([assignment],[]),'potion selection','exec')
        for area in (3,17,19,20):
            for adjacent,ranged in ((False,False),(True,False),(False,True)):
                with self.subTest(area=area,adjacent=adjacent,ranged=ranged):
                    namespace=dict(player={'area':area,'bag':[{'handle':2}]},ready=[{'handle':1}],
                                   prefix='/api/games/test',actor_within=lambda *args:adjacent,
                                   ranged_actor_can_interrupt_rest=lambda *args:ranged)
                    exec(code,namespace)
                    self.assertEqual(namespace['available'],[{'handle':1}] if adjacent or ranged else
                                     [{'handle':1},{'handle':2}])

    def test_retreat_uses_carried_recovery_without_seeking_floor_items(self):
        raw=bytes.fromhex('010cdc050000000054031100721000001e000c000000')
        for carried in (False,True):
            state=dict(area=16,health=15,maximumHealth=20,mana=0,maximumMana=9,
                       deathReason=None,bag=[dict(handle=100,canUse=False)] if carried else [])
            used=[]
            def use(prefix,handle):
                used.append(handle);state.update(mana=2,bag=[]);return dict(state)
            collect=actual('collect_floor_healing',http_request=lambda *a:dict(state=dict(records={'100':raw.hex()})),
                has_timed_effect=lambda *a:False,is_cure_poison_item=is_cure_poison_item,
                is_mana_restoration_item=is_mana_restoration_item,is_synchronous_healing_item=is_synchronous_healing_item,
                use_item_and_compare=use,actor_within=lambda *a:self.fail('Retreat started a floor-item search.'))
            self.assertEqual(collect('/api/games/g',state,16,seek_items=False)['mana'],2 if carried else 0)
            self.assertEqual(used,[100] if carried else [])

    def test_false_bag_flag_still_selects_mana_via_normal_use_helper(self):
        raw=bytearray.fromhex('010cdc050000000054031100721000001e000c000000')
        state={'area':16,'health':20,'maximumHealth':20,'mana':0,'maximumMana':2,'deathReason':None,'bag':[{'handle':100,'canUse':False}]};used=[]
        def use(prefix,handle):used.append(handle);state['mana']=2;state['bag']=[];return dict(state)
        collect=actual('collect_floor_healing',http_request=lambda path:{'state':{'records':{'100':raw.hex()}}},
            has_timed_effect=lambda *args:False,is_cure_poison_item=is_cure_poison_item,is_mana_restoration_item=is_mana_restoration_item,
            is_synchronous_healing_item=is_synchronous_healing_item,use_item_and_compare=use,actor_within=lambda *args:True)
        self.assertEqual(collect('/api/games/same',state,16)['mana'],2);self.assertEqual(used,[100])

    def test_town_poison_rest_is_allowed_only_when_remaining_damage_is_survivable(self):
        data=bytearray(65536);struct.pack_into('<H',data,0x504,9)
        raw=dict(data=data.hex(),records={'9':struct.pack('<7H',1,1,3,32,1,0,0).hex()})
        for area,health,allowed in ((7,4,True),(1,4,True),(11,4,False),(7,3,False)):
            with self.subTest(area=area,health=health):
                player=dict(area=area,health=health,mana=0,spells=[],bag=[])
                recover=actual('recover_poison_before_rest',has_timed_effect=rules.has_timed_effect,
                    can_outlast_poison=rules.can_outlast_poison,is_recovery_town=rules.is_recovery_town,
                    http_request=lambda *a:dict(state=player),can_neutralize_poison=lambda *a:False)
                with contextlib.redirect_stdout(io.StringIO()):result=recover('/api/games/g',raw)
                self.assertIs(result,None if allowed else player)

    def test_poison_survival_bound_includes_both_queues_and_wrapped_duration(self):
        data=bytearray(65536);struct.pack_into('<HH',data,0x504,9,10)
        records={'9':struct.pack('<7H',1,1,2,32,3,0,0).hex(),
                 '10':struct.pack('<7H',1,1,1,32,2,0,0).hex()}
        raw=dict(data=data.hex(),records=records)
        self.assertFalse(rules.can_outlast_poison(raw,8))
        self.assertTrue(rules.can_outlast_poison(raw,9))
        records['10']=struct.pack('<7H',1,1,0,32,1,0,0).hex()
        self.assertFalse(rules.can_outlast_poison(raw,32767))
        records['10']=struct.pack('<7H',1,1,1,32,65535,0,0).hex()
        self.assertFalse(rules.can_outlast_poison(raw,7))
        records['10']=struct.pack('<7H',1,1,0,11,1000,0,0).hex()
        self.assertTrue(rules.can_outlast_poison(raw,7))
        records['10']=struct.pack('<7H',2,1,1,32,1,0,0).hex()
        with self.assertRaises(ValueError):rules.can_outlast_poison(raw,9)

    def test_false_bag_flag_still_uses_carried_cure_through_normal_use_helper(self):
        raw=bytearray.fromhex('010bdc05000000005403110078100000010000000000')
        player={'area':7,'health':20,'mana':2,'spells':[],'bag':[{'handle':100,'canUse':False}]};used=[]
        recover=actual('recover_poison_before_rest',can_neutralize_poison=actual('can_neutralize_poison'),
            is_recovery_town=rules.is_recovery_town,can_outlast_poison=lambda *a:False,
            cast_neutralize_poison=lambda prefix,before:'cast',has_timed_effect=lambda *args:True,http_request=lambda path:{'state':player},
            is_cure_poison_item=is_cure_poison_item,use_item_and_compare=lambda prefix,handle:used.append(handle) or {'cured':True})
        self.assertEqual(recover('/api/games/same',{'records':{'100':raw.hex()}}),{'cured':True});self.assertEqual(used,[100])
        raw[12]=0xff;used.clear()
        with contextlib.redirect_stdout(io.StringIO()):result=recover('/api/games/same',{'records':{'100':raw.hex()}})
        self.assertIs(result,player);self.assertEqual(used,[])
        player['spells']=[dict(index=12,canCast=True,manaCost=3)]
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertIs(recover('/api/games/same',{'records':{'100':raw.hex()}}),player)
        player['mana']=3
        self.assertEqual(recover('/api/games/same',{'records':{'100':raw.hex()}}),'cast')

    def test_shop_retains_recovery_potion_despite_can_use_false(self):
        raw=bytearray.fromhex('010bdc05000000005403110078100000010000000000')
        state={'area':7,'wallet':30,'bank':0,'health':20,'maximumHealth':20,'equipment':[],
               'bag':[{'handle':100,'canUse':False,'canSell':True,'name':'Cure','price':10}], 'merchant':{'stock':[]}}
        def request(path,body=None):
            self.assertTrue(path.endswith('/merchant/close'));state['merchant']=None;return dict(state)
        shop=actual('shop_at_open_campaign_merchant',http_request=lambda path:{'state':{'records':{'100':raw.hex()}}},has_timed_effect=lambda *args:True,
            campaign_recovery_funding_target=lambda *args:100,campaign_recovery_sale_candidate=campaign_recovery_sale_candidate,
            sell_carried_item=lambda *args:self.fail('Protected potion was sold.'),request=request,
            is_cure_poison_item=is_cure_poison_item,is_synchronous_healing_item=is_synchronous_healing_item,
            choose_armor_upgrade=lambda *args:None,choose_empty_protection_upgrade=lambda *args:None)
        self.assertEqual(shop('/api/games/same',state)[0]['bag'][0]['handle'],100)

    def test_shop_buys_and_equips_affordable_empty_slot_protection(self):
        raw='0901f4010000000083011100380c0000030000000000'
        item=dict(handle=100,name='Normal Leather Helmet',price=525)
        state=dict(area=7,wallet=538,bank=0,health=20,maximumHealth=20,deathReason=None,
                   equipment=[],bag=[],merchant=dict(stock=[item]))
        calls=[]
        def request(path,body=None):
            calls.append((path,body))
            if path.endswith('/merchant/buy'):state['purchase']={}
            elif path.endswith('/merchant/buy/resolve'):
                state.update(wallet=13,purchase=None,bag=[item],merchant=dict(stock=[]))
            elif path.endswith('/merchant/close'):state['merchant']=None
            else:self.fail(path)
            return state
        def transfer(path,body):
            self.assertEqual(body,dict(handle=100,destination='equipment',slot=12))
            state.update(equipment=[dict(handle=100,slot=12)],bag=[])
            return state
        shop=actual('shop_at_open_campaign_merchant',http_request=lambda *a:dict(state=dict(records={'100':raw})),
            has_timed_effect=lambda *a:False,campaign_recovery_funding_target=lambda *a:None,
            is_cure_poison_item=lambda *a:False,is_synchronous_healing_item=lambda *a:False,
            choose_armor_upgrade=lambda *a:None,choose_empty_protection_upgrade=choose_empty_protection_upgrade,
            request=request,transfer_item_and_compare=transfer)
        result,bought=shop('/api/games/g',state)
        self.assertEqual(bought,['protection:Normal Leather Helmet'])
        self.assertEqual(result['wallet'],13)
        self.assertEqual(len(calls),3)

    def test_training_prefers_isolated_routes_and_uses_ordinary_routes_when_none_exist(self):
        for isolated_available in (True,False):
            with self.subTest(isolated_available=isolated_available):
                player=dict(area=2,level=1,x=0,y=0,health=11,maximumHealth=11,mana=5,
                            maximumMana=5,spells=[],bag=[],equipment=[],deathReason=None,story=None)
                data=bytearray(65536);struct.pack_into('<H',data,0x4eba,100);struct.pack_into('<i',data,0x4d06,3)
                records={100:struct.pack('<HHHHH',3,3,200,202,204)};view=dict(width=40,height=8,objects=[])
                for handle,x,species,hp in ((200,10,7,4),(202,20,42,8),(204,30,1,12)):
                    raw=bytearray(38);raw[1]=species;struct.pack_into('<HH',raw,2,hp,hp)
                    raw[23]=x;records[handle]=raw;view['objects'].append(dict(state=[1,0],position=dict(x=x,y=0)))
                routes=[];moves=[]
                def route(*args,**kwargs):
                    blocked=kwargs['excluded_positions'];self.assertIn((30,0),blocked)
                    isolated=bool({(10,0),(20,0)}&blocked);routes.append(isolated)
                    return [3] if isolated_available or not isolated else None
                def request(path,body=None,**kwargs):
                    if body is None:return dict(scene=view) if path.endswith('/scene') else dict(state=player)
                    moves.append(body);player.update(x=1,level=2);return dict(player)
                namespace=vars(rules).copy();namespace.update(request=request,
                    training_actor_state=lambda *args:(data,records,True),
                    eligible_training_actor_profiles=lambda *args:[((10,0),4,4,7,False),((20,0),8,8,42,False)],
                    ranged_actor_can_interrupt_rest=lambda *args:False,should_rest_for_mana=lambda *args:False,
                    can_rest_for_health=lambda *args:False,has_player_shield=lambda *args:True,route_to=route,
                    directions=DIRECTIONS,campaign_poison_requires_town=lambda *args:False,
                    search_secret_route=lambda *args,**kwargs:False,fight_route_blocker=lambda *args,**kwargs:False,
                    actor_within=lambda *args:False,has_reachable_training_target=lambda *args:True)
                state,actions,retreat=actual('hunt_until_level',**namespace)('/api/games/test',2,2)
                self.assertEqual(moves,[dict(action=3)]);self.assertEqual((actions,retreat),(1,False))
                self.assertTrue(routes[0]);self.assertEqual(False in routes,not isolated_available)

    def test_early_adjacent_combat_only_finishes_an_isolated_eligible_small_creature(self):
        player=dict(area=3,x=5,y=5,health=17,maximumHealth=20)
        def obj(x,y):return dict(state=[1,0],position=dict(x=x,y=y))
        target=obj(4,5);profiles=[((4,5),7,7,8,False)]
        for area in (3,6,10,19,20):
            self.assertEqual(rules.early_isolated_adjacent_action(dict(player,area=area),[target],profiles),7)
        for state,objects,eligible in (
                (dict(player,area=7),[target],profiles),
                (dict(player,area=9),[target],profiles),
                (dict(player,area=21),[target],profiles),
                (dict(player,health=10),[target],profiles),
                (player,[target,obj(9,5)],profiles),
                (player,[target],[]),
                (player,[target],[((4,5),7,11,8,False)]),
                (player,[obj(3,5)],[((3,5),7,7,8,False)])):
            self.assertIsNone(rules.early_isolated_adjacent_action(state,objects,eligible))
        self.assertEqual(rules.early_isolated_adjacent_action(player,[target,obj(10,5)],profiles),7)

    def test_dungeon_navigation_finishes_a_small_isolated_neighbor_before_walking_away(self):
        from types import SimpleNamespace
        for area,maximum,training,expected in (
                (3,5,None,[7,3]),(10,5,None,[7,3]),(19,5,None,[7,3]),
                (20,5,None,[7,3]),(7,5,None,[3]),(9,5,None,[3]),
                (10,9,None,[3]),(10,5,{(4,5)},[3])):
            with self.subTest(area=area,maximum=maximum,training=training):
                player=dict(area=area,x=5,y=5,health=16,maximumHealth=16,mana=8,
                    level=2,spells=[],bag=[],equipment=[],message='',deathReason=None,
                    church=None,story=None)
                target=dict(state=[1,0],position=dict(x=4,y=5))
                objects=[target];moves=[];proofs=[]
                data=bytearray(65536);struct.pack_into('<H',data,0x96,area)
                dev=dict(data=data.hex(),records={})
                def read(path,body=None,expected=200):
                    if path.endswith('/scene'):
                        return dict(scene=dict(width=12,height=12,cells=[dict(terrain=1)]*144,objects=list(objects)))
                    if path.endswith('/move'):
                        moves.append(body['action'])
                        if body['action']==7:objects.clear()
                        elif body['action']==3:player['x']+=1
                        return dict(player)
                    return dict(state=dev if path.startswith('/__dev/') else dict(player))
                def compare(operation,inputs,before,**kwargs):
                    proofs.append((operation,inputs['action']))
                    return dict(status='native-managed-public-match',randomDraws=0)
                request=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
                    has_timed_effect=lambda *a:False,has_player_shield=lambda *a:True,
                    native_depth=lambda *a:3,can_cast_training_bolt=lambda *a:False,
                    visible_bolt_target=lambda *a,**k:None,creature_definitions=b'',graphics=graphics(),
                    should_cast_campaign_shield=lambda *a:False,should_cast_campaign_heal=lambda *a:False,
                    actor_within=lambda *a:True,cast_magic_arrow_at_adjacent_actor=lambda p,s,*a:s,
                    os=SimpleNamespace(environ={}),early_isolated_adjacent_action=rules.early_isolated_adjacent_action,
                    adjacent_actor_action=rules.adjacent_actor_action,
                    training_actor_profiles=lambda *a:[((4,5),5,maximum,52,False)],
                    select_pending_spells=lambda game,state:(state,[]),compare_public_step=compare,
                    movement_input=lambda action,choices:dict(action=action),checkpoint_floor=lambda *a:None,
                    death_comparisons=[],json=json)
                with contextlib.redirect_stdout(io.StringIO()):
                    result=request('/api/games/test/move',dict(action=3),auto_phase_door=False,
                                   training_target_positions=training)
                self.assertEqual(moves,expected)
                self.assertEqual(proofs,[('queued-movement',7)] if len(expected)==2 else [])
                self.assertEqual(result['x'],6)

    def test_critical_final_floor_movement_escapes_before_firing_at_ogre_or_boss(self):
        from types import SimpleNamespace
        for health,ogre,expected in ((5,True,'phase'),(5,False,'phase'),(16,True,'phase'),
                                     (17,True,'bolt'),(33,False,'bolt')):
            with self.subTest(health=health,ogre=ogre):
                player=dict(area=20,x=11,y=43,health=health,maximumHealth=33,mana=6,
                    level=4,spells=[dict(index=7,canCast=True,manaCost=2),
                                   dict(index=4,canCast=True,manaCost=1)],
                    bag=[],equipment=[],message='Phase Door',deathReason=None)
                data=bytearray(65536);struct.pack_into('<H',data,0x96,20)
                dev=dict(data=data.hex(),records={})
                objects=[dict(state=[1,0],position=dict(x=8,y=42))]
                if ogre:objects.append(dict(state=[2,0],position=dict(x=9,y=42)))
                view=dict(width=64,height=64,cells=[dict(terrain=1)]*4096,objects=objects)
                calls=[]
                def read(path,body=None,expected=200):
                    self.assertIsNone(body)
                    if path.endswith('/scene'):return dict(scene=view)
                    return dict(state=dev if path.startswith('/__dev/') else dict(player))
                def visible(*args,**kwargs):
                    return (8,42) if kwargs.get('species_filter')==74 else (9,42) if ogre else None
                def bolt(prefix,target,boss=False):calls.append(('bolt',target));return dict(player)
                def phase(prefix):calls.append(('phase',None));return dict(player,x=13,y=28,mana=5)
                request=actual('request',http_request=read,reset_church_visit_session=lambda *a:None,
                    has_timed_effect=lambda *a:False,has_player_shield=lambda *a:True,
                    native_depth=lambda *a:8,can_cast_training_bolt=rules.can_cast_training_bolt,
                    visible_bolt_target=visible,creature_definitions=b'',graphics=graphics(),
                    cast_training_bolt=bolt,cast_phase_door=phase,boss_withdrawal_step=lambda *a:None,
                    escape_with_phase_scroll=lambda *a:None,actor_within=lambda *a:True,
                    ranged_actor_can_interrupt_rest=lambda *a:True,can_rest_for_health=rules.can_rest_for_health,
                    should_cast_campaign_shield=lambda *a:False,
                    should_cast_campaign_heal=rules.should_cast_campaign_heal,
                    should_cast_campaign_phase_door=rules.should_cast_campaign_phase_door,
                    os=SimpleNamespace(environ={}),json=json)
                with contextlib.redirect_stdout(io.StringIO()):
                    result=request('/api/games/test/move',dict(action=3),
                                   training_target_positions={(12,43)} if ogre else None)
                self.assertEqual(calls,[(expected,None if expected=='phase' else (9,42) if ogre else (8,42))])
                self.assertEqual(result['mana'],5 if expected=='phase' else 6)

    def test_road8_event_walk_replans_after_safe_run_and_retains_single_step_guards(self):
        for area,health,poison,actors,target_x,landing in (
                (8,11,False,False,6,8),(8,11,False,False,6,0),
                (8,11,False,False,6,6),(8,10,False,False,6,None),
                (8,11,True,False,6,None),(8,11,False,True,6,None),
                (8,11,False,False,5,None),(7,11,False,False,6,None),
                (2,11,False,False,6,None)):
            with self.subTest(area=area,health=health,poison=poison,actors=actors,
                              target_x=target_x,landing=landing):
                player=dict(area=area,x=0,y=1,health=health,maximumHealth=11,
                            deathReason=None,merchant=None,church=None,bankDeposit=None)
                view=dict(width=12,height=3,cells=[dict(terrain=1,flags=0,objectIndex=0)
                          for _ in range(36)],objects=[dict(state=[1,0],position=dict(x=11,y=2))] if actors else [])
                commands=[];comparisons=[];origins=[]
                def request(path,body=None,**kwargs):
                    if path.endswith('/scene'):return dict(scene=view)
                    if body is None:return dict(state=dict(player))
                    commands.append((path,body['action']))
                    if path.endswith('/run'):player['x']=landing
                    else:player['x']+=DIRECTIONS[body['action']-1][0]
                    if player['x']==target_x:player['area']=area+1
                    return dict(player)
                def route(prefix,point,*args,**kwargs):
                    origins.append(player['x'])
                    if point[1]!=1:return None
                    delta=point[0]-player['x']
                    return [3 if delta>0 else 7]*abs(delta)
                def compare(operation,body,before,expected_state):
                    self.assertEqual(operation,'player-run')
                    self.assertEqual(body,dict(action=3,localDateTime='clock'))
                    self.assertEqual(before,dict(x=0,y=1))
                    self.assertEqual(expected_state,dict(x=landing,y=1))
                    comparisons.append(body)
                    return dict(status='native-managed-public-match',randomDraws=0)
                walk=actual('walk_to_public_event',request=request,route_to=route,
                    directions=DIRECTIONS,graphics=graphics(),test_now='clock',
                    http_request=lambda path:dict(state=dict(x=player['x'],y=player['y'])),
                    has_timed_effect=lambda state,kind:poison,compare_public_step=compare)
                with contextlib.redirect_stdout(io.StringIO()):result=walk('/api/games/test',(target_x,1))
                self.assertEqual(result['area'],area+1)
                runs=[command for command in commands if command[0].endswith('/run')]
                self.assertEqual(len(runs),int(landing is not None))
                self.assertEqual(len(comparisons),len(runs))
                if landing is not None and landing!=target_x:self.assertIn(landing,origins[8:])
                if landing==6:self.assertEqual(len(commands),1)


    def test_town_departure_replans_after_run_and_keeps_unsafe_single_steps(self):
        for health,poison,actors,landing in ((11,False,False,8),(11,False,False,0),
                                           (10,False,False,None),(11,True,False,None),(11,False,True,None)):
            with self.subTest(health=health,poison=poison,actors=actors,landing=landing):
                player=dict(area=1,x=0,y=0,health=health,maximumHealth=11,deathReason=None)
                commands=[];planned=[];comparisons=[]
                def request(path,body=None):
                    if path.endswith('/scene'):
                        return dict(scene=dict(objects=[dict(state=[1,0])] if actors else []))
                    if body is None:return dict(state=dict(player))
                    action=body['action'];commands.append((path,action))
                    if path.endswith('/run'):player['x']=landing
                    elif action==3:player['x']+=1
                    elif action==7:player['x']-=1
                    else:
                        player['y']+=1
                        if player['y']==2:player['area']=2
                    return dict(player)
                def plan(prefix,target,width,height):
                    self.assertEqual((target,width,height),((24,0),48,40))
                    planned.append((player['x'],player['y']))
                    if player['y']:return [],5
                    x=player['x'];return ([3]*(5-x) if x<=5 else [7]*(x-5))+[5],5
                def compare(operation,body,before,expected_state):
                    self.assertEqual(operation,'player-run');self.assertEqual(body,dict(action=3,localDateTime='clock'))
                    self.assertEqual(before,dict(x=0,y=0));self.assertEqual(expected_state,dict(x=landing,y=0))
                    comparisons.append(body)
                    return dict(status='native-managed-public-match',randomDraws=0)
                depart=actual('enter_mine_from_town',request=request,approach_fixed_event=plan,
                    http_request=lambda path:dict(state=dict(x=player['x'],y=player['y'])),
                    has_timed_effect=lambda state,kind:poison,compare_public_step=compare,test_now='clock')
                with contextlib.redirect_stdout(io.StringIO()):result=depart('/api/games/test')
                self.assertEqual((result['area'],result['health']),(2,health))
                runs=[command for command in commands if command[0].endswith('/run')]
                self.assertEqual(len(runs),int(landing is not None));self.assertEqual(len(comparisons),len(runs))
                if landing is not None:self.assertEqual(planned[1],(landing,0))

    def test_hunt_route_keeps_clearance_from_other_eligible_creatures(self):
        player=dict(area=4,level=2,x=0,y=0,health=16,maximumHealth=16,mana=8,
                    maximumMana=9,spells=[],bag=[],equipment=[],deathReason=None,story=None)
        data=bytearray(65536);struct.pack_into('<H',data,0x4eba,100)
        records={100:struct.pack('<HHHHH',3,3,200,202,204)}
        view=dict(width=64,height=64,objects=[])
        for handle,point,species,hp in ((200,(10,10),7,4),(202,(20,20),42,8),(204,(30,30),1,12)):
            raw=bytearray(38);raw[1]=species;struct.pack_into('<HH',raw,2,hp,hp)
            raw[22],raw[23]=point[1],point[0];records[handle]=raw
            view['objects'].append(dict(state=[1,0],position=dict(x=point[0],y=point[1])))
        routes=[]
        def route(*args,**kwargs):
            blocked=kwargs['excluded_positions'];routes.append(blocked)
            self.assertTrue({(18,18),(20,20),(22,22),(28,28),(32,32)}<=blocked)
            self.assertNotIn((10,10),blocked)
            raise StopIteration
        namespace=vars(rules).copy();namespace.update(
            request=lambda path:dict(scene=view) if path.endswith('/scene') else dict(state=player),
            training_actor_state=lambda *args:(data,records,True),
            eligible_training_actor_profiles=lambda *args:[((10,10),4,4,7,False),((20,20),8,8,42,False)],
            ranged_actor_can_interrupt_rest=lambda *args:False,should_rest_for_mana=lambda *args:False,
            can_rest_for_health=lambda *args:False,has_player_shield=lambda *args:True,
            route_to=route,directions=DIRECTIONS)
        with self.assertRaises(StopIteration):actual('hunt_until_level',**namespace)('/api/games/test',4,3)
        self.assertEqual(len(routes),1)

    def test_hunt_banks_new_xp_before_starting_another_fight_with_low_mana(self):
        cases=[(4,*case,None) for case in ((16,4,20,False,True),(13,4,20,False,False),
                (16,5,20,False,False),(16,4,19,False,False),(16,4,20,True,False))]
        cases += [(10,16,4,20,False,False,7),(10,16,4,20,False,True,4),
                  (10,16,2,20,False,True,3)]
        for area,experience,mana,health,nearby,bank,rest_mana in cases:
            with self.subTest(area=area,experience=experience,mana=mana,health=health,nearby=nearby,rest_mana=rest_mana):
                player=dict(area=area,level=2,x=0,y=0,health=health,maximumHealth=20,mana=mana,
                            maximumMana=9,spells=[],bag=[],equipment=[],deathReason=None,story=None)
                position=(2,2) if nearby else (10,10)
                data=bytearray(65536);struct.pack_into('<H',data,0x4eba,100)
                registry=struct.pack('<HHH',1,1,200)
                actor=bytearray(38);actor[1]=6;struct.pack_into('<HH',actor,2,4,4)
                actor[22],actor[23]=position[1],position[0];struct.pack_into('<H',actor,28,200)
                records={100:registry,200:actor};moves=[]
                scene=dict(width=64,height=64,objects=[dict(index=1,state=[1,0],
                           position=dict(x=position[0],y=position[1]))])
                def request(path,body=None,**kwargs):
                    if body is not None:
                        moves.append(body)
                        if len(moves)>1:raise StopIteration
                        return player
                    return dict(scene=scene) if path.endswith('/scene') else dict(state=player)
                def actors(*args):
                    struct.pack_into('<i',data,0x4d06,experience if moves else 13)
                    return data,records,True
                rests=[]
                def rest(prefix):
                    rests.append(prefix)
                    player['mana']=rest_mana
                    if rest_mana==7:player['level']=3
                    return player
                namespace=vars(rules).copy();namespace.update(request=request,training_actor_state=actors,
                    rest_for_mana=rest,
                    ranged_actor_can_interrupt_rest=lambda *a:False,
                    eligible_training_actor_profiles=rules.training_actor_profiles,
                    should_rest_for_mana=lambda *a:False,can_rest_for_health=lambda *a:False,
                    has_player_shield=lambda *a:True,route_to=lambda *a,**k:[3],
                    directions=DIRECTIONS,campaign_poison_requires_town=lambda *a:False)
                hunt=actual('hunt_until_level',**namespace)
                if bank:
                    result,actions,recovery=hunt('/api/games/g',area,3)
                    self.assertIs(result,player);self.assertEqual(actions,2 if rest_mana==3 else 1);self.assertTrue(recovery)
                    self.assertEqual(len(moves),1)
                elif rest_mana is not None:
                    result,actions,recovery=hunt('/api/games/g',area,3)
                    self.assertFalse(recovery);self.assertEqual(result['mana'],rest_mana)
                    self.assertEqual(len(moves),1)
                else:
                    with self.assertRaises(StopIteration):hunt('/api/games/g',area,3)
                    self.assertEqual(len(moves),2)
                self.assertEqual(len(rests),int(rest_mana is not None))

    def test_stair_recovery_stops_before_cached_routing_after_terminal_state(self):
        for entry in (True,False):
            for area,reason in ((65535,'Killed by a Giant Red Ant'),(3,'Killed by a Giant Red Ant'),(2,None)):
                with self.subTest(entry=entry,area=area):
                    state=dict(area=area if entry else 3,deathReason=reason if entry else None)
                    def request(path):
                        self.assertFalse(path.endswith('/scene'),'Terminal state requested another scene.')
                        return dict(state=state)
                    def approach(*args):state.update(area=area,deathReason=reason);return None
                    recover=actual('approach_stair_with_phase_door',request=request,approach_stair=approach)
                    self.assertIsNone(recover('/api/games/g',3,18,prefer_town=True))

    def test_level19_stranded_retreat_recovers_before_mana_rest(self):
        state=dict(area=19,x=26,y=23,deathReason=None,health=17,maximumHealth=36,mana=0,maximumMana=21,
                   bag=[dict(handle=24588,canUse=False)],spells=[dict(index=4,canCast=True,manaCost=1)])
        scene=dict(width=1,height=1,cells=[dict(terrain=18)])
        calls=[];threatened=False
        def heal(prefix,handle):
            calls.append(handle)
            state.update(health=33,bag=[])
            return state
        def rest(prefix):
            self.assertEqual(state['health'],33)
            state.update(mana=1)
            return state
        records={'24588':'010a2003000000005402110064100000280010000000'}
        recover=actual('approach_stair_with_phase_door',
            request=lambda path:dict(scene=scene,state=state),
            approach_stair=lambda *a:'stairs' if state['mana'] else None,
            http_request=lambda *a:dict(state=dict(data='',records=records)),graphics=b'',
            cached_town_route_lengths=lambda *a:{},campaign_town_stair_order=lambda *a:[(0,0)],
            stair_routes=lambda *a,**k:{(0,0):[] if state['mana'] else None},
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:threatened,
            should_cast_campaign_phase_door=lambda *a:False,use_item_and_compare=heal,
            is_synchronous_healing_item=rules.is_synchronous_healing_item,rest_for_mana=rest)
        self.assertEqual(recover('/api/games/g',19,18,prefer_town=True),'stairs')
        self.assertEqual(calls,[24588])
        state.update(health=17,mana=0,bag=[dict(handle=24588,canUse=False)])
        threatened=True
        self.assertIsNone(recover('/api/games/g',19,18,prefer_town=True))
        self.assertEqual(calls,[24588])

    def test_stair_recovery_does_not_search_after_fatal_blocker_combat(self):
        state=dict(area=3,deathReason=None,health=9,maximumHealth=11,spells=[])
        scene=dict(width=1,height=1,cells=[dict(terrain=18)])
        def request(path,body=None,**kwargs):
            self.assertIsNone(body,'Dead character issued another game command.')
            if path.endswith('/scene'):
                self.assertIsNone(state['deathReason']);return dict(scene=scene)
            return dict(state=state)
        def clear(*args):state.update(area=65535,deathReason='Killed by a Giant Red Ant');return False
        recover=actual('approach_stair_with_phase_door',request=request,approach_stair=lambda *a:None,
            http_request=lambda *a:dict(state=dict(data=bytes(65536).hex())),
            cached_town_route_lengths=lambda *a:{},graphics=b'',campaign_town_stair_order=lambda *a:[(0,0)],
            stair_routes=lambda *a,**k:{(0,0):None},actor_within=lambda *a:True,
            should_cast_campaign_phase_door=lambda *a:False,clear_adjacent_actors=clear)
        self.assertIsNone(recover('/api/games/g',3,18,prefer_town=True))

    def test_training_escapes_early_multiple_creatures_including_the_forest(self):
        for area,health,maximum,count in ((3,10,11,2),(3,11,11,2),(2,3,11,2),(2,7,11,2),(3,15,20,2),(2,5,11,1),(3,10,20,1)):
            with self.subTest(area=area,health=health,count=count):
                player=dict(area=area,level=1,x=0,y=0,health=health,maximumHealth=maximum,
                            mana=5,spells=[dict(index=4,canCast=True,manaCost=1)],deathReason=None,story=None)
                data=bytearray(65536);struct.pack_into('<H',data,0x4eba,100)
                handles=[200+2*i for i in range(count)];records={100:struct.pack('<HH'+'H'*count,count,count,*handles)}
                view=dict(objects=[]);casts=[]
                for i,handle in enumerate(handles):
                    x,y=(1,0) if i==0 else (0,1);raw=bytearray(38);raw[1]=7
                    struct.pack_into('<HH',raw,2,4,4);raw[22],raw[23]=y,x;records[handle]=raw
                    view['objects'].append(dict(state=[1,0],position=dict(x=x,y=y)))
                def read(path):
                    if casts:raise StopIteration
                    return dict(scene=view) if path.endswith('/scene') else dict(state=player)
                def escape(prefix):
                    casts.append(prefix);return dict(player,x=10,y=10,mana=4)
                namespace=vars(rules).copy();namespace.update(request=read,
                    training_actor_state=lambda *args:(data,records,True),
                    ranged_actor_can_interrupt_rest=lambda *args:False,cast_phase_door=escape)
                with contextlib.redirect_stdout(io.StringIO()):
                    with self.assertRaises(StopIteration):actual('hunt_until_level',**namespace)('/api/games/test',area,2)
                self.assertEqual(casts,['/api/games/test'])

    def test_training_retreats_before_the_observed_two_creature_lethal_turn(self):
        guard=next(node.test for node in ast.walk(FUNCTIONS['hunt_until_level'])
                   if isinstance(node,ast.If) and isinstance(node.test,ast.BoolOp)
                   and 'nearby_identities' in ast.unparse(node.test)
                   and 'single_wounded_target' in ast.unparse(node.test))
        expression=compile(ast.Expression(guard),'<actual-training-retreat>','eval')
        for health,count,expected in ((11,2,True),(15,2,True),(16,2,False),(11,1,False),(10,1,True)):
            with self.subTest(health=health,count=count):
                scope=dict(state=dict(health=health,maximumHealth=20),nearby_identities=list(range(count)),
                           threatened=True,single_wounded_target=False,early_crowd=False)
                self.assertEqual(eval(expression,scope),expected)
                scope['threatened']=False
                self.assertFalse(eval(expression,scope))
        scope.update(state=dict(health=7,maximumHealth=11),nearby_identities=[1,2,3,4],threatened=True)
        self.assertTrue(eval(expression,scope))
        scope.update(state=dict(health=9,maximumHealth=20),nearby_identities=[1],
                     threatened=True,single_wounded_target=True)
        self.assertFalse(eval(expression,scope))

    def test_known_restoratives_and_unknowns_are_not_auto_sold(self):
        cure=bytearray.fromhex('010bdc05000000005403110078100000010000000000')
        mana=bytearray.fromhex('010cdc050000000054031100721000001e000c000000')
        self.assertTrue(is_cure_poison_item(cure));self.assertTrue(is_mana_restoration_item(mana))
        self.assertFalse(campaign_recovery_sale_candidate(cure));self.assertFalse(campaign_recovery_sale_candidate(mana))
        gear=bytearray(22);gear[0]=7;gear[9]=1;gear[10]=0x11;struct.pack_into('<H',gear,12,0x403)
        self.assertTrue(campaign_recovery_sale_candidate(gear))
        gear[9]=0;self.assertFalse(campaign_recovery_sale_candidate(gear))
        gear[9]=1;struct.pack_into('<H',gear,12,99);self.assertFalse(campaign_recovery_sale_candidate(gear))
        cure[12]=0xff;self.assertFalse(is_cure_poison_item(cure))

    def test_no_safe_progression_has_explicit_incomplete_outcome(self):
        state={'area':20,'level':2,'deathReason':None}
        progression=actual('progress_before_final_floor',campaign_training_target=campaign_training_target,minimum_level=1,json=json,
            training_actor_positions=lambda *args:[(4,5)],
            retreat_to_town=lambda prefix,current:current,is_recovery_town=is_recovery_town)
        with contextlib.redirect_stdout(io.StringIO()) as output:self.assertIsNone(progression('/api/games/same',state))
        self.assertIn('town-recovery-route-unavailable',output.getvalue())

if __name__=='__main__':unittest.main()
