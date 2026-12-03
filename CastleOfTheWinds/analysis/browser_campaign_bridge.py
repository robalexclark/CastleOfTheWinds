"""Loopback bridge between the browser and a CampaignRecorder."""
import argparse
import hashlib
import json
import os
import subprocess
import threading
import urllib.parse
import urllib.request
import urllib.error
from pathlib import Path
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

if __package__:
    from .record_public_campaign import CampaignRecorder, RecordedRequestError, campaign_protocol_binding, canonical, durable_write
    from .campaign_route_rules import native_comparison_clock_matches
else:
    from record_public_campaign import CampaignRecorder, RecordedRequestError, campaign_protocol_binding, canonical, durable_write
    from campaign_route_rules import native_comparison_clock_matches


class BrowserCampaignBridge(ThreadingHTTPServer):
    def __init__(self, recorder, address=('127.0.0.1', 0)):
        self.recorder = recorder
        self.request_lock = threading.RLock()
        self.journal_lock = threading.RLock()
        for name in ('append', 'pointer', 'budget', 'events', '_checked_events'):
            original = getattr(recorder, name)
            def synchronized(*args, _original=original, **kwargs):
                with self.journal_lock:
                    return _original(*args, **kwargs)
            setattr(recorder, name, synchronized)
        super().__init__(address, BrowserCampaignHandler)


def classify_death(recorder):
    evidence = recorder.folder / 'unclassified-death.json'
    if not evidence.exists():
        raise ValueError('No recorded death awaits comparison')
    evidence_hash = hashlib.sha256(evidence.read_bytes()).hexdigest()
    project = Path(__file__).resolve().parents[1]
    failure = recorder.folder / ('death-' + evidence_hash + '-failure.json')
    environment = os.environ | {'CASTLE_HTTP_BASE': recorder.base,
                                 'COTW_TEST_NOW': recorder.manifest['profile']['fixedClock'],
                                 'COTW_STEP_FAILURE_PATH': str(failure)}
    process = subprocess.run([str(project / 'analysis/venv/bin/python'),
                              str(project / 'analysis/check_dungeon_entry_http.py'),
                              '--compare-recorded-death', str(evidence)], cwd=project,
                             capture_output=True, text=True, env=environment)
    if process.returncode:
        raise RuntimeError('Native death comparison failed: ' + (process.stderr or process.stdout)[-1000:])
    result = json.loads(process.stdout.strip().splitlines()[-1])
    if result.get('status') != 'native-managed-public-match':
        raise RuntimeError('Death comparison did not establish native, managed and public parity')
    result_path = recorder.folder / ('death-' + evidence_hash + '-comparison.json')
    durable_write(result_path, canonical(result), exclusive=True)
    recorder.append({'kind': 'death-comparison', 'evidenceSha256': evidence_hash,
                     'resultSha256': hashlib.sha256(result_path.read_bytes()).hexdigest(),
                     'status': result['status']})
    archived = recorder.folder / ('death-' + evidence_hash + '.json')
    if archived.exists():
        raise RuntimeError('Death evidence archive already exists')
    evidence.rename(archived)
    return result


class BrowserCampaignHandler(BaseHTTPRequestHandler):
    def do_GET(self):
        self.dispatch()

    def do_POST(self):
        self.dispatch()

    def dispatch(self):
        if urllib.parse.urlsplit(self.path).path.endswith('/rest/interrupt'):
            self.dispatch_recorded()
        else:
            with self.server.request_lock:
                self.dispatch_recorded()

    def dispatch_recorded(self):
        recorder = self.server.recorder
        parsed = urllib.parse.urlsplit(self.path)
        path = parsed.path
        body = self.rfile.read(int(self.headers.get('Content-Length', '0')))
        try:
            pointer = recorder.pointer()
            if self.command == 'POST' and path == '/__bridge/classify-death':
                raw, status, content_type = canonical(classify_death(recorder)), 200, 'application/json'
            elif self.command == 'POST' and (recorder.folder / 'unclassified-death.json').exists():
                raise RuntimeError('A recorded death requires native comparison before gameplay continues')
            elif self.command == 'POST' and path == '/__bridge/import-ancestor':
                selection = json.loads(body)
                result = recorder.import_ancestor(selection['report'], selection['save'], selection['reason'])
                raw, status, content_type = canonical(result), 200, 'application/json'
            elif self.command == 'POST' and path == '/api/games':
                expected = {key: recorder.manifest['profile'][key] for key in
                            ('attributes', 'female', 'startingSpell', 'difficulty')}
                if json.loads(body) != expected:
                    raise ValueError('Browser character differs from the registered profile')
                raw = canonical(recorder.create_game())
                status, content_type = 200, 'application/json'
            elif self.command == 'POST' and path == '/api/games/load':
                current = urllib.parse.parse_qs(parsed.query).get('currentGameId')
                if current and current != [pointer['sessionId']]:
                    raise ValueError('Load refers to a different session')
                result = recorder.reload_recorded_bytes(body, 'browser load', retain_live_context=bool(current))
                raw, status, content_type = canonical(result), 200, 'application/json'
            elif pointer and self.command == 'GET' and path == f"/api/games/{pointer['sessionId']}/save":
                saved = recorder.save()
                raw = (recorder.folder / 'saves' / saved['name']).read_bytes()
                status, content_type = 200, 'application/octet-stream'
            elif pointer and self.command == 'POST' and path.startswith(f"/api/games/{pointer['sessionId']}/"):
                suffix = path[len(f"/api/games/{pointer['sessionId']}"):]
                action = json.loads(body or b'{}')
                before = None
                if suffix != '/rest/interrupt':
                    snapshot_status, snapshot = recorder.request('GET', f"/__dev/games/{pointer['sessionId']}/step-state")
                    if snapshot_status != 200:
                        raise RuntimeError('Native comparison state is unavailable before this action')
                    before = json.loads(snapshot)
                status, raw = recorder.command(suffix, action, raw_response=True)
                if status == 200 and suffix not in ('/rest/interrupt', '/scores') and json.loads(raw).get('deathReason') not in (None, '', 'A Total Winner'):
                    after_status, after = recorder.request('GET', f"/__dev/games/{pointer['sessionId']}/step-state")
                    evidence = {'path': path, 'input': action, 'before': before,
                                'after': json.loads(after) if after_status == 200 else None,
                                'afterStatus': after_status, 'publicResponse': json.loads(raw)}
                    evidence_bytes = canonical(evidence)
                    durable_write(recorder.folder / 'unclassified-death.json', evidence_bytes, exclusive=True)
                    recorder.append({'kind': 'unclassified-death', 'path': path,
                                     'sha256': hashlib.sha256(evidence_bytes).hexdigest()})
                content_type = 'application/json'
            elif pointer and self.command == 'GET' and path in (f"/api/games/{pointer['sessionId']}", f"/api/games/{pointer['sessionId']}/scene"):
                recorder.budget()
                recorder.append({'kind': 'observe-intent', 'method': 'GET', 'path': path})
                status, raw = recorder.request('GET', self.path)
                observation = {'kind': 'observe-result', 'status': status, 'bytes': len(raw),
                               'sha256': hashlib.sha256(raw).hexdigest()}
                if status == 200 and path.endswith('/scene'):
                    temporary = recorder.folder / f'.latest-scene.{threading.get_ident()}.tmp'
                    try:
                        durable_write(temporary, raw, exclusive=True)
                        os.replace(temporary, recorder.folder / 'latest-scene.json')
                    finally:
                        temporary.unlink(missing_ok=True)
                    observation['latestScene'] = 'latest-scene.json'
                recorder.append(observation)
                content_type = 'application/json'
            elif self.command == 'GET':
                request = urllib.request.Request(recorder.base + self.path)
                try:
                    response = recorder._urlopen(request, timeout=30)
                except urllib.error.HTTPError as error:
                    response = error
                with response:
                    status, raw = response.status, response.read()
                    content_type = response.headers.get('Content-Type', 'application/octet-stream')
            else:
                raise ValueError('Unsupported browser request')
        except RecordedRequestError as error:
            status, raw, content_type = error.status, error.raw, 'application/json'
        except (ValueError, RuntimeError, KeyError, TypeError) as error:
            status, raw, content_type = 409, canonical({'message': str(error)}), 'application/json'
        self.send_response(status)
        self.send_header('Content-Type', content_type)
        self.send_header('Content-Length', str(len(raw)))
        self.end_headers()
        self.wfile.write(raw)


def create_browser_run(run, base, board, case):
    project = Path(board).resolve().parents[2]
    document = json.loads(Path(board).read_text())['protocol']
    files = [project / name for name in document['controller']['files']]
    binding = campaign_protocol_binding(board, case, files)
    if Path(run).resolve() != Path(binding['runDirectory']).resolve():
        raise ValueError('Run directory differs from frozen campaign case')
    parent_spec = binding.get('continuationParent')
    if parent_spec is None:
        spec, limits = binding['profile'], binding['budgets']
        profile = dict(attributes=spec['attributes'], female=spec['female'], startingSpell=spec['startingSpell'],
                       difficulty=binding['difficulty'], fixedClock=spec.get('localDateTime', spec.get('fixedClock')),
                       maxCommands=limits['recordedIntents'], maxReloads=limits['loads'], maxSeconds=limits['executionSeconds'])
    else:
        parent = CampaignRecorder.sealed_protocol_parent(parent_spec)
        profile = parent['parent'].manifest['profile']
    CampaignRecorder.validate_base(base)
    with urllib.request.urlopen(base.rstrip('/') + '/__dev/step-config', timeout=5) as response:
        host = json.load(response)
    if not native_comparison_clock_matches(host, profile['fixedClock']):
        raise RuntimeError('The server clock does not match the registered native comparison clock')
    assembly, episode = host.get('assemblyPath'), host.get('episode1Path')
    expected_assembly = (project / 'bin/Release/net10.0/CastleOfTheWinds.dll').resolve()
    if (not isinstance(assembly, str) or not Path(assembly).is_absolute() or
            Path(assembly).resolve() != expected_assembly or
            str(Path(assembly).resolve()) not in binding['files'] or
            not isinstance(episode, str) or not Path(episode).is_absolute() or
            Path(episode).name.upper() != 'CASTLE1.EXE' or
            binding['files'].get(str(Path(episode).resolve())) != host.get('episode1Sha256') or
            not host.get('episode1Sha256') or assembly == episode):
        raise RuntimeError('The server executable identities do not match the frozen campaign candidate')
    if parent_spec is None:
        return CampaignRecorder.create(Path(run), profile, base, binding)
    return CampaignRecorder.create_protocol_continuation(Path(run), profile, base, binding)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('run', help='Registered campaign recorder directory')
    parser.add_argument('--protocol-board', type=Path, help='Frozen board for a fresh browser run or sealed continuation')
    parser.add_argument('--case-id', help='Case in the frozen board')
    parser.add_argument('--base', help='Loopback game server for the registered run')
    args = parser.parse_args()
    if any((args.protocol_board, args.case_id, args.base)) and not all((args.protocol_board, args.case_id, args.base)):
        parser.error('--protocol-board, --case-id and --base are required together')
    recorder = (create_browser_run(args.run, args.base, args.protocol_board, args.case_id)
                if args.protocol_board else CampaignRecorder(args.run))
    status, raw = recorder.request('GET', '/__dev/step-config')
    if status != 200 or not native_comparison_clock_matches(json.loads(raw), recorder.manifest['profile']['fixedClock']):
        raise RuntimeError('The server clock does not match the registered native comparison clock')
    recorder.begin_execution()
    server = None
    try:
        server = BrowserCampaignBridge(recorder)
        print(f'Browser campaign available at http://127.0.0.1:{server.server_port}/play.html', flush=True)
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        if server is not None:
            server.server_close()
        recorder.end_execution()


if __name__ == '__main__':
    main()
