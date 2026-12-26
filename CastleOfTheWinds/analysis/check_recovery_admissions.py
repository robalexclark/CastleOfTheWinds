"""Reject growth of known production admission patterns and check scoped guard references.

This syntactic ratchet supplements native differential tests and source review;
it is not a proof that arbitrary code contains no captured-state admission.
"""
import collections
import hashlib
import json
import re
from pathlib import Path
from check_recovery_ledger import ROOT, require

PATTERN = re.compile(r'[a-fA-F0-9]{64}|SHA256|[Ff]ingerprint|[Cc]aptured|[Ff]ixture|'
                     r'SequenceEqual\s*\(\s*Convert\.FromHexString\s*\(|\bRecord\s*=\s*Convert\.FromHexString\s*\(|'
                     r'GetManifestResourceStream|RecoveryEvidenceAccess\s*\.\s*Open\s*\(|evidence[/\\]|'
                     r'\b(?:seed|randomState|moveCount|moveNumber)\s*(?:==|!=|<=|>=|<|>)')
GUARD = re.compile(r'\bthrow\s+new\s+NotSupportedException\b')
FORMAT_GUARD = re.compile(r'\bthrow\s+new\s+\w+Exception\b|\bArgumentNullException\s*\.\s*ThrowIfNull\b')
NEAR_WRAP_GUARD = re.compile(r'throw\s+new\s+ArgumentOutOfRangeException\(nameof\(elapsed\),\s*"Unsupported native near-wrap stepping state\."\)')


def candidates(text):
    # Ignore source attribution comments; they do not load evidence or restrict admission.
    return [line.strip() for line in text.splitlines()
            if not line.lstrip().startswith('//') and PATTERN.search(line)]


def production_paths():
    paths = [ROOT / 'Program.cs', ROOT / 'CastleOfTheWinds.csproj', ROOT / 'Engine/CastleOfTheWinds.Engine.csproj']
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
        def code(line):
            return re.sub(r' // recovery-guard: e[12]-[a-z0-9-]+(?:, e[12]-[a-z0-9-]+)*$', '', line)
        extra = collections.Counter(map(code, lines)) - collections.Counter(map(code, allowed.get(path, [])))
        require(not extra, f'New production admission/evidence candidates in {path}: {list(extra)}')


def guards(text, pattern=GUARD):
    # A newline between C# tokens must not hide a new refusal from the ratchet.
    for match in pattern.finditer(text):
        start = text.rfind('\n', 0, match.start()) + 1
        end = text.find('\n', match.end())
        line = text[start:end if end != -1 else len(text)].strip()
        if not line.startswith('//'):
            yield re.sub(r'\bthrow\s+new\s+(\w+)\b', lambda match: 'throw new ' + match[1], line)
    if pattern is not GUARD:
        return
    for match in NEAR_WRAP_GUARD.finditer(text):
        start = text.rfind('\n', 0, match.start()) + 1
        end = text.find('\n', match.end())
        line = text[start:end if end != -1 else len(text)].strip()
        if not line.startswith('//'):
            yield line


def check_guards(text, entries, pattern=GUARD):
    for line in guards(text, pattern):
        match = re.search(r'// recovery-guard: (e[12]-[a-z0-9-]+(?:, e[12]-[a-z0-9-]+)*)\s*$', line)
        referenced = match[1].split(', ') if match else []
        error = 'Guard needs an owned missing operation or exact native restriction: ' + line.strip()
        require(referenced and set(referenced) <= entries.keys() and len(referenced) == len(set(referenced)), error)
        for id in referenced:
            entry = entries[id]
            require(entry['owner'], error)
            if entry['status'] == 'general':
                require(not entry['missingOperations'] and any(
                    rule.get('guard') == line.strip() and rule.get('nativeEntry') in entry['entryPoints'] and
                    isinstance(rule.get('reason'), str) and rule['reason'].strip()
                    for rule in entry.get('nativeRestrictions', [])), error)
            else:
                require(entry['missingOperations'], error)


def guard_inventory():
    result = {}
    for path in production_paths():
        lines = list(guards(path.read_text()))
        if lines:
            result[str(path.relative_to(ROOT))] = lines
    return result


def check_new_guards(actual, previous, entries):
    for path, lines in actual.items():
        for line in (collections.Counter(lines) - collections.Counter(previous.get(path, []))):
            check_guards(line, entries)


def check_scoped_ranges(text, ranges, entries):
    for scope in ranges:
        start, end = scope['start'], scope['end']
        require(start and end and text.count(start) == 1 and text.count(end) == 1,
                'Guard scope boundary missing or ambiguous')
        first, last = text.index(start), text.index(end)
        require(first < last, 'Guard scope boundaries are reversed')
        check_guards(text[first:last], entries)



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


def episode_one_item_comparison_statements(text):
    # Reviewed-file syntactic candidates, not a semantic proof of admission freedom.
    # Keep ordinary field/property checks out; identify the observed record, slice,
    # delegated-template and variable-index byte-loop comparison forms for review.
    pattern = re.compile(
        r'\bitem\s*(?:\[[^\]\n]*\]|\.\s*Slice\s*\([^;\n]*?\))?\s*\.\s*SequenceEqual\s*\('
        r'|\bMatchesExceptKnowledgeBit\s*\(\s*item\s*,'
        r'|\bitem\s*\[\s*([A-Za-z_]\w*)\s*\]\s*!=\s*expected\s*\[\s*\1\s*\]')
    return collections.Counter(line.strip() for line in text.splitlines()
                               if not line.lstrip().startswith('//') and pattern.search(line))


def check_episode_one_item_admissions(rows, entries, sources):
    actual = {path: episode_one_item_comparison_statements(text) for path, text in sources.items()}
    recorded = {path: collections.Counter() for path in sources}
    for row in rows:
        entry = entries.get(row['ledgerId'])
        require(row['path'] in sources and row['expiresAt'] == 'episode-1-items' and
                entry is not None and entry['status'] == 'captured-only' and
                entry['owner'] and entry['missingOperations'],
                'Item admission needs an owned captured-only operation and expiry')
        recorded[row['path']][row['statement']] += 1
    require(recorded == actual, 'Episode I item comparison audit is stale or incomplete')

def semantic_source_inventory():
    paths = [ROOT / 'CastleOfTheWinds.csproj', ROOT / 'Engine/CastleOfTheWinds.Engine.csproj']
    paths.extend(path for path in ROOT.rglob('*.cs')
                 if not {'bin','obj','.git'} & set(path.relative_to(ROOT).parts)
                 and not (path.parent == ROOT / 'Recovery' and 'SelfTest' in path.name))
    paths.extend(path for path in (ROOT / 'wwwroot').rglob('*') if path.suffix in ('.html','.js','.css'))
    return {path.relative_to(ROOT).as_posix():path.read_bytes() for path in paths}


def check_semantic_review(review, sources):
    require(review.get('schemaVersion') == 1 and review.get('episode') == 1 and
            type(review.get('reviewComplete')) is bool, 'Invalid semantic review header')
    rows = review.get('files', [])
    paths = [row.get('path') for row in rows]
    require(len(paths) == len(set(paths)) and set(paths) == set(sources),
            'Semantic review source inventory changed or contains duplicates')
    for row in rows:
        require(row.get('review') in ('reviewed','partial','excluded') and row.get('notes'),
                'Semantic review needs explicit scope and reason: ' + row['path'])
        require(hashlib.sha256(sources[row['path']]).hexdigest() == row.get('sha256'),
                'Stale semantic source review: ' + row['path'])
    if review['reviewComplete']:
        require(not any(row['review'] == 'partial' for row in rows) and
                not any(finding.get('open') and finding.get('isAdmission') for finding in review.get('findings', [])),
                'Semantic review still has partial coverage or unresolved admissions')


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
    item_audit = json.loads((folder / 'episode-1-item-admissions.json').read_text())
    item_paths = ('Game/InvisibilityPotionRules.cs', 'Game/CurePoisonItemRules.cs', 'Runtime/OpeningGameSession.cs')
    check_episode_one_item_admissions(item_audit['rows'], entries,
                                      {path: (ROOT / path).read_text() for path in item_paths})
    semantic_review = json.loads((folder / 'episode-1-semantic-admissions.json').read_text())
    check_semantic_review(semantic_review, semantic_source_inventory())
    ids = set(entries)
    check_new_guards(guard_inventory(), baseline['guards'], entries)
    scope = json.loads((folder / 'guard-scope.json').read_text())
    for path in scope.get('admissionFreeFiles', []):
        require(path in {str(source.relative_to(ROOT)) for source in production_paths()},
                f'Admission-free path is not production code: {path}')
        require(not candidates((ROOT / path).read_text()),
                f'Fingerprint/seed/position/evidence candidate remains in turn-path file {path}')
    require(scope['files'], 'Empty guard scope')
    for path, entry in scope['files'].items():
        require(entry in ids, f'Unknown scope entry: {entry}')
        check_guards((ROOT / path).read_text(), entries)
    for path in scope.get('formatValidationFiles', []):
        require(path in scope['files'], f'Format guard file is outside owned scope: {path}')
        check_guards((ROOT / path).read_text(), entries, FORMAT_GUARD)
    for path, ranges in scope.get('ranges', {}).items():
        check_scoped_ranges((ROOT / path).read_text(), ranges, entries)
    detail = 'Episode I semantic source review complete; whole-port audit pending' if semantic_review['reviewComplete'] else 'full audit pending'
    print(f'PASS admission ratchet, new refusal guards and scoped references ({detail})')


if __name__ == '__main__':
    main()
