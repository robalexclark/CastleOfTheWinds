"""Small local HTTP contract tests for record_public_campaign.py."""
import ast
import contextlib
import io
import struct
import hashlib
import json
import tempfile
import threading
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from unittest.mock import patch

from analysis.record_public_campaign import CampaignRecorder
from analysis.check_public_save_restart import prepare_original_item_use
from analysis.campaign_route_rules import inventory_transfer_context, inventory_transfer_after_context, apply_inventory_transfer_context, pending_item_target_public_messages


def driver_outputs(outputs):
    return lambda command, *args, **kwargs: outputs[1 if command[0] == 'dotnet' else 0]


class ControllerProcessSignalTests(unittest.TestCase):
    def test_browser_click_waits_for_visible_enabled_control(self):
        from unittest.mock import Mock
        from analysis.check_browser_ending import Firefox
        for using, value in (('css selector', '#move'), ('xpath', '//button')):
            with self.subTest(using=using):
                browser = Firefox.__new__(Firefox)
                browser.script = Mock(side_effect=[False, True])
                browser.element = Mock(return_value='ready-control')
                browser.command = Mock()
                with patch('analysis.check_browser_ending.time.sleep'):
                    browser.click(using, value)
                self.assertEqual(browser.script.call_count, 2)
                browser.command.assert_called_once_with('WebDriver:ElementClick', {'id': 'ready-control'})

    def test_browser_load_waits_for_session_restoration(self):
        from unittest.mock import Mock
        from analysis.check_browser_ending import Firefox
        browser=Firefox.__new__(Firefox)
        browser.command=Mock();browser.element=Mock(return_value='file-input')
        browser.script=Mock(side_effect=[False,True,'old-session',True,'new-session'])
        with patch('analysis.check_browser_ending.time.sleep'):
            self.assertEqual(browser.load('http://127.0.0.1:1',Path('/tmp/input.sav')),'new-session')
        self.assertEqual(browser.script.call_args_list[0],browser.script.call_args_list[1])
        browser.command.assert_any_call('WebDriver:ElementSendKeys',{'id':'file-input','text':'/tmp/input.sav'})

    def test_interrupt_does_not_kill_browser_or_server(self):
        import subprocess, sys
        script = r"""
import os, signal, subprocess, sys, tempfile
from pathlib import Path
from unittest.mock import Mock, patch
from analysis import accept_episode_one_ending as ending
from analysis.check_browser_ending import Firefox
real_popen = subprocess.Popen
children = []
def sleeper(_args, **kwargs):
    process = real_popen([sys.executable, '-c', 'import time; time.sleep(60)'], **kwargs)
    children.append(process)
    return process
try:
    with tempfile.TemporaryDirectory() as directory, \
         patch.object(subprocess, 'Popen', side_effect=sleeper), \
         patch.object(ending.urllib.request, 'urlopen'), \
         patch('socket.create_connection', return_value=Mock()), \
         patch.object(Firefox, 'receive', return_value={'marionetteProtocol': 3}), \
         patch.object(Firefox, 'command', return_value={'capabilities': {'browserVersion': 'test'}}):
        server, _ = ending.start_server(os.environ.copy())
        browser = Firefox(Path(directory))
        try:
            os.killpg(os.getpgrp(), signal.SIGINT)
        except KeyboardInterrupt:
            pass
        assert server.poll() is None and browser.process.poll() is None
        browser.close()
finally:
    for process in children:
        if process.poll() is None:
            process.terminate()
        process.wait(timeout=5)
"""
        result = subprocess.run([sys.executable, '-c', script], start_new_session=True,
                                capture_output=True, text=True, timeout=15)
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)


class AnimationClockInputTests(unittest.TestCase):
    def test_death_details_distinguish_cast_and_item_deaths_and_require_bound_match(self):
        from analysis import accept_episode_one_ending as ending
        first='PUBLIC_PHASE_DOOR_CAST Killed by a Carrion Creeper native-managed-public-match RNG 18'
        second='PUBLIC_ITEM_USE 24590 -3 / 22 Killed by a Huge Ogre native-managed-public-match RNG 5415'
        self.assertNotEqual(ending.native_matched_death_details(first),ending.native_matched_death_details(second))
        for output in (first,second):
            outcome,comparison=ending.native_matched_death_details(output)
            self.assertIn('Killed by ',outcome)
            self.assertIn('native-managed-public-match',comparison)
        paired='PUBLIC_DEATH health-rest Killed by a Troll\nPUBLIC_DEATH_CLASSIFICATION {"status":"native-managed-public-match","randomDraws":7}'
        self.assertIsNotNone(ending.native_matched_death_details(paired))
        unrelated='PUBLIC_SHIELD_CAST survived native-managed-public-match RNG 2\nPUBLIC_TRAINING Killed by a Troll'
        self.assertIsNone(ending.native_matched_death_details(unrelated))
        self.assertFalse(ending.has_native_matched_death(unrelated,[dict(status='native-managed-public-match')]))


    def test_comparison_failure_keeps_effective_request_and_clears_stale_results(self):
        import subprocess
        from analysis import campaign_route_rules as rules
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        functions=[n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef)
                   and n.name in ('_compare_public_step','prepare_target_comparison_state')]
        namespace=dict(json=json,struct=struct,subprocess=subprocess,ANALYSIS=Path('/tmp'),
            test_now='fixed',step_comparison_diagnostic=dict(native='stale',managed='stale'))
        exec(compile(ast.Module(body=functions,type_ignores=[]),'<effective-request>','exec'),namespace)
        data=bytearray(65536);struct.pack_into('<HH',data,0x480,32,64)
        before=rules.AnimationClockState(dict(data=data.hex()),dict(start=0,end=1,samples=[90]),'same')
        after=rules.AnimationClockState(dict(data=data.hex()),dict(start=0,end=3,samples=[90,110,210]),'same')
        with patch.object(subprocess,'run',side_effect=OSError('native process unavailable')) as run:
            with self.assertRaisesRegex(OSError,'native process unavailable'):
                namespace['_compare_public_step']('spell-magic-arrow',dict(target=[5,6],
                    animationClockCentiseconds=[0,100]),before,expected_state=after)
        diagnostic=namespace['step_comparison_diagnostic']
        self.assertEqual(set(diagnostic),{'effectiveRequest'})
        request=diagnostic['effectiveRequest']
        self.assertEqual(request,json.loads(run.call_args.kwargs['input']))
        self.assertEqual(request['input']['animationClockCentiseconds'],[110,210])
        self.assertEqual(struct.unpack_from('<HH',bytes.fromhex(request['state']['data']),0x412c),(2048,1024))
        self.assertEqual(struct.unpack_from('<HH',bytes.fromhex(before['data']),0x412c),(0,0))

    def test_public_spell_replay_explicitly_requests_native_queued_delay(self):
        import subprocess
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        functions=[n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef)
                   and n.name in ('_compare_public_step','prepare_target_comparison_state')]
        namespace=dict(json=json,struct=struct,subprocess=subprocess,ANALYSIS=Path('/tmp'),
            test_now='fixed',step_comparison_diagnostic={})
        exec(compile(ast.Module(body=functions,type_ignores=[]),'<spell-queued-delay>','exec'),namespace)
        for whole in (False,True):
            with patch.object(subprocess,'run',side_effect=OSError('stop before execution')) as run:
                with self.assertRaisesRegex(OSError,'stop before execution'):
                    namespace['_compare_public_step']('spell-immediate',dict(index=3,wholeInput=whole,targetStage='resolve',target=[0,0]),
                        dict(data=bytes(65536).hex()))
            inputs=json.loads(run.call_args.kwargs['input'])['input']
            self.assertEqual(inputs.get('finishQueuedInput',False),not whole)

    def test_native_and_managed_drivers_overlap_and_fail_closed(self):
        import subprocess
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        function=next(n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef) and n.name=='_compare_public_step')
        namespace=dict(json=json,subprocess=subprocess,ANALYSIS=Path('/tmp'),test_now='fixed',
                       step_comparison_diagnostic={},prepare_target_comparison_state=lambda op,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<parallel-comparator>','exec'),namespace)
        state=dict(data=bytes(65536).hex(),records={},nextHandle=0x6000)
        for failing in ('native','managed'):
            with self.subTest(failing=failing):
                barrier=threading.Barrier(2,timeout=5); supplied=[]
                def run(command,**kwargs):
                    supplied.append(kwargs['input'])
                    barrier.wait()
                    name='managed' if command[0]=='dotnet' else 'native'
                    if name==failing: raise OSError(name+' failed')
                    return subprocess.CompletedProcess(command,0,stdout='{}')
                with patch.object(subprocess,'run',side_effect=run):
                    with self.assertRaisesRegex(OSError,failing+' failed'):
                        namespace['_compare_public_step']('turn',dict(elapsed=1,stop=False),state)
                self.assertFalse(barrier.broken)
                self.assertEqual(len(supplied),2)
                self.assertEqual(supplied[0],supplied[1])
                self.assertEqual(set(namespace['step_comparison_diagnostic']),{'effectiveRequest'})

    def test_actual_clock_suffix_is_separate_from_game_state(self):
        from analysis.campaign_route_rules import AnimationClockState
        before=AnimationClockState({'data':'unchanged'},dict(start=0,end=2,samples=[100,110]),'same')
        after=AnimationClockState({'data':'after'},dict(start=0,end=5,samples=[100,110,120,130,200]),'same')
        self.assertEqual(before.animation_clock_samples_to(after),[120,130,200])
        self.assertEqual(json.loads(json.dumps(before)),{'data':'unchanged'})
        self.assertEqual(after.animation_clock_samples_to(after),[])
        evicted=AnimationClockState({},dict(start=3,end=5,samples=[130,200]),'same')
        with self.assertRaisesRegex(ValueError,'evicted'):before.animation_clock_samples_to(evicted)
        changed=AnimationClockState({},dict(start=0,end=5,samples=[100,110,120,130,200]),'other')
        with self.assertRaisesRegex(ValueError,'changed session'):before.animation_clock_samples_to(changed)
        with self.assertRaisesRegex(ValueError,'missing'):before.animation_clock_samples_to({})
        for trace in (dict(start=0,end=6,samples=[1]),dict(start=0,end=1,samples=[-1]),dict(start=0,end=1,samples=[True])):
            with self.assertRaises(ValueError):before.animation_clock_samples_to(AnimationClockState({},trace,'same'))

    def test_async_partial_clock_lifecycle_cannot_accept_unused_samples(self):
        import subprocess
        from analysis.campaign_route_rules import AnimationClockState
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        function=next(n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef) and n.name=='_compare_public_step')
        namespace=dict(json=json,subprocess=subprocess,ANALYSIS=Path('/tmp'),test_now='fixed',step_comparison_diagnostic={},
                       prepare_target_comparison_state=lambda op,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-clock-comparator>','exec'),namespace)
        before=AnimationClockState({},dict(start=0,end=0,samples=[]),'same')
        after=AnimationClockState({},dict(start=0,end=2,samples=[100,200]),'same')
        outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in
                 (dict(nativeAnimationClockCalls=1),dict(animationClockReads=2))]
        with patch.object(subprocess,'run',side_effect=driver_outputs(outputs)) as run:
            with self.assertRaisesRegex(AssertionError,'not consumed exactly'):
                namespace['_compare_public_step']('item-use-command',dict(selectionIndex=7,animationClockCentiseconds=[0,100]),before,expected_state=after)
            actual=json.loads(run.call_args_list[0].kwargs['input'])
            self.assertEqual(actual['input']['animationClockCentiseconds'],[100,200])
            self.assertEqual(actual['state'],{})

    def test_phase_caller_uses_no_synthetic_clock_on_success_or_failure(self):
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        function=next(n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef) and n.name=='cast_phase_door')
        for branch in ('success','http-failure','frame-failure'):
            with self.subTest(branch=branch):
                calls=[];before=dict(data=bytes(65536).hex())
                def http(path,body=None):return dict(state=before)
                def request(path,body):
                    if branch=='http-failure' or path.endswith('/spells/frame'):raise AssertionError('actual HTTP refusal')
                    return dict(casting=dict(phase='animation',id='cast',sequence=0) if branch=='frame-failure' else None,
                                deathReason=None,message='')
                def compare(operation,inputs,state,**kwargs):
                    calls.append((operation,inputs))
                    return dict(status='native-managed-public-match',messages=[],randomDraws=10)
                ns=dict(http_request=http,request=request,compare_public_step=compare,json=json,test_now='pinned',
                        step_comparison_diagnostic={},checkpoint_floor=lambda *args:None,death_comparisons=[])
                exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-phase-caller>','exec'),ns)
                with contextlib.redirect_stdout(io.StringIO()):
                    if branch=='success':ns['cast_phase_door']('/api/games/g')
                    else:
                        with self.assertRaisesRegex(AssertionError,'actual HTTP refusal'):ns['cast_phase_door']('/api/games/g')
                self.assertEqual(calls,[('spell-phase-door',dict(index=4,localDateTime='pinned'))])


class PendingItemHistoryTests(unittest.TestCase):
    def test_exact_retained_history_and_rejection_boundaries(self):
        data=bytearray(65536);after=bytearray(data)
        struct.pack_into('<H',after,0x98,6);struct.pack_into('<H',after,0x32a,0x29)
        before={'data':data.hex()}
        result={'messages':['Command Pending: Magic Spell...'],'randomDraws':[], 'state':{'data':after.hex()}}
        old='You missed the Tunnel Wight!\r\nThe Tunnel Wight touches you!\r\nYou feel clumsier!'
        expected=pending_item_target_public_messages('item-use-command',before,result,result,old)
        self.assertEqual(expected,result['messages']+old.split('\r\n'))
        for bad in (expected[:-1]+['wrong old line'],['wrong prompt']+expected[1:],expected+['extra event']):self.assertNotEqual(bad,expected)
        for field,value in (('messages',['different prompt']),('messages',result['messages']+['extra event']),('randomDraws',[{'bound':2}])):
            wrong=dict(result,**{field:value})
            with self.assertRaises(AssertionError):pending_item_target_public_messages('item-use-command',before,wrong,result,old)
        timed=bytearray(after);struct.pack_into('<I',timed,0x3cfa,1)
        with self.assertRaises(AssertionError):pending_item_target_public_messages('item-use-command',before,dict(result,state={'data':timed.hex()}),result,old)
        with self.assertRaises(NotImplementedError):pending_item_target_public_messages('item-use-command',before,result,result,'\r\n'.join(['line']*30))

    def test_actual_comparator_checks_full_pending_history_without_filtering(self):
        from analysis import campaign_route_rules as rules
        import subprocess
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        function=next(n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef) and n.name=='_compare_public_step')
        data=bytearray(65536);after=bytearray(data)
        struct.pack_into('<H',after,0x98,6);struct.pack_into('<H',after,0x32a,0x29)
        before=dict(data=data.hex(),records={},nextHandle=0x6000)
        state=dict(before,data=after.hex())
        result=dict(state=state,result=0,messages=['Command Pending: Magic Spell...'],randomDraws=[],unsupported=None,evidenceReads=[])
        native=dict(result,oracleContract=dict(name='original-wm-command-use',wholeInitialCommand=True,wholeNativeCommand=True))
        old='missed\r\ntouched\r\nclumsier'
        full=native['messages']+old.split('\r\n')
        namespace=vars(rules).copy();namespace.update(ANALYSIS=Path(__file__).resolve().parent,test_now='1993-08-07T14:22:09+00:00',json=json,subprocess=subprocess,step_comparison_diagnostic={},prepare_target_comparison_state=lambda op,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-pending-history>','exec'),namespace)
        for name,public in [('exact',full),('wrong-old',full[:-1]+['different']),('wrong-prompt',['different']+full[1:]),('extra',full+['extra event'])]:
            outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in (native,result)]
            with self.subTest(name=name),patch.object(subprocess,'run',side_effect=driver_outputs(outputs)):
                if name=='exact':namespace['_compare_public_step']('item-use-command',{'selectionIndex':7},before,expected_state=state,expected_messages=public,pending_item_history=old)
                else:
                    with self.assertRaisesRegex(AssertionError,'Native/public message mismatch'):namespace['_compare_public_step']('item-use-command',{'selectionIndex':7},before,expected_state=state,expected_messages=public,pending_item_history=old)
        advanced=bytearray(after);struct.pack_into('<I',advanced,0x3cfa,1)
        active_state=dict(state,data=advanced.hex())
        active=dict(result,state=active_state,messages=['new combat event'],randomDraws=[{'bound':2}])
        active_native=dict(native,**active)
        outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in (active_native,active)]
        with patch.object(subprocess,'run',side_effect=driver_outputs(outputs)):
            namespace['_compare_public_step']('item-use-command',{'selectionIndex':7},before,expected_state=active_state,expected_messages=active['messages'],pending_item_history=old)
        outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in (native,result)]
        with patch.object(subprocess,'run',side_effect=driver_outputs(outputs)),self.assertRaisesRegex(AssertionError,'Native/public message mismatch'):
            namespace['_compare_public_step']('item-use-command',{'selectionIndex':7},before,expected_state=state,expected_messages=full)

class MerchantSaleContextTests(unittest.TestCase):
    def prepared(self):
        data=bytearray(65536);data[0x4eb6]=2;struct.pack_into('<H',data,0x4dea,100);struct.pack_into('<H',data,0x5ae,5);struct.pack_into('<H',data,0x52e+5*14,400)
        player=bytearray(118);player[9]=128;struct.pack_into('<HH',player,36,15,15);struct.pack_into('<H',player,108,200)
        bag=bytearray(53);bag[9]=128;struct.pack_into('<H',bag,10,100);struct.pack_into('<HH',bag,36,2,2);struct.pack_into('<H',bag,43,300);struct.pack_into('<H',bag,48,302)
        stock=bytearray(43);stock[0]=16;stock[9]=128
        return dict(data=data.hex(),records={'100':player.hex(),'200':bag.hex(),'300':bytes(22).hex(),'302':bytes(22).hex(),'400':stock.hex()},nextHandle=500)

    def test_before_owned_context_and_strict_selection_public_projection(self):
        from analysis import campaign_route_rules as rules
        import subprocess
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        function=next(n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef) and n.name=='_compare_public_step')
        namespace=vars(rules).copy();namespace.update(ANALYSIS=Path(__file__).resolve().parent,test_now='1993-08-07T14:22:09+00:00',json=json,subprocess=subprocess,step_comparison_diagnostic={},prepare_target_comparison_state=lambda op,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<whole-public-sale>','exec'),namespace)
        for yes,remaining,selected in ((False,2,1),(True,2,1),(True,1,0),(True,0,65535)):
            before=self.prepared();inputs={'handle':302,'proceed':yes};context=rules.merchant_sale_context(before,inputs)
            public=dict(before,records=dict(before['records']));raw=bytearray.fromhex(public['records']['200']);struct.pack_into('<H',raw,36,remaining);public['records']['200']=raw.hex()
            expected=rules.apply_inventory_transfer_context(public,context['before']);data=bytearray.fromhex(expected['data'])
            struct.pack_into('<H',data,0x4914,1 if yes else 0);struct.pack_into('<H',data,0x4b7e,0 if yes else 65535);struct.pack_into('<H',data,0x4b6d,selected)
            for offset in (0x1c6,0x1c8):struct.pack_into('<H',data,offset,65535)
            for offset in (0x4d8c,0x4ebc):struct.pack_into('<H',data,offset,0)
            expected=dict(expected,data=data.hex());response=dict(state=expected,result=0,messages=['quote'],randomDraws=[],unsupported=None,evidenceReads=[])
            native=dict(response,oracleContract='whole-native-1020:0ed0')
            for wrong in (False,True):
                altered=bytearray(data)
                if wrong:altered[0x4b7e]^=1
                driver=dict(response,state=dict(expected,data=altered.hex()));native_driver=dict(native,state=driver['state'])
                outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in (native_driver,driver)]
                with self.subTest(yes=yes,count=remaining,wrong=wrong),patch.object(subprocess,'run',side_effect=driver_outputs(outputs)):
                    if wrong:
                        with self.assertRaisesRegex(AssertionError,'Managed step/public gameplay-data mismatch'):namespace['_compare_public_step']('merchant-sale',inputs,before,expected_state=public,expected_messages=['quote'] if yes else ['quote','old'],sale_entered_yes_tail=yes,sale_before_message='old')
                    else:namespace['_compare_public_step']('merchant-sale',inputs,before,expected_state=public,expected_messages=['quote'] if yes else ['quote','old'],sale_entered_yes_tail=yes,sale_before_message='old')
        before=self.prepared();inputs={'handle':302,'proceed':False};context=rules.merchant_sale_context(before,inputs)
        expected=rules.apply_inventory_transfer_context(before,rules.merchant_sale_after_context(context,before,False))
        driver=dict(state=expected,result=0,messages=['quote'],randomDraws=[],unsupported=None,evidenceReads=[])
        native=dict(driver,oracleContract='whole-native-1020:0ed0')
        outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in (native,driver)]
        with patch.object(subprocess,'run',side_effect=driver_outputs(outputs)),self.assertRaisesRegex(AssertionError,'Native/public message mismatch'):
            namespace['_compare_public_step']('merchant-sale',inputs,before,expected_state=before,expected_messages=['quote','wrong old line'],sale_entered_yes_tail=False,sale_before_message='old')
        self.assertEqual(bytes.fromhex(before['data'])[0x4cbc:0x4cbe],bytes(2))

    def test_whole_sale_helper_resolves_then_acknowledges_before_comparing(self):
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text();function=next(n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef) and n.name=='sell_carried_item')
        for proceed,notice in ((False,False),(True,False),(True,True)):
            calls=[];compared=[];dev_count=0
            def http(path,body=None):
                nonlocal dev_count
                calls.append((path,body))
                if path=='/api/games/g':return {'state':{'message':'old'}}
                if path.endswith('/step-state'):dev_count+=1;return {'state':{'stage':dev_count}}
                if path.endswith('/merchant/sell'):return {'message':'old','junkSale':{'text':'quote','identificationNotice':False,'handle':302}}
                if path.endswith('/resolve') and notice:return {'message':'old','junkSale':{'text':'identified','identificationNotice':True}}
                return {'message':'new' if proceed else 'old','junkSale':None,'deathReason':None}
            def compare(*args,**kwargs):
                self.assertEqual(dev_count,2);self.assertEqual(args[0],'merchant-sale');compared.append(kwargs)
                return dict(status='native-managed-public-match',randomDraws=0)
            ns=dict(http_request=http,compare_public_step=compare,death_comparisons=[])
            exec(compile(ast.Module(body=[function],type_ignores=[]),'<complete-sale-helper>','exec'),ns)
            with contextlib.redirect_stdout(io.StringIO()):ns['sell_carried_item']('/api/games/g',302,proceed)
            self.assertEqual([p.rsplit('/',1)[-1] for p,b in calls if b is not None],['sell','resolve']+(['acknowledge'] if notice else []))
            self.assertEqual(compared[0]['sale_entered_yes_tail'],proceed)
            self.assertEqual(compared[0]['expected_messages'],['quote']+(['identified'] if notice else [])+(['new'] if proceed else ['old']))


PROFILE = {
    'attributes': [72, 50, 50, 50], 'female': False, 'startingSpell': 0,
    'difficulty': 0, 'fixedClock': '1993-08-07T14:22:09+00:00',
    'maxReloads': 1, 'maxCommands': 20, 'maxSeconds': 300,
}


class Handler(BaseHTTPRequestHandler):
    calls = []
    failures = {}
    final_state = None

    def log_message(self, *args):
        pass

    def respond(self, content, content_type='application/json'):
        data = json.dumps(content).encode() if content_type == 'application/json' else content
        self.send_response(200)
        self.send_header('Content-Type', content_type)
        self.send_header('Content-Length', str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def failure_response(self):
        if self.path not in self.failures:return False
        status,raw=self.failures[self.path]
        self.send_response(status);self.send_header('Content-Length',str(len(raw)));self.end_headers()
        self.wfile.write(raw);return True

    def do_POST(self):
        data = self.rfile.read(int(self.headers['Content-Length']))
        self.calls.append(('POST', self.path, data))
        if self.failure_response():return
        if self.path.endswith('/bad'):
            raw = b'<html>server failed</html>'
            self.send_response(500)
            self.send_header('Content-Type', 'text/html')
            self.send_header('Content-Length', str(len(raw)))
            self.end_headers()
            self.wfile.write(raw)
            return
        if self.path == '/api/games':
            self.respond({'id': 'game-1', 'state': {'area': 4}})
        elif self.path.split('?')[0] == '/api/games/load':
            self.respond({'id': f'game-{len(self.calls)}', 'state': {'area': 5}})
        else:
            self.respond({'area': 4, 'echo': json.loads(data)})

    def do_GET(self):
        self.calls.append(('GET', self.path, b''))
        if self.failure_response():return
        if self.path.endswith('/save'):
            self.respond(b'original-application-save', 'application/octet-stream')
        else:
            self.respond({'id': 'game-1', 'state': self.final_state or {'area': 4}, 'scene': self.path.endswith('/scene')})


class RecorderTest(unittest.TestCase):
    def test_concurrent_rest_and_interrupt_are_both_recorded_and_budgeted(self):
        import concurrent.futures
        recorder=self.recorder
        recorder.create_game()
        started=threading.Event();release=threading.Event()
        def request(method,path,body=None,*args,**kwargs):
            if path.endswith('/move'):
                started.set()
                if not release.wait(5):raise TimeoutError('Interrupt did not arrive')
                return 200,b'{"mana":14}'
            if path.endswith('/rest/interrupt'):
                release.set()
                return 200,b'{"accepted":true}'
            self.fail('Unexpected request '+path)
        with patch.object(recorder,'request',side_effect=request):
            with concurrent.futures.ThreadPoolExecutor(max_workers=1) as executor:
                rest=executor.submit(recorder.command,'/move',{'action':80,'restRequestId':'test'})
                self.assertTrue(started.wait(5))
                self.assertTrue(recorder.command('/rest/interrupt',{'requestId':'test'})['accepted'])
                self.assertEqual(rest.result(timeout=5)['mana'],14)
        events=recorder.events()
        commands=[event for event in events if event['kind']=='command-intent']
        self.assertEqual([event['path'].split('/games/game-1')[-1] for event in commands],
                         ['/move','/rest/interrupt'])
        self.assertEqual(sum(event['kind']=='command-result' for event in events),2)
        self.assertEqual(len(commands),2)
        recorder.manifest['profile']['maxCommands']=3
        with self.assertRaisesRegex(RuntimeError,'command budget'):
            recorder.budget()

    def setUp(self):
        Handler.calls = []
        Handler.failures = {}
        Handler.final_state = None
        self.server = ThreadingHTTPServer(('127.0.0.1', 0), Handler)
        self.thread = threading.Thread(target=self.server.serve_forever, daemon=True)
        self.thread.start()
        self.temporary = tempfile.TemporaryDirectory()
        self.folder = Path(self.temporary.name) / 'run'
        self.recorder = CampaignRecorder.create(self.folder, PROFILE,
                                                f'http://127.0.0.1:{self.server.server_port}')
        self.addCleanup(self.temporary.cleanup)
        self.addCleanup(self.server.server_close)
        self.addCleanup(self.server.shutdown)

    def read_recorded(self, recorder, request):
        with recorder.recorded_urlopen(request) as response:return response.read()

    def test_budget_cache_tracks_own_and_external_journal_changes(self):
        recorder = self.recorder
        recorder.append({'kind': 'observe-result'})
        with patch.object(recorder, 'events', wraps=recorder.events) as read:
            recorder.budget()
            recorder.append({'kind': 'command-intent', 'body': {}})
            recorder.budget()
            self.assertEqual(read.call_count, 1)
            self.assertEqual(recorder._checked_events(), recorder.events())
            recorder.manifest['profile']['maxCommands'] = 1
            with self.assertRaisesRegex(RuntimeError, 'command budget'):
                recorder.budget()
            recorder.manifest['profile']['maxCommands'] = PROFILE['maxCommands']
            with recorder.journal_path.open('ab') as stream:
                stream.write(b'{"at":0,"kind":"reload-intent"}\n')
            self.assertEqual(recorder._checked_events()[-1]['kind'], 'reload-intent')
            recorder.journal_path.write_text('{invalid json}\n')
            with self.assertRaises(json.JSONDecodeError):
                recorder.budget()

    def test_cached_event_is_not_changed_by_append_caller(self):
        recorder = self.recorder
        recorder.append({'kind': 'observe-result', 'response': {'value': 1}})
        recorder.budget()
        event = recorder.append({'kind': 'observe-result', 'response': {'value': 2}})
        event['response']['value'] = 3
        self.assertEqual(recorder._checked_events()[-1]['response']['value'], 2)
        self.assertEqual(recorder._checked_events(), recorder.events())

    def test_startup_clock_get_then_exact_profile_http_create_once(self):
        import urllib.request
        self.read_recorded(self.recorder,self.recorder.base+'/__dev/step-config')
        body={key:PROFILE[key] for key in ('attributes','female','startingSpell','difficulty')}
        req=urllib.request.Request(self.recorder.base+'/api/games',data=json.dumps(body).encode())
        self.read_recorded(self.recorder,req)
        with self.assertRaisesRegex(RuntimeError,'second character'):
            self.recorder.recorded_urlopen(req)
        self.assertEqual(sum(path=='/api/games' for method,path,_ in Handler.calls if method=='POST'),1)
        self.assertEqual(sum(e['kind']=='create-intent' for e in self.recorder.events()),1)

    def test_wrong_creation_profile_and_command_cap_do_not_send_http(self):
        import urllib.request
        body={key:PROFILE[key] for key in ('attributes','female','startingSpell','difficulty')}
        for wrong in (dict(body,difficulty=1),dict(body,female=0),dict(body,startingSpell=False)):
            with self.subTest(wrong=wrong),self.assertRaisesRegex(ValueError,'recorded profile'):
                self.recorder.recorded_urlopen(urllib.request.Request(self.recorder.base+'/api/games',data=json.dumps(wrong).encode()))
        empty=CampaignRecorder.create(self.folder.parent/'empty',dict(PROFILE,maxCommands=0),self.recorder.base)
        with self.assertRaisesRegex(RuntimeError,'command budget'):
            empty.recorded_urlopen(urllib.request.Request(empty.base+'/api/games',data=json.dumps(body).encode()))
        self.assertEqual(Handler.calls,[])

    def test_host_rebind_preserves_manifest_budget_and_recorded_reload_lineage(self):
        self.recorder.create_game();saved=self.recorder.save();manifest=(self.folder/'manifest.json').read_bytes()
        with self.assertRaisesRegex(ValueError,'local HTTP'):
            self.recorder.bind_host('https://example.com')
        self.recorder.bind_host(self.recorder.base+'/')
        reopened=CampaignRecorder(self.folder)
        self.assertEqual((self.folder/'manifest.json').read_bytes(),manifest)
        with self.assertRaisesRegex(ValueError,'same-character lineage'):
            reopened.reload_recorded_bytes(b'foreign','test foreign save')
        raw=(self.folder/'saves'/saved['name']).read_bytes()
        reopened.reload_recorded_bytes(raw,'same native lineage')
        self.assertEqual(sum(e['kind']=='reload-intent' for e in reopened.events()),1)
        with self.assertRaisesRegex(RuntimeError,'reload budget'):
            reopened.reload_recorded_bytes(raw,'cannot reset load count')

    def test_fresh_wrapper_seals_reload_budget_refusal_without_another_load(self):
        from analysis import accept_episode_one_ending as ending
        import subprocess,os,sys,urllib.request
        run=self.folder.parent/'capped/run';artifacts=run.parent/'artifacts';log=run.parent/'attempt.jsonl'
        def controller(*args,**kwargs):
            recorder=CampaignRecorder(kwargs['env']['COTW_CAMPAIGN_RECORDER_DIR'])
            self.read_recorded(recorder,recorder.base+'/__dev/step-config')
            body={key:recorder.manifest['profile'][key] for key in ('attributes','female','startingSpell','difficulty')}
            self.read_recorded(recorder,urllib.request.Request(recorder.base+'/api/games',data=json.dumps(body).encode()))
            saved=recorder.save();artifacts.mkdir(exist_ok=True)
            (artifacts/'deepest.sav').write_bytes((recorder.folder/'saves'/saved['name']).read_bytes())
            (artifacts/'deepest.sav.json').write_text(json.dumps(dict(rank=4,area=4)))
            output='PUBLIC_GAME_ID /api/games/'+recorder.pointer()['sessionId']+'\nPUBLIC_ITEM_USE Killed by a Troll native-managed-public-match RNG 3\n'
            return subprocess.CompletedProcess(args[0],0,stdout=output,stderr='')
        argv=['accept_episode_one_ending.py','--run',str(run),'--artifact-dir',str(artifacts),'--attempt-log',str(log)]
        with patch.object(ending,'start_server',return_value=(unittest.mock.Mock(),self.recorder.base)),patch.object(ending.subprocess,'run',side_effect=controller),patch.object(CampaignRecorder,'reload_recorded_bytes',side_effect=RuntimeError('Original cumulative reload budget exhausted')),patch.object(sys,'argv',argv),patch.dict(os.environ,{'COTW_ENDING_ACCEPTANCE_BUDGET_SECONDS':'7200'}),contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ending.main(),1)
        report=json.loads((run.parent/'final-report.json').read_text())
        self.assertEqual(report['result'],'reload-budget-exhausted')
        self.assertEqual(report['cumulativeReloads'],0)
        self.assertEqual(report['creations'],1)
        self.assertEqual(report['journalSHA256'],hashlib.sha256((run/'journal.jsonl').read_bytes()).hexdigest())

    def test_fresh_wrapper_records_startup_creation_and_classifies_readiness_stop(self):
        from analysis import accept_episode_one_ending as ending
        import subprocess,os,sys,urllib.request
        run=self.folder.parent/'fresh/run';artifacts=run.parent/'artifacts';log=run.parent/'attempt.jsonl'
        def controller(*args,**kwargs):
            self.assertEqual(kwargs['env']['COTW_STEP_FAILURE_PATH'],str(artifacts/'step-failure.json'))
            recorder=CampaignRecorder(kwargs['env']['COTW_CAMPAIGN_RECORDER_DIR'])
            self.read_recorded(recorder,recorder.base+'/__dev/step-config')
            body={key:recorder.manifest['profile'][key] for key in ('attributes','female','startingSpell','difficulty')}
            self.read_recorded(recorder,urllib.request.Request(recorder.base+'/api/games',data=json.dumps(body).encode()))
            saved=recorder.save()
            artifacts.mkdir(exist_ok=True)
            (artifacts/'deepest.sav').write_bytes((recorder.folder/'saves'/saved['name']).read_bytes())
            (artifacts/'deepest.sav.json').write_text(json.dumps(dict(rank=4,area=4)))
            return subprocess.CompletedProcess(args[0],1,stdout='PUBLIC_CAMPAIGN_READINESS_STOP {"reason":"training-budget-exhausted"}\n',stderr='')
        argv=['accept_episode_one_ending.py','--difficulty','0','--run',str(run),'--artifact-dir',str(artifacts),'--attempt-log',str(log)]
        with patch.object(ending,'start_server',return_value=(unittest.mock.Mock(),self.recorder.base)),patch.object(ending.subprocess,'run',side_effect=controller),patch.object(sys,'argv',argv),patch.dict(os.environ,{'COTW_ENDING_ACCEPTANCE_BUDGET_SECONDS':'7200'}),contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ending.main(),1)
        report=json.loads((run.parent/'final-report.json').read_text())
        self.assertEqual(report['result'],'campaign-readiness-stop')
        self.assertEqual(report['cumulativeBudgetIntents'],2)
        self.assertEqual(report['creations'],1)
        self.assertEqual(report['journalSHA256'],hashlib.sha256((run/'journal.jsonl').read_bytes()).hexdigest())
        self.assertEqual(report['originalProfile']['maxCommands'],20000)
        self.assertEqual(report['originalProfile']['maxReloads'],40)
        with self.assertRaisesRegex(ValueError,'logged harness failure'):
            ending.validate_attempt_slot(log,1,harness_retry=True)
        original_started=report['originalStartedAt']
        def resumed_controller(*args,**kwargs):
            recorder=CampaignRecorder(kwargs['env']['COTW_CAMPAIGN_RECORDER_DIR'])
            self.assertIn('COTW_CONTINUE_GAME_ID',kwargs['env'])
            recorder.command('/move',dict(action=1))
            return subprocess.CompletedProcess(args[0],1,stdout='PUBLIC_CAMPAIGN_READINESS_STOP {}\n',stderr='')
        with patch.object(ending,'start_server',return_value=(unittest.mock.Mock(),self.recorder.base)),patch.object(ending.subprocess,'run',side_effect=resumed_controller),patch.object(sys,'argv',argv+['--resume']),patch.dict(os.environ,{'COTW_ENDING_ACCEPTANCE_BUDGET_SECONDS':'7200'}),contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ending.main(),1)
        resumed=json.loads((run.parent/'final-report.json').read_text())
        self.assertEqual(resumed['originalStartedAt'],original_started)
        self.assertEqual(resumed['cumulativeBudgetIntents'],4)
        self.assertEqual(resumed['cumulativeReloads'],1)
        self.assertEqual(resumed['creations'],1)


    def test_precreation_harness_failure_retries_same_run_and_creates_only_once(self):
        from analysis import accept_episode_one_ending as ending
        import subprocess,os,sys,urllib.error,urllib.request
        run=self.folder.parent/'precreation/run';log=run.parent/'attempt.jsonl'
        argv=['accept_episode_one_ending.py','--run',str(run),'--artifact-dir',str(run.parent/'artifacts'),'--attempt-log',str(log)]
        def failed(*args,**kwargs):
            recorder=CampaignRecorder(kwargs['env']['COTW_CAMPAIGN_RECORDER_DIR'])
            Handler.failures['/__dev/step-config']=(404,b'no clock')
            with self.assertRaises(urllib.error.HTTPError) as failure:self.read_recorded(recorder,recorder.base+'/__dev/step-config')
            failure.exception.close()
            Handler.failures.clear()
            return subprocess.CompletedProcess(args[0],1,stdout='',stderr='Clock harness failed before creation')
        with patch.object(ending,'start_server',return_value=(unittest.mock.Mock(),self.recorder.base)),patch.object(ending.subprocess,'run',side_effect=failed),patch.object(sys,'argv',argv),patch.dict(os.environ,{'COTW_ENDING_ACCEPTANCE_BUDGET_SECONDS':'7200'}),contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ending.main(),1)
        original=json.loads((run/'manifest.json').read_text())
        self.assertIsNone(CampaignRecorder(run).pointer())
        def retry(*args,**kwargs):
            self.assertNotIn('COTW_CONTINUE_GAME_ID',kwargs['env'])
            recorder=CampaignRecorder(kwargs['env']['COTW_CAMPAIGN_RECORDER_DIR'])
            self.read_recorded(recorder,recorder.base+'/__dev/step-config')
            body={key:recorder.manifest['profile'][key] for key in ('attributes','female','startingSpell','difficulty')}
            self.read_recorded(recorder,urllib.request.Request(recorder.base+'/api/games',data=json.dumps(body).encode()))
            recorder.save()
            return subprocess.CompletedProcess(args[0],1,stdout='PUBLIC_CAMPAIGN_READINESS_STOP {}\n',stderr='')
        with patch.object(ending,'start_server',return_value=(unittest.mock.Mock(),self.recorder.base)),patch.object(ending.subprocess,'run',side_effect=retry),patch.object(sys,'argv',argv+['--retry-harness']),patch.dict(os.environ,{'COTW_ENDING_ACCEPTANCE_BUDGET_SECONDS':'7200'}),contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ending.main(),1)
        report=json.loads((run.parent/'final-report.json').read_text())
        self.assertEqual(report['creations'],1)
        self.assertEqual(json.loads((run/'manifest.json').read_text()),original)
        self.assertEqual(sum(method=='POST' and path=='/api/games' for method,path,_ in Handler.calls),1)
        self.assertEqual(sum(method=='POST' and path=='/api/games/load' for method,path,_ in Handler.calls),0)

    def test_ambiguous_create_intent_cannot_retry_creation_without_pointer(self):
        import urllib.request
        body={key:PROFILE[key] for key in ('attributes','female','startingSpell','difficulty')}
        self.recorder.append(dict(kind='create-intent',body=body))
        with self.assertRaisesRegex(RuntimeError,'second character'):
            self.recorder.recorded_urlopen(urllib.request.Request(self.recorder.base+'/api/games',data=json.dumps(body).encode()))
        self.assertEqual(Handler.calls,[])

    def test_harness_retry_after_creation_without_checkpoint_refuses_recreation(self):
        from analysis import accept_episode_one_ending as ending
        import subprocess,os,sys
        run=self.folder.parent/'no-save/run';log=run.parent/'attempt.jsonl'
        argv=['accept_episode_one_ending.py','--run',str(run),'--artifact-dir',str(run.parent/'artifacts'),'--attempt-log',str(log)]
        def failed(*args,**kwargs):
            CampaignRecorder(kwargs['env']['COTW_CAMPAIGN_RECORDER_DIR']).create_game()
            return subprocess.CompletedProcess(args[0],1,stdout='',stderr='Harness failed after creation before save')
        with patch.object(ending,'start_server',return_value=(unittest.mock.Mock(),self.recorder.base)),patch.object(ending.subprocess,'run',side_effect=failed),patch.object(sys,'argv',argv),patch.dict(os.environ,{'COTW_ENDING_ACCEPTANCE_BUDGET_SECONDS':'7200'}),contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ending.main(),1)
        with patch.object(ending,'start_server',return_value=(unittest.mock.Mock(),self.recorder.base)),patch.object(ending.subprocess,'run') as controller,patch.object(sys,'argv',argv+['--retry-harness']),patch.dict(os.environ,{'COTW_ENDING_ACCEPTANCE_BUDGET_SECONDS':'7200'}),contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ending.main(),1)
        controller.assert_not_called()
        report=json.loads((run.parent/'final-report.json').read_text())
        self.assertEqual(report['result'],'recorded-checkpoint-required')
        self.assertEqual(report['creations'],1)
        self.assertEqual(sum(method=='POST' and path=='/api/games' for method,path,_ in Handler.calls),1)
        self.assertEqual(sum(method=='POST' and path=='/api/games/load' for method,path,_ in Handler.calls),0)

    def test_fresh_wrapper_timeout_finalizes_report_and_closes_owned_host(self):
        from analysis import accept_episode_one_ending as ending
        import subprocess,os,sys
        run=self.folder.parent/'timeout/run';process=unittest.mock.Mock()
        def timeout(*args,**kwargs):
            recorder=CampaignRecorder(kwargs['env']['COTW_CAMPAIGN_RECORDER_DIR'])
            recorder.create_game();recorder.save()
            raise subprocess.TimeoutExpired(args[0],7200)
        argv=['accept_episode_one_ending.py','--run',str(run),'--artifact-dir',str(run.parent/'artifacts'),'--attempt-log',str(run.parent/'attempt.jsonl')]
        with patch.object(ending,'start_server',return_value=(process,self.recorder.base)),patch.object(ending.subprocess,'run',side_effect=timeout),patch.object(sys,'argv',argv),patch.dict(os.environ,{'COTW_ENDING_ACCEPTANCE_BUDGET_SECONDS':'7200'}),contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ending.main(),1)
        report=json.loads((run.parent/'final-report.json').read_text())
        self.assertEqual(report['result'],'budget-exceeded');self.assertEqual(report['creations'],1)
        self.assertEqual(report['journalSHA256'],hashlib.sha256((run/'journal.jsonl').read_bytes()).hexdigest())
        process.terminate.assert_called_once();process.wait.assert_called_once()

    def test_fresh_last_allowed_winner_report_is_readonly_and_hash_complete(self):
        import time
        from analysis import accept_episode_one_ending as ending
        run=self.folder.parent/'winner/run';recorder=CampaignRecorder.create(run,dict(PROFILE,maxCommands=3),self.recorder.base)
        recorder.create_game();recorder.save();recorder.save()
        artifacts=run.parent/'artifacts';artifacts.mkdir()
        for name in ('pre-ending.sav','ending.sav'):(artifacts/name).write_bytes(b'original-application-save')
        Handler.final_state=dict(area=20,deathReason='A Total Winner',ending=None)
        procedure=dict(logPath=str(run.parent/'attempt.jsonl'),artifactRoot=str(artifacts))
        before=len(Handler.calls)
        with patch.object(ending,'ACTIVE_RECORDER',recorder),patch.object(ending,'FINAL_OBSERVATION',None),patch.object(ending,'ACCEPTANCE_PROCEDURE',procedure),contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(ending.report_result(time.monotonic(),300,0,'completed'),0)
        report=json.loads((run.parent/'final-report.json').read_text())
        self.assertTrue(report['winner']);self.assertEqual(report['cumulativeBudgetIntents'],3)
        self.assertIn('command budget',report['budgetStatus'])
        self.assertEqual(report['journalSHA256'],hashlib.sha256((run/'journal.jsonl').read_bytes()).hexdigest())
        self.assertTrue(all(method=='GET' for method,_,_ in Handler.calls[before:]))

    def test_command_sends_exactly_one_public_request(self):
        self.recorder.create_game()
        before = len(Handler.calls)
        result = self.recorder.command('/move', {'direction': 'north'})
        self.assertEqual(len(Handler.calls), before + 1)
        self.assertEqual(Handler.calls[-1], ('POST', '/api/games/game-1/move', b'{"direction":"north"}'))
        self.assertEqual(result['echo'], {'direction': 'north'})
        kinds = [event['kind'] for event in self.recorder.events()]
        self.assertEqual(kinds[-2:], ['command-intent', 'command-result'])
        self.assertEqual(self.recorder.manifest['profile'], PROFILE)

    def test_reload_limit_survives_new_process_instance(self):
        self.recorder.create_game()
        saved = self.recorder.save()
        self.assertEqual(saved['sha256'], hashlib.sha256(b'original-application-save').hexdigest())
        self.recorder.reload()
        reopened = CampaignRecorder(self.folder)
        before = len(Handler.calls)
        with self.assertRaisesRegex(RuntimeError, 'reload budget'):
            reopened.reload()
        self.assertEqual(len(Handler.calls), before)
        self.assertEqual(sum(event['kind'] == 'reload-intent' for event in reopened.events()), 1)

    def test_death_reload_retains_live_context_and_fresh_resume_does_not(self):
        for live in (False,True):
            with self.subTest(live=live):
                recorder=CampaignRecorder.create(self.folder.parent/str(live),PROFILE,self.recorder.base)
                recorder.create_game();saved=recorder.save()
                raw=(recorder.folder/'saves'/saved['name']).read_bytes()
                recorder.reload_recorded_bytes(raw,'matched death' if live else 'fresh server resume',retain_live_context=live)
                path='/api/games/load'+('?currentGameId=game-1' if live else '')
                self.assertEqual(Handler.calls[-1],('POST',path,raw))
                intent=next(e for e in reversed(recorder.events()) if e['kind']=='reload-intent')
                self.assertEqual(intent['path'],path)
                self.assertEqual(intent['sourceSessionId'],'game-1')
                self.assertEqual(intent['loadContext'],'live-application' if live else 'fresh-process')

    def test_controller_load_uses_live_context_without_fresh_fallback(self):
        import urllib.request
        self.recorder.create_game();saved=self.recorder.save();pointer=self.recorder.pointer()
        raw=(self.recorder.folder/'saves'/saved['name']).read_bytes()
        path='/api/games/load?currentGameId=game-1'
        Handler.failures[path]=(404,b'missing live session')
        with self.assertRaises(urllib.error.HTTPError) as caught:
            self.recorder.recorded_urlopen(urllib.request.Request(self.recorder.base+'/api/games/load',data=raw))
        self.assertEqual(caught.exception.code,404);caught.exception.close()
        self.assertEqual(Handler.calls[-1],('POST',path,raw))
        self.assertEqual(self.recorder.pointer(),pointer)
        self.assertEqual(sum(method=='POST' and url.startswith('/api/games/load') for method,url,_ in Handler.calls),1)
        self.assertEqual(sum(e['kind']=='reload-intent' for e in self.recorder.events()),1)

    def test_live_death_reload_refusal_does_not_fall_back_or_change_pointer(self):
        self.recorder.create_game();self.recorder.save();before=self.recorder.pointer()
        Handler.failures['/api/games/load?currentGameId=game-1']=(404,b'missing live session')
        count=len(Handler.calls)
        with self.assertRaisesRegex(RuntimeError,'HTTP 404'):
            self.recorder.reload(retain_live_context=True)
        self.assertEqual(self.recorder.pointer(),before)
        self.assertEqual(len(Handler.calls),count+1)
        self.assertEqual(Handler.calls[-1][1],'/api/games/load?currentGameId=game-1')

    def test_interrupted_create_recovers_without_second_post(self):
        with patch('analysis.record_public_campaign.os.replace', side_effect=OSError('interrupted')):
            with self.assertRaisesRegex(OSError, 'interrupted'):
                self.recorder.create_game()
        self.assertEqual(len(Handler.calls), 1)
        reopened = CampaignRecorder(self.folder)
        self.assertEqual(reopened.pointer()['sessionId'], 'game-1')
        self.assertEqual(reopened.create_game()['id'], 'game-1')
        self.assertEqual(len(Handler.calls), 1)

    def test_interrupted_reload_recovers_without_second_post(self):
        self.recorder.create_game()
        saved = self.recorder.save()
        with patch('analysis.record_public_campaign.os.replace', side_effect=OSError('interrupted')):
            with self.assertRaisesRegex(OSError, 'interrupted'):
                self.recorder.reload()
        before = len(Handler.calls)
        reopened = CampaignRecorder(self.folder)
        pointer = reopened.pointer()
        self.assertNotEqual(pointer['sessionId'], 'game-1')
        self.assertEqual(pointer['sha256'], saved['sha256'])
        self.assertEqual(reopened.reload()['id'], pointer['sessionId'])
        self.assertEqual(len(Handler.calls), before)

    def test_non_json_http_error_is_journaled_before_raising(self):
        self.recorder.create_game()
        with self.assertRaisesRegex(RuntimeError, 'HTTP 500'):
            self.recorder.command('/bad', {})
        event = self.recorder.events()[-1]
        self.assertEqual(event['kind'], 'command-result')
        self.assertEqual(event['status'], 500)
        self.assertEqual(event['sha256'], hashlib.sha256(b'<html>server failed</html>').hexdigest())
        self.assertEqual(event['rawPrefix'], '<html>server failed</html>')

    def test_observe_uses_one_public_get_and_records_exact_result(self):
        self.recorder.create_game()
        before = len(Handler.calls)
        result = self.recorder.observe(scene=True)
        self.assertEqual(len(Handler.calls), before + 1)
        self.assertEqual(Handler.calls[-1], ('GET', '/api/games/game-1/scene', b''))
        event = self.recorder.events()[-1]
        self.assertEqual(event['response'], result)
        self.assertEqual(event['sha256'], hashlib.sha256(json.dumps(result).encode()).hexdigest())

    def test_interrupted_pointer_update_preserves_save_and_lineage(self):
        self.recorder.create_game()
        first = self.recorder.save()
        pointer = self.recorder.pointer()
        with patch('analysis.record_public_campaign.os.replace', side_effect=OSError('interrupted')):
            with self.assertRaisesRegex(OSError, 'interrupted'):
                self.recorder.save()
        self.assertEqual(self.recorder.pointer(), pointer)
        snapshots = [event for event in self.recorder.events() if event['kind'] == 'save-snapshot']
        self.assertEqual(len(snapshots), 2)
        self.assertEqual(snapshots[-1]['parentSha256'], first['sha256'])
        for snapshot in snapshots:
            data = (self.folder / 'saves' / snapshot['name']).read_bytes()
            self.assertEqual(hashlib.sha256(data).hexdigest(), snapshot['sha256'])
        self.assertEqual(len(list((self.folder / 'saves').glob('*.sav'))), 2)

    def test_expired_original_requires_explicit_single_continuation(self):
        self.recorder.create_game()
        saved = self.recorder.save()
        manifest = (self.folder / 'manifest.json').read_bytes()
        history = self.recorder.events()
        expired = self.recorder.manifest['startedAt'] + PROFILE['maxSeconds'] + 1
        with patch('analysis.record_public_campaign.time.time', return_value=expired):
            with self.assertRaisesRegex(RuntimeError, 'elapsed-time budget'):
                self.recorder.budget()
            event = self.recorder.continue_window(7200)
            self.recorder.budget()
            self.assertEqual(event['save'], saved['name'])
            self.assertEqual(event['saveSha256'], saved['sha256'])
            self.assertEqual(event['start'], expired)
            self.assertEqual(event['deadline'], expired + 7200)
            reopened = CampaignRecorder(self.folder)
            reopened.budget()
            with self.assertRaisesRegex(RuntimeError, 'already has'):
                reopened.continue_window(1)
        with patch('analysis.record_public_campaign.time.time', return_value=expired + 7201):
            with self.assertRaisesRegex(RuntimeError, 'elapsed-time budget'):
                reopened.budget()
        self.assertEqual((self.folder / 'manifest.json').read_bytes(), manifest)
        self.assertEqual(self.recorder.events()[:-1], history)

    def test_revised_procedure_preserves_history_caps_and_both_deadlines(self):
        self.recorder.create_game()
        saved = self.recorder.save()
        self.recorder.reload()
        manifest = (self.folder / 'manifest.json').read_bytes()
        expired = self.recorder.manifest['startedAt'] + PROFILE['maxSeconds'] + 1
        with patch('analysis.record_public_campaign.time.time', return_value=expired):
            first = self.recorder.continue_window(60)
            used = sum(event['kind'] in ('create-intent', 'command-intent', 'save-intent', 'reload-intent') for event in self.recorder.events())
            for _ in range(PROFILE['maxCommands'] - used):
                self.recorder.append({'kind': 'command-intent'})
            self.recorder.increase_command_budget(20000)
        history = self.recorder.events()
        with patch('analysis.record_public_campaign.time.time', return_value=first['deadline'] + 1):
            with self.assertRaisesRegex(RuntimeError, 'elapsed-time budget'):
                self.recorder.budget()
            revised = self.recorder.revise_procedure(7200, 'Replace exponential depth training with bounded native-backed progression')
            self.assertEqual(revised['save'], saved['name'])
            self.assertEqual(revised['saveSha256'], saved['sha256'])
            self.assertEqual(revised['deadline'], revised['start'] + 7200)
            reopened = CampaignRecorder(self.folder)
            reopened.budget()
            with self.assertRaisesRegex(RuntimeError, 'reload budget'):
                reopened.budget(reload=True)
            with self.assertRaisesRegex(RuntimeError, 'already has'):
                reopened.revise_procedure(1, 'Another explained procedure revision')
            with self.assertRaisesRegex(RuntimeError, 'already has'):
                reopened.continue_window(1)
            used = sum(event['kind'] in ('create-intent', 'command-intent', 'save-intent', 'reload-intent') for event in reopened.events())
            for _ in range(20000 - used):
                reopened.append({'kind': 'command-intent'})
            with self.assertRaisesRegex(RuntimeError, 'command budget'):
                reopened.budget()
        self.assertEqual((self.folder / 'manifest.json').read_bytes(), manifest)
        self.assertEqual(self.recorder.events()[:len(history)], history)
        with patch('analysis.record_public_campaign.time.time', return_value=revised['deadline'] + 1):
            with self.assertRaisesRegex(RuntimeError, 'elapsed-time budget'):
                reopened.budget()
        with patch('analysis.record_public_campaign.time.time', return_value=revised['start'] - 0.5):
            with self.assertRaisesRegex(RuntimeError, 'elapsed-time budget'):
                reopened.budget()

    def test_revised_procedure_rejects_missing_active_or_corrupt_checkpoint(self):
        reason = 'Correct the documented progression procedure without resetting this character'
        with self.assertRaisesRegex(RuntimeError, 'expired continuation'):
            self.recorder.revise_procedure(60, reason)
        self.recorder.create_game()
        saved = self.recorder.save()
        expired = self.recorder.manifest['startedAt'] + PROFILE['maxSeconds'] + 1
        with patch('analysis.record_public_campaign.time.time', return_value=expired):
            first = self.recorder.continue_window(60)
            with self.assertRaisesRegex(RuntimeError, 'not exhausted'):
                self.recorder.revise_procedure(60, reason)
        before = self.recorder.events()
        with patch('analysis.record_public_campaign.time.time', return_value=first['deadline'] + 1):
            (self.folder / 'saves' / saved['name']).write_bytes(b'corrupt')
            with self.assertRaisesRegex(RuntimeError, 'hash'):
                self.recorder.revise_procedure(60, reason)
            self.assertEqual(self.recorder.events(), before)
            with patch.object(self.recorder, 'pointer', return_value=None):
                with self.assertRaisesRegex(RuntimeError, 'saved checkpoint'):
                    self.recorder.revise_procedure(60, reason)
            with patch.object(self.recorder, 'pointer', return_value={'save': '../outside.sav'}):
                with self.assertRaisesRegex(ValueError, 'file in this run'):
                    self.recorder.revise_procedure(60, reason)

    def test_revised_procedure_rejects_invalid_duration_and_reason_without_events(self):
        before = self.recorder.events()
        for seconds in (0, -1, 7201, 1.5, True, float('inf'), float('nan')):
            with self.subTest(seconds=seconds), self.assertRaises(ValueError):
                self.recorder.revise_procedure(seconds, 'An explained correction to the progression procedure')
        for reason in ('', '   ', 'retry', 'x' * 25, '1 2 333333333333333333333', None, True):
            with self.subTest(reason=reason), self.assertRaisesRegex(ValueError, 'substantive'):
                self.recorder.revise_procedure(60, reason)
        self.assertEqual(self.recorder.events(), before)

    def test_revised_procedure_does_not_amend_original_command_cap(self):
        self.recorder.create_game()
        self.recorder.save()
        expired = self.recorder.manifest['startedAt'] + PROFILE['maxSeconds'] + 1
        with patch('analysis.record_public_campaign.time.time', return_value=expired):
            first = self.recorder.continue_window(1)
        with patch('analysis.record_public_campaign.time.time', return_value=first['deadline']):
            with self.assertRaisesRegex(RuntimeError, 'not exhausted'):
                self.recorder.revise_procedure(1, 'Correct the documented progression procedure')
        with patch('analysis.record_public_campaign.time.time', return_value=first['deadline'] + 1):
            revised = self.recorder.revise_procedure(1, 'Correct the documented progression procedure')
            used = sum(event['kind'] in ('create-intent', 'command-intent', 'save-intent', 'reload-intent') for event in self.recorder.events())
            for _ in range(PROFILE['maxCommands'] - used):
                self.recorder.append({'kind': 'command-intent'})
            with self.assertRaisesRegex(RuntimeError, 'command budget'):
                self.recorder.budget()
            self.assertFalse(any(event['kind'] == 'command-budget-amendment' for event in self.recorder.events()))
        with patch('analysis.record_public_campaign.time.time', return_value=revised['deadline'] + 1):
            with self.assertRaisesRegex(RuntimeError, 'elapsed-time budget'):
                self.recorder.budget()

    def test_continuation_requires_expiry_and_intact_saved_checkpoint(self):
        with self.assertRaisesRegex(RuntimeError, 'not exhausted'):
            self.recorder.continue_window(60)
        self.recorder.create_game()
        expired = self.recorder.manifest['startedAt'] + PROFILE['maxSeconds'] + 1
        with patch('analysis.record_public_campaign.time.time', return_value=expired):
            with self.assertRaisesRegex(RuntimeError, 'saved checkpoint'):
                self.recorder.continue_window(60)
        saved = self.recorder.save()
        (self.folder / 'saves' / saved['name']).write_bytes(b'corrupted')
        before = self.recorder.events()
        with patch('analysis.record_public_campaign.time.time', return_value=expired):
            with self.assertRaisesRegex(RuntimeError, 'hash'):
                self.recorder.continue_window(60)
        self.assertEqual(self.recorder.events(), before)
        for seconds in (0, -1, 7201, 1.5, float('inf'), float('nan'), True):
            with self.subTest(seconds=seconds), self.assertRaises(ValueError):
                self.recorder.continue_window(seconds)

    def test_continuation_preserves_command_and_reload_caps(self):
        self.recorder.create_game()
        self.recorder.save()
        self.recorder.reload()
        expired = self.recorder.manifest['startedAt'] + PROFILE['maxSeconds'] + 1
        with patch('analysis.record_public_campaign.time.time', return_value=expired):
            self.recorder.continue_window(60)
            with self.assertRaisesRegex(RuntimeError, 'reload budget'):
                self.recorder.budget(reload=True)
            used = sum(event['kind'] in ('create-intent', 'command-intent',
                                        'save-intent', 'reload-intent') for event in self.recorder.events())
            for _ in range(PROFILE['maxCommands'] - used):
                self.recorder.append({'kind': 'command-intent'})
            with self.assertRaisesRegex(RuntimeError, 'command budget'):
                CampaignRecorder(self.folder).budget()

    def test_observations_do_not_spend_state_changing_command_budget(self):
        self.recorder.create_game()
        for _ in range(PROFILE['maxCommands']):
            self.recorder.observe()
        for _ in range(PROFILE['maxCommands'] - 1):
            self.recorder.command('/move', {'action': 1})
        with self.assertRaisesRegex(RuntimeError, 'command budget'):
            self.recorder.command('/move', {'action': 1})
        events = self.recorder.events()
        self.assertEqual(sum(event['kind'] == 'observe-intent' for event in events), PROFILE['maxCommands'])
        self.assertEqual(sum(event['kind'] == 'command-intent' for event in events), PROFILE['maxCommands'] - 1)

    def test_command_amendment_preserves_history_clock_and_reload_cap(self):
        self.recorder.create_game()
        saved = self.recorder.save()
        self.recorder.reload()
        manifest = (self.folder / 'manifest.json').read_bytes()
        expired = self.recorder.manifest['startedAt'] + PROFILE['maxSeconds'] + 1
        with patch('analysis.record_public_campaign.time.time', return_value=expired):
            window = self.recorder.continue_window(60)
            used = sum(event['kind'] in ('create-intent', 'command-intent', 'save-intent', 'reload-intent') for event in self.recorder.events())
            for _ in range(PROFILE['maxCommands'] - used):
                self.recorder.append({'kind': 'command-intent'})
            before = self.recorder.events()
            event = self.recorder.increase_command_budget(20000)
            self.assertEqual(event['fromLimit'], PROFILE['maxCommands'])
            self.assertEqual(event['toLimit'], 20000)
            self.assertEqual(event['consumed'], PROFILE['maxCommands'])
            self.assertEqual(event['save'], saved['name'])
            self.assertEqual(event['saveSha256'], saved['sha256'])
            self.assertEqual(event['at'], expired)
            reopened = CampaignRecorder(self.folder)
            reopened.budget()
            with self.assertRaisesRegex(RuntimeError, 'reload budget'):
                reopened.budget(reload=True)
            with self.assertRaisesRegex(RuntimeError, 'already has'):
                reopened.increase_command_budget(100)
            self.assertEqual(reopened.events()[:-1], before)
            self.assertEqual((self.folder / 'manifest.json').read_bytes(), manifest)
            for _ in range(20000 - PROFILE['maxCommands']):
                self.recorder.append({'kind': 'command-intent'})
            with self.assertRaisesRegex(RuntimeError, 'command budget'):
                reopened.budget()
        with patch('analysis.record_public_campaign.time.time', return_value=window['deadline'] + 1):
            with self.assertRaisesRegex(RuntimeError, 'elapsed-time budget'):
                reopened.budget()

    def test_command_amendment_rejects_invalid_or_ineligible_requests(self):
        self.recorder.create_game()
        saved = self.recorder.save()
        for total in (0, -1, PROFILE['maxCommands'], 20001, 100.5, float('inf'), float('nan'), True):
            with self.subTest(total=total), self.assertRaises(ValueError):
                self.recorder.increase_command_budget(total)
        with self.assertRaisesRegex(RuntimeError, 'active continuation'):
            self.recorder.increase_command_budget(100)
        expired = self.recorder.manifest['startedAt'] + PROFILE['maxSeconds'] + 1
        with patch('analysis.record_public_campaign.time.time', return_value=expired):
            self.recorder.continue_window(60)
            with self.assertRaisesRegex(RuntimeError, 'not exhausted'):
                self.recorder.increase_command_budget(100)
            for _ in range(PROFILE['maxCommands'] - 2):
                self.recorder.append({'kind': 'command-intent'})
            (self.folder / 'saves' / saved['name']).write_bytes(b'corrupt')
            before = self.recorder.events()
            with self.assertRaisesRegex(RuntimeError, 'hash'):
                self.recorder.increase_command_budget(100)
            self.assertEqual(self.recorder.events(), before)
            (self.folder / 'saves' / saved['name']).unlink()
            with self.assertRaises(FileNotFoundError):
                self.recorder.increase_command_budget(100)
        with patch('analysis.record_public_campaign.time.time', return_value=expired + 61):
            with self.assertRaisesRegex(RuntimeError, 'active continuation'):
                self.recorder.increase_command_budget(100)


    def frozen_parent(self, historical=False):
        self.recorder.manifest['profile'].update(maxCommands=20000,maxReloads=40,maxSeconds=7200)
        (self.folder/'manifest.json').write_text(json.dumps(self.recorder.manifest))
        self.recorder.create_game();self.recorder.save()
        if historical:
            # Synthetic journal history, not game actions or native-save fixtures.
            extra=[dict(at=1,kind=kind) for kind,count in
                (('command-intent',2396),('save-intent',54),('reload-intent',3)) for _ in range(count)]
            with self.recorder.journal_path.open('a') as stream:
                stream.writelines(json.dumps(event)+'\n' for event in extra)
        report=self.folder.parent/'final-report.json'
        report.write_text(json.dumps(dict(result='incomplete-original-cap',winner=False,
            checkpoint=self.recorder.pointer(),fixedUTC=self.recorder.manifest['profile']['fixedClock'],
            attributes=self.recorder.manifest['profile']['attributes'],difficulty=self.recorder.manifest['profile']['difficulty'],journalSHA256=hashlib.sha256(self.recorder.journal_path.read_bytes()).hexdigest())))
        return report

    def ancestor_setup(self):
        report=self.frozen_parent(historical=True)
        doc=json.loads(report.read_text())
        doc['manifestSha256']=hashlib.sha256((self.folder/'manifest.json').read_bytes()).hexdigest()
        report.write_text(json.dumps(doc))
        child=CampaignRecorder.create_linked(self.folder.parent/'ancestor-child/run',report,self.recorder.base,10,2,60)
        return report,doc['checkpoint']['save'],child

    def test_verified_ancestor_reload_and_future_link_preserve_accounting(self):
        report,name,child=self.ancestor_setup()
        manifest=(child.folder/'manifest.json').read_bytes()
        before=len(Handler.calls)
        child.reload_ancestor(report,name,'Return to actually earned upstairs')
        self.assertEqual(len(Handler.calls),before+1)
        self.assertEqual((child.folder/'manifest.json').read_bytes(),manifest)
        self.assertEqual(child.manifest['lineage']['previousBudgetIntents'],2455)
        self.assertEqual(child.manifest['lineage']['previousReloads'],3)
        self.assertEqual(sum(e['kind']=='reload-intent' for e in child.events()),1)
        self.assertEqual(child.events()[-4]['kind'],'ancestor-import')
        frozen=child.folder.parent/'final-report.json'
        frozen.write_text(json.dumps(dict(result='incomplete',winner=False,checkpoint=child.pointer(),
            manifestSha256=hashlib.sha256(manifest).hexdigest(),
            journalSHA256=hashlib.sha256(child.journal_path.read_bytes()).hexdigest())))
        proof=CampaignRecorder.linked_parent(frozen)
        self.assertEqual(proof['lineage']['previousBudgetIntents'],2456)
        self.assertEqual(proof['lineage']['previousReloads'],4)
        self.assertEqual(proof['lineage']['originalOutcome'],'incomplete-original-cap')
        grandchild=CampaignRecorder.create_linked(self.folder.parent/'grandchild/run',frozen,child.base,2,1,30)
        grandchild.reload_ancestor(report,name,'Verified original grandparent')
        self.assertEqual(sum(e['kind']=='reload-intent' for e in grandchild.events()),1)
        imported=next(e for e in child.events() if e['kind']=='ancestor-import')
        (child.folder/'saves'/imported['save']).write_bytes(b'tampered import')
        with self.assertRaises(ValueError):CampaignRecorder.linked_parent(frozen)

    def test_browser_load_of_verified_ancestor_preserves_pointer_until_reload(self):
        report,name,child=self.ancestor_setup();pointer=child.pointer();before=len(Handler.calls)
        imported=child.import_ancestor(report,name,'Prepare the earned deepest save')
        self.assertEqual(child.pointer(),pointer)
        self.assertEqual(len(Handler.calls),before)
        raw=(child.folder/'saves'/imported['save']).read_bytes()
        child.reload_recorded_bytes(raw,'Browser load of earned deepest save')
        self.assertEqual(len(Handler.calls),before+1)
        self.assertEqual(child.pointer()['sha256'],imported['sha256'])
        self.assertEqual(sum(e['kind']=='reload-intent' for e in child.events()),1)
        events=child.events();pointer=child.pointer();report.write_bytes(report.read_bytes()+b' ')
        with self.assertRaises(ValueError):child.reload_recorded_bytes(raw,'Tampered ancestor')
        self.assertEqual(child.events(),events);self.assertEqual(child.pointer(),pointer)
        self.assertEqual(len(Handler.calls),before+1)

    def test_bound_selected_ancestor_allows_verified_older_legacy_report(self):
        legacy=self.frozen_parent(historical=True)
        self.assertNotIn('manifestSha256',json.loads(legacy.read_text()))
        child=CampaignRecorder.create_linked(self.folder.parent/'legacy-child/run',legacy,self.recorder.base,10,2,60)
        child.save()
        frozen=child.folder.parent/'final-report.json'
        frozen.write_text(json.dumps(dict(result='incomplete',winner=False,checkpoint=child.pointer(),
            manifestSha256=hashlib.sha256((child.folder/'manifest.json').read_bytes()).hexdigest(),
            journalSHA256=hashlib.sha256(child.journal_path.read_bytes()).hexdigest())))
        grandchild=CampaignRecorder.create_linked(self.folder.parent/'legacy-grandchild/run',frozen,child.base,2,1,30)
        before=len(Handler.calls)
        grandchild.reload_ancestor(frozen,child.pointer()['save'],'Bound source over verified legacy lineage')
        self.assertEqual(len(Handler.calls),before+1)
        self.assertEqual(sum(e['kind']=='reload-intent'for e in grandchild.events()),1)
        self.assertEqual(grandchild.manifest['lineage']['previousBudgetIntents'],2456)
        self.assertEqual(grandchild.manifest['lineage']['previousReloads'],3)
        events=grandchild.events();before=len(Handler.calls)
        with self.assertRaisesRegex(ValueError,'must bind its manifest hash'):
            grandchild.reload_ancestor(legacy,self.recorder.pointer()['save'],'Legacy source still forbidden')
        self.assertEqual(len(Handler.calls),before)
        self.assertEqual(grandchild.events(),events)
        # Older links are still cryptographically checked despite legacy report shape.
        manifest=self.folder/'manifest.json';manifest.write_bytes(manifest.read_bytes()+b' ')
        with self.assertRaisesRegex(ValueError,'artifact hash changed'):
            grandchild._verified_ancestor(frozen,child.pointer()['save'])

    def test_ancestor_rejects_unrelated_report_or_unrecorded_save(self):
        report,name,child=self.ancestor_setup();before=len(Handler.calls);events=child.events()
        unrelated=report.parent/'unrelated.json';unrelated.write_bytes(report.read_bytes())
        for path,save in ((unrelated,name),(report,'not-recorded.sav')):
            with self.assertRaises(ValueError):child.reload_ancestor(path,save,'Recovery')
        self.assertEqual(child.events(),events);self.assertEqual(len(Handler.calls),before)

    def test_ancestor_rejects_tampered_save_and_report_chain(self):
        report,name,child=self.ancestor_setup();before=len(Handler.calls);events=child.events()
        save=self.folder/'saves'/name;original=save.read_bytes();save.write_bytes(b'changed')
        with self.assertRaises(ValueError):child.reload_ancestor(report,name,'Recovery')
        save.write_bytes(original)
        report.write_bytes(report.read_bytes()+b' ')
        with self.assertRaises(ValueError):child.reload_ancestor(report,name,'Recovery')
        self.assertEqual(child.events(),events);self.assertEqual(len(Handler.calls),before)

    def test_ancestor_command_limit_preserves_pointer_and_imports(self):
        report,name,child=self.ancestor_setup()
        for _ in range(10):child.append(dict(kind='command-intent'))
        events=child.events();pointer=child.pointer();calls=len(Handler.calls)
        with self.assertRaisesRegex(RuntimeError,'command budget'):
            child.reload_ancestor(report,name,'Recovery')
        self.assertEqual(child.events(),events);self.assertEqual(child.pointer(),pointer)
        self.assertEqual(len(Handler.calls),calls)

    def test_ancestor_rejects_changed_current_profile(self):
        report,name,child=self.ancestor_setup();before=len(Handler.calls)
        child.manifest['profile']['attributes']=[20,20,20,20]
        (child.folder/'manifest.json').write_text(json.dumps(child.manifest))
        with self.assertRaisesRegex(ValueError,'profile differs'):
            child.reload_ancestor(report,name,'Recovery')
        self.assertEqual(len(Handler.calls),before)
        self.assertFalse(any(e['kind']=='ancestor-import' for e in child.events()))

    def test_ancestor_budget_refusal_has_no_import_or_pointer_mutation(self):
        report,name,child=self.ancestor_setup()
        for _ in range(2):child.append(dict(kind='reload-intent'))
        before=child.events();pointer=child.pointer();calls=len(Handler.calls)
        with self.assertRaisesRegex(RuntimeError,'reload budget'):child.reload_ancestor(report,name,'Recovery')
        self.assertEqual(child.events(),before);self.assertEqual(child.pointer(),pointer)
        self.assertEqual(len(Handler.calls),calls)
        with patch('analysis.record_public_campaign.time.time',return_value=child.manifest['startedAt']+61):
            with self.assertRaises(RuntimeError):child.reload_ancestor(report,name,'Recovery')

    def test_linked_initial_reload_and_wrapper_preserve_exact_cumulative_offsets(self):
        import argparse
        from analysis import accept_episode_one_ending as ending
        report=self.frozen_parent(historical=True);before=len(Handler.calls)
        phase=self.folder.parent/'child/run'
        args=argparse.Namespace(linked_parent_report=report,phase_run=phase,difficulty=0,
            resume=False,retry_harness=False,artifact_dir=None,attempt_log=None,
            phase_commands=1000,phase_loads=8,phase_seconds=1800,linked_mode='console')
        with patch.object(ending,'start_server',return_value=(unittest.mock.Mock(),self.recorder.base)), \
             patch.object(ending,'exec',lambda *args:None,create=True),patch('code.interact'):
            self.assertEqual(ending.run_linked_phase(args),1)
        child=CampaignRecorder(phase)
        self.assertEqual(child.manifest['lineage']['previousBudgetIntents'],2455)
        self.assertEqual(sum(e['kind']=='reload-intent' for e in child.events()),1)
        self.assertEqual(sum(e['kind']=='create-intent' for e in child.events()),0)
        self.assertEqual([path for method,path,_ in Handler.calls[before:] if method=='POST'],['/api/games/load'])
        final=json.loads((phase.parent/'final-report.json').read_text())
        self.assertEqual(final['cumulativeBudgetIntents'],2456)
        self.assertEqual(final['cumulativeReloads'],4)
        self.assertEqual(final['parentOutcome'],'incomplete-original-cap')
        self.assertEqual(final['creations'],1)

    def test_linked_last_allowed_winner_command_can_be_verified_readonly(self):
        import argparse
        from analysis import accept_episode_one_ending as ending
        report=self.frozen_parent();phase=self.folder.parent/'child/run'
        args=argparse.Namespace(linked_parent_report=report,phase_run=phase,difficulty=0,
            resume=False,retry_harness=False,artifact_dir=None,attempt_log=None,
            phase_commands=4,phase_loads=1,phase_seconds=30,linked_mode='console')
        def interact(*,local,**kwargs):
            recorder=local['recorder']
            for name in ('pre-ending.sav','ending.sav'):
                saved=recorder.save()
                (phase.parent/'artifacts'/name).write_bytes((recorder.folder/'saves'/saved['name']).read_bytes())
            recorder.command('/story/ending',{'result':1})
            Handler.final_state=dict(area=20,deathReason='A Total Winner')
            with self.assertRaisesRegex(RuntimeError,'command budget'):recorder.budget()
        with patch.object(ending,'start_server',return_value=(unittest.mock.Mock(),self.recorder.base)),              patch.object(ending,'exec',lambda *args:None,create=True),patch('code.interact',side_effect=interact):
            self.assertEqual(ending.run_linked_phase(args),0)
        final=json.loads((phase.parent/'final-report.json').read_text())
        self.assertTrue(final['winner']);self.assertEqual(final['phaseBudgetIntents'],4)
        self.assertIn('command budget',final['budgetStatus'])
        self.assertEqual(final['originalOutcome'],'incomplete-original-cap')
        self.assertEqual(final['endingArtifacts']['ending.sav']['bytes'],len(b'original-application-save'))

    def test_linked_limits_reopen_and_existing_folder_do_not_reset(self):
        report=self.frozen_parent();phase=self.folder.parent/'child/run'
        child=CampaignRecorder.create_linked(phase,report,self.recorder.base,2,1,30)
        start=child.manifest['startedAt'];child.reload();child.command('/move',{'action':1})
        for extend in (lambda:child.continue_window(30),lambda:child.revise_procedure(30,'A different procedure must not reset this linked window'),lambda:child.increase_command_budget(100)):
            with self.assertRaisesRegex(RuntimeError,'limits are fixed'):extend()
        reopened=CampaignRecorder(phase);before=len(Handler.calls)
        with self.assertRaisesRegex(RuntimeError,'command budget'):reopened.command('/move',{'action':1})
        with self.assertRaisesRegex(ValueError,'already exists'):
            CampaignRecorder.create_linked(phase,report,self.recorder.base,2,1,30)
        with patch('analysis.record_public_campaign.time.time',return_value=start+31):
            with self.assertRaisesRegex(RuntimeError,'elapsed-time'):reopened.budget()
        self.assertEqual(len(Handler.calls),before);self.assertEqual(reopened.manifest['startedAt'],start)

    def test_linked_rejects_parent_hash_mismatch_and_cumulative_overallocation(self):
        report=self.frozen_parent(historical=True);phase=self.folder.parent/'child/run';before=len(Handler.calls)
        for commands,loads in ((20000,1),(1000,38)):
            with self.assertRaisesRegex(ValueError,'cumulative'):
                CampaignRecorder.create_linked(phase,report,self.recorder.base,commands,loads,30)
        saved=self.folder/'saves'/self.recorder.pointer()['save'];saved.write_bytes(b'changed')
        with self.assertRaisesRegex(ValueError,'checkpoint hash'):
            CampaignRecorder.create_linked(phase,report,self.recorder.base,1000,8,30)
        self.assertFalse(phase.exists());self.assertEqual(len(Handler.calls),before)
        saved.write_bytes(b'original-application-save')
        self.recorder.append(dict(kind='unexpected-parent-mutation'))
        with self.assertRaisesRegex(ValueError,'journal hash'):
            CampaignRecorder.create_linked(phase,report,self.recorder.base,1000,8,30)

    def test_linked_reopen_rechecks_frozen_parent_artifacts(self):
        report=self.frozen_parent();phase=self.folder.parent/'child/run'
        CampaignRecorder.create_linked(phase,report,self.recorder.base,5,1,30)
        self.recorder.append(dict(kind='unexpected-parent-mutation'))
        with self.assertRaisesRegex(ValueError,'parent artifact hash changed'):CampaignRecorder(phase)

    def test_recorded_save_and_reload_errors_preserve_full_http_responses(self):
        import urllib.request,urllib.error
        self.recorder.create_game();saved=self.recorder.save();raw=b'error-body'*200
        urls=[('/api/games/game-1/save',409,None),('/api/games/load',400,b'original-application-save')]
        for path,status,body in urls:
            wire_path=path+('?currentGameId=game-1' if path=='/api/games/load' else '')
            Handler.failures={wire_path:(status,raw)};before=len(Handler.calls)
            with self.assertRaises(urllib.error.HTTPError) as caught:
                self.recorder.recorded_urlopen(urllib.request.Request(self.recorder.base+path,data=body))
            self.assertEqual(caught.exception.code,status);self.assertEqual(caught.exception.read(),raw);caught.exception.close()
            self.assertEqual(len(Handler.calls),before+1)
            self.assertEqual(Handler.calls[-1][1],wire_path)
        self.assertEqual(sum(e['kind']=='reload-intent' for e in self.recorder.events()),1)
        self.assertEqual(sum(e['kind']=='save-intent' for e in self.recorder.events()),2)

    def test_recorded_urlopen_respects_request_data_override_and_method(self):
        import urllib.request
        self.recorder.create_game();url=self.recorder.base+'/api/games/game-1/move'
        for req in (urllib.request.Request(url),urllib.request.Request(url,data=b'{"action":1}',method='POST')):
            with self.recorder.recorded_urlopen(req,b'{"action":3}') as response:
                self.assertEqual(json.loads(response.read())['echo'],{'action':3})
            self.assertEqual(Handler.calls[-1][0],'POST')
        with self.recorder.recorded_urlopen(urllib.request.Request(url,method='GET'),b'ignored') as response:
            self.assertEqual(response.status,200)
        self.assertEqual(Handler.calls[-1][0],'GET')

    def test_controller_scene_observation_retains_exact_latest_response(self):
        self.recorder.create_game()
        url = self.recorder.base + '/api/games/game-1/scene'
        with self.recorder.recorded_urlopen(url) as response:
            raw = response.read()
        retained = (self.recorder.folder / 'latest-scene.json').read_bytes()
        event = self.recorder.events()[-1]
        self.assertEqual(retained, raw)
        self.assertEqual(event['latestScene'], 'latest-scene.json')
        self.assertEqual(event['sha256'], hashlib.sha256(retained).hexdigest())
        self.assertEqual(list(self.recorder.folder.glob('.latest-scene.*.tmp')), [])

    def test_save_query_cannot_bypass_save_budget_and_final_observation_is_readonly(self):
        self.recorder.create_game()
        for suffix in ('/save','/save?ignored=1'):
            with self.recorder.recorded_urlopen(self.recorder.base+'/api/games/game-1'+suffix) as response:
                self.assertEqual(response.read(),b'original-application-save')
        self.assertEqual(sum(e['kind']=='save-intent' for e in self.recorder.events()),2)
        self.recorder.manifest['profile']['maxCommands']=3
        before=len(Handler.calls)
        with self.assertRaisesRegex(RuntimeError,'command budget'):self.recorder.save()
        with self.assertRaisesRegex(RuntimeError,'command budget'):self.recorder.observe()
        self.assertEqual(len(Handler.calls),before)
        self.assertEqual(self.recorder.observe(final=True)['state']['area'],4)
        with patch('analysis.record_public_campaign.time.time',return_value=self.recorder.manifest['startedAt']+301):
            self.assertEqual(self.recorder.observe(final=True)['state']['area'],4)
        self.assertEqual(sum(e['kind'] in ('create-intent','command-intent','save-intent','reload-intent') for e in self.recorder.events()),3)

    def test_linked_checkpoint_and_identity_must_be_bound_to_frozen_journal(self):
        report=self.frozen_parent();original_report=report.read_text();manifest=self.folder/'manifest.json';original_manifest=manifest.read_text()
        values=json.loads(original_report);source=self.folder/'saves'/values['checkpoint']['save']
        alias=self.folder/'saves'/'unrecorded.sav';alias.write_bytes(source.read_bytes())
        values['checkpoint']['save']=alias.name;report.write_text(json.dumps(values))
        with self.assertRaisesRegex(ValueError,'actual recorded save'):
            CampaignRecorder.linked_parent(report)
        report.write_text(original_report)
        changed=json.loads(original_manifest);changed['profile']['difficulty']=1;manifest.write_text(json.dumps(changed))
        with self.assertRaisesRegex(ValueError,'identity'):
            CampaignRecorder.linked_parent(report)
        manifest.write_text(original_manifest)
        changed=json.loads(original_report);changed['attributes']=[20,20,20,20];report.write_text(json.dumps(changed))
        with self.assertRaisesRegex(ValueError,'identity'):
            CampaignRecorder.linked_parent(report)
        report.write_text(original_report)
        changed=json.loads(original_manifest);changed['profile']['fixedClock']='1994-08-07T14:22:09+00:00';manifest.write_text(json.dumps(changed))
        with self.assertRaisesRegex(ValueError,'fixed clock'):
            CampaignRecorder.linked_parent(report)

    def test_recorded_transport_second_instance_sends_and_records_only_once(self):
        import urllib.request
        self.recorder.create_game();before=len(Handler.calls)
        with patch.object(urllib.request,'urlopen',self.recorder.recorded_urlopen):
            reopened=CampaignRecorder(self.folder)
            request=urllib.request.Request(self.recorder.base+'/api/games/game-1/move',data=b'{"action":1}')
            with reopened.recorded_urlopen(request) as response:self.assertEqual(response.status,200)
        self.assertEqual(len(Handler.calls),before+1)
        self.assertEqual(sum(e['kind']=='command-intent' for e in self.recorder.events()),1)

    def test_recorded_transport_preserves_error_status_full_body_and_budget_failure(self):
        import urllib.request,urllib.error
        self.recorder.create_game();path='/api/games/game-1/rejected';raw=b'x'*1500
        for status in (400,409):
            Handler.failures={path:(status,raw)};before=len(Handler.calls)
            with self.assertRaises(urllib.error.HTTPError) as caught:
                self.recorder.recorded_urlopen(urllib.request.Request(self.recorder.base+path,data=b'{}'))
            self.assertEqual(caught.exception.code,status);self.assertEqual(caught.exception.read(),raw);caught.exception.close()
            self.assertEqual(len(Handler.calls),before+1)
        self.assertEqual(sum(e['kind']=='command-intent' for e in self.recorder.events()),2)
        with patch.object(self.recorder,'budget',side_effect=RuntimeError('budget exhausted')):
            with self.assertRaisesRegex(RuntimeError,'budget exhausted'):
                self.recorder.recorded_urlopen(urllib.request.Request(self.recorder.base+path,data=b'{}'))



class OriginalItemFlowTest(unittest.TestCase):
    @staticmethod
    def state(hand=0, menu=None, death=None):
        return dict(area=20, bag=[dict(handle=42,name='Amulet')],
                    equipment=[dict(slot=7,handle=hand,name='Free hand')],useMenu=menu or [],
                    deathReason=death,story=None,casting=None,spellChoice=None,ending=None,
                    message='',health=14,maximumHealth=14)

    def test_transfers_occupied_hand_then_selects_current_original_menu(self):
        calls=[];ready=self.state(hand=42,menu=[dict(handle=42,selectionIndex=7,enabled=True)])
        responses=[self.state(),ready]
        def send(path,body):calls.append((path,body));return responses.pop(0)
        observed,index=prepare_original_item_use(send,'/api/games/g',self.state(hand=12),42)
        self.assertIs(observed,ready);self.assertEqual(index,7)
        self.assertEqual(calls,[('/api/games/g/items/transfer',dict(handle=12,destination='bag')),
                                ('/api/games/g/items/transfer',dict(handle=42,destination='hand'))])

    def test_existing_menu_selection_needs_no_transfer_and_disabled_entry_stays_disabled(self):
        for enabled in (True,False):
            state=self.state(menu=[dict(handle=42,selectionIndex=17,enabled=enabled)])
            send=lambda *args:self.fail('An existing menu item must not be moved')
            if enabled:self.assertEqual(prepare_original_item_use(send,'/api/games/g',state,42),(state,17))
            else:
                with self.assertRaisesRegex(AssertionError,'disabled'):
                    prepare_original_item_use(send,'/api/games/g',state,42)

    def test_transfer_death_or_refusal_does_not_issue_another_action(self):
        for outcome in ('death','occupied'):
            calls=[]
            def send(path,body):
                calls.append(body)
                return self.state(hand=12,death='Killed by a Thief' if outcome=='death' else None)
            if outcome=='death':
                state,index=prepare_original_item_use(send,'/api/games/g',self.state(hand=12),42)
                self.assertEqual(state['deathReason'],'Killed by a Thief');self.assertIsNone(index)
            else:
                with self.assertRaisesRegex(AssertionError,'did not empty'):
                    prepare_original_item_use(send,'/api/games/g',self.state(hand=12),42)
            self.assertEqual(calls,[dict(handle=12,destination='bag')])

    def test_transfer_context_uses_before_ownership_and_preserves_gameplay(self):
        data=bytearray(65536);struct.pack_into('<H',data,0x4dea,100)
        data[0x4ebd]=0xff;data[0x3d84:0x3d86]=bytes((21,37))
        player=bytearray(120);struct.pack_into('<H',player,108,102)
        bag=bytearray(45);bag[0]=16;bag[9]=128;struct.pack_into('<HH',bag,36,1,1)
        struct.pack_into('<H',bag,43,42)
        state=dict(data=data.hex(),records={'100':player.hex(),'102':bag.hex(),'42':bytes(22).hex()})
        original=json.dumps(state,sort_keys=True)
        context=inventory_transfer_context(state,dict(handle=42,destination='hand'))
        prepared=apply_inventory_transfer_context(state,context['before'])
        raw=bytes.fromhex(prepared['data'])
        self.assertEqual(struct.unpack_from('<H',raw,0x4b6f)[0],102)
        self.assertEqual(struct.unpack_from('<H',raw,0x4156)[0],7)
        self.assertEqual(struct.unpack_from('<H',raw,0x4ebc)[0],1)
        self.assertEqual(raw[0x3d84:0x3d86],data[0x3d84:0x3d86])
        # Public expected-post projection uses the saved before context, not new ownership.
        after=dict(state,records={'100':bytes(120).hex(),'102':bag.hex(),'42':bytes(22).hex()})
        projected=apply_inventory_transfer_context(after,context['after'])
        self.assertEqual(bytes.fromhex(projected['data'])[0x4b6f:0x4b71],struct.pack('<H',102))
        self.assertEqual(projected['records'],after['records'])
        for offset in (0x98,0x4d8c,0x4ebc,0x3d84,0x4eb2):self.assertNotIn(offset,context['after'])
        self.assertEqual(json.dumps(state,sort_keys=True),original)
        with self.assertRaisesRegex(ValueError,'uint16'):
            inventory_transfer_context(state,dict(handle=True,destination='hand'))
        no_bag=dict(state,records=dict(state['records']))
        empty_player=bytearray(player);struct.pack_into('<H',empty_player,108,0)
        no_bag['records']['100']=empty_player.hex()
        with self.assertRaisesRegex(NotImplementedError,'without an actual bag'):
            inventory_transfer_context(no_bag,dict(handle=42,destination='hand'))

    def test_transfer_outcome_is_pre_scheduler_and_bound_to_actual_request(self):
        data=bytearray(65536);struct.pack_into('<H',data,0x4dea,100)
        player=bytearray(120);struct.pack_into('<H',player,108,102)
        bag=bytearray(50);bag[9]=128;struct.pack_into('<HH',bag,36,2,2);struct.pack_into('<HH',bag,43,41,0)
        struct.pack_into('<H',bag,48,42)
        before=dict(data=data.hex(),records={'100':player.hex(),'102':bag.hex(),'42':bytes(22).hex()})
        context=inventory_transfer_context(before,dict(handle=42,destination='hand'))
        tail=dict(handle=42,destination='hand',reachedUiTail=True,sourceOwner=102,sourceCount=1,fromHand=False,targetIsIcon=False)
        projected=inventory_transfer_after_context(context,tail)
        self.assertEqual(struct.unpack_from('<H',projected[0x4b60],13)[0],0)
        # Final callback state/count is deliberately not an argument to this reducer.
        self.assertEqual(struct.unpack_from('<H',projected[0x4914])[0],65535)
        for changed in (dict(tail,handle=41),dict(tail,sourceOwner=999),dict(tail,sourceCount=-1)):
            with self.assertRaises(ValueError):inventory_transfer_after_context(context,changed)
        early=inventory_transfer_after_context(context,dict(tail,reachedUiTail=False))
        self.assertEqual(early[0x4b60],context['before'][0x4b60])
        self.assertEqual(early[0x4914],context['before'][0x4914])

    def test_transfer_comparator_keeps_logical_refs_viewport_and_heap_strict(self):
        from analysis import campaign_route_rules as rules
        import subprocess
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        function=next(n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef) and n.name=='_compare_public_step')
        data=bytearray(65536);struct.pack_into('<H',data,0x4dea,100)
        player=bytearray(120);player[9]=128;struct.pack_into('<HH',player,36,15,15);struct.pack_into('<H',player,108,102)
        bag=bytearray(45);bag[9]=128;struct.pack_into('<HH',bag,36,1,1);struct.pack_into('<H',bag,43,42)
        state=dict(data=data.hex(),records={'100':player.hex(),'102':bag.hex(),'42':bytes(22).hex()},nextHandle=104)
        inputs=dict(handle=42,destination='hand');context=inventory_transfer_context(state,inputs)
        tail=dict(handle=42,destination='hand',reachedUiTail=True,sourceOwner=102,sourceCount=0,fromHand=False,targetIsIcon=False)
        post=apply_inventory_transfer_context(state,inventory_transfer_after_context(context,tail))
        response=dict(state=post,result=0,messages=[],randomDraws=[],unsupported=None,evidenceReads=[],inventoryTransferTail=tail)
        namespace=vars(rules).copy();namespace.update(ANALYSIS=Path(__file__).resolve().parent,
            test_now='1993-08-07T14:22:09+00:00',json=json,subprocess=subprocess,step_comparison_diagnostic={})
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-transfer-comparator>','exec'),namespace)
        for change,error in ((None,None),('row','gameplay-data mismatch'),('viewport','gameplay-data mismatch'),
                             ('heap','logical-container mismatch'),('public-owner','logical-record mismatch'),('selection','gameplay-data mismatch')):
            native=json.loads(json.dumps(response));public=rules.AnimationClockState(json.loads(json.dumps(state)),None)
            public.inventory_transfer_tail=tail
            raw=bytearray.fromhex(native['state']['data'])
            if change=='selection':struct.pack_into('<H',raw,0x4b6d,65534)
            if change=='row':raw[0x4b6f]^=1
            if change=='viewport':raw[0x3d84]^=1
            native['state']['data']=raw.hex()
            if change=='heap':
                altered=bytearray(bag);altered[20]^=1;native['state']['records']['102']=altered.hex()
            if change=='public-owner':
                altered=bytearray(player);struct.pack_into('<H',altered,108,0);public['records']['100']=altered.hex()
            outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in (native,response)]
            with self.subTest(change=change),patch.object(subprocess,'run',side_effect=driver_outputs(outputs)):
                if error:
                    with self.assertRaisesRegex(AssertionError,error):
                        namespace['_compare_public_step']('inventory-transfer',inputs,state,expected_state=public)
                else:
                    result=namespace['_compare_public_step']('inventory-transfer',inputs,state,expected_state=public)
                    self.assertEqual(result['status'],'native-managed-public-match')
                    self.assertIn('Tier B public Win16-context projection',result['inputContext'])

    def test_public_use_comparator_rejects_partial_initial_or_unlabelled_target(self):
        from analysis import campaign_route_rules as rules
        import subprocess
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        function=next(n for n in ast.parse(source).body if isinstance(n,ast.FunctionDef) and n.name=='_compare_public_step')
        state=dict(data=bytes(65536).hex(),records={},nextHandle=0x6000)
        response=dict(state=state,result=0,messages=[],randomDraws=[],unsupported=None,evidenceReads=[])
        namespace=vars(rules).copy();namespace.update(ANALYSIS=Path(__file__).resolve().parent,
            test_now='1993-08-07T14:22:09+00:00',json=json,subprocess=subprocess,step_comparison_diagnostic={},
            prepare_target_comparison_state=lambda operation,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<public-use-contract>','exec'),namespace)
        whole=dict(name='original-wm-command-use',wholeInitialCommand=True,wholeNativeCommand=True)
        cases=((dict(name='original-item-selection-dispatch',wholeNativeCommand=False),False,'initial WM_COMMAND'),
               (whole,False,None),(whole,True,'explicitly partial'),
               (dict(whole,wholeTargetLifecycle=False),True,None))
        for contract,target,error in cases:
            native=dict(response,oracleContract=contract)
            outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in (native,response)]
            inputs=dict(selectionIndex=7)
            if target:inputs['target']=[1,1]
            with self.subTest(contract=contract,target=target),patch.object(subprocess,'run',side_effect=driver_outputs(outputs)):
                if error:
                    with self.assertRaisesRegex(AssertionError,error):namespace['_compare_public_step']('item-use-command',inputs,state)
                else:self.assertEqual(namespace['_compare_public_step']('item-use-command',inputs,state)['oracleContract'],contract)

    def test_campaign_compares_each_explicit_transfer_before_original_selection(self):
        source=Path(__file__).with_name('check_dungeon_entry_http.py').read_text()
        functions=[node for node in ast.parse(source).body if isinstance(node,ast.FunctionDef)
                   and node.name in ('transfer_item_and_compare','use_original_item_and_compare')]
        prefix='/api/games/g';calls=[];comparisons=[];dev=[]
        ready=self.state(hand=42,menu=[dict(handle=42,selectionIndex=7,enabled=True)])
        def request(path,body=None):
            calls.append((path,body))
            if path.endswith('/step-state'):
                result=dict(stage=len(dev));dev.append(result);return dict(state=result)
            if path==prefix:return dict(state=self.state())
            if path.endswith('/items/transfer'):return ready
            if path.endswith('/items/use'):return self.state()
            self.fail('Unexpected public action '+path)
        def compare(operation,inputs,before,**kwargs):
            comparisons.append((operation,inputs,before,kwargs['expected_state']))
            return dict(status='native-managed-public-match',randomDraws=0,
                        oracleContract=dict(name='original-wm-command-use',wholeInitialCommand=True,wholeNativeCommand=True))
        namespace=dict(http_request=request,prepare_original_item_use=prepare_original_item_use,
                       compare_public_step=compare,death_comparisons=[],test_now='1993-08-07T14:22:09+00:00',
                       checkpoint_floor=lambda *args:None)
        exec(compile(ast.Module(body=functions,type_ignores=[]),'<actual-public-item-flow>','exec'),namespace)
        with contextlib.redirect_stdout(io.StringIO()):namespace['use_original_item_and_compare'](prefix,42)
        mutations=[(path,body) for path,body in calls if body is not None]
        self.assertEqual(mutations,[(prefix+'/items/transfer',dict(handle=42,destination='hand')),
                                    (prefix+'/items/use',dict(selectionIndex=7))])
        self.assertEqual([c[0] for c in comparisons],['inventory-transfer','item-use-command'])
        self.assertEqual([(c[2]['stage'],c[3]['stage']) for c in comparisons],[(0,1),(2,3)])
        self.assertFalse(any(path.endswith('/scene') for path,_ in calls))


if __name__ == '__main__':
    unittest.main()
