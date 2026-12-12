"""Record a bounded Episode I playthrough through the public HTTP API.

The server must be started separately with COTW_TEST_NOW set to the manifest's
fixedClock. This tool never chooses a tactic or modifies a game state directly.
"""
import argparse
import collections
import fcntl
from datetime import datetime
import hashlib
import io
import json
import os
import re
import sys
import subprocess
import time
import urllib.error
import urllib.parse
import urllib.request
import urllib.response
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


def protocol_deadline(protocol):
    value = protocol.get('phaseDeadlineUtc')
    if not isinstance(value,str):
        raise ValueError('Protocol phase deadline must be frozen')
    deadline = datetime.fromisoformat(value.replace('Z','+00:00'))
    if deadline.tzinfo is None:
        raise ValueError('Protocol phase deadline requires an explicit UTC offset')
    return deadline.timestamp()


def verify_protocol_source(project, source_commit, board_path=None):
    if not source_commit:
        raise ValueError('Protocol source commit must be frozen')
    board = Path(board_path or project/'analysis/recovery/episode-1-acceptance.json').resolve()
    if board.parent != (project/'analysis/recovery').resolve() or board.name not in ('episode-1-acceptance.json','episode-1-acceptance-v2.json','episode-1-acceptance-v2-harness-repair.json','episode-1-acceptance-v3.json','episode-1-acceptance-v4.json','episode-1-browser-continuation.json'):
        raise ValueError('Unexpected protocol board source exclusion')
    checked = subprocess.run(['git','diff','--quiet',source_commit,'--','.',
        ':(exclude)'+str(board.relative_to(project.resolve()))],cwd=project)
    if checked.returncode:
        raise ValueError('Source tree differs from frozen protocol commit')


def campaign_protocol_binding(board_path, case_id, files):
    """Bind immutable protocol inputs; mutable evidence/status never changes this digest."""
    board = json.loads(Path(board_path).read_text())
    protocol = board['protocol']
    if time.time() >= protocol_deadline(protocol):
        raise ValueError('Campaign protocol phase deadline exhausted')
    v4 = Path(board_path).name == 'episode-1-acceptance-v4.json'
    if v4:
        try:
            start = datetime.fromisoformat(protocol['phaseStartedUtc'].replace('Z', '+00:00'))
            end = datetime.fromisoformat(protocol['phaseDeadlineUtc'].replace('Z', '+00:00'))
            if start.utcoffset().total_seconds() != 0 or end.utcoffset().total_seconds() != 0:
                raise ValueError()
        except (KeyError, AttributeError, TypeError, ValueError):
            raise ValueError('v4 phase requires UTC start and deadline') from None
        if (end-start).total_seconds() != 7*24*60*60:
            raise ValueError('v4 phase must last seven days')
        if time.time() < start.timestamp():
            raise ValueError('v4 phase has not started')
        preserved = protocol.get('preservedAttempts')
        if not isinstance(preserved, list) or {x.get('kind') for x in preserved if isinstance(x, dict)} != {'attempt', 'seal'}:
            raise ValueError('v4 preserved attempts and seals are required')
        seen = set()
        for entry in preserved:
            try:
                path = Path(entry['path'])
                if (entry['kind'] not in ('attempt', 'seal') or not path.is_absolute() or
                        str(path.resolve()) != str(path) or str(path) in seen or
                        hashlib.sha256(path.read_bytes()).hexdigest() != entry['sha256']):
                    raise ValueError()
                seen.add(str(path))
            except (KeyError, TypeError, OSError, ValueError):
                raise ValueError('v4 preserved attempt or seal changed') from None
        gates = [(name, digest) for name, digest in protocol['controller'].get('externalFiles', {}).items()
                 if Path(name).name == 'verified-gate.json']
        try:
            if len(gates) != 1:
                raise ValueError()
            gate_path, gate_hash = gates[0]
            raw = Path(gate_path).read_bytes()
            gate = json.loads(raw)
            report = gate['defaultReport']
            if (hashlib.sha256(raw).hexdigest() != gate_hash or gate['result'] != 'passed agreed full gate' or
                    gate['source'] != protocol['sourceCommit'] or gate['acceptanceStarted'] is not False or
                    len(gate['nativePassed']) != 656 or len(gate['exclusions']) != 171 or
                    report['sourceCommit'] != protocol['sourceCommit'] or report['sourceUnchanged'] is not True or
                    report['assembliesUnchanged'] is not True):
                raise ValueError()
        except (KeyError, TypeError, OSError, ValueError):
            raise ValueError('v4 verified gate is missing or invalid') from None
    cases = protocol['cases']
    case = next((x for x in cases if x['id'] == case_id), None)
    if case is None or case_id not in protocol['executionOrder']:
        raise ValueError('Case is outside the approved execution order')
    if v4:
        if case.get('registration') != 'registered':
            raise ValueError('Campaign case is not registered')
        if sum(x.get('registration') == 'registered' and not x.get('result') for x in cases) != 1:
            raise ValueError('v4 requires exactly one registered incomplete case')
        if 'continuationParent' in case:
            raise ValueError('v4 requires a new character')
    spec = {k:v for k,v in protocol.items() if k not in ('cases', 'controller', 'state')}
    spec['controller'] = protocol['controller']
    spec['cases'] = [{**{k:x[k] for k in ('id','profileId','difficulty','stage','runDirectory')}, **({'continuationParent':x['continuationParent']} if 'continuationParent' in x else {})} for x in cases]
    digest = hashlib.sha256(canonical(spec)).hexdigest()
    expected_environment=protocol['controller'].get('environment')
    if not isinstance(expected_environment,dict) or any(not isinstance(k,str) or not isinstance(v,str) or
            not (k.startswith(('COTW_','CASTLE_')) or k=='TZ') for k,v in expected_environment.items()):
        raise ValueError('Protocol-wide controller environment must be frozen')
    actual_environment={k:v for k,v in os.environ.items() if k.startswith(('COTW_','CASTLE_')) or k=='TZ'}
    if actual_environment != expected_environment:
        raise ValueError('Ambient controller environment differs from frozen protocol')
    position = protocol['executionOrder'].index(case_id)
    for prior_id in protocol['executionOrder'][:position]:
        prior = next(x for x in cases if x['id'] == prior_id)
        result = prior.get('result')
        if not isinstance(result, dict) or not result.get('report') or not result.get('sha256'):
            raise ValueError('Prior case has not completed its full ending')
        raw = Path(result['report']).read_bytes()
        report = json.loads(raw)
        if (hashlib.sha256(raw).hexdigest() != result['sha256'] or
                report.get('result') != 'completed' or report.get('winner') is not True or
                report.get('freshProcessPersistence') is not True or
                report.get('campaignProtocol',{}).get('caseId') != prior_id or
                report.get('campaignProtocol',{}).get('protocolSpecSha256') != digest or
                not all(report.get('endingArtifacts',{}).get(name,{}).get('sha256') and
                        report['endingArtifacts'][name].get('bytes',0) > 0
                        for name in ('pre-ending.sav','ending.sav'))):
            raise ValueError('Prior case lacks hash-bound ending and persistence proof')
        expected_root=Path(prior['runDirectory']).resolve().parent
        for name,artifact in report['endingArtifacts'].items():
            if name not in ('pre-ending.sav','ending.sav'):continue
            saved=(expected_root/'artifacts'/name).read_bytes()
            if len(saved)!=artifact['bytes'] or hashlib.sha256(saved).hexdigest()!=artifact['sha256']:
                raise ValueError('Prior ending save artifact changed')
        proof=report.get('persistenceProof') or {}
        proof_path=expected_root/'persistence-proof.log'
        if Path(proof.get('path','')).resolve()!=proof_path.resolve():
            raise ValueError('Prior fresh-process evidence path differs')
        proof_raw=proof_path.read_bytes()
        if hashlib.sha256(proof_raw).hexdigest()!=proof.get('sha256'):
            raise ValueError('Prior fresh-process evidence changed')
        prior_profile = next(x for x in protocol['profiles'] if x['id'] == prior['profileId'])
        ending = report['endingArtifacts']['ending.sav']
        rows=[]
        for line in proof_raw.decode().splitlines():
            try:rows.append(json.loads(line))
            except ValueError:pass
        if not any(isinstance(row,dict) and row.get('freshProcessMatched') is True and row.get('page')==15 and
                   row.get('saveRoundTrip') is True and row.get('winnerText')=='A Total Winner' and
                   row.get('endingPhase')=='save' and row.get('recordedEndingLoaded') is True and
                   row.get('fixedClock')==prior_profile.get('localDateTime',prior_profile.get('fixedClock')) and
                   row.get('saveStreamBytes')==ending['bytes'] and row.get('saveStreamSha256')==ending['sha256'] and
                   row.get('preEndingSaveSha256')==report['endingArtifacts']['pre-ending.sav']['sha256']
                   for row in rows):
            raise ValueError('Prior fresh-process evidence lacks ending replay proof')
    profile = next(x for x in protocol['profiles'] if x['id'] == case['profileId'])
    project = Path(board_path).resolve().parents[2]
    verify_protocol_source(project,protocol.get('sourceCommit'),board_path)
    expected_files = protocol['controller'].get('files')
    if not isinstance(expected_files,dict) or not expected_files:
        raise ValueError('Protocol-wide candidate file hashes must be frozen before execution')
    relative = {str(Path(x).resolve().relative_to(project)):Path(x).resolve() for x in files}
    if set(relative) != set(expected_files):
        raise ValueError('Frozen candidate file inventory differs from controller requirements')
    hashes = {}
    for name,path in relative.items():
        file_digest = hashlib.sha256(path.read_bytes()).hexdigest()
        if expected_files[name] != file_digest:
            raise ValueError('Protocol-wide frozen candidate changed: ' + name)
        hashes[str(path)] = file_digest
    external = protocol['controller'].get('externalFiles', {})
    if not isinstance(external, dict):
        raise ValueError('External candidate files must be a path-to-hash mapping')
    for name, expected_digest in external.items():
        path = Path(name)
        if not path.is_absolute() or str(path.resolve()) != name or name in hashes:
            raise ValueError('External candidate path must be unique and canonical')
        file_digest = hashlib.sha256(path.read_bytes()).hexdigest()
        if file_digest != expected_digest:
            raise ValueError('Protocol-wide frozen external file changed: ' + name)
        hashes[name] = file_digest
    controller = project / protocol['controller']['path']
    expected = protocol['controller'].get('sha256')
    if not expected or hashlib.sha256(controller.read_bytes()).hexdigest() != expected:
        raise ValueError('Controller must be frozen before execution')
    return dict(caseId=case_id, protocolSpecSha256=digest, protocolId=protocol.get('id'),
                policySha256=hashlib.sha256(canonical({k:v for k,v in protocol.items() if k not in ('id','state','sourceCommit','controller','cases','artifactRoot','freezeEvidence','amendment')})).hexdigest(),
                continuationParent=case.get('continuationParent'),
                **({'amendment':protocol['amendment']} if 'amendment' in protocol else {}),
                files=hashes, profile=profile, difficulty=case['difficulty'], budgets=protocol['budgets'],
                runDirectory=str(Path(case['runDirectory']).resolve()),
                environment=expected_environment,phaseDeadlineUtc=protocol['phaseDeadlineUtc'])


class RecordedRequestError(RuntimeError):
    def __init__(self,message,status,raw):
        super().__init__(message)
        self.status=status
        self.raw=raw


class CampaignRecorder:
    def __init__(self, folder):
        self.folder = Path(folder)
        self.manifest = json.loads((self.folder / 'manifest.json').read_text())
        self.pointer_path = self.folder / 'current.json'
        self.journal_path = self.folder / 'journal.jsonl'
        self.base = self.manifest['base'].rstrip('/')
        for event in self.events():
            if event['kind']=='host-binding':self.base=event['base']
        self._urlopen = urllib.request.urlopen
        while getattr(self._urlopen,'__name__','')=='recorded_urlopen' and hasattr(self._urlopen,'__self__'):
            self._urlopen=self._urlopen.__self__._urlopen
        self.verify_protocol()
        if self.manifest.get('sealedHistoricalParent'):
            type(self).sealed_protocol_parent(self.manifest['sealedHistoricalParent'])
        lineage=self.manifest.get('lineage')
        if lineage:
            for path,digest in ((lineage['parentReport'],lineage['parentReportSha256']),
                    (str(Path(lineage['parentRun'])/'manifest.json'),lineage['parentManifestSha256']),
                    (str(Path(lineage['parentRun'])/'journal.jsonl'),lineage['parentJournalSha256']),
                    (lineage['parentCheckpoint'],lineage['checkpointSha256'])):
                if hashlib.sha256(Path(path).read_bytes()).hexdigest()!=digest:
                    raise ValueError('Linked parent artifact hash changed: '+path)

    def verify_protocol(self, binding=None):
        frozen = self.manifest.get('campaignProtocol')
        if binding is not None and frozen != binding:
            raise ValueError('Campaign protocol binding differs from frozen case')
        if frozen:
            for path, digest in frozen['files'].items():
                if hashlib.sha256(Path(path).read_bytes()).hexdigest() != digest:
                    raise ValueError('Frozen campaign file changed: ' + path)

    def begin_execution(self):
        if not self.manifest.get('campaignProtocol'):
            return
        lease = os.open(self.folder / 'execution.lock', os.O_CREAT | os.O_RDWR, 0o600)
        try:
            try: fcntl.flock(lease, fcntl.LOCK_EX | fcntl.LOCK_NB)
            except BlockingIOError as error:
                raise RuntimeError('Campaign execution already owned by another controller') from error
            self.verify_protocol()
            events = self.events()
            if next((e['kind'] for e in reversed(events) if e['kind'] in ('execution-start','execution-stop')), None) == 'execution-start':
                raise RuntimeError('Prior execution was not finalized; explicit recovery is required')
            self.budget()
            self.append(dict(kind='execution-start'))
            self._execution_lease = lease
        except BaseException:
            os.close(lease)
            raise

    def execution_seconds(self):
        total = self.manifest.get('lineage', {}).get('previousExecutionSeconds', 0)
        start = None
        for event in self._checked_events():
            if event['kind'] == 'execution-start': start = event['at']
            elif event['kind'] == 'execution-stop':
                if start is None or event['at'] < start:
                    raise ValueError('Invalid campaign execution interval')
                total += event['at'] - start
                start = None
        if start is not None: total += max(0, time.time() - start)
        return total

    def end_execution(self, release=True):
        if self.manifest.get('campaignProtocol') and getattr(self,'_execution_lease',None) is None:
            return
        if self.manifest.get('campaignProtocol') and next((e['kind'] for e in reversed(self.events()) if e['kind'] in ('execution-start','execution-stop')),None) == 'execution-start':
            self.append(dict(kind='execution-stop'))
        if release:self.release_execution()

    def release_execution(self):
        lease = getattr(self, '_execution_lease', None)
        if lease is not None:
            os.close(lease)
            self._execution_lease = None

    @classmethod
    def create(cls, folder, profile, base, protocol=None):
        folder = Path(folder)
        if folder.exists():
            raise ValueError('Run directory already exists; open it to continue the same run')
        cls.validate_base(base)
        required = {'attributes', 'female', 'startingSpell', 'difficulty', 'fixedClock',
                    'maxReloads', 'maxCommands', 'maxSeconds'}
        if set(profile) != required:
            raise ValueError(f'Profile must contain exactly {sorted(required)}')
        if len(profile['attributes']) != 4 or not all(isinstance(x, int) and 20 <= x <= 72 for x in profile['attributes']):
            raise ValueError('Choose four attributes between 20 and 72')
        if profile['difficulty'] not in range(4) or any(not isinstance(profile[x], int) or profile[x] < 0 for x in ('maxReloads', 'maxCommands')) or profile['maxSeconds'] <= 0:
            raise ValueError('Difficulty or run budget is invalid')
        if protocol is not None:
            if folder.resolve() != Path(protocol['runDirectory']).resolve():
                raise ValueError('Run directory differs from frozen campaign case')
            spec = protocol['profile']
            expected = dict(attributes=spec['attributes'],female=spec['female'],startingSpell=spec['startingSpell'],
                difficulty=protocol['difficulty'],fixedClock=spec.get('localDateTime',spec.get('fixedClock')))
            if any(profile[k] != v for k,v in expected.items()):
                raise ValueError('Profile differs from frozen campaign case')
            limits = protocol['budgets']
            if profile['maxCommands'] > limits['recordedIntents'] or profile['maxReloads'] > limits['loads'] or profile['maxSeconds'] > limits['executionSeconds']:
                raise ValueError('Profile exceeds frozen campaign budgets')
        folder.mkdir(parents=True)
        (folder / 'saves').mkdir()
        manifest = {'schema': 1, 'base': base.rstrip('/'), 'profile': profile, 'startedAt': time.time()}
        if protocol is not None: manifest['campaignProtocol'] = protocol
        durable_write(folder / 'manifest.json', canonical(manifest), exclusive=True)
        return cls(folder)

    @classmethod
    def linked_parent(cls, report_path):
        report_path=Path(report_path).resolve()
        report_raw=report_path.read_bytes();report=json.loads(report_raw)
        parent=cls(report_path.parent/'run')
        journal=parent.journal_path.read_bytes()
        if report.get('winner') or report.get('endingReached'):raise ValueError('A completed character cannot start another acceptance phase')
        expected=report.get('journalSHA256',report.get('journalSha256'))
        if not expected or hashlib.sha256(journal).hexdigest()!=expected:
            raise ValueError('Parent journal hash does not match its frozen report')
        if report.get('manifestSha256') and hashlib.sha256((parent.folder/'manifest.json').read_bytes()).hexdigest()!=report['manifestSha256']:
            raise ValueError('Parent manifest hash does not match its frozen report')
        checkpoint=report.get('checkpoint',report.get('lastDurableSave'))
        if not checkpoint or Path(checkpoint['save']).name!=checkpoint['save']:
            raise ValueError('Parent report must identify its frozen checkpoint')
        raw=(parent.folder/'saves'/checkpoint['save']).read_bytes()
        if hashlib.sha256(raw).hexdigest()!=checkpoint['sha256']:
            raise ValueError('Parent checkpoint hash does not match its frozen report')
        events=parent.events();prior=parent.manifest.get('lineage',{})
        if not any(e['kind'] in ('save-snapshot','parent-import','ancestor-import') and
                   e.get('name',e.get('save'))==checkpoint['save'] and e.get('sha256')==checkpoint['sha256'] for e in events):
            raise ValueError('Parent checkpoint is not bound to an actual recorded save event')
        for imported in (e for e in events if e['kind']=='ancestor-import'):
            source, imported_raw, digest = parent._verified_ancestor(imported['sourceReport'], imported['sourceSave'])
            if (digest != imported['sha256'] or
                    Path(imported['save']).name != imported['save'] or
                    (parent.folder/'saves'/imported['save']).read_bytes() != imported_raw or
                    source['lineage']['parentReportSha256'] != imported['sourceReportSha256']):
                raise ValueError('Ancestor import provenance differs from recorded save')
        original_body=next((e['body'] for e in events if e['kind']=='create-intent'),prior.get('originalCreateBody'))
        if not original_body:raise ValueError('Parent lineage has no original character input')
        for key in ('attributes','female','startingSpell','difficulty'):
            if parent.manifest['profile'][key]!=original_body[key] or key in report and report[key]!=original_body[key]:
                raise ValueError('Parent identity differs from original creation/report: '+key)
        reported_clock=report.get('fixedUTC',report.get('fixedClock'))
        if reported_clock is None and not report.get('manifestSha256'):
            raise ValueError('Frozen report must bind the original clock or manifest hash')
        if reported_clock and datetime.fromisoformat(reported_clock)!=datetime.fromisoformat(parent.manifest['profile']['fixedClock']):
            raise ValueError('Parent fixed clock differs from its frozen report')
        counts={kind:sum(e['kind']==kind for e in events) for kind in
                ('create-intent','command-intent','save-intent','reload-intent')}
        creations=prior.get('creations',0)+counts['create-intent']
        if creations!=1:raise ValueError('Linked acceptance requires exactly one original character creation')
        limits=prior.get('globalLimits',dict(maxCommands=next((e['toLimit'] for e in events if e['kind']=='command-budget-amendment'),parent.manifest['profile']['maxCommands']),
                                           maxReloads=parent.manifest['profile']['maxReloads']))
        return dict(parent=parent,report=report,raw=raw,checkpoint=checkpoint,
            lineage=dict(parentReport=str(report_path),parentReportSha256=hashlib.sha256(report_raw).hexdigest(),
                parentRun=str(parent.folder),parentJournalSha256=expected,
                parentManifestSha256=hashlib.sha256((parent.folder/'manifest.json').read_bytes()).hexdigest(),
                parentCheckpoint=str(parent.folder/'saves'/checkpoint['save']),
                checkpointSha256=checkpoint['sha256'],parentOutcome=report.get('result',report.get('outcome')),
                originalProfile=prior.get('originalProfile',parent.manifest['profile']),originalCreateBody=original_body,
                originalStartedAt=prior.get('originalStartedAt',parent.manifest['startedAt']),
                originalOutcome=prior.get('originalOutcome',report.get('result',report.get('outcome'))),
                globalLimits=limits,previousBudgetIntents=prior.get('previousBudgetIntents',0)+sum(counts.values()),
                previousReloads=prior.get('previousReloads',0)+counts['reload-intent'],creations=creations))

    @classmethod
    def sealed_protocol_parent(cls, sealed):
        """Read one explicitly sealed readiness-stop parent against its archived candidate.

        Ordinary recorder resume still verifies live candidate files. Historical
        imports validate the immutable candidate at its archived locations.
        """
        report_path = Path(sealed['report']).resolve()
        raw_report = report_path.read_bytes()
        if hashlib.sha256(raw_report).hexdigest() != sealed['sha256']:
            raise ValueError('Sealed parent report hash changed')
        report = json.loads(raw_report)
        repair=sealed.get('kind')=='null-registry-harness-repair'
        archived=sealed.get('kind')=='archived-candidate'
        if sealed.get('kind') not in (None,'null-registry-harness-repair','archived-candidate'):
            raise ValueError('Unknown sealed parent operation')
        if archived and (not isinstance(sealed.get('outcome'),str) or not sealed['outcome'] or sealed['outcome']=='completed'):
            raise ValueError('Archived parent requires its explicit incomplete outcome')
        expected_outcome=sealed['outcome'] if archived else 'subprocess-failed' if repair else 'campaign-readiness-stop'
        if report.get('result') != expected_outcome or report.get('winner') or report.get('endingReached'):
            raise ValueError('Sealed parent must be exactly '+expected_outcome)
        folder = report_path.parent/'run'
        for name, key in (('manifest.json','manifestSha256'),('journal.jsonl','journalSha256')):
            if hashlib.sha256((folder/name).read_bytes()).hexdigest() != sealed[key]:
                raise ValueError('Sealed parent artifact hash changed: '+name)
        manifest = json.loads((folder/'manifest.json').read_bytes())
        frozen = manifest.get('campaignProtocol')
        if not frozen or frozen.get('protocolSpecSha256') != sealed['protocolSpecSha256'] or not archived and (frozen.get('caseId') != 'A/D0' or bool(manifest.get('lineage'))!=repair):
            raise ValueError('Sealed parent protocol identity differs')
        if archived and (not frozen.get('files') or report.get('campaignProtocol')!=frozen):
            raise ValueError('Archived parent report candidate binding differs')
        checkpoint = report.get('checkpoint',report.get('lastDurableSave'))
        if not checkpoint or checkpoint.get('sha256') != sealed['checkpointSha256']:
            raise ValueError('Sealed parent checkpoint differs')
        project = Path(__file__).resolve().parents[1]
        archive = Path(sealed['archiveRoot']).resolve()
        def verify_candidate():
            if archived and (report.get('campaignProtocol')!=frozen or not frozen.get('files')):
                raise ValueError('Archived report candidate binding differs')
            if not repair:
                mapped = sealed.get('archiveFiles') if archived else None
                if mapped is not None and (not isinstance(mapped, dict) or set(mapped) != set(frozen['files'])):
                    raise ValueError('Archived candidate file mapping differs from frozen inventory')
                for original,digest in frozen['files'].items():
                    relative = Path(mapped[original]) if mapped is not None else Path(original).resolve().relative_to(project)
                    if relative.is_absolute():
                        raise ValueError('Archived candidate path must be relative to archive root')
                    archived_path=(archive/relative).resolve()
                    if not archived_path.is_relative_to(archive) or hashlib.sha256(archived_path.read_bytes()).hexdigest()!=digest:
                        raise ValueError('Archived frozen parent candidate changed')
                return
            old_board_path=Path(sealed['frozenBoard']['path']).resolve()
            old_board_raw=old_board_path.read_bytes()
            if hashlib.sha256(old_board_raw).hexdigest()!=sealed['frozenBoard']['sha256']:
                raise ValueError('Historical v2 board hash changed')
            old_protocol=json.loads(old_board_raw)['protocol']
            if old_protocol['id']!='episode-1-five-day-acceptance-v2' or old_protocol['sourceCommit']!=sealed['sourceCommit']:
                raise ValueError('Historical v2 source identity differs')
            if report.get('campaignProtocol')!=frozen:
                raise ValueError('Historical v2 report binding differs')
            expected_files=old_protocol['controller']['files']
            actual_files={str(Path(path).resolve().relative_to(project)):digest for path,digest in frozen['files'].items()}
            if actual_files!=expected_files or len(actual_files)!=7:
                raise ValueError('Historical v2 file binding differs')
            binary=sealed['historicalBinary']
            dll='bin/Release/net10.0/CastleOfTheWinds.dll'
            if binary!={'path':dll,'sha256':actual_files[dll],'archiveAvailable':False}:
                raise ValueError('Historical binary recorded identity differs')
            # This failed parent executed no gameplay command. Preserve the sealed
            # DLL digest explicitly; unavailable old bytes are never executed or
            # claimed byte-equal to the repaired receiving candidate.
            for relative,digest in actual_files.items():
                if relative==dll:continue
                if not relative.startswith('analysis/') or not relative.endswith('.py'):
                    raise ValueError('Unexpected historical helper path')
                original=subprocess.check_output(['git','show',sealed['sourceCommit']+':CastleOfTheWinds/'+relative],cwd=project)
                if hashlib.sha256(original).hexdigest()!=digest:
                    raise ValueError('Historical helper differs from exact committed candidate')
            log=Path(sealed['failureLog']['path']).read_bytes()
            if hashlib.sha256(log).hexdigest()!=sealed['failureLog']['sha256'] or b'ValueError: Missing or truncated creature registry.' not in log:
                raise ValueError('Historical null-registry failure evidence differs')
        verify_candidate()
        if repair:
            prior=manifest.get('sealedHistoricalParent')
            if not prior or prior.get('kind'):
                raise ValueError('Harness repair requires the direct original v1 seal')
            ancestor=cls.sealed_protocol_parent(prior)
            if ancestor['lineage']['checkpointSha256']!=sealed['checkpointSha256']:
                raise ValueError('Harness repair changed the original checkpoint')
            events=[json.loads(line) for line in (folder/'journal.jsonl').read_text().splitlines() if line]
            counts=collections.Counter(e['kind'] for e in events)
            if any(counts[k] for k in ('command-intent','create-intent','save-intent','save-snapshot','ancestor-import')) or any(counts[k]!=1 for k in ('parent-import','reload-intent','reload-result','reload-complete','execution-start','execution-stop')):
                raise ValueError('Harness repair parent includes gameplay or repeated attempts')
            reload_event=next(e for e in events if e['kind']=='reload-result')
            if reload_event.get('status')!=200 or reload_event.get('saveSha256')!=sealed['checkpointSha256']:
                raise ValueError('Harness repair parent did not complete the original checkpoint load')
        class HistoricalRecorder(cls):
            def append(self,event):raise ValueError('Sealed parent is read-only')
            def begin_execution(self):raise ValueError('Sealed parent cannot resume')
            def budget(self,reload=False):raise ValueError('Sealed parent cannot resume')
            def request(self,*args,**kwargs):raise ValueError('Sealed parent cannot send HTTP')
            def pointer(self):
                return json.loads(self.pointer_path.read_bytes()) if self.pointer_path.exists() else None
            def verify_protocol(self,binding=None):
                if binding is not None or self.folder.resolve()!=folder.resolve():
                    raise ValueError('Sealed parent is read-only and cannot resume')
                verify_candidate()
        source = HistoricalRecorder.linked_parent(report_path)
        if source['lineage']['checkpointSha256'] != sealed['checkpointSha256']:
            raise ValueError('Sealed parent checkpoint hash changed')
        return source

    @classmethod
    def create_protocol_continuation(cls, folder, profile, base, protocol):
        archived=protocol['continuationParent'].get('kind')=='archived-candidate'
        if not archived and (protocol.get('caseId') != 'A/D0' or not (str(protocol.get('protocolId','')).endswith('-v2') or protocol.get('protocolId')=='episode-1-five-day-acceptance-v2-harness-repair')):
            raise ValueError('Sealed continuation is restricted to the approved v2 A/D0 case')
        source = cls.sealed_protocol_parent(protocol['continuationParent'])
        repair=protocol.get('protocolId')=='episode-1-five-day-acceptance-v2-harness-repair'
        if repair != (protocol['continuationParent'].get('kind')=='null-registry-harness-repair'):
            raise ValueError('Harness repair requires its explicit sealed failure kind')
        previous = source['parent'].manifest['profile']
        if protocol['continuationParent'].get('kind')=='null-registry-harness-repair':
            old_protocol=json.loads(Path(protocol['continuationParent']['frozenBoard']['path']).read_bytes())['protocol']
            policy=hashlib.sha256(canonical({k:v for k,v in old_protocol.items() if k not in ('id','state','sourceCommit','controller','cases','artifactRoot','freezeEvidence','amendment')})).hexdigest()
            if protocol.get('policySha256')!=policy:raise ValueError('Harness repair cannot amend controller policy')
        old_protocol = source['parent'].manifest['campaignProtocol']
        if archived and protocol.get('caseId')!=old_protocol['caseId']:
            raise ValueError('Archived continuation cannot replace its original case')
        if protocol['phaseDeadlineUtc'] != old_protocol['phaseDeadlineUtc']:
            amendment=protocol.get('amendment',{})
            if (not isinstance(amendment,dict) or not archived or amendment.get('previousPhaseDeadlineUtc')!=old_protocol['phaseDeadlineUtc'] or
                    amendment.get('parentReportSha256')!=protocol['continuationParent']['sha256'] or
                    not isinstance(amendment.get('reason'),str) or not amendment['reason'].strip() or
                    protocol_deadline(protocol)<=protocol_deadline(old_protocol)):
                raise ValueError('Sealed continuation cannot change deadline without its explicit bound amendment')
        for key in ('attributes','female','startingSpell','difficulty'):
            if profile[key] != previous[key]: raise ValueError('Sealed continuation profile differs: '+key)
        if datetime.fromisoformat(profile['fixedClock']) != datetime.fromisoformat(previous['fixedClock']):
            raise ValueError('Sealed continuation clock differs')
        limits = source['lineage']['globalLimits']
        if (protocol['budgets']['recordedIntents'] != limits['maxCommands'] or
                protocol['budgets']['loads'] != limits['maxReloads'] or
                protocol['budgets']['executionSeconds'] != previous['maxSeconds']):
            raise ValueError('Sealed continuation cannot change original cumulative budgets')
        lineage = source['lineage']
        lineage['previousExecutionSeconds'] = source['parent'].execution_seconds()
        if (lineage['previousBudgetIntents'] >= limits['maxCommands'] or
                lineage['previousReloads'] >= limits['maxReloads'] or
                lineage['previousExecutionSeconds'] >= protocol['budgets']['executionSeconds']):
            raise ValueError('Sealed parent cumulative budget exhausted')
        recorder = cls.create(folder,profile,base,protocol=protocol)
        recorder.manifest['lineage'] = lineage
        recorder.manifest['sealedHistoricalParent'] = protocol['continuationParent']
        durable_write(recorder.folder/'manifest.json',canonical(recorder.manifest))
        name = 'parent-'+source['checkpoint']['save']
        durable_write(recorder.folder/'saves'/name,source['raw'],exclusive=True)
        atomic_pointer(recorder.pointer_path,dict(source['checkpoint'],save=name))
        recorder.append(dict(kind='parent-import',save=name,sha256=lineage['checkpointSha256'],
            parentReportSha256=lineage['parentReportSha256'],lineage=lineage))
        return recorder

    @classmethod
    def create_linked(cls, folder, report_path, base, commands, reloads, seconds):
        source=cls.linked_parent(report_path);lineage=source['lineage'];limits=lineage['globalLimits']
        if seconds>MAX_CONTINUATION_SECONDS:raise ValueError('Linked phase exceeds the maximum declared window')
        if any(type(x) is not int or x<=0 for x in (commands,reloads,seconds)):
            raise ValueError('Linked phase limits must be positive integers')
        if (lineage['previousBudgetIntents']+commands>limits['maxCommands'] or
                lineage['previousReloads']+reloads>limits['maxReloads']):
            raise ValueError('Linked phase exceeds the original cumulative budget')
        profile=dict(source['parent'].manifest['profile'],maxCommands=commands,maxReloads=reloads,maxSeconds=seconds)
        if source['parent'].manifest.get('campaignProtocol'):
            raise ValueError('Frozen campaign protocol permits only same-run resumes, not linked child directories')
        recorder=cls.create(folder,profile,base)
        recorder.manifest['lineage']=lineage
        durable_write(recorder.folder/'manifest.json',canonical(recorder.manifest))
        name='parent-'+source['checkpoint']['save']
        durable_write(recorder.folder/'saves'/name,source['raw'],exclusive=True)
        atomic_pointer(recorder.pointer_path,dict(source['checkpoint'],save=name))
        recorder.append(dict(kind='parent-import',save=name,sha256=lineage['checkpointSha256'],
                             parentReportSha256=lineage['parentReportSha256'],lineage=lineage))
        return recorder

    def _verified_ancestor(self, report_path, save_name):
        """Reload an actual checkpoint ancestor through the frozen report chain.

        This imports recorded bytes, never creates a character or resets a budget.
        The selected save must precede the frozen checkpoint by save-parent links;
        another branch in the same journal is not sufficient provenance.
        """
        if not isinstance(save_name, str) or Path(save_name).name != save_name:
            raise ValueError('Ancestor save must be a local recorded name')
        wanted = Path(report_path).resolve()
        current = self
        seen = set()
        source = None
        identity = self.manifest['profile']
        while current.manifest.get('lineage'):
            lineage = current.manifest['lineage']
            path = Path(lineage['parentReport']).resolve()
            if path in seen:
                raise ValueError('Cyclic ancestor report chain')
            seen.add(path)
            # Reopen to verify every bound artifact, including the current link.
            current = type(self)(current.folder)
            candidate = (type(self).sealed_protocol_parent(current.manifest['sealedHistoricalParent'])
                if current.manifest.get('sealedHistoricalParent') else type(self).linked_parent(path))
            if path == wanted and not candidate['report'].get('manifestSha256'):
                raise ValueError('Ancestor report must bind its manifest hash')
            for key in ('attributes', 'female', 'startingSpell', 'difficulty', 'fixedClock'):
                if candidate['parent'].manifest['profile'][key] != identity[key]:
                    raise ValueError('Ancestor profile differs: ' + key)
            if path == wanted:
                source = candidate
            current = candidate['parent']
        if source is None:
            raise ValueError('Report is outside the current frozen ancestor chain')
        events = source['parent'].events()
        saves = {}
        for event in events:
            if event['kind'] == 'save-snapshot':
                saves.setdefault(event['sha256'], []).append(event)
        digest = source['checkpoint']['sha256']
        selected = None
        visited = set()
        while digest in saves and digest not in visited:
            visited.add(digest)
            selected = next((e for e in saves[digest] if e['name'] == save_name), None)
            if selected is not None:
                break
            digest = next((e.get('parentSha256') for e in saves[digest]
                           if e.get('parentSha256') != digest), None)
        if selected is None:
            raise ValueError('Save is not an ancestor of the frozen checkpoint')
        raw = (source['parent'].folder / 'saves' / save_name).read_bytes()
        digest = hashlib.sha256(raw).hexdigest()
        if digest != selected['sha256']:
            raise ValueError('Ancestor save hash changed')
        return source, raw, digest

    def import_ancestor(self, report_path, save_name, reason):
        if not isinstance(reason, str) or not reason.strip():
            raise ValueError('Ancestor reload requires a reason')
        source, raw, digest = self._verified_ancestor(report_path, save_name)
        wanted = Path(report_path).resolve()
        self.budget(reload=True)  # No imports, pointer changes or HTTP if exhausted.
        name = 'ancestor-' + digest + '.sav'
        destination = self.folder / 'saves' / name
        if destination.exists():
            if destination.read_bytes() != raw:
                raise ValueError('Imported ancestor bytes changed')
        else:
            durable_write(destination, raw, exclusive=True)
        self.append(dict(kind='ancestor-import', save=name, sha256=digest,
                         sourceReport=str(wanted), sourceSave=save_name,
                         sourceReportSha256=source['lineage']['parentReportSha256'],
                         reason=reason))
        return dict(save=name, sha256=digest)

    def reload_ancestor(self, report_path, save_name, reason):
        imported = self.import_ancestor(report_path, save_name, reason)
        name, digest = imported['save'], imported['sha256']
        atomic_pointer(self.pointer_path, dict(self.pointer(), save=name, sha256=digest))
        return self.reload()

    def reload_recorded_bytes(self, raw, reason, *, retain_live_context=False):
        digest=hashlib.sha256(raw).hexdigest()
        event=next((e for e in reversed(self.events()) if e['kind'] in ('save-snapshot','parent-import','ancestor-import')
                    and e['sha256']==digest),None)
        if event is None:raise ValueError('Refusing to load bytes outside this recorded same-character lineage')
        if event['kind']=='ancestor-import':
            source, verified, ancestor_digest = self._verified_ancestor(event['sourceReport'], event['sourceSave'])
            if (ancestor_digest != digest or verified != raw or
                    source['lineage']['parentReportSha256'] != event['sourceReportSha256']):
                raise ValueError('Imported ancestor provenance changed')
        name=event.get('name',event.get('save'))
        if (self.folder/'saves'/name).read_bytes()!=raw:raise ValueError('Recorded checkpoint bytes changed')
        self.budget(reload=True)
        self.append(dict(kind='checkpoint-selection',save=name,sha256=digest,reason=reason))
        atomic_pointer(self.pointer_path,dict(self.pointer(),save=name,sha256=digest))
        return self.reload(retain_live_context=retain_live_context)

    def recorded_urlopen(self, request, data=None, timeout=None, **kwargs):
        try:return self._recorded_urlopen(request,data,timeout,**kwargs)
        except RecordedRequestError as error:
            url=request.full_url if isinstance(request,urllib.request.Request) else request
            raise urllib.error.HTTPError(url,error.status,str(error),{},io.BytesIO(error.raw)) from error

    def _recorded_urlopen(self, request, data=None, timeout=None, **kwargs):
        """Controller transport: no unrecorded game mutations, saves or reloads."""
        url=request.full_url if isinstance(request,urllib.request.Request) else request
        parsed=urllib.parse.urlsplit(url);base=urllib.parse.urlsplit(self.base)
        if (parsed.scheme,parsed.netloc)!=(base.scheme,base.netloc):
            raise ValueError('Recorded campaign request targets another server')
        path=parsed.path+('?' + parsed.query if parsed.query else '')
        body=data if data is not None else request.data if isinstance(request,urllib.request.Request) else None
        if isinstance(request,urllib.request.Request):
            method=getattr(request,'method',None) or ('POST' if body is not None else 'GET')
        else:method='POST' if body is not None else 'GET'
        if method=='POST' and path=='/api/games/load':
            result=self.reload_recorded_bytes(body,'controller load of an already recorded checkpoint',retain_live_context=True)
            raw=canonical(result)
        elif method=='POST' and path=='/api/games':
            expected={key:self.manifest['profile'][key] for key in ('attributes','female','startingSpell','difficulty')}
            if canonical(json.loads(body))!=canonical(expected):raise ValueError('Create request differs from recorded profile')
            if self.pointer() or any(e['kind']=='create-intent' for e in self.events()):
                raise RuntimeError('Recorded HTTP forbids a second character creation')
            raw=canonical(self.create_game())
        elif method=='POST':
            pointer=self.pointer();prefix='/api/games/'+pointer['sessionId']
            if not path.startswith(prefix+'/'):raise ValueError('Linked campaign forbids creation or another session mutation')
            status,raw=self.command(path[len(prefix):],json.loads(body),raw_response=True)
            if status!=200:raise urllib.error.HTTPError(url,status,'Recorded command failed',{},io.BytesIO(raw))
        elif method=='GET' and parsed.path.endswith('/save'):
            if parsed.path!='/api/games/'+self.pointer()['sessionId']+'/save':raise ValueError('Save must name the current session')
            saved=self.save();raw=(self.folder/'saves'/saved['name']).read_bytes()
        elif method=='GET':
            self.append(dict(kind='observe-intent',method=method,path=path))
            status,raw=self.request(method,path,body,'application/octet-stream') if body is not None else self.request(method,path)
            observation = dict(kind='observe-result',status=status,bytes=len(raw),sha256=hashlib.sha256(raw).hexdigest())
            if status == 200 and parsed.path.endswith('/scene'):
                scene_path = self.folder / 'latest-scene.json'
                temporary = self.folder / f'.latest-scene.{os.getpid()}.tmp'
                try:
                    durable_write(temporary, raw, exclusive=True)
                    os.replace(temporary, scene_path)
                finally:
                    temporary.unlink(missing_ok=True)
                observation['latestScene'] = scene_path.name
            self.append(observation)
            if status!=200:raise urllib.error.HTTPError(url,status,'Recorded observation failed',{},io.BytesIO(raw))
        else:raise ValueError('Unsupported recorded HTTP method')
        return urllib.response.addinfourl(io.BytesIO(raw),{},url,200)

    def events(self):
        if not self.journal_path.exists():
            return []
        return [json.loads(line) for line in self.journal_path.read_text().splitlines() if line]

    def _journal_signature(self):
        try:
            stat = self.journal_path.stat()
        except FileNotFoundError:
            return None
        return (stat.st_dev, stat.st_ino, stat.st_size, stat.st_mtime_ns, stat.st_ctime_ns)

    def _checked_events(self):
        signature = self._journal_signature()
        if getattr(self, '_checked_signature', object()) != signature:
            events = self.events()
            self._checked_signature = signature if signature == self._journal_signature() else object()
            self._checked_journal = events
        return self._checked_journal

    def append(self, event):
        event = {'at': time.time(), **event}
        before = self._journal_signature()
        cached = hasattr(self, '_checked_journal') and self._checked_signature == before
        encoded = canonical(event) + b'\n'
        descriptor = os.open(self.journal_path, os.O_WRONLY | os.O_APPEND | os.O_CREAT, 0o600)
        with os.fdopen(descriptor, 'ab') as file:
            file.write(encoded)
            file.flush()
            os.fsync(file.fileno())
        after = self._journal_signature()
        if cached and before is not None and after is not None and after[:2] == before[:2] and after[2] == before[2] + len(encoded):
            self._checked_journal.append(json.loads(encoded))
            self._checked_signature = after
        else:
            self._checked_signature = object()
        return event

    def pointer(self):
        pointer = json.loads(self.pointer_path.read_text()) if self.pointer_path.exists() else None
        # A completed HTTP create/load can precede an interrupted atomic rename.
        # The journal contains the new ID, so recovery must not repeat the POST.
        for event in reversed(self._checked_events()):
            if event['kind'] in ('create-result', 'reload-result') and event['status'] == 200:
                if pointer is None or pointer['sessionId'] != event['sessionId']:
                    pointer = {'sessionId': event['sessionId'], 'save': event.get('save'),
                               'sha256': event.get('saveSha256')}
                    atomic_pointer(self.pointer_path, pointer)
                break
        return pointer

    def budget(self, reload=False):
        profile = self.manifest['profile']
        events = self._checked_events()
        now = time.time()
        original = self.manifest['startedAt'] <= now <= self.manifest['startedAt'] + profile['maxSeconds']
        continuation = any(event['kind'] in ('continuation-window', 'revised-procedure-window') and
                           event['start'] <= now <= event['deadline'] for event in events)
        if self.manifest.get('lineage'):continuation=False
        frozen = self.manifest.get('campaignProtocol')
        if frozen:
            self.verify_protocol()
            used_seconds = self.execution_seconds()
            if now >= protocol_deadline(frozen):
                raise RuntimeError('Campaign protocol phase deadline exhausted')
            original = (used_seconds < frozen['budgets']['executionSeconds'] and
                        used_seconds - self.manifest.get('lineage',{}).get('previousExecutionSeconds',0) < profile['maxSeconds'])
            continuation = False
        if not original and not continuation:
            raise RuntimeError('Total elapsed-time budget exhausted')
        command_limit = next((event['toLimit'] for event in events if event['kind'] == 'command-budget-amendment'), profile['maxCommands'])
        lineage=self.manifest.get('lineage')
        if lineage:
            command_limit=profile['maxCommands']
            used=sum(event['kind'] in ('create-intent','command-intent','save-intent','reload-intent') for event in events)
            if lineage['previousBudgetIntents']+used>=lineage['globalLimits']['maxCommands']:
                raise RuntimeError('Original cumulative command budget exhausted')
            if reload and lineage['previousReloads']+sum(event['kind']=='reload-intent' for event in events)>=lineage['globalLimits']['maxReloads']:
                raise RuntimeError('Original cumulative reload budget exhausted')
        if sum(event['kind'] in ('create-intent', 'command-intent', 'save-intent', 'reload-intent') for event in events) >= command_limit:
            raise RuntimeError('Total command budget exhausted')
        if reload and sum(event['kind'] == 'reload-intent' for event in events) >= profile['maxReloads']:
            raise RuntimeError('Total reload budget exhausted')

    def continue_window(self, seconds):
        """Declare the single extra wall-clock window, retaining this character and caps."""
        if self.manifest.get('campaignProtocol'):raise RuntimeError('Frozen campaign protocol budgets cannot be amended')
        if self.manifest.get('lineage'):raise RuntimeError('Linked phase limits are fixed; no in-place budget extension')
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
        if self.manifest.get('campaignProtocol'):raise RuntimeError('Frozen campaign protocol budgets cannot be amended')
        if self.manifest.get('lineage'):raise RuntimeError('Linked phase limits are fixed; no in-place budget extension')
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
        if self.manifest.get('campaignProtocol'):raise RuntimeError('Frozen campaign protocol budgets cannot be amended')
        if self.manifest.get('lineage'):raise RuntimeError('Linked phase limits are fixed; no in-place budget extension')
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
            with self._urlopen(request, timeout=30) as response:
                return response.status, response.read()
        except urllib.error.HTTPError as error:
            with error:
                return error.code, error.read()

    @staticmethod
    def validate_base(base):
        parsed = urllib.parse.urlparse(base)
        if parsed.scheme != 'http' or parsed.hostname not in ('localhost', '127.0.0.1') or parsed.path not in ('', '/'):
            raise ValueError('The recorder requires a local HTTP server base URL')

    def bind_host(self, base):
        """A restarted HTTP host is transport metadata, never a budget/profile reset."""
        self.validate_base(base)
        self.base=base.rstrip('/')
        self.append(dict(kind='host-binding',base=self.base))

    def create_game(self):
        pointer = self.pointer()
        events = self.events()
        if pointer and events and events[-1]['kind'] == 'create-result' and events[-1]['status'] == 200:
            return events[-1]['response']
        if pointer or any(e['kind'] not in ('observe-intent','observe-result','host-binding','execution-start','execution-stop') for e in events):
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

    def command(self, endpoint, body, *, raw_response=False):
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
        if raw_response:return status,raw
        if status != 200:
            raise RecordedRequestError(f'{endpoint} returned HTTP {status}: {raw[:500]!r}',status,raw)
        if result is None:
            raise RuntimeError(f'{endpoint} returned a non-JSON HTTP 200 response')
        return result

    def observe(self, scene=False, *, final=False):
        pointer = self.pointer()
        if not pointer:
            raise RuntimeError('Create a game first')
        if final and scene:raise ValueError('Final observation must not invoke scene painting')
        if not final:self.budget()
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
            raise RecordedRequestError(f'Save returned HTTP {status}: {raw[:500]!r}',status,raw)
        digest = hashlib.sha256(raw).hexdigest()
        name = f"{len(self.events()):06d}-{digest[:16]}.sav"
        durable_write(self.folder / 'saves' / name, raw, exclusive=True)
        self.append({'kind': 'save-snapshot', 'name': name, 'sha256': digest, 'bytes': len(raw),
                     'parentSha256': previous})
        atomic_pointer(self.pointer_path, {'sessionId': pointer['sessionId'], 'save': name, 'sha256': digest})
        return {'name': name, 'sha256': digest, 'bytes': len(raw), 'parentSha256': previous}

    def reload(self, *, retain_live_context=False):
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
        path = '/api/games/load'
        if retain_live_context:
            path += '?currentGameId=' + urllib.parse.quote(pointer['sessionId'], safe='')
        self.append({'kind': 'reload-intent', 'name': pointer['save'], 'sha256': pointer['sha256'],
                     'path': path, 'loadContext': 'live-application' if retain_live_context else 'fresh-process',
                     'sourceSessionId': pointer['sessionId']})
        status, response = self.request('POST', path, raw, 'application/octet-stream')
        result = json.loads(response) if status == 200 else None
        self.append({'kind': 'reload-result', 'status': status, 'sha256': hashlib.sha256(response).hexdigest(),
                     'sessionId': result['id'] if result else None, 'save': pointer['save'],
                     'saveSha256': pointer['sha256'], 'response': result})
        if status != 200:
            raise RecordedRequestError(f'Load returned HTTP {status}: {response[:500]!r}',status,response)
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
