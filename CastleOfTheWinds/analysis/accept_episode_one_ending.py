"""Measured, non-CI acceptance run for a fresh Episode I campaign to Part One."""
import argparse
import os
import json
import hashlib
import socket
import subprocess
import sys
import time
import urllib.parse
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DLL = ROOT / 'bin/Release/net10.0/CastleOfTheWinds.dll'
SOURCE = ROOT.parent / 'castwind'
ACCEPTANCE_PROCEDURE = None


def start_server(env):
    with socket.socket() as listener:
        listener.bind(('127.0.0.1', 0))
        address = f'http://127.0.0.1:{listener.getsockname()[1]}'
    process = subprocess.Popen(['dotnet', str(DLL), '--source', str(SOURCE)], cwd=ROOT,
                               env=env | {'CASTLE_HTTP_URL': address, 'COTW_DEV_STEP_STATE': '1',
                                          'DOTNET_USE_POLLING_FILE_WATCHER': '1'},
                               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
    for _ in range(100):
        if process.poll() is not None:
            raise RuntimeError(f'HTTP server exited with status {process.returncode}')
        try:
            urllib.request.urlopen(address + '/api/episodes', timeout=1).close()
            return process, address
        except OSError:
            time.sleep(.1)
    process.terminate()
    process.wait(timeout=5)
    raise TimeoutError('HTTP server did not become ready')


def native_matched_death_details(output):
    lines=output.splitlines()
    death=None
    for index,line in enumerate(lines):
        if not line.startswith('PUBLIC_') or 'Killed by ' not in line:continue
        if 'native-managed-public-match' in line:
            death=(line,line)
        elif line.startswith(('PUBLIC_DEATH ','PUBLIC_HEAL_DEATH ')) and index+1<len(lines):
            following=lines[index+1]
            if '_CLASSIFICATION ' not in following:continue
            try:comparison=json.loads(following.split('_CLASSIFICATION ',1)[1])
            except json.JSONDecodeError:continue
            if comparison.get('status')=='native-managed-public-match':death=(line,following)
    return death


def has_native_matched_death(output, comparisons):
    return native_matched_death_details(output) is not None


def death_recovery_checkpoint(primary):
    if not primary.is_file():return primary
    selected=primary
    previous=json.loads(primary.with_suffix(primary.suffix+'.json').read_text())
    for candidate in sorted(primary.parent.glob(primary.stem+'-retreat-area*'+primary.suffix)):
        progress=json.loads(candidate.with_suffix(candidate.suffix+'.json').read_text())
        old_weapon=previous.get('normalWeaponDamageScore');new_weapon=progress.get('normalWeaponDamageScore')
        improved_weapon=(old_weapon is not None and new_weapon is not None and new_weapon>old_weapon)
        if (progress['level']>=previous['level'] and progress['experience']>=previous['experience'] and
                ((progress['level'],progress['experience'])>(previous['level'],previous['experience']) or improved_weapon) and
                progress['health']>=previous['health'] and progress['mana']>=previous['mana']):
            selected,previous=candidate,progress
    return selected


def public_game_id(output):
    for line in output.splitlines():
        if line.startswith('PUBLIC_GAME_ID /api/games/'):
            return line.rsplit('/', 1)[1]
    return None


ACTIVE_RECORDER = None
FINAL_OBSERVATION = None
PERSISTENCE_PROOF = None

def report_result(started, budget, code, outcome, detail=None):
    global FINAL_OBSERVATION
    recorded_artifacts={}
    if ACTIVE_RECORDER is not None:
        if FINAL_OBSERVATION is None:
            try:FINAL_OBSERVATION=ACTIVE_RECORDER.observe(final=True)
            except Exception as error:FINAL_OBSERVATION=dict(error=str(error))
        actual_winner=FINAL_OBSERVATION.get('state',{}).get('deathReason')=='A Total Winner'
        if actual_winner:
            try:
                events=ACTIVE_RECORDER.events()
                for name in ('pre-ending.sav','ending.sav'):
                    path=Path(ACCEPTANCE_PROCEDURE['artifactRoot'])/name
                    raw=path.read_bytes();digest=hashlib.sha256(raw).hexdigest()
                    if not any(e['kind']=='save-snapshot' and e['sha256']==digest for e in events):
                        raise RuntimeError('Winner artifact is not a recorded save: '+name)
                    recorded_artifacts[name]=dict(bytes=len(raw),sha256=digest)
            except (OSError,RuntimeError) as error:
                code=1;outcome='winner-artifact-not-recorded';detail=str(error)
        if outcome=='completed' and not actual_winner:
            code=1;outcome='campaign-finished-without-observed-winner'
        try:ACTIVE_RECORDER.budget()
        except RuntimeError as error:
            if not actual_winner:code=1;outcome='budget-exceeded';detail=str(error)
    if ACTIVE_RECORDER and ACTIVE_RECORDER.manifest.get('campaignProtocol'):
        try:from .record_public_campaign import protocol_deadline
        except ImportError:from record_public_campaign import protocol_deadline
        if time.time()>=protocol_deadline(ACTIVE_RECORDER.manifest['campaignProtocol']):
            code=1;outcome='budget-exceeded';detail='Campaign protocol phase deadline exhausted'
        if ACTIVE_RECORDER.execution_seconds() > ACTIVE_RECORDER.manifest['campaignProtocol']['budgets']['executionSeconds']:
            code=1;outcome='budget-exceeded';detail='Cumulative active execution budget exhausted'
    elapsed=round(time.monotonic()-started,3)
    print(f'ENDING_ACCEPTANCE elapsedSeconds={elapsed} budgetSeconds={budget} exitCode={code} outcome={outcome}',flush=True)
    if ACCEPTANCE_PROCEDURE is not None:
        record=ACCEPTANCE_PROCEDURE|{'event':'outcome','elapsedSeconds':elapsed,'exitCode':code,'outcome':outcome}
        if detail:record['detail']=detail
        print('ACCEPTANCE_ATTEMPT_RESULT '+json.dumps(record,separators=(',',':')),flush=True)
        log=Path(ACCEPTANCE_PROCEDURE['logPath']);log.parent.mkdir(parents=True,exist_ok=True)
        with log.open('a') as stream:stream.write(json.dumps(record,separators=(',',':'))+'\n')
    if ACTIVE_RECORDER is not None:
        recorder=ACTIVE_RECORDER
        observation=FINAL_OBSERVATION
        state=observation.get('state',{})
        events=recorder.events();winner=state.get('deathReason')=='A Total Winner'
        artifacts=recorded_artifacts
        try:recorder.budget();budget_status='within-budget'
        except RuntimeError as error:budget_status=str(error)
        prior_path=recorder.folder.parent/'final-report.json'
        original_outcome=json.loads(prior_path.read_text()).get('originalOutcome',outcome) if prior_path.exists() else outcome
        report=dict(result=outcome,winner=winner,budgetStatus=budget_status,difficulty=recorder.manifest['profile']['difficulty'],
            checkpoint=recorder.pointer(),cumulativeBudgetIntents=sum(e['kind'] in ('create-intent','command-intent','save-intent','reload-intent') for e in events),
            cumulativeReloads=sum(e['kind']=='reload-intent' for e in events),creations=sum(e['kind']=='create-intent' for e in events),
            originalProfile=recorder.manifest['profile'],originalStartedAt=recorder.manifest['startedAt'],originalOutcome=original_outcome,
            journalSHA256=hashlib.sha256(recorder.journal_path.read_bytes() if recorder.journal_path.exists() else b'').hexdigest(),journalEvents=len(events),
            manifestSha256=hashlib.sha256((recorder.folder/'manifest.json').read_bytes()).hexdigest(),endingArtifacts=artifacts,
            finalObservation=observation)
        lineage=recorder.manifest.get('lineage')
        if lineage:
            report.update(cumulativeBudgetIntents=lineage['previousBudgetIntents']+report['cumulativeBudgetIntents'],
                cumulativeReloads=lineage['previousReloads']+report['cumulativeReloads'],creations=lineage['creations'],
                originalProfile=lineage['originalProfile'],originalStartedAt=lineage['originalStartedAt'],
                originalOutcome=lineage['originalOutcome'],parentOutcome=lineage['parentOutcome'])
        if recorder.manifest.get('campaignProtocol'):
            report.update(campaignProtocol=recorder.manifest['campaignProtocol'],cumulativeExecutionSeconds=recorder.execution_seconds(),freshProcessPersistence=outcome=='completed' and code==0 and PERSISTENCE_PROOF is not None,persistenceProof=PERSISTENCE_PROOF)
        (recorder.folder.parent/'final-report.json').write_text(json.dumps(report,indent=2)+'\n')
        if recorder.manifest.get('campaignProtocol'):
            # Keep ownership through proof/report I/O; seal final journal metadata before release.
            recorder.end_execution(release=False)
            try:
                report.update(cumulativeExecutionSeconds=recorder.execution_seconds(),
                    journalSHA256=hashlib.sha256(recorder.journal_path.read_bytes()).hexdigest(),
                    journalEvents=len(recorder.events()))
                (recorder.folder.parent/'final-report.json').write_text(json.dumps(report,indent=2)+'\n')
            except BaseException:
                recorder.append(dict(kind='execution-start',reason='report-finalization-failed'))
                raise
            recorder.release_execution()
    return code


def validate_attempt_slot(log_path, index, resume=False, harness_retry=False, difficulty=0):
    attempts = []
    if log_path.is_file():
        for line in log_path.read_text().splitlines():
            record = json.loads(line)
            if record.get('attemptIndex') == index:attempts.append(record)
    started = any(record.get('event') == 'start' for record in attempts)
    if resume or harness_retry:
        if any(record.get('difficulty', 0) != difficulty for record in attempts):
            raise ValueError(f'Acceptance attempt {index} belongs to a different difficulty.')
    if harness_retry:
        outcomes=[record for record in attempts if record.get('event')=='outcome']
        if not started or any(record.get('event')=='matched-death' for record in attempts) or not outcomes or outcomes[-1].get('outcome')!='subprocess-failed':
            raise ValueError('A same-slot retry requires a logged harness failure before any matched death.')
    elif resume and not started:
        raise ValueError(f'Cannot resume unrecorded acceptance attempt {index}.')
    elif not resume and started:
        raise ValueError(f'Acceptance attempt slot {index} is already recorded; refusing a replacement run.')


def initialize_imported_checkpoint(recorder, loaded, target):
    """Publish the actual imported save before the controller can fail or retreat."""
    try:from .record_public_campaign import durable_write, atomic_pointer
    except ImportError:from record_public_campaign import durable_write, atomic_pointer
    pointer=recorder.pointer()
    raw=(recorder.folder/'saves'/pointer['save']).read_bytes()
    if hashlib.sha256(raw).hexdigest()!=pointer['sha256']:
        raise ValueError('Imported checkpoint hash changed before controller handoff')
    state=loaded['state'];area=state['area']
    status,response=recorder.request('GET','/__dev/games/'+loaded['id']+'/step-state')
    if status!=200:raise ValueError('Cannot inspect actual imported checkpoint progress')
    data=bytes.fromhex(json.loads(response)['state']['data'])
    if len(data)!=65536:raise ValueError('Imported checkpoint inspection requires complete native data')
    checkpoint=dict(rank=area if 2<=area<=20 else 0,area=area,position=[state['x'],state['y']],
        health=state['health'],maximumHealth=state['maximumHealth'],level=state['level'],
        mana=state['mana'],maximumMana=state.get('maximumMana',0),
        experience=int.from_bytes(data[0x4d06:0x4d0a],'little'),wallet=state['wallet'],
        bag=sorted([[item['name'],item['price']] for item in state.get('bag',[])]),
        equipment=sorted([[item['name'],item['slot']] for item in state.get('equipment',[]) if item.get('name')!='Empty']))
    target=Path(target);target.parent.mkdir(parents=True,exist_ok=True)
    temporary=target.with_name(target.name+f'.{os.getpid()}.tmp')
    durable_write(temporary,raw,exclusive=True)
    try:os.replace(temporary,target)
    finally:temporary.unlink(missing_ok=True)
    atomic_pointer(target.with_suffix(target.suffix+'.json'),checkpoint)
    return checkpoint


def run_linked_phase(args):
    """One explicitly bounded same-character phase; manual console is the default."""
    try:from .record_public_campaign import CampaignRecorder
    except ImportError:from record_public_campaign import CampaignRecorder
    source=CampaignRecorder.linked_parent(args.linked_parent_report)
    profile=source['parent'].manifest['profile']
    if profile['difficulty']!=args.difficulty:raise ValueError('Linked parent belongs to another difficulty')
    if args.resume or args.retry_harness:raise ValueError('Linked phase has its own recorded initial reload; do not combine legacy resume flags')
    if args.phase_run.exists():raise ValueError('Linked phase directory already exists; refusing a silent budget or deadline reset')
    artifact_root=(args.artifact_dir or args.phase_run.parent/'artifacts').resolve()
    log=(args.attempt_log or args.phase_run.parent/'acceptance.jsonl').resolve()
    validate_attempt_slot(log,1)
    env=os.environ|dict(COTW_TEST_NOW=profile['fixedClock'],COTW_DIFFICULTY=str(profile['difficulty']),
        COTW_ATTRIBUTES=json.dumps(profile['attributes']),COTW_STARTING_SPELL=str(profile['startingSpell']),
        COTW_PREFERRED_SPELL='5',COTW_MIN_LEVEL_BEFORE_DESCENT='1',TZ='PST8PDT',
        COTW_PREENDING_SAVE_PATH=str(artifact_root/'pre-ending.sav'),
        COTW_ENDING_SAVE_PATH=str(artifact_root/'ending.sav'),
        COTW_DEEPEST_SAVE_PATH=str(artifact_root/'deepest.sav'),COTW_REPORT_GAME_ID='1')
    env['COTW_STEP_FAILURE_PATH']=str(artifact_root/'step-failure.json')
    process,address=start_server(env)
    recorder=None;outcome='linked-phase-failed';code=1;ending_artifacts={}
    try:
        recorder=CampaignRecorder.create_linked(args.phase_run,args.linked_parent_report,address,
            args.phase_commands,args.phase_loads,args.phase_seconds)
        artifact_root.mkdir(parents=True,exist_ok=True);log.parent.mkdir(parents=True,exist_ok=True)
        record=dict(event='start',kind='linked-phase',attemptIndex=1,difficulty=args.difficulty,
            parent=recorder.manifest['lineage'],mode=args.linked_mode,
            policy='manual recorded guard-first inputs' if args.linked_mode=='console' else 'unchanged automatic controller; boss-first, not the manual D0 guard-first policy')
        with log.open('a') as stream:stream.write(json.dumps(record)+'\n')
        loaded=recorder.reload()  # The initial native-save import consumes BOTH command and reload budget.
        env.update(CASTLE_HTTP_BASE=address,COTW_CAMPAIGN_RECORDER_DIR=str(recorder.folder.resolve()),
            COTW_CONTINUE_GAME_ID=loaded['id'],COTW_CONTINUE_CAMPAIGN='1',
            COTW_DEEPEST_RANK=str(loaded['state']['area']))
        deadline=recorder.manifest['startedAt']+args.phase_seconds
        if args.linked_mode=='console':
            import code as console
            import signal
            old_env=os.environ.copy();old_opener=urllib.request.urlopen
            old_handler=signal.getsignal(signal.SIGALRM)
            try:
                os.environ.update(env)
                script=ROOT/'analysis/check_dungeon_entry_http.py';text=script.read_text()
                namespace=dict(__name__='__main__',__file__=str(script))
                exec(compile(text[:text.index("continue_game_id=os.environ.get('COTW_CONTINUE_GAME_ID')")],str(script),'exec'),namespace)
                def expired(*_):raise SystemExit('Linked phase deadline reached')
                signal.signal(signal.SIGALRM,expired);signal.setitimer(signal.ITIMER_REAL,max(0.001,deadline-time.time()))
                try:
                    console.interact(banner='Recorded linked phase: recorder and canonical helpers; manual inputs only. No new character, overdraw, grid search or automatic tactic changes.',
                        local=dict(recorder=recorder,helpers=namespace))
                    outcome='manual-console-stopped'
                except SystemExit:
                    outcome='phase-time-budget-exhausted' if time.time()>=deadline else 'manual-console-stopped'
            finally:
                signal.setitimer(signal.ITIMER_REAL,0);signal.signal(signal.SIGALRM,old_handler)
                urllib.request.urlopen=old_opener;os.environ.clear();os.environ.update(old_env)
        else:
            # Deliberately opt-in: this is the old automatic policy, not D0's manual guard-first play.
            result=subprocess.run([sys.executable,str(ROOT/'analysis/check_dungeon_entry_http.py')],
                cwd=ROOT,env=env,text=True,capture_output=True,timeout=max(0.001,deadline-time.time()))
            sys.stdout.write(result.stdout);sys.stderr.write(result.stderr)
            outcome='automatic-controller-stopped';code=result.returncode or 1
        live=recorder.observe(final=True)['state']
        if live.get('deathReason')=='A Total Winner':
            if not (artifact_root/'pre-ending.sav').is_file() or not (artifact_root/'ending.sav').is_file():
                raise RuntimeError('Winner response lacks its recorded pre-ending/ending save artifacts')
            for name in ('pre-ending.sav','ending.sav'):
                raw=(artifact_root/name).read_bytes();digest=hashlib.sha256(raw).hexdigest()
                if not any(e['kind']=='save-snapshot' and e['sha256']==digest for e in recorder.events()):
                    raise RuntimeError('Ending artifact was not produced by this recorded phase: '+name)
                ending_artifacts[name]=dict(bytes=len(raw),sha256=digest)
            outcome='completed';code=0
    except subprocess.TimeoutExpired:outcome='phase-time-budget-exhausted'
    finally:
        if recorder is not None:
            events=recorder.events();lineage=recorder.manifest['lineage'];pointer=recorder.pointer()
            intents=sum(e['kind'] in ('create-intent','command-intent','save-intent','reload-intent') for e in events)
            try:recorder.budget();budget_status='within-budget'
            except RuntimeError as error:budget_status=str(error)
            report=dict(endingArtifacts=ending_artifacts,budgetStatus=budget_status,result=outcome,winner=code==0,difficulty=args.difficulty,checkpoint=pointer,
                journalSHA256=hashlib.sha256(recorder.journal_path.read_bytes()).hexdigest(),
                journalEvents=len(events),manifestSha256=hashlib.sha256((recorder.folder/'manifest.json').read_bytes()).hexdigest(),
                parentOutcome=lineage['parentOutcome'],phaseBudgetIntents=intents,
                cumulativeBudgetIntents=lineage['previousBudgetIntents']+intents,
                cumulativeReloads=lineage['previousReloads']+sum(e['kind']=='reload-intent' for e in events),
                creations=lineage['creations'],originalProfile=lineage['originalProfile'],
                originalStartedAt=lineage['originalStartedAt'],originalOutcome=lineage['originalOutcome'])
            (recorder.folder.parent/'final-report.json').write_text(json.dumps(report,indent=2)+'\n')
            with log.open('a') as stream:stream.write(json.dumps(dict(report,event='outcome',attemptIndex=1))+'\n')
            print('LINKED_PHASE_RESULT '+json.dumps(report),flush=True)
        process.terminate();process.wait(timeout=10)
    return code


def controller_remaining_seconds(recorder, budget, started):
    remaining = budget - (time.monotonic() - started)
    if recorder:
        frozen = recorder.manifest.get('campaignProtocol')
        if frozen:
            try:from .record_public_campaign import protocol_deadline
            except ImportError:from record_public_campaign import protocol_deadline
            remaining = min(remaining, frozen['budgets']['executionSeconds'] - recorder.execution_seconds(),protocol_deadline(frozen)-time.time())
        else:
            remaining = min(remaining, recorder.manifest['startedAt'] + budget - time.time())
    return remaining


def main():
    global ACCEPTANCE_PROCEDURE, ACTIVE_RECORDER, FINAL_OBSERVATION, PERSISTENCE_PROOF
    ACTIVE_RECORDER = FINAL_OBSERVATION = PERSISTENCE_PROOF = None
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--protocol-board',type=Path,help='frozen acceptance protocol board; requires --case-id and --run')
    parser.add_argument('--case-id',help='approved acceptance case, for example A/D0')
    parser.add_argument('--run',type=Path,help='explicit fresh/same-run recorder folder; never resets an existing run')
    parser.add_argument('--difficulty',type=int,choices=range(4),default=0,
                        help='native difficulty (default: 0)')
    parser.add_argument('--resume',action='store_true',help='continue the existing deepest save instead of creating a character')
    parser.add_argument('--retry-harness',action='store_true',help='repeat the same fixed profile after a logged harness failure with no matched death')
    parser.add_argument('--artifact-dir',type=Path,help='explicit acceptance save directory (required with --resume)')
    parser.add_argument('--attempt-log',type=Path,help='explicit acceptance log path (required with --resume)')
    parser.add_argument('--linked-parent-report',type=Path,help='verified frozen parent report; never creates a character')
    parser.add_argument('--phase-run',type=Path,help='new immutable child recorder directory')
    parser.add_argument('--phase-commands',type=int,default=1000,help='all intent cap including initial reload and saves')
    parser.add_argument('--phase-loads',type=int,default=8)
    parser.add_argument('--phase-seconds',type=int,default=1800)
    parser.add_argument('--linked-mode',choices=('console','controller'),default='console')
    args=parser.parse_args()
    protocol=None
    if bool(args.protocol_board) != bool(args.case_id): parser.error('--protocol-board and --case-id are required together')
    if args.protocol_board:
        if not args.run or args.linked_parent_report or args.retry_harness:
            parser.error('Protocol lane requires --run; retry and linked phase entry are not implicit')
        try:from .record_public_campaign import campaign_protocol_binding
        except ImportError:from record_public_campaign import campaign_protocol_binding
        protocol=campaign_protocol_binding(args.protocol_board,args.case_id,[
            Path(__file__),ROOT/'analysis/record_public_campaign.py',
            ROOT/'analysis/check_dungeon_entry_http.py',ROOT/'analysis/campaign_route_rules.py',
            ROOT/'analysis/turn_driver.py',ROOT/'analysis/check_public_save_restart.py',DLL])
        if args.run.resolve() != Path(protocol['runDirectory']).resolve():
            raise ValueError('Run directory differs from frozen campaign case')
        args.difficulty=protocol['difficulty']
    if args.linked_parent_report and args.run:parser.error('--run is separate from linked phases')
    if args.linked_parent_report:
        if args.phase_run is None:parser.error('--linked-parent-report requires --phase-run')
        return run_linked_phase(args)
    if args.phase_run is not None:parser.error('--phase-run requires --linked-parent-report')
    if protocol:
        case_root=Path(protocol['runDirectory']).parent
        expected_artifacts=case_root/'artifacts';expected_log=case_root/'acceptance.jsonl'
        for supplied,expected in ((args.artifact_dir,expected_artifacts),(args.attempt_log,expected_log),
            (os.environ.get('COTW_ENDING_ACCEPTANCE_ARTIFACT_DIR'),expected_artifacts),
            (os.environ.get('COTW_ENDING_ACCEPTANCE_LOG'),expected_log)):
            if supplied is not None and Path(supplied).resolve()!=expected.resolve():
                raise ValueError('Artifact or log path differs from frozen campaign case')
        args.artifact_dir=expected_artifacts;args.attempt_log=expected_log
        for variable,name in (('COTW_DEEPEST_SAVE_PATH','deepest.sav'),('COTW_PREENDING_SAVE_PATH','pre-ending.sav'),('COTW_ENDING_SAVE_PATH','ending.sav')):
            if variable in os.environ and Path(os.environ[variable]).resolve()!=(expected_artifacts/name).resolve():
                raise ValueError('Save path differs from frozen campaign case')
    if args.resume and (args.artifact_dir is None and 'COTW_ENDING_ACCEPTANCE_ARTIFACT_DIR' not in os.environ or
                        args.attempt_log is None and 'COTW_ENDING_ACCEPTANCE_LOG' not in os.environ):
        parser.error('--resume requires explicit --artifact-dir and --attempt-log paths.')
    budget = int(os.environ.get('COTW_ENDING_ACCEPTANCE_BUDGET_SECONDS', '7200'))
    attempt_index=int(os.environ.get('COTW_ENDING_ACCEPTANCE_ATTEMPT_INDEX','1'))
    attempt_limit=int(os.environ.get('COTW_ENDING_ACCEPTANCE_ATTEMPT_LIMIT','1'))
    if not 1<=attempt_index<=attempt_limit:raise ValueError('Acceptance attempt index must be within its fixed attempt limit.')
    fixed_now='1993-08-07T14:22:09+00:00';fixed_attributes='[72,20,72,66]'
    female=False
    if protocol:
        selected=protocol['profile'];fixed_now=selected['localDateTime'];fixed_attributes=json.dumps(selected['attributes'])
        female=selected['female'];budget=protocol['budgets']['executionSeconds']
        if selected['startingSpell'] != 4 or selected['preferredSpell'] != 5:
            raise ValueError('Frozen controller supports starting spell 4 and preferred spell 5')

    # Keep the recorded D0 slot; other difficulties need independent defaults.
    default_artifacts=(f'/tmp/cotw-e1-ending-acceptance-v8-{attempt_index}' if args.difficulty==0 else
                       f'/tmp/cotw-e1-ending-acceptance-v8-d{args.difficulty}-{attempt_index}')
    default_log=('/tmp/cotw-episode-1-ending-acceptance-v8.jsonl' if args.difficulty==0 else
                 f'/tmp/cotw-episode-1-ending-acceptance-v8-d{args.difficulty}.jsonl')
    artifact_root=Path(args.artifact_dir or os.environ.get('COTW_ENDING_ACCEPTANCE_ARTIFACT_DIR',
        default_artifacts)).resolve()
    artifact_root.mkdir(parents=True,exist_ok=True)
    deepest_save_path = Path(os.environ.get('COTW_DEEPEST_SAVE_PATH',
                                          str(artifact_root / 'deepest.sav'))).resolve()
    preending_save_path=Path(os.environ.get('COTW_PREENDING_SAVE_PATH',str(artifact_root/'pre-ending.sav'))).resolve()
    ending_save_path=Path(os.environ.get('COTW_ENDING_SAVE_PATH',str(artifact_root/'ending.sav'))).resolve()
    attempt_log=Path(args.attempt_log or os.environ.get('COTW_ENDING_ACCEPTANCE_LOG',
        default_log)).resolve()
    validate_attempt_slot(attempt_log,attempt_index,args.resume,args.retry_harness,args.difficulty)
    ACCEPTANCE_PROCEDURE={'attemptIndex':attempt_index,'attemptLimit':attempt_limit,
        'kind':'sealed-archived-candidate-continuation' if protocol and (protocol.get('continuationParent') or {}).get('kind')=='archived-candidate' else 'sealed-v2-harness-repair-continuation' if protocol and protocol.get('protocolId')=='episode-1-five-day-acceptance-v2-harness-repair' else 'sealed-v2-same-character-continuation' if protocol and protocol.get('continuationParent') else 'harness-retry' if args.retry_harness else 'new-character' if not args.resume else 'deepest-save-resume',
        'difficulty':args.difficulty,'fixedClock':fixed_now,'attributes':json.loads(fixed_attributes),
        'startingSpell':4,'preferredSpell':5,'depthScaledTraining':True,
        'depthScaledTarget':'max(minimumLevel,3 if nativeDepth>=4 else 2,(nativeDepth+2)//3)','connectorTrainingTarget':'max(minimumLevel,2)',
        'trainingPolicy':'controller scheduling heuristic; not a native descent requirement',
        'earlyMeleeEquipmentPolicy':'healthy early village recovery may trade the verified removable starter hammer and shield quotes for a fully funded normal spear and replacement shield; native-compared sales, purchases and transfers',
        'earlyDescentRecoveryTrainingPolicy':'when recovery exposes a safe early training target, schedule the existing bounded training pass and reapproach the down stair once; retain the readiness guard and all iteration/campaign limits',
        'levelOneCrowdEscapePolicy':'in areas3-5, use affordable Phase Door before training attacks when two creatures are adjacent, including above three-quarter health; retain all existing iteration and campaign limits',
        'earlyMeleeTrainingPolicy':'at character level2 before ranged spells, train toward level3 in areas3-5 using eligible creatures with at most half player maximum HP; exclude unsafe neighbors from readiness routes; allow descent when safe targets are unreachable',
        'earlyDownStairPolicy':'areas3..5 prefer shortest reachable down-stair route; retain townward priority and danger guards',
        'trainingManaBankPolicy':'in areas10-20, try one unpoisoned native mana rest at the existing safe full-health XP banking decision; retain town retreat if mana does not improve or the decision recurs',
        'adjacentHighDamagePolicy':'in cave areas10-20, escape an adjacent Episode I Berserker (species3) or Glob (species36) with available Phase Door before optional movement combat',
        'finalFloorDisengagementPolicy':'at at most three-quarter health beside a Huge Ogre with a ranged threat, replan up to32 ordinary withdrawal steps beyond nearby and ranged threats, then use existing recovery before optional attacks; retain Phase Door fallback when no safe route is available',
        'revisitedWoundedEscapePolicy':'in dungeon areas10-20 before ordinary movement, if a previously attempted Phase Door tile is revisited at at most half health beside an actor, permit one affordable emergency Phase Door retry per origin; retain prior-position suppression after that retry and all route and campaign limits',
        'finalFloorLowManaRetreatPolicy':'at at most quarter mana with a ranged threat, replan up to64 ordinary withdrawal steps to the up stair without optional combat or rest; use the stair, then up to32 existing Phase Door/recovery decisions on Level19; resume campaign only after full health and mana recovery; actor approach and bump yield the intended Level20-to-Level19 retreat to the ending handler, and route planning stops on a floor change',
        'shieldedRecoveryPolicy':'in cave areas10-20, preserve currently active Shield above half mana during safe recovery; recheck Shield after health recovery and retain low-mana recovery',
        'trainingRecoveryPolicy':'bank increased XP when fully healed, at most half mana and no nearby/ranged threat; retreat by three-quarter health with multiple nearby creatures',
        'trainingEmergencyEscapePolicy':'include the forest; cast affordable Phase Door at half health against one creature or three-quarter health against several, before town retreat',
        'trainingIterationLimit':256,'trainingBudgetOutcome':'training-budget-exhausted',
        'trainingBudgetRecovery':'at the existing256-iteration limit, return to town when mana is at most half or XP increased; otherwise retain readiness stop',
        'caveEntryNavigationLimit':512,
        'minimumLevelBeforeDescent':1,
        'earlyEquipmentPolicy':'areas 3 and 4 collect reachable coins and gear for open slots with four-tile actor clearance',
        'weaponUpgradePolicy':'when healthy and unpoisoned, buy an affordable identified normal weapon only for strictly greater expected native damage; retain magical or irremovable weapons',
        'trainingTargetOrder':'ordinary handlers by lowest maximum health then current health; isolation, poison clearance and distance break ties',
        'trainingRoutePolicy':'prefer two-tile clearance from non-target creatures; fall back to ordinary routes if none exist, retaining poison and recovered-creature exclusions',
        'phaseDoorThreatHealthLimit':[1,2],'shieldMaintainWhenSafe':True,
        'upStairShieldPolicy':'before a real upstairs transition in dungeon areas10-20, prepare inactive Shield only without poison, nearby actors or ranged threats and with mana left after the cast; retain urgent threatened exits',
        'exhaustionAfterSafeTargets':'descend when the target level is reached or no current eligible safe training targets remain',
        'retreatStairPolicy':'recorded town-route connector order; Phase Door when blocked',
        'cachedRetreatRoutePolicy':'prefer known cached terrain routes; retain estimate/search fallback when all need exploration',
        'checkpointRecoveryPolicy':'return via a townward stair when mana is depleted and the checkpoint is already on that stair',
        'retreatCombatPolicy':'keep the townward connector; reduce actor clearance and natively compare blocker combat when required',
        'phaseDoorRequiresAffordableMana':True,
        'townPoisonRestPolicy':'without a carried cure or affordable cure spell, allow native town rest only when all remaining poison damage is less than current HP, without assuming regeneration or resistance',
        'finalFloorRefreshRecoveryPolicy':'after an interrupted arrival mana rest leaves a nearby threat, use carried recovery without seeking loot and take the existing up-stair refresh once; if bounded Level19 recovery remains incomplete, return to town before resuming progression',
        'finalFloorBoltHealthPolicy':'at half health or below, run existing escape and recovery before optional Huge Ogre or Hrungnir bolts',
        'poisonRecoveryPolicy':'precollect-floor-cures; sell-nonusable-unequipped-nonstory-items; retry-church-after-shop',
        'townRecoverySalePolicy':'sell only enough nonusable unequipped nonstory gear to afford the cheapest stocked cure or healing potion',
        'armorUpgradePolicy':'buy only affordable armor with a strictly higher native protection bonus; equip and sell replaced armor',
        'emptySlotProtectionPolicy':'buy affordable identified uncursed native protection for empty preferred slots or identified removable effect-free gear; highest protection then lowest price',
        'earlyTownShopPolicy':'visit all discovered village merchants before returning to town recovery',
        'emptyRoadRunPolicy':'in area8 only, use native-compared Run on full-health poison-free actor-free approaches with at least five straight planned steps; try each origin once and replan after every Run; retain single steps for all other cases',
        'townDeparturePolicy':'native-compared Run on healthy poison-free empty town approaches with at least five straight planned steps; replan after every command; otherwise single steps',
        'startingSpareSalePolicy':'when healthy and wielding a Normal Hammer, sell only the known unused Normal Dagger if its actual offer funds a known protection upgrade',
        'earlyDescentRecoveryPolicy':'abandon a threatened down-stair approach in dungeon areas3-6 and10-19 at half health; return to town before further descent attempts',
        'upStairEscapePolicy':'resolve a requested unoccupied up stair before optional healing; on an occupied requested stair at at most three quarters health, prefer affordable Phase Door before optional adjacent attacks, retaining the escape-position guard',
        'cachedTownRoutePolicy':'read native height before width and retain traversable native trap terrain when estimating cached townward passages; preserve actual movement guards and all campaign budgets',
        'unreachableTrainingPolicy':'distinguish unreachable routes from wounded or mana-depleted recovery; when native-depth readiness is met, optional level4 Cold Bolt training may proceed to the next floor only after checking the same unsafe-creature route exclusions; explicit required levels remain enforced',
        'midCaveRangedTrainingPolicy':'character level4 with known Cold Bolt trains toward level5 in areas10-17 through the existing bounded hunt and town recovery; retain native XP thresholds and all campaign limits',
        'forestPreparationPolicy':'before area2 cave-entry training, run the existing bounded safe currency and empty-slot equipment collection; retain actor-distance guards and all campaign budgets',
        'occupiedStairReplanPolicy':'if a requested up-stair action escapes to another position on the same floor, replan the townward route before requesting the stair again',
        'spellFallbackPolicy':'retain the declared preference when offered; otherwise choose an offered Cold Bolt or Magic Arrow before the first offered spell',
        'trainingBoltPolicy':'prefer affordable Cold Bolt, otherwise Magic Arrow; retain the cheapest known Heal or Phase Door mana cost; use the chosen attack immunity and locked hunt target',
        'caveManaRecoveryPolicy':'before an optional cave down-stair approach, run existing recovery when mana is exhausted; before descent, return to town if mana remains at most half maximum; preserve ordinary town routing and failure outcomes',
        'automaticArrowStoryPolicy':'select automatic adjacent Magic Arrow targets inside the native viewport; if a cast opens a story, yield to the existing story handler before planned movement',
        'adjacentGlobEscapePolicy':'before optional cave movement or bolts, use affordable Phase Door beside a Gelatinous Glob regardless of the low-health escape flag; retain explicit withdrawal and stair inputs',
        'meleeImmunityEscapePolicy':'before an optional dungeon bump onto a creature with native physical-immunity trait, prefer a visible effective affordable training bolt above half health, otherwise use affordable Phase Door; retain adjacent Glob and poisoner escape priorities, explicit withdrawal and stair inputs',
        'adjacentPoisonerEscapePolicy':'before optional dungeon movement or bolts, use affordable Phase Door beside a poisoner without a carried cure or affordable Neutralize Poison; retain explicit withdrawal and stair inputs',
        'crowdedRangedEscapePolicy':'before optional ranged attacks in dungeon areas3-6 and10-20, prefer affordable Phase Door at at most three-quarter health with multiple adjacent actors; retain explicit withdrawal, stair requests and per-position escape guards',
        'uncuredPoisonerRetreatRoutePolicy':'when the next planned retreat step is beside an uncured poisoner, prefer an available legal route avoiding adjacent poisoner tiles; retain the existing route when no alternative exists',
        'parchmentReturnPolicy':'use the existing townward retreat staircase approach for each parchment return floor, preserving townward steps and emergency recovery',
        'earlyAdjacentPolicy':'before ordinary movement in dungeon areas3..6 and10..20, finish one isolated eligible adjacent creature with at most half player maximum HP while above half health and unpoisoned; retain training targets and townward retreat',
        'checkpointReplacementPolicy':'same-floor saves require nondecreasing current health and mana plus a recorded progress gain',
        'deathCheckpointPolicy':'prefer a recorded retreat save with greater level or XP, or a strictly stronger known normal weapon, while retaining nondecreasing level, XP, health and mana; otherwise deepest save',
        'logPath':str(attempt_log),'artifactRoot':str(artifact_root)}
    start_record=ACCEPTANCE_PROCEDURE|{'event':'harness-retry' if args.retry_harness else 'resume' if args.resume else 'start'}
    print('ACCEPTANCE_PROCEDURE '+json.dumps(start_record,separators=(',',':')),flush=True)
    attempt_log.parent.mkdir(parents=True,exist_ok=True)
    with attempt_log.open('a') as stream:stream.write(json.dumps(start_record,separators=(',',':'))+'\n')
    env = os.environ | {
        'COTW_TEST_NOW': fixed_now,
        'COTW_DIFFICULTY': str(args.difficulty),
        'COTW_ATTRIBUTES': fixed_attributes,
        'COTW_FEMALE': '1' if female else '0',
        'COTW_STARTING_SPELL': '4',
        'COTW_PREFERRED_SPELL': '5',
        'COTW_MIN_LEVEL_BEFORE_DESCENT': '1',
        'COTW_DEPTH_SCALED_TRAINING': '1',
        'COTW_TOWN_RECOVERY_ON_POISON': '1',
        'COTW_STARTER_GEAR': '1',
        'COTW_STARTER_WEAPON': 'hammer',
        'COTW_FIGHT_ADJACENT_FIRST': '0',
        'COTW_INSPECT_LEVEL6_ITEMS': '1',
        'COTW_CAST_SHIELD_LEVEL6': '1',
        'COTW_PREENDING_SAVE_PATH': str(preending_save_path),
        'COTW_PREPARED_ENDING_SAVE_PATH': str(preending_save_path),
        'COTW_ENDING_SAVE_PATH': str(ending_save_path),
        'COTW_DEEPEST_SAVE_PATH': str(deepest_save_path),
        'COTW_STEP_FAILURE_PATH': str(artifact_root/'step-failure.json'),
        'COTW_REPORT_GAME_ID': '1',
        'COTW_REST_AFTER_HEAL': '1',
    }
    started = time.monotonic()
    recorder=None
    profile=dict(attributes=json.loads(fixed_attributes),female=female,startingSpell=4,difficulty=args.difficulty,
                 fixedClock=fixed_now,maxCommands=20000,maxReloads=40,maxSeconds=budget)
    if args.run:
        try:from .record_public_campaign import CampaignRecorder
        except ImportError:from record_public_campaign import CampaignRecorder
    if protocol:
        if args.resume:
            recorder=CampaignRecorder(args.run)
        elif protocol.get('continuationParent'):
            recorder=CampaignRecorder.create_protocol_continuation(args.run,profile,'http://127.0.0.1:1',protocol)
        else:
            recorder=CampaignRecorder.create(args.run,profile,'http://127.0.0.1:1',protocol=protocol)
        if recorder.manifest['profile'] != profile:raise ValueError('Recorded resume profile/budgets differ')
        recorder.verify_protocol(protocol)
        recorder.begin_execution()  # Exclusive ownership precedes host creation or any HTTP action.
        budget=min(budget,protocol['budgets']['executionSeconds']-recorder.execution_seconds())
    try:
        process, address = start_server(env)
    except BaseException:
        if recorder:recorder.end_execution()
        raise
    if args.run:
        try:
            if protocol: recorder.bind_host(address)
            elif args.resume or args.retry_harness:
                recorder=CampaignRecorder(args.run)
                if recorder.manifest['profile']!=profile:raise ValueError('Recorded resume profile/budgets differ')
                recorder.budget();recorder.bind_host(address)
            else:recorder=CampaignRecorder.create(args.run,profile,address)
            ACTIVE_RECORDER=recorder
            env['COTW_CAMPAIGN_RECORDER_DIR']=str(recorder.folder.resolve())
        except Exception:
            if recorder:recorder.end_execution()
            process.terminate();process.wait(timeout=10);raise
    env['CASTLE_HTTP_BASE'] = address
    resumed = False
    seen_failures = set()
    previous_live_state = None
    try:
        if protocol and protocol.get('continuationParent'):
            loaded=recorder.reload()  # Initial v2 import consumes an ordinary intent and load.
            initialize_imported_checkpoint(recorder,loaded,deepest_save_path)
            env.update({'COTW_CONTINUE_GAME_ID':loaded['id'],'COTW_CONTINUE_CAMPAIGN':'1',
                        'COTW_DEEPEST_RANK':str(loaded['state']['area'])})
            resumed=True
        elif args.resume or (args.retry_harness and recorder and recorder.pointer()):
            save_path=deepest_save_path
            if not save_path.is_file():
                if recorder and args.retry_harness:
                    return report_result(started,budget,1,'recorded-checkpoint-required',
                        'A character was already created; harness retry requires its recorded native checkpoint.')
                raise FileNotFoundError(save_path)
            loaded_meta=json.loads(save_path.with_suffix('.sav.json').read_text())
            loaded_request=urllib.request.Request(address+'/api/games/load',data=save_path.read_bytes(),
                headers={'Content-Type':'application/octet-stream'})
            loaded=(recorder.reload_recorded_bytes(save_path.read_bytes(),'explicit same-run resume') if recorder else
                    json.loads(urllib.request.urlopen(loaded_request,timeout=10).read()))
            env.update({'COTW_CONTINUE_GAME_ID':loaded['id'],'COTW_CONTINUE_CAMPAIGN':'1',
                        'COTW_DEEPEST_RANK':str(loaded_meta['rank'])})
            resumed=True
            print(f"RESUMED existing acceptance checkpoint at area{loaded_meta['area']}")
        while True:
            remaining = controller_remaining_seconds(recorder,budget,started)
            if remaining <= 0:
                return report_result(started,budget,1,'budget-exceeded')
            result = subprocess.run([sys.executable, str(ROOT / 'analysis/check_dungeon_entry_http.py')],
                                    cwd=ROOT, env=env, text=True, capture_output=True, timeout=remaining)
            sys.stdout.write(result.stdout)
            sys.stderr.write(result.stderr)
            comparisons=[]
            for line in result.stdout.splitlines():
                if 'CLASSIFICATION ' not in line:continue
                try:comparisons.append(json.loads(line.split('CLASSIFICATION ',1)[1]))
                except json.JSONDecodeError:continue
            matched_death=result.returncode==0 and has_native_matched_death(result.stdout,comparisons)
            readiness=next((line.split(' ',1)[1] for line in result.stdout.splitlines()
                            if line.startswith('PUBLIC_CAMPAIGN_READINESS_STOP ')),None)
            if readiness is not None:
                return report_result(started,budget,1,'campaign-readiness-stop',readiness)
            if result.returncode:
                detail=next((line for line in reversed(result.stderr.splitlines()) if line.strip()),None)
                if detail is None:detail=next((line for line in reversed(result.stdout.splitlines()) if line.startswith('INCOMPLETE ')),None)
                return report_result(started,budget,result.returncode,'subprocess-failed',detail)
            if 'PASS public Episode I campaign: new character -> Part One winner' in result.stdout:
                break
            blocked_retreat = next((line.split(' ',1)[1] for line in result.stdout.splitlines()
                                    if line.startswith('PUBLIC_POISON_RETREAT_BLOCKED ')),None)
            if blocked_retreat is not None and not has_native_matched_death(result.stdout, []):
                detail='Poisoned character could not reach an up stair to town: '+blocked_retreat
                record=ACCEPTANCE_PROCEDURE|{'event':'campaign-blocked','detail':detail}
                with attempt_log.open('a') as stream:stream.write(json.dumps(record,separators=(',',':'))+'\n')
                return report_result(started,budget,1,'campaign-blocked',detail)
            blocked_health_retreat = next((line.split(' ',1)[1] for line in result.stdout.splitlines()
                                           if line.startswith('PUBLIC_TRAINING_RETREAT_BLOCKED ')),None)
            if blocked_health_retreat is not None and not has_native_matched_death(result.stdout, []):
                detail='Critical-health town retreat could not reach an up stair: '+blocked_health_retreat
                record=ACCEPTANCE_PROCEDURE|{'event':'campaign-blocked','detail':detail}
                with attempt_log.open('a') as stream:stream.write(json.dumps(record,separators=(',',':'))+'\n')
                return report_result(started,budget,1,'campaign-blocked',detail)
            if 'PUBLIC_CAMPAIGN_RETREAT_TOWN ' in result.stdout:
                game_id = public_game_id(result.stdout)
                if game_id is None:
                    return report_result(started,budget,1,'town-return-missing-public-game-id')
                meta=json.loads(deepest_save_path.with_suffix(deepest_save_path.suffix+'.json').read_text())
                arrival=json.loads(next(line.split(' ',1)[1] for line in reversed(result.stdout.splitlines())
                                        if line.startswith('PUBLIC_CAMPAIGN_RETREAT_TOWN ')))
                if arrival.get('area') not in (1,7):
                    return report_result(started,budget,1,'unexpected-recovery-town',str(arrival))
                town_record=ACCEPTANCE_PROCEDURE|{'event':'town-recovery','gameId':game_id,
                    'deepestRank':meta['rank'],'area':arrival['area']}
                with attempt_log.open('a') as stream:stream.write(json.dumps(town_record,separators=(',',':'))+'\n')
                env.pop('COTW_RETREAT_TO_TOWN',None)
                env.update({'COTW_CONTINUE_GAME_ID':game_id,'COTW_CONTINUE_CAMPAIGN':'1',
                            'COTW_DEEPEST_RANK':str(meta['rank'])})
                print('CONTINUE same public session from town; church and public dungeon re-entry')
                continue
            if not matched_death:
                resumable_route_stops=('INCOMPLETE level6 item inspection',
                                       'INCOMPLETE parchment held but return-to-town route did not reach its story prompt.')
                if any(marker in result.stdout for marker in resumable_route_stops):
                    game_path=next((line.split(' ',1)[1] for line in result.stdout.splitlines()
                                    if line.startswith('PUBLIC_GAME_ID /api/games/')),None)
                    if game_path is not None:
                        def read_json(path):
                            opener=recorder.recorded_urlopen if recorder else urllib.request.urlopen
                            with opener(address+path,timeout=10) as response:
                                return json.loads(response.read())
                        live_state=json.dumps([read_json(game_path)['state'],read_json(game_path+'/scene')['scene']],
                                              sort_keys=True,separators=(',',':'))
                        if live_state!=previous_live_state:
                            previous_live_state=live_state
                            meta=json.loads(deepest_save_path.with_suffix(deepest_save_path.suffix+'.json').read_text())
                            env.update({'COTW_CONTINUE_GAME_ID':game_path.rsplit('/',1)[1],
                                        'COTW_CONTINUE_CAMPAIGN':'1','COTW_DEEPEST_RANK':str(meta['rank'])})
                            resumed=True
                            print('CONTINUE same public session after non-death Level6 item-route progress')
                            continue
                        print('BLOCKED Level6 item route repeated the same live public state; no reload or new character')
                        return report_result(started,budget,result.returncode or 1,'repeated-live-state')
                if result.returncode:
                    detail=next((line for line in reversed(result.stderr.splitlines()) if line.strip()),None)
                    if detail is None:detail=next((line for line in reversed(result.stdout.splitlines()) if line.startswith('INCOMPLETE ')),None)
                    return report_result(started,budget,result.returncode,'subprocess-failed',detail)
                print('FAIL campaign route stopped without a native-matched death; refusing to label the state resumable')
                return report_result(started,budget,1,'unmatched-stop')
            save_path = death_recovery_checkpoint(deepest_save_path)
            if not save_path.is_file():
                print('FAIL campaign ended without a deepest-floor checkpoint')
                return report_result(started,budget,1,'missing-deepest-save')
            save_bytes=save_path.read_bytes()
            outcome,comparison=native_matched_death_details(result.stdout)
            checkpoint_hash=hashlib.sha256(save_bytes).hexdigest()
            failure=(checkpoint_hash,outcome,comparison)
            death_record=ACCEPTANCE_PROCEDURE|{'event':'matched-death','checkpointSha256':checkpoint_hash,
                'checkpointBytes':len(save_bytes),'area':json.loads(save_path.with_suffix('.sav.json').read_text())['area'],
                'outcome':outcome,'comparison':comparison}
            with attempt_log.open('a') as stream:stream.write(json.dumps(death_record,separators=(',',':'))+'\n')
            if failure in seen_failures:
                print('BLOCKED deepest-save resume repeated the same native-matched death; no tactic or seed changed: '+outcome)
                return report_result(started,budget,1,'repeated-native-matched-death')
            seen_failures.add(failure)
            game_id = public_game_id(result.stdout)
            if game_id is None:
                return report_result(started,budget,1,'death-reload-missing-public-game-id')
            request = urllib.request.Request(address + '/api/games/load?currentGameId=' + urllib.parse.quote(game_id,safe=''), data=save_bytes,
                                             headers={'Content-Type': 'application/octet-stream'})
            try:
                loaded = (recorder.reload_recorded_bytes(save_bytes,'native-matched death checkpoint',retain_live_context=True) if recorder else
                          json.loads(urllib.request.urlopen(request, timeout=10).read()))
            except RuntimeError as error:
                if str(error) not in ('Original cumulative reload budget exhausted','Total reload budget exhausted'):raise
                return report_result(started,budget,1,'reload-budget-exhausted',str(error))
            meta = json.loads(save_path.with_suffix('.sav.json').read_text())
            env.update({'COTW_CONTINUE_GAME_ID': loaded['id'], 'COTW_CONTINUE_CAMPAIGN': '1',
                        'COTW_DEEPEST_RANK': str(meta['rank'])})
            previous_live_state=None
            resumed = True
            print(f"RESUMED earned public save at area{meta['area']} after a native-matched death")
    except subprocess.TimeoutExpired as error:
        return report_result(started,budget,1,'budget-exceeded',str(error))
    finally:
        if recorder and FINAL_OBSERVATION is None:
            try:FINAL_OBSERVATION=recorder.observe(final=True)
            except Exception as error:FINAL_OBSERVATION=dict(error=str(error))
        process.terminate()
        process.wait(timeout=10)
    elapsed = round(time.monotonic() - started, 3)
    print(f'ENDING_ACCEPTANCE elapsedSeconds={elapsed} budgetSeconds={budget} exitCode={result.returncode}')
    if not preending_save_path.is_file():
        return report_result(started,budget,1,'campaign-finished-without-pre-ending-save')
    if not ending_save_path.is_file():
        return report_result(started,budget,1,'campaign-finished-without-ending-save')
    if resumed:
        print('CAMPAIGN_POLICY save-after-floor=deepest; death=public-load-and-resume')
    remaining=controller_remaining_seconds(recorder,budget,started) if protocol else max(1,budget-(time.monotonic()-started))
    if protocol and remaining<=0:return report_result(started,budget,1,'budget-exceeded')
    gate = subprocess.run([sys.executable, str(ROOT / 'analysis/check_public_save_restart.py')],
                          cwd=ROOT, env=env, text=True,capture_output=bool(protocol), timeout=max(.001,remaining))
    if protocol:
        raw=(gate.stdout or '').encode()
        sys.stdout.write(gate.stdout or '');sys.stderr.write(gate.stderr or '')
        proof_path=Path(protocol['runDirectory']).parent/'persistence-proof.log'
        proof_path.write_bytes(raw)
        PERSISTENCE_PROOF=dict(path=str(proof_path),sha256=hashlib.sha256(raw).hexdigest())
    return report_result(started,budget,gate.returncode,'completed' if not gate.returncode else 'prepared-ending-gate-failed')


if __name__ == '__main__':
    sys.exit(main())
