"""Record a bounded Episode I playthrough through the public HTTP API.

The server must be started separately with COTW_TEST_NOW set to the manifest's
fixedClock. This tool never chooses a tactic or modifies a game state directly.
"""
import argparse
import hashlib
import json
import os
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

MAX_CONTINUATION_SECONDS = 7200
MAX_AMENDED_COMMANDS = 20000


def canonical(value):
    return json.dumps(value, sort_keys=True, separators=(',', ':')).encode('utf-8')


def durable_write(path, data, exclusive=False):
    flags = os.O_WRONLY | os.O_CREAT | (os.O_EXCL if exclusive else os.O_TRUNC)
    descriptor = os.open(path, flags, 0o600)
    try:
        with os.fdopen(descriptor, 'wb') as file:
            file.write(data)
            file.flush()
            os.fsync(file.fileno())
    except BaseException:
        if exclusive:
            Path(path).unlink(missing_ok=True)
        raise


def atomic_pointer(path, value):
    temporary = path.with_name(path.name + f'.{os.getpid()}.tmp')
    durable_write(temporary, canonical(value), exclusive=True)
    try:
        os.replace(temporary, path)
        directory = os.open(path.parent, os.O_RDONLY)
        try:
            os.fsync(directory)
        finally:
            os.close(directory)
    finally:
        temporary.unlink(missing_ok=True)


class CampaignRecorder:
    def __init__(self, folder):
        self.folder = Path(folder)
        self.manifest = json.loads((self.folder / 'manifest.json').read_text())
        self.pointer_path = self.folder / 'current.json'
        self.journal_path = self.folder / 'journal.jsonl'
        self.base = self.manifest['base'].rstrip('/')

    @classmethod
    def create(cls, folder, profile, base):
        folder = Path(folder)
        if folder.exists():
            raise ValueError('Run directory already exists; open it to continue the same run')
        parsed = urllib.parse.urlparse(base)
        if parsed.scheme != 'http' or parsed.hostname not in ('localhost', '127.0.0.1') or parsed.path not in ('', '/'):
            raise ValueError('The recorder requires a local HTTP server base URL')
        required = {'attributes', 'female', 'startingSpell', 'difficulty', 'fixedClock',
                    'maxReloads', 'maxCommands', 'maxSeconds'}
        if set(profile) != required:
            raise ValueError(f'Profile must contain exactly {sorted(required)}')
        if len(profile['attributes']) != 4 or not all(isinstance(x, int) and 20 <= x <= 72 for x in profile['attributes']):
            raise ValueError('Choose four attributes between 20 and 72')
        if profile['difficulty'] not in range(4) or any(not isinstance(profile[x], int) or profile[x] < 0 for x in ('maxReloads', 'maxCommands')) or profile['maxSeconds'] <= 0:
            raise ValueError('Difficulty or run budget is invalid')
        folder.mkdir(parents=True)
        (folder / 'saves').mkdir()
        manifest = {'schema': 1, 'base': base.rstrip('/'), 'profile': profile, 'startedAt': time.time()}
        durable_write(folder / 'manifest.json', canonical(manifest), exclusive=True)
        return cls(folder)

    def events(self):
        if not self.journal_path.exists():
            return []
        return [json.loads(line) for line in self.journal_path.read_text().splitlines() if line]

    def append(self, event):
        event = {'at': time.time(), **event}
        descriptor = os.open(self.journal_path, os.O_WRONLY | os.O_APPEND | os.O_CREAT, 0o600)
        with os.fdopen(descriptor, 'ab') as file:
            file.write(canonical(event) + b'\n')
            file.flush()
            os.fsync(file.fileno())
        return event

    def pointer(self):
        pointer = json.loads(self.pointer_path.read_text()) if self.pointer_path.exists() else None
        # A completed HTTP create/load can precede an interrupted atomic rename.
        # The journal contains the new ID, so recovery must not repeat the POST.
        for event in reversed(self.events()):
            if event['kind'] in ('create-result', 'reload-result') and event['status'] == 200:
                if pointer is None or pointer['sessionId'] != event['sessionId']:
                    pointer = {'sessionId': event['sessionId'], 'save': event.get('save'),
                               'sha256': event.get('saveSha256')}
                    atomic_pointer(self.pointer_path, pointer)
                break
        return pointer

    def budget(self, reload=False):
        profile = self.manifest['profile']
        events = self.events()
        now = time.time()
        original = self.manifest['startedAt'] <= now <= self.manifest['startedAt'] + profile['maxSeconds']
        continuation = any(event['kind'] in ('continuation-window', 'revised-procedure-window') and
                           event['start'] <= now <= event['deadline'] for event in events)
        if not original and not continuation:
            raise RuntimeError('Total elapsed-time budget exhausted')
        command_limit = next((event['toLimit'] for event in events if event['kind'] == 'command-budget-amendment'), profile['maxCommands'])
        if sum(event['kind'] in ('create-intent', 'command-intent', 'save-intent', 'reload-intent') for event in events) >= command_limit:
            raise RuntimeError('Total command budget exhausted')
        if reload and sum(event['kind'] == 'reload-intent' for event in events) >= profile['maxReloads']:
            raise RuntimeError('Total reload budget exhausted')

    def continue_window(self, seconds):
        """Declare the single extra wall-clock window, retaining this character and caps."""
        if type(seconds) is not int or not 0 < seconds <= MAX_CONTINUATION_SECONDS:
            raise ValueError(f'Continuation seconds must be an integer from 1 to {MAX_CONTINUATION_SECONDS}')
        if any(event['kind'] == 'continuation-window' for event in self.events()):
            raise RuntimeError('This run already has a continuation window')
        now = time.time()
        if now <= self.manifest['startedAt'] + self.manifest['profile']['maxSeconds']:
            raise RuntimeError('Original elapsed-time budget is not exhausted')
        pointer = self.pointer()
        if not pointer or not pointer.get('save'):
            raise RuntimeError('A saved checkpoint is required to continue this run')
        name = pointer['save']
        if Path(name).name != name:
            raise ValueError('Current save must name a file in this run')
        raw = (self.folder / 'saves' / name).read_bytes()
        if hashlib.sha256(raw).hexdigest() != pointer['sha256']:
            raise RuntimeError('Current save hash does not match its pointer')
        return self.append({'kind': 'continuation-window', 'start': now,
                            'deadline': now + seconds, 'seconds': seconds,
                            'save': name, 'saveSha256': pointer['sha256']})

    def revise_procedure(self, seconds, reason):
        """Record one explained same-character revision after its continuation expires."""
        if type(seconds) is not int or not 0 < seconds <= MAX_CONTINUATION_SECONDS:
            raise ValueError(f'Revised procedure seconds must be an integer from 1 to {MAX_CONTINUATION_SECONDS}')
        if not isinstance(reason, str) or len(reason.strip()) < 20 or len(reason.split()) < 3 or not any(char.isalpha() for char in reason):
            raise ValueError('A substantive procedure revision reason of at least 20 characters and three words is required')
        events = self.events()
        if any(event['kind'] == 'revised-procedure-window' for event in events):
            raise RuntimeError('This run already has a revised procedure window')
        original = next((event for event in events if event['kind'] == 'continuation-window'), None)
        if original is None:
            raise RuntimeError('An expired continuation window is required')
        now = time.time()
        if now <= original['deadline']:
            raise RuntimeError('The continuation window is not exhausted')
        pointer = self.pointer()
        if not pointer or not pointer.get('save'):
            raise RuntimeError('A saved checkpoint is required to revise this run')
        name = pointer['save']
        if Path(name).name != name:
            raise ValueError('Current save must name a file in this run')
        raw = (self.folder / 'saves' / name).read_bytes()
        if hashlib.sha256(raw).hexdigest() != pointer['sha256']:
            raise RuntimeError('Current save hash does not match its pointer')
        return self.append({'kind': 'revised-procedure-window', 'start': now,
                            'deadline': now + seconds, 'seconds': seconds, 'reason': reason.strip(),
                            'save': name, 'saveSha256': pointer['sha256']})

    def increase_command_budget(self, total):
        """Record one bounded total increase without resetting the run or its clock."""
        old_limit = self.manifest['profile']['maxCommands']
        if type(total) is not int or not old_limit < total <= MAX_AMENDED_COMMANDS:
            raise ValueError(f'New command total must be an integer above {old_limit} and at most {MAX_AMENDED_COMMANDS}')
        events = self.events()
        if any(event['kind'] == 'command-budget-amendment' for event in events):
            raise RuntimeError('This run already has a command-budget amendment')
        now = time.time()
        if not any(event['kind'] == 'continuation-window' and
                   event['start'] <= now <= event['deadline'] for event in events):
            raise RuntimeError('An active continuation window is required')
        consumed = sum(event['kind'] in ('create-intent', 'command-intent', 'save-intent', 'reload-intent') for event in events)
        if consumed < old_limit:
            raise RuntimeError('Original command budget is not exhausted')
        pointer = self.pointer()
        if not pointer or not pointer.get('save'):
            raise RuntimeError('A saved checkpoint is required to amend this run')
        name = pointer['save']
        if Path(name).name != name:
            raise ValueError('Current save must name a file in this run')
        raw = (self.folder / 'saves' / name).read_bytes()
        if hashlib.sha256(raw).hexdigest() != pointer['sha256']:
            raise RuntimeError('Current save hash does not match its pointer')
        return self.append({'kind': 'command-budget-amendment', 'fromLimit': old_limit,
                            'toLimit': total, 'consumed': consumed,
                            'save': name, 'saveSha256': pointer['sha256']})

    def request(self, method, path, body=None, content_type='application/json'):
        data = canonical(body) if content_type == 'application/json' and body is not None else body
        headers = {'Content-Type': content_type} if data is not None else {}
        request = urllib.request.Request(self.base + path, data=data, headers=headers, method=method)
        try:
            with urllib.request.urlopen(request, timeout=30) as response:
                return response.status, response.read()
        except urllib.error.HTTPError as error:
            with error:
                return error.code, error.read()

    def create_game(self):
        pointer = self.pointer()
        events = self.events()
        if pointer and events and events[-1]['kind'] == 'create-result' and events[-1]['status'] == 200:
            return events[-1]['response']
        if pointer or events:
            raise RuntimeError('This run has already started')
        self.budget()
        profile = self.manifest['profile']
        body = {key: profile[key] for key in ('attributes', 'female', 'startingSpell', 'difficulty')}
        self.append({'kind': 'create-intent', 'body': body})
        status, raw = self.request('POST', '/api/games', body)
        result = json.loads(raw) if status == 200 else None
        self.append({'kind': 'create-result', 'status': status, 'sha256': hashlib.sha256(raw).hexdigest(),
                     'sessionId': result['id'] if result else None, 'response': result})
        if status != 200:
            raise RuntimeError(f'Create returned HTTP {status}: {raw[:500]!r}')
        atomic_pointer(self.pointer_path, {'sessionId': result['id'], 'save': None, 'sha256': None})
        return result

    def command(self, endpoint, body):
        pointer = self.pointer()
        if not pointer:
            raise RuntimeError('Create a game first')
        if not re.fullmatch(r'/[a-z][a-z0-9/-]*', endpoint) or endpoint in ('/save', '/load'):
            raise ValueError('Use a public game command suffix such as /move')
        self.budget()
        path = f"/api/games/{pointer['sessionId']}{endpoint}"
        self.append({'kind': 'command-intent', 'method': 'POST', 'path': path, 'body': body})
        status, raw = self.request('POST', path, body)
        try:
            result = json.loads(raw) if status == 200 else None
        except (UnicodeDecodeError, json.JSONDecodeError):
            result = None
        self.append({'kind': 'command-result', 'status': status, 'sha256': hashlib.sha256(raw).hexdigest(),
                     'bytes': len(raw), 'response': result,
                     'rawPrefix': raw[:500].decode('utf-8', 'replace') if status != 200 or result is None else None})
        if status != 200:
            raise RuntimeError(f'{endpoint} returned HTTP {status}: {raw[:500]!r}')
        if result is None:
            raise RuntimeError(f'{endpoint} returned a non-JSON HTTP 200 response')
        return result

    def observe(self, scene=False):
        pointer = self.pointer()
        if not pointer:
            raise RuntimeError('Create a game first')
        self.budget()
        path = f"/api/games/{pointer['sessionId']}" + ('/scene' if scene else '')
        self.append({'kind': 'observe-intent', 'method': 'GET', 'path': path})
        status, raw = self.request('GET', path)
        try:
            result = json.loads(raw) if status == 200 else None
        except (UnicodeDecodeError, json.JSONDecodeError):
            result = None
        self.append({'kind': 'observe-result', 'status': status, 'sha256': hashlib.sha256(raw).hexdigest(),
                     'bytes': len(raw), 'response': result,
                     'rawPrefix': raw[:500].decode('utf-8', 'replace') if status != 200 or result is None else None})
        if status != 200 or result is None:
            raise RuntimeError(f'Observe returned HTTP {status}: {raw[:500]!r}')
        return result

    def save(self):
        pointer = self.pointer()
        if not pointer:
            raise RuntimeError('Create a game first')
        self.budget()
        previous = pointer['sha256']
        self.append({'kind': 'save-intent', 'sessionId': pointer['sessionId'], 'parentSha256': previous})
        status, raw = self.request('GET', f"/api/games/{pointer['sessionId']}/save")
        if status != 200:
            self.append({'kind': 'save-error', 'status': status, 'responseSha256': hashlib.sha256(raw).hexdigest()})
            raise RuntimeError(f'Save returned HTTP {status}: {raw[:500]!r}')
        digest = hashlib.sha256(raw).hexdigest()
        name = f"{len(self.events()):06d}-{digest[:16]}.sav"
        durable_write(self.folder / 'saves' / name, raw, exclusive=True)
        self.append({'kind': 'save-snapshot', 'name': name, 'sha256': digest, 'bytes': len(raw),
                     'parentSha256': previous})
        atomic_pointer(self.pointer_path, {'sessionId': pointer['sessionId'], 'save': name, 'sha256': digest})
        return {'name': name, 'sha256': digest, 'bytes': len(raw), 'parentSha256': previous}

    def reload(self):
        pointer = self.pointer()
        if not pointer or not pointer['save']:
            raise RuntimeError('Save this run before reloading')
        events = self.events()
        if events and events[-1]['kind'] == 'reload-result' and events[-1]['status'] == 200 and events[-1]['sessionId'] == pointer['sessionId']:
            self.append({'kind': 'reload-complete', 'sessionId': pointer['sessionId'], 'recovered': True})
            return events[-1]['response']
        self.budget(reload=True)
        save = self.folder / 'saves' / pointer['save']
        raw = save.read_bytes()
        if hashlib.sha256(raw).hexdigest() != pointer['sha256']:
            raise RuntimeError('Current save hash does not match its pointer')
        self.append({'kind': 'reload-intent', 'name': pointer['save'], 'sha256': pointer['sha256']})
        status, response = self.request('POST', '/api/games/load', raw, 'application/octet-stream')
        result = json.loads(response) if status == 200 else None
        self.append({'kind': 'reload-result', 'status': status, 'sha256': hashlib.sha256(response).hexdigest(),
                     'sessionId': result['id'] if result else None, 'save': pointer['save'],
                     'saveSha256': pointer['sha256'], 'response': result})
        if status != 200:
            raise RuntimeError(f'Load returned HTTP {status}: {response[:500]!r}')
        atomic_pointer(self.pointer_path, {'sessionId': result['id'], 'save': pointer['save'], 'sha256': pointer['sha256']})
        self.append({'kind': 'reload-complete', 'sessionId': result['id'], 'recovered': False})
        return result


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('run', type=Path)
    sub = parser.add_subparsers(dest='action', required=True)
    init = sub.add_parser('init')
    init.add_argument('--profile', type=Path, required=True)
    init.add_argument('--base', required=True)
    sub.add_parser('new')
    step = sub.add_parser('command')
    step.add_argument('endpoint')
    step.add_argument('json_body', help='Exact JSON body, e.g. {"action":1}')
    sub.add_parser('save')
    sub.add_parser('reload')
    continuation = sub.add_parser('continue')
    continuation.add_argument('--seconds', type=int, required=True)
    observe = sub.add_parser('observe')
    observe.add_argument('--scene', action='store_true')
    sub.add_parser('status')
    args = parser.parse_args(argv)
    try:
        if args.action == 'init':
            recorder = CampaignRecorder.create(args.run, json.loads(args.profile.read_text()), args.base)
            result = recorder.manifest
        else:
            recorder = CampaignRecorder(args.run)
            result = {'pointer': recorder.pointer(), 'events': len(recorder.events())} if args.action == 'status' else (
                recorder.create_game() if args.action == 'new' else
                recorder.command(args.endpoint, json.loads(args.json_body)) if args.action == 'command' else
                recorder.save() if args.action == 'save' else
                recorder.continue_window(args.seconds) if args.action == 'continue' else
                recorder.observe(args.scene) if args.action == 'observe' else recorder.reload())
        print(json.dumps(result, sort_keys=True))
        return 0
    except (ValueError, RuntimeError, OSError, urllib.error.URLError) as error:
        print(f'{type(error).__name__}: {error}', file=sys.stderr)
        return 1


if __name__ == '__main__':
    raise SystemExit(main())
