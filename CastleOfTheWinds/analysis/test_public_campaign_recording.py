"""Small local HTTP contract tests for record_public_campaign.py."""
import hashlib
import json
import tempfile
import threading
import unittest
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from unittest.mock import patch

from analysis.record_public_campaign import CampaignRecorder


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


if __name__ == '__main__':
    unittest.main()
