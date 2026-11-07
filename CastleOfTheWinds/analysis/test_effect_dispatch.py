"""Verify the source-bound native dispatch inventory without generating evidence."""
import copy
import json
import tempfile
import unittest
from unittest.mock import patch
from pathlib import Path
import audit_effect_dispatch
from audit_effect_dispatch import OUTPUT, SOURCE, inventory


class EffectDispatchInventoryTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.source = SOURCE.read_bytes()
        cls.actual = inventory(cls.source)

    def test_inventory_matches_original_table_and_selected_targets(self):
        self.assertEqual(json.loads(OUTPUT.read_text()), self.actual)
        self.assertEqual([row['effect'] for row in self.actual['cases']], list(range(1, 167)))
        for effect, target in ((1, '0882'), (32, '0950'), (140, '0ecc'), (141, '0f36'), (142, '0fa2'), (166, '10a8')):
            with self.subTest(effect=effect):
                self.assertEqual(self.actual['cases'][effect - 1]['target'], target)
        self.assertEqual(self.actual['outOfRangeTarget'], '10e0')

    def test_wrong_source_is_rejected(self):
        altered = bytearray(self.source)
        altered[-1] ^= 1
        with self.assertRaisesRegex(ValueError, 'identity'):
            inventory(altered)

    def test_stale_target_is_detectable(self):
        stale = copy.deepcopy(self.actual)
        stale['cases'][139]['target'] = '0000'
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / 'stale.json'
            path.write_text(json.dumps(stale, indent=2) + '\n')
            with patch.object(audit_effect_dispatch, 'OUTPUT', path), patch('sys.argv', ['audit_effect_dispatch.py']):
                with self.assertRaisesRegex(ValueError, 'stale'):
                    audit_effect_dispatch.main()


if __name__ == '__main__':
    unittest.main()
