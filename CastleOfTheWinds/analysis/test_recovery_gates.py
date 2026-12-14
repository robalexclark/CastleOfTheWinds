"""Small regressions for the recovery gates; no game captures are generated."""
import copy
import gzip
import ast
import io
import json
import os
import struct
import sys
import unittest
import subprocess
import tempfile
from pathlib import Path
from unittest.mock import patch
import validate_recovery
from campaign_route_rules import transition_handle_maps, PaintHostState, paint_comparison_context, require_same_paint_host, exact_rectangle_union
import check_recovery_ledger
import check_recovery_admissions
from test_town_recovery_integration import TownRecoveryIntegrationTest
import accept_episode_one_ending as ending_acceptance
from accept_episode_one_ending import has_native_matched_death, validate_attempt_slot
from check_public_save_restart import require_inactive_caches_preserved
from campaign_route_rules import actor_safe, adjacent_actor_action, armor_protection_bonus, can_rest_for_health, campaign_church_service, campaign_depth_target_reached, campaign_phase_door_position_is_new, campaign_recovery_funding_target, campaign_recovery_item_types, campaign_training_target, campaign_town_stair_order, cached_town_route_lengths, town_return_connectors, canonicalize_record_handles, choose_armor_upgrade, choose_empty_protection_upgrade, choose_retreat_action, choose_secret_route, floor_item_tiles, has_poison_attack_descriptor, has_player_shield, has_timed_effect, is_container_record, is_mana_restoration_item, native_comparison_clock_matches, nearest_campaign_target_order, nearest_target_order, normalize_actor_refresh_latch, normalize_native_bitmap_handles, normalize_native_key_bindings, normalize_timed_queue_tail, retain_campaign_target, route_prefix_to_actor, safer_target_order, safer_training_target_order, secret_door_search_positions, should_cast_campaign_heal, should_cast_campaign_phase_door, should_cast_campaign_shield, should_checkpoint_floor, should_checkpoint_progress, should_refresh_final_floor, should_replace_campaign_checkpoint, should_retreat_for_poison, should_rest_for_mana, training_actor_positions
from check_recovery_ledger import ROOT, validate, validate_custom_handler_reservation, validate_manticore_viewport_bypass_reservation, validate_world_effect_7c_reservation, validate_world_effect_7c_explicit_species_reservation, validate_effect_23_27_reservation, validate_effect_28_2d_reservation, validate_world_effect_7d_reservation, validate_rune_return_expiry_reservation, validate_reservation, validate_reserved_literals, validate_thief_escape_reservation, validate_thief_escape_topology_reservation, validate_thief_escape_fallback_reservation, validate_clock_rebase_reservation, validate_calendar_rollover_reservation, validate_custom_due_reservation
from check_recovery_admissions import candidates, guards, check_admissions, check_guards, check_new_guards, check_scoped_ranges, check_migrations, check_record_admissions, check_episode_one_item_admissions


class RecoveryGatesTest(unittest.TestCase):
    def test_native_driver_test_methods_are_not_shadowed(self):
        tree=ast.parse((ROOT/'analysis/test_turn_driver.py').read_text())
        for node in ast.walk(tree):
            if not isinstance(node,ast.ClassDef):continue
            names=[child.name for child in node.body if isinstance(child,(ast.FunctionDef,ast.AsyncFunctionDef)) and child.name.startswith('test_')]
            self.assertEqual(len(names),len(set(names)),f'Duplicate native test method in {node.name}')

    def test_semantic_review_rejects_stale_omitted_duplicate_and_unresolved_sources(self):
        import hashlib
        sources={'Runtime/Game.cs':b'original'}
        review=dict(schemaVersion=1,episode=1,reviewComplete=False,files=[dict(path='Runtime/Game.cs',
            sha256=hashlib.sha256(b'original').hexdigest(),review='reviewed',notes='Full source review')],findings=[])
        check_recovery_admissions.check_semantic_review(review,sources)
        for changed in ({'Runtime/Game.cs':b'changed'},dict(sources,New=b'new'),{}):
            with self.assertRaises(ValueError):check_recovery_admissions.check_semantic_review(review,changed)
        duplicate=copy.deepcopy(review);duplicate['files']*=2
        with self.assertRaises(ValueError):check_recovery_admissions.check_semantic_review(duplicate,sources)
        for partial in (True,False):
            incomplete=copy.deepcopy(review);incomplete['reviewComplete']=True
            if partial:incomplete['files'][0]['review']='partial'
            else:incomplete['findings']=[dict(open=True,isAdmission=True)]
            with self.assertRaises(ValueError):check_recovery_admissions.check_semantic_review(incomplete,sources)

    def test_browser_load_preserves_modal_ownership_and_stages_handoff(self):
        script = r"""
const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
const source=fs.readFileSync(process.argv[1],'utf8');
const c={moving:false,sessionStarting:false,state:null,id:'old',message:{textContent:''},calls:0,budget(){}};
c.storyBlocksMain=()=>!!c.state?.storyBlocking;c.draw=()=>{};c.focusGame=()=>{};
c.attach=async data=>{assert.equal(c.moving,true);c.id=data.id;c.state=data.state;};
vm.createContext(c);vm.runInContext(source.split('\n').filter(line=>line.startsWith('function loadBlocked(')||line.startsWith('async function loadSave(')).join('\n'),c);
const input=()=>({files:[{size:32}],disabled:false,value:'chosen'});
(async()=>{
 for(const field of ['highScores','storyReview','characterDetails','spellMenu','gameplayOptions','nameObject','quantitySelection','purchase','selectionConfirmation','identification','junkSale','spellChoice','ending','bankDeposit','church','storyBlocking']){
  c.state={[field]:{}};c.request=()=>{throw Error('Blocked load dispatched');};
  assert.equal(!!c.loadBlocked(),true,field);await c.loadSave(input());
 }
 c.state={casting:{phase:'animation'}};assert.equal(!!c.loadBlocked(),true);
 for(const target of [{door:{action:11}},{door:{action:22}},{examine:{}},{disarm:{}},{casting:{phase:'target'}}]){
  c.state=target;assert.equal(!!c.loadBlocked(),false);
  await c.loadSave({files:[],value:''});assert.equal(c.state,target);assert.equal(c.moving,false);
 }
 let release;c.state={door:{action:11}};const old=c.state;
 c.request=(url,options)=>{c.calls++;assert.equal(url,'/api/games/load?currentGameId=old');assert.equal(options.body.size,32);return new Promise(resolve=>release=resolve);};
 const file=input(),pending=c.loadSave(file);assert.equal(c.moving,true);assert.equal(file.disabled,true);assert.equal(c.state,old);
 await c.loadSave(input());assert.equal(c.calls,1);
 release({id:'new',state:{area:3}});await pending;
 assert.equal(c.id,'new');assert.equal(c.state.area,3);assert.equal(c.moving,false);assert.equal(file.disabled,false);assert.equal(file.value,'');
 c.state={examine:{}};const retained=c.state;c.request=async()=>{throw Error('Invalid native save');};await c.loadSave(input());
 assert.equal(c.state,retained);assert.equal(c.moving,false);assert.equal(c.message.textContent,'Invalid native save');
 c.request=()=>{throw Error('Oversized file dispatched');};const oversized=input();oversized.files[0].size=1048577;
 await c.loadSave(oversized);assert.equal(c.state,retained);assert.match(c.message.textContent,/1 MiB/);
})().catch(error=>{console.error(error);process.exitCode=1;});
"""
        subprocess.run(['node','-e',script,str(ROOT/'wwwroot/play.js')],check=True,cwd=ROOT)

    def test_missing_resource_manifests_use_reader_without_replacing_existing_cache(self):
        with tempfile.TemporaryDirectory() as directory,patch.object(validate_recovery,'ROOT',Path(directory)):
            root=Path(directory);existing=root/'recovered/episode-1/manifest.json'
            existing.parent.mkdir(parents=True);existing.write_bytes(b'existing resource metadata')
            calls=[]
            def export(name,command):
                calls.append((name,command));self.assertEqual(command[-2],'--export-manifests')
                for episode in (1,2):
                    path=Path(command[-1])/f'episode-{episode}/manifest.json'
                    path.parent.mkdir(parents=True);path.write_bytes(f'episode{episode}'.encode())
            validate_recovery.ensure_original_resource_manifests(export)
            self.assertEqual(existing.read_bytes(),b'existing resource metadata')
            self.assertEqual((root/'recovered/episode-2/manifest.json').read_bytes(),b'episode2')
            validate_recovery.ensure_original_resource_manifests(export)
            self.assertEqual(len(calls),1)

    def test_fountain_inventory_requires_all_native_slots_and_current_source(self):
        from audit_effect_dispatch import SOURCE, fountain_inventory
        native=fountain_inventory(SOURCE.read_bytes())
        self.assertEqual([sum(row['category']==category for row in native) for category in (5,9)],[23,27])
        entry=next(e for e in json.loads((ROOT/'analysis/recovery/episode-1-ledger.json').read_text())['entries'] if e['id']=='e1-fountain-command')
        check_recovery_ledger.validate_fountain_inventory(entry,native)
        for mutation in ('missing-slot','changed-descriptor','missing-source','stale-source','false-general'):
            changed=copy.deepcopy(entry)
            if mutation=='missing-slot':changed['tableCases'].pop()
            elif mutation=='changed-descriptor':changed['tableCases'][10]['effect']+=1
            elif mutation=='missing-source':changed['sourceBindings'].pop('Runtime/LevelWorld.cs')
            elif mutation=='stale-source':changed['sourceBindings']['Runtime/LevelWorld.cs']='0'*64
            else:changed['status']='general'
            with self.subTest(mutation=mutation),self.assertRaises(ValueError):
                check_recovery_ledger.validate_fountain_inventory(changed,native)

    def test_room_inventory_accounts_for_actual_native_callers(self):
        from audit_effect_dispatch import SOURCE, room_inventory
        native=room_inventory(SOURCE.read_bytes())
        self.assertEqual(len(native['definitions']),23)
        self.assertEqual(len(native['shapes']),14)
        self.assertEqual([(row['level'],row['definitions']) for row in native['fixedTables'] if row['definitions']],
                         [(6,[18]),(10,[9]),(13,[2]),(15,[22]),(17,[18]),(20,[0])])
        entry=next(row for row in self.ledger['entries'] if row['id']=='e1-level-cache-transition')
        check_recovery_ledger.validate_room_inventory(entry,native)
        for mutation in ('omit','shape','caller','unowned','general','missing-source','stale'):
            changed=copy.deepcopy(entry)
            if mutation=='omit':changed['roomTableInventory']['definitions'].pop()
            elif mutation=='shape':changed['roomTableInventory']['definitions'][19]['shape']=0
            elif mutation=='caller':changed['roomTableInventory']['fixedTables'][7]['definitions']=[19]
            elif mutation=='unowned':changed['roomTableInventory']['definitions'][19]['missingOperations']=[]
            elif mutation=='general':changed['roomTableInventory']['definitions'][19].update(status='general',missingOperations=[])
            elif mutation=='missing-source':del changed['sourceBindings']['Runtime/SpecialRoomBuilder.cs']
            else:changed['sourceBindings']['Runtime/SpecialRoomBuilder.cs']='0'*64
            with self.subTest(mutation=mutation),self.assertRaises(ValueError):
                check_recovery_ledger.validate_room_inventory(changed,native)

    def test_guard_annotation_does_not_change_admission_but_code_still_does(self):
        before='if (image.Sha256 != "'+'a'*64+'") throw new NotSupportedException();'
        after=before+' // recovery-guard: e1-level-cache-transition'
        check_admissions({'Runtime/Example.cs':[after]},{'Runtime/Example.cs':[before]})
        with self.assertRaises(ValueError):
            check_admissions({'Runtime/Example.cs':[after.replace('a'*64,'b'*64)]},{'Runtime/Example.cs':[before]})

    def test_native_item_factory_inventory_requires_every_owned_case(self):
        from audit_effect_dispatch import SOURCE, factory_inventory
        entry=next(row for row in json.loads((ROOT/'analysis/recovery/episode-1-ledger.json').read_text())['entries']
                   if row['id']=='e1-item-factory-dispatch')
        native=factory_inventory(SOURCE.read_bytes())
        self.assertEqual([row['kind'] for row in native],list(range(1,21)))
        self.assertEqual(native[16]['nativeEntry'],'1070:0e92')
        self.assertEqual(native[18]['nativeEntry'],'1070:12d4')
        check_recovery_ledger.validate_factory_dispatch(entry,native)
        mutations=[]
        for mutation in ('missing','duplicate','wrong-target','wrong-callee','missing-operation','bad-status','empty-implementation','bad-implementation','bool-kind','unnamed-operation','unproved-general','unproved-parent'):
            changed=copy.deepcopy(entry)
            if mutation=='missing':changed['dispatchCases'].pop()
            elif mutation=='duplicate':changed['dispatchCases'][1]=copy.deepcopy(changed['dispatchCases'][0])
            elif mutation=='wrong-target':changed['dispatchCases'][0]['target']='0000'
            elif mutation=='wrong-callee':changed['dispatchCases'][0]['nativeEntry']='1070:ffff'
            elif mutation=='missing-operation':changed['dispatchCases'][16]['missingOperations']=[]
            elif mutation=='bad-status':changed['dispatchCases'][16]['status']='verified'
            elif mutation=='empty-implementation':changed['dispatchCases'][16]['implementation']=''
            elif mutation=='bad-implementation':changed['dispatchCases'][16]['implementation']=42
            elif mutation=='bool-kind':changed['dispatchCases'][0]['kind']=True
            elif mutation=='unnamed-operation':changed['dispatchCases'][16]['missingOperations']=['Another shape is needed']
            elif mutation=='unproved-parent':changed.update(status='general',missingOperations=[])
            else:changed['dispatchCases'][16].update(status='general',missingOperations=[])
            mutations.append((mutation,changed))
        for label,changed in mutations:
            with self.subTest(mutation=label),self.assertRaises(ValueError):
                check_recovery_ledger.validate_factory_dispatch(changed,native)
        with self.assertRaises(ValueError):check_recovery_ledger.validate_factory_dispatch(entry,[])
        changed=copy.deepcopy(entry);changed['sourceBindings']['Runtime/GeneratedItemFactory.cs']='0'*64
        with self.assertRaises(ValueError):check_recovery_ledger.validate_factory_dispatch(changed,native)
        changed=copy.deepcopy(entry);changed['sourceBindings']={}
        with self.assertRaises(ValueError):check_recovery_ledger.validate_factory_dispatch(changed,native)

    def test_item_factory_callees_require_original_segment_relocations(self):
        import audit_effect_dispatch as audit
        segment,relocations=audit.native_segment(audit.SOURCE.read_bytes(),13)
        with patch.object(audit,'native_segment',return_value=(segment,[])),self.assertRaises(ValueError):
            audit.factory_inventory(b'')
        damaged=bytearray(segment);damaged[0x898+14]=0x90
        with patch.object(audit,'native_segment',return_value=(damaged,relocations)),self.assertRaises(ValueError):
            audit.factory_inventory(b'')

    def test_movement_trap_transition_compares_logical_allocations_without_hiding_changes(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        function=next(node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef)
                      and node.name=='_compare_public_step')
        namespace=globals().copy()
        namespace.update(ANALYSIS=ROOT/'analysis',test_now='1993-08-07T14:22:09+00:00',
                         step_comparison_diagnostic={},
                         prepare_target_comparison_state=lambda operation,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-transition-comparator>','exec'),namespace)
        before=bytearray(65536);struct.pack_into('<H',before,0x96,19)
        state=dict(data=before.hex(),records={'24576':bytes(8).hex()},nextHandle=24578)
        def response(handle,area=20,payload=bytes(8)):
            data=bytearray(before);struct.pack_into('<H',data,0x96,area)
            struct.pack_into('<H',data,0x4962,handle)
            output=dict(data=data.hex(),records={**state['records'],str(handle):payload.hex()},nextHandle=handle+2)
            return dict(state=output,result=0,randomDraws=[],messages=['You fall through a trap door!'],
                        evidenceReads=[],unsupported=None)
        native=response(0x6100);managed=response(0x6200)
        def compare(n,m,public=None):
            outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in (n,m)]
            with patch.object(subprocess,'run',side_effect=outputs):
                return namespace['_compare_public_step']('queued-movement',{'action':5},state,
                                                        expected_state=public)
        self.assertEqual(compare(native,managed,managed['state'])['status'],'native-managed-public-match')
        with self.assertRaisesRegex(AssertionError,'gameplay-data mismatch'):
            compare(response(0x6100,area=19),response(0x6200,area=19))
        with self.assertRaisesRegex(AssertionError,'logical-record mismatch'):
            compare(native,response(0x6200,payload=bytes((0,0,0,0,1,0,0,0))))
        missing=copy.deepcopy(managed);del missing['state']['records'][str(0x6200)]
        with self.assertRaisesRegex(AssertionError,'retained record count mismatch'):
            compare(native,missing)
        wrong_public=copy.deepcopy(managed['state']);wrong_public['nextHandle']+=2
        with self.assertRaisesRegex(AssertionError,'public allocator mismatch'):
            compare(native,managed,wrong_public)

    def test_inventory_transfers_supply_animation_clock_for_due_creatures(self):
        source = (ROOT / 'analysis/check_dungeon_entry_http.py').read_text()
        function = next(node for node in ast.parse(source).body if isinstance(node, ast.FunctionDef)
                        and node.name == '_compare_public_step')
        payloads = []
        def capture(*args, **kwargs):
            payloads.append(json.loads(kwargs['input']))
            raise InterruptedError('captured native input')
        namespace = {'json': json, 'subprocess': subprocess, 'ANALYSIS': ROOT / 'analysis',
                     'step_comparison_diagnostic': {},
                     'test_now': '1993-08-07T14:22:09+00:00',
                     'prepare_target_comparison_state': lambda operation, inputs, state: state}
        exec(compile(ast.Module(body=[function], type_ignores=[]), '<actual-public-comparator>', 'exec'), namespace)
        for inputs in ({'container': 1, 'handle': 2},
                       {'container': 1, 'handle': 2, 'animationClockCentiseconds': [10, 20]}):
            original = copy.deepcopy(inputs)
            for operation in ('container-take', 'item-drop'):
                with patch.object(subprocess, 'run', side_effect=capture), self.assertRaises(InterruptedError):
                    namespace['_compare_public_step'](operation, inputs, {})
                self.assertEqual(inputs, original)
                self.assertEqual(payloads[-1]['input']['animationClockCentiseconds'],
                                 original.get('animationClockCentiseconds', list(range(0, 102400, 100))))
                self.assertEqual(payloads[-1]['input']['localDateTime'], namespace['test_now'])

    def test_church_controls_and_existing_animation_loop_remain_accessible(self):
        html=(ROOT/'wwwroot/play.html').read_text()
        self.assertLess(html.index('id="church"'),html.index('id="game"'))
        script=r'''
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const source=fs.readFileSync(process.argv[1],'utf8'),nodes=new Map();
function element(){return {children:[],style:{},dataset:{},append(x){this.children.push(x)},replaceChildren(){this.children=[]},setAttribute(){},addEventListener(){}};}
const document={getElementById(id){if(!nodes.has(id))nodes.set(id,element());return nodes.get(id)},createElement:element};
const state={wallet:0,bank:0,bag:[],equipment:[],spells:[],church:{name:'Temple',services:[{id:204,name:'Heal',price:500,enabled:true}]}};
const context={document,state,moving:false,sessionStarting:false,game:{},canvas:{style:{}},targetCell:null,controls(){},drawContainerInventory(){},drawJunkSale(){},inventoryBlocked(){return true}};
vm.createContext(context);vm.runInContext(source.slice(source.indexOf('function modalStory()'),source.indexOf('function inventoryBlocked()')),context);vm.runInContext(source.split('\n').find(line=>line.startsWith('function loadBlocked(')),context);vm.runInContext(source.slice(source.indexOf('function renderInventory()'),source.indexOf('function drawJunkSale()')),context);
context.renderInventory();assert.equal(context.game.inert,true);assert.equal(nodes.get('load-save').disabled,true);assert.equal(nodes.get('close-church').disabled,false);assert.equal(nodes.get('church-services').children[0].disabled,false);
state.casting={phase:'animation',spellIndex:0};context.renderInventory();
assert.equal(context.game.inert,false);assert.equal(nodes.get('load-save').disabled,true);assert.equal(nodes.get('church').hidden,true);assert.equal(nodes.get('viewport').hidden,false);assert.equal(nodes.get('resume-cast').hidden,false);assert.equal(nodes.get('close-church').disabled,true);assert.equal(nodes.get('church-services').children[0].disabled,true);
state.casting=null;const church=state.church;state.church=null;context.renderInventory();assert.equal(nodes.get('load-save').disabled,false);state.church=church;state.church.selectingRemoveCurseTarget=true;state.church.removeCurseTargets=[];context.renderInventory();assert.equal(nodes.get('close-church').disabled,true);
let resumed=0;context.id='game';context.request=async()=>({area:7,church:{},casting:{phase:'animation'}});context.resumeCasting=async()=>{resumed++};context.draw=()=>{};context.focusGame=()=>{};context.message={};
vm.runInContext(source.split('\n').find(line=>line.startsWith('function finishRestRequest(')),context);
vm.runInContext(source.slice(source.indexOf('async function trade('),source.indexOf('function paintSpellFrame(')),context);
state.church.selectingRemoveCurseTarget=false;context.trade('service',{id:204},'church').then(()=>assert.equal(resumed,1)).catch(error=>{console.error(error);process.exitCode=1});
'''
        subprocess.run(['node','-e',script,str(ROOT/'wwwroot/play.js')],check=True,cwd=ROOT)

    def test_browser_container_controls_use_current_handles_and_modal_guards(self):
        script = r'''
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const source=fs.readFileSync(process.argv[1],'utf8'),nodes=new Map(),calls=[];
function element(){return {children:[],attributes:{},listeners:{},append(child){this.children.push(child);},replaceChildren(){this.children=[];},setAttribute(k,v){this.attributes[k]=v;},addEventListener(k,v){this.listeners[k]=v;}};}
const document={querySelectorAll(){return [];},getElementById(id){if(!nodes.has(id))nodes.set(id,element());return nodes.get(id);},createElement(){return element();}};
const context={document,moving:false,state:{container:{name:'Chest',parentHandle:123,items:[{handle:456,name:'Bag',canOpen:true}]}},trade(...args){calls.push(args);}};
vm.createContext(context);vm.runInContext(source.slice(source.indexOf('function modalStory()'),source.indexOf('async function saveGame()')),context);
context.drawContainerInventory();
assert.equal(nodes.get('container-inventory').hidden,false);
assert.equal(nodes.get('container-name').textContent,'Chest');
assert.equal(nodes.get('container-back').disabled,false);
const buttons=nodes.get('container-items').children[0].children;
assert.deepEqual(buttons.map(b=>b.textContent),['Open','Take to bag','Hold']);
buttons.forEach(b=>{assert.equal(b.disabled,false);b.listeners.click();});
assert.equal(JSON.stringify(calls),JSON.stringify([['container/open',{handle:456},'items'],['container/take',{handle:456},'items'],['transfer',{handle:456,destination:'hand'},'items']]));
context.state.story={id:6};context.state.container.parentHandle=null;context.drawContainerInventory();
assert.equal(nodes.get('container-back').disabled,true);
assert.equal(nodes.get('container-close').disabled,true);
assert.ok(nodes.get('container-items').children[0].children.every(b=>b.disabled));
context.state.story=null;context.state.container.items=[];context.drawContainerInventory();
assert.equal(nodes.get('container-items').children[0].textContent,'This container is empty.');
context.state.container=null;context.drawContainerInventory();assert.equal(nodes.get('container-inventory').hidden,true);
'''
        subprocess.run(['node', '-e', script, str(ROOT / 'wwwroot/play.js')], check=True, cwd=ROOT)

    def test_target_comparison_supplies_native_client_rectangle_without_mutating_public_state(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        function=next(node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef)
                      and node.name=='prepare_target_comparison_state')
        namespace={'struct':struct}
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-target-setup>','exec'),namespace)
        data=bytearray(65536)
        struct.pack_into('<HH',data,0x480,40,48)
        state={'data':data.hex(),'records':{'1':'abcd'},'nextHandle':2}
        original=copy.deepcopy(state)
        prepare=namespace['prepare_target_comparison_state']
        for operation in ('item-use','spell-magic-arrow'):
            prepared=prepare(operation,{'target':[29,28]},state)
            after=bytes.fromhex(prepared['data'])
            self.assertEqual(struct.unpack_from('<HH',after,0x412c),(48*32,40*32))
            self.assertEqual(after[:0x412c],data[:0x412c])
            self.assertEqual(after[0x4130:],data[0x4130:])
            self.assertEqual(state,original)
            self.assertEqual(prepared['records'],state['records'])
        self.assertIs(prepare('item-use',{},state),state)
        self.assertIs(prepare('turn',{'target':[29,28]},state),state)

    def test_bag_item_comparison_requires_explicit_composition_scope(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        function=next(node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef)
                      and node.name=='_compare_public_step')
        namespace=globals().copy()
        namespace.update(ANALYSIS=ROOT/'analysis',step_comparison_diagnostic={},
                         prepare_target_comparison_state=lambda operation,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-item-comparator>','exec'),namespace)
        state=dict(data=bytes(65536).hex(),records={},nextHandle=24576)
        response=dict(state=state,result=0,randomDraws=[],messages=[],evidenceReads=[],unsupported=None)
        contract=dict(name='bag-item-effect-dispatch-composition',wholeNativeCommand=False)
        for scope in (None, contract, dict(contract,wholeNativeCommand=True)):
            native=dict(response)
            if scope is not None:native['oracleContract']=scope
            outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in (native,response)]
            with self.subTest(scope=scope),patch.object(subprocess,'run',side_effect=outputs):
                if scope==contract:
                    result=namespace['_compare_public_step']('item-use',{'handle':24576},state,expected_state=state)
                    self.assertEqual(result['oracleContract'],contract)
                    self.assertEqual(result['status'],'native-managed-public-match')
                else:
                    with self.assertRaisesRegex(AssertionError,'semantic adapter boundary'):
                        namespace['_compare_public_step']('item-use',{'handle':24576},state,expected_state=state)

    def test_retail_expected_adapter_uses_before_move_not_next_tile(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        functions=[node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef)
                   and node.name in ('prepare_target_comparison_state','_compare_public_step')]
        namespace=globals().copy()
        namespace.update(ANALYSIS=ROOT/'analysis',test_now='1993-08-07T14:22:09+00:00',
                         graphics=bytearray(2048),step_comparison_diagnostic={})
        exec(compile(ast.Module(body=functions,type_ignores=[]),'<actual-retail-comparator>','exec'),namespace)
        before=bytearray(65536);before[0x4d1d]=12;before[0x4d1c]=4;before[0x4eb6]=1
        struct.pack_into('<H',before,0x5ae,0xffff);struct.pack_into('<H',before,0x4962,0x6000)
        # The move is ordinary12,4→11,5. Only its hypothetical NEXT southwest
        # step would enter the identifier at10,6.
        cell=0xce2+(6*64+10)*3;before[cell:cell+3]=bytes((1,1,1))
        records={'24576':bytes((0,0,0,0,0,4,0,0)).hex()}
        state=dict(data=before.hex(),records=records,nextHandle=24578)
        after=bytearray(before);after[0x4d1d]=11;after[0x4d1c]=5
        observed=dict(state,data=after.hex())
        response=dict(state=observed,result=0,randomDraws=[],messages=[],evidenceReads=[],unsupported=None)
        process=subprocess.CompletedProcess([],0,stdout=json.dumps(response))
        with patch.object(subprocess,'run',return_value=process):
            result=namespace['_compare_public_step']('queued-movement',{'action':6},state,expected_state=observed)
        self.assertEqual(result['status'],'native-managed-public-match')
        self.assertEqual(observed['data'],after.hex())

    def test_public_event_approach_moves_when_poison_makes_rest_a_noop(self):
        self.assert_public_event_rest_outcome('noop')

    def test_public_event_approach_refreshes_after_rest_and_returns_death_or_transition(self):
        for outcome in ('advance', 'death', 'transition'):
            with self.subTest(outcome=outcome):
                self.assert_public_event_rest_outcome(outcome)

    def assert_public_event_rest_outcome(self, outcome):
        # Execute the real function without importing the executable campaign probe.
        source = (ROOT / 'analysis/check_dungeon_entry_http.py').read_text()
        function = next(node for node in ast.parse(source).body
                        if isinstance(node, ast.FunctionDef) and node.name == 'walk_to_public_event')
        state = {'area': 8, 'x': 0, 'y': 0, 'clock': 100,
                 'health': 8, 'maximumHealth': 14, 'deathReason': None}
        scene = {'width': 4, 'height': 1, 'objects': [],
                 'cells': [{'terrain': terrain} for terrain in (0, 1, 0, 0)]}
        graphics = bytearray(0x118)
        graphics[0x10e] = 128
        graphics[0x10f + 4] = 11  # Closed door immediately east of the player.
        moves = []
        rests = []
        operations = []

        def request(path, body=None,**kwargs):
            if path.endswith('/scene'):
                operations.append('scene')
                return {'scene': scene}
            if path.endswith('/move'):
                operations.append('move')
                moves.append(body['action'])
                state['x'] += 1
                state['clock'] += 100
                if state['x'] == 3:
                    state['area'] = 9
                return dict(state)
            return {'state': dict(state)}

        def rest_for_health(prefix):
            operations.append('rest')
            rests.append(state['clock'])
            if outcome != 'noop':
                state['clock'] += 100
                state['health'] = state['maximumHealth']
            if outcome == 'death':state['deathReason'] = 'Poison'
            if outcome == 'transition':state['area'] = 1
            return dict(state)  # 'noop' models active poison without a carried cure.

        namespace = {'request': request, 'directions': [(1, 0)], 'graphics': graphics,
                     'route_to': lambda prefix, point, width, height, **kwargs:
                         [1] * (point[0] - state['x']),
                     'actor_within': lambda *args: False, 'rest_for_health': rest_for_health,
                     'ranged_actor_can_interrupt_rest': lambda *args: False}
        exec(compile(ast.Module(body=[function], type_ignores=[]), str(ROOT / 'analysis/check_dungeon_entry_http.py'), 'exec'), namespace)
        result = namespace['walk_to_public_event']('/api/games/same-character', (3, 0))
        self.assertTrue(rests)
        if outcome in ('death', 'transition'):
            self.assertEqual(moves, [])
            self.assertEqual(result['deathReason'], 'Poison' if outcome == 'death' else None)
            self.assertEqual(result['area'], 8 if outcome == 'death' else 1)
            return
        self.assertEqual(moves, [1, 1, 1])
        self.assertEqual(result['area'], 9)
        self.assertEqual(operations[:3], ['scene', 'rest', 'scene' if outcome == 'advance' else 'move'])

    def test_fresh_process_floor_check_detects_changed_contents_with_unchanged_membership(self):
        save = bytearray(226)
        struct.pack_into('<H', save, 28, 128)
        for level, offset in ((1, 220), (2, 223), (22, 226)):
            struct.pack_into('<I', save, 128 + level * 4, offset)
        save[220:] = b'abcdef'
        self.assertEqual(require_inactive_caches_preserved(save, save, 2), 1)
        changed = bytearray(save)
        changed[223] ^= 1
        self.assertEqual(require_inactive_caches_preserved(save, changed, 2), 1)
        changed[220] ^= 1
        with self.assertRaisesRegex(AssertionError, 'floor1 contents'):
            require_inactive_caches_preserved(save, changed, 2)
        struct.pack_into('<I', changed, 128 + 22 * 4, 227)
        with self.assertRaisesRegex(AssertionError, 'payload range'):
            require_inactive_caches_preserved(save, changed, 2)

    def test_phase_door_stair_fallback_stops_on_a_repeated_position(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        block=source.split('def approach_stair_with_phase_door',1)[1].split('\ndef return_parchment_to_town',1)[0]
        self.assertGreaterEqual(block.count('if not phase_door_position_is_new(state):return None'),4)
        self.assertIn('len(phase_door_positions)<8',block)
        blocker=source.split('def fight_route_blocker',1)[1].split('\ndef clear_adjacent_actors',1)[0]
        self.assertEqual(blocker.count("or (state['x'],state['y'])!=start[:2]"),2)
        self.assertNotIn("(state['x'],state['y'],state['clock'])!=(start)",blocker)
        self.assertEqual(blocker.count("campaign_phase_door_position_is_new((state['x'],state['y']),phase_door_positions)"),2)
        hunt=source.split('def hunt_until_level',1)[1].split('\ndef train_current_floor',1)[0]
        self.assertIn('phase_door_positions=set()',hunt)
        self.assertIn('phase_door_positions=phase_door_positions',hunt)
        secret=source.split('def search_secret_route',1)[1].split('\ndef approach_target',1)[0]
        self.assertIn('phase_door_positions=phase_door_positions',secret)
        attempted=set()
        self.assertTrue(campaign_phase_door_position_is_new((2,3),attempted))
        self.assertFalse(campaign_phase_door_position_is_new((2,3),attempted))
        self.assertTrue(campaign_phase_door_position_is_new((3,2),attempted))

    def test_campaign_probe_refuses_import_before_starting_a_run(self):
        result=subprocess.run([sys.executable,'-c',
            f"import sys; sys.path.insert(0, {str(ROOT / 'analysis')!r}); import check_dungeon_entry_http"],
            cwd=ROOT,text=True,capture_output=True)
        self.assertNotEqual(result.returncode,0)
        self.assertIn('is an executable campaign probe',result.stderr)

    def test_town_selects_poison_cure_and_uses_wallet_plus_bank(self):
        services=[{'id':0xcc,'price':500,'enabled':True},
                  {'id':0xcf,'price':2500,'enabled':True},
                  {'id':0xd1,'price':1800,'enabled':True}]
        self.assertEqual(campaign_church_service(services,True,1800),services[2])
        self.assertIsNone(campaign_church_service(services,True,1799))
        self.assertEqual(campaign_church_service(services,False,2500),services[1])
        route=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertIn("entry['price']<=state['wallet']+state['bank']",route)
        self.assertNotIn('if not bought and not poisoned:',route)

    def test_town_armor_upgrade_uses_native_protection_effect_and_affordability(self):
        def armor(bonus):
            record=bytearray(22);record[0]=7;record[10]=1
            struct.pack_into('<H',record,12,0x0c38);struct.pack_into('<H',record,16,bonus)
            return record
        records={'1':armor(6).hex(),'2':armor(9).hex(),'3':armor(8).hex()}
        stock=[{'handle':1,'price':100,'name':'Leather Armor'},
               {'handle':2,'price':500,'name':'Heavy Armor'},
               {'handle':3,'price':501,'name':'Better Armor'}]
        self.assertEqual(armor_protection_bonus(bytes.fromhex(records['1'])),6)
        self.assertEqual(choose_armor_upgrade(stock,records,6,500),stock[1])
        self.assertIsNone(choose_armor_upgrade(stock,records,9,500))
        self.assertIn("armor=choose_armor_upgrade(state['merchant']['stock'],records,current_armor_bonus",
                      (ROOT/'analysis/check_dungeon_entry_http.py').read_text())

    def test_empty_slot_protection_purchase_uses_known_native_effects(self):
        helmet=bytes.fromhex('0901f4010000000083011100380c0000030000000000')
        item={'handle':1,'price':525,'name':'Normal Leather Helmet'}
        records={'1':helmet.hex()}
        self.assertEqual(choose_empty_protection_upgrade([item],records,[],538),(item,12))
        self.assertIsNone(choose_empty_protection_upgrade([item],records,[],524))
        self.assertIsNone(choose_empty_protection_upgrade([item],records,[{'slot':12,'handle':2}],538))
        for offset,value in ((9,0),(9,5),(0,6),(16,0),(17,255)):
            changed=bytearray(helmet);changed[offset]=value
            self.assertIsNone(choose_empty_protection_upgrade([item],{'1':changed.hex()},[],538))
        self.assertIsNone(choose_empty_protection_upgrade([item],{},[],538))
        bracers=bytearray(helmet);bracers[0]=10
        cheaper=dict(handle=2,price=105,name='Normal Bracers')
        records['2']=bracers.hex()
        self.assertEqual(choose_empty_protection_upgrade([item,cheaper],records,[],538),(cheaper,1))
        self.assertIsNone(choose_empty_protection_upgrade([item],{'1':helmet[:15].hex()},[],538))


    def test_town_recovery_sale_target_is_cheapest_native_usable_item(self):
        cure=bytes.fromhex('010bdc05000000005402110078100000010000000000')
        heal=bytes.fromhex('01029001000000005402110064100000140008000000')
        records={'1':cure.hex(),'2':heal.hex(),'3':bytes(22).hex()}
        stock=[{'handle':1,'price':1800},{'handle':2,'price':40},{'handle':3,'price':1}]
        self.assertEqual(campaign_recovery_funding_target(stock,records,True,True),1800)
        self.assertEqual(campaign_recovery_funding_target(stock,records,False,True),40)
        self.assertIsNone(campaign_recovery_funding_target(stock,records,False,False))
        route=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertIn("if target_price is not None and state['wallet']+state['bank']<target_price:",route)

    def test_cached_rectangular_floor_uses_native_height_then_width(self):
        data=bytearray(65536);struct.pack_into('<H',data,0x96,9)
        base=0x3d86+8*36;data[base+10:base+12]=bytes((3,1))
        data[base+12:base+24]=bytes((2,0,7,0,0,0,0,0,0,0,9,0))
        terrain=bytearray(4096);terrain[0]=1;terrain[64]=1;terrain[128]=1
        def encode(values):
            encoded=bytearray();i=0
            while i<len(values):
                end=i+1
                while end<len(values) and end-i<255 and values[end]==values[i]:end+=1
                encoded.extend((end-i,values[i]));i=end
            return bytes(16)+encoded
        graphics=bytearray(0x600);graphics[0x10e+4]=128
        state=dict(data=data.hex(),levelCaches=dict(memory={'8':encode(terrain).hex()}))
        self.assertEqual(cached_town_route_lengths(state,graphics)[(8,(0,0),(0,2))],2)
        terrain[64]=0
        state['levelCaches']['memory']['8']=encode(terrain).hex()
        self.assertIsNone(cached_town_route_lengths(state,graphics)[(8,(0,0),(0,2))])
        for terrain_id,expected in ((0x22,2),(0x3d,2),(0xa1,2),(0xa2,None)):
            terrain[64]=terrain_id
            graphics[0x10e+terrain_id*4]=128;graphics[0x10f+terrain_id*4]=11
            state['levelCaches']['memory']['8']=encode(terrain).hex()
            self.assertEqual(cached_town_route_lengths(state,graphics)[(8,(0,0),(0,2))],expected)

    def test_cached_routes_prefer_known_upper_floor_passage_and_keep_exploration_fallback(self):
        data=bytearray(65536);struct.pack_into('<H',data,0x96,4)
        base=0x3d86+3*36;data[base+10:base+12]=bytes((5,5))
        for index,row in enumerate(((3,3,2,0),(3,1,4,0),(0,3,4,1))):
            data[base+12+index*4:base+16+index*4]=bytes(row)
        base4=0x3d86+4*36
        data[base4+12:base4+20]=bytes((4,4,3,1,2,2,3,2))
        terrain=bytearray(4096)
        for x,y in ((3,0),(3,1),(3,2),(3,3),(1,3)):terrain[y*64+x]=1
        def encode(values):
            result=bytearray();start=0
            while start<len(values):
                end=start+1
                while end<len(values) and end-start<255 and values[end]==values[start]:end+=1
                result.extend((end-start,values[start]));start=end
            return result
        planes=encode(terrain)+encode(bytes(4096))*2
        graphics=bytearray(0x600);graphics[0x10e+4]=128
        header=bytearray(16)
        for disk,queued in ((False,False),(True,True)):
            with self.subTest(disk=disk,queued=queued):
                struct.pack_into('<H',header,14,int(queued))
                payload=header+(struct.pack('<HH',1,1)+bytes(10) if queued else b'')+planes
                caches={'memory':{},'disk':{}}
                if disk:
                    struct.pack_into('<H',data,base+8,7);caches['disk']['7']=payload.hex()
                else:caches['memory']['3']=payload.hex()
                state=dict(data=data.hex(),levelCaches=caches)
                self.assertEqual(campaign_town_stair_order(data,4,{}),[(4,4)])
                costs=cached_town_route_lengths(state,graphics)
                self.assertIsNone(costs[(3,(1,3),(3,3))])
                self.assertEqual(costs[(3,(3,0),(3,3))],3)
                self.assertEqual(campaign_town_stair_order(data,4,{},costs),[(2,2)])
                self.assertEqual(campaign_town_stair_order(data,4,{},dict.fromkeys(costs)),
                                 campaign_town_stair_order(data,4,{}))
        graphics[0x10f+4]=11
        self.assertIsNone(cached_town_route_lengths(state,graphics)[(3,(3,0),(3,3))])
        graphics[0x10f+4]=0
        self.assertEqual(cached_town_route_lengths(dict(data=data.hex()),graphics),{})
        with self.assertRaises(ValueError):cached_town_route_lengths(dict(data='00'),graphics)
        for payload in (b'',bytes(15),bytes(16)+b'\x00\x01',bytes(16)+b'\xff\x01'):
            with self.assertRaises(ValueError):
                cached_town_route_lengths(dict(data=data.hex(),levelCaches={'memory':{'3':payload.hex()}}),graphics)

    def test_town_retreat_prefers_connector_that_lands_near_the_next_town_exit(self):
        data=bytearray(65536)
        def row(level,index,y,x,destination,entry):
            offset=0x3d86+level*36+12+index*4
            data[offset:offset+4]=bytes((y,x,destination,entry))
        row(3,0,6,7,2,1);row(3,2,6,8,4,2);row(3,3,39,40,4,3)
        row(4,0,43,40,3,2);row(4,1,6,16,3,3)
        self.assertEqual(campaign_town_stair_order(data,4,{(40,43):30,(16,6):1}),[(40,43)])
        self.assertEqual(campaign_town_stair_order(data,4,{(16,6):1}),[(40,43)])
        row(8,0,39,12,7,2);row(8,2,0,12,9,0)
        row(9,0,23,12,8,2);row(9,2,3,12,10,0)
        row(10,0,39,44,9,2);row(10,2,15,35,11,0);row(10,3,54,44,11,1)
        row(11,0,40,14,10,2);row(11,1,3,44,10,3)
        self.assertEqual(campaign_town_stair_order(data,11,{(44,3):None,(14,40):5}),[(14,40)])
        self.assertEqual(set(campaign_town_stair_order(data,11,{})),{(44,3),(14,40)})
        route=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertIn('prefer_nearest=True,prefer_town=True',route)
        self.assertIn('ordered=campaign_town_stair_order(data,level,',route)
        self.assertNotIn('ordered=ordered[:1]',route)
        self.assertIn('stairs=set(campaign_town_stair_order(data,level,{},cached_town_route_lengths(cached,graphics)))',route)
        self.assertIn('avoid_actor_distance=4 if prefer_town else 0',route)
        self.assertIn('def stair_routes(prefix,stairs,width,height,avoid_actor_distance=0):',route)
        stair=route.split('def approach_stair(',1)[1].split('\ndef stair_routes',1)[0]
        self.assertIn('allow_route_combat=True',stair)
        self.assertIn('allow_close_combat=prefer_town,',stair)
        self.assertNotIn('allow_close_combat=prefer_nearest,',stair)
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        self.assertIn("'retreatStairPolicy':'recorded town-route connector order; Phase Door when blocked'",acceptance)

    def test_area_two_town_return_tries_every_saved_town_connector(self):
        save=bytearray(300);table=64;metadata=table+23*4+2*36+12
        struct.pack_into('<I',save,28,table)
        for index,(y,x,kind) in enumerate(((11,12,1),(21,22,1),(31,32,2))):
            save[metadata+index*4:metadata+index*4+3]=bytes((y,x,kind))
        self.assertEqual(town_return_connectors(save),[(12,11),(22,21)])
        route=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        body=route.split('def return_to_town_from_area2',1)[1].split(chr(10)+'def retreat_to_town',1)[0]
        self.assertIn('for target in exits:',body)
        self.assertNotIn('len(exits)!=1',body)

    def test_acceptance_retreats_poisoned_character_only_without_a_carried_cure(self):
        self.assertTrue(should_retreat_for_poison(True,False,True))
        self.assertFalse(should_retreat_for_poison(True,True,True))
        self.assertFalse(should_retreat_for_poison(True,False,False))
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        route=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertIn("'COTW_TOWN_RECOVERY_ON_POISON': '1'",acceptance)
        self.assertIn("'COTW_STARTER_WEAPON': 'hammer'",acceptance)
        self.assertIn('PUBLIC_CAMPAIGN_RETREAT_TOWN ',route)

    def test_floor_training_attacks_only_the_selected_safe_actor(self):
        player={'x':21,'y':8}
        rat={'position':{'x':20,'y':7},'state':[1,0]}
        target={'position':{'x':20,'y':8},'state':[1,0]}
        self.assertEqual(adjacent_actor_action(player,[rat,target]),8)
        safe={(20,8)}
        self.assertEqual(adjacent_actor_action(player,[obj for obj in (rat,target)
                            if (obj['position']['x'],obj['position']['y']) in safe]),7)
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertIn('cast_magic_arrow_at_adjacent_actor(\'/api/games/\'+game_id,player,training_target_positions)',source)
        self.assertIn("training_target_positions={target_lock}",source)
        hunt=source.split('def hunt_until_level',1)[1].split('\ndef train_current_floor',1)[0]
        goal_search=hunt.split('for target in training_positions',1)[1].split('if path is None',1)[0]
        self.assertIn('goals.update(target_goals)',goal_search)
        self.assertIn('target_path=route_to(prefix,target_goals',goal_search)
        self.assertIn('if target_path is not None:',goal_search)
        self.assertIn('path=target_path',goal_search)
        route=source.split('def route_to',1)[1].split('\ndef approach_fixed_event',1)[0]
        self.assertIn('came_from[point]=((x,y),action)',route)
        self.assertNotIn('route+[action]',route)

    def test_first_dungeon_entrance_clears_only_a_winnable_route_blocker(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        entrance=source.split('def enter_area3_from_area2',1)[1].split('\ndef enter_area3',1)[0]
        self.assertIn('path=route_to(prefix,(29,3))',entrance)
        self.assertIn('fight_route_blocker(prefix,(29,3),48,40,2,training_actor_positions(prefix,state))',entrance)
        self.assertLess(entrance.index('path is None and fight_route_blocker'),
                        entrance.index("assert path is not None,('No route to the cave mouth'"))

    def test_campaign_retreat_uses_recovered_connections_without_fabricating_town_return(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        hunt=source.split('def hunt_until_level',1)[1].split('\ndef train_current_floor',1)[0]
        training=source.split('def train_current_floor',1)[1].split('\ndef campaign_poison_requires_town',1)[0]
        self.assertIn('PUBLIC_TRAINING_EMERGENCY_PHASE_DOOR',hunt)
        self.assertIn("if not state['deathReason'] and (retreat or state['health']*4<=",training)
        self.assertNotIn("level<7 and not state['deathReason']",training)
        self.assertIn('reachable_target=level<7 and actors and has_reachable_training_target(prefix,state)',training)
        self.assertIn('if reachable_target:',training)
        self.assertIn('PUBLIC_TRAINING_ROUTE_PHASE_DOOR',source)
        self.assertIn('PUBLIC_TRAINING_TARGET_UNREACHABLE',source)
        loader=(ROOT/'Runtime/LevelWorld.cs').read_text()
        self.assertNotIn("Level7's native town-return activation operation is unrecovered.",loader)
        self.assertIn('HasPlayerConnection(level, entry)',loader)
        native_tests=(ROOT/'analysis/test_turn_driver.py').read_text()
        self.assertIn('def test_fixed_level_seven_direct_cached_town_entries_do_not_require_activation',native_tests)

    def test_secret_search_can_continue_when_a_creature_is_near_but_not_adjacent(self):
        player={'x':59,'y':19}
        actor={'position':{'x':59,'y':21},'state':[1,0]}
        self.assertIsNone(adjacent_actor_action(player,[actor]))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        secret=source.split('def search_secret_route',1)[1].split('\ndef approach_target',1)[0]
        self.assertLess(secret.index('adjacent_actor_action(state,request(prefix+\'/scene\')'),
                        secret.index("request(prefix+'/move',{'action':42},phase_door_positions=phase_door_positions)"))
        self.assertNotIn("if actor_within(prefix,state,4):return True",secret)

    def test_campaign_training_target_legacy_mode_and_native_depth_arithmetic(self):
        self.assertEqual(campaign_training_target(3, 3, 2), 3)
        self.assertEqual(campaign_training_target(10, 3, 3), 4)
        self.assertEqual(campaign_training_target(20, 3, 19), 20)
        self.assertEqual(campaign_training_target(10, 8, 3), 8)
        self.assertEqual(campaign_training_target(3, 2, 1, depth_scaled=True), 2)
        self.assertEqual(campaign_training_target(10, 3, 3, depth_scaled=True), 4)
        self.assertEqual(campaign_training_target(10, 3, 10, depth_scaled=True), 4)
        self.assertEqual(campaign_training_target(16, 1, 1, depth_scaled=True), 6)
        self.assertEqual(campaign_training_target(12, 1, 4, depth_scaled=True), 4)
        for depth, expected in ((0,2),(1,2),(2,2),(3,2),(6,3),(7,3),(9,3),(10,4),(20,7)):
            with self.subTest(depth=depth):
                self.assertEqual(campaign_training_target(depth, 1, 1, depth_scaled=True), expected)
                self.assertFalse(campaign_depth_target_reached(depth, 1, expected-1))
                self.assertTrue(campaign_depth_target_reached(depth, 1, expected))
        self.assertEqual(campaign_training_target(16, 8, 1, depth_scaled=True), 8)
        self.assertFalse(campaign_depth_target_reached(16, 8, 7))
        self.assertTrue(campaign_depth_target_reached(16, 8, 8))

    def test_training_iteration_budget_is_bounded_and_not_classified_unreachable(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        nodes={node.name:node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef)}
        state={'area':16,'level':1,'health':14,'maximumHealth':14,'deathReason':None,
               'story':{'id':7},'ending':None,'spells':[]}
        closes=[]
        def request(path,body=None):
            if path.endswith('/story/close'):
                closes.append(path)
                return dict(state)
            if path.endswith('/scene'):return {'scene':{'objects':[]}}
            return {'state':dict(state)}
        namespace={'request':request,'CampaignTrainingProgress':__import__('campaign_route_rules').CampaignTrainingProgress}
        exec(compile(ast.Module(body=[nodes['hunt_until_level']],type_ignores=[]),'<actual-hunt>','exec'),namespace)
        with patch('sys.stdout',new=io.StringIO()):
            result,actions,retreat=namespace['hunt_until_level']('/api/games/same-character',16,6)
        self.assertFalse(retreat)
        self.assertEqual(len(closes),256)
        self.assertEqual(actions,256)
        depth_data=bytearray(65536);__import__('struct').pack_into('<H',depth_data,0x3d88+16*36,6)
        namespace.update({'http_request':lambda path:{'state':{'data':depth_data.hex()}},
                          'native_depth':__import__('campaign_route_rules').native_depth,
                          'should_cast_campaign_shield':lambda *args:False,
                          'has_player_shield':lambda *args:False,
                          'campaign_training_target':campaign_training_target,
                          'early_melee_training':__import__('campaign_route_rules').early_melee_training,'minimum_level':1,
                          'os':os,'json':json,'campaign_poison_requires_town':lambda *args:False,
                          'hunt_until_level':lambda *args:(result,actions,False),
                          'stop_campaign_readiness':lambda reason,*args,**kwargs:(_ for _ in ()).throw(SystemExit(reason))})
        exec(compile(ast.Module(body=[nodes['train_current_floor']],type_ignores=[]),'<actual-training>','exec'),namespace)
        with patch.dict(os.environ,{'COTW_DEPTH_SCALED_TRAINING':'1'}), patch('sys.stdout',new=io.StringIO()) as output:
            with self.assertRaisesRegex(SystemExit,'training-budget-exhausted'):
                namespace['train_current_floor']('/api/games/same-character',16)
        self.assertIn('training-budget-exhausted',output.getvalue())
        self.assertNotIn('UNREACHABLE',output.getvalue())

    def test_training_shield_is_paid_only_when_training_is_scheduled(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        nodes=[n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef) and n.name in ('train_current_floor','retreat_for_poison')]
        rules=__import__('campaign_route_rules')
        for current,required,scheduled,poisoned,expires in ((4,None,False,False,False),(2,None,True,False,False),
                (4,5,True,False,False),(4,None,False,True,False),(4,None,False,True,True)):
            with self.subTest(current=current,required=required,poisoned=poisoned,expires=expires):
                data=bytearray(65536)
                __import__('struct').pack_into('<H',data,0x3d88+18*36,7)
                state={'area':18,'level':current,'health':42,'maximumHealth':42,'mana':2,'wallet':8,
                       'deathReason':None,'spells':[{'index':5,'canCast':True,'manaCost':1}]}
                before=dict(state); calls=[]; poison=[poisoned]
                def request(path,body=None):
                    if path.endswith('/scene'):
                        calls.append('scene')
                        return {'scene':{'objects':[{'state':[1,0]}]}}
                    return {'state':state}
                def shield(prefix):
                    calls.append('shield');state['mana']-=1
                    if expires:poison[0]=False
                    return state
                def hunt(prefix,area,target):
                    calls.append('hunt');state['level']=target
                    return state,1,False
                def retreat(prefix,value):
                    calls.append('town');return dict(value,area=7)
                namespace=dict(request=request,http_request=lambda path:{'state':{'data':data.hex()}},
                    native_depth=rules.native_depth,campaign_training_target=campaign_training_target,
                    early_melee_training=rules.early_melee_training,
                    minimum_level=1,os=os,should_cast_campaign_shield=should_cast_campaign_shield,
                    has_player_shield=lambda dev:False,cast_shield=shield,
                    campaign_poison_requires_town=lambda *args:poison[0],hunt_until_level=hunt,
                    retreat_to_town=retreat,is_recovery_town=lambda area:area==7,json=json)
                exec(compile(ast.Module(body=nodes,type_ignores=[]),'<actual-training>','exec'),namespace)
                with patch.dict(os.environ,{'COTW_DEPTH_SCALED_TRAINING':'1'}),patch('sys.stdout',new=io.StringIO()):
                    if poisoned and not expires:
                        with self.assertRaises(SystemExit):
                            namespace['train_current_floor']('/api/games/same-character',18,required)
                    else:result=namespace['train_current_floor']('/api/games/same-character',18,required)
                if expires:
                    self.assertEqual(calls,['scene','shield'])
                    self.assertEqual(result['mana'],1)
                elif poisoned:
                    self.assertEqual(calls,['scene','shield','town'])
                    self.assertEqual(state['mana'],1)
                elif scheduled:
                    self.assertEqual(calls,['scene','shield','hunt'])
                    self.assertEqual(result['mana'],1)
                else:
                    self.assertEqual(calls,[])
                    self.assertEqual(result,before)
                self.assertEqual(data[0x4eb2:0x4eb6],bytes(4))

    def test_campaign_training_keeps_its_target_until_defeated_or_unavailable(self):
        self.assertEqual(retain_campaign_target((34,25),[(34,25),(19,19)]),(34,25))
        self.assertEqual(retain_campaign_target((34,25),[(19,19)]),(19,19))
        self.assertIsNone(retain_campaign_target((34,25),[]))

    def test_campaign_training_avoids_excluded_hostiles_before_leveling(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        training=source.split('def hunt_until_level',1)[1].split('\ndef train_current_floor',1)[0]
        self.assertIn('excluded_actors=[(obj[\'position\'][\'x\'],obj[\'position\'][\'y\'])',training)
        self.assertIn('training_positions=safer_training_target_order(training_profiles,(state[\'x\'],state[\'y\']),excluded_actors)',training)
        self.assertIn("and actor_health[locked_identity]==1",training)
        self.assertIn("state['health']*2<=state['maximumHealth'] or",training)
        self.assertIn("len(nearby_identities)>1) and threatened and not single_wounded_target:",training)
        self.assertIn("if (shield is not None and not has_player_shield(dev) and",training)
        self.assertIn("state['mana'],True,escape_limit)",training)
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        self.assertIn("'trainingTargetOrder':'ordinary handlers by lowest maximum health then current health; isolation, poison clearance and distance break ties'",acceptance)
        self.assertIn("'phaseDoorThreatHealthLimit':[1,2],'shieldMaintainWhenSafe':True",acceptance)
        self.assertIn("'exhaustionAfterSafeTargets':'descend when the target level is reached or no current eligible safe training targets remain'",acceptance)
        self.assertIn("'retreatCombatPolicy':'keep the townward connector; reduce actor clearance and natively compare blocker combat when required'",acceptance)
        self.assertIn("'armorUpgradePolicy':'buy only affordable armor with a strictly higher native protection bonus; equip and sell replaced armor'",acceptance)
        self.assertIn("'townRecoverySalePolicy':'sell only enough nonusable unequipped nonstory gear to afford the cheapest stocked cure or healing potion'",acceptance)

    def test_acceptance_preserves_explicit_limitation_for_eligible_unreachable_training_targets(self):
        route=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        block=route.split("print('PUBLIC_TRAINING_TARGET_UNREACHABLE'",1)[1].split('\ndef campaign_poison_requires_town',1)[0]
        self.assertIn("if reachable_target:",block)
        self.assertNotIn("PUBLIC_CAMPAIGN_TRAINING_BLOCKED",block)
        self.assertIn("'eligibleTargets':len(eligible_targets)",block)
        self.assertIn("print('PUBLIC_CAMPAIGN_TRAINING_EXHAUSTED'",block)
        self.assertIn("'reason':'no-reachable-safe-creature-targets'",block)
        self.assertIn("if not campaign_training_complete(state['level'],target_level,eligible_targets):",block)
        self.assertIn("stop_campaign_readiness('training-exhausted-below-depth-target'",block)
        self.assertNotIn("PUBLIC_CAMPAIGN_TRAINING_BLOCKED",acceptance)
        self.assertFalse(campaign_depth_target_reached(3, 2, 1))
        self.assertTrue(campaign_depth_target_reached(3, 2, 2))
        self.assertTrue(campaign_depth_target_reached(3, 2, 3))
        self.assertTrue(campaign_depth_target_reached(10, 8, 8))
        self.assertTrue(campaign_depth_target_reached(10, 8, 10))

    def test_floor_training_avoids_poison_attacks_without_a_cure(self):
        creature=bytearray(38);creature[18]=1
        creature[35]=10
        self.assertTrue(has_poison_attack_descriptor(creature))
        creature[35]=8
        self.assertFalse(has_poison_attack_descriptor(creature))
        with self.assertRaisesRegex(ValueError,'complete creature record'):
            has_poison_attack_descriptor(creature[:34])
        data=bytearray(65536);struct.pack_into('<H',data,0x4eba,100)
        registry=bytearray(8);struct.pack_into('<H',registry,0,2);struct.pack_into('<2H',registry,4,200,201)
        safe=bytearray(38);safe[18]=1;safe[22:24]=bytes((7,9));struct.pack_into('<H',safe,28,200)
        unsafe=bytearray(creature);unsafe[18]=1;unsafe[35]=10;unsafe[22:24]=bytes((8,10));struct.pack_into('<H',unsafe,28,201)
        records={100:registry,200:safe,201:unsafe}
        self.assertEqual(training_actor_positions(data,records,False),[(9,7)])
        self.assertEqual(training_actor_positions(data,records,True),[(9,7),(10,8)])

    def test_floor_training_prefers_lower_health_melee_targets(self):
        data=bytearray(65536);struct.pack_into('<H',data,0x4eba,100)
        registry=bytearray(10);struct.pack_into('<H',registry,0,3);struct.pack_into('<3H',registry,4,200,201,202)
        records={100:registry}
        for handle,hp,x,y,attack in ((200,14,3,3,0),(201,28,21,12,34),(202,17,7,20,0)):
            actor=bytearray(38);actor[18]=1;actor[35]=attack*2;actor[23]=x;actor[22]=y
            struct.pack_into('<HH',actor,2,hp,0);struct.pack_into('<H',actor,28,handle);records[handle]=actor
        self.assertEqual(training_actor_positions(data,records,False),[(3,3),(7,20),(21,12)])

    def test_floor_training_prioritizes_winnable_targets_before_route_distance(self):
        actors=[((25,17),16,16,10,False),((3,20),4,4,6,False),
                ((4,41),6,6,7,False),((4,33),14,14,62,False)]
        self.assertEqual(safer_training_target_order(actors,(35,13),[(3,14),(5,41)]),
                         [(3,20),(4,41),(4,33),(25,17)])

    def test_equally_winnable_training_targets_prefer_a_single_opponent(self):
        actors = [((20,7),7,7,8,False), ((38,15),7,7,8,False), ((22,6),8,8,20,False)]
        self.assertEqual(safer_training_target_order(actors,(19,9),[])[0], (38,15))

    def test_ending_acceptance_does_not_reuse_a_recorded_attempt_slot(self):
        with tempfile.TemporaryDirectory() as directory:
            log=Path(directory)/'attempts.jsonl'
            validate_attempt_slot(log,1)
            log.write_text(json.dumps({'attemptIndex':1,'event':'start'})+'\n')
            with self.assertRaisesRegex(ValueError,'already recorded'):
                validate_attempt_slot(log,1)
            validate_attempt_slot(log,1,resume=True)
            with self.assertRaisesRegex(ValueError,'unrecorded'):
                validate_attempt_slot(log,2,resume=True)
            with log.open('a') as stream:
                stream.write(json.dumps({'attemptIndex':1,'event':'outcome','outcome':'subprocess-failed'})+'\n')
            validate_attempt_slot(log,1,harness_retry=True)
            with log.open('a') as stream:
                stream.write(json.dumps({'attemptIndex':1,'event':'matched-death'})+'\n')
            with self.assertRaisesRegex(ValueError,'before any matched death'):
                validate_attempt_slot(log,1,harness_retry=True)
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        self.assertIn("/tmp/cotw-e1-ending-acceptance-v8-{attempt_index}",acceptance)
        self.assertIn("'COTW_TOWN_RECOVERY_ON_POISON': '1'",acceptance)
        self.assertNotIn("env['COTW_RETREAT_TO_TOWN']='1'",acceptance)
        self.assertIn('state=train_current_floor(prefix,level)',source)
        self.assertIn("scaled=os.environ.get('COTW_DEPTH_SCALED_TRAINING','1')=='1'",source)
        self.assertIn("target_level=campaign_training_target(depth if scaled else level,minimum_level,state['level'],",source)
        area2_entry=source.split('def enter_area3_from_area2',1)[1].split('\ndef ',1)[0]
        self.assertIn('connector_training_level=2',area2_entry)
        self.assertIn('state=train_current_floor(prefix,connector_training_level)',area2_entry)
        self.assertLess(area2_entry.index('state=train_current_floor(prefix,connector_training_level)'),
                        area2_entry.index('route_to(prefix,(29,3))'))
        self.assertLess(area2_entry.index("print('PUBLIC_SHIELD_BEFORE_DESCENT',3"),
                        area2_entry.index("state=request(prefix+'/move',{'action':10})"))
        training=source.split('def train_current_floor',1)[1].split('\ndef enter_area3_from_area2',1)[0]
        self.assertIn("if os.environ.get('COTW_DEPTH_SCALED_TRAINING','1')=='1' and not campaign_depth_target_reached(",training)
        self.assertIn("PUBLIC_CAMPAIGN_TRAINING_EXHAUSTED",training)
        self.assertLess(training.index('cast_shield(prefix)'),training.index('hunt_until_level(prefix,level,target_level)'))
        self.assertIn('reachable_target=level<7 and actors and has_reachable_training_target(prefix,state)',training)
        self.assertIn("'floor-cleared-or-only-unsafe-targets'",training)
        hunt=source.split('def hunt_until_level',1)[1].split('\ndef train_current_floor',1)[0]
        self.assertIn('allowed_actors=set(training_positions)',hunt)
        blocker=source.split('def fight_route_blocker',1)[1].split('\ndef clear_adjacent_actors',1)[0]
        self.assertIn('if allowed_actors is not None and blocker not in allowed_actors:return False',blocker)
        self.assertIn('PUBLIC_TRAINING_ROUTE_STUCK',hunt)
        self.assertIn("'targetRoutes':target_routes",hunt)
        self.assertIn("'actors':[{'position'",hunt)
        self.assertIn("return state,256,recover",hunt)
        after_parchment=source.split('def continue_public_campaign_after_parchment',1)[1].split('\ndef continue_public_campaign_from_floor',1)[0]
        self.assertIn('train_current_floor(prefix,7)',after_parchment)
        self.assertIn('train_current_floor(prefix,8)',after_parchment)
        self.assertIn('train_current_floor(prefix,9)',after_parchment)
        resumed=source.split('def continue_public_campaign_from_floor',1)[1].split('\nif continue_game_id',1)[0]
        self.assertGreaterEqual(resumed.count('state=train_current_floor(prefix,'),3)

    def test_campaign_recovery_uses_poison_cure_or_skips_rest(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        recovery=source.split('def recover_poison_before_rest',1)[1].split('\ndef rest_for_health',1)[0]
        self.assertIn('has_timed_effect(before,32)',recovery)
        self.assertIn('is_cure_poison_item',recovery)
        self.assertIn('PUBLIC_REST_SKIPPED active poison without a carried cure',recovery)
        for name,next_name in (('rest_for_health','rest_for_mana'),('rest_for_mana','cast_phase_door')):
            function=source.split(f'def {name}',1)[1].split(f'\ndef {next_name}',1)[0]
            self.assertLess(function.index('recover_poison_before_rest(prefix,before)'),
                            function.index("http_request(prefix+'/move'"))

    def test_campaign_floor_search_prioritizes_cures_under_poison(self):
        self.assertEqual(campaign_recovery_item_types(True,True),((1,11),(2,15)))
        self.assertEqual(campaign_recovery_item_types(False,True),
                         ((1,11),(2,15),(1,2),(1,10),(1,16),(1,27),(2,5),(2,31),(1,12),(1,17),(1,28)))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        collector=source.split('def collect_floor_healing',1)[1].split('\ndef prepare_for_descent',1)[0]
        self.assertIn('campaign_recovery_item_types(poisoned,state[\'mana\']<=0)',collector)
        self.assertIn('if recovery_items_ready():break',collector)
        self.assertIn("has_cure=any(item['handle'] in records",collector)
        self.assertNotIn("item['canUse']",collector)
        self.assertIn('PUBLIC_POISON_CURE_UNAVAILABLE',collector)

    def test_campaign_uses_available_phase_door_before_uncured_poison_recovery(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        recover=source.split('def recover_safely',1)[1].split('\ndef collect_floor_healing',1)[0]
        self.assertIn("has_timed_effect(dev,32)",recover)
        self.assertIn('not has_cure and phase_door is not None',recover)
        self.assertIn('threatened=actor_within(prefix,state,4)',recover)
        self.assertIn('should_cast_campaign_phase_door(',recover)
        self.assertLess(recover.index('cast_phase_door(prefix)'),recover.index('for field,maximum,rest in'))

    def test_campaign_checkpoint_path_is_stable_across_child_working_directory(self):
        source=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        self.assertIn("str(artifact_root / 'deepest.sav'))).resolve()",source)
        self.assertIn("'DOTNET_USE_POLLING_FILE_WATCHER': '1'",source)

    def test_aggregate_prepares_and_replays_the_ending_without_campaign_output(self):
        validator=(ROOT/'analysis/validate_recovery.py').read_text()
        story=(ROOT/'Recovery/BurnedTownEntryStorySelfTest.cs').read_text()
        public_gate=(ROOT/'analysis/check_public_save_restart.py').read_text()
        self.assertIn('tempfile.TemporaryDirectory(prefix=\'cotw-prepared-ending-\')',validator)
        self.assertIn("'COTW_PREPARED_ENDING_SAVE_PATH'",validator)
        self.assertIn('env=validation_env',validator)
        self.assertIn('preparedEndingSave',story)
        self.assertIn('RestoreApplicationSave(games[0], preparedEndingSave',story)
        self.assertIn("UseOriginalItem(session, amulet).Story is { Id: 15 }",story)
        self.assertIn('snapshot = session.TransferItem(handle, "hand")',story)
        self.assertIn("return session.UseSelection(choice.SelectionIndex)",story)
        self.assertIn("os.environ.get('COTW_PREPARED_ENDING_SAVE_PATH')",public_gate)
        self.assertIn("state['story']['id'] != 15",public_gate)
        self.assertIn("winner != 'A Total Winner'",public_gate)

    def test_campaign_training_closes_queued_story_before_another_action(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        hunt=source.split('def hunt_until_level',1)[1].split('\ndef train_current_floor',1)[0]
        self.assertLess(hunt.index("if state['story'] is not None:"),hunt.index("scene=request(prefix+'/scene')"))
        self.assertIn("request(prefix+'/story/close',{})",hunt)
        self.assertIn("if state['deathReason'] or state['ending'] is not None:return state,actions",hunt)

    def test_acceptance_reloads_a_matched_death_before_classifying_retreat_block(self):
        source=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        self.assertIn("if blocked_retreat is not None and not has_native_matched_death(result.stdout, [])",source)
        self.assertIn("if blocked_health_retreat is not None and not has_native_matched_death(result.stdout, [])",source)
        self.assertLess(source.index("matched_death=result.returncode==0 and has_native_matched_death(result.stdout,comparisons)"),
                        source.index("if result.returncode:"))
        self.assertLess(source.index("if result.returncode:"),
                        source.index("if blocked_retreat is not None and not has_native_matched_death"))

    def test_campaign_escape_spell_does_not_preempt_a_stair_transition(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        request=source.split('def request(',1)[1].split('def checkpoint_floor(',1)[0]
        self.assertIn("body['action']==9",request)
        self.assertIn("body['action']==10",request)
        self.assertIn("if auto_phase_door and not on_requested_stair and phase_door is not None",request)

    def test_campaign_startup_runs_after_recovery_helpers_are_defined(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertLess(source.index('def retreat_to_town('),source.index("continue_game_id=os.environ.get('COTW_CONTINUE_GAME_ID')"))

    def test_campaign_training_returns_to_town_when_critically_wounded_and_threatened(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        hunt=source.split('def hunt_until_level',1)[1].split('\ndef train_current_floor',1)[0]
        self.assertIn("state['health']*2<=state['maximumHealth']",hunt)
        self.assertIn('emergency_phase_door_used=False',hunt)
        self.assertIn('not emergency_phase_door_used and should_cast_campaign_phase_door(',hunt)
        training=source.split('def train_current_floor',1)[1].split('\ndef campaign_poison_requires_town',1)[0]
        self.assertLess(training.index('state,actions,retreat=hunt_until_level'),training.index('town=retreat_to_town(prefix,state)'))
        self.assertIn("'cause':'requested training recovery' if retreat else 'critical health'",training)
        self.assertIn('PUBLIC_TRAINING_RETREAT_BLOCKED',training)

    def test_campaign_reapproaches_stair_after_floor_item_recovery(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        continuation=source.split('def continue_public_campaign_from_floor',1)[1].split('\nif continue_game_id',1)[0]
        recover=continuation.index('state=collect_floor_healing(prefix,state,level)')
        approach=continuation.index("approach_stair_with_phase_door(prefix,level,19)",recover)
        descend=continuation.index("state=request(prefix+'/move',{'action':10})",approach)
        self.assertLess(recover,approach)
        self.assertLess(approach,descend)

    def test_campaign_compares_rejected_stair_http_action_with_native_driver(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        request=source.split('def request(',1)[1].split('\ndef checkpoint_floor',1)[0]
        failure=request.split('except AssertionError as error:',1)[1].split('    spell_choices=[]',1)[0]
        self.assertIn("body['action'] in range(1,11)",failure)
        self.assertIn("body['action'] in (9,10)",failure)
        self.assertIn("compare_public_step('queued-movement'",failure)
        self.assertIn('PUBLIC_STAIR_HTTP_FAILURE_DIFFERENTIAL_ERROR',failure)
        level_world=(ROOT/'Runtime/LevelWorld.cs').read_text()
        companion=level_world.split('internal void PlaceStairCompanion',1)[1].split('\n    }',1)[0]
        self.assertIn('allowNativeCollision: true',companion)
        summon=level_world.split('void SpawnSummonedCreature',1)[1].split('\n    }',1)[0]
        self.assertNotIn('allowNativeCollision: true',summon)
        phase=source.split('def cast_phase_door',1)[1].split('\ndef ',1)[0]
        self.assertIn("compare_public_step('spell-phase-door'",phase)
        self.assertIn('PHASE_DOOR_HTTP_FAILURE_DIFFERENTIAL_ERROR',phase)
        self.assertIn('PHASE_DOOR_FRAME_FAILURE_DIFFERENTIAL_ERROR',phase)

    def test_campaign_escapes_close_actor_threat_before_using_a_potion(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        request=source.split('def request(',1)[1].split('\ndef checkpoint_floor',1)[0]
        self.assertLess(request.index("escaped=cast_phase_door('/api/games/'+game_id)"),
                        request.index("player=use_item_and_compare('/api/games/'+game_id,potion['handle'])"))

    def test_campaign_mana_potion_reader_matches_recovered_factory_records(self):
        for subtype, percentage, minimum in ((12, 30, 12), (17, 60, 25), (28, 100, 40)):
            raw=bytearray(22)
            raw[0:2]=bytes((1,subtype));raw[8:12]=bytes.fromhex('54021100')
            struct.pack_into('<HHHHH',raw,12,0x1072,0,percentage,minimum,0)
            self.assertTrue(is_mana_restoration_item(bytes(raw)))
            raw[16]^=1
            self.assertFalse(is_mana_restoration_item(bytes(raw)))
        self.assertFalse(is_mana_restoration_item(bytes(22)))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        use=source.split('def use_item_and_compare',1)[1].split('\ndef _compare_public_step',1)[0]
        self.assertIn('is_mana_restoration_item(raw)',use)

    def test_campaign_path_stops_before_first_actor_for_native_combat(self):
        self.assertEqual(route_prefix_to_actor((10,10),(3,3,5),{(12,10)}),((3,),(12,10)))
        self.assertEqual(route_prefix_to_actor((10,10),(3,3,5),set()),((3,3,5),None))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertIn('allow_close_combat=False',source)
        self.assertIn("request(prefix+'/move',{'action':approach[0]},allow_close_combat=allow_close_combat,phase_door_positions=phase_door_positions)",source)

    def test_campaign_item_approach_can_follow_a_public_route_below_half_health(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertIn('allow_route_combat=True',source)
        self.assertIn('for steps in range(512):',source)
        self.assertIn("print('PUBLIC_ROUTE_SEARCH_LIMIT'",source)
        self.assertIn("print('PUBLIC_STAIR_TARGET_NOT_REACHED'",source)
        self.assertNotIn("raise AssertionError(('Route step limit'",source)
        self.assertIn('approach_target(prefix,point,64,64,6,allow_close_combat=True,avoid_actor_distance=0)',source)

    def test_campaign_actor_route_yields_to_story_page_before_attacking(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        blocker=source.split('def fight_route_blocker',1)[1].split('\ndef clear_adjacent_actors',1)[0]
        self.assertIn("if state['story'] is not None:return True",blocker)
        approach=blocker.split('if approach:',1)[1].split("\n    state=request(prefix)['state']",1)[0]
        self.assertTrue(approach.rstrip().endswith("return True"))

    def test_campaign_shield_recasts_when_effect_expires_and_threat_is_clear(self):
        self.assertTrue(should_cast_campaign_shield(True,False))
        self.assertFalse(should_cast_campaign_shield(True,False,False))
        self.assertFalse(should_cast_campaign_shield(True,True))
        self.assertFalse(should_cast_campaign_shield(False,False))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertNotIn('def shield_for_public_floor',source)
        self.assertNotIn('state=shield_for_public_floor(prefix,state,level)',source)

    def test_retreat_prefers_shortest_reachable_stair(self):
        routes={(54,3):[1],(47,9):[1,2,3],(10,10):None}
        self.assertEqual(nearest_target_order(routes),[(54,3),(47,9),(10,10)])

    def test_part_one_targets_nearest_actor_before_far_side_objects(self):
        self.assertEqual(nearest_campaign_target_order([(7,4),(8,4),(55,4),(55,6)],(55,3)),
                         [(55,4),(55,6),(8,4),(7,4)])

    def test_part_one_prioritizes_hrungnir_before_nearby_minions(self):
        self.assertEqual(nearest_campaign_target_order([(55,4),(55,6),(8,4)],(55,3),{(55,6)}),
                         [(55,6),(55,4),(8,4)])

    def test_final_floor_refreshes_when_out_of_mana_or_wounded_near_actor(self):
        self.assertTrue(should_refresh_final_floor(0,28,32,True,False))
        self.assertTrue(should_refresh_final_floor(-1,28,32,True,False))
        self.assertTrue(should_refresh_final_floor(1,28,32,True,False))
        self.assertTrue(should_refresh_final_floor(5,16,32,True,False))
        self.assertTrue(should_refresh_final_floor(0,32,32,False,False))
        self.assertFalse(should_refresh_final_floor(5,32,32,True,False))
        self.assertFalse(should_refresh_final_floor(5,16,32,False,False))
        self.assertFalse(should_refresh_final_floor(5,28,32,False,False))
        self.assertFalse(should_refresh_final_floor(0,28,32,True,True))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        ending=source.split('def finish_public_part_one',1)[1].split('\ndef continue_public_campaign_after_parchment',1)[0]
        self.assertLess(ending.index('state=collect_floor_healing(prefix,state,20)'),
                        ending.index('should_refresh_final_floor('))
        collector=source.split('def collect_floor_healing',1)[1].split('\ndef prepare_for_descent',1)[0]
        self.assertIn("if recovery_items_ready() or not seek_items:return state",collector)
        self.assertIn('Phase Door to escape Level19 threat',ending)
        self.assertLess(ending.index('should_refresh_final_floor('), ending.index('shielding before Hrungnir'))
        self.assertIn("spell['manaCost']<=state['mana']",ending)
        self.assertIn("prepare_shield=shield is not None and not has_player_shield(dev)\n",ending)
        self.assertIn("and prepare_shield:\n        state=cast_shield(prefix)",ending)
        self.assertIn('needs_shield_prep=bool(hrungnir_targets and prepare_shield',ending)
        prepare=source.split('def prepare_for_descent',1)[1].split('\ndef finish_public_part_one',1)[0]
        self.assertNotIn('starting_spell!=5',prepare)
        self.assertIn('shield is not None and not has_player_shield(dev)',prepare)
        self.assertNotIn('next_level<16',prepare)
        self.assertNotIn('and not hrungnir_targets', ending)
        self.assertIn('no reachable safe tile on Level19 for recovery',ending)
        self.assertIn('PUBLIC_FINAL_FLOOR_REFRESH_SKIPPED no reachable Level20 up stair',ending)
        self.assertIn('if not any(path is not None for path in routes.values()):',ending)
        self.assertIn("collect_floor_healing(prefix,state,19)",ending)
        level19=ending.split("Level20 up stair did not reach Level19 for safe recovery",1)[1]
        self.assertEqual(level19.count("state['mana']<=0 and actor_within(prefix,state,4)"),2)
        self.assertIn('Level19 retreat did not reach a safe rest tile within 32 actions',ending)
        self.assertIn("fight_adjacent=os.environ.get('COTW_FIGHT_ADJACENT_FIRST')=='1'",source)
        self.assertIn("request(prefix+'/move',{'action':path[0]},allow_close_combat=True)",ending)
        self.assertIn("request(prefix+'/move',{'action':9},allow_close_combat=True)",ending)
        final_return=ending.rsplit("if state['mana']>0:",1)[1]
        self.assertLess(final_return.index('cast_shield(prefix)'),final_return.index('continue_public_campaign_from_floor(prefix,state)'))

    def test_campaign_phase_door_escapes_blocking_actor_at_half_health(self):
        spell={'index':4,'canCast':True,'manaCost':8}
        self.assertTrue(should_cast_campaign_phase_door(10,20,[spell],8))
        self.assertFalse(should_cast_campaign_phase_door(11,20,[spell],8))
        self.assertFalse(should_cast_campaign_phase_door(10,20,[spell],7))
        self.assertFalse(should_cast_campaign_phase_door(10,20,[spell|{'canCast':False}],8))
        healing={'index':0,'canCast':True,'manaCost':1}
        self.assertTrue(should_cast_campaign_heal(10,20,[healing],1))
        self.assertFalse(should_cast_campaign_phase_door(10,20,[spell,healing],8))
        self.assertTrue(should_cast_campaign_phase_door(10,20,[spell,healing],8,threatened=True))
        self.assertTrue(should_cast_campaign_phase_door(8,11,[spell],8,threatened=True,health_limit=(3,4)))
        self.assertFalse(should_cast_campaign_phase_door(9,11,[spell],8,threatened=True,health_limit=(3,4)))
        cheap_spell=spell|{'manaCost':1}
        self.assertFalse(should_cast_campaign_phase_door(15,20,[cheap_spell],1,threatened=True))
        self.assertFalse(should_cast_campaign_phase_door(14,20,[cheap_spell],1,threatened=True))
        self.assertFalse(should_cast_campaign_phase_door(16,22,[cheap_spell],1,threatened=True))
        self.assertTrue(should_cast_campaign_phase_door(10,20,[cheap_spell],1,threatened=True))
        overdraw_spell=spell|{'manaCost':2}
        self.assertFalse(should_cast_campaign_phase_door(6,14,[overdraw_spell],0,threatened=True))
        self.assertFalse(should_cast_campaign_phase_door(4,14,[overdraw_spell],0,threatened=True))
        self.assertFalse(should_cast_campaign_phase_door(2,14,[overdraw_spell],0,threatened=True))
        self.assertFalse(should_cast_campaign_phase_door(6,14,[overdraw_spell],1,threatened=True))
        self.assertTrue(should_cast_campaign_phase_door(6,14,[spell|{'manaCost':0}],0,threatened=True))
        self.assertFalse(should_cast_campaign_phase_door(1,14,[overdraw_spell],0,threatened=True))
        self.assertFalse(should_cast_campaign_phase_door(6,14,[overdraw_spell],-1,threatened=True))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        request=source.split('def request(',1)[1].split('\ndef checkpoint_floor',1)[0]
        self.assertIn("player['health']*4<=player['maximumHealth']*3",request)
        self.assertLess(request.index("escaped=cast_phase_door('/api/games/'+game_id)"),
                        request.index("player=use_item_and_compare('/api/games/'+game_id,potion['handle'])"))
        retry=source.split('while result is None:',1)[1].split('\ndef return_parchment_to_town',1)[0]
        self.assertLess(retry.index("phase_door=next((spell for spell in state['spells']"),
                        retry.index('if not clear_adjacent_actors(prefix,level):return None'))

    def test_emergency_phase_door_and_retreat_override_training(self):
        phase_door={'index':4,'canCast':True,'manaCost':1}
        self.assertTrue(should_cast_campaign_phase_door(8,23,[phase_door],1,threatened=True))
        self.assertTrue(should_cast_campaign_phase_door(7,23,[phase_door],1,threatened=True))
        self.assertFalse(should_cast_campaign_phase_door(8,23,[phase_door],0,threatened=True))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        request=source.split('def request(',1)[1].split('\ndef checkpoint_floor',1)[0]
        self.assertIn("phase_door=next((spell for spell in player['spells'] if spell['index']==4 and spell['canCast']),None)",request)
        self.assertIn('if auto_phase_door and not on_requested_stair and phase_door is not None',request)
        self.assertIn("(player['x'],player['y']) not in phase_door_positions",request)
        self.assertNotIn('training_attack',request)
        self.assertNotIn('critical_health',request)
        retreat=source.split("if type(body.get('action')) is int and body['action'] in range(1,9)",1)[1].split("fight_adjacent=os.environ.get('COTW_FIGHT_ADJACENT_FIRST')",1)[0]
        self.assertIn('not allow_close_combat:',retreat)

    def test_campaign_http_blocks_unaffordable_helper_casts_before_post(self):
        import urllib.request
        source = ast.parse((ROOT/'analysis/check_dungeon_entry_http.py').read_text())
        function = next(node for node in source.body if isinstance(node, ast.FunctionDef) and node.name == 'http_request')
        namespace = {'json': json, 'urllib': urllib, 'BASE': 'http://local-test'}
        exec(compile(ast.Module(body=[function], type_ignores=[]), '<campaign-http>', 'exec'), namespace)
        calls = []
        player = {}
        class Response(io.BytesIO):
            status = 200
        def respond(request):
            calls.append(request.get_method())
            return Response(json.dumps({'state': player} if request.data is None else {'accepted': True}).encode())
        with patch('urllib.request.urlopen', side_effect=respond):
            for mana, cost, affordable in ((0, 1, False), (1, 2, False), (-1, 1, False), (2, 2, True), (0, 0, True)):
                with self.subTest(mana=mana, cost=cost):
                    player.update(mana=mana, spells=[{'index': 4, 'manaCost': cost}])
                    calls.clear()
                    if affordable:
                        self.assertTrue(namespace['http_request']('/api/games/one/spells/cast', {'index': 4})['accepted'])
                    else:
                        with self.assertRaisesRegex(ValueError, 'available mana'):
                            namespace['http_request']('/api/games/one/spells/cast', {'index': 4})
                    self.assertEqual(calls, ['GET', 'POST'] if affordable else ['GET'])
            calls.clear()
            namespace['http_request']('/api/games/one/move', {'action': 3})
            self.assertEqual(calls, ['POST'])

    def test_campaign_rest_compares_native_during_slow_poison(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        health=source.split('def rest_for_health',1)[1].split('\ndef rest_for_mana',1)[0]
        mana=source.split('def rest_for_mana',1)[1].split('\ndef request',1)[0]
        self.assertIn("compare_public_step('health-rest'",health)
        self.assertIn("compare_public_step('mana-rest'",mana)
        self.assertNotIn('PUBLIC_HEALTH_REST_SKIPPED',health)
        self.assertNotIn('PUBLIC_MANA_REST_SKIPPED',mana)
    def setUp(self):
        self.ledger = json.loads((ROOT / 'analysis/recovery/episode-1-ledger.json').read_text())
        self.entries = {'e1-calendar': {'status': 'stub', 'owner': 'maintainer', 'missingOperations': ['1058:0bb0']},
                        'e2-calendar': {'status': 'stub', 'owner': 'maintainer', 'missingOperations': ['1040:0bb6']}}

    def test_public_campaign_comparator_requires_a_shared_clock(self):
        env = dict(os.environ, CASTLE_HTTP_BASE='http://127.0.0.1:1')
        env.pop('COTW_TEST_NOW', None)
        result = subprocess.run([sys.executable, str(ROOT / 'analysis/check_dungeon_entry_http.py')],
                                cwd=ROOT, env=env, capture_output=True, text=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('same fixed instant used by the public HTTP host', result.stderr)
        self.assertNotIn('PUBLIC_GAME_ID', result.stdout)

    def test_public_campaign_comparator_rejects_startup_zone_or_instant_mismatch(self):
        host = {'utcNow': '1993-08-07T14:22:09+00:00', 'offsetSeconds': 28800, 'hasDaylight': True}
        self.assertTrue(native_comparison_clock_matches(host, '1993-08-07T14:22:09Z'))
        self.assertFalse(native_comparison_clock_matches(host, '1993-08-07T14:22:10Z'))
        self.assertFalse(native_comparison_clock_matches(host | {'offsetSeconds': 0, 'hasDaylight': False},
                                                         '1993-08-07T14:22:09Z'))

    def test_campaign_magic_arrow_uses_native_managed_comparison_for_every_death_stage(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertIn("compare_public_step('spell-magic-arrow'",source)
        self.assertNotIn('UNVALIDATED_PUBLIC_MAGIC_ARROW_DEATH',source)
        self.assertNotIn('magic_arrow_unvalidated_death',source)

    def test_repository_ledger_and_admission_audits_are_enforced(self):
        check_recovery_ledger.main()
        check_recovery_admissions.main()

    def test_ledger_rejects_invalid_status_missing_operation_and_missing_test(self):
        for field, value in [('status', 'finished'), ('missingOperations', []),
                             ('owningTests', ['MissingSelfTest']), ('nativeAddress', 'unknown')]:
            with self.subTest(field=field):
                bad = copy.deepcopy(self.ledger)
                bad['entries'][0][field] = value
                with self.assertRaises(ValueError):
                    validate(bad)

    def test_ledger_rejects_missing_fields_duplicate_ids_and_unverified_generality(self):
        for change in ('field', 'duplicate', 'general'):
            bad = copy.deepcopy(self.ledger)
            if change == 'field':
                del bad['entries'][0]['owner']
            elif change == 'duplicate':
                bad['entries'].append(bad['entries'][0])
            else:
                bad['entries'][0]['status'] = 'general'
                bad['entries'][0]['missingOperations'] = []
                bad['entries'][0]['lastVerifiedCommit'] = None
            with self.subTest(change=change), self.assertRaises(ValueError):
                validate(bad)

    def test_effect_ledger_target_must_match_native_inventory(self):
        bad = copy.deepcopy(self.ledger)
        entry = next(entry for entry in bad['entries'] if entry['id'] == 'e1-effect-140')
        entry['entryPoints'] = ['1080:070a case 0x8c -> 0000']
        with self.assertRaisesRegex(ValueError, 'target changed'):
            validate(bad)

    def test_effect_ledger_must_account_for_all_native_dispatch_slots(self):
        bad = copy.deepcopy(self.ledger)
        bad['entries'] = [entry for entry in bad['entries'] if entry['id'] != 'e1-effect-1']
        for entry in bad['entries']:
            entry['dependencies'] = [dependency for dependency in entry['dependencies'] if dependency != 'e1-effect-1']
        with self.assertRaisesRegex(ValueError, 'Every native effect dispatch case'):
            validate(bad)

    def test_held_out_reservation_rejects_duplicates_and_invalid_builds(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-held-out-reservation.json').read_text())
        validate_reservation(reservation)
        for change in ('duplicate', 'build', 'floor', 'status'):
            bad = copy.deepcopy(reservation)
            if change == 'duplicate': bad['seeds'][1] = bad['seeds'][0]
            elif change == 'build': bad['builds'][0]['attributes'][0] = 73
            elif change == 'floor': bad['floors'].pop()
            else: bad['status'] = 'passed'
            with self.subTest(change=change), self.assertRaises(ValueError):
                validate_reservation(bad)
        for field, value in [('seedsPassed', 31), ('actionsCompared', 0), ('startingState', 'clean-start')]:
            bad = copy.deepcopy(reservation)
            bad['validation'][field] = value
            with self.subTest(validation=field), self.assertRaises(ValueError):
                validate_reservation(bad)

    def test_custom_handler_reservation_rejects_duplicate_or_unbalanced_inputs(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-custom-handler-held-out-reservation.json').read_text())
        validate_custom_handler_reservation(reservation)
        for change in ('duplicate-seed', 'unbalanced-handler', 'invalid-health', 'status'):
            bad = copy.deepcopy(reservation)
            if change == 'duplicate-seed': bad['cases'][1]['seed'] = bad['cases'][0]['seed']
            elif change == 'unbalanced-handler': bad['cases'][0]['handler'] = 'manticore'
            elif change == 'invalid-health': bad['cases'][0]['playerHealth'] = bad['cases'][0]['playerMaximum'] + 1
            else: bad['status'] = 'passed'
            with self.subTest(change=change), self.assertRaises(ValueError):
                validate_custom_handler_reservation(bad)

    def test_rune_return_expiry_reservation_requires_heldout_native_cases_and_limit(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-rune-return-expiry-held-out-reservation.json').read_text())
        validate_rune_return_expiry_reservation(reservation)
        for change in ('duplicate', 'status', 'unreported-limit'):
            bad = copy.deepcopy(reservation)
            if change == 'duplicate': bad['cases'][1]['nativeTrace'] = bad['cases'][0]['nativeTrace']
            elif change == 'status': bad['status'] = 'reserved'
            else: bad['validation']['nativeCachePayloadRestoration'] = 'pass'
            with self.subTest(change=change), self.assertRaises(ValueError):
                validate_rune_return_expiry_reservation(bad)

    def test_thief_escape_reservation_rejects_duplicate_seeds_and_incomplete_results(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-escape-held-out-reservation.json').read_text())
        validate_thief_escape_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['seed'] = bad['cases'][0]['seed']
        with self.assertRaises(ValueError):
            validate_thief_escape_reservation(bad)
        bad = copy.deepcopy(reservation)
        bad['status'] = 'validated'
        bad['validation'] = {'status': 'all-gameplay-comparisons-match', 'casesPassed': 11,
                             'randomDraws': 1, 'validatedByCommit': 'deadbee'}
        with self.assertRaises(ValueError):
            validate_thief_escape_reservation(bad)

    def test_thief_escape_topology_reservation_requires_both_halves_and_full_result(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-escape-topology-held-out-reservation.json').read_text())
        validate_thief_escape_topology_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['cases'][0]['blockedRectangle'][2] = 64
        with self.assertRaises(ValueError):
            validate_thief_escape_topology_reservation(bad)

    def test_thief_escape_fallback_reservation_requires_reproducible_history(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-thief-escape-fallback-held-out-reservation.json').read_text())
        validate_thief_escape_fallback_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['retiredInputs'] = []
        with self.assertRaisesRegex(ValueError, 'missing retired-input history'):
            validate_thief_escape_fallback_reservation(bad)
        bad = copy.deepcopy(reservation)
        bad['status'] = 'validated'
        bad['validation'] = {'status': 'all-gameplay-comparisons-match', 'casesPassed': 1,
                             'randomDraws': 16, 'validatedByCommit': 'deadbee'}
        with self.assertRaises(ValueError):
            validate_thief_escape_topology_reservation(bad)

    def test_clock_rebase_reservation_rejects_duplicate_or_incomplete_matrix(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-clock-rebase-held-out-reservation.json').read_text())
        validate_clock_rebase_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['seed'] = bad['cases'][0]['seed']
        with self.assertRaises(ValueError):
            validate_clock_rebase_reservation(bad)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['difficulty'] = bad['cases'][0]['difficulty']
        with self.assertRaises(ValueError):
            validate_clock_rebase_reservation(bad)

    def test_calendar_rollover_reservation_rejects_duplicate_or_incomplete_matrix(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-calendar-rollover-held-out-reservation.json').read_text())
        validate_calendar_rollover_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['seed'] = bad['cases'][0]['seed']
        with self.assertRaises(ValueError):
            validate_calendar_rollover_reservation(bad)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['difficulty'] = bad['cases'][0]['difficulty']
        with self.assertRaises(ValueError):
            validate_calendar_rollover_reservation(bad)

    def test_custom_due_reservation_rejects_duplicate_or_unbalanced_cases(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-custom-due-held-out-reservation.json').read_text())
        validate_custom_due_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['seed'] = bad['cases'][0]['seed']
        with self.assertRaises(ValueError):
            validate_custom_due_reservation(bad)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['due'] = bad['cases'][0]['due']
        with self.assertRaises(ValueError):
            validate_custom_due_reservation(bad)

    def test_manticore_viewport_bypass_reservation_requires_two_held_out_inputs(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-manticore-viewport-bypass-held-out-reservation.json').read_text())
        validate_manticore_viewport_bypass_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['seed'] = bad['cases'][0]['seed']
        with self.assertRaises(ValueError):
            validate_manticore_viewport_bypass_reservation(bad)

    def test_world_effect_7c_reservation_covers_each_spawn_outcome(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7c-held-out-reservation.json').read_text())
        validate_world_effect_7c_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['id'] = bad['cases'][0]['id']
        with self.assertRaises(ValueError):
            validate_world_effect_7c_reservation(bad)

    def test_explicit_species_group_overflow_is_reserved_and_disjoint(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7c-explicit-species-held-out-reservation.json').read_text())
        validate_world_effect_7c_explicit_species_reservation(reservation)
        base = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7c-held-out-reservation.json').read_text())
        self.assertTrue({case['seed'] for case in reservation['cases']}.isdisjoint(case['seed'] for case in base['cases']))
        bad = copy.deepcopy(reservation)
        bad['cases'][0]['species'] = 0xffff
        with self.assertRaises(ValueError):
            validate_world_effect_7c_explicit_species_reservation(bad)

    def test_timed_queue_reservation_is_fixed_and_well_formed(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-timed-queue-held-out-reservation.json').read_text())
        self.assertTrue(reservation['reservedBeforeDifferential'])
        self.assertIn(reservation['status'], ('reserved-not-run', 'validated'))
        cases = reservation['cases']
        self.assertEqual(len(cases), 12)
        self.assertEqual(len({case['id'] for case in cases}), 12)
        self.assertEqual(len({case['seed'] for case in cases}), 12)
        self.assertTrue(any(case['fast'] and case['slow'] for case in cases))
        for case in cases:
            self.assertEqual(set(case) & {'fast', 'slow'}, {'fast', 'slow'})
            for effect in case['fast'] + case['slow']:
                self.assertEqual(len(effect), 5)
                self.assertGreater(effect[0], 0)
                self.assertIn(effect[1], (0x20, 0x90))
        if reservation['status'] == 'validated':
            self.assertEqual(reservation['validation']['casesPassed'], 12)
            self.assertEqual(reservation['validation']['result'], 'all-gameplay-comparisons-match')
            self.assertEqual(reservation['validation']['orderedRandomDraws'], 0)
            self.assertEqual(len(reservation['validation']['validatedByCommit']), 7)

    def test_effect_1_to_7_equipment_dispatch_reservation_is_fixed(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-1-7-held-out-reservation.json').read_text())
        check_recovery_ledger.validate_effect_1_7_equipment_reservation(reservation)
        for change in ('duplicate', 'dispatch', 'status'):
            bad = copy.deepcopy(reservation)
            if change == 'duplicate': bad['cases'][1]['id'] = bad['cases'][0]['id']
            elif change == 'dispatch': bad['cases'][0]['type'] = 8
            else: bad['status'] = 'passed'
            with self.subTest(change=change), self.assertRaises(ValueError):
                check_recovery_ledger.validate_effect_1_7_equipment_reservation(bad)

    def test_world_effect_0d_expiry_reservation_is_validated(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-0d-held-out-reservation.json').read_text())
        self.assertTrue(reservation['reservedBeforeDifferential'])
        self.assertEqual(reservation['status'], 'validated')
        self.assertEqual(len({case['id'] for case in reservation['cases']}), 4)
        self.assertEqual(reservation['validation']['casesPassed'], 4)
        self.assertEqual(reservation['validation']['orderedRandomDraws'], 71)

    def test_world_effect_0e_expiry_reservation_is_validated(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-0e-held-out-reservation.json').read_text())
        self.assertTrue(reservation['reservedBeforeDifferential'])
        self.assertEqual(reservation['status'], 'validated')
        self.assertEqual(len({case['id'] for case in reservation['cases']}), 4)
        self.assertEqual(reservation['validation']['casesPassed'], 4)
        self.assertEqual(reservation['validation']['orderedRandomDraws'], 71)

    def test_world_effect_19_expiry_reservation_is_validated(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-19-held-out-reservation.json').read_text())
        self.assertTrue(reservation['reservedBeforeDifferential'])
        self.assertEqual(reservation['status'], 'validated')
        self.assertEqual(len({case['id'] for case in reservation['cases']}), 4)
        self.assertEqual(reservation['validation']['casesPassed'], 4)
        self.assertEqual(reservation['validation']['orderedRandomDraws'], 71)

    def test_world_effect_1a_expiry_reservation_is_validated(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-1a-held-out-reservation.json').read_text())
        self.assertTrue(reservation['reservedBeforeDifferential'])
        self.assertEqual(reservation['status'], 'validated')
        self.assertEqual(len({case['id'] for case in reservation['cases']}), 4)
        self.assertEqual(reservation['validation']['casesPassed'], 4)
        self.assertEqual(reservation['validation']['orderedRandomDraws'], 71)

    def test_effect_23_27_reservation_requires_all_five_dispatch_cases(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-23-27-held-out-reservation.json').read_text())
        validate_effect_23_27_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['cases'][2]['id'] = bad['cases'][0]['id']
        with self.assertRaises(ValueError):
            validate_effect_23_27_reservation(bad)
        bad = copy.deepcopy(reservation)
        bad['cases'][0]['effectType'] = 0x28
        with self.assertRaises(ValueError):
            validate_effect_23_27_reservation(bad)

    def test_effect_28_2d_reservation_requires_all_six_cases_and_arithmetic_boundaries(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-effect-28-2d-held-out-reservation.json').read_text())
        validate_effect_28_2d_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['id'] = bad['cases'][0]['id']
        with self.assertRaises(ValueError):
            validate_effect_28_2d_reservation(bad)
        bad = copy.deepcopy(reservation)
        bad['cases'][0]['effectType'] = 0x27
        with self.assertRaises(ValueError):
            validate_effect_28_2d_reservation(bad)

    def test_world_effect_7d_reservation_requires_expiry_and_control_inputs(self):
        reservation = json.loads((ROOT / 'analysis/recovery/episode-1-world-effect-7d-held-out-reservation.json').read_text())
        validate_world_effect_7d_reservation(reservation)
        bad = copy.deepcopy(reservation)
        bad['cases'][1]['seed'] = bad['cases'][0]['seed']
        with self.assertRaises(ValueError):
            validate_world_effect_7d_reservation(bad)
        bad = copy.deepcopy(reservation)
        bad['cases'][0]['elapsed'] = 599
        with self.assertRaises(ValueError):
            validate_world_effect_7d_reservation(bad)

    def test_reserved_seed_literals_are_rejected_in_development_sources(self):
        seed = 0x1234abcd
        for literal in ('0x1234abcd', '0X1234_ABCD', '305441741', '305_441_741'):
            with self.subTest(literal=literal), self.assertRaises(ValueError):
                validate_reserved_literals([seed], {'probe.py': 'seed = ' + literal})
        validate_reserved_literals([seed], {'probe.py': 'seed = 0x1234abce'})

    def test_admission_growth_and_duplicates_fail_but_removal_passes(self):
        line = 'if (seed == 123) throw new NotSupportedException();'
        allowed = {'Game.cs': [line]}
        check_admissions({}, allowed)
        check_admissions(allowed, allowed)
        for actual in ({'New.cs': [line]}, {'Game.cs': [line, line]}):
            with self.assertRaises(ValueError):
                check_admissions(actual, allowed)

    def test_hash_seed_oracle_and_captured_position_are_candidates(self):
        for line in ['if (seed == 3) return;', 'if (capturedPosition == position) return;',
                     'Load("evidence/ghidra/world.json");', 'GetManifestResourceStream(name);', 'RecoveryEvidenceAccess.Open(name);',
                     'item.SequenceEqual(Convert.FromHexString("0206"))',
                     'static readonly byte[] Record = Convert.FromHexString("010d");',
                     'const string key = "' + 'a' * 64 + '";']:
            with self.subTest(line=line):
                self.assertEqual(candidates(line), [line])
        self.assertEqual(candidates('// Native evidence/ghidra reference'), [])

    def test_public_campaign_probe_does_not_save_each_death_as_a_fixture(self):
        source = (ROOT / 'analysis/check_dungeon_entry_http.py').read_text()
        self.assertNotIn('NamedTemporaryFile', source)
        self.assertNotIn('COTW_STOP_AFTER_PARCHMENT_RETURN', source)
        self.assertNotIn('PUBLIC_DEATH_STATE', source)
        self.assertIn('PUBLIC_DEATH', source)
        gate = (ROOT / 'analysis/check_public_save_restart.py').read_text()
        self.assertNotIn('COTW_STOP_AFTER_PARCHMENT_RETURN', gate)
        self.assertIn('COTW_PREPARED_ENDING_SAVE_PATH', gate)
        self.assertNotIn('analysis/recovery/episode-1-pre-ending.sav', gate)
        self.assertIn('fresh-process replay', gate)
        campaign = (ROOT / 'analysis/accept_episode_one_ending.py').read_text()
        self.assertIn('COTW_ENDING_ACCEPTANCE_BUDGET_SECONDS', campaign)
        self.assertIn('COTW_ENDING_SAVE_PATH', (ROOT / 'analysis/check_dungeon_entry_http.py').read_text())

    def test_aggregate_runs_public_temple_modal_flow(self):
        validator = (ROOT / 'analysis/validate_recovery.py').read_text()
        self.assertIn('analysis/check_church_dialog_http.py', validator)

    def test_resumed_level6_parchment_uses_the_public_return_route(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertIn("state['area']==6 and any('parchment' in item['name'].casefold()",source)
        self.assertIn("os.environ['COTW_CONTINUE_PARCHMENT']='1'",source)
        self.assertIn("if os.environ.get('COTW_CONTINUE_PARCHMENT')=='1':",source)

    def test_campaign_town_recovery_shops_for_cures_before_dungeon_reentry(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        shop=source.split('def shop_for_campaign_recovery',1)[1].split('\ndef recover_safely',1)[0]
        self.assertIn("approach_target(prefix,(10,38),48,40,1)",shop)
        self.assertIn("is_cure_poison_item,'poison-cure'",shop)
        self.assertIn("is_synchronous_healing_item,'healing-potion'",shop)
        self.assertIn("target_price=campaign_recovery_funding_target",shop)
        self.assertIn("state['health']<state['maximumHealth']",shop)
        self.assertIn("not item['canSell'] or item['handle'] in equipped",shop)
        self.assertIn('if not campaign_recovery_sale_candidate(raw):continue',shop)
        self.assertIn("if raw[0]==20:continue",shop)
        self.assertIn('PUBLIC_TOWN_SALE_FOR_RECOVERY',shop)
        self.assertIn("weapon=choose_weapon_upgrade",shop)
        self.assertIn("'weapon:'+weapon['name']",shop)
        continuation=source.split("if continue_game_id and os.environ.get('COTW_CONTINUE_CAMPAIGN')=='1' and state['area']==1:",1)[1].split("if continue_game_id and os.environ.get('COTW_CONTINUE_CAMPAIGN')=='1' and state['area']>=7:",1)[0]
        self.assertLess(continuation.index('shop_for_campaign_recovery(prefix,state)'),
                        continuation.index("enter_mine_from_town(prefix)"))
        self.assertLess(continuation.index('shop_for_campaign_recovery(prefix,state)'),
                        continuation.index('state=use_town_poison_service(prefix,state)',
                                           continuation.index('shop_for_campaign_recovery(prefix,state)')))
        connector=continuation.split("state=enter_mine_from_town(prefix)",1)[1]
        self.assertLess(connector.index("if state['deathReason']"),connector.index("if state['area']!=2"))
        self.assertIn("PUBLIC_CAMPAIGN_TOWN_RECOVERY_DEATH",connector)
        vertical=source.split("if os.environ.get('COTW_RETURN_AFTER_LEVEL3')=='1':",1)[1].split("if os.environ.get('COTW_CONTINUE_PARCHMENT')=='1':",1)[0]
        self.assertIn('shop_for_campaign_recovery(prefix,before)',vertical)
        self.assertIn('town recovery shop -> save/load',vertical)
        self.assertNotIn('if not bought and not poisoned:',shop)
        self.assertIn('state=shop_in_recovery_town(prefix,state)',shop)
        self.assertIn('Public town shop kept reopening after four close commands.',shop)
        self.assertIn("if state['merchant'] is not None:state=request(prefix+'/merchant/close',{})",shop)
        self.assertIn("obj['state'][5]>>2==7",shop)

    def test_campaign_town_retreat_clears_an_actor_occupying_the_up_stair(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        retreat=source.split('def retreat_to_town',1)[1].split('\ndef walk_to_public_event',1)[0]
        stair=retreat.split("if here['terrain']==18:",1)[1].split('if level==7:',1)[0]
        self.assertIn('for _ in range(64):',stair)
        self.assertIn("(obj['position']['x'],obj['position']['y'])==(state['x'],state['y'])",stair)
        self.assertIn("state=request(prefix+'/move',{'action':9})",stair)
        self.assertIn("if state['area']!=level:break",stair)

    def test_campaign_town_retreat_keeps_townward_stair_order_and_can_clear_blockers(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        stair=source.split('def approach_stair(',1)[1].split('\ndef stair_routes',1)[0]
        self.assertIn('ordered=campaign_town_stair_order(data,level,',stair)
        self.assertIn('elif prefer_nearest or (terrain==19 and (3<=level<=5 or level>=10)):ordered=nearest_target_order(routes)',stair)
        self.assertIn('allow_close_combat=prefer_town,',stair)
        self.assertNotIn('allow_close_combat=prefer_nearest,',stair)
        self.assertIn('allow_route_combat=True',stair)

    def test_level_entry_preflights_source_records_without_actor_species_admissions(self):
        source=(ROOT/'Runtime/LevelWorld.cs').read_text()
        can_enter=source.split('public bool CanEnter(ushort level, ushort entry)',1)[1].split('\n    internal void RequireCanEnter',1)[0]
        cleanup=source.split('bool CanReleaseSourceWorld()',1)[1].split('\n    public bool CanEnter',1)[0]
        self.assertIn('!CanReleaseSourceWorld()',can_enter)
        self.assertIn('LevelStorage.Encode(Data, World.MapObjects, index => handles[index], items.Record)',cleanup)
        self.assertIn('items.Record(registry)',cleanup)
        self.assertIn('ItemStore.Word(list, 0) > ItemStore.Word(list, 2)',cleanup)
        self.assertIn('items.Record(ItemStore.Word(list, 4 + index * 2))',cleanup)
        self.assertNotIn('firstDungeonConnectorRoute',can_enter)
        self.assertNotIn('World.MapObjects.Values.All',can_enter)
        self.assertNotIn('items.Record(actor)[1]',cleanup)

    def test_failed_public_movement_compares_the_exact_native_input(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        handler=source.split('except AssertionError as error:',1)[1].split('\n    spell_choices=[]',1)[0]
        self.assertIn("body['action'] in range(1,11)",handler)
        self.assertIn("'PUBLIC_MOVE_HTTP_FAILURE_DIFFERENTIAL'",handler)
        self.assertIn("movement_input(body['action'],[]),pre_state",handler)

    def test_ending_acceptance_checkpoints_and_resumes_the_deepest_public_save(self):
        route=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        self.assertIn("target.with_suffix(target.suffix+'.tmp')",route)
        self.assertIn("'/api/games/load'",acceptance)
        self.assertIn('def report_result(started, budget, code, outcome, detail=None):',acceptance)
        self.assertIn("line.startswith('INCOMPLETE ')",acceptance)
        self.assertIn("'repeated-native-matched-death'",acceptance)
        self.assertIn('budgetSeconds={budget} exitCode={code} outcome={outcome}',acceptance)
        self.assertIn("'COTW_CONTINUE_CAMPAIGN':'1'",acceptance)
        self.assertIn("'COTW_DIFFICULTY': str(args.difficulty)",acceptance)
        self.assertIn("'COTW_MIN_LEVEL_BEFORE_DESCENT': '1'",acceptance)
        self.assertIn("'COTW_DEPTH_SCALED_TRAINING': '1'",acceptance)
        self.assertIn("'depthScaledTarget':'max(minimumLevel,3 if nativeDepth>=4 else 2,(nativeDepth+2)//3)'",acceptance)
        self.assertIn("'trainingIterationLimit':256",acceptance)
        self.assertIn('not a native descent requirement',acceptance)
        self.assertIn("'connectorTrainingTarget':'max(minimumLevel,2)'",acceptance)
        for field in ('trainingRecoveryPolicy','cachedRetreatRoutePolicy','emptySlotProtectionPolicy'):
            self.assertIn(repr(field)+':',acceptance)
        self.assertIn("'attemptLimit':attempt_limit",acceptance)
        self.assertIn("attempt_limit=int(os.environ.get('COTW_ENDING_ACCEPTANCE_ATTEMPT_LIMIT','1'))",acceptance)
        self.assertIn("fixed_attributes='[72,20,72,66]'",acceptance)
        self.assertIn("'startingSpell':4,'preferredSpell':5",acceptance)
        self.assertIn("'minimumLevelBeforeDescent':1",acceptance)
        self.assertIn("'poisonRecoveryPolicy':'precollect-floor-cures; sell-nonusable-unequipped-nonstory-items; retry-church-after-shop'",acceptance)
        self.assertIn("'COTW_STARTING_SPELL': '4'",acceptance)
        self.assertIn("'COTW_PREFERRED_SPELL': '5'",acceptance)
        self.assertNotIn("'COTW_PRECAST_PHASE_DOOR_LEVEL3': '1'",acceptance)
        self.assertNotIn("'COTW_RETREAT_TO_TOWN':'1'",acceptance)
        self.assertIn("'COTW_PREPARED_ENDING_SAVE_PATH'",acceptance)
        self.assertNotIn("ROOT / 'analysis/recovery/episode-1-deepest.sav'",acceptance)
        self.assertIn("'event':'matched-death'",acceptance)
        self.assertNotIn("'COTW_RETREAT_TO_TOWN': '1'",acceptance)
        self.assertIn("/tmp/cotw-e1-ending-acceptance-v8-{attempt_index}",acceptance)
        self.assertIn('PUBLIC_CAMPAIGN_RETREAT_TOWN ',acceptance)
        self.assertIn('PUBLIC_CAMPAIGN_TOWN_RECOVERY_RETURN',route)
        self.assertNotIn("fight_adjacent_first='1'",acceptance)
        self.assertNotIn('adjacent-attack tactics',acceptance)
        self.assertIn("for predicate,label in ((is_cure_poison_item,'POISON_CURE')",route)
        self.assertIn("metadata_temporary=meta.with_suffix(meta.suffix+'.tmp')",route)
        self.assertIn("not path.endswith('/spells/frame')",route)
        self.assertLess(acceptance.index('matched_death=result.returncode==0 and has_native_matched_death'),
                        acceptance.index('if result.returncode:'))

    def test_ending_acceptance_resume_requires_explicit_save_and_log_paths(self):
        script=ROOT/'analysis/accept_episode_one_ending.py'
        env=os.environ.copy()
        env.pop('COTW_ENDING_ACCEPTANCE_ARTIFACT_DIR',None)
        env.pop('COTW_ENDING_ACCEPTANCE_LOG',None)
        result=subprocess.run([sys.executable,str(script),'--resume'],cwd=ROOT,env=env,
                              text=True,capture_output=True,timeout=10)
        self.assertEqual(result.returncode,2)
        self.assertIn('requires explicit --artifact-dir and --attempt-log paths',result.stderr)

    def test_depleted_checkpoint_on_townward_stair_uses_public_town_recovery(self):
        route=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        recovery=route.split("if continue_game_id and os.environ.get('COTW_CONTINUE_CAMPAIGN')",1)[1].split(
            "if os.environ.get('COTW_CAST_PHASE_DOOR_AREA2')",1)[0]
        self.assertIn("state['area'] in range(3,7) and state['mana']<=0",recovery)
        self.assertIn("['terrain']==18",recovery)
        self.assertIn('state=retreat_to_town(prefix,state)',recovery)
        self.assertIn("'checkpointRecoveryPolicy':'return via a townward stair when mana is depleted and the checkpoint is already on that stair'",acceptance)

    def test_ending_acceptance_keeps_live_session_after_non_death_level6_progress(self):
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        self.assertIn("'INCOMPLETE level6 item inspection'",acceptance)
        self.assertIn("'INCOMPLETE parchment held but return-to-town route did not reach its story prompt.'",acceptance)
        self.assertIn("live_state!=previous_live_state",acceptance)
        self.assertIn("'CONTINUE same public session after non-death Level6 item-route progress'",acceptance)
        self.assertIn("'/api/games/load'",acceptance)

    def test_ending_acceptance_resumes_the_public_session_after_town_recovery(self):
        from accept_episode_one_ending import public_game_id
        self.assertEqual(public_game_id('PUBLIC_GAME_ID /api/games/abc-123'), 'abc-123')
        self.assertIsNone(public_game_id('PUBLIC_CAMPAIGN_RETREAT_TOWN {"area":1}'))
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        town=acceptance.split("if 'PUBLIC_CAMPAIGN_RETREAT_TOWN '",1)[1].split('comparisons=[]',1)[0]
        self.assertIn("'COTW_CONTINUE_GAME_ID':game_id",town)
        self.assertIn("'COTW_DEEPEST_RANK':str(meta['rank'])",town)
        self.assertIn("'event':'town-recovery'",town)

    def test_poison_retreat_without_a_reachable_stair_is_reported_as_route_blocked(self):
        route=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        training=route.split('def train_current_floor',1)[1].split('\ndef campaign_poison_requires_town',1)[0]
        self.assertIn("'PUBLIC_POISON_RETREAT_BLOCKED '",training)
        self.assertIn("'operation':'up-stair route to town'",training)
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        self.assertIn("line.startswith('PUBLIC_POISON_RETREAT_BLOCKED ')",acceptance)
        self.assertIn("'campaign-blocked'",acceptance)

    def test_resumed_phase_door_death_reaches_campaign_death_classifier(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertNotIn("if continue_game_id and state['area']==3 and os.environ.get('COTW_PRECAST_PHASE_DOOR_LEVEL3')=='1':",source)
        self.assertIn("if os.environ.get('COTW_PRECAST_PHASE_DOOR_LEVEL3')=='1':",source)
        self.assertIn("if state['deathReason']:\n    classification=death_comparisons[-1]['status']",source)
        self.assertTrue(has_native_matched_death(
            'PUBLIC_PHASE_DOOR_CAST Killed by Hrungnir native-managed-public-match RNG 7', []))
        self.assertTrue(has_native_matched_death(
            'PUBLIC_ITEM_USE 24588 -14 / 32 Killed by Hrungnir native-managed-public-match RNG 309', []))
        self.assertFalse(has_native_matched_death('PUBLIC_PHASE_DOOR_CAST survived native-managed-public-match RNG 7', []))
        self.assertFalse(has_native_matched_death(
            'PUBLIC_MOVE_HTTP_FAILURE_DIFFERENTIAL {"status":"native-managed-public-match"}',
            [{'status':'native-managed-public-match'}]))
        self.assertFalse(has_native_matched_death(
            'EXPECTED OUTCOME floor progression: native-managed-public-match; no death event occurred',
            [{'status':'native-managed-public-match'}]))

    def test_campaign_closes_story_opened_by_an_adjacent_attack_before_more_movement(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        attack=source.index("result=http_request(path,{'action':attack},expected)")
        close=source.index("while result.get('story') is not None:",attack)
        retry=source.index("if story_opened:",close)
        self.assertLess(attack,close)
        self.assertLess(close,retry)

    def test_campaign_adjacent_attack_burst_yields_to_emergency_recovery_at_half_health(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        attack=source.index("result=http_request(path,{'action':attack},expected)")
        yield_to_recovery=source.index("if player['health']*2<=player['maximumHealth']:return player",attack)
        self.assertLess(attack,yield_to_recovery)
        self.assertLess(yield_to_recovery,source.index("else:raise AssertionError('Sixteen adjacent attacks",attack))

    def test_campaign_retreat_uses_an_up_stair_under_the_player_before_routing_around_actors(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        retreat=source.split('def retreat_to_town',1)[1].split('\ndef ',1)[0]
        self.assertIn('state=collect_floor_healing(prefix,state,level,seek_items=False)',retreat)
        self.assertIn("if here['terrain']==18:",retreat)
        self.assertIn("request(prefix+'/move',{'action':9})",retreat)

    def test_campaign_emergency_phase_door_recognizes_ranged_fire(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        escape=source.split('if auto_phase_door and not on_requested_stair',1)[1].split('escaped=cast_phase_door',1)[0]
        self.assertIn("actor_within('/api/games/'+game_id,player,4) or",escape)
        self.assertIn('ranged_actor_can_interrupt_rest(prefix,player)',escape)

    def test_campaign_uses_held_healing_but_defers_bag_transfers_under_threat(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        healing=source.split("if not leaving_up_stair and player['area']>=3 and player['health']*2<=player['maximumHealth']:",1)[1].split('\n        if not leaving_up_stair and not heal_first:',1)[0]
        self.assertIn('is_synchronous_healing_item',healing)
        self.assertIn('use_item_and_compare',healing)
        self.assertIn('available=ready if (actor_within(prefix,player,4) or',healing)
        self.assertIn("ranged_actor_can_interrupt_rest(prefix,player)) else ready+player['bag']",healing)

    def test_part_one_route_collects_floor_healing_before_approaching_hrungnir(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        ending=source.split('def finish_public_part_one',1)[1].split('\ndef continue_public_campaign_after_parchment',1)[0]
        self.assertIn('state=collect_floor_healing(prefix,state,20)',ending)
        self.assertLess(ending.index('collect_floor_healing'),ending.index('targets={'))
        self.assertLess(ending.index('collect_floor_healing'),ending.index('should_refresh_final_floor('))
        self.assertLess(ending.index('collect_floor_healing'),ending.index('cast_phase_door'))
        collector=source.split('def collect_floor_healing',1)[1].split('\ndef prepare_for_descent',1)[0]
        self.assertIn('if actor_within(prefix,state,4):return state',collector)

    def test_campaign_checkpoint_only_replaces_a_shallower_floor(self):
        self.assertTrue(should_checkpoint_floor(18, 17))
        self.assertFalse(should_checkpoint_floor(18, 18))
        self.assertFalse(should_checkpoint_floor(17, 18))

    def test_deepest_floor_checkpoint_tracks_character_gains_not_position_or_losses(self):
        state={'x':3,'y':4,'level':2,'health':20,'maximumHealth':23,'mana':3,'maximumMana':4,
               'wallet':50,'experience':100,'bag':[{'name':'Healing Potion','price':100}],
               'equipment':[{'name':'Dagger','slot':2},{'name':'Empty','slot':3}]}
        previous={'position':[2,4],'level':1,'health':12,'maximumHealth':14,'mana':1,'maximumMana':2,
                  'wallet':40,'experience':70,'bag':[],'equipment':[['Dagger',2]]}
        self.assertTrue(should_checkpoint_progress(state,previous))
        xp_with_depleted_mana={**state,'experience':previous['experience']+1,'mana':previous['mana']-1}
        self.assertFalse(should_checkpoint_progress(xp_with_depleted_mana,previous))
        xp_with_lower_health={**state,'experience':previous['experience']+1,'health':previous['health']-1}
        self.assertFalse(should_checkpoint_progress(xp_with_lower_health,previous))
        regressed={**state,'level':1,'maximumHealth':14,'maximumMana':2,'health':10,'mana':1,
                   'wallet':30,'experience':50,'bag':[],'equipment':[{'name':'Dagger','slot':2}]}
        self.assertFalse(should_checkpoint_progress(regressed,previous))
        same_player={'x':99,'y':99,'level':1,'health':12,'maximumHealth':14,'mana':1,'maximumMana':2,
                     'wallet':40,'experience':70,'bag':[],'equipment':[{'name':'Dagger','slot':2}]}
        self.assertFalse(should_checkpoint_progress(same_player,previous))
        self.assertTrue(should_checkpoint_progress(same_player,{'rank':16,'area':16,'health':14,'level':1}))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        checkpoint=source.split('def checkpoint_floor',1)[1].split('\nstair_connectivity=',1)[0]
        self.assertIn("experience=int.from_bytes(bytes.fromhex(dev_state['data'])[0x4d06:0x4d0a],'little')",checkpoint)
        self.assertIn("'experience':experience",checkpoint)
        acceptance=(ROOT/'analysis/accept_episode_one_ending.py').read_text()
        self.assertIn("'checkpointReplacementPolicy':'same-floor saves require nondecreasing current health and mana plus a recorded progress gain'",acceptance)

    def test_campaign_shield_is_saved_for_safe_setup_turns(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        request=source.split('def request(',1)[1].split('\ndef checkpoint_floor',1)[0]
        self.assertIn("safe_to_cast_shield=player['health']*4<=player['maximumHealth']*3 and not any(",request)
        self.assertIn("obj['state'][0] or obj['state'][1] for obj in scene['objects']",request)
        refresh=source.split('def finish_public_part_one',1)[1].split('\ndef continue_public_campaign_after_parchment',1)[0]
        self.assertIn("not any(\n                        obj['state'][0] or obj['state'][1] for obj in scene['objects'])",refresh)
        self.assertIn("if state['mana']>=state['maximumMana']:break",refresh)
        self.assertIn("if state['health']<previous_health",refresh)
        self.assertIn("ranged=ranged_actor_can_interrupt_rest(prefix,state)",refresh)
        self.assertIn("if state['mana']>0 and ranged:break",refresh)
        self.assertIn('state=rest_for_mana(prefix)',refresh)

    def test_campaign_mana_rest_retries_when_native_clock_advances(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        recover=source.split('def recover_safely',1)[1].split('\ndef collect_floor_healing',1)[0]
        self.assertIn("previous_clock=state.get('clock')",recover)
        self.assertIn("state=rest(prefix,partial=True) if wounded_recovery else rest(prefix)",recover)
        self.assertIn("field=='health' or state.get('clock')==previous_clock",recover)

    def test_campaign_checkpoint_never_replaces_deepest_floor_with_shallower_progress(self):
        state={'level':3,'health':30,'maximumHealth':32,'mana':2,'maximumMana':5,'wallet':500,
               'bag':[{'name':'Potion','price':10}],'equipment':[]}
        self.assertFalse(should_replace_campaign_checkpoint(17,20,state,None))
        self.assertTrue(should_replace_campaign_checkpoint(21,20,state,None))
        previous={'level':3,'health':20,'maximumHealth':32,'mana':2,'maximumMana':5,'wallet':500,
                  'bag':[['Potion',10]],'equipment':[]}
        self.assertTrue(should_replace_campaign_checkpoint(20,20,state,previous))

    def test_campaign_search_attacks_the_nearest_living_adjacent_actor(self):
        player = {'x': 10, 'y': 10}
        actors = [
            {'position': {'x': 12, 'y': 10}, 'state': [1, 0]},
            {'position': {'x': 10, 'y': 11}, 'state': [0, 1]},
            {'position': {'x': 9, 'y': 10}, 'state': [0, 0]},
        ]
        self.assertEqual(adjacent_actor_action(player, actors), 5)
        self.assertIsNone(adjacent_actor_action(player, actors[2:]))

    def test_campaign_secret_route_prefers_safe_shortest_route(self):
        self.assertEqual(choose_secret_route([(75, 11, (10, 37), (10, 36)),
                                              (42, 11, (41, 13), (42, 13))]),
                         (42, 11, (41, 13), (42, 13)))
        self.assertIsNone(choose_secret_route([]))

    def test_campaign_stair_order_avoids_adjacent_live_actor(self):
        self.assertEqual(safer_target_order([(4, 31), (11, 14)], (45, 24), [(4, 30)]),
                         [(11, 14), (4, 31)])
        self.assertFalse(actor_safe((4, 31), [(4, 30)], 8))
        self.assertTrue(actor_safe((11, 14), [(4, 30)], 8))
        self.assertEqual(choose_retreat_action([(2, 1, 4), (4, 1, 6), (4, 2, 2)]), (4, 1, 6))

    def test_campaign_stair_route_tries_ordinary_search_and_combat_before_phase_door(self):
        source = (ROOT / 'analysis/check_dungeon_entry_http.py').read_text()
        helper = source.split('def approach_stair_with_phase_door', 1)[1].split('\ndef ', 1)[0]
        self.assertLess(helper.index('result=approach_stair('), helper.index('phase_door=next('))

    def test_campaign_uses_affordable_phase_door_before_spending_turn_adjacent_to_actors(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        helper=source.split('def approach_stair_with_phase_door',1)[1].split('\ndef ',1)[0]
        retry=helper.split("while state['area']==level",1)[1]
        escape=retry.index('should_cast_campaign_phase_door(')
        threat=retry.index('if threatened:')
        self.assertLess(escape,threat)
        self.assertIn('state=cast_phase_door(prefix)',retry[escape:threat])
        result_retry=helper.split('while result is None:',1)[1]
        self.assertIn('if phase_door is not None and should_cast_campaign_phase_door(',result_retry)
        self.assertIn("state['mana'],True):",result_retry)

    def test_townward_stair_route_uses_the_declared_early_escape_threshold(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        target=source.split('def approach_target',1)[1].split('\ndef ',1)[0]
        stair=source.split('def approach_stair(',1)[1].split('\ndef stair_routes',1)[0]
        self.assertIn('phase_door_health_limit=(1,2)',target)
        self.assertIn('True,phase_door_health_limit',target)
        self.assertIn('phase_door_health_limit=(3,4) if prefer_town else (1,2)',stair)

    def test_safe_stair_route_does_not_turn_a_low_health_retreat_into_route_combat(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        blocker=source.split('def fight_route_blocker',1)[1].split('\ndef clear_adjacent_actors',1)[0]
        target=source.split('def approach_target',1)[1].split('\ndef approach_stair',1)[0]
        self.assertIn('allow_close_combat=allow_close_combat',blocker)
        self.assertIn("if not allow_close_combat and state['health']*2<=state['maximumHealth']:",blocker)
        self.assertIn('allow_close_combat=allow_close_combat,',target)
        self.assertIn('phase_door_health_limit=phase_door_health_limit',target)
        self.assertIn("(state['x'],state['y'])!=(origin[0]+dx,origin[1]+dy) and actor_within(prefix,state,4)",target)
        self.assertIn('return None',target)

    def test_campaign_uses_available_phase_door_when_a_live_actor_blocks_the_route(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        helper=source.split('def fight_route_blocker',1)[1].split('\ndef ',1)[0]
        self.assertIn("spell['index']==4 and spell['canCast']",helper)
        self.assertIn("if allow_close_combat and phase_door is not None and actor_within(prefix,state,4) and \\",helper)
        self.assertIn("campaign_phase_door_position_is_new((state['x'],state['y']),phase_door_positions)",helper)
        self.assertNotIn('phase_door_attempts',source)
        self.assertIn("spell['manaCost']<=state['mana']",helper)

    def test_actor_refresh_normalizes_only_the_documented_gdi_latch_byte(self):
        native=bytearray(0x6000);managed=bytearray(0x6000)
        native[0x4142]=1
        self.assertFalse(normalize_actor_refresh_latch(native,managed,0))
        self.assertTrue(normalize_actor_refresh_latch(native,managed,7))
        self.assertEqual(native,managed)
        native[0x4142]=1;native[0x4143]=1
        self.assertTrue(normalize_actor_refresh_latch(native,managed,7))
        self.assertEqual(native[0x4143],1)

    def test_fixed_loadbitmap_handle_slots_are_the_only_bitmap_fields_normalized(self):
        native=bytearray(0x6000);managed=bytearray(0x6000)
        for offset in (0x4df4,0x4dfc,0x4e04,0x4e18):native[offset:offset+2]=b'\x34\x12'
        self.assertTrue(normalize_native_bitmap_handles(native,managed))
        self.assertEqual(native,managed)
        managed[0x4df4:0x4df6]=b'\x34\x12'
        self.assertTrue(normalize_native_bitmap_handles(native,managed))
        self.assertEqual(native,managed)
        native[0x4e04:0x4e06]=b'\x35\x12'
        self.assertFalse(normalize_native_bitmap_handles(native,managed))
        self.assertEqual(native[0x4e04:0x4e06],b'\x35\x12')
        native=bytearray(0x6000);native[0x4de0:0x4de2]=b'\x34\x12'
        self.assertFalse(normalize_native_bitmap_handles(native,managed))
        self.assertEqual(native[0x4de0:0x4de2],b'\x34\x12')

    def test_public_movement_normalizes_only_native_key_binding_buffer(self):
        native=bytearray(0x6000);managed=bytearray(0x6000)
        native[0x409e:0x40ae]=bytes(range(16))
        native[0x409d]=1;native[0x40ae]=2
        normalize_native_key_bindings(native,managed)
        self.assertEqual(native[0x409e:0x40ae],managed[0x409e:0x40ae])
        self.assertEqual((native[0x409d],native[0x40ae]),(1,2))

    def test_campaign_item_locator_targets_floor_contents_and_skips_actor_inventory(self):
        data = bytearray(65536)
        records = {
            0x6000: bytes([0, 0, 2, 0x60, 0, 0, 0, 0]),
            0x6002: bytearray(45),
            0x6004: bytes([20, 1]),
            0x6006: bytes([8, 0, 8, 0x60, 0, 0, 0, 0]),
            0x6008: bytearray(45),
        }
        records[0x6002][9] = 128
        records[0x6002][36:38] = (1).to_bytes(2, 'little')
        records[0x6002][38:40] = (1).to_bytes(2, 'little')
        records[0x6002][43:45] = (0x6004).to_bytes(2, 'little')
        records[0x6008][9] = 128
        records[0x6008][36:38] = (1).to_bytes(2, 'little')
        records[0x6008][38:40] = (1).to_bytes(2, 'little')
        records[0x6008][43:45] = (0x6004).to_bytes(2, 'little')
        data[0x4960 + 3 * 2:0x4962 + 3 * 2] = (0x6000).to_bytes(2, 'little')
        data[0x4960 + 4 * 2:0x4962 + 4 * 2] = (0x6006).to_bytes(2, 'little')
        scene = {'objects': [
            {'index': 3, 'position': {'x': 53, 'y': 5}},
            {'index': 4, 'position': {'x': 8, 'y': 6}},
            {'index': 5, 'position': {'x': 12, 'y': 7}},
        ]}
        self.assertEqual(floor_item_tiles(scene, data, records, 20, 1), [(53, 5)])

    def test_campaign_secret_search_tries_cardinal_sides_in_fixed_order(self):
        self.assertEqual(secret_door_search_positions((10, 37), 64, 64),
                         [(10, 36), (11, 37), (10, 38), (9, 37)])
        self.assertEqual(secret_door_search_positions((0, 0), 64, 64), [(1, 0), (0, 1)])

    def test_campaign_hunt_rests_only_when_injured_and_actor_free_nearby(self):
        player = {'health': 5, 'maximumHealth': 10, 'x': 4, 'y': 4}
        far_actor = {'state': [1, 0], 'position': {'x': 9, 'y': 4}}
        near_actor = {'state': [1, 0], 'position': {'x': 8, 'y': 4}}
        self.assertTrue(can_rest_for_health(player, [far_actor]))
        self.assertFalse(can_rest_for_health(player, [near_actor]))
        self.assertFalse(can_rest_for_health(dict(player, health=10), [far_actor]))

    def test_campaign_rest_policy_detects_slow_and_fast_poison(self):
        for pointer in (0x504, 0x506):
            data = bytearray(65536)
            data[pointer:pointer + 2] = (0x6000).to_bytes(2, 'little')
            record = b'\x01\x00\x01\x00\x04\x00\x20\x00\x01\x00\x00\x00\x00\x00'
            state = {'data': data.hex(), 'records': {'24576': record.hex()}}
            self.assertTrue(has_timed_effect(state, 0x20))
            self.assertFalse(has_timed_effect(state, 0x90))

    def test_campaign_mana_rest_preserves_active_shield(self):
        phase_door = {'index':4,'manaCost':1}
        self.assertFalse(should_rest_for_mana(2,5,False,False,[phase_door]))
        self.assertTrue(should_rest_for_mana(1,5,False,False,[phase_door]))
        self.assertTrue(should_rest_for_mana(2,5,False,False,[phase_door,{'index':5}]))
        self.assertTrue(should_rest_for_mana(2,3,False,False))
        self.assertFalse(should_rest_for_mana(2,3,False,True))
        self.assertFalse(should_rest_for_mana(2,3,True,False))
        self.assertFalse(should_rest_for_mana(3,3,False,False))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        hunt=source.split('def hunt_until_level',1)[1].split('\ndef train_current_floor',1)[0]
        self.assertIn("should_rest_for_mana(state['mana'],state['maximumMana']",hunt)
        self.assertIn('has_player_shield(dev)',hunt)

    def test_campaign_shield_reads_the_player_expiry_queue(self):
        data=bytearray(65536)
        struct.pack_into('<5H',data,0x4e1e,5,3,0xfffa,0,0)
        state={'data':data.hex(),'records':{}}
        self.assertTrue(has_player_shield(state))
        struct.pack_into('<5H',data,0x4e1e,0,3,0xfffa,0,0)
        data[0x4ce6:0x4ce8]=(0x6000).to_bytes(2,'little')
        record=struct.pack('<HH5H',1,1,9,3,0xfffa,0,0)
        state={'data':data.hex(),'records':{'24576':record.hex()}}
        self.assertTrue(has_player_shield(state))
        self.assertFalse(has_timed_effect(state,3))
        record=struct.pack('<HH5H',1,1,0,3,0xfffa,0,0)
        state['records']['24576']=record.hex()
        self.assertFalse(has_player_shield(state))
        route=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        self.assertNotIn('has_timed_effect(dev,3)',route)
        self.assertNotIn('has_timed_effect(dev_state,3)',route)

    def test_timed_queue_comparison_ignores_only_stale_capacity_tail(self):
        live=struct.pack('<5H',1,0x20,1,0,0)+struct.pack('<5H',2,0x20,1,0,0)
        native=bytearray(struct.pack('<HH',2,3)+live+struct.pack('<5H',2,0x20,1,0,0))
        managed=bytearray(struct.pack('<HH',2,3)+live+bytes(10))
        self.assertTrue(normalize_timed_queue_tail(native,managed))
        self.assertEqual(native,managed)
        changed_live=bytearray(managed);changed_live[8]^=1
        self.assertFalse(normalize_timed_queue_tail(native,changed_live))
        changed_count=bytearray(managed);struct.pack_into('<H',changed_count,0,1)
        self.assertFalse(normalize_timed_queue_tail(native,changed_count))
        self.assertTrue(normalize_timed_queue_tail(native,managed))
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        compare=source.split('def _compare_public_step',1)[1].split('\ndef ',1)[0]
        self.assertIn('timed_queue_handles={struct.unpack_from(\'<H\',native_data,pointer)[0] for pointer in (0x504,0x506)}',compare)
        self.assertIn('normalize_timed_queue_tail(native_record,managed_record)',compare)

    def test_public_paint_projection_changes_only_process_identities(self):
        state=dict(data=bytes(65536).hex(),records={'24576':'00'},nextHandle=24578)
        host=dict(clientRect=[0,0,192,384],dirtyRects=[[0,0,32,32]],virtualResources=True)
        observed=PaintHostState(state,host)
        host['dirtyRects'][0][2]=64
        self.assertEqual(observed.paint_host['dirtyRects'],[[0,0,32,32]])
        projected,context=paint_comparison_context(observed,observed.paint_host)
        before=bytes.fromhex(state['data']);after=bytes.fromhex(projected['data'])
        self.assertEqual({i for i,(a,b) in enumerate(zip(before,after)) if a!=b},
                         {0x4eae,0x4eaf,0x413c,0x413d,0x413e,0x413f})
        self.assertEqual(state['data'],bytes(65536).hex())
        self.assertEqual(projected['records'],state['records'])
        context['dirtyRects'][0][2]=96
        self.assertEqual(observed.paint_host['dirtyRects'],[[0,0,32,32]])
        require_same_paint_host(dict(clientRect=[0,0,192,384],dirtyRects=[[0,0,32,32]]),
                               dict(clientRect=[0,0,192,384],dirtyRects=[[0,0,16,32],[16,0,32,32]]))
        with self.assertRaisesRegex(AssertionError,'region mismatch'):
            require_same_paint_host(observed.paint_host,dict(clientRect=[0,0,192,384],dirtyRects=[]))

    def test_public_comparator_transports_host_and_keeps_actor_records_strict(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        function=next(node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef)
                      and node.name=='_compare_public_step')
        namespace=dict(globals(),ANALYSIS=ROOT/'analysis',test_now='1993-08-07T14:22:09+00:00',
            step_comparison_diagnostic={},prepare_target_comparison_state=lambda operation,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-public-comparator>','exec'),namespace)
        host=dict(clientRect=[0,0,192,384],dirtyRects=[[0,0,192,384]],virtualResources=True)
        following=dict(host,dirtyRects=[[32,0,64,32]])
        record=bytearray(38);record[11]=1
        public=dict(data=bytes(65536).hex(),records={'24576':record.hex()},nextHandle=24578)
        before=PaintHostState(public,host);expected=PaintHostState(public,following)
        projected,_=paint_comparison_context(public,host)
        event=dict(hwnd=0x1234,dirtyRect=host['dirtyRects'][0],viewport=[0,0],mode=0)
        def output(native):
            data=bytearray.fromhex(projected['data'])
            if native:struct.pack_into('<H',data,0x5b4,1)
            return dict(result=0,randomDraws=[],messages=[],unsupported=None,evidenceReads=[],
                state=dict(projected,data=data.hex()),nativePaintEvents=[event],
                paintHost=dict(following,virtualResources=False),
                paintContract=dict(actualPainter=True,explicitHostContext=True,afterHost=following,
                    tierCDataRanges=[dict(start=0x5b4,endExclusive=0x5b6)]))
        native,managed=output(True),output(False)
        def replay(n,m):
            responses=[subprocess.CompletedProcess([],0,json.dumps(x),'') for x in (n,m)]
            with patch.object(subprocess,'run',side_effect=responses):
                return namespace['_compare_public_step']('turn',dict(elapsed=1,stop=False),before,
                    expected_state=expected,return_states=True)
        result=replay(native,managed)
        self.assertEqual(result['paintComparison'],'declared-main-window')
        self.assertEqual(result['nativeState'].paint_host,following)
        self.assertEqual(namespace['step_comparison_diagnostic']['effectiveRequest']['paintContext'],
                         {key:host[key] for key in ('clientRect','dirtyRects')})
        wrong=copy.deepcopy(native);raw=bytearray(record);raw[11]=0;wrong['state']['records']={'24576':raw.hex()}
        with self.assertRaisesRegex(AssertionError,'logical-record mismatch'):replay(wrong,managed)
        wrong=copy.deepcopy(native);wrong['paintContract']['afterHost']['dirtyRects']=[]
        with self.assertRaisesRegex(AssertionError,'region mismatch'):replay(wrong,managed)
        wrong=copy.deepcopy(native);wrong['paintContract']['explicitHostContext']=False
        with self.assertRaisesRegex(AssertionError,'declared native paint-host adapter'):replay(wrong,managed)
        quiet_native,quiet_managed=output(False),output(False)
        for item in (quiet_native,quiet_managed):
            item['nativePaintEvents']=[]
            item['paintContract']['actualPainter']=False
            item['paintContract']['tierCDataRanges']=[]
        self.assertEqual(replay(quiet_native,quiet_managed)['paintComparison'],'declared-main-window')
        with self.assertRaisesRegex(ValueError,'Public BEFORE paint-host provenance'):
            namespace['_compare_public_step']('turn',dict(elapsed=1,stop=False),dict(before),expected_state=expected)

    def test_shield_death_composition_retains_observed_paint_host(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        function=next(node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef)
                      and node.name=='compare_shield_finish_death')
        host=dict(clientRect=[0,0,192,384],dirtyRects=[[0,0,32,32]],virtualResources=True)
        data=bytearray(65536);struct.pack_into('<HH',data,0x4d14,100,100)
        before=PaintHostState(dict(data=data.hex(),records={}),host)
        after=PaintHostState(before,dict(host,dirtyRects=[]));calls=[]
        def compare(operation,inputs,state,**kwargs):
            calls.append(operation)
            self.assertEqual(state.paint_host,host)
            if operation=='queue-effect-insert':
                self.assertEqual(struct.unpack_from('<H',bytes.fromhex(state['data']),0x4d0e)[0],6)
                return dict(nativeState=PaintHostState(state,state.paint_host))
            self.assertIs(kwargs['expected_state'],after)
            self.assertEqual(kwargs['expected_messages'],['fatal'])
            return dict(status='native-managed-public-match')
        namespace=dict(globals(),compare_public_step=compare,http_request=lambda path:dict(state=after),
                       death_comparisons=[],test_now='1993-08-07T14:22:09+00:00',print=lambda *a,**k:None)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-shield-death-composition>','exec'),namespace)
        namespace['compare_shield_finish_death']('/api/games/test',dict(message='You feel protected!\r\nfatal',deathReason='fatal'),before)
        self.assertEqual(calls,['queue-effect-insert','turn'])
        self.assertEqual(before.paint_host,host)

    def test_campaign_comparison_preserves_gameplay_viewport_bounds(self):
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        function=next(node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef)
                      and node.name=='_compare_public_step')
        namespace=dict(globals(),ANALYSIS=ROOT/'analysis',test_now='1993-08-07T14:22:09+00:00',
            step_comparison_diagnostic={},prepare_target_comparison_state=lambda operation,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-public-comparator>','exec'),namespace)
        for offset in (0x3d84,0x4be8,0x4dde,0x3cf6):
            for byte in (0,1):
                with self.subTest(offset=offset,byte=byte):
                    native=bytearray(65536);native[offset+byte]=1
                    def output(data):return dict(result=0,randomDraws=[],messages=[],unsupported=None,evidenceReads=[],
                        state=dict(data=data.hex(),records={},nextHandle=0x6000))
                    outcomes=[subprocess.CompletedProcess([],0,json.dumps(output(native)),''),
                              subprocess.CompletedProcess([],0,json.dumps(output(bytearray(65536))),'' )]
                    with patch.object(subprocess,'run',side_effect=outcomes),self.assertRaisesRegex(AssertionError,'gameplay-data mismatch'):
                        namespace['_compare_public_step']('turn',dict(elapsed=1,stop=False),{})

    def test_actor_record_canonicalization_preserves_attack_words_that_look_like_handles(self):
        handle = 0x60fa
        record = bytearray(42)
        record[18] = 2
        record[8:10] = (0x60fc).to_bytes(2, 'little')
        record[28:30] = handle.to_bytes(2, 'little')
        record[36:38] = (0x60fc).to_bytes(2, 'little')
        record[40:42] = (0x60fc).to_bytes(2, 'little')
        canonicalize_record_handles(handle, record, {0x60fa: 0x6102, 0x60fc: 0x6100})
        self.assertEqual(int.from_bytes(record[8:10], 'little'), 0x6100)
        self.assertEqual(int.from_bytes(record[28:30], 'little'), 0x6102)
        self.assertEqual(int.from_bytes(record[36:38], 'little'), 0x60fc)
        self.assertEqual(int.from_bytes(record[40:42], 'little'), 0x60fc)

    def test_recorded_area13_to14_reused_handles_preserve_full_state(self):
        import campaign_route_rules as rules
        from campaign_route_rules import canonicalize_record_handles
        with gzip.open(Path(__file__).parent/'recovery/episode-1-area13-to14-handles.json.gz','rt') as f:
            fixture=json.load(f)
        initial=set(map(int,fixture['before']['records']))
        native,managed=fixture['native'],fixture['managed']
        nd=bytearray.fromhex(native['data'])[:0x6000];md=bytearray.fromhex(managed['data'])[:0x6000]
        nr={int(k):bytearray.fromhex(v) for k,v in native['records'].items()}
        mr={int(k):bytearray.fromhex(v) for k,v in managed['records'].items()}
        nmap,mmap=rules.transition_handle_maps(initial,nd,md,nr,mr)
        for data,records,mapping in ((nd,nr,nmap),(md,mr,mmap)):
            for offset in (*range(0x4960,0x4b60,2),0x4154,0x4de0,0x4dea,0x4eba):
                handle=int.from_bytes(data[offset:offset+2],'little')
                if handle in mapping:data[offset:offset+2]=mapping[handle].to_bytes(2,'little')
            canonical={}
            for handle,record in records.items():
                canonicalize_record_handles(handle,record,mapping)
                canonical[mapping[handle]]=record
            records.clear();records.update(canonical)
        for start,end in ((0xcc6,0xccc),(0xcd4,0xcd6)):nd[start:end]=md[start:end]
        self.assertEqual(nd,md)
        self.assertEqual(nr,mr)
        self.assertEqual(fixture['nativeRandomDraws'],fixture['managedRandomDraws'])
        handle=next(iter(nr));nr[handle][0]^=1
        self.assertNotEqual(nr,mr)

    def test_recorded_stair_public_comparison_stays_strict(self):
        with gzip.open(Path(__file__).parent/'recovery/episode-1-area13-to14-handles.json.gz','rt') as f:
            fixture=json.load(f)
        source=(ROOT/'analysis/check_dungeon_entry_http.py').read_text()
        function=next(node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef)
                      and node.name=='_compare_public_step')
        namespace=dict(globals(),ANALYSIS=ROOT/'analysis',test_now='1993-08-08T14:22:09Z',
            step_comparison_diagnostic={},prepare_target_comparison_state=lambda operation,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-public-comparator>','exec'),namespace)
        before=PaintHostState(fixture['before'],fixture['beforePaintHost'])
        after=PaintHostState(fixture['publicAfterStep'],fixture['publicAfterPaintHost'])
        def replay(native):
            responses=[subprocess.CompletedProcess([],0,json.dumps(x),'') for x in (native,fixture['managedFull'])]
            with patch.object(subprocess,'run',side_effect=responses):
                return namespace['_compare_public_step']('queued-movement',fixture['input'],before,
                                                          expected_state=after,return_states=True)
        self.assertEqual(replay(fixture['nativeFull'])['status'],'native-managed-public-match')
        changed=copy.deepcopy(fixture['nativeFull']);data=bytearray.fromhex(changed['state']['data'])
        data[0x4d14]^=1;changed['state']['data']=data.hex()
        with self.assertRaisesRegex(AssertionError,'gameplay-data mismatch'):replay(changed)
        changed=copy.deepcopy(fixture['nativeFull']);records=changed['state']['records']
        handle=min(records,key=int);record=bytearray.fromhex(records[handle]);record[0]^=1;records[handle]=record.hex()
        with self.assertRaisesRegex(AssertionError,'logical-(record|container) mismatch'):replay(changed)

    def test_record_canonicalization_does_not_treat_odd_payload_as_container_handle(self):
        record = bytearray(48)
        record[9] = 0x80
        record[36:38] = (1).to_bytes(2, 'little')
        record[38:40] = (1).to_bytes(2, 'little')
        record[43:45] = (0x6261).to_bytes(2, 'little')
        self.assertFalse(is_container_record(record))
        canonicalize_record_handles(0x6100, record, {})
        self.assertEqual(int.from_bytes(record[43:45], 'little'), 0x6261)

    def test_short_native_container_record_canonicalizes_its_live_child(self):
        record = bytearray(45)
        record[9] = 0x80
        record[36:38] = (1).to_bytes(2, 'little')
        record[38:40] = (1).to_bytes(2, 'little')
        record[43:45] = (0x6060).to_bytes(2, 'little')
        self.assertTrue(is_container_record(record))
        canonicalize_record_handles(0x6100, record, {0x6060: 0x605c})
        self.assertEqual(int.from_bytes(record[43:45], 'little'), 0x605c)

    def test_container_child_handle_is_not_rewritten_as_overlapping_word(self):
        record = bytearray(45)
        record[9] = 0x80
        record[36:38] = (1).to_bytes(2, 'little')
        record[38:40] = (1).to_bytes(2, 'little')
        record[43:45] = (0x6262).to_bytes(2, 'little')
        canonicalize_record_handles(0x6100, record, {0x6262: 0x61fc})
        self.assertEqual(record[42], 0)
        self.assertEqual(int.from_bytes(record[43:45], 'little'), 0x61fc)

    def test_container_properties_that_match_handles_remain_unchanged(self):
        record = bytearray(45)
        record[9] = 0x80
        record[10:12] = (0x6262).to_bytes(2, 'little')
        record[16:18] = (0x6262).to_bytes(2, 'little')
        record[36:38] = (1).to_bytes(2, 'little')
        record[38:40] = (1).to_bytes(2, 'little')
        record[43:45] = (0x6060).to_bytes(2, 'little')
        canonicalize_record_handles(0x6100, record, {0x6262: 0x6064, 0x6060: 0x605c})
        self.assertEqual(int.from_bytes(record[10:12], 'little'), 0x6064)
        self.assertEqual(int.from_bytes(record[16:18], 'little'), 0x6262)
        self.assertEqual(int.from_bytes(record[43:45], 'little'), 0x605c)

    def test_evidence_migration_requires_unresolved_owned_operation_and_expiry(self):
        migration = {'ledgerId': 'e2-scene', 'kind': 'existing-resource-read-observation',
                     'expiresAt': 'episode-2-complete', 'changes': ['existing call moved']}
        entry = {'status': 'captured-only', 'missingOperations': ['1088:03e0 composition'], 'owner': 'maintainer'}
        check_migrations([migration], {'e2-scene': entry})
        for change in ('missing-entry', 'general', 'no-owner', 'expiry'):
            m, e = copy.deepcopy(migration), copy.deepcopy(entry)
            entries = {'e2-scene': e}
            if change == 'missing-entry': entries = {}
            elif change == 'general': e['status'] = 'general'
            elif change == 'no-owner': e['owner'] = ''
            else: m['expiresAt'] = 'never'
            with self.subTest(change=change), self.assertRaises(ValueError):
                check_migrations([m], entries)

    def test_reviewed_record_admissions_expire_and_reject_stale_rows(self):
        row = {'path': 'Item.cs', 'statement': 'item.SequenceEqual(record)',
               'ledgerId': 'e1-item', 'expiresAt': 'episode-1-items'}
        expansion = {'kind': 'short-record-byte-comparisons', 'added': {'Item.cs': 1},
                     'reviewedRecordAdmissions': [row]}
        entry = {'status': 'captured-only', 'owner': 'maintainer', 'missingOperations': ['1068:1522 dispatch']}
        check_record_admissions(expansion, {'e1-item': entry}, {'Item.cs': row['statement']})
        for bad_entries, bad_sources in [({}, {'Item.cs': row['statement']}),
                                         ({'e1-item': dict(entry, status='general')}, {'Item.cs': row['statement']}),
                                         ({'e1-item': entry}, {'Item.cs': ''})]:
            with self.assertRaises(ValueError):
                check_record_admissions(expansion, bad_entries, bad_sources)

    def test_item_comparison_audit_rejects_missing_stale_and_expired_rows(self):
        statement = 'return item.SequenceEqual(record);'
        row = {'path': 'Item.cs', 'statement': statement, 'ledgerId': 'e1-item', 'expiresAt': 'episode-1-items'}
        entry = {'status': 'captured-only', 'owner': 'maintainer', 'missingOperations': ['1068:1522 dispatch']}
        check_episode_one_item_admissions([row], {'e1-item': entry}, {'Item.cs': statement})
        for rows, entries, source in [([], {'e1-item': entry}, statement),
                                      ([row], {'e1-item': entry}, ''),
                                      ([row], {'e1-item': dict(entry, status='general')}, statement),
                                      ([row], {'e1-item': dict(entry, owner='')}, statement),
                                      ([row], {'e1-item': dict(entry, missingOperations=[])}, statement),
                                      ([dict(row, expiresAt='never')], {'e1-item': entry}, statement)]:
            with self.assertRaises(ValueError):
                check_episode_one_item_admissions(rows, entries, {'Item.cs': source})

    def test_item_comparison_audit_detects_observed_slice_delegate_and_loop_bypasses(self):
        entry = {'status': 'captured-only', 'owner': 'maintainer', 'missingOperations': ['1068:1522 dispatch']}
        statements = [
            'return item[..2].SequenceEqual(expected.AsSpan(0, 2));',
            'return item[6..10] . SequenceEqual(expected.AsSpan(6, 4));',
            'return item.Slice(12, count * 10).SequenceEqual(expected.AsSpan(12, count * 10));',
            'return MatchesExceptKnowledgeBit(item, Potion);',
            'if (index != 9 && item[index] != expected[index]) return false;',
            'if (item [ offset ] != expected [ offset ]) return false;',
        ]
        for statement in statements:
            with self.subTest(statement=statement):
                with self.assertRaises(ValueError):
                    check_episode_one_item_admissions([], {'e1-item': entry}, {'Item.cs': statement})
                row = {'path': 'Item.cs', 'statement': statement, 'ledgerId': 'e1-item', 'expiresAt': 'episode-1-items'}
                check_episode_one_item_admissions([row], {'e1-item': entry}, {'Item.cs': statement})
                with self.assertRaises(ValueError):
                    check_episode_one_item_admissions([row], {'e1-item': entry}, {'Item.cs': statement.replace('return', 'return /* changed */', 1)})

    def test_item_comparison_audit_preserves_property_checks_and_ignores_comments(self):
        source = '''
            if (item[0] != 2 || (item[9] & 1) != 0) return false;
            return Word(item, 12) == 0x1069 && ItemEffectRecordRules.HasLayout(item, 1);
            // return item[..2].SequenceEqual(expected);
            // return MatchesExceptKnowledgeBit(item, Potion);
            // if (item[index] != expected[index]) return false;
        '''
        check_episode_one_item_admissions([], {}, {'Item.cs': source})
        checker = (ROOT / 'analysis/check_recovery_admissions.py').read_text()
        self.assertIn("'Game/CurePoisonItemRules.cs'", checker.split('item_paths =', 1)[1])

    def test_new_refusal_outside_initial_scope_requires_ledger(self):
        old = {'Old.cs': ['throw new NotSupportedException("Old gap");']}
        check_new_guards(old, old, self.entries)
        line = 'throw new NotSupportedException("New callback");'
        with self.assertRaises(ValueError):
            check_new_guards({'New.cs': [line]}, old, self.entries)
        check_new_guards({'New.cs': [line + ' // recovery-guard: e1-calendar']}, old, self.entries)
        split = list(guards('throw\n  new\n  NotSupportedException("New callback");'))
        with self.assertRaises(ValueError):
            check_new_guards({'New.cs': split}, old, self.entries)
        near_wrap = 'throw new ArgumentOutOfRangeException(nameof(elapsed), "Unsupported native near-wrap stepping state."); // recovery-guard: e1-calendar'
        self.assertEqual(list(guards(near_wrap)), [near_wrap])
        check_new_guards({'New.cs': [near_wrap]}, old, self.entries)

    def test_save_format_review_is_bound_to_current_source(self):
        entry=next(row for row in self.ledger['entries'] if row['id']=='e1-inventory-window-save')
        check_recovery_ledger.validate_source_bindings(entry['sourceBindings'])
        for bindings in ({}, {'Runtime/NativeApplicationSaveReader.cs':'0'*64},
                         {'../outside.cs':'0'*64}, {'analysis/check_recovery_ledger.py':'0'*64}):
            with self.subTest(bindings=bindings), self.assertRaises(ValueError):
                check_recovery_ledger.validate_source_bindings(bindings)

    def test_save_format_review_cannot_drop_a_reviewed_file(self):
        for name in ('Runtime/NativeApplicationSaveReader.cs','Runtime/NativeApplicationSavePrefix.cs',
                     'Runtime/NativeInventoryWindows.cs','Game/InventoryStorage.cs'):
            changed=copy.deepcopy(self.ledger)
            entry=next(row for row in changed['entries'] if row['id']=='e1-inventory-window-save')
            del entry['sourceBindings'][name]
            with self.subTest(name=name), self.assertRaises(ValueError):validate(changed)

    def test_save_format_guards_cannot_hide_behind_exception_type(self):
        from check_recovery_admissions import FORMAT_GUARD
        for statement in ('throw new InvalidDataException("Bad queue");',
                          'throw new InvalidOperationException("New refusal");',
                          'throw new ArgumentException("Bad data");',
                          'ArgumentNullException.ThrowIfNull(record);',
                          'throw\n new\n InvalidDataException("Bad queue");'):
            with self.subTest(statement=statement):
                with self.assertRaises(ValueError):
                    check_guards(statement, self.entries, FORMAT_GUARD)
                annotated=statement+' // recovery-guard: e1-calendar'
                check_guards(annotated,self.entries,FORMAT_GUARD)
                with self.assertRaises(ValueError):
                    check_guards(annotated.replace('e1-calendar','e1-absent'),self.entries,FORMAT_GUARD)
        self.assertEqual(list(guards('// throw new InvalidDataException();',FORMAT_GUARD)),[])

    def test_guard_must_reference_existing_entry(self):
        line = 'throw new NotSupportedException("Missing callback");'
        for suffix in ('', ' // recovery-guard: e1-absent'):
            with self.assertRaises(ValueError):
                check_guards(line + suffix, self.entries)
        check_guards(line + ' // recovery-guard: e1-calendar', self.entries)
        shared = line + ' // recovery-guard: e1-calendar, e2-calendar'
        check_guards(shared, self.entries)
        with self.assertRaises(ValueError):
            check_guards(shared, {'e1-calendar': self.entries['e1-calendar']})
        with self.assertRaises(ValueError):
            check_guards(line + ' // recovery-guard: e1-calendar, e1-calendar', self.entries)
        for change in ({'status': 'general'}, {'missingOperations': []}, {'owner': ''}):
            entries = copy.deepcopy(self.entries)
            entries['e1-calendar'].update(change)
            with self.subTest(change=change), self.assertRaises(ValueError):
                check_guards(line + ' // recovery-guard: e1-calendar', entries)

    def test_general_guard_requires_an_exact_documented_native_restriction(self):
        line = 'throw new NotSupportedException("Resolve the modal first."); // recovery-guard: e1-calendar'
        entries = copy.deepcopy(self.entries)
        entry = entries['e1-calendar']
        entry.update(status='general', missingOperations=[], entryPoints=['1058:0bb0'])
        rule = dict(guard=line, nativeEntry=entry['entryPoints'][0], reason='Original synchronous modal blocks input.')
        entry['nativeRestrictions'] = [rule]
        check_guards(line, entries)
        with self.assertRaises(ValueError):
            check_guards(line.replace('modal', 'another operation'), entries)
        for change in ({'guard': line + ' '}, {'nativeEntry': 'ffff:ffff'}, {'reason': ''}):
            bad = copy.deepcopy(entries)
            bad['e1-calendar']['nativeRestrictions'][0].update(change)
            with self.subTest(change=change), self.assertRaises(ValueError):
                check_guards(line, bad)
        for change in ({'nativeRestrictions': []}, {'missingOperations': ['Still missing']}, {'owner': ''}):
            bad = copy.deepcopy(entries)
            bad['e1-calendar'].update(change)
            with self.subTest(change=change), self.assertRaises(ValueError):
                check_guards(line, bad)

    def test_native_restriction_schema_rejects_unowned_or_inexact_entries(self):
        # Bank deposit is now partial; build a synthetic general-entry schema fixture.
        ledger = copy.deepcopy(self.ledger)
        entry = next(row for row in ledger['entries'] if row['id'] == 'e1-bank-deposit')
        entry.update(status='general', missingOperations=[], nativeRestrictions=[dict(
            guard='throw new NotSupportedException("Resolve the bank dialog before saving."); // recovery-guard: e1-bank-deposit',
            nativeEntry='1088:02b4', reason='Original synchronous modal ownership')])
        validate(ledger)
        for change in ({'nativeRestrictions': []}, {'status': 'captured-only', 'missingOperations': ['Missing operation']}):
            bad = copy.deepcopy(ledger)
            entry = next(row for row in bad['entries'] if row['id'] == 'e1-bank-deposit')
            entry.update(change)
            with self.subTest(change=change), self.assertRaises(ValueError):
                validate(bad)
        for change in ({'guard': 'Unowned guard'}, {'nativeEntry': 'ffff:ffff'}, {'reason': ''}):
            bad = copy.deepcopy(ledger)
            entry = next(row for row in bad['entries'] if row['id'] == 'e1-bank-deposit')
            entry['nativeRestrictions'][0].update(change)
            with self.subTest(change=change), self.assertRaises(ValueError):
                validate(bad)

    def test_public_save_method_remains_guard_scoped(self):
        scope=json.loads((ROOT/'analysis/recovery/guard-scope.json').read_text())
        boundary={'start':'    internal byte[] EncodeApplicationSave()', 'end':'    string ItemName(ushort handle)'}
        self.assertIn(boundary,scope['ranges']['Runtime/OpeningGameSession.cs'])
        source=(ROOT/'Runtime/OpeningGameSession.cs').read_text()
        entries={entry['id']:entry for entry in self.ledger['entries']}
        check_scoped_ranges(source,[boundary],entries)
        first,last=source.index(boundary['start']),source.index(boundary['end'])
        chunk=source[first:last]
        tag=next(line[line.index('// recovery-guard: '):] for line in chunk.splitlines() if '// recovery-guard: ' in line)
        unowned=source[:first]+chunk.replace(tag,'',1)+source[last:]
        with self.assertRaises(ValueError):check_scoped_ranges(unowned,[boundary],entries)
        baseline=json.loads((ROOT/'analysis/recovery/admission-baseline.json').read_text())
        retired='throw new NotSupportedException("Saving while a story page is open is not covered by the native window-state fixtures.");'
        # The original out-of-scope, unannotated refusal must not regain its old baseline exemption.
        with self.assertRaises(ValueError):
            check_new_guards({'Runtime/OpeningGameSession.cs':[retired]},baseline['guards'],entries)
        with self.assertRaises(ValueError):
            check_admissions({'Runtime/OpeningGameSession.cs':[retired]},baseline['candidates'])

    def test_guard_scope_checks_method_range_and_boundaries(self):
        boundaries = [{'start': 'void Start()', 'end': 'void End()'}]
        annotated = 'void Start()\nthrow new NotSupportedException(); // recovery-guard: e1-calendar\nvoid End()'
        check_scoped_ranges(annotated, boundaries, self.entries)
        for source in (annotated.replace(' // recovery-guard: e1-calendar', ''),
                       annotated.replace('void End()', 'void Missing()'),
                       annotated + '\nvoid End()'):
            with self.assertRaises(ValueError):
                check_scoped_ranges(source, boundaries, self.entries)


    def test_ending_acceptance_difficulty_profile_and_default_paths(self):
        previous_procedure = ending_acceptance.ACCEPTANCE_PROCEDURE
        self.addCleanup(setattr, ending_acceptance, 'ACCEPTANCE_PROCEDURE', previous_procedure)
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            def isolated_path(value):
                path = Path(value)
                if path.parent == Path('/tmp') and path.name.startswith(
                        ('cotw-e1-ending-acceptance-v8-', 'cotw-episode-1-ending-acceptance-v8')):
                    return root / path.name
                return path
            artifacts, logs = [], []
            for difficulty in range(4):
                argv = ['accept_episode_one_ending.py']
                if difficulty:argv += ['--difficulty', str(difficulty)]
                with self.subTest(difficulty=difficulty), \
                        patch.dict(os.environ, {'COTW_DIFFICULTY': '3'}, clear=True), \
                        patch.object(sys, 'argv', argv), \
                        patch.object(ending_acceptance, 'Path', side_effect=isolated_path), \
                        patch.object(ending_acceptance, 'start_server',
                                     side_effect=RuntimeError('server boundary')) as server, \
                        patch('sys.stdout', new_callable=io.StringIO):
                    with self.assertRaisesRegex(RuntimeError, 'server boundary'):
                        ending_acceptance.main()
                env = server.call_args.args[0]
                procedure = ending_acceptance.ACCEPTANCE_PROCEDURE
                self.assertEqual(env['COTW_DIFFICULTY'], str(difficulty))
                self.assertEqual(procedure['difficulty'], difficulty)
                self.assertEqual(procedure['fixedClock'], '1993-08-07T14:22:09+00:00')
                self.assertEqual(env['COTW_TEST_NOW'], procedure['fixedClock'])
                self.assertEqual(json.loads(env['COTW_ATTRIBUTES']), [72, 20, 72, 66])
                self.assertEqual(procedure['attributes'], [72, 20, 72, 66])
                self.assertEqual(env['COTW_STARTING_SPELL'], '4')
                self.assertEqual(procedure['startingSpell'], 4)
                artifact = Path(env['COTW_DEEPEST_SAVE_PATH']).parent
                log = Path(procedure['logPath'])
                record = json.loads(log.read_text().splitlines()[0])
                self.assertEqual(record['difficulty'], difficulty)
                artifacts.append(artifact); logs.append(log)
            self.assertEqual(artifacts[0].name, 'cotw-e1-ending-acceptance-v8-1')
            self.assertEqual(logs[0].name, 'cotw-episode-1-ending-acceptance-v8.jsonl')
            for difficulty in range(1, 4):
                self.assertEqual(artifacts[difficulty].name,
                                 f'cotw-e1-ending-acceptance-v8-d{difficulty}-1')
                self.assertEqual(logs[difficulty].name,
                                 f'cotw-episode-1-ending-acceptance-v8-d{difficulty}.jsonl')
            self.assertEqual(len(set(artifacts)), 4)
            self.assertEqual(len(set(logs)), 4)

    def test_ending_acceptance_rejects_invalid_difficulty_before_startup(self):
        for difficulty in ('-1', '4'):
            with self.subTest(difficulty=difficulty), \
                    patch.object(sys, 'argv', ['accept_episode_one_ending.py', '--difficulty', difficulty]), \
                    patch.object(ending_acceptance, 'start_server') as server, \
                    patch('sys.stderr', new_callable=io.StringIO) as error:
                with self.assertRaises(SystemExit) as stopped:
                    ending_acceptance.main()
                self.assertEqual(stopped.exception.code, 2)
                self.assertIn('invalid choice', error.getvalue())
                server.assert_not_called()

    def test_ending_acceptance_rejects_cross_difficulty_resume_and_harness_retry(self):
        with tempfile.TemporaryDirectory() as directory:
            log = Path(directory) / 'attempts.jsonl'
            for recorded in (None, 0, 1, 2, 3):
                start = {'attemptIndex': 1, 'event': 'start'}
                failure = {'attemptIndex': 1, 'event': 'outcome', 'outcome': 'subprocess-failed'}
                if recorded is not None:
                    start['difficulty'] = failure['difficulty'] = recorded
                log.write_text(json.dumps(start) + '\n' + json.dumps(failure) + '\n')
                expected = recorded if recorded is not None else 0
                for difficulty in range(4):
                    for mode in ('resume', 'harness_retry'):
                        with self.subTest(recorded=recorded, selected=difficulty, mode=mode):
                            options = {mode: True, 'difficulty': difficulty}
                            if difficulty == expected:
                                validate_attempt_slot(log, 1, **options)
                            else:
                                with self.assertRaisesRegex(ValueError, 'different difficulty'):
                                    validate_attempt_slot(log, 1, **options)


class ValidationBudgetTest(unittest.TestCase):
    def test_no_replay_mode_refuses_native_suites_before_launch(self):
        for arguments in (['--suite', 'all', '--no-reservation-replay'],
                          ['--suite', 'evidence', '--no-reservation-replay'],
                          ['--native-worker', 'unused', '--worker-report', 'unused', '--no-reservation-replay']):
            with self.subTest(arguments=arguments), patch('sys.argv', ['validate_recovery.py', *arguments]), \
                 patch.object(validate_recovery.subprocess, 'check_output') as launch, \
                 patch.object(validate_recovery, 'native_worker') as worker, \
                 patch('sys.stderr', new_callable=io.StringIO) as error:
                self.assertEqual(validate_recovery.main(), 2)
                self.assertIn('INCOMPLETE native validation', error.getvalue())
                launch.assert_not_called()
                worker.assert_not_called()

    def test_no_replay_environment_refuses_standalone_native_inventory(self):
        with patch.dict(os.environ, {'COTW_NO_RESERVATION_REPLAY': '1'}), \
             patch.object(validate_recovery, 'native_cases') as discover, \
             patch('sys.stderr', new_callable=io.StringIO) as error:
            self.assertEqual(validate_recovery.native_standalone(), 2)
            self.assertEqual(validate_recovery.native_worker('missing-selection', 'unused'), 2)
            with patch('sys.argv', ['validate_recovery.py', '--native-list']):
                self.assertEqual(validate_recovery.main(), 2)
            self.assertIn('INCOMPLETE native validation', error.getvalue())
            discover.assert_not_called()

    def test_no_replay_environment_refuses_direct_native_test_selection(self):
        env = dict(os.environ, COTW_NO_RESERVATION_REPLAY='1', PYTHONPATH=str(ROOT / 'analysis'))
        result = subprocess.run([sys.executable, '-m', 'unittest',
            'test_turn_driver.TurnDriverTest.test_original_queued_movement_after_part_one_winner'],
            cwd=ROOT, env=env, capture_output=True, text=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('Native driver inventory is unavailable', result.stderr)

    def exercise(self, suite='all', branch='stable', native_code=0):
        """Run the real orchestrator with inert process bodies, including its bounded worker pool."""
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / 'analysis/recovery').mkdir(parents=True)
            (root / 'analysis/venv/bin').mkdir(parents=True)
            (root / 'analysis/venv/bin/python').touch()
            (root / 'bin/Release/net10.0').mkdir(parents=True)
            dll = root / 'bin/Release/net10.0/CastleOfTheWinds.dll'
            dll.write_bytes(b'frozen Release build')
            (root / 'analysis/recovery/suite-budgets.json').write_text(
                json.dumps({'limitsSeconds': {suite: 675}}))
            state = dict(head='tested-start', status=' M source.py' if branch == 'dirty-start' else '')
            calls = []
            groups = [dict(id='core', category='contract'), dict(id='EpisodeTwoFreshStoryRoute', category='regression'),
                      dict(id='oracle', category='evidence')]
            groups = [group for group in groups if suite == 'all' or group['category'] == suite or
                      suite == 'default' and group['category'] != 'evidence']
            native = ['native.a', validate_recovery.FROZEN_RESERVATION_TEST_ID, 'native.z']

            def git(command, **kwargs):
                return state['head'] if command[1] == 'rev-parse' else state['status']

            def command(command, *, env=None, timeout=None, log):
                name = Path(log).stem
                calls.append((name, command, env, timeout))
                code, expired, output = 0, False, ''
                if name == 'town-integration':
                    if branch.startswith('head-changed'): state['head'] = 'different-end'
                    if branch == 'dirty-end': state['status'] = ' M source.py'
                if name == 'browser-controls' and branch == 'prerequisite-failure': code = 7
                if '--export-manifests' in command:
                    for episode in (1,2):
                        target=Path(command[-1])/f'episode-{episode}/manifest.json'
                        target.parent.mkdir(parents=True);target.write_text('{}')
                elif '--self-test-list' in command: output = json.dumps(groups)
                elif '--native-list' in command: output = json.dumps(native)
                elif '--self-test' in command:
                    ids = json.loads(Path(command[-1]).read_text())
                    if branch == 'missing-id': ids = ids[1:]
                    if branch == 'duplicate-id': ids = ids + ids[:1]
                    output = ''.join('SELF_TEST_RESULT ' + json.dumps(dict(id=name)) + '\n' for name in ids)
                    if branch == 'timeout': code, expired = 1, True
                    if branch == 'head-changed-with-failure': code = 7
                    if branch == 'dll-changed': dll.write_bytes(b'changed assembly')
                elif '--native-worker' in command:
                    ids = json.loads(Path(command[command.index('--native-worker') + 1]).read_text())
                    report = Path(command[command.index('--worker-report') + 1])
                    report.write_text(json.dumps(dict(expectedIds=ids, executedIds=ids,
                        outcomes=[dict(id=name, status='skipped', reason=validate_recovery.FROZEN_RESERVATION_SKIP_REASON)
                                  if name == validate_recovery.FROZEN_RESERVATION_TEST_ID else dict(id=name, status='passed') for name in ids],
                        successful=native_code == 0)))
                    code = native_code
                Path(log).write_text(output)
                return dict(command=command, exitCode=code, elapsedSeconds=0.01, timedOut=expired, log=str(log))

            with patch.dict(os.environ, {'COTW_NO_RESERVATION_REPLAY': '0'}), \
                 patch.object(validate_recovery, 'ROOT', root), \
                 patch('sys.argv', ['validate_recovery.py', '--suite', suite]), \
                 patch.object(validate_recovery.subprocess, 'check_output', side_effect=git), \
                 patch.object(validate_recovery, 'run_command', side_effect=command), \
                 patch('sys.stdout', new_callable=io.StringIO), patch('sys.stderr', new_callable=io.StringIO):
                code = validate_recovery.main()
            report = json.loads((root / 'bin/Release/recovery-validation.json').read_text())
            return code, report, calls

    def test_all_keeps_every_id_skip_and_orders_producers_before_public_and_publish(self):
        code, report, calls = self.exercise()
        self.assertEqual(code, 0)
        self.assertEqual(report['maxHeavyWorkers'], 2)
        self.assertEqual(report['sourceCommit'], 'tested-start')
        self.assertTrue(report['sourceUnchanged'])
        self.assertTrue(report['assembliesUnchanged'])
        self.assertGreaterEqual(report['totalWallSeconds'], report['elapsedSeconds'])
        self.assertEqual(report['budgetSeconds'], 675)
        self.assertIn('after prerequisites and Release build', report['budgetBoundary'])
        names = [call[0] for call in calls]
        self.assertEqual(names.count('release-build'), 1)
        self.assertLess(names.index('original-resource-manifests'),names.index('managed-discovery'))
        workers = [call for call in calls if '--self-test' in call[1] or '--native-worker' in call[1]]
        self.assertTrue(all(names.index(call[0]) < names.index('public-save-restart') for call in workers))
        self.assertGreater(names.index('clean-distribution'), names.index('public-temple'))
        managed_ids = [name for worker in report['workers'] if worker['kind'] == 'managed' for name in worker['executedIds']]
        native_ids = [name for worker in report['workers'] if worker['kind'] == 'native' for name in worker['executedIds']]
        self.assertCountEqual(managed_ids, ['core', 'EpisodeTwoFreshStoryRoute', 'oracle'])
        self.assertCountEqual(native_ids, ['native.a', validate_recovery.FROZEN_RESERVATION_TEST_ID, 'native.z'])
        self.assertEqual(len(managed_ids), len(set(managed_ids)))
        self.assertEqual(len(native_ids), len(set(native_ids)))
        for name, command, env, timeout in workers:
            self.assertGreater(timeout, 0)
            self.assertLessEqual(timeout, 675)
            self.assertIn('COTW_PREPARED_ENDING_SAVE_PATH', env)
            if '--native-worker' in command: self.assertEqual(env['COTW_SKIP_FROZEN_CLEAN_START'], '1')
        skip = [row for worker in report['workers'] for row in worker.get('outcomes', []) if row['status'] == 'skipped']
        self.assertEqual(skip, [dict(id=validate_recovery.FROZEN_RESERVATION_TEST_ID, status='skipped', reason=validate_recovery.FROZEN_RESERVATION_SKIP_REASON)])
        self.assertIsNone(next(call[3] for call in calls if call[0] == 'release-build'))

    def test_evidence_runs_native_comparison_and_propagates_failure(self):
        for native_code in (0, 1):
            with self.subTest(native_code=native_code):
                code, report, calls = self.exercise('evidence', native_code=native_code)
                self.assertEqual(code, native_code)
                self.assertEqual(report['exitCode'], native_code)
                self.assertEqual(len([worker for worker in report['workers'] if worker['kind'] == 'native']), 2)
                self.assertNotIn('public-save-restart', [call[0] for call in calls])

    def test_browser_control_prerequisite_failure_stops_validation(self):
        code, report, calls = self.exercise('contract', 'prerequisite-failure')
        self.assertEqual(code, 7)
        self.assertEqual(calls[-1][0], 'browser-controls')
        self.assertEqual(report['workers'], [])
        self.assertEqual(report['elapsedSeconds'], 0)

    def test_validation_pins_starting_source_and_rejects_midrun_changes(self):
        for branch in ('stable', 'head-changed', 'dirty-end', 'dirty-start', 'dll-changed', 'head-changed-with-failure'):
            with self.subTest(branch=branch):
                code, report, calls = self.exercise('contract', branch)
                self.assertEqual(code, 0 if branch == 'stable' else 7 if branch.endswith('with-failure') else 1)
                self.assertEqual(report['sourceUnchanged'], branch == 'stable')
                self.assertEqual(report['sourceCommit'], 'tested-start')
                if branch == 'dirty-start': self.assertEqual(calls, [])
                if branch == 'dll-changed': self.assertFalse(report['assembliesUnchanged'])
                if branch.startswith('head-changed'): self.assertEqual(report['sourceCommitAtEnd'], 'different-end')

    def test_timeout_is_failure_and_writes_report(self):
        code, report, calls = self.exercise('default', 'timeout')
        self.assertEqual(code, 1)
        self.assertFalse(report['withinBudget'])
        self.assertTrue(any(worker['timedOut'] for worker in report['workers']))

    def test_missing_and_duplicate_execution_ids_fail_before_public_checks(self):
        for branch in ('missing-id', 'duplicate-id'):
            with self.subTest(branch=branch):
                code, report, calls = self.exercise('all', branch)
                self.assertEqual(code, 1)
                self.assertNotIn('public-save-restart', [call[0] for call in calls])
                self.assertTrue(any(worker.get('error') for worker in report['workers']))

    def test_job_planning_rejects_missing_duplicate_and_unknown_ids(self):
        with tempfile.TemporaryDirectory() as directory:
            for expected, actual in ((['a'], []), (['a'], ['a', 'a']), (['a', 'a'], ['a']), (['a'], ['b'])):
                with self.assertRaises(ValueError): validate_recovery.require_exact_ids(expected, actual, 'test')
            with self.assertRaises(ValueError):
                validate_recovery.make_jobs([dict(id='a', category='unknown')], [], 'all', Path(directory), {}, 'python')
            with self.assertRaises(ValueError):
                validate_recovery.make_jobs([dict(id='a', category='contract')], ['a', 'a'], 'all', Path(directory), {}, 'python')

    def test_longer_native_shard_starts_first_without_changing_membership(self):
        with tempfile.TemporaryDirectory() as directory:
            ids = ['native.a', 'native.b', 'native.c', 'native.d', 'native.e']
            jobs = validate_recovery.make_jobs([dict(id='core', category='contract')], ids,
                                               'all', Path(directory), {}, 'python')
            native = [job for job in jobs if job['kind'] == 'native']
            self.assertEqual([job['name'] for job in native], ['native-2', 'native-1'])
            self.assertEqual(native[0]['ids'], ids[1::2])
            self.assertEqual(native[1]['ids'], ids[0::2])

    @patch.dict(os.environ, {'COTW_NO_RESERVATION_REPLAY': '0'})
    def test_standalone_native_enforces_complete_inventory_and_worker_failures(self):
        ids = ['native.a', 'native.b', 'native.c']
        def finished(jobs, deadline, directory, processes):
            self.assertIsNone(deadline)
            self.assertIsInstance(processes, validate_recovery.WorkerProcesses)
            self.assertTrue(all(job['env']['COTW_SKIP_FROZEN_CLEAN_START'] == '1' for job in jobs))
            return [dict(executedIds=job['ids'], exitCode=0) for job in jobs]
        with patch.object(validate_recovery, 'run_jobs', side_effect=finished):
            self.assertEqual(validate_recovery.native_standalone(ids), 0)
        with patch.object(validate_recovery, 'run_jobs', return_value=[dict(executedIds=ids, exitCode=1)]):
            self.assertEqual(validate_recovery.native_standalone(ids), 1)
        with patch.object(validate_recovery, 'run_jobs', return_value=[dict(executedIds=ids[:-1], exitCode=0)]):
            with self.assertRaises(ValueError): validate_recovery.native_standalone(ids)

    @unittest.skipIf(os.name == 'nt', 'Process-group cancellation test uses POSIX signals')
    def test_native_worker_interrupt_stops_and_joins_both_process_groups(self):
        import signal
        import time
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            script = r'''
import os, sys
from pathlib import Path
from validate_recovery import WorkerProcesses, run_jobs
directory=Path(sys.argv[1])
child='import os,sys,time;open(sys.argv[1],"w").write(str(os.getpid()));time.sleep(60)'
jobs=[dict(name=str(i),kind='managed',ids=[str(i)],env=os.environ.copy(),
           command=[sys.executable,'-c',child,str(directory / (str(i)+'.pid'))]) for i in range(2)]
try: run_jobs(jobs,None,directory,processes=WorkerProcesses())
except KeyboardInterrupt: sys.exit(130)
'''
            parent = subprocess.Popen([sys.executable, '-c', script, str(directory)], cwd=ROOT/'analysis',
                                      stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            pids = []
            try:
                deadline = time.monotonic() + 10
                paths = [directory / f'{index}.pid' for index in range(2)]
                while time.monotonic() < deadline and not all(path.exists() and path.stat().st_size for path in paths):
                    time.sleep(.02)
                self.assertTrue(all(path.exists() and path.stat().st_size for path in paths))
                pids = [int(path.read_text()) for path in paths]
                parent.send_signal(signal.SIGINT)
                self.assertEqual(parent.wait(timeout=5), 130)
                for pid in pids:
                    with self.assertRaises(ProcessLookupError): os.kill(pid, 0)
                pids.clear()
            finally:
                if parent.poll() is None: parent.kill(); parent.wait()
                for pid in pids:
                    try: os.killpg(pid, signal.SIGKILL)
                    except ProcessLookupError: pass

    def test_pool_has_two_slots_shared_by_native_and_evidence_jobs(self):
        import threading
        import time
        active = maximum = 0
        lock = threading.Lock()
        with tempfile.TemporaryDirectory() as directory:
            directory = Path(directory)
            groups = [dict(id=name, category='evidence') for name in ('evidence1', 'evidence2')]
            jobs = validate_recovery.make_jobs(groups, ['native1', 'native2'], 'all', directory, {}, 'python')
            def execute(command, *, env, timeout, log):
                nonlocal active, maximum
                with lock:
                    active += 1; maximum = max(maximum, active)
                time.sleep(0.02)
                if '--self-test' in command:
                    ids = json.loads(Path(command[-1]).read_text())
                    Path(log).write_text('SELF_TEST_RESULT ' + json.dumps(dict(id=ids[0])) + '\n')
                else:
                    ids = json.loads(Path(command[command.index('--native-worker') + 1]).read_text())
                    Path(command[-1]).write_text(json.dumps(dict(expectedIds=ids, executedIds=ids, outcomes=[], successful=True)))
                    Path(log).write_text('')
                with lock: active -= 1
                return dict(command=command, exitCode=0, elapsedSeconds=0.02, timedOut=False, log=str(log))
            with patch.object(validate_recovery, 'run_command', side_effect=execute), patch('sys.stdout', new_callable=io.StringIO):
                results = validate_recovery.run_jobs(jobs, time.monotonic() + 10, directory)
            self.assertEqual(maximum, 2)
            self.assertEqual(active, 0)
            self.assertEqual(len(results), 4)
            self.assertTrue(all(result['exitCode'] == 0 for result in results))

    @patch.dict(os.environ, {'COTW_NO_RESERVATION_REPLAY': '0'})
    def test_native_worker_keeps_class_lifecycle_and_skip(self):
        events = []
        class Cases(unittest.TestCase):
            @classmethod
            def setUpClass(cls): events.append('start-private-driver')
            @classmethod
            def tearDownClass(cls): events.append('join-private-driver')
            def test_a(self): events.append('a')
            def id(self):
                return validate_recovery.FROZEN_RESERVATION_TEST_ID if self._testMethodName == 'test_reserved' else super().id()
            @unittest.skip(validate_recovery.FROZEN_RESERVATION_SKIP_REASON)
            def test_reserved(self): pass
        cases = [Cases('test_a'), Cases('test_reserved')]
        with tempfile.TemporaryDirectory() as directory:
            selection, report = Path(directory) / 'ids.json', Path(directory) / 'report.json'
            selection.write_text(json.dumps([case.id() for case in cases]))
            with patch.object(validate_recovery, 'native_cases', return_value=cases), \
                 patch.dict(os.environ, {'COTW_SKIP_FROZEN_CLEAN_START': '1'}), patch('sys.stderr', new_callable=io.StringIO):
                self.assertEqual(validate_recovery.native_worker(selection, report), 0)
            result = json.loads(report.read_text())
            self.assertEqual(result['executedIds'], [case.id() for case in cases])
            self.assertTrue(all(row['elapsedSeconds'] >= 0 for row in result['outcomes']))
            self.assertEqual(result['outcomes'][-1]['status'], 'skipped')
            self.assertEqual(result['outcomes'][-1]['reason'], validate_recovery.FROZEN_RESERVATION_SKIP_REASON)
        self.assertEqual(events, ['start-private-driver', 'a', 'join-private-driver'])

    @patch.dict(os.environ, {'COTW_NO_RESERVATION_REPLAY': '0'})
    def test_native_failures_and_subtest_errors_survive_aggregate_reporting(self):
        import time
        class Cases(unittest.TestCase):
            def test_failure(self): self.fail('plain failure')
            def test_error(self): raise RuntimeError('plain error')
            def test_subtests(self):
                with self.subTest(branch='failure'): self.fail('subtest failure')
                with self.subTest(branch='error'): raise RuntimeError('subtest error')
        cases = [Cases(name) for name in ('test_failure', 'test_error', 'test_subtests')]
        ids = [case.id() for case in cases]
        with tempfile.TemporaryDirectory() as directory:
            directory = Path(directory)
            selection, report, log = directory / 'ids.json', directory / 'report.json', directory / 'worker.log'
            selection.write_text(json.dumps(ids)); log.write_text('')
            with patch.object(validate_recovery, 'native_cases', return_value=cases), patch('sys.stderr', new_callable=io.StringIO):
                self.assertEqual(validate_recovery.native_worker(selection, report), 1)
            recorded = json.loads(report.read_text())
            self.assertEqual(recorded['executedIds'], ids)
            self.assertEqual([row['id'] for row in recorded['outcomes']], ids)
            self.assertEqual([row['status'] for row in recorded['outcomes']], ['failed', 'error', 'error'])
            self.assertTrue(all(row['elapsedSeconds'] >= 0 for row in recorded['outcomes']))
            self.assertEqual([row['status'] for row in recorded['outcomes'][-1]['subtests']], ['failed', 'error'])
            self.assertEqual(len(recorded['failures']), 2); self.assertEqual(len(recorded['errors']), 2)
            job = dict(name='native', kind='native', ids=ids, env={}, command=['fake'], report=report)
            completed = dict(exitCode=1, elapsedSeconds=0, timedOut=False, log=str(log))
            with patch.object(validate_recovery, 'run_command', return_value=completed), patch('sys.stdout', new_callable=io.StringIO):
                aggregate = validate_recovery.run_jobs([job], time.monotonic() + 10, directory)[0]
            self.assertEqual(aggregate['exitCode'], 1)
            for field in ('outcomes', 'failures', 'errors'):
                self.assertEqual(aggregate[field], recorded[field])

    @patch.dict(os.environ, {'COTW_NO_RESERVATION_REPLAY': '0'})
    def test_unexpected_native_skip_fails_and_preserves_worker_report(self):
        class Skipped(unittest.TestCase):
            @unittest.skip('unavailable dependency')
            def test_not_allowed(self): pass
        case = Skipped('test_not_allowed')
        with tempfile.TemporaryDirectory() as directory:
            selection, report = Path(directory) / 'ids.json', Path(directory) / 'report.json'
            selection.write_text(json.dumps([case.id()]))
            with patch.object(validate_recovery, 'native_cases', return_value=[case]), \
                 patch.dict(os.environ, {'COTW_SKIP_FROZEN_CLEAN_START': '1'}), patch('sys.stderr', new_callable=io.StringIO):
                self.assertEqual(validate_recovery.native_worker(selection, report), 1)
            result = json.loads(report.read_text())
            self.assertEqual(result['executedIds'], [case.id()])
            self.assertFalse(result['successful'])
            self.assertEqual(result['unexpectedSkips'], result['outcomes'])
            self.assertEqual(result['unexpectedSkips'][0]['reason'], 'unavailable dependency')
            self.assertGreaterEqual(result['unexpectedSkips'][0]['elapsedSeconds'], 0)
        permitted = dict(id=validate_recovery.FROZEN_RESERVATION_TEST_ID, status='skipped',
                         reason=validate_recovery.FROZEN_RESERVATION_SKIP_REASON)
        self.assertEqual(validate_recovery.unexpected_native_skips([permitted], {'COTW_SKIP_FROZEN_CLEAN_START': '1'}), [])
        for outcome, env in ((permitted, {}), (dict(permitted, reason='different reason'), {'COTW_SKIP_FROZEN_CLEAN_START': '1'})):
            self.assertEqual(validate_recovery.unexpected_native_skips([outcome], env), [outcome])

    def test_timeout_joins_child_before_releasing_worker(self):
        with tempfile.TemporaryDirectory() as directory:
            result = validate_recovery.run_command([sys.executable, '-c', 'import time; time.sleep(30)'],
                timeout=0.05, log=Path(directory) / 'timeout.log')
            self.assertEqual(result['exitCode'], 1)
            self.assertTrue(result['timedOut'])
            self.assertLess(result['elapsedSeconds'], 5)

    def test_worker_reports_sampled_process_tree_memory_with_limits(self):
        import threading
        from unittest.mock import Mock
        process = Mock(pid=12345)
        sampled = threading.Event()
        def wait_for_samples(**kwargs):
            self.assertTrue(sampled.wait(2))
            return 0
        process.wait.side_effect = wait_for_samples
        samples = iter([1000, 3000, 2000])
        def sample_rss(pid):
            value = next(samples, 2000)
            if value == 2000: sampled.set()
            return value
        with tempfile.TemporaryDirectory() as directory, \
             patch.object(validate_recovery.subprocess, 'Popen', return_value=process), \
             patch.object(validate_recovery, 'RSS_SAMPLE_INTERVAL_SECONDS', 0.01), \
             patch.object(validate_recovery, 'process_tree_rss_bytes', side_effect=sample_rss) as sample:
            result = validate_recovery.run_command(['worker'], log=Path(directory) / 'memory.log')
        self.assertEqual(result['exitCode'], 0)
        self.assertEqual(result['memory']['peakProcessTreeRssBytes'], 3000)
        self.assertGreaterEqual(result['memory']['samples'], 3)
        self.assertEqual(result['memory']['sampleIntervalSeconds'], 0.01)
        self.assertIn('may miss short spikes', result['memory']['limitations'])
        self.assertIn('Shared pages', result['memory']['limitations'])
        self.assertTrue(all(call.args == (12345,) for call in sample.call_args_list))



if __name__ == '__main__':
    unittest.main()
