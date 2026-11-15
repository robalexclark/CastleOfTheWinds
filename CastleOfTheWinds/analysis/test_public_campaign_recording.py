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
from analysis.campaign_route_rules import inventory_transfer_context, apply_inventory_transfer_context


PROFILE = {
    'attributes': [72, 50, 50, 50], 'female': False, 'startingSpell': 0,
    'difficulty': 0, 'fixedClock': '1993-08-07T14:22:09+00:00',
    'maxReloads': 1, 'maxCommands': 20, 'maxSeconds': 300,
}


class Handler(BaseHTTPRequestHandler):
    calls = []

    def log_message(self, *args):
        pass

    def respond(self, content, content_type='application/json'):
        data = json.dumps(content).encode() if content_type == 'application/json' else content
        self.send_response(200)
        self.send_header('Content-Type', content_type)
        self.send_header('Content-Length', str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_POST(self):
        data = self.rfile.read(int(self.headers['Content-Length']))
        self.calls.append(('POST', self.path, data))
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
        elif self.path == '/api/games/load':
            self.respond({'id': f'game-{len(self.calls)}', 'state': {'area': 5}})
        else:
            self.respond({'area': 4, 'echo': json.loads(data)})

    def do_GET(self):
        self.calls.append(('GET', self.path, b''))
        if self.path.endswith('/save'):
            self.respond(b'original-application-save', 'application/octet-stream')
        else:
            self.respond({'id': 'game-1', 'state': {'area': 4}, 'scene': self.path.endswith('/scene')})


class RecorderTest(unittest.TestCase):
    def setUp(self):
        Handler.calls = []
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
        post=apply_inventory_transfer_context(state,context['after'])
        response=dict(state=post,result=0,messages=[],randomDraws=[],unsupported=None,evidenceReads=[])
        namespace=vars(rules).copy();namespace.update(ANALYSIS=Path(__file__).resolve().parent,
            test_now='1993-08-07T14:22:09+00:00',json=json,subprocess=subprocess,step_comparison_diagnostic={})
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-transfer-comparator>','exec'),namespace)
        for change,error in ((None,None),('row','gameplay-data mismatch'),('viewport','gameplay-data mismatch'),
                             ('heap','logical-container mismatch'),('public-owner','logical-record mismatch')):
            native=json.loads(json.dumps(response));public=json.loads(json.dumps(state))
            raw=bytearray.fromhex(native['state']['data']);struct.pack_into('<H',raw,0x4b6d,65534)
            if change=='row':raw[0x4b6f]^=1
            if change=='viewport':raw[0x3d84]^=1
            native['state']['data']=raw.hex()
            if change=='heap':
                altered=bytearray(bag);altered[20]^=1;native['state']['records']['102']=altered.hex()
            if change=='public-owner':
                altered=bytearray(player);struct.pack_into('<H',altered,108,0);public['records']['100']=altered.hex()
            outputs=[subprocess.CompletedProcess([],0,stdout=json.dumps(v)) for v in (native,response)]
            with self.subTest(change=change),patch.object(subprocess,'run',side_effect=outputs):
                if error:
                    with self.assertRaisesRegex(AssertionError,error):
                        namespace['_compare_public_step']('inventory-transfer',inputs,state,expected_state=public)
                else:
                    result=namespace['_compare_public_step']('inventory-transfer',inputs,state,expected_state=public)
                    self.assertEqual(result['status'],'native-managed-public-match')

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
                        oracleContract=dict(name='original-item-selection-dispatch'))
        namespace=dict(http_request=request,prepare_original_item_use=prepare_original_item_use,
                       compare_public_step=compare,death_comparisons=[],test_now='1993-08-07T14:22:09+00:00',
                       checkpoint_floor=lambda *args:None)
        exec(compile(ast.Module(body=functions,type_ignores=[]),'<actual-public-item-flow>','exec'),namespace)
        with contextlib.redirect_stdout(io.StringIO()):namespace['use_original_item_and_compare'](prefix,42)
        mutations=[(path,body) for path,body in calls if body is not None]
        self.assertEqual(mutations,[(prefix+'/items/transfer',dict(handle=42,destination='hand')),
                                    (prefix+'/items/use',dict(selectionIndex=7))])
        self.assertEqual([c[0] for c in comparisons],['inventory-transfer','item-use-selection'])
        self.assertEqual([(c[2]['stage'],c[3]['stage']) for c in comparisons],[(0,1),(2,3)])
        self.assertFalse(any(path.endswith('/scene') for path,_ in calls))


if __name__ == '__main__':
    unittest.main()
