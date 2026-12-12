"""Controller progression boundaries; no runtime inputs or captures."""
import unittest
import ast,io,json,os,struct,tempfile,urllib.request
from pathlib import Path
from unittest.mock import patch
from analysis import campaign_route_rules as rules
from analysis.campaign_route_rules import CampaignTrainingProgress, campaign_descent_ready

class CampaignProgressTest(unittest.TestCase):
    def test_early_melee_training_runs_before_depth_scaled_target_is_satisfied(self):
        from types import SimpleNamespace
        for area,level,attack_spell,expected in ((3,1,False,[2]),(3,2,False,[3]),(4,2,False,[3]),
                (5,2,False,[3]),(6,2,False,[]),(3,3,False,[]),(3,2,True,[])):
            with self.subTest(area=area,level=level,attack_spell=attack_spell):
                state=dict(area=area,level=level,health=16,maximumHealth=16,mana=8,
                    maximumMana=8,spells=[dict(index=3,canCast=True)] if attack_spell else [],
                    bag=[],equipment=[],deathReason=None)
                calls=[]
                def hunt(prefix,floor,target):
                    calls.append(target);state['level']=target;return dict(state),1,False
                n=vars(rules).copy();n.update(request=lambda path:dict(state=state,scene=dict(objects=[])),
                    http_request=lambda path:dict(state=dict(data=bytes(65536).hex())),
                    native_depth=lambda *a:1,minimum_level=1,
                    os=SimpleNamespace(environ={'COTW_DEPTH_SCALED_TRAINING':'1'}),
                    campaign_poison_requires_town=lambda *a:False,has_player_shield=lambda *a:True,
                    hunt_until_level=hunt,json=json)
                exec(self.functions('train_current_floor'),n)
                n['train_current_floor']('/api/games/test',area)
                self.assertEqual(calls,expected)

    def test_early_melee_target_profiles_and_readiness_share_safe_weak_targets(self):
        for area,level,attack_spell,reachable,expected in ((3,1,False,True,2),(3,1,False,False,2),(3,2,False,True,1),
                (3,2,False,False,1),(6,2,False,True,2),(3,3,False,True,2),
                (3,2,True,True,2)):
            with self.subTest(area=area,level=level,attack_spell=attack_spell,reachable=reachable):
                data=bytearray(65536);struct.pack_into('<H',data,0x4eba,100)
                records={100:struct.pack('<HHHH',2,2,102,104)}
                for handle,species,hp,x,y in ((102,51,4,6,5),(104,10,13,20,20)):
                    raw=bytearray(34);raw[1]=species;struct.pack_into('<HH',raw,2,hp,hp)
                    raw[22:24]=bytes((y,x));struct.pack_into('<H',raw,28,handle);records[handle]=bytes(raw)
                state=dict(area=area,level=level,maximumHealth=16,
                    spells=[dict(index=3,canCast=True)] if attack_spell else [])
                view=dict(objects=[dict(state=[h,0],position=dict(x=x,y=y))
                    for h,x,y in ((102,6,5),(104,20,20))])
                checks=[]
                def reach(prefix,current,targets,excluded):
                    checks.append((targets,excluded));return reachable
                n=vars(rules).copy();n.update(training_actor_state=lambda *a:(bytes(data),records,False),
                    eligible_training_actor_profiles=rules.training_actor_profiles,
                    eligible_training_actor_positions=rules.training_actor_positions,
                    request=lambda path:dict(scene=view),has_reachable_training_target=reach)
                exec(self.functions('training_actor_profiles','training_actor_positions'),n)
                profiles=n['training_actor_profiles']('/api/games/test',state)
                self.assertEqual(len(profiles),expected)
                positions=n['training_actor_positions']('/api/games/test',state)
                if expected==1:
                    self.assertEqual(positions,[(6,5)] if reachable else [])
                    self.assertEqual(checks[0][0],[(6,5)])
                    self.assertIn((22,20),checks[0][1]);self.assertNotIn((6,5),checks[0][1])
                else:self.assertEqual(len(positions),2);self.assertEqual(checks,[])

    def test_exhausted_cave_recovers_before_approaching_down_stair(self):
        for area,terrain,mana,maximum_mana,recovered in (
                (17,19,0,16,True),(17,19,-1,16,True),(17,19,1,16,False),
                (17,19,8,16,False),(17,19,9,16,False),
                (17,19,0,0,False),(17,18,0,16,False),(9,19,0,16,False)):
            with self.subTest(area=area,terrain=terrain,mana=mana,maximum_mana=maximum_mana):
                state=dict(area=area,x=44,y=39,health=11,maximumHealth=26,mana=mana,
                           maximumMana=maximum_mana,wallet=79,deathReason=None,spells=[])
                town=dict(state,area=7,health=26,mana=maximum_mana)
                retreats=[];approaches=[];arrived=object()
                n=vars(rules).copy();n.update(json=json,
                    recover_safely=lambda prefix,current:current,
                    actor_within=lambda *a:False,
                    approach_stair=lambda *a:approaches.append(a) or arrived,
                    request=lambda *a:dict(state=state),
                    retreat_to_town=lambda prefix,current:retreats.append(current) or town)
                exec(self.functions('approach_stair_with_phase_door','prepare_for_descent'),n)
                if recovered:
                    with self.assertRaises(SystemExit) as stopped:
                        n['approach_stair_with_phase_door']('/api/games/g',area,terrain)
                    self.assertEqual(stopped.exception.code,0)
                    self.assertEqual(retreats,[state]);self.assertEqual(approaches,[])
                else:
                    self.assertIs(n['approach_stair_with_phase_door']('/api/games/g',area,terrain),arrived)
                    self.assertEqual(retreats,[]);self.assertEqual(len(approaches),1)

    def test_adjacent_glob_escape_precedes_optional_bolt_even_at_full_health(self):
        for area,distance,species,affordable,enabled,automatic,expected in (
                (13,1,36,True,True,True,'phase'),
                (13,2,36,True,True,True,'bolt'),
                (13,1,35,True,True,True,'bolt'),
                (13,1,36,False,True,True,'bolt'),
                (13,1,36,True,False,True,'bolt'),
                (13,1,36,True,True,False,'phase'),
                (20,1,55,True,True,True,'phase'),
                (20,2,55,True,True,True,'bolt'),
                (19,1,55,True,True,True,'bolt'),
                (7,1,36,True,True,True,'bolt'),
                (21,1,36,True,True,True,'bolt')):
            with self.subTest(area=area,distance=distance,species=species,
                              affordable=affordable,enabled=enabled,automatic=automatic):
                state=dict(area=area,x=44,y=39,health=26,maximumHealth=26,mana=15,
                    spells=[dict(index=4,canCast=enabled,manaCost=1 if affordable else 16),
                            dict(index=7,canCast=True,manaCost=2)])
                actor=dict(state=[200,0],position=dict(x=44-distance,y=39))
                raw=bytearray(34);raw[1]=species
                dev=dict(data=bytes(65536).hex(),records={'200':raw.hex()})
                def http(path,*args):
                    if path.startswith('/__dev/'):return dict(state=dev)
                    if path.endswith('/scene'):return dict(scene=dict(objects=[actor]))
                    return dict(state=state)
                n=vars(rules).copy();n.update(http_request=http,has_timed_effect=lambda *a:False,
                    has_player_shield=lambda *a:True,creature_definitions=b'',graphics=b'',
                    can_cast_training_bolt=lambda *a:True,
                    visible_bolt_target=lambda *a,**kw:None if kw.get('species_filter') is not None else (43,39),
                    cast_training_bolt=lambda *a:'bolt',cast_phase_door=lambda *a:'phase',
                    church_visits={},church_visit_session=None)
                exec(self.functions('request','reset_church_visit_session'),n)
                self.assertEqual(n['request']('/api/games/g/move',dict(action=1),
                                             auto_phase_door=automatic),expected)

    def test_crowded_emergency_escape_precedes_optional_ranged_attack(self):
        for health,count,automatic,mana,seen,expected in (
                (11,2,True,7,False,'phase'),(15,2,True,7,False,'phase'),
                (16,2,True,7,False,'bolt'),(11,1,True,7,False,'bolt'),
                (11,2,False,7,False,'bolt'),(11,2,True,0,False,'bolt'),
                (11,2,True,7,True,'bolt')):
            with self.subTest(health=health,count=count,automatic=automatic,mana=mana,seen=seen):
                player=dict(area=12,x=14,y=40,health=health,maximumHealth=21,mana=mana,bag=[],
                    spells=[dict(index=4,canCast=True,manaCost=1)])
                actors=[dict(state=[i+1,0],position=dict(x=14+i,y=39)) for i in range(count)]
                dev=dict(data=bytes(65536).hex(),records={str(i+1):bytes(34).hex() for i in range(count)})
                def http(path,*args):
                    if path.startswith('/__dev/'):return dict(state=dev)
                    if path.endswith('/scene'):return dict(scene=dict(objects=actors))
                    return dict(state=player)
                n=vars(rules).copy();n.update(http_request=http,has_timed_effect=lambda *a:False,
                    has_player_shield=lambda *a:True,creature_definitions=bytes(0x1000),graphics=b'',
                    can_cast_training_bolt=lambda *a:True,visible_bolt_target=lambda *a,**k:(14,39),
                    cast_training_bolt=lambda *a:'bolt',cast_phase_door=lambda *a:'phase',
                    church_visits={},church_visit_session=None)
                exec(self.functions('request','reset_church_visit_session'),n)
                positions={(14,40)} if seen else set()
                self.assertEqual(n['request']('/api/games/g/move',dict(action=1),
                    auto_phase_door=automatic,phase_door_positions=positions),expected)
                if expected=='phase':self.assertIn((14,40),positions)

    def test_melee_immune_target_uses_effective_bolt_before_escape(self):
        for immune,action,affordable,effective,health,expected in (
                (True,2,True,False,25,'phase'),(True,2,True,True,25,'bolt'),
                (True,2,True,True,16,'phase'),
                (False,2,True,True,25,'bolt'),(True,3,True,True,25,'bolt'),
                (True,2,False,True,25,'bolt')):
            with self.subTest(immune=immune,action=action,affordable=affordable,
                              effective=effective,health=health):
                player=dict(area=20,x=30,y=11,health=health,maximumHealth=32,mana=5,bag=[],
                    spells=[dict(index=4,canCast=True,manaCost=1 if affordable else 6)])
                actor=dict(state=[200,0],position=dict(x=31,y=10))
                record=bytearray(34);record[1]=35
                dev=dict(data=bytes(65536).hex(),records={'200':record.hex()})
                definitions=bytearray(0xc9+35*18)
                struct.pack_into('<H',definitions,0xc7+35*18,0x10 if immune else 0)
                def http(path,*args):
                    if path.startswith('/__dev/'):return dict(state=dev)
                    if path.endswith('/scene'):return dict(scene=dict(objects=[actor]))
                    return dict(state=player)
                n=vars(rules).copy();n.update(http_request=http,has_timed_effect=lambda *a:False,
                    has_player_shield=lambda *a:True,creature_definitions=definitions,graphics=b'',
                    can_cast_training_bolt=lambda *a:True,
                    visible_bolt_target=lambda *a,**kw:None if not effective or kw.get('species_filter') is not None else (31,10),
                    cast_training_bolt=lambda *a:'bolt',cast_phase_door=lambda *a:'phase',
                    church_visits={},church_visit_session=None)
                exec(self.functions('request','reset_church_visit_session'),n)
                self.assertEqual(n['request']('/api/games/g/move',dict(action=action)),expected)

    def test_adjacent_uncured_poisoner_escape_precedes_optional_attack(self):
        cure='010bdc05000000005402110078100000010000000000'
        for area,distance,poison,carried,cure_spell,affordable,enabled,automatic,expected in (
                (11,1,True,False,False,True,True,True,'phase'),
                (11,1,True,False,False,True,True,False,'phase'),
                (3,1,True,False,False,True,True,True,'phase'),
                (20,1,True,False,False,True,True,True,'phase'),
                (11,2,True,False,False,True,True,True,'bolt'),
                (11,1,False,False,False,True,True,True,'bolt'),
                (11,1,True,True,False,True,True,True,'bolt'),
                (11,1,True,False,True,True,True,True,'bolt'),
                (11,1,True,False,False,False,True,True,'bolt'),
                (11,1,True,False,False,True,False,True,'bolt'),
                (7,1,True,False,False,True,True,True,'bolt'),
                (21,1,True,False,False,True,True,True,'bolt')):
            with self.subTest(area=area,distance=distance,poison=poison,carried=carried,
                              cure_spell=cure_spell,affordable=affordable,enabled=enabled,
                              automatic=automatic):
                state=dict(area=area,x=14,y=37,health=13,maximumHealth=16,mana=7,
                    bag=[dict(handle=300)] if carried else [],
                    spells=[dict(index=4,canCast=enabled,manaCost=1 if affordable else 8),
                            dict(index=7,canCast=True,manaCost=2)])
                if cure_spell:state['spells'].append(dict(index=12,canCast=True,manaCost=1))
                raw=bytearray(38);raw[1]=64;raw[18]=1;raw[35]=(5 if poison else 0)<<1
                actor=dict(state=[200,0],position=dict(x=14-distance,y=37))
                dev=dict(data=bytes(65536).hex(),records={'200':raw.hex(),'300':cure})
                def http(path,*args):
                    if path.startswith('/__dev/'):return dict(state=dev)
                    if path.endswith('/scene'):return dict(scene=dict(objects=[actor]))
                    return dict(state=state)
                n=vars(rules).copy();n.update(http_request=http,has_timed_effect=lambda *a:False,
                    has_player_shield=lambda *a:True,creature_definitions=b'',graphics=b'',
                    can_cast_training_bolt=lambda *a:True,
                    visible_bolt_target=lambda *a,**kw:None if kw.get('species_filter') is not None else (13,37),
                    cast_training_bolt=lambda *a:'bolt',cast_phase_door=lambda *a:'phase',
                    church_visits={},church_visit_session=None)
                exec(self.functions('request','reset_church_visit_session'),n)
                self.assertEqual(n['request']('/api/games/g/move',dict(action=1),
                                             auto_phase_door=automatic),expected)

    def test_exhausted_hunt_yields_for_depleted_mana_or_earned_xp(self):
        for mana,gain_on_last_rest,recover in ((0,False,True),(8,False,False),(8,True,True)):
            with self.subTest(mana=mana,gain_on_last_rest=gain_on_last_rest):
                state=dict(area=11,x=14,y=40,health=14,maximumHealth=16,mana=mana,
                    maximumMana=8,level=2,clock=1,spells=[],bag=[],equipment=[],
                    story=None,ending=None,deathReason=None)
                data=bytearray(65536);struct.pack_into('<H',data,0x4eba,100)
                struct.pack_into('<I',data,0x4d06,35)
                actor=bytearray(34);actor[1]=52;struct.pack_into('<HH',actor,2,6,6)
                actor[22]=actor[23]=3;struct.pack_into('<H',actor,28,200)
                records={100:struct.pack('<HHH',1,1,200),200:bytes(actor)}
                scene=dict(objects=[dict(state=[1,0],position=dict(x=3,y=3))])
                rests=[]
                def rest(prefix):
                    rests.append(1);state['clock']+=1
                    if gain_on_last_rest and len(rests)==256:struct.pack_into('<I',data,0x4d06,36)
                    return dict(state)
                n=vars(rules).copy();n.update(
                    request=lambda path:dict(scene=scene) if path.endswith('/scene') else dict(state=dict(state)),
                    training_actor_state=lambda *a:(bytes(data),records,False),
                    ranged_actor_can_interrupt_rest=lambda *a:False,
                    eligible_training_actor_profiles=rules.training_actor_profiles,
                    can_rest_for_health=lambda *a:True,rest_for_health=rest)
                exec(self.functions('hunt_until_level'),n)
                result,actions,retreat=n['hunt_until_level']('/api/games/g',11,3)
                self.assertEqual((actions,len(rests),result['health']),(256,256,14))
                self.assertEqual(retreat,recover)

    def test_known_weapon_upgrade_compares_damage_and_affordability(self):
        hammer='0603900100000000830111000d0c0000000001000400'
        staff='0605580200000000830111000d0c0000000001000500'
        sword='0607780500000000830111000d0c0000000001000600'
        stock=[dict(handle=2,price=630),dict(handle=3,price=1470),dict(handle=4,price=650)]
        records={'1':hammer,'2':staff,'3':sword,'4':staff}
        gear=[dict(handle=1,slot=2,canRemove=True)]
        self.assertEqual(rules.choose_weapon_upgrade(stock,records,gear,656),stock[0])
        self.assertEqual(rules.choose_weapon_upgrade(stock,records,gear,1470),stock[1])
        self.assertIsNone(rules.choose_weapon_upgrade(stock,records,gear,629))
        self.assertIsNone(rules.choose_weapon_upgrade([dict(handle=1,price=1)],records,gear,656))
        self.assertIsNone(rules.choose_weapon_upgrade([dict(handle=1,price=1)],records,
                          [dict(handle=3,slot=2,canRemove=True)],656))

    def test_known_weapon_upgrade_retains_unknown_magical_cursed_or_locked_gear(self):
        normal=bytes.fromhex('0603900100000000830111000d0c0000000001000400')
        staff='0605580200000000830111000d0c0000000001000500'
        offer=dict(handle=2,price=630);gear=[dict(handle=1,slot=2,canRemove=True)]
        for field,value in ((9,0),(9,3),(9,5),(0,7),(10,0x12),(12,56),(18,0),(20,0)):
            with self.subTest(field=field,value=value):
                bad=bytearray(normal);bad[field]=value
                self.assertIsNone(rules.choose_weapon_upgrade([offer],{'1':bad.hex(),'2':staff},gear,656))
                self.assertIsNone(rules.choose_weapon_upgrade([offer],{'1':normal.hex(),'2':bad.hex()},gear,656))
        self.assertIsNone(rules.choose_weapon_upgrade([offer],{'1':normal.hex(),'2':staff},
                          [dict(handle=1,slot=2,canRemove=False)],656))
        self.assertIsNone(rules.choose_weapon_upgrade([offer],{'2':staff},gear,656))
        self.assertIsNone(rules.choose_weapon_upgrade([offer],{'1':normal.hex(),'2':'0605'},gear,656))

    def test_checkpoint_records_the_same_known_normal_weapon_score_used_by_shopping(self):
        for raw,expected in (('0605580200000000830111000d0c0000000001000500',6),
                             ('0605580200000000830011000d0c0000000001000500',None)):
            with self.subTest(raw=raw),tempfile.TemporaryDirectory() as directory:
                state=dict(area=2,x=24,y=39,health=16,maximumHealth=16,mana=8,maximumMana=8,
                           level=2,wallet=26,bag=[],equipment=[dict(handle=9,slot=2,name='Staff')])
                data=bytearray(65536);struct.pack_into('<I',data,0x4d06,12)
                target=Path(directory)/'deepest.sav';n=vars(rules).copy()
                n.update(deepest_rank=4,Path=Path,os=os,json=json,urllib=urllib,BASE='http://unused',
                    http_request=lambda *a:dict(state=dict(data=data.hex(),records={'9':raw})))
                exec(self.functions('checkpoint_floor'),n)
                with patch.dict(os.environ,{'COTW_DEEPEST_SAVE_PATH':str(target)}), \
                        patch('urllib.request.urlopen',return_value=io.BytesIO(b'earned-save')):
                    n['checkpoint_floor'](state,'g')
                meta=json.loads(target.with_name('deepest-retreat-area2.sav.json').read_text())
                self.assertEqual(meta['normalWeaponDamageScore'],expected)

    def test_retreat_checkpoint_keeps_deepest_save_and_rejects_regression(self):
        state=dict(area=17,x=3,y=4,health=20,maximumHealth=39,mana=2,maximumMana=20,
                   level=5,wallet=3,bag=[],equipment=[])
        data=bytearray(65536);struct.pack_into('<I',data,0x4d06,422)
        with tempfile.TemporaryDirectory() as directory:
            target=Path(directory)/'deepest.sav';target.write_bytes(b'deepest')
            n=vars(rules).copy();n.update(deepest_rank=20,Path=Path,os=os,json=json,
                http_request=lambda *a:dict(state=dict(data=data.hex())),
                urllib=urllib)
            n['BASE']='http://unused'
            exec(self.functions('checkpoint_floor'),n)
            with patch.dict(os.environ,{'COTW_DEEPEST_SAVE_PATH':str(target)}), \
                    patch('urllib.request.urlopen',return_value=io.BytesIO(b'retreat')):
                n['checkpoint_floor'](state,'g')
                retreat=target.with_name('deepest-retreat-area17.sav')
                self.assertEqual(retreat.read_bytes(),b'retreat')
                self.assertEqual(target.read_bytes(),b'deepest')
                self.assertEqual(n['deepest_rank'],20)
                retreat.write_bytes(b'preserve')
                n['checkpoint_floor'](dict(state,health=1),'g')
                self.assertEqual(retreat.read_bytes(),b'preserve')
                n['checkpoint_floor'](dict(state,story={'id':1}),'g')
                self.assertEqual(retreat.read_bytes(),b'preserve')

    def test_townward_route_limits_spell_targets_to_its_next_step_on_all_floors(self):
        for level in (2,3,17,20):
            state=dict(area=level,x=0,y=0,health=30,maximumHealth=39,mana=12,
                       spells=[],deathReason=None,story=None)
            targets=[];attempts=[]
            def request(path,body=None,**kwargs):
                if path.endswith('/scene'):return dict(scene={})
                if body is not None:
                    self.assertEqual(kwargs['auto_phase_door'],level>=3)
                    targets.append(kwargs['training_target_positions'])
                    attempts.append(kwargs['phase_door_positions']);state['x']+=1
                    return dict(state)
                return dict(state=dict(state))
            n=vars(rules).copy();n.update(request=request,directions=rules.DIRECTIONS,
                route_to=lambda *a,**k:[3]*(2-state['x']))
            exec(self.functions('approach_target'),n)
            self.assertIsNotNone(n['approach_target']('/api/games/g',(2,0),3,1,level,
                                                     planned_retreat=True,allow_close_combat=True))
            self.assertEqual(targets,[{(1,0)},{(2,0)}])
            self.assertIs(attempts[0],attempts[1])

    def test_retreat_steps_away_from_melee_before_spending_an_escape_spell(self):
        for ranged,terrain in ((False,1),(True,1),(False,16)):
            with self.subTest(ranged=ranged,terrain=terrain):
                state=dict(area=17,x=1,y=1,health=8,maximumHealth=20,mana=1,
                           maximumMana=9,spells=[],deathReason=None,story=None)
                scene=dict(width=3,height=3,cells=[dict(terrain=terrain)]*9,
                           objects=[dict(state=[1,0],position=dict(x=0,y=2))])
                commands=[]
                def request(path,body=None,**kwargs):
                    if path.endswith('/scene'):return dict(scene=scene)
                    if body is not None:
                        commands.append(kwargs);state.update(x=2,y=0);return dict(state)
                    return dict(state=dict(state))
                n=vars(rules).copy();n.update(request=request,directions=rules.DIRECTIONS,
                    route_to=lambda *a,**k:[] if state['x']==2 else [2],
                    actor_within=lambda *a:True,ranged_actor_can_interrupt_rest=lambda *a:ranged,
                    http_request=lambda path:dict(state=dict(records={'1':bytes(34).hex()})))
                exec(self.functions('approach_target'),n)
                self.assertIsNotNone(n['approach_target']('/api/games/g',(2,0),3,3,17,
                    planned_retreat=True,allow_close_combat=True))
                self.assertEqual(commands[0].get('withdrawal',False),not ranged and terrain!=16)

    def test_early_down_stair_prefers_short_reachable_route(self):
        state=dict(area=4,x=25,y=42,deathReason=None)
        cells=[dict(terrain=1) for _ in range(64*64)]
        for x,y in ((26,47),(22,15)):cells[y*64+x]=dict(terrain=19)
        scene=dict(width=64,height=64,cells=cells,objects=[])
        selected=[]
        def approach(prefix,target,*args,**kwargs):
            selected.append(target)
            return dict(state,x=target[0],y=target[1]),scene,1
        n=vars(rules).copy();n.update(request=lambda path:dict(scene=scene,state=state),
            safer_target_order=lambda *a:[(22,15),(26,47)],
            stair_routes=lambda *a,**k:{(22,15):[1]*30,(26,47):[1]*5},
            approach_target=approach,stair_connectivity={})
        exec(self.functions('approach_stair'),n)
        n['approach_stair']('/api/games/g',4,19)
        self.assertEqual(selected,[(26,47)])

    def test_early_native_depth_training_does_not_require_level_three(self):
        for depth in (2,3):
            self.assertEqual(rules.campaign_training_target(depth,1,2,True),2)
            self.assertEqual(rules.campaign_training_target(depth,4,2,True),4)
        self.assertEqual(rules.campaign_training_target(4,1,2,True),3)
        self.assertEqual(rules.campaign_training_target(8,1,2,True),3)

    def test_blocked_townward_stairs_prioritize_clearance_from_creatures(self):
        state=dict(area=17,x=41,y=54,deathReason=None)
        cells=[{'terrain':1} for _ in range(64*64)]
        for x,y in ((44,39),(31,15)):cells[y*64+x]={'terrain':18}
        scene=dict(width=64,height=64,cells=cells,
                   objects=[dict(state=[1,0],position=dict(x=44,y=40))])
        def approach(prefix,target,*args,**kwargs):
            self.assertEqual(target,(31,15))
            return dict(state,x=31,y=15),scene,1
        n=vars(rules).copy();n.update(request=lambda path:dict(scene=scene,state=state),
            stair_routes=lambda prefix,stairs,*a,**k:{stair:None for stair in stairs},
            http_request=lambda *a:dict(state=dict(data=bytes(65536).hex())),
            campaign_town_stair_order=lambda *a:[(44,39),(31,15)],
            approach_target=approach,stair_connectivity={},graphics=bytes(0x600))
        exec(self.functions('approach_stair'),n)
        self.assertIsNotNone(n['approach_stair']('/api/games/g',17,18,prefer_town=True))

    def test_townward_route_rests_low_mana_once_before_moving_when_clear(self):
        for nearby,ranged,interrupted in ((False,False,False),(True,False,False),
                                          (False,True,False),(False,False,True)):
            with self.subTest(nearby=nearby,ranged=ranged,interrupted=interrupted):
                state=dict(area=15,x=0,y=0,health=39,maximumHealth=39,mana=3,
                           maximumMana=20,clock=0,spells=[],deathReason=None,story=None)
                rests=[]
                def rest(prefix):
                    rests.append(prefix)
                    state['clock']+=1
                    if not interrupted:state['mana']=20
                    return dict(state)
                def request(path,body=None,**kwargs):
                    if path.endswith('/scene'):return dict(scene={})
                    if body is not None:
                        state['x']=1
                        return dict(state)
                    return dict(state=dict(state))
                n=vars(rules).copy();n.update(request=request,directions=rules.DIRECTIONS,
                    route_to=lambda *a,**k:[] if state['x'] else [3],
                    actor_within=lambda *a:nearby,ranged_actor_can_interrupt_rest=lambda *a:ranged,
                    rest_for_mana=rest)
                exec(self.functions('approach_target'),n)
                self.assertIsNotNone(n['approach_target']('/api/games/g',(1,0),2,1,15,
                    planned_retreat=True,allow_close_combat=True))
                self.assertEqual(len(rests),0 if nearby or ranged else 1)

    def test_training_bolt_leaves_mana_for_a_known_recovery_spell(self):
        bolt=dict(index=7,manaCost=3,canCast=True)
        heal=dict(index=0,manaCost=2,canCast=True)
        phase=dict(index=4,manaCost=1,canCast=True)
        self.assertFalse(rules.can_cast_training_bolt([bolt,heal,phase],3))
        self.assertTrue(rules.can_cast_training_bolt([bolt,heal,phase],4))
        self.assertTrue(rules.can_cast_training_bolt([bolt,dict(heal,canCast=False)],3))
        self.assertFalse(rules.can_cast_training_bolt([heal,phase],4))

    def test_training_spell_prefers_cold_then_affordable_arrow_with_escape_reserve(self):
        spells=[dict(index=index,manaCost=cost,canCast=True) for index,cost in ((7,2),(3,1),(4,1))]
        for mana,expected in ((0,None),(1,None),(2,3),(3,7)):
            self.assertEqual(rules.training_bolt_index(spells,mana),expected)
            self.assertEqual(rules.can_cast_training_bolt(spells,mana),expected is not None)
        self.assertEqual(rules.training_bolt_index(spells[:2],1),3)
        self.assertEqual(rules.training_bolt_index([dict(spells[0],canCast=False),*spells[1:]],3),3)

    def test_training_target_uses_immunity_of_the_affordable_spell(self):
        definitions=bytearray(0x680);struct.pack_into('<H',definitions,0x672,47)
        data=bytearray(65536);struct.pack_into('<HH',data,0x412c,256,256)
        step=dict(data=data.hex(),records={'1':'0001'})
        rendered=dict(scene=dict(objects=[dict(state=[1,0],position=dict(x=3,y=2))]),
                      operations=[dict(kind=2,x=96,y=64,resourceId=47)])
        spells=[dict(index=index,manaCost=cost,canCast=True) for index,cost in ((7,2),(3,1),(4,1))]
        for mana,cold_immunity,arrow_immunity,expected in (
                (3,2,0,None),(2,2,0,(3,2)),(2,0,1,None),(3,0,1,(3,2))):
            struct.pack_into('<H',definitions,0xc7+18,cold_immunity)
            struct.pack_into('<H',definitions,0xc9+18,arrow_immunity)
            self.assertEqual(rules.visible_bolt_target(dict(x=1,y=2,mana=mana,spells=spells),
                             rendered,step,definitions),expected)

    def test_cold_bolt_selects_only_a_rendered_allowed_creature(self):
        definitions=bytearray(0x680)
        struct.pack_into('<H',definitions,0x672,47)
        objects=[dict(position=dict(x=x,y=2),state=[x,0]) for x in (2,3,4,9)]
        rendered=dict(scene=dict(objects=objects),operations=[
            dict(kind=2,x=x*32,y=64,resourceId=47 if x!=2 else 50) for x in (2,3,4,9)])
        player=dict(x=1,y=2)
        records={str(obj['state'][0]):'0001' for obj in objects}
        data=bytearray(65536)
        struct.pack_into('<hh',data,0x412c,144,96)
        step=dict(data=data.hex(),records=records)
        self.assertEqual(rules.visible_bolt_target(player,rendered,step,definitions),(3,2))
        self.assertIsNone(rules.visible_bolt_target(player,rendered,step,definitions,{(4,2)}))
        struct.pack_into('<h',data,0x412c,145)
        step['data']=data.hex()
        self.assertEqual(rules.visible_bolt_target(player,rendered,step,definitions,{(4,2)}),(4,2))
        self.assertIsNone(rules.visible_bolt_target(player,rendered,step,definitions,{(2,2),(9,2)}))
        records['4']='0002'
        struct.pack_into('<H',definitions,0x674,47)
        self.assertEqual(rules.visible_bolt_target(player,rendered,step,definitions,species_filter=2),(4,2))
        self.assertIsNone(rules.visible_bolt_target(player,rendered,step,definitions,species_filter=74))
        records['4']='0001'
        struct.pack_into('<H',definitions,0xc7+18,2)
        self.assertIsNone(rules.visible_bolt_target(player,rendered,step,definitions))


    def test_withdraw_from_close_boss_without_stepping_into_another_enemy(self):
        graphics=bytearray(0x114);graphics[0x10e]=128
        scene=dict(width=7,height=1,cells=[dict(terrain=0) for _ in range(7)],objects=[])
        self.assertEqual(rules.boss_withdrawal_step(dict(x=3,y=0),(1,0),scene,graphics),3)
        scene['objects'].append(dict(position=dict(x=5,y=0),state=[2,96]))
        self.assertIsNone(rules.boss_withdrawal_step(dict(x=3,y=0),(1,0),scene,graphics))
        self.assertIsNone(rules.boss_withdrawal_step(dict(x=6,y=0),(1,0),scene,graphics))

    def test_boss_withdrawal_favors_the_up_stair_among_safe_steps(self):
        graphics=bytearray(0x160);graphics[0x10e]=128;graphics[0x10e+4*18]=128
        scene=dict(width=7,height=5,cells=[dict(terrain=0) for _ in range(35)],objects=[])
        scene['cells'][4*7+6]={'terrain':18}
        self.assertEqual(rules.boss_withdrawal_step(dict(x=4,y=2),(2,2),scene,graphics),4)

    def test_bolt_path_clips_directional_ties_at_walls_and_actors(self):
        scene=dict(width=5,cells=[dict(terrain=0) for _ in range(15)])
        graphics=bytearray(0x114)
        graphics[0x112]=64
        scene['cells'][6]['terrain']=1
        self.assertFalse(rules.bolt_path_clear((0,0),(4,2),scene,graphics,set()))
        self.assertTrue(rules.bolt_path_clear((4,2),(0,0),scene,graphics,{(0,0)}))
        self.assertFalse(rules.bolt_path_clear((4,2),(0,0),scene,graphics,{(2,1)}))

    def test_pickup_equip_requires_free_normal_slot_not_belt_storage(self):
        dagger=dict(equipmentSlots=[4],canEquip=True)
        self.assertIsNone(rules.pickup_equipment_slot(dagger,bytes([6]),[dict(slot=2,handle=100)]))
        dagger['equipmentSlots']=[2,4]
        self.assertEqual(rules.pickup_equipment_slot(dagger,bytes([6]),[]),2)
        ring=dict(equipmentSlots=[3,8])
        self.assertEqual(rules.pickup_equipment_slot(ring,bytes([13]),[dict(slot=3,handle=100)]),8)
        self.assertIsNone(rules.pickup_equipment_slot(ring,bytes([13]),[dict(slot=3,handle=100),dict(slot=8,handle=102)]))
        self.assertEqual(rules.pickup_equipment_slot(dict(equipmentSlots=[4]),bytes([15]),[]),4)
        self.assertIsNone(rules.pickup_equipment_slot(dict(equipmentSlots=[4]),bytes([20]),[]))

    def test_public_move_comparison_stops_before_separate_acknowledgement(self):
        namespace={}
        exec(self.functions('movement_input'),namespace)
        self.assertEqual(namespace['movement_input'](5,[]),dict(action=5,acknowledge=False))
        self.assertEqual(namespace['movement_input'](9,[3]),dict(action=9,acknowledge=False,spellChoices=[3]))

    def test_retreat_stops_after_healing_death_before_reading_terminal_scene(self):
        alive=dict(area=17,health=4,mana=1,x=3,y=31,deathReason=None)
        dead=dict(alive,area=65535,health=-4,deathReason='Killed by a Walking Corpse')
        namespace=vars(rules).copy()
        scenes=iter([{'scene':{'width':4,'cells':[{'terrain':1}]*128}}])
        namespace.update(collect_floor_healing=lambda *a,**kwargs:dead,request=lambda *a:next(scenes))
        exec(self.functions('retreat_to_town'),namespace)
        self.assertIs(namespace['retreat_to_town']('/api/games/g',alive),dead)

    def depth_data(self):
        data=bytearray(65536)
        for area,depth in enumerate((0,0,0,1,2,2,3,0,0,3,3,4,4,5,5,6,6,7,7,8,8,0)):
            struct.pack_into('<H',data,0x3d88+area*36,depth)
        return data

    def test_training_null_native_registry_is_an_empty_floor(self):
        data=bytearray(65536)
        for has_cure in (False,True):
            with self.subTest(has_cure=has_cure):
                self.assertEqual(rules.training_actor_profiles(data,{},has_cure),[])
                self.assertEqual(rules.training_actor_positions(data,{},has_cure),[])

    def test_training_nonzero_registry_must_be_present_and_complete(self):
        data=bytearray(65536);struct.pack_into('<H',data,0x4eba,100)
        for records in ({},{100:b'\0\0'},{100:struct.pack('<HH',1,1)}):
            with self.subTest(records=records),self.assertRaisesRegex(ValueError,'[Tt]runcated creature registry'):
                rules.training_actor_profiles(data,records,False)
        self.assertEqual(rules.training_actor_profiles(data,{100:bytes(4)},False),[])

    def test_metadata_depth_is_not_area_and_fixed_maps_keep_native_values(self):
        data=self.depth_data()
        for area,depth,target in ((7,0,2),(8,0,2),(9,3,2),(10,3,2),(20,8,3)):
            self.assertEqual(rules.native_depth(data,area),depth)
            self.assertEqual(rules.campaign_training_target(depth,1,1,True),target)
        struct.pack_into('<H',data,0x3d88+10*36,12)
        self.assertEqual(rules.native_depth(data,10),12) # Metadata, never a hardcoded area map.
        for raw,area in ((b'',0),(data,-1),(data,22),(data,True)):
            with self.assertRaises(ValueError):rules.native_depth(raw,area)

    def test_area10_level3_training_uses_actual_depth3_without_hunting(self):
        state=dict(area=10,level=3,health=25,maximumHealth=25,mana=3,spells=[],deathReason=None)
        def request(path):return dict(state=state) if not path.endswith('/scene') else dict(scene=dict(objects=[]))
        n=vars(rules).copy();n.update(request=request,http_request=lambda *a:dict(state=dict(data=self.depth_data().hex())),
            minimum_level=1,has_player_shield=lambda *a:False,campaign_poison_requires_town=lambda *a:False,
            hunt_until_level=lambda *a:self.fail('Area10depth3 must not demand area-based level4'),json=json,os=os)
        exec(self.functions('train_current_floor','stop_campaign_readiness'),n)
        with patch.dict(os.environ,COTW_DEPTH_SCALED_TRAINING='1'):
            self.assertEqual(n['train_current_floor']('/api/games/g',10),state)

    def test_damage_erased_without_xp_stops_same_actor_after_recovery(self):
        progress=CampaignTrainingProgress();actor=(100,1,26);progress.select(actor,26,123)
        self.assertIsNone(progress.observe(123,{actor:20}))
        self.assertEqual(progress.observe(123,{actor:26}),actor)

    def test_retained_wounds_xp_gain_and_other_actor_are_not_stalls(self):
        actor=(100,1,26);other=(102,1,26);progress=CampaignTrainingProgress();progress.select(actor,26,123)
        self.assertIsNone(progress.observe(123,{actor:20,other:26}))
        self.assertIsNone(progress.observe(123,{actor:21,other:26}))
        self.assertIsNone(progress.observe(140,{actor:26,other:26}))

    def test_removed_actor_is_not_reused_handle_progress(self):
        actor=(100,1,26);progress=CampaignTrainingProgress();progress.select(actor,26,123)
        progress.observe(123,{actor:20});progress.observe(123,{})
        self.assertIsNone(progress.observe(123,{actor:26}))

    def test_only_actual_down_stair_is_guarded_not_surface_road_movement(self):
        self.assertFalse(campaign_descent_ready(9,19,2,3,3,None))
        self.assertTrue(campaign_descent_ready(9,19,2,1,3,[]))
        self.assertTrue(campaign_descent_ready(9,19,3,1,3,None))
        self.assertTrue(campaign_descent_ready(8,1,2,1,0,None))
        self.assertTrue(campaign_descent_ready(2,19,1,1,0,None))
        self.assertTrue(campaign_descent_ready(20,19,2,1,8,[]))
        self.assertFalse(campaign_descent_ready(20,19,2,1,8,[(4,5)]))
        self.assertFalse(campaign_descent_ready(20,19,2,1,8,None))

    def functions(self,*names):
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        nodes=[n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef) and n.name in names]
        return compile(ast.Module(body=nodes,type_ignores=[]),'<actual-campaign-boundary>','exec')

    def test_failed_comparison_retains_exact_request_and_separate_paint_provenance(self):
        import tempfile
        before=rules.PaintHostState(dict(data='before'),dict(clientRect=[0,0,32,32],dirtyRects=[[0,0,32,32]]))
        after=rules.PaintHostState(dict(data='after'),dict(clientRect=[0,0,32,32],dirtyRects=[]))
        evidence=dict(effectiveRequest=dict(operation='mana-rest',input={},state=dict(before),paintContext=before.paint_host),
                      native=dict(paintContract=dict(afterHost=before.paint_host)),managed=dict(paintHost=after.paint_host))
        def mismatch(*args,**kwargs):
            self.assertEqual(n['step_comparison_diagnostic'],{})
            n['step_comparison_diagnostic'].update(evidence)
            raise AssertionError('Pending paint region mismatch')
        n=dict(json=json,os=os,Path=Path,step_comparison_diagnostic=dict(native="previous step"),_compare_public_step=mismatch)
        exec(self.functions('compare_public_step'),n)
        with tempfile.TemporaryDirectory() as directory:
            path=Path(directory)/'step-failure.json'
            with patch.dict(os.environ,COTW_STEP_FAILURE_PATH=str(path)):
                with self.assertRaisesRegex(AssertionError,'Pending paint'):
                    n['compare_public_step']('mana-rest',{},before,expected_state=after)
                saved=json.loads(path.read_text())
                self.assertEqual(saved['effectiveRequest'],evidence['effectiveRequest'])
                self.assertEqual(saved['native'],evidence['native'])
                self.assertEqual(saved['managed'],evidence['managed'])
                self.assertEqual(saved['beforePaintHost'],before.paint_host)
                self.assertEqual(saved['publicAfterPaintHost'],after.paint_host)
                self.assertEqual(saved['publicAfterStep'],dict(after))
                path.unlink();n['_compare_public_step']=lambda *a,**kw:dict(status='ok')
                n['compare_public_step']('mana-rest',{},before,expected_state=after)
                self.assertFalse(path.exists())

    def test_townward_route_keeps_its_step_under_low_health_and_compares_death(self):
        for townward,dies in ((False,False),(True,False),(True,True)):
            with self.subTest(townward=townward,dies=dies):
                state=dict(area=3,x=1,y=1,level=1,health=1,maximumHealth=14,mana=0,
                           maximumMana=2,spells=[],bag=[],story=None,deathReason=None,message='')
                cells=[dict(terrain=2) for _ in range(64)];cells[10]['terrain']=18
                scene=dict(width=8,height=8,cells=cells,objects=[dict(position=dict(x=3,y=2),state=[1,0])])
                data=self.depth_data();struct.pack_into('<H',data,0x96,3)
                actions=[];comparisons=[]
                def http(path,body=None,*args):
                    if '/__dev/' in path:return dict(state=dict(data=data.hex(),records={'1':bytes(34).hex()}))
                    if path.endswith('/scene'):return dict(scene=scene)
                    if body is None:return dict(state=dict(state))
                    self.assertTrue(path.endswith('/move'))
                    action=body['action'];actions.append(action)
                    dx,dy=rules.DIRECTIONS[(action-42 if action>42 else action)-1]
                    state.update(x=state['x']+dx,y=state['y']+dy)
                    if dies:state['deathReason']='test death'
                    return dict(state)
                def route(prefix,target,*args,**kwargs):
                    if isinstance(target,set):return [5] # Generic flight competes with the stair route.
                    return [] if (state['x'],state['y'])==target else [3]
                def compare(operation,inputs,*args,**kwargs):
                    comparisons.append((operation,inputs));return dict(status='test-comparator',randomDraws=0)
                n=vars(rules).copy();n.update(http_request=http,route_to=route,json=json,os=os,directions=rules.DIRECTIONS,
                    has_timed_effect=lambda *a:False,has_player_shield=lambda *a:False,
                    actor_within=lambda *a:True,cast_magic_arrow_at_adjacent_actor=lambda *a:dict(state),
                    checkpoint_floor=lambda *a:None,campaign_town_stair_order=lambda d,l,r,c:list(r),
                    compare_public_step=compare,movement_input=lambda action,choices:dict(action=action),
                    minimum_level=1,church_visits={},church_visit_session=None,
                    stair_connectivity={},death_comparisons=[],graphics=bytes(0x600))
                exec(self.functions('request','reset_church_visit_session','approach_target','approach_stair','stair_routes'),n)
                with patch.dict(os.environ,COTW_FIGHT_ADJACENT_FIRST='0'):
                    result=n['approach_stair']('/api/games/g',3,18,prefer_town=townward)
                self.assertEqual(actions,[3] if townward else [47])
                if townward and not dies:self.assertEqual((result[0]['x'],result[0]['y']),(2,1))
                else:self.assertIsNone(result)
                self.assertEqual(comparisons,[('queued-movement',dict(action=3))] if dies else [])

    def test_down_stair_refuses_before_post_and_records_named_readiness(self):
        state=dict(area=20,x=0,y=0,level=2,health=25,maximumHealth=25,mana=3,spells=[])
        calls=[];events=[]
        def http(path,body=None,*args):
            calls.append((path,body))
            if '/__dev/' in path:return dict(state=dict(data=self.depth_data().hex()))
            if path.endswith('/scene'):return dict(scene=dict(width=1,cells=[dict(terrain=19)],objects=[]))
            return dict(state=state)
        class Recorder:
            def append(self,event):events.append(event)
        n=vars(rules).copy();n.update(http_request=http,has_timed_effect=lambda *a:False,
            has_player_shield=lambda *a:False,minimum_level=1,json=json,os=os,campaign_recorder=Recorder(),
            church_visits={},church_visit_session=None,training_actor_positions=lambda *a:[(4,5)])
        exec(self.functions('request','stop_campaign_readiness','reset_church_visit_session'),n)
        with patch.dict(os.environ,COTW_DEPTH_SCALED_TRAINING='1'):
            with self.assertRaisesRegex(SystemExit,'below-depth-target'):
                n['request']('/api/games/g/move',dict(action=10))
        self.assertFalse(any(body is not None for _,body in calls))
        self.assertEqual(events[0]['reason'],'below-depth-target-before-dungeon-descent')

    def test_down_stair_rechecks_eligibility_after_safe_targets_are_exhausted(self):
        class PassedGate(Exception):pass
        state=dict(area=20,x=0,y=0,level=2,health=25,maximumHealth=25,mana=3,spells=[])
        targets=[];checks=[];calls=[]
        def http(path,body=None,*args):
            calls.append((path,body))
            if '/__dev/' in path:return dict(state=dict(data=self.depth_data().hex()))
            if path.endswith('/scene'):return dict(scene=dict(width=1,cells=[dict(terrain=19)],objects=[]))
            return dict(state=state)
        def eligible(prefix,current):checks.append((prefix,current));return list(targets)
        def reached_next_policy(*args):raise PassedGate()
        n=vars(rules).copy();n.update(http_request=http,has_timed_effect=lambda *a:False,
            has_player_shield=lambda *a:False,minimum_level=1,json=json,os=os,
            training_actor_positions=eligible,should_cast_campaign_shield=reached_next_policy,
            church_visits={},church_visit_session=None)
        exec(self.functions('request','stop_campaign_readiness','reset_church_visit_session'),n)
        with patch.dict(os.environ,COTW_DEPTH_SCALED_TRAINING='1'):
            with self.assertRaises(PassedGate):n['request']('/api/games/g/move',dict(action=10))
            targets.append((4,5))
            with self.assertRaisesRegex(SystemExit,'below-depth-target'):
                n['request']('/api/games/g/move',dict(action=10))
        self.assertEqual(len(checks),2)
        self.assertFalse(any(body is not None for _,body in calls))

    def training_namespace(self,area,actors,eligible_targets,reachable=False):
        state=dict(area=area,level=1,health=25,maximumHealth=25,mana=3,spells=[],deathReason=None)
        def request(path):return dict(state=state) if not path.endswith('/scene') else dict(scene=dict(objects=actors))
        checks=[]
        def eligible(prefix,current):checks.append(current);return eligible_targets
        n=vars(rules).copy();n.update(request=request,http_request=lambda *a:dict(state=dict(data=self.depth_data().hex())),
            minimum_level=1,has_player_shield=lambda *a:False,campaign_poison_requires_town=lambda *a:False,
            hunt_until_level=lambda *a:(state,1,False),training_actor_positions=eligible,
            has_reachable_training_target=lambda *a:reachable,json=json,os=os)
        exec(self.functions('train_current_floor','stop_campaign_readiness'),n)
        return state,n,checks

    def test_optional_level_five_training_does_not_repeat_healthy_unreachable_floor(self):
        for required,reachable,depth,passes in ((None,False,3,True),(5,False,3,False),
                (None,True,3,False),(None,False,13,False)):
            with self.subTest(required=required,reachable=reachable,depth=depth):
                state,n,_=self.training_namespace(10,[dict(state=[0,1],position=dict(x=4,y=5)),
                    dict(state=[0,2],position=dict(x=8,y=9))],[(4,5)],reachable)
                state.update(level=4,health=32,maximumHealth=32,mana=14,maximumMana=15,
                             spells=[dict(index=7,canCast=True,manaCost=2)])
                def check_route(prefix,current,targets,excluded=()):
                    self.assertEqual(set(targets),{(4,5)})
                    self.assertEqual(set(excluded),{(x,y) for x in range(6,11) for y in range(7,12)})
                    return reachable
                n.update(native_depth=lambda *a:depth,has_reachable_training_target=check_route)
                with patch.dict(os.environ,COTW_DEPTH_SCALED_TRAINING='1'):
                    if passes:self.assertIs(n['train_current_floor']('/api/games/g',10,required),state)
                    else:
                        with self.assertRaisesRegex(SystemExit,'below-depth-target'):
                            n['train_current_floor']('/api/games/g',10,required)

    def test_requested_training_recovery_returns_to_town_even_at_full_health(self):
        state,n,_=self.training_namespace(17,[dict(state=[0,1])],[(4,5)])
        state['wallet']=0;arrivals=[]
        n.update(hunt_until_level=lambda *a:(state,1,True),actor_within=lambda *a:False,
                 retreat_to_town=lambda prefix,current:arrivals.append(current) or dict(state,area=7))
        with self.assertRaises(SystemExit) as stopped:n['train_current_floor']('/api/games/g',17)
        self.assertEqual(stopped.exception.code,0)
        self.assertEqual(arrivals,[state])

    def test_critical_training_retreat_uses_recovery_town_after_early_floors(self):
        for area in (3,17):
            with self.subTest(area=area):
                state,n,_=self.training_namespace(area,[dict(state=[0,1])],[(4,5)])
                state.update(health=4,maximumHealth=22,wallet=0)
                arrivals=[]
                town=dict(state,area=7,health=10)
                n.update(actor_within=lambda *a:True,
                         retreat_to_town=lambda prefix,current:(arrivals.append(current) or town))
                with self.assertRaises(SystemExit) as stopped:
                    n['train_current_floor']('/api/games/g',area)
                self.assertEqual(stopped.exception.code,0)
                self.assertEqual(arrivals,[state])

    def test_training_below_target_completes_only_after_current_safe_targets_are_exhausted(self):
        for area in (2,20):
            for actors in ([],[dict(state=[0,1])]):
                with self.subTest(area=area,actors=bool(actors)):
                    state,n,checks=self.training_namespace(area,actors,[])
                    with patch.dict(os.environ,COTW_DEPTH_SCALED_TRAINING='1'):
                        self.assertIs(n['train_current_floor']('/api/games/g',area),state)
                    self.assertEqual(checks,[state])

    def test_training_eligible_but_unreachable_remains_an_explicit_limitation(self):
        for area in (2,7,8,9,20):
            with self.subTest(area=area):
                state,n,checks=self.training_namespace(area,[dict(state=[0,1])],[(4,5)])
                with patch.dict(os.environ,COTW_DEPTH_SCALED_TRAINING='1'):
                    with self.assertRaisesRegex(SystemExit,'training-exhausted-below-depth-target'):
                        n['train_current_floor']('/api/games/g',area)
                self.assertEqual(checks,[state])

    def test_training_reachable_targets_do_not_count_as_exhausted(self):
        state,n,_=self.training_namespace(2,[dict(state=[0,1])],[(4,5)],reachable=True)
        with self.assertRaisesRegex(RuntimeError,'Eligible creature targets remain'):
            n['train_current_floor']('/api/games/g',2)

    def test_area9_and10_level3_pass_actual_down_stair_readiness_gate(self):
        class PassedGate(Exception):pass
        for area in (9,10):
            state=dict(area=area,x=0,y=0,level=3,health=25,maximumHealth=25,mana=3,spells=[])
            def http(path,body=None,*args):
                if '/__dev/' in path:return dict(state=dict(data=self.depth_data().hex()))
                if path.endswith('/scene'):return dict(scene=dict(width=1,cells=[dict(terrain=19)],objects=[]))
                return dict(state=state)
            def reached_next_policy(*args):raise PassedGate()
            n=vars(rules).copy();n.update(http_request=http,has_timed_effect=lambda *a:False,
                has_player_shield=lambda *a:False,minimum_level=1,json=json,os=os,
                should_cast_campaign_shield=reached_next_policy,church_visits={},church_visit_session=None)
            exec(self.functions('request','stop_campaign_readiness','reset_church_visit_session'),n)
            with patch.dict(os.environ,COTW_DEPTH_SCALED_TRAINING='1'),self.assertRaises(PassedGate):
                n['request']('/api/games/g/move',dict(action=10))

    def test_exhausted_training_does_not_return_to_descent_caller(self):
        state=dict(area=20,level=2,health=25,maximumHealth=25,mana=3,spells=[],deathReason=None)
        def request(path):return dict(state=state) if not path.endswith('/scene') else dict(scene=dict(objects=[]))
        n=vars(rules).copy();n.update(request=request,http_request=lambda *a:dict(state=dict(data=self.depth_data().hex())),minimum_level=1,
            has_player_shield=lambda *a:False,campaign_poison_requires_town=lambda *a:False,hunt_until_level=lambda *a:(state,256,False),
            json=json,os=os)
        exec(self.functions('train_current_floor','stop_campaign_readiness'),n)
        with self.assertRaisesRegex(SystemExit,'training-budget-exhausted'):
            n['train_current_floor']('/api/games/g',20)

    def test_hunter_requests_recovery_without_spinning_when_filtered_targets_are_blocked(self):
        state=dict(area=17,level=2,health=20,maximumHealth=20,mana=0,maximumMana=9,
                   x=8,y=32,deathReason=None,story=None,spells=[])
        actor=dict(index=1,state=[1,0],position=dict(x=8,y=39))
        scene=dict(width=64,height=64,objects=[actor]);checks=[]
        def reachable(prefix,current,targets,excluded):
            checks.append((targets,excluded));return False
        n=vars(rules).copy();n.update(request=lambda path:dict(scene=scene,state=state),
            directions=rules.DIRECTIONS,training_actor_state=lambda *a:(bytes(65536),{},False),
            eligible_training_actor_profiles=lambda *a:[((8,39),1,1)],
            safer_training_target_order=lambda *a:[(8,39)],has_player_shield=lambda *a:False,
            actor_within=lambda *a:False,ranged_actor_can_interrupt_rest=lambda *a:False,
            can_rest_for_health=lambda *a:False,should_rest_for_mana=lambda *a:False,
            route_to=lambda *a,**k:None,search_secret_route=lambda *a,**k:False,
            fight_route_blocker=lambda *a,**k:False,has_reachable_training_target=reachable,json=json)
        exec(self.functions('hunt_until_level'),n)
        self.assertEqual(n['hunt_until_level']('/api/games/g',17,3),(state,0,True))
        self.assertEqual(checks,[([(8,39)],set())])

    def test_hunter_replans_when_target_becomes_reachable(self):
        state=dict(area=17,level=2,health=19,maximumHealth=19,mana=0,maximumMana=9,
                   x=8,y=32,deathReason=None,story=None,spells=[])
        actor=dict(index=1,state=[1,0],position=dict(x=8,y=39))
        scene=dict(width=64,height=64,objects=[actor])
        data=bytes(65536)
        def request(path,*args,**kwargs):
            return dict(scene=scene) if path.endswith('/scene') else dict(state=state)
        def now_reachable(*args):
            state['level']=3
            return True
        n=vars(rules).copy()
        n.update(request=request,directions=rules.DIRECTIONS,training_actor_state=lambda *a:(data,{},False),
                 eligible_training_actor_profiles=lambda *a:[((8,39),1,1)],
                 safer_training_target_order=lambda *a:[(8,39)],
                 has_player_shield=lambda *a:False,actor_within=lambda *a:False,
                 ranged_actor_can_interrupt_rest=lambda *a:False,
                 can_rest_for_health=lambda *a:False,should_rest_for_mana=lambda *a:False,route_to=lambda *a,**k:None,
                 search_secret_route=lambda *a,**k:False,fight_route_blocker=lambda *a,**k:False,
                 has_reachable_training_target=now_reachable,json=json)
        exec(self.functions('hunt_until_level'),n)
        self.assertEqual(n['hunt_until_level']('/api/games/g',17,3)[1],1)

    def test_hunter_keeps_escape_mana_when_a_failed_fight_recovers_at_low_health(self):
        state=dict(area=17,level=2,x=11,y=20,health=8,maximumHealth=20,mana=2,
                   deathReason=None,story=None,spells=[dict(index=4,manaCost=1,canCast=True)])
        data=bytearray(65536);struct.pack_into('<i',data,0x4d06,17);struct.pack_into('<H',data,0x4eba,102)
        records={102:struct.pack('<HHHH',2,2,100,104)}
        for handle,species,hp,x,y in ((100,17,33,10,17),(104,0,36,4,39)):
            raw=bytearray(34);raw[1]=species;struct.pack_into('<hh',raw,2,hp,hp)
            raw[22:24]=bytes((y,x));struct.pack_into('<H',raw,28,handle);records[handle]=bytes(raw)
        progress=CampaignTrainingProgress();progress.select((100,17,33),33,17)
        progress.observe(17,{(100,17,33):10,(104,0,36):36})
        scene=dict(objects=[dict(state=[100,0],position=dict(x=10,y=17))])
        n=vars(rules).copy();n.update(request=lambda path:dict(scene=scene,state=state),
            training_actor_state=lambda *a:(bytes(data),records,False),CampaignTrainingProgress=lambda:progress,
            ranged_actor_can_interrupt_rest=lambda *a:False,
            cast_phase_door=lambda *a:self.fail('Training spent the escape reserve after losing all damage.'),json=json)
        exec(self.functions('hunt_until_level'),n)
        self.assertEqual(n['hunt_until_level']('/api/games/g',17,3),(state,0,True))

    def test_hunter_stops_before_reengaging_actor_whose_damage_was_erased(self):
        import struct
        state=dict(area=9,level=2,health=25,mana=3,deathReason=None,story=None)
        data=bytearray(65536);struct.pack_into('<i',data,0x4d06,123);struct.pack_into('<H',data,0x4eba,102)
        actor=bytearray(38);actor[1]=1;struct.pack_into('<hh',actor,2,26,26);actor[22:24]=bytes((5,6))
        records={102:struct.pack('<HHH',1,1,100),100:bytes(actor)}
        progress=CampaignTrainingProgress();progress.select((100,1,26),26,123);progress.observe(123,{(100,1,26):20})
        calls=[]
        def request(path,body=None):
            calls.append((path,body))
            if path.endswith('/scene'):return dict(scene=dict(objects=[dict(state=[0,1],position=dict(x=6,y=5))]))
            return dict(state=state)
        n=vars(rules).copy();n.update(request=request,CampaignTrainingProgress=lambda:progress,
            training_actor_state=lambda *a:(bytes(data),records,False),json=json)
        exec(self.functions('hunt_until_level','stop_campaign_readiness'),n)
        with self.assertRaisesRegex(SystemExit,'same-target-damage-reset-without-xp'):
            n['hunt_until_level']('/api/games/g',9,3)
        self.assertFalse(any(body is not None for _,body in calls))
