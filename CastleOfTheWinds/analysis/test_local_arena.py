"""Replay the earned cached-floor transition that exhausted oracle headroom."""
import gzip
import ast
import hashlib
import json
from pathlib import Path
import struct
import unittest
from unittest.mock import Mock
from types import SimpleNamespace
import campaign_route_rules as rules

from turn_driver import step


class LocalArenaTests(unittest.TestCase):
    def test_allocation_churn_cannot_reach_retained_payload(self):
        source = ast.parse(Path(__file__).with_name('turn_driver.py').read_text())
        functions = [node for node in ast.walk(source) if isinstance(node, ast.FunctionDef)
                     and node.name in ('reserve', 'write_handle_entry')]
        scope = dict(machine={'next_handle': 0x9800}, next_handle=0x9800,
                     records={0x6000: bytes(64)}, heap={}, cpu=Mock(), struct=struct)
        exec(compile(ast.Module(body=functions, type_ignores=[]), '<local allocator>', 'exec'), scope)
        heap = scope['heap']
        heap[0x6000] = (scope['reserve'](64), 64)
        scope['write_handle_entry'](0x6000, heap[0x6000][0])
        for _ in range(1024):
            handle = scope['machine']['next_handle']
            scope['machine']['next_handle'] += 2
            heap[handle] = (scope['reserve'](8), 8)
            scope['write_handle_entry'](handle, heap[handle][0])
            scope['write_handle_entry'](handle, 0)
            del heap[handle]

    def test_handle_table_reuses_freed_slots_at_the_arena_cap(self):
        source = ast.parse(Path(__file__).with_name('turn_driver.py').read_text())
        functions = [node for node in ast.walk(source) if isinstance(node, ast.FunctionDef)
                     and node.name in ('reserve', 'write_handle_entry', 'allocate_handle')]
        scope = dict(machine={'next_handle': 0xdc00}, next_handle=0xdc00,
                     records={}, heap={}, cpu=Mock(), struct=struct)
        exec(compile(ast.Module(body=functions, type_ignores=[]), '<local allocator>', 'exec'), scope)
        heap = scope['heap']
        heap[0xdc00] = (scope['reserve'](8), 8)
        scope['write_handle_entry'](0xdc00, heap[0xdc00][0])
        first = scope['allocate_handle']()
        self.assertEqual(first, 0x6008)
        heap[first] = (scope['reserve'](8, first), 8)
        scope['write_handle_entry'](first, heap[first][0])
        second = scope['allocate_handle']()
        self.assertEqual(second, 0x6012)
        heap[second] = (scope['reserve'](8, second), 8)
        scope['write_handle_entry'](second, heap[second][0])
        del heap[second]
        scope['write_handle_entry'](second, 0)
        self.assertEqual(scope['allocate_handle'](), second)
        self.assertEqual(scope['machine']['next_handle'], 0xdc00)

    def test_cached_floor_entry_with_high_retained_handle_cursor(self):
        self.assert_recorded_step('cached_floor_high_handle.json.gz', changes_area=True)

    def test_mana_rest_with_repeated_native_allocations(self):
        self.assert_recorded_step('mana_rest_handle_collision.json.gz')

    def test_mana_rest_with_high_handles_keeps_stack_separate(self):
        self.assert_recorded_step('mana-rest-high-handles-stack.json.gz')

    def test_high_handle_comparison_accepts_rooted_mapping_and_rejects_mismatch(self):
        with gzip.open(Path(__file__).with_name('fixtures')/'mana-rest-high-handles-comparison.json.gz','rt') as source:
            fixture=json.load(source)
        tree=ast.parse(Path(__file__).with_name('check_dungeon_entry_http.py').read_text())
        function=next(node for node in tree.body if isinstance(node,ast.FunctionDef) and node.name=='_compare_public_step')
        def run(args,**kwargs):
            return SimpleNamespace(stdout=json.dumps(fixture['managed' if args[0]=='dotnet' else 'native']))
        scope=dict(vars(rules),json=json,struct=struct,subprocess=SimpleNamespace(run=run),
                   ANALYSIS=Path(__file__).parent,step_comparison_diagnostic={},test_now='1993-08-08T14:22:09Z',
                   prepare_target_comparison_state=lambda operation,inputs,state:state)
        exec(compile(ast.Module(body=[function],type_ignores=[]),'<actual-comparison>','exec'),scope)
        request=fixture['request'];compare=scope['_compare_public_step']
        self.assertEqual(compare('mana-rest',request['input'],request['state'])['status'],'native-managed-match')
        fixture['managed']['messages']=['unexpected']
        with self.assertRaisesRegex(AssertionError,'Native/managed mismatch'):
            compare('mana-rest',request['input'],request['state'])

    def test_spell_death_locks_freed_handle_after_native_cleanup(self):
        self.assert_recorded_step('spell_death_freed_handle.json.gz')

    def assert_recorded_step(self, name, changes_area=False):
        path = Path(__file__).with_name('fixtures') / name
        with gzip.open(path, 'rt') as source:
            fixture = json.load(source)
        actual = step(fixture['request'])
        expected = fixture['expected']
        for field in ('records', 'nextHandle', 'levelCaches'):
            self.assertEqual(actual['state'][field], expected['state'][field], field)
        for field in ('result', 'messages'):
            self.assertEqual(actual[field], expected[field], field)
        draws = json.dumps(actual['randomDraws'], sort_keys=True, separators=(',', ':')).encode()
        self.assertEqual(hashlib.sha256(draws).hexdigest(), expected['randomDrawsSha256'])
        before = bytes.fromhex(fixture['request']['state']['data'])
        after = bytes.fromhex(actual['state']['data'])
        if changes_area:
            self.assertNotEqual(before[0x96:0x98], after[0x96:0x98])
        expected_data = bytes.fromhex(expected['state']['data'])
        # The existing comparison excludes the native temporary save-buffer cursor.
        self.assertEqual(after[:0xcc6], expected_data[:0xcc6])
        self.assertEqual(after[0xccc:0x6000], expected_data[0xccc:0x6000])


if __name__ == '__main__':
    unittest.main()
