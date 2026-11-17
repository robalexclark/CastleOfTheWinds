"""Local and CI recovery validation entry point."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import time
from check_recovery_ledger import ROOT


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--suite', choices=('default', 'contract', 'regression', 'evidence', 'all'), default='default')
    args = parser.parse_args()
    source_commit = subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip()
    source_status = subprocess.check_output(['git', 'status', '--porcelain'], cwd=ROOT, text=True).strip()
    settings = json.loads((ROOT / 'analysis/recovery/suite-budgets.json').read_text())
    budget = settings['limitsSeconds'][args.suite]

    def finish(code, elapsed, timed_out=False):
        end_commit = subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip()
        end_status = subprocess.check_output(['git', 'status', '--porcelain'], cwd=ROOT, text=True).strip()
        errors = []
        if source_status: errors.append('worktree dirty at validation start')
        if end_status: errors.append('worktree dirty at validation end')
        if end_commit != source_commit: errors.append('HEAD changed during validation')
        if end_status != source_status: errors.append('worktree changed during validation')
        if errors:
            print('FAIL source integrity: ' + '; '.join(errors), file=sys.stderr)
        if code == 0 and (errors or elapsed > budget): code = 1
        report = dict(suite=args.suite, elapsedSeconds=round(elapsed, 3), budgetSeconds=budget,
                      exitCode=code, withinBudget=not timed_out and elapsed <= budget,
                      sourceCommit=source_commit, worktreeClean=not end_status,
                      sourceCommitAtEnd=end_commit, worktreeCleanAtStart=not source_status,
                      sourceUnchanged=not errors, sourceIntegrityErrors=errors)
        path = ROOT / 'bin/Release/recovery-validation.json'
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(json.dumps(report, indent=2) + '\n')
        print(json.dumps(report))
        return code

    if source_status:
        return finish(1, 0)
    try:
        subprocess.run([sys.executable, str(ROOT / 'analysis/test_recovery_gates.py')], check=True)
        subprocess.run([sys.executable, str(ROOT / 'analysis/test_town_recovery_integration.py')], check=True)
        subprocess.run([sys.executable, str(ROOT / 'analysis/test_effect_dispatch.py')], check=True)
        recording_test = 'analysis/test_public_campaign_recording.py'
        subprocess.run([sys.executable, '-m', 'unittest', recording_test.removesuffix('.py').replace('/', '.'), 'analysis.test_campaign_progress'],
                       check=True, cwd=ROOT)
        subprocess.run(['node', str(ROOT / 'analysis/check_play_controls.cjs')], check=True)
        subprocess.run(['dotnet', 'build', str(ROOT), '-c', 'Release', '--nologo'], check=True)
    except subprocess.CalledProcessError as error:
        print(f'FAIL validation prerequisite: {error}', file=sys.stderr)
        return finish(1, 0)
    prepared_ending_dir = tempfile.TemporaryDirectory(prefix='cotw-prepared-ending-') if args.suite == 'all' else None
    validation_env = dict(os.environ)
    if prepared_ending_dir is not None:
        validation_env['COTW_PREPARED_ENDING_SAVE_PATH'] = str(
            Path(prepared_ending_dir.name) / 'episode-1-pre-ending.sav')
    started = time.monotonic()
    timed_out = False
    try:
        result = subprocess.run(['dotnet', str(ROOT / 'bin/Release/net10.0/CastleOfTheWinds.dll'),
                                 '--self-test', '--suite', args.suite], timeout=budget, cwd=ROOT,
                                env=validation_env)
        code = result.returncode
        if code == 0 and args.suite in ('evidence', 'all'):
            native_python = ROOT / 'analysis/venv/bin/python'
            if not native_python.is_file():
                print('FAIL native comparison requires analysis/venv with Unicorn', file=sys.stderr)
                code = 1
            else:
                remaining = budget - (time.monotonic() - started)
                if remaining <= 0:
                    raise subprocess.TimeoutExpired('native comparison', budget)
                env = dict(os.environ, COTW_SKIP_FROZEN_CLEAN_START='1')
                code = subprocess.run([str(native_python), str(ROOT / 'analysis/test_turn_driver.py')],
                                      timeout=remaining, cwd=ROOT, env=env).returncode
                if code == 0 and args.suite == 'all':
                    remaining = budget - (time.monotonic() - started)
                    if remaining <= 0:
                        raise subprocess.TimeoutExpired('public save restart', budget)
                    code = subprocess.run([str(native_python), str(ROOT / 'analysis/check_public_save_restart.py')],
                                          timeout=remaining, cwd=ROOT, env=validation_env).returncode
                if code == 0 and args.suite == 'all':
                    remaining = budget - (time.monotonic() - started)
                    if remaining <= 0:
                        raise subprocess.TimeoutExpired('clean distribution', budget)
                    code = subprocess.run([str(native_python), str(ROOT / 'analysis/check_distribution.py')],
                                          timeout=remaining, cwd=ROOT).returncode
                if code == 0 and args.suite == 'all':
                    remaining = budget - (time.monotonic() - started)
                    if remaining <= 0:
                        raise subprocess.TimeoutExpired('public chapters', budget)
                    code = subprocess.run([str(native_python), str(ROOT / 'analysis/check_public_chapters.py')],
                                          timeout=remaining, cwd=ROOT, env=validation_env).returncode
                if code == 0 and args.suite == 'all':
                    remaining = budget - (time.monotonic() - started)
                    if remaining <= 0:
                        raise subprocess.TimeoutExpired('public temple flow', budget)
                    code = subprocess.run([str(native_python), str(ROOT / 'analysis/check_church_dialog_http.py')],
                                          timeout=remaining, cwd=ROOT, env=validation_env).returncode
    except subprocess.TimeoutExpired:
        timed_out = True
        print(f'FAIL {args.suite} exceeded its {budget:.2f}s budget', file=sys.stderr)
        code = 1
    finally:
        if prepared_ending_dir is not None:
            prepared_ending_dir.cleanup()
    elapsed = time.monotonic() - started
    return finish(code, elapsed, timed_out)


if __name__ == '__main__':
    sys.exit(main())
