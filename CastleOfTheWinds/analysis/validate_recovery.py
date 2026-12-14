"""Local and CI recovery validation, with at most two concurrent heavy workers."""
import argparse
from concurrent.futures import ThreadPoolExecutor, as_completed
import hashlib
import importlib
import json
import os
from pathlib import Path
import signal
import subprocess
import sys
import tempfile
import threading
import time
import unittest
from check_recovery_ledger import ROOT

NATIVE_TEST = Path('analysis/test_turn_driver.py')
CAMPAIGN_RECORDING_TEST = Path('analysis/test_public_campaign_recording.py')
RSS_SAMPLE_INTERVAL_SECONDS = 1.0
FROZEN_RESERVATION_TEST_ID = 'test_turn_driver.TurnDriverTest.test_reserved_clean_start_floor_turns_match_native'
FROZEN_RESERVATION_SKIP_REASON = 'Frozen 12-case reservation has already run; ordinary driver gates do not replay it'
NO_REPLAY_INCOMPLETE = 'INCOMPLETE native validation: reservation replay is prohibited; native inventory is not safely separable.'


def ensure_original_resource_manifests(run):
    missing=[episode for episode in (1,2) if not (ROOT/f'recovered/episode-{episode}/manifest.json').is_file()]
    if not missing:return
    with tempfile.TemporaryDirectory(prefix='cotw-resource-manifests-') as directory:
        exported=Path(directory)/'export'
        run('original-resource-manifests',['dotnet',str(ROOT/'bin/Release/net10.0/CastleOfTheWinds.dll'),
                                        '--export-manifests',str(exported)])
        for episode in missing:
            destination=ROOT/f'recovered/episode-{episode}/manifest.json'
            destination.parent.mkdir(parents=True,exist_ok=True)
            destination.write_bytes((exported/f'episode-{episode}/manifest.json').read_bytes())


def unexpected_native_skips(outcomes, env):
    return [outcome for outcome in outcomes if outcome['status'] == 'skipped' and not (
        outcome['id'] == FROZEN_RESERVATION_TEST_ID and outcome.get('reason') == FROZEN_RESERVATION_SKIP_REASON and
        env.get('COTW_SKIP_FROZEN_CLEAN_START') == '1')]



def require_exact_ids(expected, actual, label):
    expected, actual = list(expected), list(actual)
    if len(expected) != len(set(expected)) or len(actual) != len(set(actual)):
        raise ValueError(f'{label}: duplicate test IDs')
    if set(expected) != set(actual):
        raise ValueError(f'{label}: missing={sorted(set(expected) - set(actual))}, '
                         f'unexpected={sorted(set(actual) - set(expected))}')


def native_cases():
    module = importlib.import_module(NATIVE_TEST.stem)
    def flatten(suite):
        for case in suite:
            if isinstance(case, unittest.TestSuite):
                yield from flatten(case)
            else:
                yield case
    cases = list(flatten(unittest.defaultTestLoader.loadTestsFromModule(module)))
    require_exact_ids([case.id() for case in cases], [case.id() for case in cases], 'native discovery')
    if not cases:
        raise ValueError('Native discovery returned no tests')
    return cases


def native_worker(selection, report_path):
    if os.environ.get('COTW_NO_RESERVATION_REPLAY') == '1':
        print(NO_REPLAY_INCOMPLETE, file=sys.stderr)
        return 2
    requested = json.loads(Path(selection).read_text())
    cases = {case.id(): case for case in native_cases()}
    require_exact_ids(requested, requested, 'native selection')
    if not requested or set(requested) - cases.keys():
        raise ValueError('Native selection contains no tests or unknown test IDs')
    executed, outcomes_by_id = [], {}

    class Result(unittest.TextTestResult):
        def __init__(self, *args, **kwargs):
            super().__init__(*args, **kwargs)
            self.started_at = {}

        def outcome(self, test, status):
            row = outcomes_by_id.setdefault(test.id(), dict(id=test.id(), status=status))
            if row['status'] not in ('failed', 'error') or status == 'error':
                row['status'] = status
            return row

        def startTest(self, test):
            executed.append(test.id())
            self.started_at[test.id()] = time.monotonic()
            super().startTest(test)

        def stopTest(self, test):
            if test.id() in outcomes_by_id:
                outcomes_by_id[test.id()]['elapsedSeconds'] = round(time.monotonic() - self.started_at.pop(test.id()), 3)
            super().stopTest(test)

        def addSuccess(self, test):
            self.outcome(test, 'passed')
            super().addSuccess(test)

        def addSkip(self, test, reason):
            self.outcome(test, 'skipped')['reason'] = reason
            super().addSkip(test, reason)

        def addFailure(self, test, err):
            self.outcome(test, 'failed')
            super().addFailure(test, err)

        def addError(self, test, err):
            self.outcome(test, 'error')
            super().addError(test, err)

        def addSubTest(self, test, subtest, err):
            if err is not None:
                status = 'failed' if issubclass(err[0], test.failureException) else 'error'
                self.outcome(test, status).setdefault('subtests', []).append(dict(id=subtest.id(), status=status))
            super().addSubTest(test, subtest, err)

    # Each worker owns one unittest class lifecycle and its private managed stdio driver.
    started = time.monotonic()
    result = unittest.TextTestRunner(verbosity=2, resultclass=Result).run(
        unittest.TestSuite(cases[name] for name in requested))
    outcomes = list(outcomes_by_id.values())
    unexpected_skips = unexpected_native_skips(outcomes, os.environ)
    report = dict(expectedIds=requested, executedIds=executed, outcomes=outcomes,
                  elapsedSeconds=round(time.monotonic() - started, 3),
                  errors=[dict(id=test.id(), traceback=detail) for test, detail in result.errors],
                  failures=[dict(id=test.id(), traceback=detail) for test, detail in result.failures],
                  unexpectedSkips=unexpected_skips, successful=result.wasSuccessful() and not unexpected_skips)
    Path(report_path).write_text(json.dumps(report, indent=2) + '\n')
    require_exact_ids(requested, executed, 'native worker completion')
    if unexpected_skips:
        print('FAIL unexpected native skips: ' + json.dumps(unexpected_skips), file=sys.stderr)
    return 0 if report['successful'] else 1


def assembly_manifest():
    output = ROOT / 'bin/Release/net10.0'
    paths = sorted([*output.glob('*.dll'), *output.glob('*.deps.json'), *output.glob('*.runtimeconfig.json')])
    if not (output / 'CastleOfTheWinds.dll').is_file():
        raise ValueError('Release assembly missing after build')
    return {str(path.relative_to(ROOT)): hashlib.sha256(path.read_bytes()).hexdigest() for path in paths}


def process_tree_rss_bytes(root_pid):
    """Linux resident pages for the child and its descendants, without a psutil dependency."""
    proc = Path('/proc')
    if not proc.is_dir():
        return None
    records, children = {}, {}
    for directory in proc.iterdir():
        if not directory.name.isdecimal():
            continue
        try:
            # comm can contain whitespace and parentheses; fields after its closing ')' are stable.
            fields = (directory / 'stat').read_text().rsplit(')', 1)[1].split()
            pid, parent, pages = int(directory.name), int(fields[1]), int(fields[21])
        except (OSError, ValueError, IndexError):
            continue  # A process can exit while /proc is being sampled.
        records[pid] = max(0, pages)
        children.setdefault(parent, []).append(pid)
    pending, seen, pages = [root_pid], set(), 0
    while pending:
        pid = pending.pop()
        if pid in seen:
            continue
        seen.add(pid)
        pages += records.get(pid, 0)
        pending.extend(children.get(pid, []))
    return pages * os.sysconf('SC_PAGE_SIZE')


class WorkerProcesses:
    def __init__(self):
        self.lock = threading.Lock()
        self.active = set()
        self.cancelled = False

    @staticmethod
    def kill(process):
        try:
            if os.name == 'nt': process.kill()
            else: os.killpg(process.pid, signal.SIGKILL)
        except ProcessLookupError: pass

    def add(self, process):
        with self.lock:
            if self.cancelled: self.kill(process)
            else: self.active.add(process)

    def remove(self, process):
        with self.lock: self.active.discard(process)

    def cancel(self):
        with self.lock:
            self.cancelled = True
            for process in self.active: self.kill(process)


def run_command(command, *, env=None, timeout=None, log, processes=None):
    """Join the whole process group on timeout before releasing its worker slot."""
    started = time.monotonic()
    log = Path(log)
    log.parent.mkdir(parents=True, exist_ok=True)
    timed_out = False
    memory = dict(peakProcessTreeRssBytes=None, sampleIntervalSeconds=RSS_SAMPLE_INTERVAL_SECONDS, samples=0,
                  method='Linux /proc resident-page sum for the worker process and its descendants',
                  limitations='Observed sampled peak; may miss short spikes or exited children. Shared pages may be counted more than once. Not PSS, system memory, or swap.')
    with log.open('w') as stream:
        process = subprocess.Popen(command, cwd=ROOT, env=env, stdout=stream,
                                   stderr=subprocess.STDOUT, start_new_session=os.name != 'nt')
        if processes is not None: processes.add(process)
        stopped = threading.Event()
        def sample_memory():
            while not stopped.is_set():
                value = process_tree_rss_bytes(process.pid)
                if value is not None:
                    memory['samples'] += 1
                    memory['peakProcessTreeRssBytes'] = max(memory['peakProcessTreeRssBytes'] or 0, value)
                stopped.wait(RSS_SAMPLE_INTERVAL_SECONDS)
        sampler = threading.Thread(target=sample_memory, daemon=True)
        sampler.start()
        try:
            code = process.wait(timeout=timeout)
        except subprocess.TimeoutExpired:
            timed_out = True
            if os.name == 'nt':
                process.kill()
            else:
                try: os.killpg(process.pid, signal.SIGKILL)
                except ProcessLookupError: pass
            process.wait()
            code = 1
        finally:
            if processes is not None: processes.remove(process)
            stopped.set()
            sampler.join()
    elapsed = time.monotonic() - started
    return dict(command=command, exitCode=code, elapsedSeconds=round(elapsed, 3),
                timedOut=timed_out, log=str(log), memory=memory)


def make_native_jobs(native_ids, directory, env, native_python):
    jobs = []
    for index in (1, 0):
        ids = native_ids[index::2]
        if not ids:
            continue
        name = f'native-{index + 1}'
        selection, report = directory / (name + '-ids.json'), directory / (name + '-result.json')
        selection.write_text(json.dumps(ids))
        jobs.append(dict(name=name, kind='native', ids=ids, report=report,
                         env=dict(env, COTW_SKIP_FROZEN_CLEAN_START='1'),
                         command=[str(native_python), str(ROOT / 'analysis/validate_recovery.py'),
                                  '--native-worker', str(selection), '--worker-report', str(report)]))
    require_exact_ids(native_ids, [name for job in jobs for name in job['ids']], 'native job plan')
    return jobs


def make_jobs(groups, native_ids, suite, directory, env, native_python):
    group_ids = [group['id'] for group in groups]
    require_exact_ids(group_ids, group_ids, 'managed discovery')
    if not group_ids:
        raise ValueError('Managed discovery returned no groups')
    if any(group['category'] not in ('contract', 'regression', 'evidence') for group in groups):
        raise ValueError('Managed discovery returned an unknown category')
    jobs = []
    dll = str(ROOT / 'bin/Release/net10.0/CastleOfTheWinds.dll')

    def managed_job(name, ids):
        if not ids:
            return
        selection = directory / (name + '-ids.json')
        selection.write_text(json.dumps(ids))
        jobs.append(dict(name=name, kind='managed', ids=ids, env=env,
                         command=['dotnet', dll, '--self-test', '--suite', suite, '--groups-file', str(selection)]))

    # Keep all ordinary groups in registration order, including the shared FreshStoryRoute session.
    managed_job('managed-core', [group['id'] for group in groups if group['category'] != 'evidence'])
    # Evidence groups own no cross-group session. Each is one indivisible job in the same two-worker pool.
    for group in groups:
        if group['category'] == 'evidence':
            managed_job('managed-' + group['id'], [group['id']])
    require_exact_ids(group_ids, [name for job in jobs for name in job['ids']], 'managed job plan')
    # The second shard measured longer in consecutive full runs; start it first.
    jobs.extend(make_native_jobs(native_ids, directory, env, native_python))
    return jobs


def run_jobs(jobs, deadline, directory, processes=None):
    def execute(job):
        remaining = None if deadline is None else deadline - time.monotonic()
        if remaining is not None and remaining <= 0:
            return dict(name=job['name'], kind=job['kind'], exitCode=1, timedOut=True,
                        elapsedSeconds=0, log=None, executedIds=[], error='budget expired before worker start')
        try:
            options = dict(env=job['env'], timeout=remaining, log=directory / (job['name'] + '.log'))
            if processes is not None: options['processes'] = processes
            result = run_command(job['command'], **options)
        except OSError as error:
            return dict(name=job['name'], kind=job['kind'], exitCode=1, timedOut=False,
                        elapsedSeconds=0, log=None, executedIds=[], error=str(error))
        result.update(name=job['name'], kind=job['kind'], executedIds=[])
        try:
            if job['kind'] == 'managed':
                records = [json.loads(line.removeprefix('SELF_TEST_RESULT '))
                           for line in Path(result['log']).read_text().splitlines()
                           if line.startswith('SELF_TEST_RESULT ')]
                result['executedIds'] = [record['id'] for record in records]
            else:
                report = json.loads(job['report'].read_text())
                result['executedIds'] = report['executedIds']
                result['outcomes'] = report['outcomes']
                result['failures'] = report.get('failures', [])
                result['errors'] = report.get('errors', [])
                if unexpected_native_skips(report['outcomes'], job['env']):
                    raise ValueError('Unexpected native skip: ' + json.dumps(report['outcomes']))
                require_exact_ids(job['ids'], report['expectedIds'], job['name'] + ' worker manifest')
                if not report['successful']:
                    result['exitCode'] = result['exitCode'] or 1
            require_exact_ids(job['ids'], result['executedIds'], job['name'] + ' completion')
        except (OSError, ValueError, KeyError) as error:
            result.update(exitCode=result['exitCode'] or 1, error=str(error))
        return result

    results = []
    with ThreadPoolExecutor(max_workers=2) as workers:
        try:
            futures = [workers.submit(execute, job) for job in jobs]
            for future in as_completed(futures):
                result = future.result()
                results.append(result)
                if result['log']:
                    print(Path(result['log']).read_text(), end='')
                print(json.dumps(dict(worker=result['name'], exitCode=result['exitCode'],
                                      elapsedSeconds=result['elapsedSeconds'], error=result.get('error'))))
        except KeyboardInterrupt:
            if processes is not None: processes.cancel()
            raise
    return results


def native_standalone(ids=None):
    if os.environ.get('COTW_NO_RESERVATION_REPLAY') == '1':
        print(NO_REPLAY_INCOMPLETE, file=sys.stderr)
        return 2
    native_ids = [case.id() for case in native_cases()] if ids is None else list(ids)
    if not native_ids:
        raise ValueError('Native discovery returned no tests')
    with tempfile.TemporaryDirectory(prefix='cotw-native-standalone-') as temporary:
        directory = Path(temporary)
        jobs = make_native_jobs(native_ids, directory, os.environ.copy(), sys.executable)
        results = run_jobs(jobs, None, directory, processes=WorkerProcesses())
        require_exact_ids(native_ids, [name for result in results for name in result['executedIds']],
                          'standalone native completion')
        return 0 if all(result['exitCode'] == 0 for result in results) else 1


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--suite', choices=('default', 'contract', 'regression', 'evidence', 'all'), default='default')
    parser.add_argument('--no-reservation-replay', action='store_true',
                        help='Refuse native validation while reservation replay is prohibited')
    parser.add_argument('--native-list', action='store_true', help=argparse.SUPPRESS)
    parser.add_argument('--native-worker', help=argparse.SUPPRESS)
    parser.add_argument('--worker-report', help=argparse.SUPPRESS)
    args = parser.parse_args()
    if args.native_list and os.environ.get('COTW_NO_RESERVATION_REPLAY') == '1':
        print(NO_REPLAY_INCOMPLETE, file=sys.stderr)
        return 2
    if args.native_list:
        print(json.dumps([case.id() for case in native_cases()]))
        return 0
    if (args.no_reservation_replay or os.environ.get('COTW_NO_RESERVATION_REPLAY') == '1') and (
            args.native_worker or args.suite in ('evidence', 'all')):
        print(NO_REPLAY_INCOMPLETE, file=sys.stderr)
        return 2
    if args.native_worker:
        if not args.worker_report:
            parser.error('--native-worker requires --worker-report')
        return native_worker(args.native_worker, args.worker_report)

    total_started = time.monotonic()
    source_commit = subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip()
    source_status = subprocess.check_output(['git', 'status', '--porcelain'], cwd=ROOT, text=True).strip()
    settings = json.loads((ROOT / 'analysis/recovery/suite-budgets.json').read_text())
    budget = settings['limitsSeconds'][args.suite]
    phases, workers, binaries, test_inventory = [], [], {}, {}
    validation_started = None
    timed_out = False
    code = 1
    output = ROOT / 'bin/Release'
    output.mkdir(parents=True, exist_ok=True)
    directory = Path(tempfile.mkdtemp(prefix='validation-', dir=output))

    def phase(name, command, env=None):
        timeout = None if validation_started is None else max(0.001, budget - (time.monotonic() - validation_started))
        result = run_command(command, env=env, timeout=timeout, log=directory / (name + '.log'))
        result['name'] = name
        phases.append(result)
        print(Path(result['log']).read_text(), end='')
        if result['timedOut']:
            raise subprocess.TimeoutExpired(command, timeout)
        if result['exitCode']:
            raise subprocess.CalledProcessError(result['exitCode'], command)
        return Path(result['log']).read_text()

    prepared_ending_dir = None
    try:
        if source_status:
            raise ValueError('worktree dirty at validation start')
        phase('recovery-gates', [sys.executable, str(ROOT / 'analysis/test_recovery_gates.py')])
        phase('town-integration', [sys.executable, str(ROOT / 'analysis/test_town_recovery_integration.py')])
        phase('effect-dispatch', [sys.executable, str(ROOT / 'analysis/test_effect_dispatch.py')])
        phase('campaign-contracts', [sys.executable, '-m', 'unittest',
                                     CAMPAIGN_RECORDING_TEST.with_suffix('').as_posix().replace('/', '.'),
                                     'analysis.test_campaign_progress', 'analysis.test_campaign_protocol'])
        phase('browser-controls', ['node', str(ROOT / 'analysis/check_play_controls.cjs')])
        phase('release-build', ['dotnet', 'build', str(ROOT), '-c', 'Release', '--nologo'])
        ensure_original_resource_manifests(phase)
        binaries = assembly_manifest()
        # Preserve the existing budget boundary: prerequisites and the single Release build are outside it.
        validation_started = time.monotonic()
        validation_env = dict(os.environ)
        if args.suite == 'all':
            prepared_ending_dir = tempfile.TemporaryDirectory(prefix='cotw-prepared-ending-')
            validation_env['COTW_TEST_SCORE_DIRECTORY'] = prepared_ending_dir.name
            validation_env['COTW_PREPARED_ENDING_SAVE_PATH'] = str(
                Path(prepared_ending_dir.name) / 'episode-1-pre-ending.sav')
        groups = json.loads(phase('managed-discovery', ['dotnet', str(ROOT / 'bin/Release/net10.0/CastleOfTheWinds.dll'),
                                                       '--self-test-list', '--suite', args.suite]))
        native_ids = []
        native_python = ROOT / 'analysis/venv/bin/python'
        if args.suite in ('evidence', 'all'):
            if not native_python.is_file():
                raise ValueError('native comparison requires analysis/venv with Unicorn')
            native_ids = json.loads(phase('native-discovery', [str(native_python), str(ROOT / 'analysis/validate_recovery.py'),
                                                              '--native-list']))
        test_inventory = dict(managed=groups, native=native_ids)
        (directory / 'manifest.json').write_text(json.dumps(dict(sourceCommit=source_commit,
            assemblies=binaries, tests=test_inventory), indent=2) + '\n')
        jobs = make_jobs(groups, native_ids, args.suite, directory, validation_env, native_python)
        workers_started = time.monotonic()
        workers = run_jobs(jobs, validation_started + budget, directory)
        phases.append(dict(name='managed-and-native-workers', elapsedSeconds=round(time.monotonic() - workers_started, 3),
                           exitCode=int(any(worker['exitCode'] for worker in workers)),
                           timedOut=any(worker['timedOut'] for worker in workers)))
        timed_out = any(worker['timedOut'] for worker in workers)
        for kind in ('managed', 'native'):
            require_exact_ids([name for job in jobs if job['kind'] == kind for name in job['ids']],
                              [name for worker in workers if worker['kind'] == kind for name in worker['executedIds']],
                              kind + ' aggregate completion')
        if any(worker['exitCode'] for worker in workers):
            failed = next(worker for worker in workers if worker['exitCode'])
            raise subprocess.CalledProcessError(failed['exitCode'], failed.get('command', failed['name']))
        if assembly_manifest() != binaries:
            raise ValueError('Release assembly manifest changed during workers')
        if args.suite == 'all':
            # All prepared-state producers and native driver children have joined before public hosts or publish.
            phase('public-save-restart', [str(native_python), str(ROOT / 'analysis/check_public_save_restart.py')], env=validation_env)
            phase('public-chapters', [str(native_python), str(ROOT / 'analysis/check_public_chapters.py')], env=validation_env)
            phase('public-temple', [str(native_python), str(ROOT / 'analysis/check_church_dialog_http.py')], env=validation_env)
            phase('episode-two-import-restart', [str(native_python), str(ROOT / 'analysis/check_episode_two_import_restart.py')], env=validation_env)
            phase('clean-distribution', [str(native_python), str(ROOT / 'analysis/check_distribution.py')])
        code = 0
    except subprocess.TimeoutExpired:
        timed_out = True
        print(f'FAIL {args.suite} exceeded its {budget:.2f}s budget', file=sys.stderr)
    except (subprocess.CalledProcessError, ValueError, OSError) as error:
        print(f'FAIL validation: {error}', file=sys.stderr)
        code = getattr(error, 'returncode', 1) or 1
    finally:
        if prepared_ending_dir is not None:
            prepared_ending_dir.cleanup()

    elapsed = 0 if validation_started is None else time.monotonic() - validation_started
    end_commit = subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip()
    end_status = subprocess.check_output(['git', 'status', '--porcelain'], cwd=ROOT, text=True).strip()
    errors = []
    if source_status: errors.append('worktree dirty at validation start')
    if end_status: errors.append('worktree dirty at validation end')
    if end_commit != source_commit: errors.append('HEAD changed during validation')
    if end_status != source_status: errors.append('worktree changed during validation')
    try:
        binaries_unchanged = bool(binaries) and assembly_manifest() == binaries
    except (ValueError, OSError):
        binaries_unchanged = False
    if binaries and not binaries_unchanged: errors.append('Release assembly manifest changed during validation')
    if errors:
        print('FAIL source integrity: ' + '; '.join(errors), file=sys.stderr)
    if code == 0 and (errors or elapsed > budget): code = 1
    report = dict(suite=args.suite, elapsedSeconds=round(elapsed, 3), budgetSeconds=budget,
                  totalWallSeconds=round(time.monotonic() - total_started, 3),
                  budgetBoundary='after prerequisites and Release build; includes discovery, workers, public checks and publish',
                  exitCode=code, withinBudget=not timed_out and elapsed <= budget,
                  sourceCommit=source_commit, worktreeClean=not end_status,
                  sourceCommitAtEnd=end_commit, worktreeCleanAtStart=not source_status,
                  sourceUnchanged=not errors, sourceIntegrityErrors=errors,
                  assemblyManifest=binaries, assembliesUnchanged=binaries_unchanged,
                  testInventory=test_inventory, maxHeavyWorkers=2, phases=phases, workers=workers,
                  workerSeconds={kind: round(sum(worker['elapsedSeconds'] for worker in workers if worker['kind'] == kind), 3)
                                 for kind in ('managed', 'native')})
    (output / 'recovery-validation.json').write_text(json.dumps(report, indent=2) + '\n')
    print(json.dumps(report))
    return code


if __name__ == '__main__':
    sys.exit(main())
