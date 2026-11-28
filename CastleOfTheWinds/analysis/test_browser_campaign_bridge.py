import json
import tempfile
import threading
import unittest
import urllib.request
from pathlib import Path
from unittest.mock import Mock, patch

if __package__:
    from .browser_campaign_bridge import BrowserCampaignBridge, classify_death
else:
    from browser_campaign_bridge import BrowserCampaignBridge, classify_death


class BrowserCampaignBridgeTest(unittest.TestCase):
    def test_verified_ancestor_import_routes_without_loading(self):
        with tempfile.TemporaryDirectory() as directory:
            recorder=Mock();recorder.folder=Path(directory);recorder.pointer.return_value={'sessionId':'game'}
            recorder.import_ancestor.return_value={'save':'ancestor.sav','sha256':'digest'}
            server=BrowserCampaignBridge(recorder);thread=threading.Thread(target=server.serve_forever,daemon=True);thread.start()
            try:
                body=dict(report='/sealed/report.json',save='deepest.sav',reason='Classified death')
                request=urllib.request.Request('http://127.0.0.1:'+str(server.server_port)+'/__bridge/import-ancestor',
                                               data=json.dumps(body).encode())
                with urllib.request.urlopen(request) as response:self.assertEqual(json.load(response)['save'],'ancestor.sav')
                recorder.import_ancestor.assert_called_once_with(body['report'],body['save'],body['reason'])
                recorder.reload_recorded_bytes.assert_not_called()
            finally:server.shutdown();thread.join();server.server_close()

    def test_creation_command_save_and_reload_are_forwarded_once(self):
        with tempfile.TemporaryDirectory() as directory:
            folder = Path(directory)
            (folder / 'saves').mkdir()
            (folder / 'saves' / 'saved.sav').write_bytes(b'original-save')
            recorder = Mock()
            profile = dict(attributes=[60, 60, 60, 50], female=True, startingSpell=4, difficulty=0)
            recorder.manifest = {'profile': profile}
            recorder.folder = folder
            recorder.pointer.return_value = {'sessionId': 'game'}
            recorder.create_game.return_value = {'id': 'game'}
            recorder.command.return_value = (200, b'{"health":10}')
            recorder.request.return_value = (200, b'{"width":48}')
            recorder.save.return_value = {'name': 'saved.sav'}
            recorder.reload_recorded_bytes.return_value = {'id': 'loaded'}
            append_mock = recorder.append
            server = BrowserCampaignBridge(recorder)
            thread = threading.Thread(target=server.serve_forever, daemon=True)
            thread.start()
            base = 'http://127.0.0.1:' + str(server.server_port)
            def call(path, body=None):
                request = urllib.request.Request(base + path, data=body)
                with urllib.request.urlopen(request) as response:
                    return response.read()
            try:
                self.assertEqual(json.loads(call('/api/games', json.dumps(profile).encode()))['id'], 'game')
                self.assertEqual(json.loads(call('/api/games/game/move', b'{"action":1}'))['health'], 10)
                self.assertEqual(json.loads(call('/api/games/game/scene'))['width'], 48)
                recorder.request.assert_any_call('GET', '/api/games/game/scene')
                observed = [call.args[0]['kind'] for call in append_mock.call_args_list]
                self.assertEqual(observed, ['observe-intent', 'observe-result'])
                self.assertEqual((folder / 'latest-scene.json').read_bytes(), b'{"width":48}')
                saved = call('/api/games/game/save')
                self.assertEqual(saved, b'original-save')
                self.assertEqual(json.loads(call('/api/games/load?currentGameId=game', saved))['id'], 'loaded')
                recorder.create_game.assert_called_once_with()
                recorder.command.assert_called_once_with('/move', {'action': 1}, raw_response=True)
                recorder.save.assert_called_once_with()
                recorder.reload_recorded_bytes.assert_called_once_with(saved, 'browser load', retain_live_context=True)
            finally:
                server.shutdown()
                thread.join()
                server.server_close()

    def test_death_classification_preserves_evidence_and_requires_parity(self):
        with tempfile.TemporaryDirectory() as directory:
            recorder = Mock()
            recorder.folder = Path(directory)
            recorder.base = 'http://127.0.0.1:5080'
            recorder.manifest = {'profile': {'fixedClock': '1993-08-08T14:22:09Z'}}
            evidence = recorder.folder / 'unclassified-death.json'
            original = b'{"path":"/api/games/game/move"}'
            evidence.write_bytes(original)
            with patch(classify_death.__module__ + '.subprocess.run') as run:
                run.return_value = Mock(returncode=1, stderr='native mismatch', stdout='')
                with self.assertRaisesRegex(RuntimeError, 'native mismatch'):
                    classify_death(recorder)
                self.assertEqual(evidence.read_bytes(), original)
                recorder.append.assert_not_called()
                run.return_value = Mock(returncode=0, stdout='{"status":"native-managed-public-match"}\n')
                result = classify_death(recorder)
            self.assertEqual(result['status'], 'native-managed-public-match')
            self.assertFalse(evidence.exists())
            archives = list(recorder.folder.glob('death-*.json'))
            self.assertEqual(len(archives), 2)
            self.assertIn(original, [path.read_bytes() for path in archives])
            self.assertEqual(recorder.append.call_args.args[0]['kind'], 'death-comparison')

    def test_death_captures_state_and_blocks_reload(self):
        with tempfile.TemporaryDirectory() as directory:
            recorder = Mock()
            recorder.folder = Path(directory)
            recorder.pointer.return_value = {'sessionId': 'game'}
            recorder.request.side_effect = [(200, b'{"state":{"clock":1}}'),
                                            (200, b'{"state":{"clock":2}}')]
            recorder.command.return_value = (200, b'{"deathReason":"Killed"}')
            server = BrowserCampaignBridge(recorder)
            thread = threading.Thread(target=server.serve_forever, daemon=True)
            thread.start()
            base = 'http://127.0.0.1:' + str(server.server_port)
            try:
                with urllib.request.urlopen(urllib.request.Request(base + '/api/games/game/move', data=b'{"action":1}')) as response:
                    self.assertEqual(response.status, 200)
                evidence = json.loads((recorder.folder / 'unclassified-death.json').read_text())
                self.assertEqual(evidence['before']['state']['clock'], 1)
                self.assertEqual(evidence['after']['state']['clock'], 2)
                with self.assertRaises(urllib.error.HTTPError) as error:
                    urllib.request.urlopen(urllib.request.Request(base + '/api/games/load', data=b'save'))
                self.assertEqual(error.exception.code, 409)
                error.exception.close()
                recorder.reload_recorded_bytes.assert_not_called()
            finally:
                server.shutdown()
                thread.join()
                server.server_close()

    def test_dismissing_scores_does_not_record_a_second_death(self):
        with tempfile.TemporaryDirectory() as directory:
            recorder = Mock()
            recorder.folder = Path(directory)
            recorder.pointer.return_value = {'sessionId': 'game'}
            recorder.request.return_value = (200, b'{"state":{}}')
            recorder.command.return_value = (200, b'{"deathReason":"Killed"}')
            server = BrowserCampaignBridge(recorder)
            thread = threading.Thread(target=server.serve_forever, daemon=True)
            thread.start()
            try:
                url = f'http://127.0.0.1:{server.server_port}/api/games/game/scores'
                with urllib.request.urlopen(urllib.request.Request(url, data=b'{"action":"done"}')) as response:
                    self.assertEqual(response.status, 200)
                self.assertFalse((recorder.folder / 'unclassified-death.json').exists())
            finally:
                server.shutdown()
                thread.join()
                server.server_close()

    def test_classification_endpoint_returns_comparison_without_fallthrough(self):
        with tempfile.TemporaryDirectory() as directory:
            recorder = Mock()
            recorder.folder = Path(directory)
            recorder.pointer.return_value = {'sessionId': 'game'}
            (recorder.folder / 'unclassified-death.json').write_text('{}')
            server = BrowserCampaignBridge(recorder)
            thread = threading.Thread(target=server.serve_forever, daemon=True)
            thread.start()
            try:
                with patch(classify_death.__module__ + '.classify_death', return_value={'status': 'native-managed-public-match'}) as classify:
                    url = f'http://127.0.0.1:{server.server_port}/__bridge/classify-death'
                    with urllib.request.urlopen(urllib.request.Request(url, data=b'{}')) as response:
                        self.assertEqual(json.load(response)['status'], 'native-managed-public-match')
                    classify.assert_called_once_with(recorder)
            finally:
                server.shutdown()
                thread.join()
                server.server_close()

    def test_winner_is_not_blocked_as_a_death(self):
        with tempfile.TemporaryDirectory() as directory:
            recorder = Mock()
            recorder.folder = Path(directory)
            recorder.pointer.return_value = {'sessionId': 'game'}
            recorder.request.return_value = (200, b'{"state":{}}')
            recorder.command.return_value = (200, b'{"deathReason":"A Total Winner"}')
            server = BrowserCampaignBridge(recorder)
            thread = threading.Thread(target=server.serve_forever, daemon=True)
            thread.start()
            try:
                url = f'http://127.0.0.1:{server.server_port}/api/games/game/story/ending'
                with urllib.request.urlopen(urllib.request.Request(url, data=b'{"result":1}')) as response:
                    self.assertEqual(response.status, 200)
                self.assertFalse((recorder.folder / 'unclassified-death.json').exists())
            finally:
                server.shutdown()
                thread.join()
                server.server_close()

    def test_interrupt_can_arrive_during_rest(self):
        recorder = Mock()
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        recorder.folder = Path(temporary.name)
        recorder.request.return_value = (200, b'{}')
        recorder.pointer.return_value = {'sessionId': 'game'}
        started, interrupted = threading.Event(), threading.Event()
        def command(endpoint, body, *, raw_response):
            if endpoint == '/move':
                started.set()
                if not interrupted.wait(3):
                    raise RuntimeError('Interrupt did not reach the server')
            else:
                self.assertEqual(endpoint, '/rest/interrupt')
                interrupted.set()
            return 200, b'{}'
        recorder.command.side_effect = command
        server = BrowserCampaignBridge(recorder)
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        base = 'http://127.0.0.1:' + str(server.server_port)
        errors = []
        def post(path):
            try:
                with urllib.request.urlopen(urllib.request.Request(base + path, data=b'{}')) as response:
                    self.assertEqual(response.status, 200)
            except Exception as error:
                errors.append(error)
        rest = threading.Thread(target=post, args=('/api/games/game/move',))
        try:
            rest.start()
            self.assertTrue(started.wait(3))
            post('/api/games/game/rest/interrupt')
            rest.join(3)
            self.assertFalse(rest.is_alive())
            self.assertEqual(errors, [])
        finally:
            interrupted.set()
            rest.join(3)
            server.shutdown()
            thread.join()
            server.server_close()


if __name__ == '__main__':
    unittest.main()
