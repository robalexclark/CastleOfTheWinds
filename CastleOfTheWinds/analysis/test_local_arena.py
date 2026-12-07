"""Replay the earned cached-floor transition that exhausted oracle headroom."""
import gzip
import json
from pathlib import Path
import unittest

from turn_driver import step


class LocalArenaTests(unittest.TestCase):
    def test_cached_floor_entry_with_high_retained_handle_cursor(self):
        path = Path(__file__).with_name('fixtures') / 'cached_floor_high_handle.json.gz'
        with gzip.open(path, 'rt') as source:
            fixture = json.load(source)
        actual = step(fixture['request'])
        expected = fixture['expected']
        for field in ('records', 'nextHandle', 'levelCaches'):
            self.assertEqual(actual['state'][field], expected['state'][field], field)
        for field in ('result', 'messages', 'randomDraws'):
            self.assertEqual(actual[field], expected[field], field)
        before = bytes.fromhex(fixture['request']['state']['data'])
        after = bytes.fromhex(actual['state']['data'])
        self.assertNotEqual(before[0x96:0x98], after[0x96:0x98])
        expected_data = bytes.fromhex(expected['state']['data'])
        # The existing comparison excludes the native temporary save-buffer cursor.
        self.assertEqual(after[:0xcc6], expected_data[:0xcc6])
        self.assertEqual(after[0xccc:0x6000], expected_data[0xccc:0x6000])


if __name__ == '__main__':
    unittest.main()
