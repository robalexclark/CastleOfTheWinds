"""Reject growth of known production admission patterns and check scoped guard references.

This syntactic ratchet supplements native differential tests and source review;
it is not a proof that arbitrary code contains no captured-state admission.
"""
import collections
import json
import re
from pathlib import Path
from check_recovery_ledger import ROOT, require

PATTERN = re.compile(r'[a-fA-F0-9]{64}|SHA256|[Ff]ingerprint|[Cc]aptured|[Ff]ixture|'
                     r'SequenceEqual\s*\(\s*Convert\.FromHexString\s*\(|\bRecord\s*=\s*Convert\.FromHexString\s*\(|'
                     r'GetManifestResourceStream|RecoveryEvidenceAccess\s*\.\s*Open\s*\(|evidence[/\\]|'
                     r'\b(?:seed|randomState|moveCount|moveNumber)\s*(?:==|!=|<=|>=|<|>)')


def candidates(text):
    # Ignore source attribution comments; they do not load evidence or restrict admission.
    return [line.strip() for line in text.splitlines()
            if not line.lstrip().startswith('//') and PATTERN.search(line)]


def production_paths():
    paths = [ROOT / 'Program.cs', ROOT / 'CastleOfTheWinds.csproj']
    for folder in ('Game', 'Runtime', 'Recovery'):
        paths.extend((ROOT / folder).rglob('*.cs'))
    return sorted(path for path in paths
                  if not (path.parent == ROOT / 'Recovery' and 'SelfTest' in path.name))


def inventory():
    result = {}
    for path in production_paths():
        lines = candidates(path.read_text())
        if lines:
            result[str(path.relative_to(ROOT))] = lines
    return result


def check_admissions(actual, allowed):
    for path, lines in actual.items():
        extra = collections.Counter(lines) - collections.Counter(allowed.get(path, []))
        require(not extra, f'New production admission/evidence candidates in {path}: {list(extra)}')


def check_guards(text, ids):
    for line in text.splitlines():
        if 'throw new NotSupportedException' not in line or line.lstrip().startswith('//'):
            continue
        match = re.search(r'// recovery-guard: (e[12]-[a-z0-9-]+(?:, e[12]-[a-z0-9-]+)*)\s*$', line)
        referenced = match[1].split(', ') if match else []
        require(referenced and set(referenced) <= ids and len(referenced) == len(set(referenced)),
                'Guard needs existing recovery ledger IDs: ' + line.strip())


def guard_inventory():
    result = {}
    for path in production_paths():
        lines = [line.strip() for line in path.read_text().splitlines()
                 if 'throw new NotSupportedException' in line and not line.lstrip().startswith('//')]
        if lines:
            result[str(path.relative_to(ROOT))] = lines
    return result


def check_new_guards(actual, previous, ids):
    for path, lines in actual.items():
        for line in (collections.Counter(lines) - collections.Counter(previous.get(path, []))):
            check_guards(line, ids)



def check_migrations(migrations, entries):
    for migration in migrations:
        require(migration['ledgerId'] in entries, 'Migration has no ledger entry')
        entry = entries[migration['ledgerId']]
        require(entry['status'] != 'general', 'Expired runtime-evidence exception: operation is general')
        require(migration['kind'] == 'existing-resource-read-observation' and
                migration['expiresAt'] == 'episode-2-complete', 'Unknown runtime-evidence migration or expiry')
        require(entry['missingOperations'] and entry['owner'], 'Migration has no named missing operation or owner')
        require(migration['changes'], 'Empty evidence migration')



def check_record_admissions(expansion, entries, sources):
    if expansion.get('kind') != 'short-record-byte-comparisons':
        return
    rows = expansion.get('reviewedRecordAdmissions', [])
    expected = expansion['added']
    counts = collections.Counter(row['path'] for row in rows)
    require(counts == collections.Counter(expected), 'Short-record audit is incomplete')
    seen = collections.defaultdict(collections.Counter)
    for row in rows:
        entry = entries.get(row['ledgerId'])
        require(entry is not None and entry['status'] == 'captured-only' and entry['owner'] and
                entry['missingOperations'], 'Record admission needs an owned captured-only operation')
        expected_expiry = 'episode-1-items' if row['ledgerId'].startswith('e1-') else 'episode-2-complete'
        require(row['expiresAt'] == expected_expiry, 'Invalid record-admission expiry')
        seen[row['path']][row['statement']] += 1
    for path, statements in seen.items():
        require(not (statements - collections.Counter(line.strip() for line in sources[path].splitlines())),
                f'Stale record admission in {path}')

def main():
    folder = ROOT / 'analysis/recovery'
    baseline = json.loads((folder / 'admission-baseline.json').read_text())
    require(baseline['expiresAt'] == 'episode-1-turns', 'Admission baseline expiry changed')
    require(not baseline['reviewComplete'], 'Replace candidate inventory with reviewed operation exceptions before marking complete')
    check_admissions(inventory(), baseline['candidates'])
    entries = {}
    for path in folder.glob('episode-*-ledger.json'):
        entries.update((entry['id'], entry) for entry in json.loads(path.read_text())['entries'])
    check_migrations(baseline.get('reviewedMigrations', []), entries)
    for expansion in baseline.get('detectionExpansions', []):
        check_record_admissions(expansion, entries, {path: (ROOT / path).read_text() for path in expansion.get('added', {})})
    ids = set(entries)
    check_new_guards(guard_inventory(), baseline['guards'], ids)
    scope = json.loads((folder / 'guard-scope.json').read_text())
    require(scope['files'], 'Empty guard scope')
    for path, entry in scope['files'].items():
        require(entry in ids, f'Unknown scope entry: {entry}')
        check_guards((ROOT / path).read_text(), ids)
    print('PASS admission ratchet, new refusal guards and scoped references (full audit pending)')


if __name__ == '__main__':
    main()
