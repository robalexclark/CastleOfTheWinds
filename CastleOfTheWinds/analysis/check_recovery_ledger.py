"""Validate the initial recovery ledger without running or generating native evidence."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
REQUIRED = {'id', 'nativeSegment', 'nativeAddress', 'routine', 'entryPoints', 'callers',
            'status', 'dependencies', 'evidenceReferences', 'owningTests',
            'missingOperations', 'owner', 'lastVerifiedCommit', 'knownDivergences'}


def validate(document):
    assert document['schemaVersion'] == 1, 'Unknown ledger schema'
    ids = set()
    for entry in document['entries']:
        assert REQUIRED <= entry.keys(), 'Missing ledger fields'
        assert entry['id'] not in ids, 'Duplicate ledger ID'
        ids.add(entry['id'])
        assert entry['status'] in {'general', 'captured-only', 'stub', 'not-started'}, 'Invalid status'
        assert entry['owner'] and entry['entryPoints'], 'Missing ownership or entry point'
        if entry['status'] != 'general':
            assert entry['missingOperations'], 'Missing native operation'
            assert all('capture' not in op.lower() and 'fingerprint' not in op.lower()
                       for op in entry['missingOperations']), 'Name a native operation'
        for test in entry['owningTests']:
            assert (ROOT / 'Recovery' / (test + '.cs')).is_file(), f'Missing test: {test}'


if __name__ == '__main__':
    for path in sorted((ROOT / 'analysis/recovery').glob('episode-*-ledger.json')):
        validate(json.loads(path.read_text()))
        print(f'PASS ledger {path.name}')
