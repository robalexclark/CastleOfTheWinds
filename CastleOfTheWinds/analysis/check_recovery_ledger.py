"""Validate recovery metadata and its generated summary; never execute native captures."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REQUIRED = {'id', 'nativeSegment', 'nativeAddress', 'routine', 'entryPoints', 'callers',
            'status', 'dependencies', 'evidenceReferences', 'owningTests',
            'missingOperations', 'owner', 'lastVerifiedCommit', 'knownDivergences'}
STATUSES = ('general', 'captured-only', 'stub', 'not-started')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate(document):
    require(document.get('schemaVersion') == 1, 'Unknown ledger schema')
    require(document.get('episode') in (1, 2), 'Unknown episode')
    require(isinstance(document.get('entries'), list) and document['entries'], 'Empty ledger')
    ids = set()
    runner = (ROOT / 'Recovery/SelfTest.cs').read_text()
    for entry in document['entries']:
        require(REQUIRED <= entry.keys(), 'Missing ledger fields')
        require(entry['id'] not in ids, 'Duplicate ledger ID')
        ids.add(entry['id'])
        require(entry['status'] in STATUSES, 'Invalid status')
        require(entry['owner'] and entry['entryPoints'], 'Missing ownership or entry point')
        for field in ('nativeSegment', 'nativeAddress'):
            value = entry[field]
            require(isinstance(value, str) and len(value) == 4 and
                    all(c in '0123456789abcdefABCDEF' for c in value), f'Invalid {field}')
        for field in ('entryPoints', 'callers', 'dependencies', 'evidenceReferences',
                      'owningTests', 'missingOperations', 'knownDivergences'):
            require(isinstance(entry[field], list) and all(isinstance(v, str) and v.strip()
                    for v in entry[field]), f'Invalid {field}')
        require(entry['owningTests'], 'Missing owning tests')
        if entry['status'] != 'general':
            require(entry['missingOperations'], 'Missing native operation')
            require(all('needs more captures' not in op.lower() and 'different fingerprint' not in op.lower()
                        for op in entry['missingOperations']), 'Name a native operation')
        else:
            require(not entry['missingOperations'] and entry['lastVerifiedCommit'],
                    'General entry needs committed verification and no missing operations')
        for test in entry['owningTests']:
            require((ROOT / 'Recovery' / (test + '.cs')).is_file(), f'Missing test: {test}')
            require(test + '.Run(' in runner, f'Unregistered owning test: {test}')
        for reference in entry['evidenceReferences']:
            require((ROOT / reference).is_file(), f'Missing evidence: {reference}')
    for entry in document['entries']:
        require(all(dep in ids for dep in entry['dependencies']), 'Unresolved ledger dependency')


def summary(documents):
    lines = ['# Recovery ledger', '', 'Generated from analysis/recovery/episode-*-ledger.json. Do not edit counts by hand.', '']
    for document in documents:
        lines += [f"## Episode {document['episode']}", '']
        lines += [', '.join(f"{status}: {sum(e['status'] == status for e in document['entries'])}"
                           for status in STATUSES), '', '| ID | Native entry | Routine | Status | Missing operations |',
                  '| --- | --- | --- | --- | --- |']
        for e in document['entries']:
            lines.append(f"| {e['id']} | {e['nativeSegment']}:{e['nativeAddress']} | {e['routine']} | {e['status']} | {'; '.join(e['missingOperations'])} |")
        lines += ['']
    return '\n'.join(lines)


def main(write=False):
    paths = sorted((ROOT / 'analysis/recovery').glob('episode-*-ledger.json'))
    require(paths, 'No recovery ledgers found')
    documents = [json.loads(path.read_text()) for path in paths]
    for document in documents:
        validate(document)
    output = ROOT / 'analysis/RECOVERY_LEDGER.md'
    expected = summary(documents)
    if write:
        output.write_text(expected)
    else:
        require(output.read_text() == expected, 'Stale summary: run check_recovery_ledger.py --write-summary')
    print('PASS recovery ledgers and generated summary')


if __name__ == '__main__':
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--write-summary', action='store_true')
    main(parser.parse_args().write_summary)
